# Test Plan — SSI-02 Library Lending and Resource Management System

> **Owner:** TV4 (QA, AI Docs & Report Lead) — `plans/TV4-QA-DOCUMENTATION.md` Phase 1–5  
> **Phiên bản:** v1.3 (`2026-12-15`) — v1.0 dựng từ `docs/*.md` (Baseline v1.0); v1.1–v1.2 đối chiếu và chạy thật trên `main` `d69abd8`; **v1.3 hợp nhất với test plan trên `main` (PR #8) và chạy regression trên `main` `32412fc`** (§10).  
> **Trạng thái (regression `main` `32412fc`, LocalDB, mỗi phase một DB QA mới):** **P2** `run_api_tests.py` **97 Pass / 3 Fail** (trước: 86/12) — **P3** `run_phase34_tests.py --phase 3` **30 Pass / 6 Fail** (trước: 29/6) — **P4** `--phase 4` trên Seed gốc **14 Pass / 1 Fail / 1 Blocked** (trước: 13/1/1) — **P5 tập dượt local** `run_local_e2e.py` **13 Pass / 0 Fail / 1 Blocked** (trước: 9/4/1). Tổng 183 case: **154 Pass / 10 Fail / 2 Blocked / 17 Pending** (`TC-UI-*`, `TC-E2E-*` trên bản deploy — nhóm đã có báo cáo Playwright `deployed-e2e-report.md`, TV4 chưa tự chạy lại). Evidence: `tests/evidence/p2|p3|p4|p5-local/`; kết quả trước regression xem commit `f51026a`. Cột `Actual Result`/`Pass/Fail`/`Evidence` chỉ được điền từ output thật.  
> **Bộ xUnit của nhóm** (`tests/LibraryManagement.Tests`, 45 test): TV4 chạy lại `dotnet test` trên `32412fc` → **45/45 Pass**.

---

## 1. Phạm vi & Chiến lược

| Hạng mục | Nội dung | Phase TV4 thực thi | Công cụ |
|---|---|---|---|
| API Positive/Negative & RBAC | 4 roles, JWT, ownership, CRUD, status codes, error envelope | P2 | `tests/api-collection/*.http` (VS Code REST Client) |
| Business Rules | BR-01 → BR-05 (hạn mức, FIFO, chặn gia hạn x2, phạt/miễn phạt) | P2 | `.http` + `sqlcmd` kiểm tra DB |
| Concurrency | Double-loan, borrow-limit race, double-pay | P2 | Script gửi request song song (barrier) — tạo ở P2 |
| State Invariants | `Copy`/`Reservation`/`Loan`, seed consistency | P2 | `.http` + SQL |
| Boundary | Giá trị biên ngày/hạn mức/độ dài DTO — **nguồn rút ra ≥ 1 rule revised** | P3 | `.http` + SQL thay đổi ngày test |
| XML/XSD | 1 valid + 2 invalid, 0 partial update, UTF-8 round-trip | P3 | `.http` (multipart) + `xmllint`/`lxml` + row count |
| Report Reconciliation | 7 chỉ số, drill-down, export | P4 | SQL thủ công vs API vs UI |
| UI Resilience & Responsive | `390px`, `401` redirect, loading/error, `unhandledrejection` | P5 | Trình duyệt DevTools trên bản deployed |
| E2E Deployed | FE → Deployed API → DB → Dashboard → XML/XSD | P5 | Trình duyệt + HAR |

**Môi trường:** Local Docker Compose (`http://localhost:8080/api`) cho P2–P4; **Deployed FE + Deployed BE** bắt buộc cho P5.  
**Tiêu chí dừng (Exit criteria):** 100% test case `Critical`/`High` đạt; 0 lỗi `500`; 0 partial update XML; số liệu Report khớp 100%; mọi bug đã fix có regression test lại.  
**Quy ước mức ưu tiên:** `C` = Critical (đề bài bắt buộc / có thể bị Incomplete), `H` = High, `M` = Medium.

### 1.0. Đối chiếu Contract ↔ Implementation thực tế (`d69abd8` → `32412fc`, `2026-12-15`)

Backend thật từng khác `docs/api-contract.md` ở nhiều điểm. Runner kiểm thử theo **hành vi thật**; điểm nào lệch **business rule / yêu cầu đề bài** được ghi thành bug (§7), điểm chỉ khác cú pháp được ghi ở đây. PR #8 (`main` `32412fc`) đã sửa code và cập nhật contract (`docs/api-contract.md` §5.1) — cột cuối là trạng thái TV4 quan sát được khi chạy regression.

| Hạng mục | Contract v1.0 | Implementation `d69abd8` | `main` `32412fc` (TV4 regression) |
|---|---|---|---|
| Tên role | `Administrator`, `Librarian`, `Reader`, `LibraryManager` | `ADMINISTRATOR`, `LIBRARIAN`, `READER`, `LIBRARY_MANAGER` | Không đổi; FE map tên hiển thị |
| Login response | `token`, `user.role` | `accessToken`, `tokenType`, `expiresIn`, `user.roleName` | Thêm alias `token`, `user.role`, `id` |
| Phân trang | `page` từ 1, `pageSize` | `page` từ 0, `size` (1–100) | `page` từ 1 (`0` được chuẩn hóa thành 1), nhận cả `pageSize` và `size`; response có `pageSize` + `size` |
| Error envelope | `{status,title,detail,errors}` | `{timestamp,status,code,message,path,fieldErrors[{field,message}]}` | Không đổi (contract §4 đã cập nhật) |
| Tạo loan | `{readerId, copyId}` | `{readerId \| cardNumber, copyCode, reservationId?}` | Nhận `copyId` **hoặc** `copyCode`, thêm `note` — BUG-17 đóng |
| Thanh toán phạt | `POST /penalties/{id}/pay` full-payment-only | `POST /penalties/{id}/payments` `{amount, paymentMethod}`, trả từng phần | Thêm alias `/pay` + `paidAmount`/`method`; contract chọn trả từng phần — BUG-06, BUG-18 đóng |
| Đổi trạng thái copy | `PUT /copies/{id}/status` | `PATCH /copies/{id}/status` | Nhận cả `PUT` và `PATCH` |
| Hủy reservation | `DELETE /reservations/{id}` | `POST /reservations/{id}/cancel` (và `DELETE`) | Không đổi |
| Enum trạng thái | `Available/Loaned/Reserved…`, `ReadyForPickup` | `AVAILABLE/ON_LOAN/ON_HOLD/DAMAGED/LOST/WITHDRAWN`, `READY`; Loan `ACTIVE/RETURNED/LOST` | Không đổi; history ghi thêm `RENEWED`, `OVERDUE` |
| ISBN | ISBN-10/13 có gạch | Chỉ 13 chữ số liền | Nhận ISBN-13 có gạch; **vẫn từ chối ISBN-10** (contract nói nhận) — BUG-13 còn mở |
| `LoanStatusHistory` | Bắt buộc | **Không tồn tại** | Bảng `loan_status_history` + `statusHistory` trong `GET /loans/{id}` + `GET /loans/{id}/history` — BUG-01 đóng |
| `/api/users` cho `LIBRARY_MANAGER` | Chỉ `Administrator` | Manager đọc được | Contract cập nhật: Manager được đọc, không được sửa — BUG-07 đóng |
| Membership | `Tier` + `MaxBorrowLimit` | Bảng `membership_types` | Register tự tạo membership `Standard` 1 năm |

### 1.1. Tham số nghiệp vụ dùng khi kiểm thử (đề xuất — cập nhật khi nhóm chốt)

> **Giá trị thật trong Seed (`DbSeeder.cs`, đã dùng cho P2):** Standard: tối đa 5 loan, 14 ngày, gia hạn 2 lần × 7 ngày, 3 reservation, phạt 1.00/ngày (trần 25.00/loan), chặn mượn khi nợ ≥ 10.00 · Student: 8 loan, 21 ngày, 3 lần gia hạn, phạt 0.50/ngày, ngưỡng 15.00 · Premium: 12 loan, 30 ngày, 3 lần × 14 ngày, ngưỡng 25.00 · Giữ chỗ 3 ngày. Bảng đề xuất bên dưới là giá trị v1.0 trước khi có code.

| Ký hiệu | Giá trị đề xuất (`docs/requirements.md` §5) | Ghi chú cho tester |
|---|---|---|
| `LIMIT_STD` / `LIMIT_PRE` | 5 / 8 | Boundary: mượn cuốn thứ `LIMIT` (OK) vs `LIMIT+1` (`409`) |
| `LOAN_DAYS` | 14 | `DueDate = LoanDate + 14d` |
| `MAX_RENEW` | 1 lần, +7 ngày | Lần gia hạn thứ 2 → `409` |
| `HOLD_DAYS` | 3 | `HoldExpiresAt = ReturnDate + 3d` |
| `DAILY_FINE` | 5.000 VND | `Amount = (ReturnDate.Date - DueDate.Date).Days * 5000` |
| `UNPAID_BLOCK` | `> 0` | Có bất kỳ `Penalty` `Unpaid` → chặn mượn mới |

> Nếu nhóm đổi bất kỳ tham số nào, TV4 cập nhật bảng này **và** `Expected Result` của các test liên quan trước khi chạy.

### 1.2. Dữ liệu & tài khoản kiểm thử

- Demo accounts thật từ Seed: `admin` (`ADMINISTRATOR`), `librarian` (`LIBRARIAN`), `manager` (`LIBRARY_MANAGER`), `reader` (`READER`, readerId 1), cùng `reader2`..`reader4`. Mật khẩu demo do TV1 công bố trong `DbSeeder.cs`.
- Tài khoản phụ cho test ownership: `reader2` (readerId 2) có sẵn trong seed; runner tự tạo thêm độc giả/sách/bản sao có hậu tố `QA<run>` cho mỗi lần chạy.
- Mật khẩu **không** ghi trong repo; tester đặt trong `tests/api-collection/.env` (bị `.gitignore`), xem `tests/api-collection/README.md`.
- Kiểm tra DB bằng `sqlcmd` trong container `ssi02-sqlserver` (DB `LibraryManagementDb`).

---

## 2. Danh mục Requirement ID dùng để truy vết

| Req ID | Nội dung | Nguồn |
|---|---|---|
| `BR-01` | Borrowing Limit + thẻ còn hạn/`Active` + không có phạt `Unpaid` + nhất quán đồng thời | requirements §5.1 |
| `BR-02` | Reservation Queue FIFO + bất biến `Copy`/`Reservation` | requirements §5.2 |
| `BR-03` | Block Renewal When Overdue | requirements §5.3 |
| `BR-04` | Block Renewal When Reserved (độc giả khác `Pending`/`ReadyForPickup`) | requirements §5.4 |
| `BR-05` | Penalty quá hạn + Pay (full-payment) + Waive (`LibraryManager`/`Administrator`, bắt buộc lý do) | requirements §5.5 |
| `REQ-AUTH` | JWT Bearer, 4 roles, ownership, register luôn `Reader` | api-contract §2 |
| `REQ-CRUD` | CRUD + search/filter/sort/pagination + `201`+`Location` | api-contract §3.1–3.2 |
| `REQ-ERR` | Error envelope `camelCase`, không lộ stack trace, status codes chuẩn | api-contract §5 |
| `REQ-VAL` | DTO `[MaxLength]`, ISBN, FK tồn tại → `400` (không `500`) | api-contract §4 |
| `REQ-HIST` | `LoanStatusHistory` multi-step workflow | architecture §7 |
| `REQ-MIG` | EF Core Migrations (`__EFMigrationsHistory`), Seed nhất quán | TV1 P2, P7 |
| `REQ-XML` | XSD validate trước DB, lỗi dòng/cột, rollback, UTF-8 export round-trip | integration Phần A |
| `REQ-RPT` | 7 chỉ số, dashboard, drill-down, export, `fromDate > toDate` → `400` | integration Phần B |
| `REQ-UI` | Client validation, RBAC menu/route, `390px`, `401` redirect, loading/error | TV3 plan |
| `REQ-DEP` | Deploy 2 tầng, FE gọi Deployed BE, `/health` | deployment.md |

---

## 3. Ma trận bao phủ Roles × Chức năng (Expected)

`✔` = được phép (2xx), `✖` = `403`, `own` = chỉ dữ liệu của chính mình (khác ID → `403`), `—` = không áp dụng. Mỗi ô `✖` có ít nhất 1 test case `403` tương ứng ở §4.2.

| Chức năng / Endpoint | Administrator | Librarian | LibraryManager | Reader | Anonymous |
|---|:-:|:-:|:-:|:-:|:-:|
| `GET /api/books`, `/books/{id}` | ✔ | ✔ | ✔ | ✔ | ✔ |
| `POST/PUT/DELETE /api/books`, copies, authors, publishers, categories | ✔ | ✔ | ✖ | ✖ | `401` |
| `PUT /api/copies/{id}/status` | ✔ | ✔ | ✖ | ✖ | `401` |
| `GET /api/readers` | ✔ | ✔ | ✔ | ✖ | `401` |
| `GET /api/readers/{id}` | ✔ | ✔ | — *(chưa định nghĩa, xem OQ-04)* | own | `401` |
| `POST/PUT/DELETE /api/readers`, memberships | ✔ | ✔ | ✖ | ✖ | `401` |
| `GET /api/loans`, `/loans/{id}` | ✔ | ✔ | ✔ | own | `401` |
| `POST /api/loans`, `/loans/{id}/return` | ✔ | ✔ | ✖ | ✖ | `401` |
| `POST /api/loans/{id}/renew` | ✔ | ✔ | ✖ | own | `401` |
| `GET/POST /api/reservations`, `DELETE /{id}` | ✔ | ✔ | ✖ | own | `401` |
| `GET /api/penalties` | ✔ | ✔ | ✔ | own | `401` |
| `POST /api/penalties/{id}/pay` | ✔ | ✔ | ✖ | ✖ | `401` |
| `POST /api/penalties/{id}/waive` | ✔ | ✖ | ✔ | ✖ | `401` |
| `POST /api/xml/catalog/import` | ✔ | ✔ | ✖ | ✖ | `401` |
| `GET /api/xml/catalog/export` | ✔ | ✔ | ✔ | ✖ | `401` |
| `GET /api/reports/*` | ✔ | ✔ | ✔ | ✖ | `401` |
| `/api/users*` | ✔ | ✖ | ✖ | ✖ | `401` |

---

## 4. Test Cases (9 trường bắt buộc)

> **Cột cố định:** `Test ID` | `Requirement/Task ID` | `Preconditions` | `Input` | `Test Steps` | `Expected Result` | `Actual Result` | `Pass/Fail` | `Evidence`.  
> Tên request trong cột `Test Steps` tham chiếu tới `# @name` trong `tests/api-collection/*.http`. Evidence lưu tại `tests/evidence/<phase>/<Test ID>.*` (ảnh/response/SQL output).

### 4.1. Smoke & Migrations (`SMK`)

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-SMK-001 | `REQ-DEP` / TV4-P2-T1 | Backend + SQL Server chạy | `GET /health` | `00-smoke.http` → `health` | `200 OK`, xác nhận kết nối DB | 200 Healthy/Connected | **Pass** | `p2/results.json` run `1215155635` |
| TC-SMK-002 | `REQ-DEP` / TV4-P2-T1 | Backend chạy | `GET /swagger/index.html` | Mở trình duyệt / `swagger` | `200`, Swagger UI có nút Authorize (Bearer) | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SMK-003 | `REQ-MIG` / TV4-P2-T1 | DB vừa khởi tạo qua Migrations | SQL `SELECT * FROM __EFMigrationsHistory` | Chạy `sqlcmd` (xem §6) | Bảng tồn tại, ≥ 1 migration; **không** dùng `EnsureCreated()` | 2 migration | **Pass** | `p2/results.json` run `1215155635` |
| TC-SMK-004 | `REQ-MIG` / TV4-P2-T1 | Như trên | SQL liệt kê bảng + index | `INFORMATION_SCHEMA.TABLES`, `sys.indexes` | ≥ 15 bảng nghiệp vụ; có index `IX_Loans_CopyId_Open` (filtered), unique `Returns(LoanId)`, `Payments(PenaltyId)` | 18 bảng; index=['IX_loans_copy_id', 'IX_loans_reservation_id', 'IX_payments_reference_no', 'IX_returns_loan_id']; bảng status history=1 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SMK-005 | `REQ-MIG` / TV4-P2-T5(f) | Seed đã chạy | SQL đối soát seed | Truy vấn §6 Q-SEED-1..4 | 0 dòng vi phạm: `Renewal.NewDueDate` cuối == `Loan.DueDate`; `RenewalCount` == số `Renewal`; `Loan.Status` == `ToStatus` cuối trong history; `Copy.Status` khớp loan/reservation mở | {"renewal_last_vs_due": 0, "renewal_count_mismatch": 0, "on_loan_without_active_loan": 0, "on_hold_without_ready_reservation": 0, "active_loan_copy_not_on_loan": 0} | **Pass** | `p2/results.json` run `1215155635` |
| TC-SMK-006 | `REQ-AUTH` / TV4-P7-T3 | Seed đã chạy | 4 demo accounts | `00-smoke.http` → `loginAdmin`, `loginLibrarian`, `loginManager`, `loginReader1` | Cả 4 trả `200` + `token`, `user.role` đúng | {"admin": "ADMINISTRATOR", "librarian": "LIBRARIAN", "manager": "LIBRARY_MANAGER", "reader": "READER"} | **Pass** | `p2/results.json` run `1215155635` |

### 4.2. Security — JWT, RBAC & Ownership (`AUTH`, `SEC`)

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-AUTH-001 | `REQ-AUTH` / TV4-P2-T1 | Seed | `librarian` + mật khẩu đúng | `01-auth-security.http` → `loginLibrarian` | `200`, có `token`, `user.role = Librarian`, `readerId = null` | 200 role=LIBRARIAN readerId=None | **Pass** | `p2/results.json` run `1215155635` |
| TC-AUTH-002 | `REQ-AUTH` | Seed | `librarian` + mật khẩu sai | → `loginWrongPassword` | `401`, envelope `{status,title,detail}`, không tiết lộ user tồn tại hay không | 401 INVALID_CREDENTIALS | **Pass** | `p2/results.json` run `1215155635` |
| TC-AUTH-003 | `REQ-AUTH`, `REQ-VAL` | — | Body thiếu `password` | → `loginMissingField` | `400` + `errors` | 400 VALIDATION_FAILED | **Pass** | `p2/results.json` run `1215155635` |
| TC-AUTH-004 | `REQ-AUTH` | Token hợp lệ | `GET /api/auth/me` | → `meLibrarian` | `200`, đúng username/role | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-AUTH-005 | `REQ-AUTH` / TV4-P2-T1 | `reader2` chưa tồn tại | Register kèm `"role":"Administrator"` | → `registerWithRoleInjection` rồi `meReader2` | `201`/`200`; `user.role = Reader`; tạo `Reader` + `Membership Standard`; **không** thành Administrator | 201 role=READER readerId=7 | **Pass** | `p2/results.json` run `1215155635` |
| TC-AUTH-006 | `REQ-AUTH` | `reader2` đã tồn tại | Register trùng username | → `registerDuplicate` | `409` | 409 DUPLICATE_USERNAME | **Pass** | `p2/results.json` run `1215155635` |
| TC-AUTH-007 | `REQ-AUTH`, `BR-01` | Độc giả vừa tự đăng ký ở TC-AUTH-005 | Thủ thư tạo loan cho `readerId` mới | Runner `t_auth` | `201` — register tự tạo membership `Standard` `ACTIVE` (Revision 1 trong `boundary-rule-revision.md`) | 201 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-001 | `REQ-AUTH` / TV4-P2-T1 | — | Không header `Authorization` | → `noTokenLoans` (`GET /api/loans`) | `401` | 401 UNAUTHORIZED | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-002 | `REQ-AUTH` / TV4-P2-T1 | — | JWT tự ký bằng key mẫu `.env.example` / key sai, payload `role=Administrator` | → `forgedTokenUsers` (token tạo theo §6.3) | `401` (Production không dùng secret mẫu) | 401 UNAUTHORIZED | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-003 | `REQ-AUTH` | — | Token hỏng (`Bearer abc.def.ghi`) | → `malformedToken` | `401`, không `500` | 401 UNAUTHORIZED | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-004 | `REQ-AUTH` | Token hết hạn (đổi giờ hệ thống hoặc chờ hết `exp`) | `GET /api/auth/me` | Gọi với token cũ | `401` | Pending | Pending | Pending |
| TC-SEC-005 | `REQ-AUTH` / TV4-P2-T1 | Token `librarian` | `GET /api/users` | → `librarianUsers` | `403` | 403 FORBIDDEN | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-006 | `REQ-AUTH` | Token `admin` | `GET /api/users`, `PUT /api/users/{id}/status` khóa `reader2` | → `adminUsers`, `adminLockUser`, rồi đăng nhập `reader2` | `200`; `reader2` bị khóa đăng nhập nhận `401`/`403` theo thiết kế; mở khóa lại sau test | GET 200; khóa 200; token cũ 401; mở khóa 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-007 | `REQ-AUTH` / TV4-P2-T1 | Token `manager` | `POST /api/loans/{id}/renew` | → `managerRenew` | `403` | 403 FORBIDDEN | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-008 | `REQ-AUTH` / TV4-P2-T1 | Token `manager` | `POST /api/reservations` | → `managerReserve` | `403` | 403 FORBIDDEN | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-009 | `BR-05`, `REQ-AUTH` | Token `librarian`, `reader1` | `POST /api/penalties/{id}/waive` | → `librarianWaive`, `readerWaive` | Cả hai `403` | 403 / 403 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-010 | `REQ-AUTH` | Token `reader1` | `POST /api/books`, `POST /api/loans`, `POST /api/penalties/{id}/pay`, `GET /api/reports/dashboard`, `POST /api/xml/catalog/import` | → `readerForbiddenSet` | Tất cả `403` | {"POST /books": 403, "POST /loans": 403, "POST payments": 403, "GET /reports/dashboard": 403, "GET /dashboard/summary": 403} | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-011 | `REQ-AUTH` | Token `manager` | `POST /api/books`, `POST /api/loans`, `POST /api/xml/catalog/import` | → `managerForbiddenSet` | Tất cả `403` | {"POST /books": 403, "POST /loans": 403, "POST /xml/catalog/import": 403} | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-012 | `REQ-AUTH` / TV4-P2-T1 | `reader1`, `reader2` có dữ liệu | `reader1` gọi `GET /api/readers/{reader2Id}` | → `ownershipReaderDetail` | `403` | 403 FORBIDDEN | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-013 | `REQ-AUTH` | `reader2` có loan | `reader1` gọi `GET /api/loans/{loanOfReader2}` và `POST .../renew` | → `ownershipLoan`, `ownershipRenew` | `403` cả hai | 403 / 403 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-014 | `REQ-AUTH` | `reader2` có reservation | `reader1` gọi `DELETE /api/reservations/{resOfReader2}` | → `ownershipCancelReservation` | `403`; reservation không đổi | 403 FORBIDDEN | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-015 | `REQ-AUTH` | Token `reader1` | `GET /api/loans?readerId={reader2Id}`, `GET /api/penalties` | → `ownershipListFilter` | Chỉ trả dữ liệu của `reader1` (hoặc `403` khi cố lọc reader khác) — không lộ dữ liệu reader2 | loans owners=[1], penalties owners=[1], me=1 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-016 | `REQ-AUTH` | Token `reader1` | `POST /api/reservations` body `readerId = reader2Id` | → `reserveSpoofReaderId` | Reservation tạo cho `reader1` (lấy từ JWT) hoặc `403`; **không** tạo cho reader2 | 201 owner=1 | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-018 | `REQ-AUTH` | Token `manager` | `GET /api/users`; `PUT /api/users/1/status` | Runner `t_security` | `200` / `403` — contract §2 cập nhật ở `main` `32412fc` cho `LIBRARY_MANAGER` đọc `/api/users` (v1.2 mong đợi `403`; BUG-07 đóng theo contract) | 200 / 403 FORBIDDEN | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-019 | `REQ-AUTH` | Token `admin`, `librarian`; user QA `LIBRARIAN` mới | `POST /api/users`; `PUT /api/users/{id}/role` → `LIBRARY_MANAGER`; `PUT .../status` `isActive=false`; token cũ gọi `/auth/me`; librarian đổi role; admin tự hạ quyền và tự khóa | Runner `t_admin_users` | `201`; `200`; `200`; `401`; `403`; `409 SELF_ROLE_CHANGE_FORBIDDEN`; `409 SELF_DEACTIVATION_FORBIDDEN`; admin vẫn `ADMINISTRATOR` | {"create": 201, "role->MANAGER": "200 LIBRARY_MANAGER", "status->inactive": 200, "token cũ sau khóa": 401, "librarian đổi role": 403, "tự hạ quyền": "409 SELF_ROLE_CHANGE_FORBIDDEN", "tự khóa": "409 SELF_DEACTIVATION_FO… | **Pass** | `p2/results.json` run `1215155635` |
| TC-SEC-017 | `REQ-ERR` | Gây lỗi `500` có kiểm soát (nếu có) hoặc request bất thường | Quan sát body lỗi | Mọi response lỗi trong P2 | Không có `ex.Message`, SQL, stack trace trong `detail`; property `camelCase` | 0 / 90 response lỗi | **Pass** | `p2/results.json` run `1215155635` |

### 4.3. CRUD, Search & Validation (`CAT`, `RDR`)

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-CAT-001 | `REQ-CRUD` / TV4-P2-T1 | Token `librarian` | `GET /api/books?q=clean&page=1&pageSize=5&sortBy=title&sortDir=asc` | `02-catalogue.http` → `searchBooks` | `200`, `PagedResult` đủ `items,page,pageSize,totalItems,totalPages` | 200 keys=['items', 'page', 'pageSize', 'size', 'totalItems', 'totalPages'] | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-002 | `REQ-CRUD` | Seed | Lọc `categoryId`, `publisherId`, `availableOnly=true` | → `filterBooks` | Mọi item khớp filter; `availableOnly` chỉ trả sách có ≥ 1 copy `Available` | 200, 1 item | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-003 | `REQ-CRUD` | Seed | `pageSize=101`, `page=0` | → `pagingOutOfRange` | `400` (hoặc clamp về 100 / 1 theo quyết định — ghi rõ) | 400 VALIDATION_FAILED | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-004 | `REQ-CRUD` | Category/Publisher/Author tồn tại | Body sách hợp lệ ISBN mới | → `createBook` | `201` + header `Location` trỏ `/api/books/{id}`; `GET` lại khớp | 201 Location=http://localhost:5204/api/books/7317 | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-005 | `REQ-CRUD` | TC-CAT-004 đã tạo | Trùng ISBN | → `createBookDuplicateIsbn` | `409` | 409 DUPLICATE_ISBN | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-006 | `REQ-VAL` / TV4-P3-T1 | — | `isbn = "1234"` | → `createBookShortIsbn` | `400`; không tạo bản ghi (SQL count không đổi) | 400 VALIDATION_FAILED; books 7317->7317 | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-007 | `REQ-VAL` / TV4-P3-T1 | — | `authorIds = [999999]` | → `createBookUnknownAuthor` | `400`; không tạo bản ghi | 404 AUTHOR_NOT_FOUND | **Fail** | `p2/results.json` run `1215155635` |
| TC-CAT-008 | `REQ-VAL` | — | `authorIds = []`; `categoryId = 999999` | → `createBookEmptyAuthors`, `createBookUnknownCategory` | `400` cả hai | 400 VALIDATION_FAILED / 404 CATEGORY_NOT_FOUND | **Fail** | `p2/results.json` run `1215155635` |
| TC-CAT-009 | `REQ-CRUD` | Sách TC-CAT-004 | `PUT /api/books/{id}` đổi title | → `updateBook` | `200`/`204`; `GET` thấy title mới | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-010 | `REQ-CRUD` | Sách có copy đang `Loaned`/giữ chỗ | `DELETE /api/books/{id}` | → `deleteBookInUse` | `409` | 409 BOOK_IN_USE | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-011 | `REQ-CRUD` | Sách TC-CAT-004 không có copy mở | `DELETE /api/books/{id}` | → `deleteBook` | `204`; `GET` → `404` (hoặc trạng thái ngừng lưu hành theo thiết kế) | 204, GET 404 | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-012 | `REQ-CRUD` | Sách tồn tại | `POST /api/books/{id}/copies` `CP-QA-001` | → `createCopy` | `201` + `Location`; `GET /api/books/{id}/copies` có copy mới | 201 Location=http://localhost:5204/api/copies/29 | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-013 | `REQ-CRUD` | TC-CAT-012 | Trùng `copyCode` | → `createCopyDuplicate` | `409` | 409 DUPLICATE_COPY_CODE | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-014 | `REQ-CRUD` | Token `librarian` | CRUD `authors`, `publishers`, `categories` (POST/GET/PUT/DELETE) | → `createAuthor`..`deleteCategory` | `POST` `201`+`Location`; `PUT` `200`/`204`; `DELETE` `204` | POST 201/201/201 Location=True; PUT 200; DELETE 204/204/204 | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-015 | `REQ-CRUD` | Category đang gắn với Book | `DELETE /api/categories/{id}` | → `deleteCategoryInUse` | `409` | 409 CATEGORY_IN_USE | **Pass** | `p2/results.json` run `1215155635` |
| TC-CAT-016 | `REQ-CRUD` | — | `GET /api/books/999999` | → `bookNotFound` | `404` envelope chuẩn | 404 BOOK_NOT_FOUND | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-001 | `REQ-CRUD` | Token `librarian` | `GET /api/readers?q=...&page=1` | `03-readers.http` → `listReaders` | `200` `PagedResult<ReaderDto>` | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-002 | `REQ-CRUD` | — | Tạo reader `RD-QA-001` | → `createReader` | `201` + `Location` | 201 Location=http://localhost:5204/api/readers/10 | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-003 | `REQ-CRUD` | TC-RDR-002 | Trùng `readerCode` | → `createReaderDuplicate` | `409` | 409 DUPLICATE_EMAIL | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-004 | `REQ-CRUD` | TC-RDR-002 | `PUT /api/readers/{id}` | → `updateReader` | `200`/`204` | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-005 | `REQ-CRUD` | TC-RDR-002 | Cấp `Premium` 12 tháng, `maxBorrowLimit=8` | → `createMembership` | `201` + `Location`; thẻ mới `Active` | 201 Location=http://localhost:5204/api/readers/10 | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-006 | `REQ-CRUD` | Reader có loan mở hoặc phạt `Unpaid` | `DELETE /api/readers/{id}` | → `deleteReaderInUse` | `409` | 409 READER_IN_USE | **Pass** | `p2/results.json` run `1215155635` |
| TC-RDR-007 | `REQ-VAL` | — | Email sai định dạng; thiếu `fullName` | → `createReaderInvalid` | `400` + `errors` theo field `camelCase` | 400 VALIDATION_FAILED fields=['email', 'fullName'] | **Pass** | `p2/results.json` run `1215155635` |

### 4.4. Business Rules — Loan, Return, Renewal, Reservation, Penalty (`LOAN`, `RES`, `REN`, `PEN`)

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-LOAN-001 | `BR-01`, `REQ-HIST` / TV4-P2-T2 | Copy `Available`, reader thẻ `Active`, không phạt, còn slot | `POST /api/loans` | `04-lending.http` → `createLoan` | `201` + `Location`; `status=Active`; `dueDate = loanDate + 14d`; Copy → `Loaned`; history `∅ → Active` | 201 Location=True status=ACTIVE due=2026-12-29 copy=ON_LOAN | **Pass** | `p2/results.json` run `1215155635` |
| TC-LOAN-002 | `BR-01` | Copy đang `Loaned` | Mượn lại copy đó | → `loanCopyNotAvailable` | `409` | 409 COPY_NOT_AVAILABLE | **Pass** | `p2/results.json` run `1215155635` |
| TC-LOAN-003 | `BR-01` / TV4-P2-T2 | Reader `Standard` đang có đúng 5 loan mở | Mượn cuốn thứ 6 | → `loanOverLimit` | `409`, message nêu vượt hạn mức; DB không thêm loan | [201, 201, 201, 201, 201] -> 409 BORROW_LIMIT_EXCEEDED | **Pass** | `p2/results.json` run `1215155635` |
| TC-LOAN-004 | `BR-01` | Membership `ExpiryDate` < hôm nay hoặc `Status != Active` | Mượn | → `loanExpiredMembership` | `409` (hoặc `400` theo thiết kế — thống nhất 1 mã) | 409 MEMBERSHIP_EXPIRED | **Pass** | `p2/results.json` run `1215155635` |
| TC-LOAN-005 | `BR-01` | Reader có `Penalty Unpaid` | Mượn | → `loanWithUnpaidPenalty` | `409` | 409 UNPAID_PENALTIES_BLOCKED | **Pass** | `p2/results.json` run `1215155635` |
| TC-LOAN-006 | `BR-01` | Copy `Damaged` / `Lost` / `Inactive` | Mượn | → `loanDamagedCopy` | `409` | set DAMAGED 200; loan 409 COPY_NOT_AVAILABLE | **Pass** | `p2/results.json` run `1215155635` |
| TC-LOAN-007 | `REQ-CRUD` | — | `readerId`/`copyId` không tồn tại | → `loanNotFoundRefs` | `404` hoặc `400` (không `500`) | 404 READER_NOT_FOUND | **Pass** | `p2/results.json` run `1215155635` |
| TC-RET-001 | `REQ-HIST` / TV4-P2-T4 | Loan mở, trả trước hạn, không có reservation | `POST /api/loans/{id}/return` | → `returnOnTime` | `200`, `copyStatus=Available`, `penaltyId=null`, `penaltyAmount=0`; history `→ Returned` | 200 penalty=None copy=AVAILABLE | **Pass** | `p2/results.json` run `1215155635` |
| TC-RET-002 | `REQ-HIST` | Loan đã trả | Trả lần 2 | → `returnTwice` | `409`; không tạo `Return` thứ 2 | 409 LOAN_ALREADY_CLOSED | **Pass** | `p2/results.json` run `1215155635` |
| TC-RET-003 | `BR-05`, `REQ-HIST` / TV4-P2-T4 | Loan quá hạn 3 ngày lịch (seed hoặc chỉnh `DueDate` qua SQL) | Return | → `returnLate` | `200`, `penaltyAmount = 3 × 5000 = 15000`; `Penalty Unpaid`; history có **đúng 1** `Active/Renewed → Overdue` rồi `Overdue → Returned` | 200 daysOverdue=12 penalty=12.0 UNPAID | **Pass** | `p2/results.json` run `1215155635` |
| TC-RET-004 | `REQ-HIST` / TV4-P2-T4 | Loan đã qua Active → Renewed → Returned | `GET /api/loans/{id}` + SQL bảng history | Runner `t_lending` | Response/DB có `statusHistory` ghi đủ các bước chuyển trạng thái | chain=['ACTIVE', 'RENEWED', 'RENEWED', 'RETURNED'] | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-001 | `BR-02` / TV4-P2-T2 | Book không còn copy `Available` | `reader1` đặt trước | `05-reservations.http` → `reserveReader1` | `201` + `Location`; `Pending`, `QueuePosition = 1`, `reservedCopyId=null` | 201 PENDING q=1 Location=True | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-002 | `BR-02` | TC-RES-001 | `reader2` đặt trước cùng book | → `reserveReader2` | `201`, `QueuePosition = 2` | 201 q=2 | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-003 | `BR-02` / TV4-P2-T2 | TC-RES-002; 1 loan của book được trả | Return | → `returnTriggersHold` rồi `listReservations` | Copy → `Reserved`; reservation **của reader1** (đầu FIFO) → `ReadyForPickup`, `reservedCopyId = copyId`, `holdExpiresAt = returnDate + 3d`; reader2 vẫn `Pending` | copy=ON_HOLD; R1=READY copy=QA1215155635-044 hold=2026-12-18T15:56:56.1400797; R2=PENDING | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-004 | `BR-02` | TC-RES-003 | `reader2` (hoặc librarian cho reader khác) mượn copy đang giữ cho reader1 | → `loanHeldCopyByOther` | `409` | 409 COPY_NOT_AVAILABLE | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-005 | `BR-02` | TC-RES-003 | Librarian tạo loan copy giữ chỗ cho `reader1` | → `loanHeldCopyByOwner` | `201`; reservation → `Fulfilled`; Copy → `Loaned` | 201 res=FULFILLED copy=ON_LOAN | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-006 | `BR-02` | Reader đã có reservation `Pending` cho cùng book | Đặt trước lần 2 | → `reserveDuplicate` | `409` | 409 DUPLICATE_RESERVATION | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-007 | `BR-02` | Book đang có copy `Available` | Đặt trước | → `reserveWhenAvailable` | Theo quyết định nhóm: `409` (khuyến nghị mượn trực tiếp) hoặc `201` — **ghi nhận OQ-05** | 409 COPY_AVAILABLE_NO_RESERVATION | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-008 | `BR-02` | Reservation `Pending` của reader1 | Reader1 hủy | → `cancelPending` | `204`; `Cancelled`; queue reader sau không bị “nhảy” sai thứ tự | 200 CANCELLED | **Pass** | `p2/results.json` run `1215155635` |
| TC-RES-009 | `BR-02` | Reservation `Fulfilled`/`Cancelled` | Hủy lại | → `cancelFinished` | `409` | 409 RESERVATION_CANNOT_BE_CANCELLED | **Pass** | `p2/results.json` run `1215155635` |
| TC-REN-001 | `REQ-HIST` / TV4-P2-T3 | Loan `Active`, chưa quá hạn, không ai đặt trước | Renew | `04-lending.http` → `renewOk` | `200`; `dueDate += 7d`; `renewalCount = 1`; `status=Renewed`; có `Renewal(OldDueDate, NewDueDate)` + history `Active → Renewed` | 200 prev=2026-12-29 new=2027-01-05 n=1 | **Pass** | `p2/results.json` run `1215155635` |
| TC-REN-002 | `BR-03` / TV4-P2-T3 | Loan quá hạn (`DueDate < UtcNow`) | Renew | → `renewOverdue` | `409`; DueDate không đổi | 409 RENEWAL_BLOCKED_OVERDUE | **Pass** | `p2/results.json` run `1215155635` |
| TC-REN-003 | `BR-04` / TV4-P2-T3 | Book của loan có reservation `Pending` của reader khác | Renew | → `renewWithQueue` | `409` | 409 RENEWAL_BLOCKED_RESERVED | **Pass** | `p2/results.json` run `1215155635` |
| TC-REN-004 | `BR-04` | Book có reservation `ReadyForPickup` của reader khác | Renew | → `renewWithReadyForPickup` | `409` | reservation=READY; renew 200 — CirculationService.RenewLoanAsync chỉ kiểm tra PENDING, bỏ sót READY | **Fail** | `p2/results.json` run `1215155635` |
| TC-REN-005 | `BR-04` | Reservation của reader khác đã `Cancelled`/`Expired` | Renew | → `renewAfterCancelled` | `200` (reservation kết thúc không chặn — integration §B.2) | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-REN-006 | `BR-03` | `renewalCount = MAX_RENEW` | Renew lần 2 | → `renewOverMax` | `409` | 200 / 409 MAX_RENEWALS_REACHED | **Pass** | `p2/results.json` run `1215155635` |
| TC-REN-007 | `REQ-AUTH` | Loan của `reader1` | `reader1` tự gia hạn | → `renewSelf` | `200` | 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-001 | `BR-05` / TV4-P2-T4 | Penalty `Unpaid` 15000 (TC-RET-003) | `GET /api/penalties` (librarian & reader1) | `06-penalties.http` → `listPenalties`, `listPenaltiesReader` | Có penalty đúng `amount`, `status=Unpaid`; reader chỉ thấy của mình | 200 total=6 | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-002 | `BR-05` | Như trên | `amount = 5` (thiếu) / `20` (thừa) trên phạt 12.00 | → `payPartial`, `payOver` | Thiếu: `201` `PARTIALLY_PAID`; thừa: `400` — contract `main` `32412fc` chọn thanh toán từng phần (v1.2 mong đợi `400`/`400`; BUG-06 đóng theo contract) | thiếu 201 (PARTIALLY_PAID) / thừa 400 PAYMENT_EXCEEDS_BALANCE | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-003 | `BR-05` / TV4-P2-T4 | Như trên | `paidAmount = 15000`, `Cash` | → `payFull` | `200`; `Paid`; đúng 1 `Payment` | 201 PAID remaining=0 | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-004 | `BR-05` | Penalty đã `Paid` | Pay lại / Waive | → `payAgain`, `waivePaid` | `409` | 409 PENALTY_ALREADY_SETTLED / 409 PENALTY_ALREADY_SETTLED | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-005 | `BR-05` / TV4-P2-T4 | Penalty `Unpaid` khác | `manager` waive kèm `reason` | → `waiveByManager` | `200`; `Waived`; `waiveReason` lưu đúng; không tạo `Payment` | 200 WAIVED reason=Miễn phạt lần đầu (QA) payments=0 | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-006 | `BR-05` | Penalty `Unpaid` | Waive thiếu `reason` / `reason` rỗng | → `waiveNoReason` | `400` | 400 VALIDATION_FAILED | **Pass** | `p2/results.json` run `1215155635` |
| TC-PEN-007 | `BR-01`, `BR-05` | Penalty của reader vừa `Paid`/`Waived` | Reader mượn mới | → `loanAfterPenaltySettled` | `201` (không còn bị chặn) | 201 | **Pass** | `p2/results.json` run `1215155635` |

### 4.5. Concurrency & State Invariants (`CONC`, `INV`) — TV4-P2-T5

> Thực thi bằng script gửi request song song có barrier (tạo ở Phase 2, lưu tại `tests/api-collection/concurrency/`). Mỗi case chạy **tối thiểu 10 lần**; Evidence = log status code từng lần + SQL đếm sau mỗi lần.

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-CONC-001 | `BR-01` / TV4-P2-T5(a) | 1 Copy `Available`; 2 reader đủ điều kiện | 2 `POST /api/loans` cùng `copyId` đồng thời | Script barrier → gửi cùng lúc | Đúng 1 `201`, 1 `409`; SQL: `COUNT(Loans WHERE CopyId=@c AND Status<>'Returned') = 1` | [[[201, 409], 1], [[201, 409], 1], [[201, 409], 1], [[201, 409], 1], [[201, 409], 1]] | **Pass** | `p2/results.json` run `1215155635` |
| TC-CONC-002 | `BR-01` / TV4-P2-T5(b) | Reader còn đúng 1 slot; 2 Copy `Available` khác nhau | 2 `POST /api/loans` song song | Script barrier | Đúng 1 `201`, 1 `409`; số loan mở == `MaxBorrowLimit` | [[[201, 409], 5], [[201, 409], 5], [[201, 409], 5], [[201, 409], 5], [[201, 409], 5]] | **Pass** | `p2/results.json` run `1215155635` |
| TC-CONC-003 | `BR-05` / TV4-P2-T5(c) | 1 Penalty `Unpaid` | 2 `POST /api/penalties/{id}/pay` song song (đủ tiền) | Script barrier | Đúng 1 `200`, 1 `409`; `COUNT(Payments WHERE PenaltyId=@p) = 1` | [[["201", "409 PENALTY_ALREADY_SETTLED"], 1], [["201", "409 PENALTY_ALREADY_SETTLED"], 1], [["201", "409 PENALTY_ALREADY_SETTLED"], 1], [["409 PENALTY_ALREADY_SETTLED", "201"], 1], [["409 PENALTY_ALREADY_SETTLED", "201"… | **Pass** | `p2/results.json` run `1215155635` |
| TC-CONC-004 | `BR-05` | 1 Penalty `Unpaid` | `pay` (librarian) và `waive` (manager) song song | Script barrier | Đúng 1 thành công, 1 `409`; trạng thái cuối nhất quán (`Paid` có 1 Payment **hoặc** `Waived` có 0 Payment) | [[["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true], [["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true], [["201", "409 PENALT… | **Pass** | `p2/results.json` run `1215155635` |
| TC-CONC-005 | `REQ-HIST` | 1 Loan mở | 2 `POST /api/loans/{id}/return` song song | Script barrier | 1 `200`, 1 `409`; đúng 1 `Return`, tối đa 1 `Penalty` | [[[200, 409], 1], [[200, 409], 1], [[200, 409], 1], [[200, 409], 1], [[200, 409], 1]] | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-001 | `BR-02` / TV4-P2-T5(d) | Copy đang `Loaned` (loan mở) | `PUT /api/copies/{id}/status` `Damaged` | `02-catalogue.http` → `copyStatusWhileLoaned` | `409`; Copy giữ `Loaned` | 409 COPY_ON_LOAN | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-002 | `BR-02` / TV4-P2-T5(d) | Copy giữ chỗ `ReadyForPickup` | `PUT .../status` `Available` | → `copyStatusWhileHeld` | `409` | 409 COPY_ON_HOLD | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-003 | `BR-02` | Copy `Available` | `PUT .../status` `Loaned` / `Reserved` | → `copyStatusManualLoaned` | `400` (cấm gán thủ công) | 400 VALIDATION_FAILED / 400 VALIDATION_FAILED | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-004 | `BR-02` | Copy `Available`, không loan/hold | `PUT .../status` `Damaged` rồi `Available` | → `copyStatusValid` | `200` cả hai | 200 / 200 | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-005 | `BR-02` / TV4-P2-T5(e) | Reservation `ReadyForPickup` (reader1) + `Pending` (reader2) | Reader1 hủy | `05-reservations.http` → `cancelReadyWithNext` | `204`; reader2 → `ReadyForPickup`, nhận `reservedCopyId`, `holdExpiresAt` mới; Copy giữ `Reserved` | cancel 200; R2=READY copy=QA1215155635-044; copyStatus=ON_HOLD | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-006 | `BR-02` / TV4-P2-T5(e) | Reservation `ReadyForPickup`, hàng đợi rỗng | Hủy | → `cancelReadyNoNext` | `204`; Copy → `Available`; **0 copy kẹt `Reserved`** (Q-INV-1) | 200; copy=AVAILABLE | **Pass** | `p2/results.json` run `1215155635` |
| TC-INV-007 | `BR-02` | Reservation `ReadyForPickup`, `HoldExpiresAt` đã qua (chỉnh SQL) | Gọi thao tác kích hoạt lazy expiration (mượn/trả/hủy liên quan) | → `lazyExpiration` | Reservation → `Expired`; copy chuyển người kế tiếp hoặc `Available` | Pending | Pending | Pending |
| TC-INV-008 | `BR-02` | Sau toàn bộ P2 | SQL Q-INV-1, Q-INV-2 | Chạy §6 | 0 copy `Reserved` không có reservation `ReadyForPickup` trỏ tới; 0 copy `Loaned` không có loan mở | {"on_hold_without_ready": 0, "on_loan_without_active_loan": 0, "copy_with_2_active_loans": 0, "penalty_multi_payment_full": 0, "readers_over_limit": 0} | **Pass** | `p2/results.json` run `1215155635` |

### 4.6. Boundary Testing (`BND`) — TV4-P3-T1 / P3-T2

> Mục tiêu kép: (1) kiểm tra biên; (2) **phát hiện ≥ 1 bất cập để chỉnh sửa business rule** (bắt buộc SSI-02). Các giả thuyết rủi ro xem §5 — test nào lộ ra vấn đề sẽ được ghi vào `AI-Usage/07-reflection.md` §2.

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-BND-001 | `BR-01` / TV4-P3-T1 | Reader `Standard` (MaxActiveLoans=5) có 4 loan mở | Mượn cuốn thứ 5 | Runner `run_phase34_tests.py` (P3) | `201` | pre=[201, 201, 201, 201]; 201 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-002 | `BR-01` | Ngay sau TC-BND-001 (5 loan mở) | Mượn cuốn thứ 6 | Runner `run_phase34_tests.py` (P3) | `409 BORROW_LIMIT_EXCEEDED` | 409 BORROW_LIMIT_EXCEEDED | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-003 | `BR-01` | Reader `Premium` (MaxActiveLoans=12) có 11 loan mở | Mượn cuốn 12, rồi 13 | Runner `run_phase34_tests.py` (P3) | `201` rồi `409` | 11 loan trước={201}; 201 / 409 BORROW_LIMIT_EXCEEDED | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-004 | `BR-05` | Loan có `due_date` = hôm nay (SQL) | `GET /loans/{id}` rồi return | Runner `run_phase34_tests.py` (P3) | `overdue=false`, `daysOverdue=0`, không penalty | GET overdue=False canRenew=True; return daysOverdue=0 penalty=None | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-005 | `BR-03`, `BR-05` | Như TC-BND-004 | Phân tích mốc quá hạn vs tiền phạt (BH-01) | Runner `run_phase34_tests.py` (P3) | Không có trường hợp 'Overdue nhưng phạt 0' (cùng một mốc ngày) | DueDate kiểu DateOnly: overdue khi today > DueDate, phạt = (today - DueDate) ngày — cùng một mốc — BH-01 không xảy ra do implementation dùng DateOnly cho DueDate | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-006 | `BR-05` | Loan `due_date` = hôm qua | Return | Runner `run_phase34_tests.py` (P3) | Penalty `1.00` (Standard 1.00/ngày) `UNPAID` | daysOverdue=1 amount=1.0 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-007 | `BR-03` | Loan `due_date` = hôm nay | Renew | Runner `run_phase34_tests.py` (P3) | `200` | 200 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-008 | `BR-03` | Như TC-BND-007 | Renew sau giờ hẹn trong ngày | Runner `run_phase34_tests.py` (P3) | Như TC-BND-007 (`DueDate` kiểu `DateOnly`, không có biên giờ) | Gộp vào TC-BND-007: DueDate là DateOnly nên không có biên giờ trong ngày | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-009 | `BR-03` | Loan `due_date` = hôm qua | Renew | Runner `run_phase34_tests.py` (P3) | `409 RENEWAL_BLOCKED_OVERDUE` | 409 RENEWAL_BLOCKED_OVERDUE | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-010 | `BR-01` | Membership `end_date` = hôm nay (SQL) | Mượn | Runner `run_phase34_tests.py` (P3) | `201` (thẻ còn hiệu lực hết ngày `end_date` — BH-02) | 201 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-011 | `BR-01` | Membership `end_date` = hôm qua | Mượn | Runner `run_phase34_tests.py` (P3) | `409 MEMBERSHIP_EXPIRED` | 409 MEMBERSHIP_EXPIRED | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-012 | `BR-02` | Reservation `READY`, `hold_expires_at` = hiện tại − 1 phút (SQL) | Độc giả khác mượn bản sao đang giữ | Runner `run_phase34_tests.py` (P3) | Reservation → `EXPIRED`, bản sao giải phóng (`201`) — BR-02 'hủy **hoặc hết hạn**' | loan 409 COPY_NOT_AVAILABLE; reservation=READY; copy=ON_HOLD — Không có cơ chế hết hạn giữ chỗ: HoldExpiresAt không được kiểm tra ở đâu | **Fail** | `p3/results.json` run `1215155428` |
| TC-BND-013 | `REQ-VAL` / TV4-P3-T1 | — | `fullName` 120 / 121 / 151 ký tự (DTO thật: `MaxLength(120)`) | Runner `run_phase34_tests.py` (P3) | `201` / `400` / `400` (không bao giờ `500`) | 201 / 400 VALIDATION_FAILED / 400 VALIDATION_FAILED | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-014 | `REQ-VAL` | — | `email` 150/151; `phone` 20/21/6 ký tự | Runner `run_phase34_tests.py` (P3) | `201`/`400`; `201`/`400`/`400` | 201/400; 201/400/400 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-015 | `REQ-VAL` | — | `title` 255 / 256 ký tự | Runner `run_phase34_tests.py` (P3) | `201` / `400` | 201 / 400 VALIDATION_FAILED | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-016 | `REQ-VAL` | — | `copyCode` 3 / 4 / 30 / 31 ký tự (regex thật `[A-Z0-9-]{4,30}`) | Runner `run_phase34_tests.py` (P3) | `400` / `201` / `201` / `400` | {"3": 400, "4": 201, "30": 201, "31": 400} | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-017 | `REQ-VAL`, `REQ-XML` / TV4-P3-T1 | — | ISBN qua API: `1234`, 12 số, 13 số hợp lệ, sai checksum, có gạch, ISBN-10 | Runner `run_phase34_tests.py` (P3) | `400`/`400`/`201`/`400`; có gạch & ISBN-10 xử lý **giống XML import** (chuẩn hóa) | {"1234": 400, "12 digits": 400, "13 valid": 201, "13 bad checksum": 400, "978-hyphen": 201, "isbn10": 400} — API nhận ISBN-13 (kể cả có gạch) nhưng từ chối ISBN-10, trong khi XML import chuẩn hóa ISBN-10 -> 2 quy tắc IS… | **Fail** | `p3/results.json` run `1215155428` |
| TC-BND-018 | `BR-05` | Penalty `UNPAID` | `reason` rỗng / toàn khoảng trắng / 256 / 1 / 255 ký tự (rule sau revision: `1..255`; trước đó `5..255`) | Runner `run_phase34_tests.py` (P3) | `400` / `400` / `400` / `200` / `200` — trước revision (run `1215124606`, `d69abd8`): 4 ký tự `400`, 5 ký tự `200` | {"0": 400, "blank": 400, "256": 400, "1": 200, "255": 200} | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-019 | `BR-05` | Penalty 3.00 | `amount` 3.01 / 0 / −1 / 0.001, rồi 3.00 | Runner `run_phase34_tests.py` (P3) | `400` ×4, rồi `201 PAID` | {"3.01": "400 PAYMENT_EXCEEDS_BALANCE", "0": "400 VALIDATION_FAILED", "-1": "400 VALIDATION_FAILED", "0.001": "400 VALIDATION_FAILED"}; exact 201 PAID | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-020 | `REQ-VAL`, `REQ-XML` | — | `publicationYear` API 999/1000/năm sau/năm sau+1/1449/2100 vs XML `Year=2100` | Runner `run_phase34_tests.py` (P3) | Một quy tắc năm thống nhất giữa DTO, XSD và export (BH-04) | API {"999": 400, "1000": 201, "2027": 201, "2028": 400, "1449": 201, "2100": 400}; XML Year=2100 import 200 — API cho 1000..năm sau, XSD cho 1450..2100: năm 1000-1449 tạo được qua API nhưng export bị Clamp thành 1450; n… | **Fail** | `p3/results.json` run `1215155428` |
| TC-BND-021 | `REQ-RPT` | Loan tạo hôm nay | `drill-down?dimension=month&toDate=<hôm nay>` | Runner `run_phase34_tests.py` (P3) | Loan hôm nay có trong kết quả (`toDate` inclusive — BH-03) | included=True | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-022 | `REQ-RPT` | — | `fromDate = toDate = hôm nay` | Runner `run_phase34_tests.py` (P3) | `monthlyLendingVolume` = SQL | 21 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-023 | `BR-01` / TV4-P3-T2 | Standard `BlockThreshold=10.00` | Nợ phạt 9.00 rồi 10.00, mượn mới | Runner `run_phase34_tests.py` (P3) | Theo `docs/requirements.md` §5 (đề xuất): có phạt `Unpaid` > 0 là chặn → `409` / `409` | nợ 9.00 -> 201; nợ 10.00 -> 409 UNPAID_PENALTIES_BLOCKED — Code chặn theo BlockThreshold của loại thẻ (>= 10.00), lệch quy tắc '> 0' trong requirements | **Fail** | `p3/results.json` run `1215155428` |
| TC-BND-024 | `BR-05` | Standard `MaxFinePerLoan=25.00` | Trả trễ 25 / 26 ngày | Runner `run_phase34_tests.py` (P3) | `25.00` / `25.00` (chạm trần) | 25.00 / 25.00 | **Pass** | `p3/results.json` run `1215155428` |
| TC-BND-026 | `REQ-XML` | — | Tạo sách năm 1200 qua API (DTO cho phép) rồi export XML | Runner `run_phase34_tests.py` (P3) | Export giữ `Year=1200` hoặc API từ chối ngay từ đầu (không đổi dữ liệu âm thầm) | POST 201; export Year=1450 — Export âm thầm đổi dữ liệu (Math.Clamp 1450..2100) | **Fail** | `p3/results.json` run `1215155428` |

### 4.7. XML / XSD (`XML`) — TV4-P3-T3

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-XML-001 | `REQ-XML` | `schemas/library-catalog.xsd`, 3 file mẫu (TV2 P4) | `xmllint --noout --schema` từng file | §6.2 | `catalog-valid.xml` validates; `catalog-invalid-schema.xml` **fails** với dòng/cột; `catalog-invalid-business.xml` validates (lỗi chỉ ở tầng nghiệp vụ) | {"catalog-invalid-business.xml": 0, "catalog-invalid-schema.xml": 3, "catalog-valid.xml": 0} | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-002 | `REQ-XML` / TV4-P3-T3 | Row count trước (Q-XML-1) | Import `catalog-valid.xml` | `09-xml.http` → `importValid` | `200`; `booksCreated`/`copiesCreated` khớp file; row count tăng **đúng** số bản ghi | 200 {"publicationsProcessed": 3, "booksCreated": 1, "copiesCreated": 6}; DB books +1, copies +6 | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-003 | `REQ-XML` / TV4-P3-T3 | Row count trước | Import `catalog-invalid-schema.xml` | → `importInvalidSchema` | `400`, `title="XML Validation Failed"`, `errors[]` có `line`,`column`,`severity`,`message` (**camelCase**); có lỗi ISBN `1234`; row count **không đổi** | 400 XML_VALIDATION_FAILED; unchanged=True; 2 lỗi, camelCase line/column/severity/message=True, có lỗi ISBN=True | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-004 | `REQ-XML` / TV4-P3-T3 | Row count trước | Import `catalog-invalid-business.xml` | → `importInvalidBusiness` | `409`; rollback toàn bộ — row count `Books`, `Copies`, `Authors`, `Publishers`, `Categories`, `BookAuthors` **không đổi** (0 partial update) | 409 DUPLICATE_COPY_CODE; unchanged=True | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-005 | `REQ-XML` | `catalog-valid.xml` đã import | Import lại lần 2 | → `importValidAgain` | `409` (trùng `CopyCode` với DB); row count không đổi | 409 DUPLICATE_COPY_CODE; unchanged=True | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-006 | `REQ-XML` | — | File không phải XML / rỗng / thiếu field `file` | → `importNotXml`, `importEmpty`, `importNoFile` | `400`, không `500` | {"not-xml": "400 XML_VALIDATION_FAILED", "empty": "400 XML_FILE_REQUIRED", "no-file": "400 XML_FILE_REQUIRED"} | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-007 | `REQ-XML` / TV4-P3-T3 | Dữ liệu có ký tự tiếng Việt (ví dụ “Lập trình”) | `GET /api/xml/catalog/export` lưu **raw bytes** | → `exportXml` (Save response body) + §6.2 | `Content-Type: application/xml; charset=utf-8`; declaration `encoding="utf-8"`; parse chặt (`xmllint`/`lxml`) OK; validate lại XSD **100%**; tiếng Việt round-trip đúng | 200 application/xml; charset=utf-8; decl=<?xml version="1.0" encoding="utf-8"?>; xmllint exit 0; tiếng Việt round-trip=True; 14 publications | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-008 | `REQ-XML`, `REQ-UI` | Frontend chạy | Upload `catalog-invalid-schema.xml` trên UI | Màn hình XML Import | Hiển thị đầy đủ từng lỗi dòng/cột/message (không hàng trắng) | Pending | Pending | Pending |
| TC-XML-009 | `REQ-AUTH` | Token `manager`/`reader1` | Import XML | → `importForbidden` | `403` | 403 / 403 | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-010 | `REQ-XML`, `BR-02` | — | XML hợp lệ XSD có `<Copy status="Loaned">` và `"Reserved"` | Runner `run_phase34_tests.py` (P3) | Bị từ chối hoặc map về trạng thái hợp lệ — 0 bản sao `ON_LOAN`/`ON_HOLD` không có loan/reservation | xmllint exit 0; import 200; bản sao mồ côi=2 — Tạo bản sao ON_LOAN/ON_HOLD không có Loan/Reservation — vỡ bất biến Copy | **Fail** | `p3/results.json` run `1215155428` |
| TC-XML-011 | `REQ-XML` | — | XML có `<ISBN>0306406152</ISBN>` (ISBN-10) | Runner `run_phase34_tests.py` (P3) | `200`, lưu ISBN-13 `9780306406157` | 200; isbn lưu=9780306406157 | **Pass** | `p3/results.json` run `1215155428` |
| TC-XML-012 | `REQ-XML`, `REQ-SEC` | — | XML có `<!DOCTYPE>` + `<!ENTITY xxe SYSTEM "file:///C:/Windows/win.ini">` chèn vào `<Title>` (`p3/xml-inputs/xml-xxe.xml`) | Runner `run_phase34_tests.py` (P3) | `400`, DTD bị cấm, response không chứa nội dung file, row count 6 bảng không đổi | 400 XML_VALIDATION_FAILED; lộ file=False; unchanged=True | **Pass** | `p3/results.json` run `1215155428` |

### 4.8. Report Reconciliation (`RPT`) — TV4-P4

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-RPT-001 | `REQ-RPT` / TV4-P4-T1 | Seed chính thức | SQL Q-RPT-1 (Active loans) | SQL vs `dashboard.kpis.activeLoans` | Bằng nhau | {"activeLoans": 5} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-002 | `REQ-RPT` | Seed | SQL Q-RPT-2 (Overdue) | vs `kpis.overdueLoans` | Bằng nhau; `overdue ≤ active` | {"overdueLoans": 2} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-003 | `REQ-RPT` | Seed | SQL Q-RPT-3 (Availability) | vs `availableCopies`, `activeInventoryCopies`, `availabilityRatePercent` | Bằng nhau (làm tròn 2 chữ số); `Damaged` xử lý theo quyết định đã chốt | {"availableCopies": 12, "activeInventoryCopies": 21, "availabilityRatePercent": 57.14} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-004 | `REQ-RPT` | Seed | SQL Q-RPT-4 (Monthly volume) theo `[fromDate,toDate]` | vs `monthlyLendingVolume` | Từng tháng khớp | {"2026-08": 1, "2026-09": 1, "2026-10": 2, "2026-11": 5, "2026-12": 2} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-005 | `REQ-RPT` | Seed | SQL Q-RPT-5 (Popular, top 5, tie-break `Title asc`) | vs `/popular-titles?top=5` | Thứ tự & `borrowCount` khớp | [[7308, 2], [7306, 2], [7301, 1], [7303, 1], [7305, 1]] | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-006 | `REQ-RPT` | Seed | SQL Q-RPT-6 (Inactive items, Book-level) | vs `/inactive-items` | Tập `bookId` khớp | 5000 dòng — API cắt ở MaxReportRows=5000 không báo tổng/phân trang; SQL có 7307 sách | **Fail** | `p4/results.json` run `1215155333` |
| TC-RPT-007 | `REQ-RPT` | Seed | SQL Q-RPT-7 (Avg duration giờ/24) | vs `averageLoanDurationDays` | Bằng nhau (2 chữ số) | {"averageLoanDurationDays": 17} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-008 | `REQ-RPT` / TV4-P4-T2 | — | Lặp TC-RPT-001..007 với `categoryId` cụ thể + 2 khoảng ngày khác nhau | `08-reports.http` | Khớp 100%; Snapshot KPIs **không** thay đổi theo `fromDate/toDate` | [{"window": ["2026-09-15", "2026-12-15"], "kpi": true, "monthly": true, "popular": true, "diff": {}}, {"window": ["2026-01-01", "2026-12-15"], "kpi": true, "monthly": true, "popular": true, "diff": {}}]; snapshot equal=… | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-009 | `REQ-RPT` / TV4-P4-T2 | — | `fromDate > toDate` cho `/dashboard`, `/popular-titles`, `/inactive-items`, `/drill-down`, `/export` | → `reportsInvalidRange` | `400` cả 5 endpoint | {"dashboard": "400 INVALID_DATE_RANGE", "popular-titles": "400 INVALID_DATE_RANGE", "inactive-items": "400 INVALID_DATE_RANGE", "drill-down": "400 INVALID_DATE_RANGE", "export": "400 INVALID_DATE_RANGE"} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-010 | `REQ-RPT` / TV4-P4-T2 | — | Drill-down `active`, `overdue`, `returned` | → `drillActive`, `drillOverdue`, `drillReturned` | Số dòng == KPI tương ứng (`returned` == số loan dùng tính avg) | {"active": 5, "overdue": 2, "returned": 6} | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-011 | `REQ-RPT` / TV4-P4-T2 | — | Drill-down `month=yyyy-MM` với tháng chỉ giao một phần `[fromDate,toDate]` + `categoryId` | → `drillMonthPartial` | Chỉ loan trong phần giao; số dòng == cột tháng trên chart | drill=0, chart=0 | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-012 | `REQ-RPT` | — | Drill-down `category={id}`, `book={id}` | → `drillCategory`, `drillBook` | Khớp `groupedByCategory.loanCount` / `borrowCount` | category=9, book=2 | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-013 | `REQ-RPT` / TV4-P4-T3 | — | Export `csv`, `json`, `xml` cùng filter | → `exportCsv`, `exportJson`, `exportXmlReport` | `Content-Type` đúng; số liệu khớp dashboard; CSV UTF-8 mở được tiếng Việt | {"csv": [200, "text/csv; charset=utf-8"], "json": [200, "application/json; charset=utf-8"], "xml": [200, "application/xml; charset=utf-8"]}; json=5 csv=5 xml=5 | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-014 | `REQ-RPT` / TV4-P4 (Cách kiểm thử) | Ghi lại KPI hiện tại | Tạo 1 loan mới | `createLoan` → `dashboardDefault` | `activeLoans +1`, tháng hiện tại `monthlyLendingVolume +1`, `availableCopies −1` | loan 201; active 5->6; available 13->12; month 2->3 | **Pass** | `p4/results.json` run `1215155333` |
| TC-RPT-015 | `REQ-RPT` | — | Bộ dữ liệu mẫu integration §4 (nếu seed tái tạo đúng) | So bảng mong đợi | `ActiveInventory=11`, `Available=6`, `Rate=54.55`, `Active=3`, `Overdue=1`, `Avg=6.00`, `2026-10→2`, `2026-11→3` | Seed thật (DbSeeder) không tái tạo bộ mẫu §4; đã đối chiếu trực tiếp trên seed thật ở TC-RPT-001..014 | **Blocked** | `p4/results.json` run `1215155333` |
| TC-RPT-016 | `REQ-RPT`, `REQ-SEC` | Category QA riêng | 4 sách tiêu đề bắt đầu bằng `=`, `+`, `-`, `@`, mỗi sách mượn 1 lần; `GET /api/reports/export?format=csv&categoryId=` | Runner `run_phase34_tests.py` (P4) | Mọi ô chứa các tiêu đề này có tiền tố `'` (chống CSV formula injection, CWE-1236) | 200; {"=SUM(A1)": ["'=SUM(A1) 1215155333-5"], "+1+1": ["'+1+1 1215155333-7"], "-2+3": ["'-2+3 1215155333-9"], "@cmd": ["'@cmd 1215155333-11"]} | **Pass** | `p4/results.json` run `1215155333` |

### 4.9. UI Resilience & Responsive (`UI`) — TV4-P5-T2

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-UI-001 | `REQ-UI` | Deployed FE | Đăng nhập từng role | Kiểm tra menu | Menu/route ẩn đúng theo §3; truy cập URL trái quyền → trang 403/redirect | Pending | Pending | Pending |
| TC-UI-002 | `REQ-UI` | Đăng nhập | Xóa/sửa token trong storage rồi gọi API | DevTools | Gặp `401` → tự xóa session, chuyển `/login` | Pending | Pending | Pending |
| TC-UI-003 | `REQ-UI` | — | Viewport `390px` (DevTools) | Duyệt Catalogue, Lending, Dashboard, XML | Không tràn ngang (`document.documentElement.scrollWidth <= 390`) | Pending | Pending | Pending |
| TC-UI-004 | `REQ-UI` | — | Network throttling “Slow 3G” | Danh mục, Dashboard | Có loading state; không màn hình trắng | Pending | Pending | Pending |
| TC-UI-005 | `REQ-UI` | — | Chặn request (DevTools *Block request URL*) cho catalogue/export/dashboard | Quan sát Console | Thông báo lỗi thân thiện; **0 `unhandledrejection`** (listener §6.4) | Pending | Pending | Pending |
| TC-UI-006 | `REQ-UI`, `REQ-VAL` | — | Form tạo sách/reader với ISBN `1234`, email sai, tên 151 ký tự | Submit | Client-side validation chặn trước khi gửi; server `400` hiển thị đúng field | Pending | Pending | Pending |
| TC-UI-007 | `REQ-RPT`, `REQ-UI` | Dashboard | Click KPI/bảng/cột chart | Drill-down | Số dòng chi tiết == số hiển thị; KPI Availability mở phân rã bản sao (không danh sách loan) | Pending | Pending | Pending |

### 4.10. End-to-End trên bản Deployed (`E2E`) — TV4-P5-T1

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-E2E-001 | `REQ-DEP` | Deployed FE + BE | Mở FE URL | DevTools Network | Mọi request API đi tới **Deployed Backend URL** (HTTPS, không `localhost`), không lỗi CORS | Pending | Pending | Pending |
| TC-E2E-002 | `REQ-DEP`, `BR-01` | `librarian` | Tạo loan trên UI | UI → Network → SQL | `201` từ Deployed API; DB có loan mới | Pending | Pending | Pending |
| TC-E2E-003 | `REQ-DEP`, `REQ-RPT` | Sau E2E-002 | Refresh Dashboard (`manager`) | UI | KPI `activeLoans` tăng 1 | Pending | Pending | Pending |
| TC-E2E-004 | `REQ-DEP`, `BR-05` | Loan quá hạn trên seed | Trả sách trên UI → manager waive / librarian thu tiền | UI | Penalty tạo, `Paid`/`Waived` đúng; history hiển thị | Pending | Pending | Pending |
| TC-E2E-005 | `REQ-DEP`, `REQ-XML` | `librarian` | Upload valid + 2 invalid XML trên UI | UI | Valid import OK; invalid báo lỗi dòng/cột/rollback; Catalogue phản ánh đúng | Pending | Pending | Pending |
| TC-E2E-006 | `REQ-DEP`, `REQ-AUTH` | 4 demo accounts | Đăng nhập lần lượt 4 roles | UI | Mỗi role thấy đúng màn hình; thao tác trái quyền bị chặn | Pending | Pending | Pending |
| TC-E2E-007 | `REQ-DEP` | — | Chạy lại toàn bộ test case đã từng Fail (Regression) trước khi đóng băng demo | Danh sách §7 | 100% Pass | Pending | Pending | Pending |


### 4.11. Tập dượt E2E local trước deploy (`LOC`) — Phase 5 (chuẩn bị)

> Frontend MVC thật (`http://localhost:5113`) → Backend thật (`http://localhost:5204`) → LocalDB. **Không thay thế** `TC-E2E-*` / `TC-UI-*` chính thức (bắt buộc chạy trên Deployed FE + Deployed BE). Run `1215133721` (trên `d69abd8`): Frontend `net8.0` chạy với `DOTNET_ROLL_FORWARD=Major`; regression trên `32412fc`: Frontend đã là `net10.0`, chạy trực tiếp.

| Test ID | Requirement/Task ID | Preconditions | Input | Test Steps | Expected Result | Actual Result | Pass/Fail | Evidence |
|---|---|---|---|---|---|---|---|---|
| TC-LOC-001 | `REQ-AUTH` (≈TC-E2E-006) | FE + BE local | Đăng nhập 4 demo accounts qua form `/Account/Login` | Runner `run_local_e2e.py` | 4 × `302` về `/` | {"admin": "302->/", "librarian": "302->/", "manager": "302->/", "reader": "302->/"} | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-002 | `REQ-UI` (≈TC-UI-001) | Đã đăng nhập từng role | Đọc menu điều hướng | Runner `run_local_e2e.py` | Menu đúng ma trận §3 cho từng role; Admin có thêm `Users` (màn hình mới ở `main` `32412fc`) | {"admin": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "Reservations", "Users", "XmlCatalog"], "librarian": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "Reservations", "XmlCatalog"], "manager": ["… | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-003 | `REQ-UI` (≈TC-UI-001) | Reader, Manager | Mở URL trái quyền | Runner `run_local_e2e.py` | `302` → `/Account/AccessDenied` | {"reader /Dashboard": "302->/Account/AccessDenied", "reader /Readers": "302->/Account/AccessDenied", "reader /CatalogMeta": "302->/Account/AccessDenied", "manager /CatalogMeta": "302->/Account/AccessDenied", "manager /R… | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-004 | `REQ-UI` | Chưa đăng nhập | `GET /Loans` | Runner `run_local_e2e.py` | `302` → `/Account/Login?returnUrl=/Loans` | 302->/Account/Login?returnUrl=%2FLoans | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-005 | `REQ-UI`, `REQ-CRUD` | Seed Data | Mở 9 màn hình nghiệp vụ (Books tìm `q=Clean Code`, Readers, Loans, Reservations, Penalties, CatalogMeta, Dashboard, XmlCatalog, Loans của Reader); marker không phụ thuộc thứ tự sắp xếp | Runner `run_local_e2e.py` | `200`, có dữ liệu seed, không alert lỗi | 9/9 đạt; lỗi: {} | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-006 | `BR-01`, `REQ-DEP` (≈TC-E2E-002/003) | Reader + copy `AVAILABLE` | Thủ thư tạo phiếu mượn trên form `/Loans/Create` | Runner `run_local_e2e.py` | Loan được ghi DB, `activeLoans` +1 | POST 302->/Loans/Details/12; loan trong DB=1; activeLoans 5->6; thông báo=[] | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-007 | `BR-05` (≈TC-E2E-004) | Loan quá hạn 3 ngày | Trả sách trên `/Loans/Return/{id}` | Runner `run_local_e2e.py` | Return được ghi, có penalty | POST 302->/Loans/Details/12; return trong DB=1; thông báo=[] | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-008 | `BR-05` (≈TC-E2E-004) | Penalty `UNPAID` | Thu tiền trên `/Penalties/Pay/{id}` | Runner `run_local_e2e.py` | Penalty → `PAID` | POST 302->/Penalties; status=PAID; thông báo=[] | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-009 | `BR-05` | Penalty `UNPAID` | Manager miễn phạt trên `/Penalties/Waive/{id}` | Runner `run_local_e2e.py` | Penalty → `WAIVED` | POST 302->/Penalties; status=WAIVED; thông báo=[] | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-010 | `REQ-XML` (≈TC-E2E-005, TC-XML-008) | — | Upload 3 file XML mẫu trên `/XmlCatalog/Import` | Runner `run_local_e2e.py` | Bảng lỗi có số dòng; DB không đổi với file lỗi; file hợp lệ +6 bản sao | {"catalog-invalid-schema.xml": {"status": 200, "copiesDelta": 0, "lines": ["4", "17", "6", "6"]}, "catalog-invalid-business.xml": {"status": 200, "copiesDelta": 0, "lines": []}, "catalog-valid.xml": {"status": 200, "cop… | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-011 | `REQ-RPT` (≈TC-UI-007) | Manager | `/Dashboard/DrillDown?dimension=active` | Runner `run_local_e2e.py` | Số dòng = `activeLoans` | 200; 5 dòng | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-012 | `REQ-UI` (≈TC-UI-002) | Reader QA đang đăng nhập | Admin khóa tài khoản qua API, Reader mở `/Books` | Runner `run_local_e2e.py` | Request đầu tiên sau khóa: `302` → `/Account/Login`, session bị xóa | trước 200->None; sau 302->/Account/Login (title ''); tiếp 302->/Account/Login?returnUrl=%2FBooks | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-013 | `REQ-UI`, `REQ-VAL` (≈TC-UI-006) | Librarian | Submit form tạo độc giả sai (email sai, thiếu tên) | Runner `run_local_e2e.py` | Form có `data-val`; POST trả lại form `200` kèm lỗi, không `500` | data-val=True; POST 200; có thông báo lỗi=True | **Pass** | `p5-local/results.json` run `1215154544` |
| TC-LOC-014 | `REQ-UI` (≈TC-UI-003..005) | — | Viewport 390px, loading, `unhandledrejection` | Trình duyệt DevTools | Không tràn ngang, có loading, 0 `unhandledrejection` | Chưa kiểm tra: cần trình duyệt (DevTools). Layout có meta viewport width=device-width | **Blocked** | `p5-local/results.json` run `1215154544` |

---

## 5. Giả thuyết Boundary & kết quả kiểm chứng (Phase 3)

Phân tích tĩnh tài liệu Baseline v1.0 cho thấy các điểm biên **chưa nhất quán hoặc chưa định nghĩa**. Đây là **giả thuyết**, chỉ trở thành “rule revised” khi test thật (Phase 3) xác nhận hành vi bất cập và TV1 sửa code/spec, sau đó re-test đạt.

| ID | Rule liên quan | Mô tả bất cập tiềm ẩn | Test kích hoạt | Đề xuất chỉnh sửa (cần nhóm chốt) |
|---|---|---|---|---|
| BH-01 | `BR-03`, `BR-05` | Lo ngại: `Overdue` theo timestamp nhưng phạt theo ngày lịch → "Overdue mà phạt 0". | TC-BND-004/005/007/008 | **Không xảy ra** — implementation dùng `DueDate` kiểu `DateOnly` cho cả quá hạn, chặn gia hạn và tiền phạt. |
| BH-02 | `BR-01` | Thẻ có `end_date` đúng hôm nay. | TC-BND-010 | **Đã xác định**: còn hiệu lực hết ngày `end_date` (`201`) — đề nghị ghi rõ vào `docs/requirements.md`. |
| BH-03 | `REQ-RPT` | `toDate` date-only có thể bỏ sót dữ liệu ngày cuối. | TC-BND-021/022 | **Không xảy ra** — `toDate` được mở rộng tới `23:59:59.9999999`. |
| BH-04 | `REQ-VAL`, `REQ-XML` | Năm xuất bản: DTO `1000..năm sau`, XSD `1450..2100`, export `Clamp(1450, 2100)`. | TC-BND-020, TC-BND-026 | **Xác nhận lỗi** (BUG-12): sách năm 1200 export thành `1450`; XML nhập được 2100 nhưng API từ chối. Đề xuất 1 quy tắc chung (ví dụ `1450..năm sau` ở cả DTO và XSD, bỏ `Clamp`). |
| BH-05 | `BR-02` | Mốc `HoldExpiresAt` khi chuyển giao. | TC-INV-005, TC-BND-012 | **Lỗi nặng hơn giả thuyết** (BUG-10): mốc được ghi nhưng **không có cơ chế hết hạn** — bản sao giữ chỗ quá hạn vẫn bị khóa. |
| BH-06 | `BR-01` | Ngưỡng nợ phạt chặn mượn: requirements đề xuất `> 0`, code dùng `BlockThreshold` theo loại thẻ với `>=`. | TC-BND-023 | **Xác nhận lệch** (BUG-14): nợ 9.00 vẫn mượn được, 10.00 bị chặn. **Ứng viên "1 business rule chỉnh sửa sau boundary testing"** — nhóm chốt quy tắc và cập nhật code hoặc requirements. |

**Rule đã chỉnh sau boundary testing — TV4 kiểm chứng độc lập trước/sau (regression `2026-12-15`):**

| Rule | Trước (`d69abd8`) | Sau (`32412fc`) | Bằng chứng |
|---|---|---|---|
| `WaivePenaltyRequest.Reason` (Revision 4 trong `boundary-rule-revision.md`) | `5..255` ký tự: 4 ký tự → `400`, 5 → `200` | `1..255`: rỗng / khoảng trắng / 256 → `400`; 1 và 255 → `200` | `TC-BND-018` — run `1215124606` (trước) và run `1215155428` (sau) |
| Membership khi tự đăng ký (Revision 1) | Register không tạo membership | Register tạo `Standard` `ACTIVE`, mượn được ngay | `TC-AUTH-007` (mới) — `201` |
| Hạn mức mượn & thanh toán khi đồng thời (Revision 2) | Vượt hạn mức / thu 2 lần ở 4–5/5 lượt (BUG-02/03/04) | 5/5 lượt đúng | `TC-CONC-002/003/004`, `TC-INV-008` |

BH-02, BH-04, BH-05, BH-06 chưa có thay đổi code (BUG-10, 12, 14 vẫn mở) — vẫn là ứng viên chỉnh rule tiếp theo.

> **Quy trình khi một BH được xác nhận:** (1) TV4 lưu evidence trước sửa (`tests/evidence/p3/TC-BND-xxx-before.*`); (2) tạo Issue cho TV1 kèm Test ID; (3) TV1 sửa code + cập nhật `docs/requirements.md`; (4) TV4 re-test, lưu `...-after.*`; (5) ghi vào `AI-Usage/07-reflection.md` §2 và `02-progress-timeline.md`.

---

## 6. Phụ lục kỹ thuật cho tester

### 6.1. Truy vấn SQL kiểm tra (chạy bằng `sqlcmd` trong container `ssi02-sqlserver`)

> Tên bảng/cột theo ERD đề xuất (`docs/architecture.md` §6); điều chỉnh khi TV1 chốt schema thật.

```sql
-- Q-MIG-1: migrations
SELECT MigrationId, ProductVersion FROM __EFMigrationsHistory;

-- Q-SEED-1: Renewal cuối phải khớp Loan.DueDate
SELECT l.Id FROM Loans l
CROSS APPLY (SELECT TOP 1 NewDueDate FROM Renewals r WHERE r.LoanId = l.Id ORDER BY r.RenewedAt DESC) last
WHERE last.NewDueDate <> l.DueDate;

-- Q-SEED-2: RenewalCount == số Renewal
SELECT l.Id FROM Loans l
WHERE l.RenewalCount <> (SELECT COUNT(*) FROM Renewals r WHERE r.LoanId = l.Id);

-- Q-SEED-3: Loan.Status == ToStatus cuối trong LoanStatusHistory
SELECT l.Id FROM Loans l
CROSS APPLY (SELECT TOP 1 ToStatus FROM LoanStatusHistory h WHERE h.LoanId = l.Id ORDER BY h.ChangedAt DESC, h.Id DESC) last
WHERE last.ToStatus <> l.Status;

-- Q-INV-1: Copy 'Reserved' không có reservation ReadyForPickup trỏ tới (bản sao kẹt)
SELECT c.Id, c.CopyCode FROM Copies c
WHERE c.Status = 'Reserved'
  AND NOT EXISTS (SELECT 1 FROM Reservations r WHERE r.ReservedCopyId = c.Id AND r.Status = 'ReadyForPickup');

-- Q-INV-2: Copy 'Loaned' không có loan mở / Copy có >1 loan mở
SELECT c.Id FROM Copies c
WHERE c.Status = 'Loaned' AND NOT EXISTS (SELECT 1 FROM Loans l WHERE l.CopyId = c.Id AND NOT EXISTS (SELECT 1 FROM Returns rt WHERE rt.LoanId = l.Id));
SELECT CopyId, COUNT(*) FROM Loans l WHERE NOT EXISTS (SELECT 1 FROM Returns rt WHERE rt.LoanId = l.Id) GROUP BY CopyId HAVING COUNT(*) > 1;

-- Q-CONC-3: Penalty có > 1 Payment
SELECT PenaltyId, COUNT(*) FROM Payments GROUP BY PenaltyId HAVING COUNT(*) > 1;

-- Q-XML-1: row count trước/sau import
SELECT (SELECT COUNT(*) FROM Books) Books, (SELECT COUNT(*) FROM Copies) Copies,
       (SELECT COUNT(*) FROM Authors) Authors, (SELECT COUNT(*) FROM Publishers) Publishers,
       (SELECT COUNT(*) FROM Categories) Categories, (SELECT COUNT(*) FROM BookAuthors) BookAuthors;

-- Q-RPT-1 / Q-RPT-2: Active & Overdue (snapshot)
SELECT COUNT(*) FROM Loans l WHERE NOT EXISTS (SELECT 1 FROM Returns r WHERE r.LoanId = l.Id);
SELECT COUNT(*) FROM Loans l WHERE NOT EXISTS (SELECT 1 FROM Returns r WHERE r.LoanId = l.Id) AND l.DueDate < SYSUTCDATETIME();

-- Q-RPT-3: Availability
SELECT SUM(CASE WHEN Status = 'Available' THEN 1 ELSE 0 END) AS AvailableCopies,
       SUM(CASE WHEN Status NOT IN ('Lost','Inactive') THEN 1 ELSE 0 END) AS ActiveInventoryCopies
FROM Copies;

-- Q-RPT-4: Monthly volume (@from inclusive, @toExclusive = toDate + 1 ngày)
SELECT FORMAT(LoanDate, 'yyyy-MM') AS [Month], COUNT(*) AS LoanCount
FROM Loans WHERE LoanDate >= @from AND LoanDate < @toExclusive
GROUP BY FORMAT(LoanDate, 'yyyy-MM') ORDER BY [Month];

-- Q-RPT-5: Popular titles top 5
SELECT TOP 5 b.Id, b.Title, COUNT(*) AS BorrowCount
FROM Loans l JOIN Copies c ON c.Id = l.CopyId JOIN Books b ON b.Id = c.BookId
WHERE l.LoanDate >= @from AND l.LoanDate < @toExclusive
GROUP BY b.Id, b.Title ORDER BY BorrowCount DESC, b.Title ASC;

-- Q-RPT-6: Inactive items (Book-level)
SELECT b.Id, b.Title,
  (SELECT COUNT(*) FROM Copies c WHERE c.BookId = b.Id AND c.Status IN ('Inactive','Lost','Damaged')) AS InactiveOrLostCopies,
  (SELECT COUNT(*) FROM Loans l JOIN Copies c ON c.Id = l.CopyId WHERE c.BookId = b.Id AND l.LoanDate >= @from AND l.LoanDate < @toExclusive) AS LoansInPeriod
FROM Books b
WHERE (SELECT COUNT(*) FROM Copies c WHERE c.BookId = b.Id AND c.Status IN ('Inactive','Lost','Damaged')) > 0
   OR (SELECT COUNT(*) FROM Loans l JOIN Copies c ON c.Id = l.CopyId WHERE c.BookId = b.Id AND l.LoanDate >= @from AND l.LoanDate < @toExclusive) = 0;

-- Q-RPT-7: Average loan duration
SELECT ROUND(AVG(CASE WHEN r.ReturnDate > l.LoanDate THEN DATEDIFF(MINUTE, l.LoanDate, r.ReturnDate) / 1440.0 ELSE 0 END), 2)
FROM Loans l JOIN Returns r ON r.LoanId = l.Id
WHERE r.ReturnDate >= @from AND r.ReturnDate < @toExclusive;
```

### 6.2. XML/XSD validation thủ công

```bash
xmllint --noout --schema schemas/library-catalog.xsd samples/xml/catalog-valid.xml            # expect: validates
xmllint --noout --schema schemas/library-catalog.xsd samples/xml/catalog-invalid-schema.xml   # expect: fails, có line:column
xmllint --noout --schema schemas/library-catalog.xsd samples/xml/catalog-invalid-business.xml # expect: validates
# Round-trip export: lưu raw bytes (không copy/paste qua trình duyệt)
curl -sS -H "Authorization: Bearer $TOKEN" -D export.headers -o export.xml "$BASE_URL/xml/catalog/export"
head -c 60 export.xml; grep -i content-type export.headers
xmllint --noout --schema schemas/library-catalog.xsd export.xml                              # expect: validates
```

### 6.3. Token giả mạo cho TC-SEC-002

Tạo JWT HS256 với payload `role=Administrator` ký bằng chuỗi `JWT_SECRET` mẫu trong `.env.example` (hoặc một chuỗi bất kỳ) bằng công cụ offline (ví dụ thư viện `PyJWT`); **không** dùng secret thật của môi trường deploy. Đặt token vào biến `FORGED_TOKEN` trong `tests/api-collection/.env`.

### 6.4. Bắt `unhandledrejection` khi test UI

Dán vào DevTools Console trước khi thao tác:

```js
window.__rejections = []; window.addEventListener('unhandledrejection', e => window.__rejections.push(String(e.reason)));
// ... thao tác giả lập lỗi ...
window.__rejections.length // expect 0
```

---

## 7. Theo dõi lỗi & Regression

| Bug ID | Test ID | Mô tả | Mức độ | Owner sửa | Issue/PR | Trạng thái | Re-test (ngày, kết quả) |
|---|---|---|---|---|---|---|---|
| BUG-01 | TC-SMK-004, TC-RET-004 | Không có `LoanStatusHistory` (không bảng, không field trong `GET /loans/{id}`) — vi phạm yêu cầu bắt buộc "multi-step workflow có status history" | Critical | TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass — `TC-SMK-004` có bảng, `TC-RET-004` chain `ACTIVE→RENEWED→RENEWED→RETURNED` |
| BUG-02 | TC-CONC-002, TC-INV-008 | 2 `POST /loans` song song khi độc giả còn 1 slot → cả hai `201` ở 4–5/5 lượt trong mỗi lần chạy (3 lần chạy; run chính thức `1215123551`: 4/5), độc giả có 6 loan (vượt `MaxActiveLoans=5`). Kiểm tra hạn mức chạy ngoài transaction, không khóa hàng `readers` | Critical | TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass 5/5 lượt `[201, 409]`, tổng 5 loan; `TC-INV-008` readers_over_limit=0 |
| BUG-03 | TC-CONC-003, TC-INV-008 | 2 thanh toán đủ song song cùng penalty → cả hai `201` ở 4–5/5 lượt trong mỗi lần chạy (run `1215123551`: 4/5), tạo 2 `payments` (thu tiền 2 lần). Không có cập nhật atomic `WHERE status='UNPAID'` | Critical | TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass 5/5 lượt, đúng 1 payment |
| BUG-04 | TC-CONC-004 | Pay + Waive song song → cả hai thành công (`201` + `200`) ở 4–5/5 lượt trong mỗi lần chạy (run `1215123551`: 4/5); DB cuối là `PAID` nhưng người duyệt miễn phạt nhận phản hồi `WAIVED` (lost update) | High | TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass 5/5 lượt (4 PAID + 1 WAIVED, luôn 1 bên `409`) |
| BUG-05 | TC-REN-004 | Gia hạn vẫn `200` khi người khác có reservation `READY` cho cùng đầu sách; `RenewLoanAsync` chỉ xét `PENDING` (BR-04 yêu cầu `Pending` **hoặc** `ReadyForPickup`) | High | TV1 | Pending | Open | `32412fc` `2026-12-15`: **Fail** — reservation `READY`, renew vẫn `200` |
| BUG-06 | TC-PEN-002 | Cho phép trả thiếu (`201 PARTIALLY_PAID`) trong khi đề xuất nhóm là full-payment-only → cần nhóm chốt OQ: sửa code **hoặc** cập nhật requirements/contract | Medium | Nhóm + TV1 | PR #8 (contract) | **Closed** (chốt: trả từng phần) | `32412fc` `2026-12-15`: Pass theo contract mới; `docs/requirements.md` bảng đề xuất còn ghi full-payment — cần cập nhật |
| BUG-07 | TC-SEC-018 | `LIBRARY_MANAGER` đọc được `GET /api/users` (contract: chỉ `Administrator`) | Medium | TV1 | PR #8 (contract) | **Closed** (contract cho Manager đọc) | `32412fc` `2026-12-15`: Pass `200` đọc / `403` sửa |
| BUG-08 | TC-RDR-005 | `POST /readers/{id}/memberships` trả `200` không `Location` (contract: `201 Created` + `Location`) | Low | TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass `201` + `Location` |
| BUG-09 | TC-CAT-007, TC-CAT-008 | `authorIds`/`categoryId` không tồn tại trả `404 AUTHOR_NOT_FOUND`/`CATEGORY_NOT_FOUND` thay vì `400` theo contract — chọn 1 quy ước và cập nhật contract hoặc code | Low | TV1 | Pending | Open | `32412fc` `2026-12-15`: **Fail** — vẫn `404`; contract mới (validation `POST/PUT /api/books`) ghi rõ `400` |
| BUG-10 | TC-BND-012 | Không có cơ chế hết hạn giữ chỗ: `HoldExpiresAt` được ghi nhưng không bao giờ được kiểm tra; reservation `READY` quá hạn vẫn giữ bản sao `ON_HOLD`, người khác mượn nhận `409` (vi phạm BR-02 "hủy hoặc hết hạn") | High | TV1 | Pending | Open | `32412fc` `2026-12-15`: **Fail** — reservation quá hạn vẫn `READY`, copy `ON_HOLD` |
| BUG-11 | TC-XML-010 | XML import chấp nhận `status="Loaned"/"Reserved"` và tạo bản sao `ON_LOAN`/`ON_HOLD` không có loan/reservation (vỡ bất biến Copy; bản sao không thể mượn/trả) | High | TV2 | Pending | Open | `32412fc` `2026-12-15`: **Fail** — vẫn tạo 2 bản sao mồ côi |
| BUG-12 | TC-BND-020, TC-BND-026 | Ba quy tắc năm xuất bản khác nhau (DTO 1000..năm sau, XSD 1450..2100, export `Math.Clamp`) → export âm thầm đổi năm 1200 thành 1450; XML nhập năm 2100 mà API từ chối | Medium | TV1 + TV2 | Pending | Open | `32412fc` `2026-12-15`: **Fail** — không đổi (1200 → export 1450; XML 2100 import được, API từ chối) |
| BUG-13 | TC-BND-017 | API chỉ nhận ISBN 13 chữ số liền, XML import lại chuẩn hóa ISBN-10/có gạch → hai quy tắc ISBN khác nhau cho cùng dữ liệu | Low | TV1 + TV2 | PR #8 (một phần) | Open (một phần) | `32412fc` `2026-12-15`: **Fail** — đã nhận ISBN-13 có gạch; ISBN-10 vẫn `400` (contract nói nhận ISBN-10/13) |
| BUG-14 | TC-BND-023 | Ngưỡng nợ phạt chặn mượn: code `unpaid >= BlockThreshold` (Standard 10.00) trong khi `docs/requirements.md` §5 đề xuất `> 0`; nợ 9.00 vẫn mượn được | Medium | Nhóm (chốt rule) | Pending | Open | `32412fc` `2026-12-15`: **Fail** — không đổi (nợ 9.00 vẫn mượn) |
| BUG-15 | TC-RPT-006 | `GET /reports/inactive-items` cắt cứng 5000 dòng (`MaxReportRows`) không có tổng/phân trang, trong khi seed có 7307 sách thỏa điều kiện → báo cáo thiếu dữ liệu không báo hiệu | Medium | TV2 | Pending | Open | `32412fc` `2026-12-15`: **Fail** — vẫn 5000 dòng, không có tổng |
| BUG-16 | TC-LOC-005 | 5 màn hình Frontend trả `500` (`/Books`, `/Loans`, `/Reservations`, `/Penalties`, `/CatalogMeta`): FE đọc `List<T>` từ `categories`/`loans`/`reservations`/`penalties`/`authors` nhưng BE trả object phân trang `{items,page,size,...}` (`JsonException`); `/Readers` hiển thị "No readers found" dù có dữ liệu | Critical | TV3 + TV1 (chốt contract) | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass `TC-LOC-005` 9/9 màn hình |
| BUG-17 | TC-LOC-006 | Tạo phiếu mượn trên FE không tạo được loan: FE gửi `{readerId, copyId}`, BE yêu cầu `copyCode` → `400`; người dùng bị chuyển về `/Loans` (đang lỗi 500) nên không thấy thông báo | Critical | TV3 + TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass `TC-LOC-006` loan tạo qua FE, activeLoans +1 |
| BUG-18 | TC-LOC-008 | Thu tiền phạt trên FE không ghi nhận: FE gọi `POST /penalties/{id}/pay` (`paidAmount`, `method`), BE chỉ có `POST /penalties/{id}/payments` (`amount`, `paymentMethod`) → penalty vẫn `UNPAID` | High | TV3 + TV1 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass `TC-LOC-008` penalty `PAID` |
| BUG-19 | TC-LOC-012 | `UnauthorizedApiException` kế thừa `ApiException` nên `catch (ApiException)` trong controller nuốt lỗi `401`: request đầu tiên sau khi token mất hiệu lực vẫn render trang (`200`) thay vì về `/Account/Login` | Low | TV3 | PR #8 | **Closed** | `32412fc` `2026-12-15`: Pass `TC-LOC-012` về `/Account/Login` ngay request đầu |

## 8. Câu hỏi mở cần nhóm chốt trước khi chạy Phase 2

| ID | Câu hỏi | Ảnh hưởng test |
|---|---|---|
| OQ-01 | Chốt tham số §1.1 (5/8 sách, 14 ngày, 1 lần gia hạn +7, giữ 3 ngày, 5.000 VND/ngày, chặn khi có phạt `Unpaid`) | Expected Result của BR & BND |
| OQ-02 | Mã lỗi thống nhất khi thẻ hết hạn / có phạt `Unpaid`: `409` hay `400`/`422`? | TC-LOAN-004/005 |
| OQ-03 | `Damaged` có trong mẫu số `ActiveInventoryCopies` không? | TC-RPT-003, TC-RPT-015 |
| OQ-04 | `LibraryManager` có được xem `GET /api/readers/{id}` không (contract liệt kê `GET /api/readers` nhưng không liệt kê chi tiết)? | Ma trận §3 |
| OQ-05 | Cho phép đặt trước khi book còn copy `Available`? | TC-RES-007 |
| OQ-06 | `pageSize > 100`: trả `400` hay tự clamp? | TC-CAT-003 |
| OQ-07 | Độc giả đang có phiếu **quá hạn** (chưa trả) có bị chặn mượn mới không? Test plan trên `main` (`TC-CIR-03`) mong đợi `409`, nhưng `docs/requirements.md` không có rule này và code không kiểm tra | Bổ sung case nếu nhóm chốt "có" |

---

## 9. Thống kê bao phủ

| Nhóm | Số test case | Phase thực thi |
|---|---:|---|
| Smoke & Migrations (`SMK`) | 6 | P2 |
| Security (`AUTH` + `SEC`) | 26 | P2 |
| CRUD & Validation (`CAT` + `RDR`) | 23 | P2 |
| Business Rules (`LOAN`, `RET`, `RES`, `REN`, `PEN`) | 34 | P2 |
| Concurrency & Invariants (`CONC` + `INV`) | 13 | P2 |
| Boundary (`BND`) | 25 | P3 |
| XML/XSD (`XML`) | 12 | P3 |
| Report Reconciliation (`RPT`) | 16 | P4 |
| UI Resilience & Responsive (`UI`) | 7 | P5 |
| E2E Deployed (`E2E`) | 7 | P5 |
| Tập dượt E2E local (`LOC`) | 14 | P5 (chuẩn bị) |
| **Tổng** | **183** | |

Bao phủ: 5/5 business rules (`BR-01`..`BR-05`), 4/4 roles + Anonymous (§3), 7/7 chỉ số báo cáo, 3/3 file XML + export round-trip, 5 giả thuyết boundary để rút ra rule revised (§5).

## 10. Hợp nhất với test plan trên `main` (PR #8) — ánh xạ Test ID

PR #8 thêm một `test-plan.md` khác (38 case, ID dạng `TC-XXX-01`, cột `Actual Result` còn `Pending execution`, kết quả thực thi nằm ở `unit-integration-test-results.md`, `e2e-verification-report.md`, `deployed-e2e-report.md`). Khi merge, bản v1.3 này giữ vai trò test plan chính vì có kết quả chạy thật cho từng case; bảng dưới ánh xạ từng ID của PR #8 sang case đã chạy trong regression `32412fc`. Bản gốc của PR #8 xem tại `git show 32412fc:tests/evidence/test-plan.md`.

| ID (PR #8) | Nội dung | Case tương ứng (v1.3) | Kết quả regression `32412fc` |
|---|---|---|---|
| TC-SEC-01 | Không token → `401` | TC-SEC-001 | Pass |
| TC-SEC-02 | JWT giả mạo → `401` | TC-SEC-002, TC-SEC-003 | Pass |
| TC-SEC-03 | Token cũ sau khi khóa / đổi role → `401` | TC-SEC-006, TC-SEC-019 (khóa) | Pass (trường hợp **đổi role** chưa có case riêng) |
| TC-SEC-04 | Register ép `READER` + tự tạo membership | TC-AUTH-005, TC-AUTH-007 | Pass |
| TC-SEC-05 | Reader truy cập dữ liệu reader khác | TC-SEC-012..016 | Pass |
| TC-SEC-06 | `LIBRARY_MANAGER` gọi chức năng thủ thư → `403` | TC-SEC-007, TC-SEC-008, TC-SEC-011 | Pass |
| TC-SEC-07 | Admin đổi role/status, chặn tự hạ quyền/tự khóa | TC-SEC-019 | Pass |
| TC-CIR-01 | Tạo loan + history `ACTIVE` | TC-LOAN-001, TC-RET-004 | Pass |
| TC-CIR-02 | Vượt hạn mức → `409` | TC-LOAN-003, TC-BND-002 | Pass |
| TC-CIR-03 | Đang có phiếu quá hạn → chặn mượn | — | Không có trong requirements — OQ-07 |
| TC-CIR-04 | Có phạt chưa trả → chặn mượn | TC-LOAN-005, TC-BND-023 | LOAN-005 Pass; BND-023 **Fail** (BUG-14: ngưỡng `>= 10.00`, PR #8 mong đợi `> 0`) |
| TC-CIR-05 | Gia hạn hợp lệ | TC-REN-001 | Pass |
| TC-CIR-06 | Gia hạn khi quá hạn → `409` | TC-REN-002, TC-BND-009 | Pass |
| TC-CIR-07 | Gia hạn khi người khác `PENDING` **hoặc** `READY` → `409` | TC-REN-003 (`PENDING`), TC-REN-004 (`READY`) | REN-003 Pass; REN-004 **Fail** (BUG-05) |
| TC-CIR-08 | FIFO, trả sách → người đầu hàng đợi `READY` | TC-RES-001..003 | Pass |
| TC-CIR-09 | Trả trễ → tạo penalty | TC-RET-003, TC-BND-006 | Pass |
| TC-CIR-10 | Thanh toán / miễn phạt | TC-PEN-003, TC-PEN-005 | Pass |
| TC-BVA-01 | Hạn mức đúng biên / vượt 1 | TC-BND-001, TC-BND-002, TC-BND-003 | Pass |
| TC-BVA-02 | Số lần gia hạn tối đa | TC-REN-006 | Pass |
| TC-BVA-03 | Trả đúng `DueDate` / trễ 1 ngày | TC-BND-004, TC-BND-005, TC-BND-006 | Pass |
| TC-BVA-04 | ISBN sai, FK không tồn tại, độ dài tên | TC-BND-017, TC-CAT-007, TC-CAT-008, TC-BND-013 | BND-013 Pass; BND-017 **Fail** (BUG-13, ISBN-10); CAT-007/008 **Fail** (BUG-09, `404` thay vì `400`) |
| TC-BVA-05 | Waive reason rỗng / quá dài | TC-BND-018, TC-PEN-006 | Pass |
| TC-BVA-06 | `fromDate > toDate` → `400` | TC-RPT-009 | Pass |
| TC-CON-01 | 2 mượn song song cùng copy | TC-CONC-001 | Pass 5/5 |
| TC-CON-02 | 2 mượn song song khi còn 1 slot | TC-CONC-002 | Pass 5/5 |
| TC-CON-03 | 2 thanh toán song song | TC-CONC-003 (+ TC-CONC-004 pay/waive) | Pass 5/5 |
| TC-INV-01 | Đổi trạng thái copy đang `ON_LOAN`/`ON_HOLD` | TC-INV-001, TC-INV-002 | Pass |
| TC-INV-02 | Hủy `READY` → chuyển người kế / `AVAILABLE` | TC-INV-005, TC-INV-006 | Pass |
| TC-XML-01 | Import `catalog-valid.xml` | TC-XML-002 | Pass |
| TC-XML-02 | Import sai XSD | TC-XML-003 | Pass |
| TC-XML-03 | Import xung đột nghiệp vụ, rollback | TC-XML-004 | Pass |
| TC-XML-04 | XXE | TC-XML-012 | Pass |
| TC-XML-05 | Export không BOM, hợp lệ XSD | TC-XML-007 | Pass |
| TC-RPT-01 | 7 chỉ số khớp SQL | TC-RPT-001..007 | Pass, trừ RPT-006 **Fail** (BUG-15, cắt 5000 dòng) |
| TC-RPT-02 | Drill-down | TC-RPT-010..012 | Pass |
| TC-RPT-03 | Export csv/json/xml + chống CSV injection | TC-RPT-013, TC-RPT-016 | Pass |
| TC-E2E-01 | Luồng E2E qua giao diện | TC-LOC-006, 007, 010, 011 (local); TC-E2E-001..007 (deploy) | Local Pass; deploy: TV4 chưa tự chạy (xem `deployed-e2e-report.md` của nhóm) |
| TC-E2E-02 | Mobile `390x844`, console | TC-LOC-014, TC-UI-003..005 | Chưa kiểm bằng trình duyệt (Blocked/Pending) |
| TC-E2E-03 | `401` → xóa session, về Login | TC-LOC-012 | Pass |
