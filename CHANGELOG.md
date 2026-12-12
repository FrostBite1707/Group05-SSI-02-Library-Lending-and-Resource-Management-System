# Changelog

Mọi thay đổi quan trọng của dự án được ghi nhận theo ngày, thành viên thực hiện, Plan & Phase tương ứng và trạng thái kiểm thử thực tế. Chưa phát hành release version ở giai đoạn khởi tạo.

---

## [2026-12-12]

- **Member:** `TV1` & `TV2` (Backend Sync, DevOps, XML/XSD, Reporting & Verification trên nhánh `backend`)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phase 2 (`DONE`), Phase 3 (`IN PROGRESS`), Phase 5 (`DONE`), Phase 6 (`IN PROGRESS` — APIs & Export `DONE`), Phase 7 (`IN PROGRESS` — Docker Compose Auth FE->BE)
- **Changes:**
  - Đồng bộ `origin/develop` vào nhánh `backend` và di chuyển project Backend `.NET 10` vào `src/Backend/LibraryManagement.Api/` (`LibraryManagement.slnx`, `LibraryManagement.csproj`); chuẩn hóa prefix `/api/...`, `/health`, fail-fast `Jwt:Secret`, `Cors__AllowedOrigins` chuỗi phân cách dấu phẩy, DTO Auth/Error `camelCase`, `MigrateAsync()` + idempotent `DbSeeder` (4 demo accounts), và concurrency lock cho lưu thông.
  - Hoàn thiện `docker/backend.Dockerfile` (`.NET 10`), `docker/frontend.Dockerfile` (`.NET 8`), bỏ `profiles:` trong `docker-compose.yml`, cập nhật `scripts/up.sh` và `.github/workflows/ci.yml` (`backend-ci` cài `.NET 8.0` + `10.0`, nhận diện `*.slnx`, `sqlserver-smoke-test` chạy riêng `sqlserver`).
  - Cài đặt TV2 Phase 5 (`XmlCatalogService`, `XmlCatalogController`, `XmlDtos`, `Schemas/library-catalog.xsd`): `POST /api/xml/catalog/import` (XSD validation trước transaction, lỗi `400` `camelCase`, rollback `409` khi trùng `CopyCode`, chuẩn hóa ISBN-10/13 & map `CopyStatus`) và `GET /api/xml/catalog/export` (`MemoryStream` + `UTF8Encoding(false)`).
  - Cài đặt TV2 Phase 6 (`ReportService`, `ReportsController`, `ReportDtos`): `GET /api/reports/dashboard`, `popular-titles`, `inactive-items`, `drill-down` (`active|overdue|returned|category|month|book`), `export` (`csv|json|xml`), validate `fromDate <= toDate`.
- **Verification & Blockers:**
  - `Passed (Local Docker Stack)`:
    - Static checks: `yaml.safe_load` (`ci.yml`, `docker-compose.yml`), `docker compose --env-file .env.example config --quiet`, `bash -n scripts/up.sh`, `.editorconfig` (LF/no trailing whitespace/final newline/UTF-8 no BOM), `.gitignore` (`.env` ignored).
    - `docker compose up -d --build --wait` (test với `FRONTEND_PORT=3001` trong `.env` tạm do `:3000` trên host đang dùng bởi `ssi02-demo-frontend`): cả 3 containers (`ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend`) lên `healthy`; EF Core migration `20261205015752_FirstMigration` và `DbSeeder` chạy thành công.
    - API & XML/XSD: `/health` (`200`), `/swagger` & `/swagger/v1/swagger.json` (`200`), 4 demo logins (`200`), forged JWT (`401`), RBAC `reader1` (`403`), `catalog-invalid-schema.xml` (`400` `camelCase` errors + 0 DB change), `catalog-invalid-business.xml` (`409` rollback + 0 DB change), `catalog-valid.xml` (`200`, `3` books / `6` copies), `GET /api/xml/catalog/export` (`application/xml; charset=utf-8`, XML declaration `utf-8`, strict XML parse + round-trip XSD check).
    - Reports & MVC: tạo 2 loans, trả 1 loan, kiểm chứng 7 chỉ số SSI-02 (`activeLoans=1`, `overdueLoans=1`, `availableCopies=1`, `activeInventoryCopies=5` loại `WITHDRAWN` & giữ `DAMAGED`, `availabilityRatePercent=20`, `averageLoanDurationDays=4`), 6 dimensions `drill-down`, `popular-titles`, `inactive-items`, `fromDate > toDate` -> `400` trên cả 5 endpoints, `export` (`csv`/`json`/`xml`), và MVC `Account/Login` -> `Home/Index` qua `http://backend:8080/api`.
  - `Remaining / Blockers`: Chưa chạy `backend-ci`/`frontend-ci` trên GitHub Actions runner (`TV2-P3-T4`, chờ push/PR); chưa cập nhật bảng mẫu `docs/integration.md` (`TV2-P6-T5`); thiếu các màn hình XML/Dashboard phía TV3 (`TV2-P7-T3`); chưa deploy lên môi trường public (`Phase 8–9`).

