#!/usr/bin/env python3
"""TV4 Phase 5 — TẬP DƯỢT LOCAL trước deploy.

Luồng: Frontend MVC thật -> Backend thật -> DB -> Dashboard -> XML.

KHÔNG thay thế E2E chính thức (Phase 5 bắt buộc chạy trên Deployed FE + Deployed BE). Mục tiêu:
phát hiện sớm lỗi tích hợp FE <-> BE. Ghi evidence vào tests/evidence/p5-local/.

Đi qua Frontend như người dùng: cookie session, lấy __RequestVerificationToken từ form,
POST form-urlencoded / multipart. Kiểm tra kết quả bằng Backend API + SQL.

  python tests/api-collection/run_local_e2e.py \
      --fe http://localhost:5113 --be http://localhost:5204 \
      --db "Server=(localdb)\\mssqllocaldb;Database=<QA_DB>;Integrated Security=True"
"""

from __future__ import annotations

import argparse
import datetime as dt
import html
import http.cookiejar
import json
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
from pathlib import Path

from run_api_tests import RUN, Api, Ctx, Results, Sql, load_env, redact

ROOT = Path(__file__).resolve().parent.parent.parent
SAMPLES = ROOT / "samples" / "xml"


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **kw):
        return None


class Browser:
    """Phiên trình duyệt tối giản: giữ cookie, không tự follow redirect (để kiểm tra Location)."""

    def __init__(self, base: str):
        self.base = base.rstrip("/")
        self.jar = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self.jar), NoRedirect()
        )

    def req(self, method: str, path: str, data: bytes | None = None, ctype: str | None = None):
        headers = {"User-Agent": "TV4-QA-E2E"}
        if ctype:
            headers["Content-Type"] = ctype
        r = urllib.request.Request(self.base + path, data=data, method=method, headers=headers)
        try:
            with self.op.open(r, timeout=60) as resp:
                return resp.status, dict(resp.headers), resp.read().decode("utf-8", "replace")
        except urllib.error.HTTPError as e:
            return e.code, dict(e.headers), e.read().decode("utf-8", "replace")

    def get(self, path: str):
        return self.req("GET", path)

    def follow(self, path: str, hops: int = 5):
        status, headers, body = self.get(path)
        while status in (301, 302, 303) and hops:
            path = headers.get("Location", "/")
            if path.startswith("http"):
                path = urllib.parse.urlparse(path).path + (
                    "?" + urllib.parse.urlparse(path).query
                    if urllib.parse.urlparse(path).query
                    else ""
                )
            status, headers, body = self.get(path)
            hops -= 1
        return status, path, body

    @staticmethod
    def token(page: str) -> str:
        m = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', page)
        return m.group(1) if m else ""

    def post_form(self, path: str, fields: dict, token_page: str):
        fields = dict(fields, __RequestVerificationToken=self.token(token_page))
        data = urllib.parse.urlencode(fields).encode()
        return self.req("POST", path, data, "application/x-www-form-urlencoded")

    def post_file(self, path: str, filename: str, content: bytes, token_page: str):
        b = "----QaE2E" + uuid.uuid4().hex
        parts = (
            (
                f"--{b}\r\nContent-Disposition: form-data; "
                'name="__RequestVerificationToken"\r\n\r\n'
                f"{self.token(token_page)}\r\n"
                f'--{b}\r\nContent-Disposition: form-data; name="file"; filename="{filename}"\r\n'
                "Content-Type: application/xml\r\n\r\n"
            ).encode()
            + content
            + f"\r\n--{b}--\r\n".encode()
        )
        return self.req("POST", path, parts, f"multipart/form-data; boundary={b}")

    def login(self, username: str, password: str):
        _, _, page = self.get("/Account/Login")
        return self.post_form("/Account/Login", {"Username": username, "Password": password}, page)


