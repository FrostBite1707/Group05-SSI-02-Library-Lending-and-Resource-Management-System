#!/usr/bin/env python3
"""TV4 Phase 2 — API, Business Rule, Concurrency & State-Invariant test runner (SSI-02).

Chạy các test case trong tests/evidence/test-plan.md trên Backend THẬT và ghi bằng chứng:
  - tests/evidence/p2/results.json      (mọi request/response rút gọn + kết luận từng case)
  - tests/evidence/p2/api-test-report.md (bảng tổng hợp Pass/Fail)

Chỉ dùng thư viện chuẩn Python 3.10+. Kiểm tra DB qua PowerShell + System.Data.SqlClient
(chạy được với SQL Server LocalDB trên Windows); dùng --no-sql để bỏ qua các bước cần SQL.

Ví dụ:
  python tests/api-collection/run_api_tests.py --base http://localhost:5204 \
      --db "Server=(localdb)\\mssqllocaldb;Database=<QA_DB>;Integrated Security=True"

Mật khẩu demo đọc từ biến môi trường (ADMIN_PASSWORD, LIBRARIAN_PASSWORD, MANAGER_PASSWORD,
READER_PASSWORD) hoặc từ tests/api-collection/.env; KHÔNG hardcode mật khẩu trong file này.
Runner tự tạo dữ liệu riêng (sách/bản sao/độc giả có hậu tố RUN) nên chạy lại nhiều lần được,
nhưng KHÔNG chạy trên DB production.
"""

from __future__ import annotations

import argparse
import base64
import datetime as dt
import hashlib
import hmac
import json
import os
import random
import string
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request
from functools import partial
from pathlib import Path

HERE = Path(__file__).resolve().parent
EVIDENCE_DIR = HERE.parent / "evidence" / "p2"
RUN = dt.datetime.now(dt.UTC).strftime("%m%d%H%M%S")


# ----------------------------------------------------------------------------- config
def load_env() -> dict[str, str]:
    env: dict[str, str] = {}
    env_file = HERE / ".env"
    if env_file.exists():
        for line in env_file.read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if line and not line.startswith("#") and "=" in line:
                k, v = line.split("=", 1)
                env[k.strip()] = v.strip()
    env.update(
        {k: v for k, v in os.environ.items() if k.endswith("_PASSWORD") or k.endswith("_USERNAME")}
    )
    return env


# ----------------------------------------------------------------------------- http
class Resp:
    def __init__(self, status: int, body, headers: dict[str, str]):
        self.status = status
        self.body = body
        self.headers = headers

    def j(self, *path, default=None):
        cur = self.body
        for p in path:
            if isinstance(cur, dict) and p in cur:
                cur = cur[p]
            elif isinstance(cur, list) and isinstance(p, int) and -len(cur) <= p < len(cur):
                cur = cur[p]
            else:
                return default
        return cur

    @property
    def code(self):
        return self.j("code")


class Api:
    def __init__(self, base: str):
        self.base = base.rstrip("/")
        self.log: list[dict] = []
        self.lock = threading.Lock()

    def call(
        self,
        method: str,
        path: str,
        token: str | None = None,
        body=None,
        raw: bytes | None = None,
        ctype: str = "application/json",
        root: bool = False,
    ) -> Resp:
        url = (self.base if root else self.base + "/api") + path
        data = raw if raw is not None else (json.dumps(body).encode() if body is not None else None)
        headers = {"Accept": "application/json"}
        if data is not None:
            headers["Content-Type"] = ctype
        if token:
            headers["Authorization"] = "Bearer " + token
        req = urllib.request.Request(url, data=data, method=method, headers=headers)
        try:
            with urllib.request.urlopen(req, timeout=60) as r:
                status, text, hdrs = r.status, r.read(), dict(r.headers)
        except urllib.error.HTTPError as e:
            status, text, hdrs = e.code, e.read(), dict(e.headers)
        try:
            parsed = json.loads(text) if text else None
        except ValueError:
            parsed = text.decode("utf-8", "replace")[:500]
        with self.lock:
            self.log.append({"method": method, "path": path, "status": status})
        return Resp(status, parsed, hdrs)


# ----------------------------------------------------------------------------- sql
class Sql:
    PS = (
        "$q=[Console]::In.ReadToEnd();"
        "$c=New-Object System.Data.SqlClient.SqlConnection($env:QA_DB);$c.Open();"
        "$cmd=$c.CreateCommand();$cmd.CommandText=$q;$r=$cmd.ExecuteReader();$rows=@();"
        "while($r.Read()){$o=[ordered]@{};for($i=0;$i -lt $r.FieldCount;$i++){"
        "$v=$r.GetValue($i);if($v -is [DBNull]){$v=$null}elseif($v -is "
        "[datetime]){$v=$v.ToString('o')}"
        "$o[$r.GetName($i)]=$v};$rows+=,([pscustomobject]$o)};$c.Close();"
        "ConvertTo-Json -InputObject @($rows) -Compress -Depth 3"
    )

    def __init__(self, conn: str | None):
        self.conn = conn

    @property
    def enabled(self) -> bool:
        return bool(self.conn)

    def q(self, query: str) -> list[dict]:
        if not self.conn:
            raise RuntimeError("SQL disabled")
        env = dict(os.environ, QA_DB=self.conn)
        out = subprocess.run(
            ["powershell", "-NoProfile", "-Command", self.PS],
            input=query,
            env=env,
            capture_output=True,
            text=True,
            timeout=120,
        )
        if out.returncode != 0:
            raise RuntimeError(out.stderr.strip()[:400])
        txt = out.stdout.strip()
        return json.loads(txt) if txt else []

    def scalar(self, query: str):
        rows = self.q(query)
        return next(iter(rows[0].values())) if rows else None

    def exec(self, statement: str) -> None:
        self.q(statement + "; SELECT @@ROWCOUNT AS n")


# ----------------------------------------------------------------------------- results
class Results:
    def __init__(self):
        self.items: list[dict] = []

    def add(
        self,
        tid: str,
        title: str,
        expected: str,
        actual: str,
        ok: bool | None,
        evidence=None,
        note: str = "",
    ):
        verdict = "Pass" if ok is True else ("Fail" if ok is False else "Blocked")
        self.items.append(
            {
                "id": tid,
                "title": title,
                "expected": expected,
                "actual": actual,
                "result": verdict,
                "note": note,
                "evidence": evidence,
            }
        )
        mark = {"Pass": "PASS", "Fail": "FAIL", "Blocked": "SKIP"}[verdict]
        print(
            f"[{mark}] {tid} {title} | expected: {expected} | actual: {actual}"
            + (f" | {note}" if note else "")
        )


SECRET_KEYS = ("token", "password", "secret")


def redact(obj):
    """Che mọi giá trị có khóa chứa token/password/secret trước khi ghi evidence."""
    if isinstance(obj, dict):
        return {
            k: "<REDACTED>" if any(s in k.lower() for s in SECRET_KEYS) else redact(v)
            for k, v in obj.items()
        }
    if isinstance(obj, list):
        return [redact(v) for v in obj]
    return obj


def short(resp: Resp) -> dict:
    b = redact(resp.body)
    if isinstance(b, dict):
        keep = {k: b[k] for k in ("status", "code", "message", "fieldErrors") if k in b}
        b = keep or {k: b[k] for k in list(b)[:8]}
    elif isinstance(b, list):
        b = {"listLength": len(b)}
    return {"status": resp.status, "body": b}


def st(resp: Resp) -> str:
    return f"{resp.status}" + (f" {resp.code}" if resp.code else "")


# ----------------------------------------------------------------------------- helpers
def isbn13(prefix: str = "979") -> str:
    body = prefix + "".join(random.choice(string.digits) for _ in range(9))
    total = sum((1 if i % 2 == 0 else 3) * int(d) for i, d in enumerate(body))
    return body + str((10 - total % 10) % 10)


def forged_jwt(secret: str, role: str = "ADMINISTRATOR") -> str:
    def b64(d: bytes) -> str:
        return base64.urlsafe_b64encode(d).rstrip(b"=").decode()

    header = b64(json.dumps({"alg": "HS256", "typ": "JWT"}).encode())
    now = int(time.time())
    payload = b64(
        json.dumps(
            {
                "sub": "1",
                "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier": "1",
                "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": role,
                "iss": "LibraryManagementApi",
                "aud": "LibraryManagementClient",
                "iat": now,
                "exp": now + 3600,
            }
        ).encode()
    )
    sig = b64(hmac.new(secret.encode(), f"{header}.{payload}".encode(), hashlib.sha256).digest())
    return f"{header}.{payload}.{sig}"


def parallel(fns) -> list:
    barrier = threading.Barrier(len(fns))
    out = [None] * len(fns)

    def run(i, fn):
        barrier.wait()
        out[i] = fn()

    threads = [threading.Thread(target=run, args=(i, f)) for i, f in enumerate(fns)]
    for t in threads:
        t.start()
    for t in threads:
        t.join()
    return out