---

## [2026-12-12 — Infra Sync]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Đồng bộ hạ tầng & xử lý review PR #2 (`docs/tv3-aspnet-frontend`)
- **Changes:**
  - Sửa các điểm review trên PR #2: sắp xếp lại thứ tự ngày trong `CHANGELOG.md`, cập nhật tên MVC Views và cơ chế xử lý `401` (`AuthHeaderHandler` + MVC Exception Filter/Middleware) trong `plans/TV3-FRONTEND.md`, đồng bộ `docs/api-contract.md` và `plans/MASTER-ROADMAP.md`.
  - Đồng bộ hạ tầng Frontend sang **ASP.NET Core MVC (.NET 8 LTS)**: cập nhật `docker/frontend.Dockerfile.template`, `docker-compose.yml` (`frontend` port `3000:8080`, `ApiSettings__BaseUrl`), `.env.example` (`API_BASE_URL`, `DOCKER_API_BASE_URL`), `scripts/up.sh`, `.github/workflows/ci.yml` (`frontend-ci` dùng `.NET 8` + `src/Frontend/**/*.csproj`), `.github/workflows/cd-frontend.yml.template`, `docs/deployment.md`, `README.md`, và `plans/TV2-INTEGRATION-DEVOPS.md`.
- **Verification:**
  - `Passed`: `docker compose --env-file .env.example config --quiet`, `docker compose --env-file .env.example --profile full config --quiet`, `bash -n scripts/up.sh`, và YAML syntax (`yaml.safe_load`) cho `docker-compose.yml`, `.github/workflows/ci.yml`, `.github/workflows/cd-frontend.yml.template`.

---

## [2026-12-11]

- **Member:** `TV3` (Frontend Lead)
- **Plan & Phase:** `plans/TV3-FRONTEND.md` — Cập nhật định hướng kỹ thuật trước Phase 1 (`TODO`)
- **Changes:**
  - Chuyển kế hoạch Frontend từ React/TypeScript/Vite (Node.js) sang **ASP.NET Core MVC / Razor Pages** (`.NET`, `HttpClient` + `DelegatingHandler` đọc `ApiSettings__BaseUrl`, Session/Cookie Auth, Bootstrap + Chart.js CDN) trong `plans/TV3-FRONTEND.md` và `src/Frontend/README.md`.
  - Đồng bộ tài liệu kiến trúc và triển khai trong `docs/architecture.md`, `docs/api-contract.md` và `docs/deployment.md`.
  - Hoàn thiện khung Tuần 1 Frontend (`TV3-P1-T1`..`T3`, `TV3-P2-T1`..`T3`) tại `src/Frontend/LibraryManagement.Web/`: `ApiClient`, `AuthHeaderHandler`, `UnauthorizedExceptionFilter` (`401`), `_Layout.cshtml` responsive `390px`, `AuthService` (Session), `AccountController` (`Login`/`Register`/`Logout`/`AccessDenied`) và `RequireRoleAttribute` cho 4 roles.
- **Verification & Blockers:**
  - `dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore` pass (`0 Warning, 0 Error`).
  - Đã kiểm tra nhất quán tài liệu (`plans/TV3-FRONTEND.md`, `src/Frontend/README.md`, `docs/`).
  - **Next / Note:** Phần E2E đăng nhập 4 demo accounts và kiểm tra browser `390x844` chờ tích hợp Backend; phần `docker/frontend.Dockerfile.template`, `.github/workflows/ci.yml` (`frontend-ci`) và `plans/TV2-INTEGRATION-DEVOPS.md` của TV2 giữ nguyên cấu hình cũ chờ TV2 đồng bộ sang `.NET`.

---

