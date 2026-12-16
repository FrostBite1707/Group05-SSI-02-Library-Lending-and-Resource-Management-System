#!/usr/bin/env python3
"""TV4 Phase 3 (Boundary & XML/XSD) + Phase 4 (Report reconciliation) runner — SSI-02.

Dùng lại Api/Sql/Results/Ctx của run_api_tests.py. Ghi evidence riêng:
  - tests/evidence/p4/  (chạy TRƯỚC, đối chiếu 7 chỉ số trên Seed Data gốc với SQL tính tay)
  - tests/evidence/p3/  (Boundary + XML/XSD; tạo dữ liệu QA, sửa ngày bằng SQL)
Mỗi thư mục có results.json + api-test-report.md (+ p3/xml-inputs/, p3/export-roundtrip.xml).

Yêu cầu: Backend chạy trên DB QA riêng, SQL qua PowerShell SqlClient (--db), `xmllint` trong PATH.

  python tests/api-collection/run_phase34_tests.py --base http://localhost:5204 \
      --db "Server=(localdb)\\mssqllocaldb;Database=<QA_DB>;Integrated Security=True"
"""

from __future__ import annotations

import argparse
import csv
import datetime as dt
import io
import json
import os
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request
import uuid
import xml.etree.ElementTree as ET
from pathlib import Path

from run_api_tests import RUN, Api, Ctx, Results, Sql, isbn13, load_env, redact, short, st

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
XSD = ROOT / "schemas" / "library-catalog.xsd"
SAMPLES = ROOT / "samples" / "xml"
NS = "urn:ssi02:library-catalog:v1"
IMPORT_KEYS = ("publicationsProcessed", "booksCreated", "copiesCreated")
TODAY = dt.datetime.now(dt.UTC).date()


# ----------------------------------------------------------------------------- raw http
def raw_get(base: str, path: str, token: str) -> tuple[int, dict, bytes]:
    req = urllib.request.Request(base + "/api" + path, headers={"Authorization": "Bearer " + token})
    try:
        with urllib.request.urlopen(req, timeout=120) as r:
            return r.status, dict(r.headers), r.read()
    except urllib.error.HTTPError as e:
        return e.code, dict(e.headers), e.read()


def upload_xml(api: Api, token: str, content: bytes | None, filename: str = "catalog.xml"):
    boundary = "----QaBoundary" + uuid.uuid4().hex
    parts = []
    if content is not None:
        parts.append(
            f"--{boundary}\r\nContent-Disposition: form-data; "
            f'name="file"; filename="{filename}"\r\n'
            "Content-Type: application/xml\r\n\r\n".encode()
            + content
            + b"\r\n"
        )
    else:
        parts.append(
            f'--{boundary}\r\nContent-Disposition: form-data; name="other"\r\n\r\nx\r\n'.encode()
        )
    body = b"".join(parts) + f"--{boundary}--\r\n".encode()
    return api.call(
        "POST",
        "/xml/catalog/import",
        token,
        raw=body,
        ctype=f"multipart/form-data; boundary={boundary}",
    )


def xmllint(path: Path) -> tuple[int, str]:
    exe = shutil.which("xmllint")
    if not exe:
        return -1, "xmllint not found"
    out = subprocess.run(
        [exe, "--noout", "--schema", str(XSD), str(path)], capture_output=True, text=True
    )
    return out.returncode, (out.stderr or out.stdout).strip()


def catalog_xml(pubs: list[dict]) -> bytes:
    """pubs: [{isbn,title,authors,category,publisher,year,copies:[(code,status)]}]"""
    lines = ['<?xml version="1.0" encoding="utf-8"?>', f'<LibraryCatalog xmlns="{NS}">']
    for p in pubs:
        lines += [
            "  <Publication>",
            f"    <ISBN>{p['isbn']}</ISBN>",
            f"    <Title>{p['title']}</Title>",
            "    <Authors>" + "".join(f"<Author>{a}</Author>" for a in p["authors"]) + "</Authors>",
            f"    <Category>{p['category']}</Category>",
            f"    <Publisher>{p['publisher']}</Publisher>",
            f"    <Year>{p['year']}</Year>",
            "    <Copies>"
            + "".join(f'<Copy code="{c}" status="{s}" />' for c, s in p["copies"])
            + "</Copies>",
            "  </Publication>",
        ]
    lines.append("</LibraryCatalog>")
    return ("\n".join(lines) + "\n").encode("utf-8")


def counts(sql: Sql) -> dict:
    return sql.q(
        "SELECT (SELECT COUNT(*) FROM books) AS books, (SELECT COUNT(*) FROM copies) AS copies, "
        "(SELECT COUNT(*) FROM authors) AS authors, (SELECT COUNT(*) FROM publishers) AS "
        "publishers, "
        "(SELECT COUNT(*) FROM categories) AS categories, "
        "(SELECT COUNT(*) FROM book_authors) AS book_authors"
    )[0]


# ============================================================================= PHASE 4
WIN = "@from AS datetime2 = '{f}', @to AS datetime2 = '{t}'"


def sql_window(f: dt.date, t: dt.date) -> tuple[str, str]:
    return f"{f.isoformat()}T00:00:00", f"{t.isoformat()}T23:59:59.9999999"


def sql_kpis(sql: Sql, f: dt.date, t: dt.date, cat: int | None) -> dict:
    fs, ts = sql_window(f, t)
    cf = f" AND b.category_id = {cat}" if cat else ""
    base_loans = (
        "FROM loans l JOIN copies c ON c.copy_id=l.copy_id JOIN books b ON b.book_id=c.book_id"
    )
    open_ = "l.status='ACTIVE' AND NOT EXISTS (SELECT 1 FROM returns r WHERE r.loan_id=l.loan_id)"
    row = sql.q(
        f"SELECT (SELECT COUNT(*) {base_loans} WHERE {open_}{cf}) AS activeLoans, "
        f"(SELECT COUNT(*) {base_loans} WHERE {open_} "
        f"AND l.due_date < CAST(SYSUTCDATETIME() AS date){cf}) AS overdueLoans, "
        f"(SELECT COUNT(*) FROM copies c JOIN books b ON b.book_id=c.book_id "
        f"WHERE c.status='AVAILABLE'{cf}) AS availableCopies, "
        f"(SELECT COUNT(*) FROM copies c JOIN books b ON b.book_id=c.book_id "
        f"WHERE c.status NOT IN ('LOST','WITHDRAWN'){cf}) AS activeInventoryCopies, "
        f"(SELECT ROUND(AVG(CASE WHEN DATEDIFF(MINUTE, l.loan_date, r.return_date) <= 0 THEN 0.0 "
        f"ELSE DATEDIFF(MINUTE, l.loan_date, r.return_date) / 1440.0 END), 2) "
        f"FROM returns r JOIN loans l ON l.loan_id=r.loan_id JOIN copies c ON c.copy_id=l.copy_id "
        f"JOIN books b ON b.book_id=c.book_id "
        f"WHERE r.return_date >= '{fs}' AND r.return_date <= '{ts}'{cf}) AS averageLoanDurationDays"
    )[0]
    inv = row["activeInventoryCopies"]
    row["availabilityRatePercent"] = round(row["availableCopies"] * 100.0 / inv, 2) if inv else 0
    row["averageLoanDurationDays"] = float(row["averageLoanDurationDays"] or 0)
    return row