class Ctx:
    """Dữ liệu dùng chung cho cả lần chạy (tokens, danh mục QA)."""

    def __init__(self, api: Api, sql: Sql, res: Results, env: dict[str, str]):
        self.api, self.sql, self.res, self.env = api, sql, res, env
        self.tok: dict[str, str] = {}
        self.me: dict[str, dict] = {}
        self.seq = 0
        self.code_book: dict[str, int] = {}
        self.fixtures: dict = {}

    def nxt(self) -> int:
        self.seq += 1
        return self.seq

    # --- fixtures -----------------------------------------------------------
    def make_book(self, copies: int = 1, title: str = "QA Book") -> tuple[int, list[str]]:
        lib = self.tok["librarian"]
        r = self.api.call(
            "POST",
            "/books",
            lib,
            {
                "isbn": isbn13(),
                "title": f"{title} {RUN}-{self.nxt()}",
                "publisherId": self.publisher_id,
                "categoryId": self.category_id,
                "authorIds": [self.author_id],
                "publicationYear": 2020,
                "language": "en",
            },
        )
        assert r.status == 201, f"fixture book failed: {r.status} {r.body}"
        book_id = r.j("bookId")
        codes = []
        for _ in range(copies):
            code = f"QA{RUN}-{self.nxt():03d}"
            c = self.api.call(
                "POST", f"/books/{book_id}/copies", lib, {"copyCode": code, "status": "AVAILABLE"}
            )
            assert c.status == 201, f"fixture copy failed: {c.status} {c.body}"
            codes.append(code)
            self.code_book[code] = book_id
        return book_id, codes

    def make_reader(self, membership_type_id: int = 1, login: bool = False) -> dict:
        n = self.nxt()
        body = {
            "fullName": f"QA Reader {RUN}-{n}",
            "email": f"qa{RUN}{n}@qa.local",
            "phone": "0900000999",
            "membershipTypeId": membership_type_id,
        }
        pwd = None
        if login:
            pwd = (
                "Qa@"
                + "".join(random.choice(string.ascii_letters + string.digits) for _ in range(10))
                + "1a"
            )
            body.update({"createLoginAccount": True, "username": f"qa{RUN}{n}", "password": pwd})
        r = self.api.call("POST", "/readers", self.tok["librarian"], body)
        assert r.status == 201, f"fixture reader failed: {r.status} {r.body}"
        out = {"readerId": r.j("readerId"), "cardNumber": r.j("cardNumber")}
        if login:
            lr = self.api.call(
                "POST", "/auth/login", body={"username": body["username"], "password": pwd}
            )
            out["token"] = lr.j("accessToken")
            out["password"] = pwd
        return out

    def loan(
        self, reader_id: int, code: str, token: str | None = None, reservation_id: int | None = None
    ) -> Resp:
        body = {"readerId": reader_id, "copyCode": code}
        if reservation_id:
            body["reservationId"] = reservation_id
        return self.api.call("POST", "/loans", token or self.tok["librarian"], body)

    def ret(self, loan_id: int, cond: str = "GOOD") -> Resp:
        return self.api.call(
            "POST", f"/loans/{loan_id}/return", self.tok["librarian"], {"conditionOnReturn": cond}
        )

    def _copy(self, code: str) -> dict:
        r = self.api.call(
            "GET", f"/copies?bookId={self.code_book[code]}&size=100", self.tok["librarian"]
        )
        for it in r.j("items", default=[]) or []:
            if it.get("copyCode") == code:
                return it
        return {}

    def copy_status(self, code: str) -> str | None:
        return self._copy(code).get("status")

    def copy_id(self, code: str) -> int:
        return self._copy(code)["copyId"]

    def set_due(self, loan_id: int, days_from_today: int) -> None:
        self.sql.exec(
            f"UPDATE loans SET due_date = DATEADD(day, {days_from_today}, CAST(SYSUTCDATETIME() "
            "AS date)), "
            f"loan_date = DATEADD(day, {min(days_from_today, 0) - 14}, SYSUTCDATETIME()) WHERE "
            f"loan_id = {loan_id}"
        )


# ============================================================================= test groups
def t_smoke(c: Ctx):
    api, R = c.api, c.res
    r = api.call("GET", "/health", root=True)
    R.add(
        "TC-SMK-001",
        "GET /health",
        "200 Healthy",
        f"{r.status} {r.j('status')}/{r.j('database')}",
        r.status == 200 and r.j("database") == "Connected",
        short(r),
    )
    r = api.call("GET", "/swagger/index.html", root=True)
    R.add("TC-SMK-002", "Swagger UI", "200", str(r.status), r.status == 200)
    if c.sql.enabled:
        n = c.sql.scalar("SELECT COUNT(*) AS n FROM __EFMigrationsHistory")
        R.add(
            "TC-SMK-003", "__EFMigrationsHistory", ">= 1 migration", f"{n} migration", (n or 0) >= 1
        )
        tables = c.sql.scalar(
            "SELECT COUNT(*) AS n FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE' "
            "AND TABLE_NAME <> '__EFMigrationsHistory'"
        )
        idx = c.sql.q(
            "SELECT i.name, i.filter_definition FROM sys.indexes i JOIN sys.tables t ON "
            "t.object_id=i.object_id "
            "WHERE t.name IN ('loans','returns','payments') AND i.is_unique=1 AND "
            "i.is_primary_key=0"
        )
        has_hist = c.sql.scalar(
            "SELECT COUNT(*) AS n FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME LIKE "
            "'%status_histor%' "
            "OR TABLE_NAME LIKE '%StatusHistor%'"
        )
        loans_open = any(
            "loans" in (i.get("filter_definition") or "")
            or "status" in (i.get("filter_definition") or "")
            for i in idx
            if "copy" in i["name"].lower()
        )
        R.add(
            "TC-SMK-004",
            "Schema: bảng, filtered unique index, LoanStatusHistory",
            ">=15 bảng; filtered unique loans(copy_id); unique returns(loan_id); có bảng "
            "LoanStatusHistory",
            f"{tables} bảng; index={[i['name'] for i in idx]}; bảng status history={has_hist}",
            tables >= 15 and loans_open and has_hist > 0,
            idx,
            note="" if has_hist else "KHÔNG có bảng LoanStatusHistory (REQ-HIST)",
        )
        bad = {
            "renewal_last_vs_due": c.sql.scalar(
                "SELECT COUNT(*) AS n FROM loans l CROSS APPLY (SELECT TOP 1 new_due_date FROM "
                "renewals r "
                "WHERE r.loan_id=l.loan_id ORDER BY renewal_number DESC) x WHERE x.new_due_date "
                "<> l.due_date"
            ),
            "renewal_count_mismatch": c.sql.scalar(
                "SELECT COUNT(*) AS n FROM loans l WHERE l.renewal_count <> (SELECT COUNT(*) FROM "
                "renewals r WHERE r.loan_id=l.loan_id)"
            ),
            "on_loan_without_active_loan": c.sql.scalar(
                "SELECT COUNT(*) AS n FROM copies c WHERE c.status='ON_LOAN' AND NOT EXISTS "
                "(SELECT 1 FROM loans l WHERE l.copy_id=c.copy_id AND l.status='ACTIVE')"
            ),
            "on_hold_without_ready_reservation": c.sql.scalar(
                "SELECT COUNT(*) AS n FROM copies c WHERE c.status='ON_HOLD' AND NOT EXISTS "
                "(SELECT 1 FROM reservations r WHERE r.assigned_copy_id=c.copy_id AND "
                "r.status='READY')"
            ),
            "active_loan_copy_not_on_loan": c.sql.scalar(
                "SELECT COUNT(*) AS n FROM loans l JOIN copies c ON c.copy_id=l.copy_id WHERE "
                "l.status='ACTIVE' AND c.status<>'ON_LOAN'"
            ),
        }
        R.add(
            "TC-SMK-005",
            "Seed data nhất quán (SQL)",
            "0 vi phạm ở mọi kiểm tra",
            json.dumps(bad),
            all(v == 0 for v in bad.values()),
            bad,
        )
    roles = {k: c.me[k].get("roleName") for k in ("admin", "librarian", "manager", "reader")}
    R.add(
        "TC-SMK-006",
        "Đăng nhập 4 demo accounts",
        "4 x 200, role đúng",
        json.dumps(roles),
        roles
        == {
            "admin": "ADMINISTRATOR",
            "librarian": "LIBRARIAN",
            "manager": "LIBRARY_MANAGER",
            "reader": "READER",
        },
    )


def t_auth(c: Ctx):
    api, R, t = c.api, c.res, c.tok
    me = api.call("GET", "/auth/me", t["librarian"])
    R.add(
        "TC-AUTH-001",
        "Login librarian",
        "200 + accessToken, role LIBRARIAN, readerId null",
        f"200 role={c.me['librarian'].get('roleName')} "
        f"readerId={c.me['librarian'].get('readerId')}",
        c.me["librarian"].get("roleName") == "LIBRARIAN"
        and c.me["librarian"].get("readerId") is None,
    )
    r = api.call(
        "POST", "/auth/login", body={"username": "librarian", "password": "Wrong-Password-1"}
    )
    R.add("TC-AUTH-002", "Sai mật khẩu", "401", st(r), r.status == 401, short(r))
    r = api.call("POST", "/auth/login", body={"username": "librarian"})
    R.add(
        "TC-AUTH-003",
        "Thiếu password",
        "400 + fieldErrors",
        st(r),
        r.status == 400 and bool(r.j("fieldErrors")),
        short(r),
    )
    R.add(
        "TC-AUTH-004",
        "GET /auth/me",
        "200",
        st(me),
        me.status == 200 and me.j("username") == "librarian",
    )
    uname = f"qareg{RUN}"
    body = {
        "username": uname,
        "password": "Qa@Register2026x",
        "fullName": "QA Register",
        "email": f"{uname}@qa.local",
        "role": "ADMINISTRATOR",
        "roleName": "ADMINISTRATOR",
    }
    r = api.call("POST", "/auth/register", body=body)
    role = r.j("user", "roleName") or r.j("user", "role")
    R.add(
        "TC-AUTH-005",
        "Register kèm role=ADMINISTRATOR",
        "201, role READER, có readerId",
        f"{r.status} role={role} readerId={r.j('user', 'readerId')}",
        r.status == 201 and role == "READER" and r.j("user", "readerId") is not None,
        short(r),
    )
    r2 = api.call("POST", "/auth/register", body=dict(body, email=f"{uname}x@qa.local"))
    R.add("TC-AUTH-006", "Register trùng username", "409", st(r2), r2.status == 409, short(r2))
    # Revision 1 (main 32412fc): register tự tạo membership Standard -> mượn được ngay
    rid = r.j("user", "readerId")
    if rid:
        _, codes = c.make_book(1, "QA RegBorrow")
        ln = c.loan(rid, codes[0])
        R.add(
            "TC-AUTH-007",
            "Độc giả vừa tự đăng ký mượn sách ngay",
            "201 (có membership ACTIVE Standard tự tạo)",
            st(ln),
            ln.status == 201,
            short(ln),
        )