## [2026-12-09]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phase 4 (`DONE`)
- **Changes:**
  - Tạo [schemas/library-catalog.xsd](schemas/library-catalog.xsd) (`urn:ssi02:library-catalog:v1`) kiểm tra bắt buộc `ISBN` (chuẩn độ dài ISBN-10/13), `Title`, `Authors/Author`, `Category`, `Publisher`, `Year` (`1450..2100`), `Copy/@code` và `Copy/@status`.
  - Tạo 3 file XML mẫu SSI-02: [samples/xml/catalog-valid.xml](samples/xml/catalog-valid.xml) (3 đầu sách, nhiều tác giả, nhiều bản sao hợp lệ), [samples/xml/catalog-invalid-schema.xml](samples/xml/catalog-invalid-schema.xml) (`ISBN=1234`, thiếu `Authors`, `Year=1200`, `code="CP"`, `status="Broken"`), và [samples/xml/catalog-invalid-business.xml](samples/xml/catalog-invalid-business.xml) (đạt XSD nhưng trùng `COPY-DUP-001` giữa 2 bản ghi để test rollback ở Phase 5).
  - Cập nhật trạng thái `Phase 4 = DONE` trong `plans/TV2-INTEGRATION-DEVOPS.md` và `plans/MASTER-ROADMAP.md`.
- **Verification:**
  - `Passed` bằng W3C XSD 1.0 Validator (JDK 21 `SchemaFactory` qua container ephemeral `maven:3.9.11-eclipse-temurin-21`): biên dịch `schemas/library-catalog.xsd` thành công; `catalog-valid.xml` PASS; `catalog-invalid-business.xml` PASS XSD; `catalog-invalid-schema.xml` FAIL đúng với 9 lỗi schema; 10/10 ca kiểm thử biên (`ISBN=1234`, `123456789`, `9780132350884`, `978-0-13-235088-4`, `0-306-40615-X`, `Title` toàn khoảng trắng, `Year` 1449/2101, `CopyCode` ngắn, `Status` sai enum) đạt 100%.

---

## [2026-12-04]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phase 2 (`IN PROGRESS`: SQL Server & Full-Stack Compose/Nginx Prep `DONE`, kích hoạt BE/FE `BLOCKED` chờ TV1 & TV3), Phase 3 (`IN PROGRESS`)
- **Changes:**
  - Bổ sung `docker/frontend.Dockerfile.template`, `docker/nginx.conf` (phục vụ React/Vite SPA và reverse proxy `/api/` -> `http://backend:8080`), và kích hoạt cài `curl` trong `docker/backend.Dockerfile.template` cho healthcheck.
  - Cập nhật `docker-compose.yml` cấu hình đầy đủ cả 3 services (`sqlserver`, `backend`, `frontend` dùng `profiles` chưa kích hoạt mặc định) và cập nhật `.env.example` (`DOCKER_VITE_API_BASE_URL=/api`).
  - Tạo script 1 lệnh `./scripts/up.sh` tự động tạo `.env` (nếu thiếu), bật SQL Server và tự động build/chạy Backend + Frontend ngay khi có source code & Dockerfile.
  - Cập nhật `README.md`, `docs/deployment.md`, `plans/TV2-INTEGRATION-DEVOPS.md` (bổ sung `TV2-P2-T7`..`T10`, dependencies với TV1 & TV3, checklist) và `plans/MASTER-ROADMAP.md`.
  - Đối chiếu chéo toàn bộ `plans/*.md` với tài liệu giảng viên (`.docx`): bổ sung quy trình Git/PR/Issue (Mục IV), checklist chống rớt & 5 kỹ năng bảo vệ (Mục IX) vào `MASTER-ROADMAP.md`; bổ sung user/role admin API & AI-Usage tasks cho TV1/TV2/TV3, ghi chú `XSLT không bắt buộc`, detail view & edit cho TV3, và chuẩn kiểm tra 6 nhóm AI-Usage + luyện tập bảo vệ cho TV4.
  - Chuẩn hóa toàn bộ tài liệu & kế hoạch sau audit độc lập: đồng bộ tên Entity/Role (`Administrator`, `Membership.Tier`, `Payment.Method`, `Loan.Return`, State Transition Table), sửa regex XSD 1.0 (bỏ `^...$`), thống nhất 7 công thức báo cáo & phân tách Snapshot KPI vs Period Metrics trong `docs/integration.md`, bổ sung JSON DTOs + Error Envelope + `multipart/form-data` XML + Report contracts vào `docs/api-contract.md`, đồng bộ Dockerfile/ports/13 biến môi trường, bỏ dependency thừa & vòng lặp CORS ở `plans/`, chuyển toàn bộ link `file:///` sang relative links, và nâng cấp `AI-Usage/03-prompt-log.md` sang complete prompt log.
  - Bổ sung đặc tả kỹ thuật & acceptance criteria phòng lỗi từ kết quả kiểm thử demo: sửa regex ISBN XSD 1.0 theo chuẩn độ dài 10/13 (`minLength=10`, `maxLength=17`), bổ sung yêu cầu XML Export UTF-8 chuẩn + round-trip XSD test, chuẩn hóa `camelCase` JSON cho `ExceptionHandlingMiddleware` và che lỗi `500`, bổ sung cơ chế chống race condition thực sự ở SQL Server (Filtered Unique Index `IX_Loans_CopyId_Open`, khóa hàng `Reader WITH (UPDLOCK, HOLDLOCK)`, cập nhật atomic cho `Penalty`/`Copy`), thêm `ReservedCopyId` cho `Reservation` và ràng buộc bất biến trạng thái `Copy`/`Reservation`, cấm fallback `JWT_SECRET` & `EnsureCreated()`, bổ sung validation `ISBN`/`authorIds`/`MaxLength`/`fromDate <= toDate`, chuẩn hóa drill-down predicates (`active`/`overdue`/`returned`/`category`/`month`/`book`), bổ sung tiêu chí UI responsive `390px`/xử lý `401`/loading/bắt lỗi async cho TV3, thêm nhóm test concurrency/invariant/security cho TV4, và liệt kê 5 quyết định nghiệp vụ mở chờ nhóm xác nhận.