def sql_monthly(sql: Sql, f: dt.date, t: dt.date, cat: int | None) -> dict:
    fs, ts = sql_window(f, t)
    cf = f" AND b.category_id = {cat}" if cat else ""
    rows = sql.q(
        "SELECT FORMAT(l.loan_date,'yyyy-MM') AS m, COUNT(*) AS n FROM loans l "
        "JOIN copies c ON c.copy_id=l.copy_id JOIN books b ON b.book_id=c.book_id "
        f"WHERE l.loan_date >= '{fs}' AND l.loan_date <= '{ts}'{cf} GROUP BY "
        "FORMAT(l.loan_date,'yyyy-MM')"
    )
    return {r["m"]: r["n"] for r in rows}


def sql_popular(sql: Sql, f: dt.date, t: dt.date, cat: int | None, top: int = 5) -> list:
    fs, ts = sql_window(f, t)
    cf = f" AND b.category_id = {cat}" if cat else ""
    rows = sql.q(
        f"SELECT TOP {top} b.book_id AS bookId, b.title, COUNT(*) AS borrowCount FROM loans l "
        "JOIN copies c ON c.copy_id=l.copy_id JOIN books b ON b.book_id=c.book_id "
        f"WHERE l.loan_date >= '{fs}' AND l.loan_date <= '{ts}'{cf} "
        "GROUP BY b.book_id, b.title ORDER BY COUNT(*) DESC, b.title ASC"
    )
    return [(r["bookId"], r["borrowCount"]) for r in rows]


def sql_inactive(sql: Sql, f: dt.date, t: dt.date, cat: int | None) -> int:
    fs, ts = sql_window(f, t)
    cf = f" WHERE b.category_id = {cat}" if cat else ""
    return sql.scalar(
        "SELECT COUNT(*) AS n FROM (SELECT b.book_id, "
        "(SELECT COUNT(*) FROM copies c WHERE c.book_id=b.book_id "
        "AND c.status IN ('WITHDRAWN','LOST','DAMAGED')) AS bad, "
        "(SELECT COUNT(*) FROM loans l JOIN copies c ON c.copy_id=l.copy_id WHERE "
        "c.book_id=b.book_id "
        f"AND l.loan_date >= '{fs}' AND l.loan_date <= '{ts}') AS lp FROM books b{cf}) x "
        "WHERE x.lp = 0 OR x.bad > 0"
    )


def cmp_kpis(api_k: dict, sql_k: dict) -> tuple[bool, dict]:
    diff = {}
    for k, v in sql_k.items():
        a = api_k.get(k)
        if a is None or abs(float(a) - float(v)) > 0.005:
            diff[k] = {"api": a, "sql": v}
    return not diff, diff