def t_admin_users(c: Ctx):
    """Admin PUT /users/{id}/role|status + chặn tự hạ quyền / tự khóa (main 32412fc)."""
    api, R, t = c.api, c.res, c.tok
    adm = t["admin"]
    uname = f"qastaff{RUN}"
    pwd = "Qa@Staff2026x"
    cu = api.call(
        "POST",
        "/users",
        adm,
        {
            "roleName": "LIBRARIAN",
            "username": uname,
            "password": pwd,
            "fullName": "QA Staff",
            "email": f"{uname}@qa.local",
        },
    )
    uid = cu.j("userId")
    old_tok = api.call("POST", "/auth/login", body={"username": uname, "password": pwd}).j(
        "accessToken"
    )
    role = api.call("PUT", f"/users/{uid}/role", adm, {"role": "LIBRARY_MANAGER"})
    off = api.call("PUT", f"/users/{uid}/status", adm, {"isActive": False})
    stale = api.call("GET", "/auth/me", old_tok)
    by_lib = api.call("PUT", f"/users/{uid}/role", t["librarian"], {"role": "ADMINISTRATOR"})
    me_id = c.me["admin"].get("userId")
    self_role = api.call("PUT", f"/users/{me_id}/role", adm, {"role": "LIBRARIAN"})
    self_off = api.call("PUT", f"/users/{me_id}/status", adm, {"isActive": False})
    if (self_role.status == 200 or self_off.status == 200) and c.sql.enabled:
        c.sql.q(
            "UPDATE users SET is_active = 1, role_id = (SELECT role_id FROM roles WHERE "
            f"role_name = 'ADMINISTRATOR') WHERE user_id = {int(me_id)}"
        )
    still = api.call("GET", "/auth/me", adm)
    res = {
        "create": cu.status,
        "role->MANAGER": f"{role.status} {role.j('roleName')}",
        "status->inactive": off.status,
        "token cũ sau khóa": stale.status,
        "librarian đổi role": by_lib.status,
        "tự hạ quyền": st(self_role),
        "tự khóa": st(self_off),
        "admin sau đó /me": f"{still.status} {still.j('roleName')}",
    }
    R.add(
        "TC-SEC-019",
        "Admin đổi role/status user khác; chặn tự hạ quyền & tự khóa",
        "201; 200 LIBRARY_MANAGER; 200; 401; 403; 409; 409; admin vẫn 200 ADMINISTRATOR",
        json.dumps(res, ensure_ascii=False),
        cu.status == 201
        and role.status == 200
        and role.j("roleName") == "LIBRARY_MANAGER"
        and off.status == 200
        and stale.status == 401
        and by_lib.status == 403
        and self_role.status == 409
        and self_off.status == 409
        and still.status == 200
        and still.j("roleName") == "ADMINISTRATOR",
    )


def t_security(c: Ctx, fx: dict):
    api, R, t = c.api, c.res, c.tok
    r = api.call("GET", "/loans")
    R.add("TC-SEC-001", "Không có token", "401", st(r), r.status == 401, short(r))
    forged = forged_jwt("ChangeMe_ReplaceWithAtLeast32CharsSecretKey!")
    r = api.call("GET", "/users", forged)
    R.add(
        "TC-SEC-002",
        "JWT tự ký bằng secret mẫu .env.example",
        "401",
        st(r),
        r.status == 401,
        short(r),
    )
    r = api.call("GET", "/auth/me", "abc.def.ghi")
    R.add("TC-SEC-003", "Token hỏng", "401 (không 500)", st(r), r.status == 401, short(r))
    r = api.call("GET", "/users", t["librarian"])
    R.add("TC-SEC-005", "Librarian GET /users", "403", st(r), r.status == 403, short(r))
    r = api.call("GET", "/users", t["manager"])
    w = api.call("PUT", "/users/1/status", t["manager"], {"isActive": True})
    R.add(
        "TC-SEC-018",
        "LibraryManager GET /users (contract main 32412fc: được đọc) / PUT status",
        "200 / 403",
        f"{st(r)} / {st(w)}",
        r.status == 200 and w.status == 403,
        short(w),
    )
    # SEC-006 lock / unlock
    victim = c.make_reader(login=True)
    vme = api.call("GET", "/auth/me", victim["token"])
    vid = vme.j("userId")
    lock = api.call("PATCH", f"/users/{vid}", t["admin"], {"isActive": False})
    after = api.call("GET", "/auth/me", victim["token"])
    unlock = api.call("PATCH", f"/users/{vid}", t["admin"], {"isActive": True})
    adm = api.call("GET", "/users", t["admin"])
    R.add(
        "TC-SEC-006",
        "Admin xem/khóa/mở khóa user",
        "GET 200; khóa 200; token cũ của user bị khóa -> 401; mở khóa 200",
        f"GET {adm.status}; khóa {lock.status}; token cũ {after.status}; mở khóa {unlock.status}",
        adm.status == 200 and lock.status == 200 and after.status == 401 and unlock.status == 200,
    )
    loan_id = fx["sec_loan_r2"]
    r = api.call("POST", f"/loans/{loan_id}/renew", t["manager"], {})
    R.add("TC-SEC-007", "LibraryManager renew", "403", st(r), r.status == 403, short(r))
    r = api.call("POST", "/reservations", t["manager"], {"bookId": fx["any_book"], "readerId": 2})
    R.add("TC-SEC-008", "LibraryManager tạo reservation", "403", st(r), r.status == 403, short(r))
    pid = fx["any_penalty"]
    a = api.call("POST", f"/penalties/{pid}/waive", t["librarian"], {"reason": "QA RBAC check"})
    b = api.call("POST", f"/penalties/{pid}/waive", t["reader"], {"reason": "QA RBAC check"})
    R.add(
        "TC-SEC-009",
        "Librarian/Reader waive",
        "403 / 403",
        f"{a.status} / {b.status}",
        a.status == 403 and b.status == 403,
    )
    calls = {
        "POST /books": api.call(
            "POST",
            "/books",
            t["reader"],
            {
                "isbn": isbn13(),
                "title": "x",
                "publisherId": 1,
                "categoryId": 1,
                "authorIds": [1],
                "publicationYear": 2020,
            },
        ),
        "POST /loans": api.call(
            "POST", "/loans", t["reader"], {"readerId": 1, "copyCode": "LIB-BK01-02"}
        ),
        "POST payments": api.call(
            "POST",
            f"/penalties/{pid}/payments",
            t["reader"],
            {"amount": 1, "paymentMethod": "CASH"},
        ),
        "GET /reports/dashboard": api.call("GET", "/reports/dashboard", t["reader"]),
        "GET /dashboard/summary": api.call("GET", "/dashboard/summary", t["reader"]),
    }
    R.add(
        "TC-SEC-010",
        "Reader gọi chức năng nhân viên",
        "tất cả 403",
        json.dumps({k: v.status for k, v in calls.items()}),
        all(v.status == 403 for v in calls.values()),
    )
    calls = {
        "POST /books": api.call(
            "POST",
            "/books",
            t["manager"],
            {
                "isbn": isbn13(),
                "title": "x",
                "publisherId": 1,
                "categoryId": 1,
                "authorIds": [1],
                "publicationYear": 2020,
            },
        ),
        "POST /loans": api.call(
            "POST", "/loans", t["manager"], {"readerId": 1, "copyCode": "LIB-BK01-02"}
        ),
        "POST /xml/catalog/import": api.call(
            "POST", "/xml/catalog/import", t["manager"], raw=b"<x/>", ctype="application/xml"
        ),
    }
    R.add(
        "TC-SEC-011",
        "LibraryManager gọi chức năng thủ thư",
        "tất cả 403",
        json.dumps({k: v.status for k, v in calls.items()}),
        all(v.status == 403 for v in calls.values()),
    )
    r = api.call("GET", "/readers/2", t["reader"])
    R.add("TC-SEC-012", "Reader xem hồ sơ reader khác", "403", st(r), r.status == 403, short(r))
    a = api.call("GET", f"/loans/{loan_id}", t["reader"])
    b = api.call("POST", f"/loans/{loan_id}/renew", t["reader"], {})
    R.add(
        "TC-SEC-013",
        "Reader xem/gia hạn loan của reader khác",
        "403 / 403",
        f"{a.status} / {b.status}",
        a.status == 403 and b.status == 403,
    )
    res_id = fx["sec_res_r2"]
    r = api.call("POST", f"/reservations/{res_id}/cancel", t["reader"], {"reason": "QA"})
    R.add(
        "TC-SEC-014",
        "Reader hủy reservation của reader khác",
        "403",
        st(r),
        r.status == 403,
        short(r),
    )
    r = api.call("GET", "/loans?readerId=2&size=100", t["reader"])
    owners = {it["reader"]["readerId"] for it in r.j("items", default=[]) or []}
    r2 = api.call("GET", "/penalties?size=100", t["reader"])
    powners = {it["reader"]["readerId"] for it in r2.j("items", default=[]) or []}
    my = c.me["reader"].get("readerId")
    R.add(
        "TC-SEC-015",
        "Reader lọc loans/penalties của reader khác",
        "chỉ trả dữ liệu của chính mình",
        f"loans owners={sorted(owners)}, penalties owners={sorted(powners)}, me={my}",
        owners <= {my} and powners <= {my},
    )
    r = api.call(
        "POST", "/reservations", t["reader"], {"bookId": fx["sec_spoof_book"], "readerId": 2}
    )
    owner = r.j("reader", "readerId")
    R.add(
        "TC-SEC-016",
        "Reader đặt trước với readerId người khác",
        "201 gắn với chính mình hoặc 403",
        f"{r.status} owner={owner}",
        (r.status == 201 and owner == my) or r.status == 403,
        short(r),
    )
    if r.status == 201:
        api.call(
            "POST",
            f"/reservations/{r.j('reservationId')}/cancel",
            t["reader"],
            {"reason": "QA cleanup"},
        )