- **Verification & Blockers:**
  - `Passed` phần hiện có: `docker compose config --quiet` (mô phỏng CI), `docker compose --profile full config --quiet`, `nginx -t` trên `docker/nginx.conf`, `bash -n scripts/up.sh`, `docker compose up -d --wait sqlserver` (`ssi02-sqlserver` healthy), và `./scripts/up.sh`.
  - `BLOCKED`: Chưa kích hoạt và chưa kiểm thử container `backend` và `frontend` vì chưa có source code thật từ TV1 (`src/Backend/`) và TV3 (`src/Frontend/`).

---

## [2026-12-03]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phase 1 (`DONE`), Phase 2 (`DONE`), Phase 3 (`IN PROGRESS` — Infra CI `TV2-P3-T1`–`T3` hoàn thành, `TV2-P3-T4` chờ TV1)
- **Changes:**
  - Khởi tạo bộ tài liệu kỹ thuật trong `docs/` (`requirements.md`, `architecture.md`, `api-contract.md`, `integration.md`, `deployment.md`).
  - Khởi tạo lộ trình tổng thể `plans/MASTER-ROADMAP.md` và kế hoạch chi tiết cho 4 thành viên (`TV1-BACKEND.md`, `TV2-INTEGRATION-DEVOPS.md`, `TV3-FRONTEND.md`, `TV4-QA-DOCUMENTATION.md`).
  - Thiết lập cấu trúc repository nền tảng: `.gitignore`, `.dockerignore`, `.env.example`, `README.md`, `CHANGELOG.md`, `AGENTS.md`.
  - Khởi tạo đầy đủ khung hồ sơ minh bạch AI trong `AI-Usage/` (`README.md` và các file `01`–`07`) với entry thực tế `AI-001`.
  - Thiết lập hạ tầng Docker SQL Server 2022 (`docker-compose.yml`, `docker/backend.Dockerfile.template`) và nền tảng CI/CD (`.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`).
  - Bổ sung `.editorconfig`, `ruff.toml` và job `code-quality` trong `.github/workflows/ci.yml` (validate YAML, `ruff check`/`ruff format` có điều kiện cho Python, kèm template `dotnet format` cho C# Backend và ESLint cho Frontend).
  - Hoàn thiện Base cho cả 4 thành viên (`src/Backend/README.md`, `src/Frontend/README.md`, `schemas/README.md`, `samples/xml/README.md`, `tests/README.md`), nâng cấp `ci.yml` để tự động nhận diện và chạy `backend-ci` + `frontend-ci` khi có code thật, đồng thời bổ sung `.github/workflows/cd-frontend.yml.template`.
- **Verification:** `Passed (Phase G)` — Đã kiểm chứng thực tế:
  - Toàn bộ file cấu trúc, link trong `README.md` và zero fake BE/FE projects / zero secrets.
  - YAML syntax (`python3` `yaml.safe_load`) pass trên `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template` và `docker-compose.yml`.
  - `.env` tạm thời được `.gitignore` loại trừ (`git check-ignore -v .env` -> `.gitignore:24:.env`).
  - `docker compose config --quiet` exited `0`; `docker compose up -d --wait` đưa container `ssi02-sqlserver` (`mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`) lên trạng thái `Healthy` trên port `1433`.
  - Test persistence bằng `/opt/mssql-tools18/bin/sqlcmd` (tạo DB `SSI02_VerifyDb`, bảng `SmokeTest`, insert `(1, N'persist-ok')`, `docker compose down` không `-v` rồi `up -d --wait`, select lại ra đúng `1  persist-ok`).
  - Dọn sạch môi trường bằng `docker compose down -v` và xóa `.env` tạm thời; `git status --short` sạch và không lộ secrets.