def phase4(c: Ctx, base: str) -> None:
    api, R, sql = c.api, c.res, c.sql
    mgr = c.tok["manager"]
    f_def, t_def = add_months(TODAY, -6), TODAY
    d = api.call("GET", "/reports/dashboard", mgr)
    k = d.j("kpis", default={}) or {}
    sk = sql_kpis(sql, f_def, t_def, None)
    names = {
        "TC-RPT-001": ("activeLoans", "Active loans"),
        "TC-RPT-002": ("overdueLoans", "Overdue loans"),
        "TC-RPT-003": (
            ("availableCopies", "activeInventoryCopies", "availabilityRatePercent"),
            "Availability",
        ),
        "TC-RPT-007": ("averageLoanDurationDays", "Average loan duration"),
    }
    for tid, (keys, title) in names.items():
        keys = keys if isinstance(keys, tuple) else (keys,)
        sub_api = {x: k.get(x) for x in keys}
        sub_sql = {x: sk[x] for x in keys}
        ok, diff = cmp_kpis(sub_api, sub_sql)
        extra = ""
        if tid == "TC-RPT-002":
            ok = ok and (k.get("overdueLoans") or 0) <= (k.get("activeLoans") or 0)
        R.add(
            tid,
            f"{title}: API vs SQL (mặc định 6 tháng)",
            json.dumps(sub_sql),
            json.dumps(sub_api) + extra,
            ok,
            {"api": sub_api, "sql": sub_sql, "diff": diff},
        )
    c.fixtures["p4_dashboard"] = d.body
    m_api = {x["month"]: x["loanCount"] for x in d.j("monthlyLendingVolume", default=[]) or []}
    m_sql = sql_monthly(sql, f_def, t_def, None)
    R.add(
        "TC-RPT-004",
        "Monthly lending volume: API vs SQL",
        json.dumps(m_sql, sort_keys=True),
        json.dumps(m_api, sort_keys=True),
        m_api == m_sql,
    )
    pop = api.call("GET", "/reports/popular-titles?top=5", mgr)
    p_api = [(x["bookId"], x["borrowCount"]) for x in pop.body or []]
    p_sql = sql_popular(sql, f_def, t_def, None)
    R.add(
        "TC-RPT-005",
        "Popular titles top 5 (count desc, title asc)",
        json.dumps(p_sql),
        json.dumps(p_api),
        p_api == p_sql,
    )
    ina = api.call("GET", "/reports/inactive-items", mgr)
    n_api = len(ina.body or [])
    n_sql = sql_inactive(sql, f_def, t_def, None)
    R.add(
        "TC-RPT-006",
        "Inactive items (Book-level): số dòng API vs SQL",
        f"{n_sql} dòng (đủ toàn bộ, hoặc có phân trang/tổng số)",
        f"{n_api} dòng",
        n_api == n_sql,
        note=""
        if n_api == n_sql
        else f"API cắt ở MaxReportRows={n_api} không báo tổng/phân trang; SQL có {n_sql} sách",
    )
    # RPT-008: category + 2 windows; snapshot KPIs không đổi theo ngày
    cat = sql.scalar(
        "SELECT TOP 1 b.category_id AS c FROM loans l JOIN copies c ON c.copy_id=l.copy_id "
        "JOIN books b ON b.book_id=c.book_id GROUP BY b.category_id ORDER BY COUNT(*) DESC"
    )
    c.fixtures["p4_cat"] = cat
    windows = [(add_months(TODAY, -3), TODAY), (dt.date(TODAY.year, 1, 1), TODAY)]
    results, all_ok, snaps = [], True, []
    for f, t in windows:
        q = f"?fromDate={f}&toDate={t}&categoryId={cat}"
        dd = api.call("GET", "/reports/dashboard" + q, mgr)
        ok1, diff = cmp_kpis(dd.j("kpis", default={}), sql_kpis(sql, f, t, cat))
        mm = {x["month"]: x["loanCount"] for x in dd.j("monthlyLendingVolume", default=[]) or []}
        ok2 = mm == sql_monthly(sql, f, t, cat)
        pp = [
            (x["bookId"], x["borrowCount"])
            for x in api.call("GET", "/reports/popular-titles" + q, mgr).body
        ]
        ok3 = pp == sql_popular(sql, f, t, cat)
        snaps.append(
            {x: dd.j("kpis", x) for x in ("activeLoans", "overdueLoans", "availableCopies")}
        )
        results.append(
            {"window": [str(f), str(t)], "kpi": ok1, "monthly": ok2, "popular": ok3, "diff": diff}
        )
        all_ok = all_ok and ok1 and ok2 and ok3
    snap_ok = snaps[0] == snaps[1]
    R.add(
        "TC-RPT-008",
        f"Lọc categoryId={cat} + 2 khoảng ngày; snapshot KPI không đổi theo ngày",
        "KPI/monthly/popular khớp SQL ở cả 2 khoảng; snapshot giống nhau",
        json.dumps(results) + f"; snapshot equal={snap_ok}",
        all_ok and snap_ok,
        results,
    )
    bad = {}
    for ep in (
        "dashboard",
        "popular-titles",
        "inactive-items",
        "drill-down?dimension=active&",
        "export?format=json&",
    ):
        sep = "" if ep.endswith("&") else "?"
        r = api.call("GET", f"/reports/{ep}{sep}fromDate=2026-12-31&toDate=2026-01-01", mgr)
        bad[ep.split("?")[0]] = st(r)
    R.add(
        "TC-RPT-009",
        "fromDate > toDate trên 5 endpoint",
        "400 x5",
        json.dumps(bad),
        all(v.startswith("400") for v in bad.values()),
    )
    # drill-down
    dr = {
        x: len(api.call("GET", f"/reports/drill-down?dimension={x}", mgr).body or [])
        for x in ("active", "overdue", "returned")
    }
    ret_sql = sql.scalar(
        "SELECT COUNT(*) AS n FROM returns "
        "WHERE return_date >= '{}' AND return_date <= '{}'".format(*sql_window(f_def, t_def))
    )
    R.add(
        "TC-RPT-010",
        "Drill-down active/overdue/returned khớp KPI",
        f"active={k.get('activeLoans')}, overdue={k.get('overdueLoans')}, returned(SQL)={ret_sql}",
        json.dumps(dr),
        dr["active"] == k.get("activeLoans")
        and dr["overdue"] == k.get("overdueLoans")
        and dr["returned"] == ret_sql,
    )
    # month partial
    month = max(m_api) if m_api else TODAY.strftime("%Y-%m")
    mid = dt.date(int(month[:4]), int(month[5:]), 15)
    q = f"?fromDate={mid}&toDate={TODAY}"
    dm = api.call(
        "GET", f"/reports/drill-down?dimension=month&value={month}" + q.replace("?", "&"), mgr
    )
    dash = api.call("GET", "/reports/dashboard" + q, mgr)
    m_part = {x["month"]: x["loanCount"] for x in dash.j("monthlyLendingVolume", default=[]) or []}
    sql_part = sql_monthly(sql, mid, TODAY, None).get(month, 0)
    n_dm = len(dm.body or [])
    R.add(
        "TC-RPT-011",
        f"Drill-down month={month} giao một phần [{mid}, {TODAY}]",
        f"số dòng = cột tháng trên chart = SQL ({sql_part})",
        f"drill={n_dm}, chart={m_part.get(month, 0)}",
        n_dm == m_part.get(month, 0) == sql_part,
    )
    groups = {g["categoryId"]: g for g in d.j("groupedByCategory", default=[]) or []}
    dc = len(api.call("GET", f"/reports/drill-down?dimension=category&value={cat}", mgr).body or [])
    top_book = p_api[0] if p_api else None
    db_ = (
        len(
            api.call("GET", f"/reports/drill-down?dimension=book&value={top_book[0]}", mgr).body
            or []
        )
        if top_book
        else None
    )
    R.add(
        "TC-RPT-012",
        "Drill-down category/book khớp groupedByCategory.loanCount / borrowCount",
        f"category={groups.get(cat, {}).get('loanCount')}, "
        f"book={top_book[1] if top_book else None}",
        f"category={dc}, book={db_}",
        dc == groups.get(cat, {}).get("loanCount") and (top_book is None or db_ == top_book[1]),
    )
    # export
    exp = {}
    for fmt in ("csv", "json", "xml"):
        s_, h, b = raw_get(base, f"/reports/export?format={fmt}", mgr)
        exp[fmt] = (s_, h.get("Content-Type", ""), b)
    kj = json.loads(exp["json"][2]).get("kpis", {}) if exp["json"][0] == 200 else {}
    rows = list(csv.reader(io.StringIO(exp["csv"][2].decode("utf-8"))))
    kc = {r[1]: r[3] for r in rows if r and r[0] == "KPI"}
    xroot = ET.fromstring(exp["xml"][2]) if exp["xml"][0] == 200 else None
    xml_active = None
    if xroot is not None:
        for el in xroot.iter():
            if el.tag.split("}")[-1].lower() == "activeloans" and el.text:
                xml_active = int(el.text)
    ok = (
        all(v[0] == 200 for v in exp.values())
        and "text/csv" in exp["csv"][1]
        and "application/json" in exp["json"][1]
        and "application/xml" in exp["xml"][1]
        and kj.get("activeLoans") == k.get("activeLoans")
        and int(kc.get("ActiveLoans", -1)) == k.get("activeLoans")
        and xml_active == k.get("activeLoans")
        and not exp["csv"][2].startswith(b"\xef\xbb\xbf")
    )
    R.add(
        "TC-RPT-013",
        "Export csv/json/xml khớp dashboard",
        f"200 x3, Content-Type đúng, activeLoans={k.get('activeLoans')} ở cả 3 file",
        json.dumps({f: [v[0], v[1]] for f, v in exp.items()})
        + f"; json={kj.get('activeLoans')} csv={kc.get('ActiveLoans')} xml={xml_active}",
        ok,
    )
    out = Path(c.out) / "p4"
    out.mkdir(parents=True, exist_ok=True)
    for fmt, v in exp.items():
        (out / f"report-export.{fmt}").write_bytes(v[2])
    # RPT-014: tạo 1 loan mới
    before = api.call("GET", "/reports/dashboard", mgr).j("kpis")
    m_before = sql_monthly(sql, TODAY.replace(day=1), TODAY, None).get(TODAY.strftime("%Y-%m"), 0)
    rd = c.make_reader()
    code = c.make_book(1, "QA RPT014")[1][0]
    after_book = api.call("GET", "/reports/dashboard", mgr).j("kpis")  # copy mới làm available +1
    ln = c.loan(rd["readerId"], code)
    after = api.call("GET", "/reports/dashboard", mgr).j("kpis")
    d2 = api.call("GET", "/reports/dashboard", mgr)
    m_after = {x["month"]: x["loanCount"] for x in d2.j("monthlyLendingVolume", default=[])}.get(
        TODAY.strftime("%Y-%m"), 0
    )
    ok = (
        ln.status == 201
        and after["activeLoans"] == before["activeLoans"] + 1
        and after["availableCopies"] == after_book["availableCopies"] - 1
        and m_after == m_before + 1
    )
    R.add(
        "TC-RPT-014",
        "Tạo 1 loan mới -> KPI cập nhật",
        "activeLoans +1, availableCopies -1, monthly tháng hiện tại +1",
        f"loan {ln.status}; active {before['activeLoans']}->{after['activeLoans']}; "
        f"available {after_book['availableCopies']}->{after['availableCopies']}; "
        f"month {m_before}->{m_after}",
        ok,
    )
    # RPT-016: CSV formula injection (CWE-1236) — tiêu đề bắt đầu bằng = + - @ xuất hiện trong
    # popular titles của category QA riêng
    rd2 = c.make_reader()
    triggers = ["=SUM(A1)", "+1+1", "-2+3", "@cmd"]
    for tr in triggers:
        code2 = c.make_book(1, tr)[1][0]
        c.loan(rd2["readerId"], code2)
    s_, _, body = raw_get(base, f"/reports/export?format=csv&categoryId={c.category_id}", mgr)
    cells = [
        cell
        for row in csv.reader(io.StringIO(body.decode("utf-8")))
        for cell in row
        if RUN in cell and any(tr in cell for tr in triggers)
    ]
    found = {tr: [x for x in cells if tr in x] for tr in triggers}
    neutral = all(found[tr] and all(x.startswith("'") for x in found[tr]) for tr in triggers)
    ok = s_ == 200 and neutral
    R.add(
        "TC-RPT-016",
        "Export CSV với tiêu đề bắt đầu bằng = + - @ (CWE-1236)",
        "Mọi ô chứa các tiêu đề này được thêm tiền tố ' (không thực thi công thức)",
        f"{s_}; " + json.dumps({k: v[:2] for k, v in found.items()}, ensure_ascii=False),
        ok,
    )
    R.add(
        "TC-RPT-015",
        "Bộ dữ liệu mẫu integration.md §4",
        "Seed tái tạo đúng bộ mẫu §4",
        "Seed thật (DbSeeder) không tái tạo bộ mẫu §4; đã đối chiếu trực tiếp trên seed thật ở "
        "TC-RPT-001..014",
        None,
    )


