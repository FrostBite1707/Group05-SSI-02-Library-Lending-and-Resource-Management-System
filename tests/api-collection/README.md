# API Test Collection (`tests/api-collection/`)

> **Owner:** TV4 — `plans/TV4-QA-DOCUMENTATION.md` Phase 1 (`TV4-P1-T2`) & Phase 2  
> **Đối tượng kiểm thử:** Backend thật trên `main` (`src/Backend/LibraryManagement`). Mỗi request/case gắn `Test ID` trong [test-plan.md](../evidence/test-plan.md).  
> **Lưu ý:** Runner được viết theo hành vi thật của Backend. Từ `main` `32412fc` (PR #8) API đã thêm alias cho contract (phân trang `page` từ 1 + `pageSize`, `copyId`, `/pay`, `PUT` status…); runner vẫn dùng dạng cũ (`size`, `copyCode`, `/payments`, `PATCH`) và cả hai đều được Backend chấp nhận. Bảng đối chiếu tại [test-plan.md §1.0](../evidence/test-plan.md).

## 1. Thành phần

| File | Vai trò |
|---|---|
| `run_api_tests.py` | **Runner tự động Phase 2** (Python stdlib): Smoke/Migrations, Auth & RBAC/Ownership, CRUD & Validation, Business Rules, **Concurrency** (request song song có barrier), **State Invariants** (SQL). Tự tạo dữ liệu riêng mỗi lần chạy (hậu tố `QA<run>`), ghi evidence vào `tests/evidence/p2/` |
| `run_phase34_tests.py` | **Runner Phase 3 + 4**: Boundary (`TC-BND-*`), XML/XSD (`TC-XML-*`, dùng `xmllint` để validate độc lập), đối chiếu 7 chỉ số Report với SQL tính tay (`TC-RPT-*`). Evidence: `tests/evidence/p3/`, `tests/evidence/p4/` |
| `run_local_e2e.py` | **Tập dượt Phase 5 local**: đi qua Frontend MVC (cookie session + antiforgery) → Backend → DB, kiểm tra menu/quyền, 9 màn hình, tạo loan/trả/thu phạt/miễn phạt, upload XML, drill-down, xử lý `401`. Evidence: `tests/evidence/p5-local/`. Không thay thế E2E trên bản deploy |
| `apply_results_to_plan.py` | Điền `Actual Result` / `Pass/Fail` / `Evidence` vào `test-plan.md` từ `results.json` (dùng lại cho regression) |
| `ssi02-library.http`, `ssi02-library.postman_collection.json` | Collection tổng hợp của PR #8 (REST Client / Postman v2.1), một file cho 10 nhóm API |
| `00-smoke.http` … `09-xml.http` | Collection thủ công cho VS Code [REST Client](https://marketplace.visualstudio.com/items?itemName=humao.rest-client) để demo/kiểm tra từng request |
| `.env.example` | Mẫu biến môi trường (copy thành `.env`, đã bị `.gitignore` loại trừ) |

## 2. Chạy runner Phase 2

```bash
# 1) Chạy Backend trên DB QA riêng (KHÔNG dùng DB production). Ví dụ với SQL Server LocalDB:
cd src/Backend/LibraryManagement
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5204
export 'ConnectionStrings__DefaultConnection=Server=(localdb)\mssqllocaldb;Database=LibraryManagementDb_TV4QA;Trusted_Connection=True;TrustServerCertificate=True'
export Jwt__Secret=<chuỗi ngẫu nhiên >= 32 ký tự>
dotnet run --no-launch-profile

# 2) Điền mật khẩu demo vào tests/api-collection/.env (xem .env.example), rồi:
python tests/api-collection/run_api_tests.py --base http://localhost:5204 \
  --db 'Server=(localdb)\mssqllocaldb;Database=LibraryManagementDb_TV4QA;Integrated Security=True' --rounds 5
python tests/api-collection/apply_results_to_plan.py tests/evidence/p2/results.json
```

- Phase 3/4 (chạy trên **DB mới** để Phase 4 đối chiếu đúng Seed Data gốc và Phase 3 import được file mẫu):

```bash
python tests/api-collection/run_phase34_tests.py --phase 4 --base http://localhost:5204 --db '<QA DB mới>'
python tests/api-collection/run_phase34_tests.py --phase 3 --base http://localhost:5204 --db '<QA DB mới khác>'
python tests/api-collection/apply_results_to_plan.py tests/evidence/p3/results.json
python tests/api-collection/apply_results_to_plan.py tests/evidence/p4/results.json
```

- Kiểm tra DB dùng PowerShell + `System.Data.SqlClient` (Windows). Trên máy không có, thêm `--no-sql` (các case cần chỉnh `due_date`/đếm bản ghi sẽ ghi `Blocked`).
- Exit code `0` khi không có case `Fail`, `1` khi có `Fail`, `2` khi thiếu cấu hình/đăng nhập thất bại.

## 3. Collection `.http` (thủ công)

| File | Nhóm test | Phase TV4 |
|---|---|---|
| `00-smoke.http` | `/health`, Swagger, đăng nhập 4 demo accounts | P2 |
| `01-auth-security.http` | JWT, register role injection, RBAC `403`, ownership | P2 |
| `02-catalogue.http` | Books/Copies/Authors/Publishers/Categories, search/paging, copy invariants | P2 |
| `03-readers.http` | Readers & Memberships | P2 |
| `04-lending.http` | Loan/Return/Renew + business rules | P2 |
| `05-reservations.http` | FIFO queue, hủy `READY`, lazy expiration | P2 |
| `06-penalties.http` | Payments, Waive, mượn lại sau khi tất toán | P2 |
| `07-boundary.http` | Giá trị biên theo giới hạn thật trong DTO/seed | P3 |
| `08-reports.http` | Dashboard, popular, inactive, drill-down, export, `fromDate > toDate` | P4 |
| `09-xml.http` | Import valid/invalid, rollback, export | P3 |

- Trong mỗi file, chạy request `login*` đầu tiên (REST Client chỉ chia sẻ biến trong cùng file); điền các biến `@xxx = 0` bằng ID/`copyCode` thật trước khi gửi request liên quan.
- Đã kiểm tra `2026-12-15`: `00-smoke.http` và `08-reports.http` chạy trên Backend local trả đúng mã mong đợi (200; 400 khi `fromDate > toDate`).

## 4. Evidence

- Kết quả runner: `tests/evidence/p2/results.json` (chi tiết từng case) và `tests/evidence/p2/api-test-report.md` (bảng tổng hợp).
- Không commit `.env`, mật khẩu, token. Không chạy runner trên DB production (runner tạo dữ liệu và sửa `due_date`/`end_date` bằng SQL).