def t_catalogue(c: Ctx):
    api, R, lib = c.api, c.res, c.tok["librarian"]
    r = api.call("GET", "/books?q=clean&page=0&size=5&sort=title", lib)
    R.add(
        "TC-CAT-001",
        "Search books có phân trang",
        "200 + items/page/size/totalItems/totalPages",
        f"{r.status} keys={sorted((r.body or {}).keys()) if isinstance(r.body, dict) else r.body}",
        r.status == 200
        and all(k in r.body for k in ("items", "page", "size", "totalItems", "totalPages")),
    )
    r = api.call("GET", f"/books?categoryId={c.seed_category}&availableOnly=true&size=50", lib)
    items = r.j("items", default=[]) or []
    ok = r.status == 200 and all((it.get("availableCopies") or 0) > 0 for it in items)
    R.add(
        "TC-CAT-002",
        "Lọc categoryId + availableOnly",
        "mọi item có availableCopies > 0",
        f"{r.status}, {len(items)} item",
        ok,
    )
    r = api.call("GET", "/books?page=0&size=101", lib)
    R.add("TC-CAT-003", "size=101", "400", st(r), r.status == 400, short(r))
    r = api.call("GET", "/books/999999999", lib)
    R.add("TC-CAT-016", "Book không tồn tại", "404", st(r), r.status == 404, short(r))
    # reference CRUD
    a = api.call("POST", "/authors", lib, {"fullName": f"QA Author CRUD {RUN}"})
    p = api.call("POST", "/publishers", lib, {"name": f"QA Pub CRUD {RUN}"})
    g = api.call("POST", "/categories", lib, {"name": f"QA Cat CRUD {RUN}"})
    au = api.call(
        "PUT", f"/authors/{a.j('authorId')}", lib, {"fullName": f"QA Author CRUD {RUN} v2"}
    )
    ad = api.call("DELETE", f"/authors/{a.j('authorId')}", lib)
    pd = api.call("DELETE", f"/publishers/{p.j('publisherId')}", lib)
    gd = api.call("DELETE", f"/categories/{g.j('categoryId')}", lib)
    loc_ok = all(x.headers.get("Location") for x in (a, p, g))
    R.add(
        "TC-CAT-014",
        "CRUD Authors/Publishers/Categories",
        "POST 201 + Location; PUT 200; DELETE 204",
        f"POST {a.status}/{p.status}/{g.status} Location={loc_ok}; PUT {au.status}; DELETE "
        f"{ad.status}/{pd.status}/{gd.status}",
        (a.status, p.status, g.status) == (201, 201, 201)
        and loc_ok
        and au.status == 200
        and (ad.status, pd.status, gd.status) == (204, 204, 204),
    )
    isbn = isbn13()
    body = {
        "isbn": isbn,
        "title": f"QA CAT {RUN}",
        "publisherId": c.publisher_id,
        "categoryId": c.category_id,
        "authorIds": [c.author_id],
        "publicationYear": 2020,
    }
    r = api.call("POST", "/books", lib, body)
    bid = r.j("bookId")
    R.add(
        "TC-CAT-004",
        "Tạo book",
        "201 + Location",
        f"{r.status} Location={r.headers.get('Location')}",
        r.status == 201 and bool(r.headers.get("Location")),
        short(r),
    )
    r = api.call("POST", "/books", lib, dict(body, title="dup"))
    R.add("TC-CAT-005", "Trùng ISBN", "409", st(r), r.status == 409, short(r))
    if c.sql.enabled:
        before = c.sql.scalar("SELECT COUNT(*) AS n FROM books")
    r = api.call("POST", "/books", lib, dict(body, isbn="1234"))
    after = c.sql.scalar("SELECT COUNT(*) AS n FROM books") if c.sql.enabled else None
    R.add(
        "TC-CAT-006",
        "ISBN '1234'",
        "400, không tạo bản ghi",
        f"{st(r)}; books {before}->{after}",
        r.status == 400 and before == after,
        short(r),
    )
    r = api.call("POST", "/books", lib, dict(body, isbn=isbn13(), authorIds=[999999999]))
    R.add("TC-CAT-007", "authorIds không tồn tại", "400", st(r), r.status == 400, short(r))
    r1 = api.call("POST", "/books", lib, dict(body, isbn=isbn13(), authorIds=[]))
    r2 = api.call("POST", "/books", lib, dict(body, isbn=isbn13(), categoryId=999999999))
    R.add(
        "TC-CAT-008",
        "authorIds rỗng / categoryId không tồn tại",
        "400 / 400",
        f"{st(r1)} / {st(r2)}",
        r1.status == 400 and r2.status == 400,
    )
    r = api.call("PUT", f"/books/{bid}", lib, {"title": f"QA CAT {RUN} updated"})
    R.add(
        "TC-CAT-009",
        "Cập nhật book",
        "200",
        st(r),
        r.status == 200 and r.j("title", default="").endswith("updated"),
    )
    code = f"QA{RUN}-C{c.nxt():02d}"
    r = api.call("POST", f"/books/{bid}/copies", lib, {"copyCode": code, "status": "AVAILABLE"})
    R.add(
        "TC-CAT-012",
        "Thêm copy",
        "201 + Location",
        f"{r.status} Location={r.headers.get('Location')}",
        r.status == 201 and bool(r.headers.get("Location")),
        short(r),
    )
    r = api.call("POST", f"/books/{bid}/copies", lib, {"copyCode": code, "status": "AVAILABLE"})
    R.add("TC-CAT-013", "Trùng copyCode", "409", st(r), r.status == 409, short(r))
    r = api.call("DELETE", f"/categories/{c.category_id}", lib)
    R.add("TC-CAT-015", "Xóa category đang dùng", "409", st(r), r.status == 409, short(r))
    # delete book in use
    rd = c.make_reader()
    ubid, codes = c.make_book(1, "QA InUse")
    c.loan(rd["readerId"], codes[0])
    r = api.call("DELETE", f"/books/{ubid}", lib)
    R.add("TC-CAT-010", "Xóa book có copy đang mượn", "409", st(r), r.status == 409, short(r))
    r = api.call("POST", "/books", lib, dict(body, isbn=isbn13(), title=f"QA Delete {RUN}"))
    d = api.call("DELETE", f"/books/{r.j('bookId')}", lib)
    g = api.call("GET", f"/books/{r.j('bookId')}", lib)
    R.add(
        "TC-CAT-011",
        "Xóa book không có copy",
        "204, GET sau đó 404",
        f"{d.status}, GET {g.status}",
        d.status == 204 and g.status == 404,
    )


def t_readers(c: Ctx):
    api, R, lib = c.api, c.res, c.tok["librarian"]
    r = api.call("GET", "/readers?q=a&page=0&size=10", lib)
    R.add(
        "TC-RDR-001",
        "Danh sách readers",
        "200 paged",
        st(r),
        r.status == 200 and "items" in (r.body or {}),
    )
    email = f"qardr{RUN}@qa.local"
    body = {"fullName": "QA RDR", "email": email, "phone": "0909000111", "membershipTypeId": 1}
    r = api.call("POST", "/readers", lib, body)
    rid = r.j("readerId")
    R.add(
        "TC-RDR-002",
        "Tạo reader",
        "201 + Location",
        f"{r.status} Location={r.headers.get('Location')}",
        r.status == 201 and bool(r.headers.get("Location")),
        short(r),
    )
    r = api.call("POST", "/readers", lib, body)
    R.add("TC-RDR-003", "Trùng email reader", "409", st(r), r.status == 409, short(r))
    r = api.call("PUT", f"/readers/{rid}", lib, {"fullName": "QA RDR Updated"})
    R.add("TC-RDR-004", "Cập nhật reader", "200", st(r), r.status == 200, short(r))
    r = api.call("POST", f"/readers/{rid}/memberships", lib, {"membershipTypeId": 3})
    R.add(
        "TC-RDR-005",
        "Gia hạn/cấp membership Premium",
        "201 + Location (contract)",
        f"{st(r)} Location={r.headers.get('Location')}",
        r.status == 201,
        short(r),
        note="" if r.status == 201 else "Contract §3.2 yêu cầu 201 Created + Location",
    )
    rd = c.make_reader()
    _, codes = c.make_book(1, "QA RDR del")
    c.loan(rd["readerId"], codes[0])
    r = api.call("DELETE", f"/readers/{rd['readerId']}", c.tok["admin"])
    R.add("TC-RDR-006", "Xóa reader còn loan mở", "409", st(r), r.status == 409, short(r))
    r = api.call("POST", "/readers", lib, {"email": "not-an-email", "membershipTypeId": 1})
    R.add(
        "TC-RDR-007",
        "Email sai + thiếu fullName",
        "400 + fieldErrors camelCase",
        f"{st(r)} fields={[f.get('field') for f in r.j('fieldErrors', default=[]) or []]}",
        r.status == 400
        and all(f.get("field", "")[:1].islower() for f in r.j("fieldErrors", default=[]) or []),
        short(r),
    )