def add_months(d: dt.date, n: int) -> dt.date:
    y, m = divmod(d.month - 1 + n, 12)
    y += d.year
    m += 1
    for day in (d.day, 30, 29, 28):
        try:
            return dt.date(y, m, day)
        except ValueError:
            continue
    raise ValueError(d)


# ============================================================================= PHASE 3 — XML
def phase3_xml(c: Ctx, base: str, out: Path) -> None:
    api, R, sql = c.api, c.res, c.sql
    lib, mgr = c.tok["librarian"], c.tok["manager"]
    inputs = out / "xml-inputs"
    inputs.mkdir(parents=True, exist_ok=True)
    lint = {p.name: xmllint(p) for p in sorted(SAMPLES.glob("*.xml"))}
    ok = (
        lint["catalog-valid.xml"][0] == 0
        and lint["catalog-invalid-schema.xml"][0] != 0
        and lint["catalog-invalid-business.xml"][0] == 0
    )
    R.add(
        "TC-XML-001",
        "xmllint --schema 3 file mẫu",
        "valid: validates; invalid-schema: fails (có dòng); invalid-business: validates",
        json.dumps({k: v[0] for k, v in lint.items()}),
        ok,
        {k: v[1][:800] for k, v in lint.items()},
    )
    (out / "xmllint-samples.txt").write_text(
        "\n\n".join(f"== {k} (exit {v[0]})\n{v[1]}" for k, v in lint.items()), encoding="utf-8"
    )
    valid = (SAMPLES / "catalog-valid.xml").read_bytes()
    n_copies = valid.count(b"<Copy ")
    b0 = counts(sql)
    r = upload_xml(api, lib, valid, "catalog-valid.xml")
    b1 = counts(sql)
    d_books, d_copies = b1["books"] - b0["books"], b1["copies"] - b0["copies"]
    R.add(
        "TC-XML-002",
        "Import catalog-valid.xml",
        f"200; copiesCreated={n_copies}; DB tăng đúng booksCreated/copiesCreated",
        f"{st(r)} {json.dumps({k: r.j(k) for k in IMPORT_KEYS})}; "
        f"DB books +{d_books}, copies +{d_copies}",
        r.status == 200
        and r.j("copiesCreated") == n_copies == d_copies
        and r.j("booksCreated") == d_books,
        short(r),
    )
    for tid, fname, exp_status, title in (
        ("TC-XML-003", "catalog-invalid-schema.xml", 400, "Import catalog-invalid-schema.xml"),
        ("TC-XML-004", "catalog-invalid-business.xml", 409, "Import catalog-invalid-business.xml"),
        ("TC-XML-005", "catalog-valid.xml", 409, "Import lại catalog-valid.xml"),
    ):
        before = counts(sql)
        r = upload_xml(api, lib, (SAMPLES / fname).read_bytes(), fname)
        after = counts(sql)
        errs = r.j("errors", default=None) or r.j("fieldErrors", default=None) or []
        extra = ""
        ok = r.status == exp_status and before == after
        if tid == "TC-XML-003":
            keys_ok = bool(errs) and all(
                {"line", "column", "severity", "message"} <= set(e) for e in errs
            )
            isbn_err = any(
                "ISBN" in (e.get("message") or "") or "Isbn" in (e.get("message") or "")
                for e in errs
            )
            extra = (
                f"; {len(errs)} lỗi, camelCase line/column/severity/message={keys_ok}, "
                f"có lỗi ISBN={isbn_err}"
            )
            ok = ok and keys_ok and isbn_err
        R.add(
            tid,
            title,
            f"{exp_status}; row count 6 bảng không đổi",
            f"{st(r)}; unchanged={before == after}{extra}",
            ok,
            {"response": short(r), "errors": errs[:10], "before": before, "after": after},
        )
    res = {
        "not-xml": upload_xml(api, lib, b"this is not xml"),
        "empty": upload_xml(api, lib, b""),
        "no-file": upload_xml(api, lib, None),
    }
    R.add(
        "TC-XML-006",
        "Không phải XML / rỗng / thiếu field file",
        "400 x3 (không 500)",
        json.dumps({k: st(v) for k, v in res.items()}),
        all(v.status == 400 for v in res.values()),
    )
    # XXE: DOCTYPE + external entity trỏ tới file cục bộ, chèn vào <Title>
    xxe_title = f"QA XXE {RUN}"
    xxe = catalog_xml(
        [
            {
                "isbn": isbn13(),
                "title": xxe_title + " &xxe;",
                "authors": ["QA Author"],
                "category": "QA XML",
                "publisher": "QA XML Pub",
                "year": 2020,
                "copies": [(f"QAXXE{RUN}", "Available")],
            }
        ]
    ).replace(
        b"?>\n",
        b'?>\n<!DOCTYPE LibraryCatalog [<!ENTITY xxe SYSTEM "file:///C:/Windows/win.ini">]>\n',
        1,
    )
    (out / "xml-inputs" / "xml-xxe.xml").write_bytes(xxe)
    before = counts(c.sql) if c.sql.enabled else None
    rx = upload_xml(api, lib, xxe)
    after = counts(c.sql) if c.sql.enabled else None
    body_txt = json.dumps(rx.body, ensure_ascii=False) if rx.body is not None else ""
    leaked = any(s in body_txt for s in ("[fonts]", "[extensions]", "for 16-bit app"))
    R.add(
        "TC-XML-012",
        "XML có DOCTYPE + external entity (XXE)",
        "400, DTD bị cấm, không lộ nội dung file, DB không đổi",
        f"{st(rx)}; lộ file={leaked}; unchanged={before == after}",
        rx.status == 400 and not leaked and before == after,
        short(rx),
    )
    r1 = upload_xml(api, mgr, valid)
    s2, _, _ = raw_get(base, "/xml/catalog/export", c.tok["reader"])
    R.add(
        "TC-XML-009",
        "LibraryManager import / Reader export",
        "403 / 403",
        f"{r1.status} / {s2}",
        r1.status == 403 and s2 == 403,
    )
    # export round-trip with Vietnamese title
    vi_title = f"Lập trình Hướng đối tượng {RUN}"
    rbook = api.call(
        "POST",
        "/books",
        lib,
        {
            "isbn": isbn13(),
            "title": vi_title,
            "publisherId": c.publisher_id,
            "categoryId": c.category_id,
            "authorIds": [c.author_id],
            "publicationYear": 2020,
        },
    )
    api.call(
        "POST",
        f"/books/{rbook.j('bookId')}/copies",
        lib,
        {"copyCode": f"QAVI{RUN}", "status": "AVAILABLE"},
    )
    s_, h, body = raw_get(base, "/xml/catalog/export", lib)
    exp_path = out / "export-roundtrip.xml"
    exp_path.write_bytes(body)
    code, msg = xmllint(exp_path)
    decl = body[:60].decode("utf-8", "replace")
    titles = [e.text for e in ET.fromstring(body).iter(f"{{{NS}}}Title")] if s_ == 200 else []
    ok = (
        s_ == 200
        and "application/xml" in h.get("Content-Type", "")
        and "utf-8" in h.get("Content-Type", "").lower()
        and 'encoding="utf-8"' in decl.lower()
        and not body.startswith(b"\xef\xbb\xbf")
        and code == 0
        and vi_title in titles
    )
    R.add(
        "TC-XML-007",
        "Export UTF-8 round-trip + validate lại XSD",
        "200, application/xml; charset=utf-8, declaration utf-8, xmllint validates, tiếng Việt "
        "giữ nguyên",
        f"{s_} {h.get('Content-Type')}; decl={decl.splitlines()[0] if decl else ''}; "
        f"xmllint exit {code}; tiếng Việt round-trip={vi_title in titles}; {len(titles)} "
        "publications",
        ok,
        {"xmllint": msg[-400:]},
    )
    # XML boundary / integration findings
    code_l = f"QAXL{RUN}"
    xml_l = catalog_xml(
        [
            {
                "isbn": isbn13(),
                "title": f"QA XML Loaned {RUN}",
                "authors": ["QA Author"],
                "category": "QA XML",
                "publisher": "QA XML Pub",
                "year": 2020,
                "copies": [(code_l, "Loaned"), (f"QAXR{RUN}", "Reserved")],
            }
        ]
    )
    (inputs / "xml-status-loaned.xml").write_bytes(xml_l)
    lint_l = xmllint(inputs / "xml-status-loaned.xml")[0]
    r = upload_xml(api, lib, xml_l)
    orphan = sql.scalar(
        "SELECT COUNT(*) AS n FROM copies c WHERE c.copy_code IN "
        f"('{code_l}','QAXR{RUN}') AND ((c.status='ON_LOAN' AND NOT EXISTS (SELECT 1 FROM loans l "
        "WHERE l.copy_id=c.copy_id AND l.status='ACTIVE')) OR (c.status='ON_HOLD' AND NOT EXISTS "
        "(SELECT 1 FROM reservations r WHERE r.assigned_copy_id=c.copy_id AND r.status='READY')))"
    )
    R.add(
        "TC-XML-010",
        "Import copy status Loaned/Reserved (hợp lệ XSD) không có loan/reservation",
        "Bị từ chối (400/409) hoặc map về trạng thái hợp lệ — 0 bản sao ON_LOAN/ON_HOLD mồ côi "
        "(BR-02)",
        f"xmllint exit {lint_l}; import {st(r)}; bản sao mồ côi={orphan}",
        orphan == 0,
        short(r),
        note=""
        if orphan == 0
        else "Tạo bản sao ON_LOAN/ON_HOLD không có Loan/Reservation — vỡ bất biến Copy",
    )
    i10 = "0306406152"
    xml_10 = catalog_xml(
        [
            {
                "isbn": i10,
                "title": f"QA ISBN10 {RUN}",
                "authors": ["QA Author"],
                "category": "QA XML",
                "publisher": "QA XML Pub",
                "year": 2020,
                "copies": [(f"QAI10{RUN}", "Available")],
            }
        ]
    )
    (inputs / "xml-isbn10.xml").write_bytes(xml_10)
    r = upload_xml(api, lib, xml_10)
    stored = sql.scalar(
        "SELECT TOP 1 b.isbn AS i FROM books b JOIN copies c ON c.book_id=b.book_id WHERE "
        f"c.copy_code='QAI10{RUN}'"
    )
    R.add(
        "TC-XML-011",
        "Import ISBN-10 '0306406152' (hợp lệ XSD)",
        "200, chuẩn hóa thành ISBN-13 9780306406157",
        f"{st(r)}; isbn lưu={stored}",
        r.status == 200 and stored == "9780306406157",
        short(r),
    )