def alerts(page: str) -> list[str]:
    """Alert lỗi đang HIỂN THỊ (bỏ qua <script> template và phần tử d-none)."""
    page = re.sub(r"<script.*?</script>", "", page, flags=re.S)
    out = []
    pat = r'class="alert alert-(danger|warning)(?![^"]*d-none)[^"]*"[^>]*>(.*?)</div>'
    for m in re.finditer(pat, page, re.S):
        text = re.sub(r"<[^>]+>", " ", m.group(2))
        out.append(" ".join(html.unescape(text).split())[:200])
    return out


def nav_links(page: str) -> set[str]:
    nav = page.split("<main", 1)[0]
    return set(re.findall(r'class="nav-link"[^>]*href="/([A-Za-z]+)', nav)) | set(
        re.findall(r'href="/([A-Za-z]+)"[^>]*class="nav-link"', nav)
    )


# ============================================================================= tests
def run(c: Ctx, fe: str, env: dict) -> None:
    api, R, sql = c.api, c.res, c.sql
    lib = c.tok["librarian"]
    creds = {
        "admin": ("admin", env.get("ADMIN_PASSWORD")),
        "librarian": ("librarian", env.get("LIBRARIAN_PASSWORD")),
        "manager": ("manager", env.get("MANAGER_PASSWORD")),
        "reader": (env.get("READER1_USERNAME", "reader"), env.get("READER1_PASSWORD")),
    }
    br: dict[str, Browser] = {}
    login_res = {}
    for role, (u, p) in creds.items():
        b = Browser(fe)
        s, h, _ = b.login(u, p)
        login_res[role] = f"{s}->{h.get('Location')}"
        br[role] = b
    R.add(
        "TC-LOC-001",
        "Đăng nhập Frontend bằng 4 demo accounts (≈TC-E2E-006)",
        "4 x 302 về trang chủ",
        json.dumps(login_res),
        all(v.startswith("302") for v in login_res.values()),
    )
    expect_nav = {
        "admin": {
            "Books",
            "Readers",
            "Loans",
            "Reservations",
            "Penalties",
            "XmlCatalog",
            "Dashboard",
            "Users",  # màn hình quản lý người dùng (Admin) thêm ở main 32412fc
        },
        "librarian": {
            "Books",
            "Readers",
            "Loans",
            "Reservations",
            "Penalties",
            "XmlCatalog",
            "Dashboard",
        },
        "manager": {"Books", "Readers", "Loans", "Penalties", "XmlCatalog", "Dashboard"},
        "reader": {"Books", "Loans", "Reservations", "Penalties"},
    }
    navs = {r: sorted(nav_links(br[r].get("/")[2]) - {"Home"}) for r in br}
    ok = all(set(navs[r]) == expect_nav[r] for r in br)
    R.add(
        "TC-LOC-002",
        "Menu theo vai trò (≈TC-UI-001)",
        json.dumps({k: sorted(v) for k, v in expect_nav.items()}),
        json.dumps(navs),
        ok,
    )
    forbidden = {
        "reader /Dashboard": br["reader"].get("/Dashboard"),
        "reader /Readers": br["reader"].get("/Readers"),
        "reader /CatalogMeta": br["reader"].get("/CatalogMeta"),
        "manager /CatalogMeta": br["manager"].get("/CatalogMeta"),
        "manager /Reservations": br["manager"].get("/Reservations"),
    }
    res = {k: f"{v[0]}->{v[1].get('Location')}" for k, v in forbidden.items()}
    R.add(
        "TC-LOC-003",
        "Truy cập URL trái quyền (≈TC-UI-001)",
        "302 -> /Account/AccessDenied",
        json.dumps(res),
        all(
            v[0] == 302 and "AccessDenied" in (v[1].get("Location") or "")
            for v in forbidden.values()
        ),
    )
    anon = Browser(fe).get("/Loans")
    R.add(
        "TC-LOC-004",
        "Chưa đăng nhập vào /Loans",
        "302 -> /Account/Login?returnUrl=/Loans",
        f"{anon[0]}->{anon[1].get('Location')}",
        anon[0] == 302 and "/Account/Login" in (anon[1].get("Location") or ""),
    )
    # màn hình nghiệp vụ render được dữ liệu, không báo lỗi
    # Marker phải ổn định khi thứ tự sắp xếp/phân trang đổi: dùng tìm kiếm hoặc dữ liệu ở trang 1
    screens = {
        ("librarian", "/Books?q=Clean%20Code"): "Clean Code",
        ("librarian", "/Readers"): "Demo Reader",
        ("librarian", "/Loans"): "LIB-",
        ("librarian", "/Reservations"): "Designing Data-Intensive",
        ("librarian", "/Penalties"): "Demo Reader",
        ("librarian", "/CatalogMeta"): "Authors (",
        ("manager", "/Dashboard"): "Active",
        ("librarian", "/XmlCatalog"): "Import",
        ("reader", "/Loans"): "Clean Code",
    }
    out = {}
    for (role, path), marker in screens.items():
        s, final, page = br[role].follow(path)
        err = alerts(page)
        out[f"{role} {path}"] = {
            "status": s,
            "final": final,
            "hasData": marker in page,
            "errors": err,
        }
    bad = {k: v for k, v in out.items() if v["status"] != 200 or not v["hasData"] or v["errors"]}
    R.add(
        "TC-LOC-005",
        f"{len(screens)} màn hình nghiệp vụ hiển thị dữ liệu seed, không báo lỗi",
        "200, có dữ liệu seed, 0 alert lỗi",
        f"{len(screens) - len(bad)}/{len(screens)} đạt; lỗi: "
        + json.dumps(
            {
                k: (f"HTTP {v['status']}" if v["status"] != 200 else (v["errors"] or "no data"))
                for k, v in bad.items()
            },
            ensure_ascii=False,
        ),
        not bad,
        out,
    )
    # E2E: tạo loan qua Frontend
    rd = c.make_reader()
    bid, codes = c.make_book(1, "QA E2E")
    copy_id = c.copy_id(codes[0])
    before = api.call("GET", "/reports/dashboard", lib).j("kpis", "activeLoans")
    _, _, page = br["librarian"].get("/")  # token từ form Logout trên layout
    s, h, _ = br["librarian"].post_form(
        "/Loans/Create", {"readerId": rd["readerId"], "copyId": copy_id, "note": "E2E"}, page
    )
    _, _, after_page = br["librarian"].follow(h.get("Location") or "/Loans")
    n_loans = sql.scalar(
        "SELECT COUNT(*) AS n FROM loans l JOIN copies c ON c.copy_id=l.copy_id WHERE "
        f"c.copy_code='{codes[0]}'"
    )
    after = api.call("GET", "/reports/dashboard", lib).j("kpis", "activeLoans")
    R.add(
        "TC-LOC-006",
        "Thủ thư tạo phiếu mượn trên Frontend -> API -> DB -> Dashboard (≈TC-E2E-002/003)",
        "Loan được tạo trong DB, activeLoans +1",
        f"POST {s}->{h.get('Location')}; loan trong DB={n_loans}; activeLoans {before}->{after}; "
        f"thông báo={alerts(after_page)}",
        n_loans == 1 and after == before + 1,
        note=""
        if n_loans == 1
        else "Frontend gửi {readerId, copyId} nhưng Backend yêu cầu copyCode",
    )
    # nếu FE không tạo được loan thì tạo qua API để test tiếp các màn hình sau
    if not n_loans:
        c.loan(rd["readerId"], codes[0])
    loan_id = sql.scalar(
        "SELECT TOP 1 l.loan_id AS i FROM loans l JOIN copies c ON c.copy_id=l.copy_id WHERE "
        f"c.copy_code='{codes[0]}'"
    )
    sql.exec(
        "UPDATE loans SET due_date = DATEADD(day,-3,CAST(SYSUTCDATETIME() AS date)), "
        f"loan_date = DATEADD(day,-17,SYSUTCDATETIME()) WHERE loan_id={loan_id}"
    )
    _, _, page = br["librarian"].get("/")
    s, h, _ = br["librarian"].post_form(f"/Loans/Return/{loan_id}", {"conditionNote": "Good"}, page)
    _, _, after_page = br["librarian"].follow(h.get("Location") or "/Loans")
    returned = sql.scalar(f"SELECT COUNT(*) AS n FROM returns WHERE loan_id={loan_id}")
    R.add(
        "TC-LOC-007",
        "Trả sách trễ trên Frontend (≈TC-E2E-004)",
        "Return được ghi, tạo penalty",
        f"POST {s}->{h.get('Location')}; return trong DB={returned}; thông "
        f"báo={alerts(after_page)}",
        returned == 1,
        note=""
        if returned == 1
        else "Frontend gửi {conditionNote} nhưng Backend yêu cầu conditionOnReturn",
    )
    if not returned:
        c.ret(loan_id)
    pid = sql.scalar(f"SELECT TOP 1 penalty_id AS p FROM penalties WHERE loan_id={loan_id}")
    amount = float(sql.scalar(f"SELECT amount AS a FROM penalties WHERE penalty_id={pid}"))
    _, _, page = br["librarian"].get("/")
    s, h, _ = br["librarian"].post_form(
        f"/Penalties/Pay/{pid}", {"paidAmount": f"{amount:.2f}", "method": "Cash"}, page
    )
    _, _, after_page = br["librarian"].follow(h.get("Location") or "/Penalties")
    st_ = sql.scalar(f"SELECT status AS s FROM penalties WHERE penalty_id={pid}")
    R.add(
        "TC-LOC-008",
        "Thu tiền phạt trên Frontend (≈TC-E2E-004)",
        "Penalty -> PAID",
        f"POST {s}->{h.get('Location')}; status={st_}; thông báo={alerts(after_page)}",
        st_ == "PAID",
        note=""
        if st_ == "PAID"
        else "Frontend gọi POST /penalties/{id}/pay; Backend dùng /penalties/{id}/payments",
    )
    # waive by manager on a fresh penalty
    rd2 = c.make_reader()
    code2 = c.make_book(1, "QA E2E Waive")[1][0]
    l2 = c.loan(rd2["readerId"], code2).j("loanId")
    c.set_due(l2, -2)
    p2 = c.ret(l2).j("penalty", "penaltyId")
    _, _, page = br["manager"].get("/")
    s, h, _ = br["manager"].post_form(
        f"/Penalties/Waive/{p2}", {"reason": "E2E miễn phạt lần đầu"}, page
    )
    _, _, after_page = br["manager"].follow(h.get("Location") or "/Penalties")
    st2 = sql.scalar(f"SELECT status AS s FROM penalties WHERE penalty_id={p2}")
    R.add(
        "TC-LOC-009",
        "LibraryManager miễn phạt trên Frontend",
        "Penalty -> WAIVED",
        f"POST {s}->{h.get('Location')}; status={st2}; thông báo={alerts(after_page)}",
        st2 == "WAIVED",
    )
    # XML upload via FE
    _, _, page = br["librarian"].get("/XmlCatalog")
    results = {}
    for fname in (
        "catalog-invalid-schema.xml",
        "catalog-invalid-business.xml",
        "catalog-valid.xml",
    ):
        before_n = sql.scalar("SELECT COUNT(*) AS n FROM copies")
        s, _, body = br["librarian"].post_file(
            "/XmlCatalog/Import", fname, (SAMPLES / fname).read_bytes(), page
        )
        after_n = sql.scalar("SELECT COUNT(*) AS n FROM copies")
        rows = re.findall(r'<td class="text-nowrap">(\d+|-)</td>', body)
        results[fname] = {
            "status": s,
            "copiesDelta": after_n - before_n,
            "lineCells": rows[:6],
            "alerts": alerts(body),
        }
        _, _, page = br["librarian"].get("/XmlCatalog")
    ok = (
        results["catalog-invalid-schema.xml"]["copiesDelta"] == 0
        and any(x not in ("-",) for x in results["catalog-invalid-schema.xml"]["lineCells"])
        and results["catalog-invalid-business.xml"]["copiesDelta"] == 0
        and results["catalog-valid.xml"]["copiesDelta"] == 6
    )
    R.add(
        "TC-LOC-010",
        "Upload 3 file XML trên Frontend (≈TC-E2E-005, TC-XML-008)",
        "invalid-schema: bảng lỗi có số dòng, DB không đổi; invalid-business: báo xung đột, DB "
        "không đổi; valid: +6 bản sao",
        json.dumps(
            {
                k: {"status": v["status"], "copiesDelta": v["copiesDelta"], "lines": v["lineCells"]}
                for k, v in results.items()
            }
        ),
        ok,
        results,
    )
    # dashboard drill-down via FE
    k = api.call("GET", "/reports/dashboard", c.tok["manager"]).j("kpis")
    s, _, page = br["manager"].get("/Dashboard/DrillDown?dimension=active")
    rows = len(re.findall(r"<tr", page)) - 1
    R.add(
        "TC-LOC-011",
        "Drill-down KPI Active trên Frontend (≈TC-UI-007)",
        f"số dòng = activeLoans ({k['activeLoans']})",
        f"{s}; {rows} dòng",
        s == 200 and rows == k["activeLoans"],
    )
    # 401 handling: lock reader account in BE, FE must clear session and go to /Account/Login
    victim = c.make_reader(login=True)
    vb = Browser(fe)
    uname = api.call("GET", "/auth/me", victim["token"]).j("username")
    uid = api.call("GET", "/auth/me", victim["token"]).j("userId")
    vb.login(uname, victim.get("password", ""))
    s0, h0, _ = vb.get("/Books")
    api.call("PATCH", f"/users/{uid}", c.tok["admin"], {"isActive": False})
    s1, h1, b1 = vb.get("/Books")
    s2, h2, _ = vb.get("/Books")
    api.call("PATCH", f"/users/{uid}", c.tok["admin"], {"isActive": True})
    title1 = " ".join(
        re.sub(r"<[^>]+>", " ", (re.findall(r"<title>(.*?)</title>", b1, re.S) or [""])[0]).split()
    )
    R.add(
        "TC-LOC-012",
        "Backend trả 401 (tài khoản bị khóa) -> Frontend xóa session, về /Account/Login "
        "(≈TC-UI-002)",
        "trước khóa: session còn hiệu lực (không về Login); request đầu tiên sau khóa: 302 -> "
        "/Account/Login",
        f"trước {s0}->{h0.get('Location')}; sau {s1}->{h1.get('Location')} (title '{title1}'); "
        f"tiếp {s2}->{h2.get('Location')}",
        "Login" not in (h0.get("Location") or "")
        and s1 == 302
        and "Login" in (h1.get("Location") or "")
        and s2 == 302
        and "Login" in (h2.get("Location") or ""),
    )
    # server-side validation shown on form
    _, _, page = br["librarian"].get("/Readers/Create")
    s, h, body = br["librarian"].post_form(
        "/Readers/Create", {"FullName": "", "Email": "not-an-email", "Phone": "0900000000"}, page
    )
    has_val = "field-validation-error" in body or "validation-summary-errors" in body
    data_val = "data-val=" in page
    R.add(
        "TC-LOC-013",
        "Form tạo độc giả sai dữ liệu (≈TC-UI-006)",
        "Form có data-val (client validation); POST sai trả lại form 200 kèm lỗi, không 500",
        f"data-val={data_val}; POST {s}; có thông báo lỗi={has_val}",
        data_val and s == 200 and has_val,
    )
    R.add(
        "TC-LOC-014",
        "Viewport 390px / loading / unhandledrejection (≈TC-UI-003..005)",
        "Kiểm tra trên trình duyệt thật",
        "Chưa kiểm tra: cần trình duyệt (DevTools). Layout có meta viewport width=device-width",
        None,
    )


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    ap.add_argument("--fe", default="http://localhost:5113")
    ap.add_argument("--be", default="http://localhost:5204")
    ap.add_argument("--db", required=True)
    ap.add_argument("--out", default=str(ROOT / "tests" / "evidence" / "p5-local"))
    args = ap.parse_args()
    env = load_env()
    api, res = Api(args.be), Results()
    c = Ctx(api, Sql(args.db), res, env)
    for k, (uk, ud, pk) in {
        "admin": ("ADMIN_USERNAME", "admin", "ADMIN_PASSWORD"),
        "librarian": ("LIBRARIAN_USERNAME", "librarian", "LIBRARIAN_PASSWORD"),
        "manager": ("MANAGER_USERNAME", "manager", "MANAGER_PASSWORD"),
        "reader": ("READER1_USERNAME", "reader", "READER1_PASSWORD"),
    }.items():
        r = api.call(
            "POST", "/auth/login", body={"username": env.get(uk, ud), "password": env.get(pk, "")}
        )
        if r.status != 200:
            print(f"Đăng nhập {k} thất bại", file=sys.stderr)
            return 2
        c.tok[k] = r.j("accessToken")
    lib = c.tok["librarian"]
    c.author_id = api.call("POST", "/authors", lib, {"fullName": f"QA Author E2E {RUN}"}).j(
        "authorId"
    )
    c.publisher_id = api.call("POST", "/publishers", lib, {"name": f"QA Publisher E2E {RUN}"}).j(
        "publisherId"
    )
    c.category_id = api.call("POST", "/categories", lib, {"name": f"QA Category E2E {RUN}"}).j(
        "categoryId"
    )
    started = time.time()
    try:
        run(c, args.fe, env)
    except Exception as e:  # noqa: BLE001
        res.add("RUNNER-P5L", "Lỗi runner", "-", repr(e)[:400], None)
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    summary = {
        k: sum(1 for i in res.items if i["result"] == k) for k in ("Pass", "Fail", "Blocked")
    }
    meta = {
        "run": RUN,
        "fe": args.fe,
        "be": args.be,
        "durationSec": round(time.time() - started, 1),
        "finishedUtc": dt.datetime.now(dt.UTC).isoformat(),
        "summary": summary,
        "note": "Tập dượt local — KHÔNG thay thế E2E trên bản deployed (TC-E2E-*)",
    }
    (out / "results.json").write_text(
        json.dumps(
            {"meta": meta, "results": redact(res.items)}, ensure_ascii=False, indent=2, default=str
        ),
        encoding="utf-8",
    )

    def cell(s):
        return str(s).replace("|", "\\|").replace("\n", " ")

    lines = [
        f"# Phase 5 — Tập dượt E2E local (FE MVC + BE) — run `{RUN}`",
        "",
        f"- FE `{args.fe}` → BE `{args.be}` — kết thúc `{meta['finishedUtc']}`",
        "- **Không thay thế** E2E chính thức trên Deployed FE + Deployed BE.",
        f"- **Tổng: {summary['Pass']} Pass / {summary['Fail']} Fail / {summary['Blocked']} "
        "Blocked**",
        "",
        "| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |",
        "|---|---|---|---|---|---|",
    ]
    for i in sorted(res.items, key=lambda x: x["id"]):
        lines.append(
            f"| {i['id']} | {cell(i['title'])} | {cell(i['expected'])} | {cell(i['actual'])} | "
            f"**{i['result']}** | {cell(i['note'])} |"
        )
    (out / "api-test-report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"Summary: {summary} -> {out}")
    return 0 if not summary["Fail"] else 1


if __name__ == "__main__":
    sys.exit(main())