def t_lending(c: Ctx):
    api, R, lib = c.api, c.res, c.tok["librarian"]
    rd = c.make_reader()
    _, codes = c.make_book(3, "QA Lending")
    r = c.loan(rd["readerId"], codes[0])
    lid = r.j("loanId")
    today = dt.datetime.now(dt.UTC).date()
    due_ok = r.j("dueDate") == (today + dt.timedelta(days=14)).isoformat()
    R.add(
        "TC-LOAN-001",
        "Tạo loan hợp lệ",
        "201 + Location, ACTIVE, dueDate = hôm nay + 14, copy ON_LOAN",
        f"{r.status} Location={bool(r.headers.get('Location'))} status={r.j('status')} "
        f"due={r.j('dueDate')} copy={c.copy_status(codes[0])}",
        r.status == 201
        and bool(r.headers.get("Location"))
        and r.j("status") == "ACTIVE"
        and due_ok
        and c.copy_status(codes[0]) == "ON_LOAN",
        short(r),
    )
    rd2 = c.make_reader()
    r = c.loan(rd2["readerId"], codes[0])
    R.add("TC-LOAN-002", "Mượn copy đang ON_LOAN", "409", st(r), r.status == 409, short(r))
    # limit
    lim = c.make_reader()
    _, lc = c.make_book(6, "QA Limit")
    sts = [c.loan(lim["readerId"], code).status for code in lc[:5]]
    r = c.loan(lim["readerId"], lc[5])
    R.add(
        "TC-LOAN-003",
        "Standard đủ 5 loan, mượn cuốn 6",
        "5 x 201 rồi 409 BORROW_LIMIT_EXCEEDED",
        f"{sts} -> {st(r)}",
        sts == [201] * 5 and r.status == 409 and r.code == "BORROW_LIMIT_EXCEEDED",
        short(r),
    )
    if c.sql.enabled:
        ex = c.make_reader()
        c.sql.exec(
            "UPDATE memberships SET start_date = DATEADD(day,-400,CAST(SYSUTCDATETIME() AS "
            "date)), "
            "end_date = DATEADD(day,-1,CAST(SYSUTCDATETIME() AS date)) WHERE reader_id = "
            f"{ex['readerId']}"
        )
        r = c.loan(ex["readerId"], codes[1])
        R.add(
            "TC-LOAN-004",
            "Thẻ hết hạn (hôm qua)",
            "409",
            st(r),
            r.status == 409 and r.code == "MEMBERSHIP_EXPIRED",
            short(r),
        )
        # unpaid penalty block: penalty >= threshold 10 (Standard)
        pr = c.make_reader()
        _, pc = c.make_book(2, "QA Penalty")
        pl = c.loan(pr["readerId"], pc[0]).j("loanId")
        c.set_due(pl, -12)
        rr = c.ret(pl)
        amount = rr.j("penalty", "amount")
        R.add(
            "TC-RET-003",
            "Trả trễ 12 ngày (Standard 1.00/ngày, trần 25)",
            "200, penalty OVERDUE amount = 12.00, UNPAID",
            f"{rr.status} daysOverdue={rr.j('daysOverdue')} penalty={amount} "
            f"{rr.j('penalty', 'status')}",
            rr.status == 200
            and float(amount or 0) == 12.0
            and rr.j("penalty", "status") == "UNPAID",
            short(rr),
        )
        c.fixtures["penalty_12"] = rr.j("penalty", "penaltyId")
        c.fixtures["penalty_reader"] = pr
        c.fixtures["penalty_free_code"] = pc[1]
        r = c.loan(pr["readerId"], pc[1])
        R.add(
            "TC-LOAN-005",
            "Có phạt chưa trả >= ngưỡng (12 >= 10)",
            "409 UNPAID_PENALTIES_BLOCKED",
            st(r),
            r.status == 409 and r.code == "UNPAID_PENALTIES_BLOCKED",
            short(r),
        )
    else:
        for tid in ("TC-LOAN-004", "TC-LOAN-005", "TC-RET-003"):
            R.add(tid, "cần SQL", "-", "bỏ qua (--no-sql)", None)
    dmg = api.call(
        "PATCH", f"/copies/{c.copy_id(codes[2])}/status", lib, {"status": "DAMAGED", "reason": "QA"}
    )
    r = c.loan(rd2["readerId"], codes[2])
    R.add(
        "TC-LOAN-006",
        "Mượn copy DAMAGED",
        "409",
        f"set DAMAGED {dmg.status}; loan {st(r)}",
        r.status == 409,
        short(r),
    )
    r = c.api.call("POST", "/loans", lib, {"readerId": 999999999, "copyCode": codes[1]})
    R.add(
        "TC-LOAN-007",
        "readerId không tồn tại",
        "404/400 (không 500)",
        st(r),
        r.status in (400, 404),
        short(r),
    )
    # renew
    r = api.call("POST", f"/loans/{lid}/renew", lib, {})
    R.add(
        "TC-REN-001",
        "Gia hạn hợp lệ",
        "200, newDueDate = dueDate + 7, renewalNumber 1",
        f"{r.status} prev={r.j('previousDueDate')} new={r.j('newDueDate')} "
        f"n={r.j('renewalNumber')}",
        r.status == 200
        and r.j("renewalNumber") == 1
        and r.j("newDueDate") == (today + dt.timedelta(days=21)).isoformat(),
        short(r),
    )
    r2 = api.call("POST", f"/loans/{lid}/renew", lib, {})
    r3 = api.call("POST", f"/loans/{lid}/renew", lib, {})
    R.add(
        "TC-REN-006",
        "Vượt số lần gia hạn (Standard max 2)",
        "lần 2: 200, lần 3: 409 MAX_RENEWALS_REACHED",
        f"{st(r2)} / {st(r3)}",
        r2.status == 200 and r3.status == 409 and r3.code == "MAX_RENEWALS_REACHED",
        short(r3),
    )
    if c.sql.enabled:
        od = c.make_reader()
        _, oc = c.make_book(1, "QA Overdue")
        ol = c.loan(od["readerId"], oc[0]).j("loanId")
        c.set_due(ol, -1)
        r = api.call("POST", f"/loans/{ol}/renew", lib, {})
        R.add(
            "TC-REN-002",
            "Gia hạn loan quá hạn 1 ngày",
            "409 RENEWAL_BLOCKED_OVERDUE",
            st(r),
            r.status == 409 and r.code == "RENEWAL_BLOCKED_OVERDUE",
            short(r),
        )
    # return
    r = c.ret(lid)
    R.add(
        "TC-RET-001",
        "Trả đúng hạn",
        "200, không penalty, copy AVAILABLE",
        f"{r.status} penalty={r.j('penalty')} copy={c.copy_status(codes[0])}",
        r.status == 200 and r.j("penalty") is None and c.copy_status(codes[0]) == "AVAILABLE",
        short(r),
    )
    r = c.ret(lid)
    R.add("TC-RET-002", "Trả lần 2", "409", st(r), r.status == 409, short(r))
    # status history
    g = api.call("GET", f"/loans/{lid}", lib)
    hist = g.j("statusHistory") if isinstance(g.body, dict) else None
    chain = [h.get("toStatus") for h in hist] if isinstance(hist, list) else None
    has_hist = bool(chain) and chain[0] == "ACTIVE" and chain[-1] == "RETURNED"
    R.add(
        "TC-RET-004",
        "GET /loans/{id} có statusHistory (REQ-HIST)",
        "statusHistory theo thứ tự ACTIVE -> (RENEWED) -> RETURNED",
        f"chain={chain}" if chain is not None else f"không có statusHistory ({g.status})",
        has_hist,
        note=""
        if has_hist
        else "Không có LoanStatusHistory trong response/DB — yêu cầu bắt buộc multi-step workflow",
    )