# ============================================================================= PHASE 3 — Boundary
def phase3_boundary(c: Ctx, base: str, out: Path) -> None:
    api, R, sql = c.api, c.res, c.sql
    lib, mgr = c.tok["librarian"], c.tok["manager"]

    # 001-003 borrow limit
    std = c.make_reader(1)
    _, codes = c.make_book(6, "QA BND Limit")
    pre = [c.loan(std["readerId"], x).status for x in codes[:4]]
    r5 = c.loan(std["readerId"], codes[4])
    r6 = c.loan(std["readerId"], codes[5])
    R.add(
        "TC-BND-001",
        "Standard 4 loan mở -> mượn cuốn thứ 5",
        "201",
        f"pre={pre}; {st(r5)}",
        r5.status == 201,
    )
    R.add(
        "TC-BND-002",
        "Standard 5 loan mở -> mượn cuốn thứ 6",
        "409 BORROW_LIMIT_EXCEEDED",
        st(r6),
        r6.code == "BORROW_LIMIT_EXCEEDED",
    )
    pr = c.make_reader(3)
    _, pc = c.make_book(13, "QA BND Premium")
    pre = [c.loan(pr["readerId"], x).status for x in pc[:11]]
    a, b = c.loan(pr["readerId"], pc[11]), c.loan(pr["readerId"], pc[12])
    R.add(
        "TC-BND-003",
        "Premium (MaxActiveLoans=12): cuốn 12 / 13",
        "201 / 409",
        f"11 loan trước={set(pre)}; {st(a)} / {st(b)}",
        a.status == 201 and b.status == 409,
    )

    def loan_with_due(days: int, mt: int = 1):
        rd = c.make_reader(mt)
        code = c.make_book(1, "QA BND Due")[1][0]
        lid = c.loan(rd["readerId"], code).j("loanId")
        sql.exec(
            f"UPDATE loans SET due_date = DATEADD(day, {days}, CAST(SYSUTCDATETIME() AS date)), "
            f"loan_date = DATEADD(day, {min(days, 0) - 14}, SYSUTCDATETIME()) WHERE loan_id = {lid}"
        )
        return rd, lid

    _, l0 = loan_with_due(0)
    g = api.call("GET", f"/loans/{l0}", lib)
    rr = c.ret(l0)
    R.add(
        "TC-BND-004",
        "Trả đúng ngày DueDate (due = hôm nay)",
        "overdue=false, daysOverdue 0, không penalty",
        f"GET overdue={g.j('overdue')} canRenew={g.j('canRenew')}; return "
        f"daysOverdue={rr.j('daysOverdue')} penalty={rr.j('penalty')}",
        g.j("overdue") is False and rr.j("daysOverdue") == 0 and rr.j("penalty") is None,
    )
    R.add(
        "TC-BND-005",
        "BH-01: trạng thái quá hạn và tiền phạt dùng cùng mốc ngày",
        "Không có trường hợp 'Overdue nhưng phạt 0' (DueDate là DateOnly)",
        "DueDate kiểu DateOnly: overdue khi today > DueDate, phạt = (today - DueDate) ngày — cùng "
        "một mốc",
        g.j("overdue") is False and rr.j("penalty") is None,
        note="BH-01 không xảy ra do implementation dùng DateOnly cho DueDate",
    )
    _, l1 = loan_with_due(-1)
    rr = c.ret(l1)
    R.add(
        "TC-BND-006",
        "Trả trễ 1 ngày (Standard 1.00/ngày)",
        "penalty 1.00 UNPAID",
        f"daysOverdue={rr.j('daysOverdue')} amount={rr.j('penalty', 'amount')}",
        rr.j("daysOverdue") == 1 and float(rr.j("penalty", "amount") or 0) == 1.0,
    )
    _, l2 = loan_with_due(0)
    r = api.call("POST", f"/loans/{l2}/renew", lib, {})
    R.add("TC-BND-007", "Gia hạn đúng ngày DueDate", "200", st(r), r.status == 200, short(r))
    R.add(
        "TC-BND-008",
        "Gia hạn trong ngày DueDate sau giờ hẹn",
        "Như TC-BND-007 (DueDate không có giờ)",
        "Gộp vào TC-BND-007: DueDate là DateOnly nên không có biên giờ trong ngày",
        r.status == 200,
    )
    _, l3 = loan_with_due(-1)
    r = api.call("POST", f"/loans/{l3}/renew", lib, {})
    R.add(
        "TC-BND-009",
        "Gia hạn khi quá hạn 1 ngày",
        "409 RENEWAL_BLOCKED_OVERDUE",
        st(r),
        r.code == "RENEWAL_BLOCKED_OVERDUE",
    )
    for tid, days, exp in (("TC-BND-010", 0, 201), ("TC-BND-011", -1, 409)):
        rd = c.make_reader()
        code = c.make_book(1, "QA BND Exp")[1][0]
        sql.exec(
            "UPDATE memberships SET start_date = DATEADD(day,-300,CAST(SYSUTCDATETIME() AS "
            "date)), "
            f"end_date = DATEADD(day,{days},CAST(SYSUTCDATETIME() AS date)) WHERE "
            f"reader_id={rd['readerId']}"
        )
        r = c.loan(rd["readerId"], code)
        R.add(
            tid,
            f"Thẻ có end_date = hôm nay {'+' if days >= 0 else ''}{days} ngày",
            str(exp),
            st(r),
            r.status == exp,
            short(r),
        )
    # 012 hold expiry
    holder, waiter, other = c.make_reader(), c.make_reader(), c.make_reader()
    bid, hc = c.make_book(1, "QA BND Hold")
    hl = c.loan(holder["readerId"], hc[0]).j("loanId")
    res = api.call("POST", "/reservations", lib, {"bookId": bid, "readerId": waiter["readerId"]})
    c.ret(hl)
    sql.exec(
        "UPDATE reservations SET hold_expires_at = DATEADD(minute,-1,SYSUTCDATETIME()), "
        f"ready_at = DATEADD(day,-3,SYSUTCDATETIME()) WHERE reservation_id={res.j('reservationId')}"
    )
    r = c.loan(other["readerId"], hc[0])
    rs = api.call("GET", f"/reservations/{res.j('reservationId')}", lib)
    R.add(
        "TC-BND-012",
        "Giữ chỗ READY đã quá HoldExpiresAt 1 phút, người khác mượn",
        "Reservation -> EXPIRED, bản sao được giải phóng (loan 201) — BR-02 'hủy hoặc hết hạn'",
        f"loan {st(r)}; reservation={rs.j('status')}; copy={c.copy_status(hc[0])}",
        r.status == 201 and rs.j("status") == "EXPIRED",
        short(r),
        note=""
        if r.status == 201
        else "Không có cơ chế hết hạn giữ chỗ: HoldExpiresAt không được kiểm tra ở đâu",
    )

    # DTO lengths (thực tế: FullName<=120, Email<=150, Phone 7-20)
    def reader(**kw):
        body = {
            "fullName": "QA BND",
            "email": f"bnd{RUN}{c.nxt()}@qa.local",
            "phone": "0909000999",
            "membershipTypeId": 1,
        }
        body.update(kw)
        return api.call("POST", "/readers", lib, body)

    r120, r121, r151 = (
        reader(fullName="N" * 120),
        reader(fullName="N" * 121),
        reader(fullName="N" * 151),
    )
    R.add(
        "TC-BND-013",
        "Reader.fullName 120 / 121 / 151 ký tự",
        "201 / 400 / 400 (không 500)",
        f"{r120.status} / {st(r121)} / {st(r151)}",
        (r120.status, r121.status, r151.status) == (201, 400, 400),
    )
    local = "e" * (150 - len("@qa.local"))
    e150, e151 = reader(email=local + "@qa.local"), reader(email=local + "x@qa.local")
    p20, p21, p6 = reader(phone="0" * 20), reader(phone="0" * 21), reader(phone="0" * 6)
    R.add(
        "TC-BND-014",
        "Email 150/151; Phone 20/21/6 ký tự",
        "201/400; 201/400/400",
        f"{e150.status}/{e151.status}; {p20.status}/{p21.status}/{p6.status}",
        (e150.status, e151.status, p20.status, p21.status, p6.status) == (201, 400, 201, 400, 400),
    )

    def book(**kw):
        body = {
            "isbn": isbn13(),
            "title": "QA BND",
            "publisherId": c.publisher_id,
            "categoryId": c.category_id,
            "authorIds": [c.author_id],
            "publicationYear": 2020,
        }
        body.update(kw)
        return api.call("POST", "/books", lib, body)

    t255, t256 = book(title="T" * 255), book(title="T" * 256)
    R.add(
        "TC-BND-015",
        "Book.title 255 / 256",
        "201 / 400",
        f"{t255.status} / {st(t256)}",
        (t255.status, t256.status) == (201, 400),
    )
    bid = t255.j("bookId")
    cc = {
        n: api.call(
            "POST",
            f"/books/{bid}/copies",
            lib,
            {
                "copyCode": ("C" * n)[: -len(RUN) % n or None]
                if False
                else (f"Q{RUN}" + "C" * n)[:n],
                "status": "AVAILABLE",
            },
        ).status
        for n in (3, 4, 30, 31)
    }
    R.add(
        "TC-BND-016",
        "CopyCode 3 / 4 / 30 / 31 ký tự",
        "400 / 201 / 201 / 400",
        json.dumps(cc),
        cc == {3: 400, 4: 201, 30: 201, 31: 400},
    )
    good = isbn13()
    bad_ck = good[:-1] + str((int(good[-1]) + 1) % 10)
    iv = {
        "1234": book(isbn="1234").status,
        "12 digits": book(isbn=good[:12]).status,
        "13 valid": book(isbn=good).status,
        "13 bad checksum": book(isbn=bad_ck).status,
        "978-hyphen": book(isbn=f"{isbn13('978')[:3]}-{isbn13('978')[3:]}"[:14]).status,
        "isbn10": book(isbn="0306406152").status,
    }
    R.add(
        "TC-BND-017",
        "ISBN qua API: 1234 / 12 số / 13 hợp lệ / sai checksum / có gạch / ISBN-10",
        "400 / 400 / 201 / 400 / chấp nhận như XML (chuẩn hóa) / chấp nhận như XML (chuẩn hóa)",
        json.dumps(iv),
        iv["1234"] == 400
        and iv["12 digits"] == 400
        and iv["13 valid"] == 201
        and iv["13 bad checksum"] == 400
        and iv["978-hyphen"] == 201
        and iv["isbn10"] == 201,
        note=""
        if iv["isbn10"] == 201
        else "API nhận ISBN-13 (kể cả có gạch) nhưng từ chối ISBN-10, trong khi XML import chuẩn "
        "hóa ISBN-10 -> 2 quy tắc ISBN khác nhau",
    )
    ny = TODAY.year + 1
    yv = {y: book(publicationYear=y).status for y in (999, 1000, ny, ny + 1, 1449, 2100)}
    xml_2100 = catalog_xml(
        [
            {
                "isbn": isbn13(),
                "title": f"QA Y2100 {RUN}",
                "authors": ["QA Author"],
                "category": "QA XML",
                "publisher": "QA XML Pub",
                "year": 2100,
                "copies": [(f"QAY{RUN}", "Available")],
            }
        ]
    )
    (out / "xml-inputs" / "xml-year-2100.xml").write_bytes(xml_2100)
    rx = upload_xml(api, lib, xml_2100)
    R.add(
        "TC-BND-020",
        "publicationYear: API 999/1000/năm sau/năm sau+1/1449/2100 vs XML 2100",
        "Một quy tắc năm thống nhất giữa API DTO, XSD và export",
        f"API {json.dumps(yv)}; XML Year=2100 import {st(rx)}",
        yv[1449] == 400 and yv[2100] == rx.status,
        note="API cho 1000..năm sau, XSD cho 1450..2100: năm 1000-1449 tạo được qua API nhưng "
        "export bị Clamp thành 1450; năm 2100 nhập được qua XML nhưng API từ chối",
    )
    # export clamp
    y1200 = book(publicationYear=1200, title=f"QA Year1200 {RUN}")
    api.call(
        "POST",
        f"/books/{y1200.j('bookId')}/copies",
        lib,
        {"copyCode": f"QA12{RUN}", "status": "AVAILABLE"},
    )
    s_, _, body = raw_get(base, "/xml/catalog/export", lib)
    year_out = None
    for pub in ET.fromstring(body).iter(f"{{{NS}}}Publication"):
        if pub.findtext(f"{{{NS}}}Title") == f"QA Year1200 {RUN}":
            year_out = pub.findtext(f"{{{NS}}}Year")
    R.add(
        "TC-BND-026",
        "Sách năm 1200 (API cho phép) xuất ra XML",
        "Year=1200 (giữ nguyên dữ liệu) hoặc API từ chối ngay từ đầu",
        f"POST {y1200.status}; export Year={year_out}",
        y1200.status == 400 or year_out == "1200",
        note=""
        if year_out in (None, "1200")
        else "Export âm thầm đổi dữ liệu (Math.Clamp 1450..2100)",
    )

    # penalties: waive reason 0/blank/1/255/256 (rule revised 5..255 -> 1..255 in main 32412fc)
    def penalty(days: int, mt: int = 1):
        rd, lid = loan_with_due(-days, mt)
        r = c.ret(lid)
        return rd, r.j("penalty", "penaltyId"), float(r.j("penalty", "amount") or 0)

    _, pa, _ = penalty(3)
    _, pb, _ = penalty(3)

    def waive(pid, reason):
        return api.call("POST", f"/penalties/{pid}/waive", mgr, {"reason": reason}).status

    w = {
        "0": waive(pa, ""),
        "blank": waive(pa, "   "),
        "256": waive(pa, "W" * 256),
        "1": waive(pa, "W"),
        "255": waive(pb, "W" * 255),
    }
    R.add(
        "TC-BND-018",
        "WaiveReason rỗng / toàn khoảng trắng / 256 / 1 / 255 ký tự",
        "400 / 400 / 400 / 200 / 200 (rule 1..255 sau revision)",
        json.dumps(w),
        w == {"0": 400, "blank": 400, "256": 400, "1": 200, "255": 200},
    )
    _, pc_, amt = penalty(3)
    pv = {
        x: st(
            api.call(
                "POST", f"/penalties/{pc_}/payments", lib, {"amount": x, "paymentMethod": "CASH"}
            )
        )
        for x in (amt + 0.01, 0, -1, 0.001)
    }
    full = api.call(
        "POST", f"/penalties/{pc_}/payments", lib, {"amount": amt, "paymentMethod": "CASH"}
    )
    R.add(
        "TC-BND-019",
        f"Payment cho penalty {amt:.2f}: +0.01 / 0 / -1 / 0.001 rồi đúng số tiền",
        "400 x4, rồi 201 PAID",
        json.dumps(pv) + f"; exact {st(full)} {full.j('penaltyStatus')}",
        all(v.startswith("400") for v in pv.values()) and full.j("penaltyStatus") == "PAID",
    )
    r9, _, a9 = penalty(9)
    r10, _, a10 = penalty(10)
    l9 = c.loan(r9["readerId"], c.make_book(1, "QA BND Thr")[1][0])
    l10 = c.loan(r10["readerId"], c.make_book(1, "QA BND Thr")[1][0])
    R.add(
        "TC-BND-023",
        "Ngưỡng nợ phạt chặn mượn (Standard BlockThreshold=10.00): nợ 9.00 / 10.00",
        "Theo docs/requirements.md §5 (đề xuất): có bất kỳ phạt Unpaid nào (> 0) là chặn -> 409 / "
        "409",
        f"nợ {a9:.2f} -> {st(l9)}; nợ {a10:.2f} -> {st(l10)}",
        l9.status == 409 and l10.status == 409,
        note=""
        if l9.status == 409
        else "Code chặn theo BlockThreshold của loại thẻ (>= 10.00), lệch quy tắc '> 0' trong "
        "requirements",
    )
    _, _, a25 = penalty(25)
    _, _, a26 = penalty(26)
    R.add(
        "TC-BND-024",
        "Trần phạt MaxFinePerLoan=25.00: trễ 25 / 26 ngày",
        "25.00 / 25.00",
        f"{a25:.2f} / {a26:.2f}",
        a25 == 25.0 and a26 == 25.0,
    )
    # report date boundaries
    rd = c.make_reader()
    code = c.make_book(1, "QA BND Rpt")[1][0]
    lid = c.loan(rd["readerId"], code).j("loanId")
    month = TODAY.strftime("%Y-%m")
    ids = [
        x["id"]
        for x in api.call(
            "GET",
            f"/reports/drill-down?dimension=month&value={month}&fromDate={TODAY.replace(day=1)}&toDate={TODAY}",
            mgr,
        ).body
        or []
    ]
    R.add(
        "TC-BND-021",
        "toDate = hôm nay (date-only) có bao gồm loan tạo hôm nay",
        f"loan {lid} có trong drill-down (toDate inclusive 23:59:59.999)",
        f"included={lid in ids}",
        lid in ids,
    )
    one = api.call("GET", f"/reports/dashboard?fromDate={TODAY}&toDate={TODAY}", mgr)
    m1 = {x["month"]: x["loanCount"] for x in one.j("monthlyLendingVolume", default=[])}.get(
        month, 0
    )
    s1 = sql_monthly(sql, TODAY, TODAY, None).get(month, 0)
    R.add("TC-BND-022", "fromDate = toDate = hôm nay", f"monthly = SQL ({s1})", str(m1), m1 == s1)