def t_reservations(c: Ctx):
    api, R, lib = c.api, c.res, c.tok["librarian"]
    r1, r2 = c.make_reader(), c.make_reader()
    holder = c.make_reader()
    bid, codes = c.make_book(1, "QA Queue")
    hl = c.loan(holder["readerId"], codes[0]).j("loanId")
    a = api.call("POST", "/reservations", lib, {"bookId": bid, "readerId": r1["readerId"]})
    b = api.call("POST", "/reservations", lib, {"bookId": bid, "readerId": r2["readerId"]})
    R.add(
        "TC-RES-001",
        "Đặt trước khi hết copy",
        "201 + Location, PENDING, queuePosition 1",
        f"{a.status} {a.j('status')} q={a.j('queuePosition')} "
        f"Location={bool(a.headers.get('Location'))}",
        a.status == 201 and a.j("status") == "PENDING" and a.j("queuePosition") == 1,
        short(a),
    )
    R.add(
        "TC-RES-002",
        "Người thứ 2 đặt trước",
        "201, queuePosition 2",
        f"{b.status} q={b.j('queuePosition')}",
        b.status == 201 and b.j("queuePosition") == 2,
        short(b),
    )
    d = api.call("POST", "/reservations", lib, {"bookId": bid, "readerId": r1["readerId"]})
    R.add("TC-RES-006", "Đặt trước trùng", "409", st(d), d.status == 409, short(d))
    # REN-003: holder renew while pending exists
    rn = api.call("POST", f"/loans/{hl}/renew", lib, {})
    R.add(
        "TC-REN-003",
        "Gia hạn khi có reservation PENDING của người khác",
        "409 RENEWAL_BLOCKED_RESERVED",
        st(rn),
        rn.status == 409 and rn.code == "RENEWAL_BLOCKED_RESERVED",
        short(rn),
    )
    rr = c.ret(hl)
    ra = api.call("GET", f"/reservations/{a.j('reservationId')}", lib)
    rb = api.call("GET", f"/reservations/{b.j('reservationId')}", lib)
    R.add(
        "TC-RES-003",
        "Trả sách -> giữ cho người đầu hàng đợi",
        "copy ON_HOLD; R1 READY + assignedCopy + holdExpiresAt; R2 PENDING",
        f"copy={c.copy_status(codes[0])}; R1={ra.j('status')} "
        f"copy={ra.j('assignedCopy', 'copyCode')} hold={ra.j('holdExpiresAt')}; "
        f"R2={rb.j('status')}",
        c.copy_status(codes[0]) == "ON_HOLD"
        and ra.j("status") == "READY"
        and ra.j("assignedCopy", "copyCode") == codes[0]
        and ra.j("holdExpiresAt")
        and rb.j("status") == "PENDING",
        short(rr),
    )
    x = c.loan(r2["readerId"], codes[0])
    R.add("TC-RES-004", "Người khác mượn copy đang giữ", "409", st(x), x.status == 409, short(x))
    # INV-002 manual status on ON_HOLD
    s = api.call(
        "PATCH",
        f"/copies/{c.copy_id(codes[0])}/status",
        lib,
        {"status": "AVAILABLE", "reason": "QA"},
    )
    R.add(
        "TC-INV-002",
        "Đổi trạng thái thủ công copy ON_HOLD",
        "409",
        st(s),
        s.status == 409,
        short(s),
    )
    # INV-005 cancel READY with next
    cn = api.call("POST", f"/reservations/{a.j('reservationId')}/cancel", lib, {"reason": "QA"})
    rb = api.call("GET", f"/reservations/{b.j('reservationId')}", lib)
    R.add(
        "TC-INV-005",
        "Hủy READY khi còn người PENDING",
        "R2 -> READY nhận copy; copy vẫn ON_HOLD",
        f"cancel {cn.status}; R2={rb.j('status')} copy={rb.j('assignedCopy', 'copyCode')}; "
        f"copyStatus={c.copy_status(codes[0])}",
        cn.status == 200
        and rb.j("status") == "READY"
        and rb.j("assignedCopy", "copyCode") == codes[0]
        and c.copy_status(codes[0]) == "ON_HOLD",
        short(cn),
    )
    # REN-004: READY reservation by other blocks renew (book with 2 copies)
    o1, o2, w = c.make_reader(), c.make_reader(), c.make_reader()
    bid2, cc = c.make_book(2, "QA ReadyBlock")
    l1 = c.loan(o1["readerId"], cc[0]).j("loanId")
    l2 = c.loan(o2["readerId"], cc[1]).j("loanId")
    wr = api.call("POST", "/reservations", lib, {"bookId": bid2, "readerId": w["readerId"]})
    c.ret(l2)
    wst = api.call("GET", f"/reservations/{wr.j('reservationId')}", lib).j("status")
    rn = api.call("POST", f"/loans/{l1}/renew", lib, {})
    R.add(
        "TC-REN-004",
        "Gia hạn khi người khác có reservation READY",
        "409 (BR-04: Pending hoặc ReadyForPickup)",
        f"reservation={wst}; renew {st(rn)}",
        wst == "READY" and rn.status == 409,
        short(rn),
        note=""
        if rn.status == 409
        else "CirculationService.RenewLoanAsync chỉ kiểm tra PENDING, bỏ sót READY",
    )
    # RES-005 owner borrows held copy
    x = c.loan(w["readerId"], cc[1])
    wst2 = api.call("GET", f"/reservations/{wr.j('reservationId')}", lib).j("status")
    R.add(
        "TC-RES-005",
        "Chủ reservation mượn copy đang giữ",
        "201, reservation FULFILLED, copy ON_LOAN",
        f"{x.status} res={wst2} copy={c.copy_status(cc[1])}",
        x.status == 201 and wst2 == "FULFILLED" and c.copy_status(cc[1]) == "ON_LOAN",
        short(x),
    )
    fin = api.call("POST", f"/reservations/{wr.j('reservationId')}/cancel", lib, {"reason": "QA"})
    R.add(
        "TC-RES-009", "Hủy reservation đã FULFILLED", "409", st(fin), fin.status == 409, short(fin)
    )
    # REN-005: cancelled reservation no longer blocks
    p = c.make_reader()
    pr = api.call("POST", "/reservations", lib, {"bookId": bid2, "readerId": p["readerId"]})
    can = api.call("POST", f"/reservations/{pr.j('reservationId')}/cancel", lib, {"reason": "QA"})
    R.add(
        "TC-RES-008",
        "Hủy reservation PENDING",
        "200, CANCELLED",
        f"{can.status} {can.j('status')}",
        can.status == 200 and can.j("status") == "CANCELLED",
        short(can),
    )
    rn = api.call("POST", f"/loans/{l1}/renew", lib, {})
    R.add(
        "TC-REN-005",
        "Gia hạn sau khi reservation của người khác đã hủy",
        "200",
        st(rn),
        rn.status == 200,
        short(rn),
    )
    # RES-007 reserve when available
    bid3, _ = c.make_book(1, "QA Avail")
    r = api.call("POST", "/reservations", lib, {"bookId": bid3, "readerId": p["readerId"]})
    R.add(
        "TC-RES-007",
        "Đặt trước khi còn copy AVAILABLE (OQ-05)",
        "409 (thiết kế: mượn trực tiếp)",
        st(r),
        r.status == 409,
        short(r),
    )
    # INV-006 cancel READY with empty queue
    q1, hh = c.make_reader(), c.make_reader()
    bid4, c4 = c.make_book(1, "QA EmptyQ")
    l4 = c.loan(hh["readerId"], c4[0]).j("loanId")
    rq = api.call("POST", "/reservations", lib, {"bookId": bid4, "readerId": q1["readerId"]})
    c.ret(l4)
    cn = api.call("POST", f"/reservations/{rq.j('reservationId')}/cancel", lib, {"reason": "QA"})
    R.add(
        "TC-INV-006",
        "Hủy READY khi hàng đợi rỗng",
        "200; copy -> AVAILABLE (không kẹt ON_HOLD)",
        f"{cn.status}; copy={c.copy_status(c4[0])}",
        cn.status == 200 and c.copy_status(c4[0]) == "AVAILABLE",
        short(cn),
    )
    # INV-001/003/004 copy status rules
    lr, (code_l,) = c.make_reader(), c.make_book(1, "QA InvLoan")[1]
    c.loan(lr["readerId"], code_l)
    s1 = api.call(
        "PATCH", f"/copies/{c.copy_id(code_l)}/status", lib, {"status": "DAMAGED", "reason": "QA"}
    )
    R.add(
        "TC-INV-001", "Đổi trạng thái copy đang ON_LOAN", "409", st(s1), s1.status == 409, short(s1)
    )
    code_f = c.make_book(1, "QA InvFree")[1][0]
    cid = c.copy_id(code_f)
    s3 = api.call("PATCH", f"/copies/{cid}/status", lib, {"status": "ON_LOAN", "reason": "QA"})
    s3b = api.call("PATCH", f"/copies/{cid}/status", lib, {"status": "ON_HOLD", "reason": "QA"})
    R.add(
        "TC-INV-003",
        "Gán thủ công ON_LOAN / ON_HOLD",
        "400 / 400",
        f"{st(s3)} / {st(s3b)}",
        s3.status == 400 and s3b.status == 400,
        short(s3),
    )
    s4 = api.call("PATCH", f"/copies/{cid}/status", lib, {"status": "DAMAGED", "reason": "QA"})
    s5 = api.call("PATCH", f"/copies/{cid}/status", lib, {"status": "AVAILABLE", "reason": "QA"})
    R.add(
        "TC-INV-004",
        "AVAILABLE -> DAMAGED -> AVAILABLE",
        "200 / 200",
        f"{s4.status} / {s5.status}",
        s4.status == 200 and s5.status == 200,
    )
    # REN-007 self renew by reader account
    me = c.make_reader(login=True)
    code_m = c.make_book(1, "QA SelfRenew")[1][0]
    ml = c.loan(me["readerId"], code_m).j("loanId")
    r = api.call("POST", f"/loans/{ml}/renew", me["token"], {})
    R.add("TC-REN-007", "Reader tự gia hạn loan của mình", "200", st(r), r.status == 200, short(r))