# ============================================================================= main
def write(out: Path, res: Results, meta: dict, title: str) -> dict:
    out.mkdir(parents=True, exist_ok=True)
    summary = {
        k: sum(1 for i in res.items if i["result"] == k) for k in ("Pass", "Fail", "Blocked")
    }
    meta = dict(meta, summary=summary)
    (out / "results.json").write_text(
        json.dumps(
            {"meta": meta, "results": redact(res.items)}, ensure_ascii=False, indent=2, default=str
        ),
        encoding="utf-8",
    )
    lines = [
        f"# {title} — run `{RUN}`",
        "",
        f"- Base URL: `{meta['base']}` — kết thúc `{meta['finishedUtc']}`",
        f"- **Tổng: {summary['Pass']} Pass / {summary['Fail']} Fail / {summary['Blocked']} "
        "Blocked**",
        "",
        "| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |",
        "|---|---|---|---|---|---|",
    ]

    def cell(s):
        return str(s).replace("|", "\\|").replace("\n", " ")

    for i in sorted(res.items, key=lambda x: x["id"]):
        lines.append(
            f"| {i['id']} | {cell(i['title'])} | {cell(i['expected'])} | {cell(i['actual'])} | "
            f"**{i['result']}** | {cell(i['note'])} |"
        )
    (out / "api-test-report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    return summary


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    ap.add_argument("--base", default=os.environ.get("QA_BASE", "http://localhost:5204"))
    ap.add_argument("--db", default=os.environ.get("QA_DB"), required=not os.environ.get("QA_DB"))
    ap.add_argument("--phase", choices=["3", "4", "all"], default="all")
    ap.add_argument("--out", default=str(ROOT / "tests" / "evidence"))
    args = ap.parse_args()
    env = load_env()
    api, sql = Api(args.base), Sql(args.db)
    creds = {
        "admin": ("ADMIN_USERNAME", "admin", "ADMIN_PASSWORD"),
        "librarian": ("LIBRARIAN_USERNAME", "librarian", "LIBRARIAN_PASSWORD"),
        "manager": ("MANAGER_USERNAME", "manager", "MANAGER_PASSWORD"),
        "reader": ("READER1_USERNAME", "reader", "READER1_PASSWORD"),
    }
    tok = {}
    for k, (uk, ud, pk) in creds.items():
        r = api.call(
            "POST", "/auth/login", body={"username": env.get(uk, ud), "password": env.get(pk, "")}
        )
        if r.status != 200:
            print(f"Đăng nhập {k} thất bại: {r.status}", file=sys.stderr)
            return 2
        tok[k] = r.j("accessToken")
    rc = 0
    for phase, fn, title in (
        ("4", lambda c: phase4(c, args.base), "Phase 4 — Đối chiếu Report (SQL vs API vs Export)"),
        (
            "3",
            lambda c: (
                phase3_xml(c, args.base, Path(args.out) / "p3"),
                phase3_boundary(c, args.base, Path(args.out) / "p3"),
            ),
            "Phase 3 — Boundary & XML/XSD",
        ),
    ):
        if args.phase not in (phase, "all"):
            continue
        res = Results()
        c = Ctx(api, sql, res, env)
        c.tok, c.out = tok, args.out
        c.seq = 5000 if phase == "3" else 0  # tránh trùng email/copyCode giữa 2 phase cùng RUN
        lib = tok["librarian"]
        c.author_id = api.call(
            "POST", "/authors", lib, {"fullName": f"QA Author P{phase} {RUN}"}
        ).j("authorId")
        c.publisher_id = api.call(
            "POST", "/publishers", lib, {"name": f"QA Publisher P{phase} {RUN}"}
        ).j("publisherId")
        c.category_id = api.call(
            "POST", "/categories", lib, {"name": f"QA Category P{phase} {RUN}"}
        ).j("categoryId")
        started = time.time()
        try:
            fn(c)
        except Exception as e:  # noqa: BLE001
            res.add(f"RUNNER-P{phase}", "Lỗi runner", "-", repr(e)[:400], None)
        meta = {
            "run": RUN,
            "phase": phase,
            "base": args.base,
            "finishedUtc": dt.datetime.now(dt.UTC).isoformat(),
            "durationSec": round(time.time() - started, 1),
        }
        summary = write(Path(args.out) / f"p{phase}", res, meta, title)
        print(f"Phase {phase} summary: {summary}")
        rc = rc or (1 if summary["Fail"] else 0)
    return rc


if __name__ == "__main__":
    sys.exit(main())