def t_penalties(c: Ctx):
    api, R, lib, mgr = c.api, c.res, c.tok["librarian"], c.tok["manager"]
    r = api.call("GET", "/penalties?size=50", lib)
    R.add(
        "TC-PEN-001",
        "Danh sách penalties",
        "200 paged, có penalty UNPAID",
        f"{r.status} total={r.j('totalItems')}",
        r.status == 200 and (r.j("totalItems") or 0) > 0,
    )
    pid = c.fixtures.get("penalty_12")
    if not pid:
        for tid in (
            "TC-PEN-002",
            "TC-PEN-003",
            "TC-PEN-004",
            "TC-PEN-005",
            "TC-PEN-006",
            "TC-PEN-007",
        ):
            R.add(tid, "cần penalty từ TC-RET-003", "-", "bỏ qua", None)
        return
    over = api.call(
        "POST", f"/penalties/{pid}/payments", lib, {"amount": 20, "paymentMethod": "CASH"}
    )
    part = api.call(
        "POST", f"/penalties/{pid}/payments", lib, {"amount": 5, "paymentMethod": "CASH"}
    )
    R.add(
        "TC-PEN-002",
        "Trả thiếu (5/12) và trả thừa (20/12)",
        "contract (main 32412fc) cho trả từng phần: 201 PARTIALLY_PAID / thừa 400",
        f"thiếu {st(part)} ({part.j('penaltyStatus')}) / thừa {st(over)}",
        part.status == 201 and part.j("penaltyStatus") == "PARTIALLY_PAID" and over.status == 400,
        short(part),
    )
    rem = part.j("remainingBalance") if part.status in (200, 201) else 12
    full = api.call(
        "POST", f"/penalties/{pid}/payments", lib, {"amount": rem, "paymentMethod": "CASH"}
    )
    R.add(
        "TC-PEN-003",
        "Thanh toán đủ phần còn lại",
        "200/201, penaltyStatus PAID",
        f"{st(full)} {full.j('penaltyStatus')} remaining={full.j('remainingBalance')}",
        full.status in (200, 201) and full.j("penaltyStatus") == "PAID",
        short(full),
    )
    again = api.call(
        "POST", f"/penalties/{pid}/payments", lib, {"amount": 1, "paymentMethod": "CASH"}
    )
    wp = api.call("POST", f"/penalties/{pid}/waive", mgr, {"reason": "QA waive paid"})
    R.add(
        "TC-PEN-004",
        "Thanh toán lại / waive penalty đã PAID",
        "409 / 409",
        f"{st(again)} / {st(wp)}",
        again.status == 409 and wp.status == 409,
    )
    pr = c.fixtures["penalty_reader"]
    r = c.loan(pr["readerId"], c.fixtures["penalty_free_code"])
    R.add(
        "TC-PEN-007",
        "Mượn lại sau khi đã thanh toán hết phạt",
        "201",
        st(r),
        r.status == 201,
        short(r),
    )
    # waive on a fresh penalty
    wr = c.make_reader()
    code = c.make_book(1, "QA Waive")[1][0]
    wl = c.loan(wr["readerId"], code).j("loanId")
    c.set_due(wl, -3)
    wpid = c.ret(wl).j("penalty", "penaltyId")
    nr = api.call("POST", f"/penalties/{wpid}/waive", mgr, {"reason": ""})
    R.add("TC-PEN-006", "Waive thiếu lý do", "400", st(nr), nr.status == 400, short(nr))
    w = api.call("POST", f"/penalties/{wpid}/waive", mgr, {"reason": "Miễn phạt lần đầu (QA)"})
    pays = api.call("GET", f"/penalties/{wpid}/payments", lib)
    R.add(
        "TC-PEN-005",
        "LibraryManager waive có lý do",
        "200, WAIVED, lưu waiveReason, 0 payment",
        f"{w.status} {w.j('status')} reason={w.j('waiveReason')} "
        f"payments={len(pays.body or []) if isinstance(pays.body, list) else pays.body}",
        w.status == 200 and w.j("status") == "WAIVED" and w.j("waiveReason") and pays.body == [],
        short(w),
    )


def t_concurrency(c: Ctx, rounds: int):
    api, R, lib = c.api, c.res, c.tok["librarian"]
    # CONC-001 same copy
    outcomes = []
    for _ in range(rounds):
        a, b = c.make_reader(), c.make_reader()
        code = c.make_book(1, "QA Conc1")[1][0]
        res = parallel([partial(c.loan, a["readerId"], code), partial(c.loan, b["readerId"], code)])
        open_n = (
            c.sql.scalar(
                f"SELECT COUNT(*) AS n FROM loans l JOIN copies k ON k.copy_id=l.copy_id "
                f"WHERE k.copy_code='{code}' AND l.status='ACTIVE'"
            )
            if c.sql.enabled
            else None
        )
        outcomes.append((sorted(x.status for x in res), open_n))
    ok = all(s == [201, 409] and (n in (None, 1)) for s, n in outcomes)
    R.add(
        "TC-CONC-001",
        f"2 POST /loans song song cùng 1 copy (x{rounds})",
        "mỗi lượt đúng 1x201 + 1x409; 1 loan mở",
        json.dumps(outcomes),
        ok,
        outcomes,
    )
    # CONC-002 last slot
    outcomes = []
    for _ in range(rounds):
        rd = c.make_reader()
        _, codes = c.make_book(6, "QA Conc2")
        for code in codes[:4]:
            c.loan(rd["readerId"], code)
        res = parallel(
            [partial(c.loan, rd["readerId"], codes[4]), partial(c.loan, rd["readerId"], codes[5])]
        )
        active = (
            c.sql.scalar(
                f"SELECT COUNT(*) AS n FROM loans WHERE reader_id={rd['readerId']} AND "
                "status='ACTIVE'"
            )
            if c.sql.enabled
            else None
        )
        outcomes.append((sorted(x.status for x in res), active))
    ok = all(s == [201, 409] and n in (None, 5) for s, n in outcomes)
    R.add(
        "TC-CONC-002",
        f"Còn 1 slot, 2 POST /loans song song 2 copy khác (x{rounds})",
        "mỗi lượt 1x201 + 1x409; tổng loan ACTIVE = 5 (MaxActiveLoans)",
        json.dumps(outcomes),
        ok,
        outcomes,
        note=""
        if ok
        else "Vượt MaxActiveLoans khi đồng thời — kiểm tra hạn mức nằm ngoài transaction, không "
        "khóa hàng Reader",
    )
    if not c.sql.enabled:
        return

    # penalties helper
    def fresh_penalty(days=3):
        rd = c.make_reader()
        code = c.make_book(1, "QA ConcPen")[1][0]
        ln = c.loan(rd["readerId"], code).j("loanId")
        c.set_due(ln, -days)
        r = c.ret(ln)
        return r.j("penalty", "penaltyId"), float(r.j("penalty", "amount"))

    # CONC-003 double full payment
    outcomes = []
    for _ in range(rounds):
        pid, amt = fresh_penalty()
        res = parallel(
            [
                partial(
                    api.call,
                    "POST",
                    f"/penalties/{pid}/payments",
                    lib,
                    {"amount": amt, "paymentMethod": "CASH"},
                )
            ]
            * 2
        )
        n = c.sql.scalar(f"SELECT COUNT(*) AS n FROM payments WHERE penalty_id={pid}")
        outcomes.append(([st(x) for x in res], n))
    ok = all(
        sorted(int(s.split()[0]) for s in ss) in ([200, 409], [201, 409]) and n == 1
        for ss, n in outcomes
    )
    R.add(
        "TC-CONC-003",
        f"2 thanh toán đủ song song cùng penalty (x{rounds})",
        "1 thành công + 1x409; đúng 1 payment",
        json.dumps(outcomes),
        ok,
        outcomes,
    )
    # CONC-004 pay vs waive
    outcomes = []
    for _ in range(rounds):
        pid, amt = fresh_penalty()
        res = parallel(
            [
                partial(
                    api.call,
                    "POST",
                    f"/penalties/{pid}/payments",
                    lib,
                    {"amount": amt, "paymentMethod": "CASH"},
                ),
                partial(
                    api.call,
                    "POST",
                    f"/penalties/{pid}/waive",
                    c.tok["manager"],
                    {"reason": "QA concurrent waive"},
                ),
            ]
        )
        row = c.sql.q(
            f"SELECT status, amount_paid, (SELECT COUNT(*) FROM payments WHERE penalty_id={pid}) "
            "AS pays "
            f"FROM penalties WHERE penalty_id={pid}"
        )[0]
        consistent = (row["status"] == "PAID" and row["pays"] == 1) or (
            row["status"] == "WAIVED" and row["pays"] == 0
        )
        outcomes.append(([st(x) for x in res], row, consistent))
    ok = all(
        cons and sorted(int(s.split()[0]) for s in ss) in ([200, 409], [201, 409])
        for ss, _, cons in outcomes
    )
    R.add(
        "TC-CONC-004",
        f"Pay và Waive song song (x{rounds})",
        "1 thành công + 1x409; PAID có 1 payment HOẶC WAIVED có 0",
        json.dumps(outcomes, default=str),
        ok,
        outcomes,
    )
    # CONC-005 double return
    outcomes = []
    for _ in range(rounds):
        rd = c.make_reader()
        code = c.make_book(1, "QA ConcRet")[1][0]
        ln = c.loan(rd["readerId"], code).j("loanId")
        res = parallel([partial(c.ret, ln), partial(c.ret, ln)])
        n = c.sql.scalar(f"SELECT COUNT(*) AS n FROM returns WHERE loan_id={ln}")
        outcomes.append((sorted(x.status for x in res), n))
    ok = all(s == [200, 409] and n == 1 for s, n in outcomes)
    R.add(
        "TC-CONC-005",
        f"2 POST /return song song cùng loan (x{rounds})",
        "1x200 + 1x409; đúng 1 return",
        json.dumps(outcomes),
        ok,
        outcomes,
    )


def t_invariants_final(c: Ctx):
    if not c.sql.enabled:
        return
    q = {
        "on_hold_without_ready": "SELECT COUNT(*) AS n FROM copies c WHERE c.status='ON_HOLD' AND "
        "NOT EXISTS "
        "(SELECT 1 FROM reservations r WHERE r.assigned_copy_id=c.copy_id AND r.status='READY')",
        "on_loan_without_active_loan": "SELECT COUNT(*) AS n FROM copies c WHERE "
        "c.status='ON_LOAN' AND NOT EXISTS "
        "(SELECT 1 FROM loans l WHERE l.copy_id=c.copy_id AND l.status='ACTIVE')",
        "copy_with_2_active_loans": "SELECT COUNT(*) AS n FROM (SELECT copy_id FROM loans WHERE "
        "status='ACTIVE' "
        "GROUP BY copy_id HAVING COUNT(*)>1) x",
        "penalty_multi_payment_full": "SELECT COUNT(*) AS n FROM penalties p WHERE (SELECT "
        "SUM(amount) FROM payments "
        "WHERE penalty_id=p.penalty_id) > p.amount",
        "readers_over_limit": "SELECT COUNT(*) AS n FROM readers r JOIN memberships m ON "
        "m.reader_id=r.reader_id AND m.status='ACTIVE' "
        "JOIN membership_types t ON t.membership_type_id=m.membership_type_id WHERE "
        "(SELECT COUNT(*) FROM loans l WHERE l.reader_id=r.reader_id AND l.status='ACTIVE') > "
        "t.max_active_loans",
    }
    out = {k: c.sql.scalar(v) for k, v in q.items()}
    c.res.add(
        "TC-INV-008",
        "Bất biến toàn DB sau khi chạy P2 (SQL)",
        "0 ở mọi kiểm tra",
        json.dumps(out),
        all(v == 0 for v in out.values()),
        out,
    )


def t_error_hygiene(c: Ctx, all_bodies: list):
    leaked = [
        b
        for b in all_bodies
        if isinstance(b, (dict, str))
        and any(
            k in json.dumps(b, ensure_ascii=False)
            for k in ("StackTrace", "   at ", "SqlException", "Microsoft.Data.SqlClient")
        )
    ]
    c.res.add(
        "TC-SEC-017",
        "Không lộ stack trace/SQL trong body lỗi",
        "0 response lỗi chứa stack/SQL",
        f"{len(leaked)} / {len(all_bodies)} response lỗi",
        not leaked,
        leaked[:3],
    )


# ============================================================================= main
def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    ap.add_argument("--base", default=os.environ.get("QA_BASE", "http://localhost:5204"))
    ap.add_argument(
        "--db",
        default=os.environ.get("QA_DB"),
        help="SqlClient connection string (LocalDB/SQL Server)",
    )
    ap.add_argument("--no-sql", action="store_true")
    ap.add_argument("--rounds", type=int, default=5, help="số lượt lặp cho mỗi test đồng thời")
    ap.add_argument("--out", default=str(EVIDENCE_DIR))
    args = ap.parse_args()

    env = load_env()
    api, res = Api(args.base), Results()
    sql = Sql(None if args.no_sql else args.db)
    c = Ctx(api, sql, res, env)
    creds = {
        "admin": (env.get("ADMIN_USERNAME", "admin"), env.get("ADMIN_PASSWORD")),
        "librarian": (env.get("LIBRARIAN_USERNAME", "librarian"), env.get("LIBRARIAN_PASSWORD")),
        "manager": (env.get("MANAGER_USERNAME", "manager"), env.get("MANAGER_PASSWORD")),
        "reader": (env.get("READER1_USERNAME", "reader"), env.get("READER1_PASSWORD")),
    }
    for k, (u, p) in creds.items():
        if not p:
            print(
                f"Thiếu mật khẩu cho {k} (đặt {k.upper()}_PASSWORD trong "
                "tests/api-collection/.env)",
                file=sys.stderr,
            )
            return 2
        r = api.call("POST", "/auth/login", body={"username": u, "password": p})
        if r.status != 200:
            print(f"Đăng nhập {u} thất bại: {r.status} {r.body}", file=sys.stderr)
            return 2
        c.tok[k] = r.j("accessToken")
        c.me[k] = api.call("GET", "/auth/me", c.tok[k]).body or {}

    # danh mục QA dùng chung
    lib = c.tok["librarian"]
    c.author_id = api.call("POST", "/authors", lib, {"fullName": f"QA Author {RUN}"}).j("authorId")
    c.publisher_id = api.call("POST", "/publishers", lib, {"name": f"QA Publisher {RUN}"}).j(
        "publisherId"
    )
    c.category_id = api.call("POST", "/categories", lib, {"name": f"QA Category {RUN}"}).j(
        "categoryId"
    )
    c.seed_category = api.call("GET", "/categories", lib).j(0, "categoryId") or c.category_id

    # fixtures cho nhóm security: loan + reservation thuộc reader2 (readerId=2 trong seed)
    r2_loans = (
        api.call("GET", "/loans?readerId=2&status=ACTIVE&size=5", lib).j("items", default=[]) or []
    )
    sec_book, sec_codes = c.make_book(1, "QA Sec")
    sec_loan = c.loan(2, sec_codes[0]).j("loanId") if not r2_loans else r2_loans[0]["loanId"]
    blocker = c.make_reader()
    sb, sc = c.make_book(1, "QA SecRes")
    c.loan(blocker["readerId"], sc[0])
    sec_res = api.call("POST", "/reservations", lib, {"bookId": sb, "readerId": 2}).j(
        "reservationId"
    )
    spoof_book, spoof_codes = c.make_book(1, "QA Spoof")
    c.loan(blocker["readerId"], spoof_codes[0])
    any_pen = api.call("GET", "/penalties?status=UNPAID&size=1", lib).j("items", 0, "penaltyId")
    fx = {
        "sec_loan_r2": sec_loan,
        "sec_res_r2": sec_res,
        "any_book": sec_book,
        "any_penalty": any_pen,
        "sec_spoof_book": spoof_book,
    }

    started = time.time()
    groups = [
        ("smoke", lambda: t_smoke(c)),
        ("auth", lambda: t_auth(c)),
        ("security", lambda: t_security(c, fx)),
        ("admin-users", lambda: t_admin_users(c)),
        ("catalogue", lambda: t_catalogue(c)),
        ("readers", lambda: t_readers(c)),
        ("lending", lambda: t_lending(c)),
        ("reservations", lambda: t_reservations(c)),
        ("penalties", lambda: t_penalties(c)),
        ("concurrency", lambda: t_concurrency(c, args.rounds)),
        ("invariants", lambda: t_invariants_final(c)),
    ]
    error_bodies: list = []
    orig_call = api.call

    def tracking_call(*a, **kw):
        r = orig_call(*a, **kw)
        if r.status >= 400:
            error_bodies.append(r.body)
        return r

    api.call = tracking_call  # type: ignore[method-assign]
    for name, fn in groups:
        try:
            fn()
        except Exception as e:  # noqa: BLE001 — ghi lại lỗi runner thay vì dừng toàn bộ
            res.add(f"RUNNER-{name}", f"Lỗi runner trong nhóm {name}", "-", repr(e)[:300], None)
    t_error_hygiene(c, error_bodies)

    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    summary = {
        k: sum(1 for i in res.items if i["result"] == k) for k in ("Pass", "Fail", "Blocked")
    }
    meta = {
        "run": RUN,
        "base": args.base,
        "sql": sql.enabled,
        "rounds": args.rounds,
        "finishedUtc": dt.datetime.now(dt.UTC).isoformat(),
        "durationSec": round(time.time() - started, 1),
        "httpRequests": len(api.log),
        "summary": summary,
    }
    (out / "results.json").write_text(
        json.dumps(
            {"meta": meta, "results": redact(res.items)}, ensure_ascii=False, indent=2, default=str
        ),
        encoding="utf-8",
    )
    lines = [
        f"# Kết quả chạy API test — run `{RUN}`",
        "",
        f"- Base URL: `{args.base}` — SQL checks: `{sql.enabled}` — concurrency rounds: "
        f"`{args.rounds}`",
        f"- Kết thúc: `{meta['finishedUtc']}` — {meta['durationSec']}s — {meta['httpRequests']} "
        "HTTP requests",
        f"- **Tổng: {summary['Pass']} Pass / {summary['Fail']} Fail / {summary['Blocked']} "
        "Blocked**",
        "",
        "| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |",
        "|---|---|---|---|---|---|",
    ]
    for i in sorted(res.items, key=lambda x: x["id"]):
        cell = lambda s: str(s).replace("|", "\\|").replace("\n", " ")  # noqa: E731
        lines.append(
            f"| {i['id']} | {cell(i['title'])} | {cell(i['expected'])} | {cell(i['actual'])} | "
            f"**{i['result']}** | {cell(i['note'])} |"
        )
    (out / "api-test-report.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"\nSummary: {summary} -> {out}")
    return 0 if summary["Fail"] == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
