# Changelog

Mọi thay đổi quan trọng của dự án được ghi nhận theo ngày, thành viên thực hiện, Plan & Phase tương ứng và trạng thái kiểm thử thực tế. Chưa phát hành release version ở giai đoạn khởi tạo.

---

## [2026-12-16] — TV3 / Group 05 (EmberVault UI Redesign, Profile Page, Report & Slides)

- **Member / Scope:** `TV3` (Frontend Lead) & Group 05 Documentation
- **Plan & Phase:** `plans/TV3-FRONTEND.md` — Phases 1–7 `DONE` + UI Redesign & Branding (`EmberVault`)
- **Changes:**
  - Áp dụng giao diện **Warm Academic Library** (`#FAF7F2`, `#1F4E46`, `#B45309`, font `Newsreader` + `Inter`) trên `src/Frontend/LibraryManagement.Web/wwwroot/css/site.css`, hệ thống nút 3D, căn chỉnh baseline nút cạnh input/select, đồng bộ kích thước badge `Status`/`Membership` (`min-width: 122px`), và cân chỉnh hàng nút trên trang chủ (`Views/Home/Index.cshtml`).
  - Bổ sung trang **My Profile** (`/Account/Profile`: `AccountController.Profile`, `ProfileViewModel`, `Views/Account/Profile.cshtml`) lấy dữ liệu thật từ `GET /api/auth/me` và `GET /api/readers/me`, liên kết trực tiếp từ nút role màu vàng trên header (`_Layout.cshtml`).
  - Định danh thương hiệu **EmberVault** trên Web UI (`_Layout.cshtml`, `Home/Index.cshtml`, `Account/Login.cshtml`), cập nhật ảnh chụp thực tế mới vào `docs/report/SSI02-Group05-Final-Report.docx` (`v1.1`), tạo bộ slide `docs/report/EmberVault-SSI02-Group05-Presentation.pptx` (`11 slides`), và cập nhật `AI-Usage/` (`AI-TV3-006`).
- **Verification:**
  - `docker build -f docker/frontend.Dockerfile -t ssi02-frontend .` (`dotnet publish -c Release` sạch lỗi); kiểm tra `http://localhost:3000` (`/` → `200`, `/Account/Profile` → `302` redirect login khi chưa đăng nhập) và chụp 9 màn hình thực tế bằng Chrome DevTools (`1440x900` & `390x844`).
  - Kiểm tra toàn vẹn ZIP/XML trên `docs/report/SSI02-Group05-Final-Report.docx` và `docs/report/EmberVault-SSI02-Group05-Presentation.pptx` hợp lệ.

---

## [2026-12-15] — TV4 (Regression sau PR #8 & hợp nhất tài liệu)

- **Member:** `TV4` (QA, AI Docs & Report Lead)
- **Plan & Phase:** `plans/TV4-QA-DOCUMENTATION.md` — P1, P3, P5, P6 `DONE`; P2, P4 `IN PROGRESS` (chờ BUG-05, BUG-09, BUG-15); P7 `IN PROGRESS`
- **Changes:**
  - Merge `origin/main` (`32412fc`, PR #8) vào `docs/tv4-test-plan`; gộp `tests/evidence/test-plan.md` thành v1.3 (183 case, kết quả chạy thật; §10 ánh xạ 38 ID của test plan PR #8), `AI-Usage/02, 03, 05, 07`, `plans/MASTER-ROADMAP.md`, `plans/TV4-QA-DOCUMENTATION.md`.
  - Đánh số lại nhật ký TV4 của nhánh này `AI-TV4-001..003` → `AI-TV4-003..005` (giữ `AI-TV4-001/002` đã merge trên `main`); thêm `AI-TV4-006`.
  - Runner: thêm `TC-AUTH-007` (register mượn ngay), `TC-SEC-019` (Admin role/status, chặn tự hạ quyền/tự khóa), `TC-XML-012` (XXE), `TC-RPT-016` (CSV formula injection); `TC-RET-004` kiểm chuỗi history; `TC-BND-018`, `TC-SEC-018`, `TC-PEN-002`, `TC-LOC-002/005` cập nhật theo rule/contract mới.
  - `tests/evidence/bug-report-by-owner.md`: 11 bug đã đóng, 8 bug còn mở + OQ-07.
- **Verification & Blockers:**
  - `Passed (executed)` trên `main` `32412fc` (LocalDB, DB mới mỗi lượt): P2 **97 Pass / 3 Fail** (trước 86/12), P3 **30 / 6** (trước 29/6), P4 **14 / 1 / 1** (trước 13/1/1), P5 local qua Frontend **13 / 0 / 1** (trước 9/4/1); `dotnet test tests/LibraryManagement.Tests` **45/45**; `ruff check` + `ruff format --check` sạch.
  - **Còn mở:** BUG-05 (gia hạn khi người khác có reservation `READY`), BUG-09, BUG-10 (TV1); BUG-11, BUG-15 (TV2); BUG-12, BUG-13 (TV1 + TV2); BUG-14, OQ-07 (nhóm chốt). `docs/requirements.md` bảng đề xuất còn ghi thanh toán toàn phần trong khi contract đã chọn trả từng phần.

---

## [2026-12-15] — TV4 (Phase 5 — tập dượt local)

- **Member:** `TV4` (QA, AI Docs & Report Lead)
- **Plan & Phase:** `plans/TV4-QA-DOCUMENTATION.md` — Phase 5 (`TODO` chờ deploy; đã tập dượt local)
- **Changes:**
  - Thêm `tests/api-collection/run_local_e2e.py`: đi qua Frontend MVC như người dùng (cookie session, antiforgery token) → Backend → DB; evidence `tests/evidence/p5-local/`.
  - `tests/evidence/test-plan.md`: thêm §4.11 (14 case `TC-LOC-*`) và BUG-16..19.
- **Verification & Blockers:**
  - `Passed (executed)`: FE `http://localhost:5113` (`net8.0` chạy bằng `DOTNET_ROLL_FORWARD=Major` trên runtime ASP.NET Core 10, không sửa code) + BE `http://localhost:5204` (LocalDB mới) run `1215133721`: **9 Pass / 4 Fail / 1 Blocked**.
  - **Chặn E2E:** 5 màn hình FE trả `500` do FE đọc `List<T>` còn BE trả object phân trang (BUG-16); tạo loan trên FE gửi `copyId` thay vì `copyCode` (BUG-17); thu phạt gọi `/pay` thay vì `/payments` (BUG-18); `401` bị controller nuốt (BUG-19).
  - Lần chạy đầu tiên có kết quả nhiễu do runner lấy antiforgery token từ trang lỗi 500 và đếm nhầm alert ẩn của Dashboard → đã sửa runner và chạy lại trên DB mới; chỉ dùng kết quả lần chạy lại.

---

## [2026-12-15] — TV4 (Phase 3 & 4)

- **Member:** `TV4` (QA, AI Docs & Report Lead)
- **Plan & Phase:** `plans/TV4-QA-DOCUMENTATION.md` — Phase 3 (`IN PROGRESS`), Phase 4 (`IN PROGRESS`)
- **Changes:**
  - Thêm `tests/api-collection/run_phase34_tests.py`: Boundary (`TC-BND-*`), XML/XSD (`TC-XML-*`, validate độc lập bằng `xmllint`), đối chiếu Report với SQL tính tay (`TC-RPT-*`) + export csv/json/xml.
  - `tests/evidence/test-plan.md` v1.2: 165 case (thêm `TC-BND-023/024/026`, `TC-XML-010/011`), Expected của nhóm Boundary theo giới hạn thật trong DTO/seed, kết luận giả thuyết `BH-01..06`, BUG-10..15.
  - Cập nhật `07-boundary.http` theo giới hạn thật; evidence `tests/evidence/p3/` và `tests/evidence/p4/`.
- **Verification & Blockers:**
  - `Passed (executed)`: Phase 4 trên Seed Data gốc (DB `LibraryManagementDb_TV4QA_P34`) run `1215124434`: **13 Pass / 1 Fail / 1 Blocked** — 7 chỉ số, monthly, popular, drill-down, export khớp SQL 100%; lệch: `inactive-items` cắt 5000/7307 dòng (BUG-15).
  - `Passed (executed)`: Phase 3 trên DB mới (`LibraryManagementDb_TV4QA_P3`) run `1215124606`: **29 Pass / 6 Fail** — 0 partial update XML, export UTF-8 round-trip + `xmllint` đạt; lỗi: không có hết hạn giữ chỗ (BUG-10), XML tạo bản sao `ON_LOAN` mồ côi (BUG-11), quy tắc năm xuất bản/ISBN không thống nhất (BUG-12/13), ngưỡng nợ phạt lệch requirements (BUG-14).
  - `ruff check` + `ruff format --check` sạch trên `tests/api-collection/`.

---

## [2026-12-15] — TV4

- **Member:** `TV4` (QA, AI Docs & Report Lead)
- **Plan & Phase:** `plans/TV4-QA-DOCUMENTATION.md` — Phase 1 (`IN PROGRESS`: `TV4-P1-T1..T3` xong, chờ review chéo), Phase 2 (`IN PROGRESS`: đã chạy thật, chờ TV1 sửa bug + regression)
- **Changes:**
  - Thêm `tests/evidence/test-plan.md` v1.1: 160 test cases đủ 9 trường, ma trận Role × Endpoint, bảng đối chiếu contract ↔ implementation thật (§1.0), tham số seed thật, giả thuyết boundary `BH-01..05`, SQL đối soát, danh sách bug BUG-01..09 (§7).
  - Thêm `tests/api-collection/`: runner `run_api_tests.py` (Python stdlib, tự tạo dữ liệu QA, request song song có barrier, kiểm tra DB qua SqlClient), `apply_results_to_plan.py`, 10 file `.http` (REST Client) đã chỉnh theo API thật, `.env.example`, `README.md`.
  - Evidence Phase 2: `tests/evidence/p2/results.json`, `tests/evidence/p2/api-test-report.md`.
  - `AI-Usage/`: hướng dẫn ghi nhật ký §3 (`README.md`), tracker 6 hạng mục & ứng viên boundary (`07-reflection.md` §3–§4), nhật ký `AI-TV4-003` (trước đây đánh số `AI-TV4-001`) trong `01`–`05`.
- **Verification & Blockers:**
  - `Passed (executed)`: Backend `main` `d69abd8` chạy local (LocalDB DB riêng `LibraryManagementDb_TV4QA`); runner run `1215123551` (3 lần chạy cùng kết quả): **86 Pass / 12 Fail / 0 Blocked**, 443 requests, 0 lỗi `500`, 0 response lộ stack trace; `ruff check` + `ruff format --check` sạch.
  - **Bug chính cho TV1:** không có `LoanStatusHistory` (BUG-01); 2 request mượn song song vượt `MaxActiveLoans` (BUG-02, 4–5/5 lượt); thanh toán song song thu tiền 2 lần (BUG-03, 4–5/5); pay + waive cùng thành công (BUG-04); gia hạn khi người khác có reservation `READY` (BUG-05).

---

## [2026-12-15] — Azure Live Deployment Verification & CD Wiring (`feat/complete-ssi02`)

- **Members / Scope:** `TV2` (Phases 8–9), `TV3` (Phase 7), `TV4` (Phase 5 Live Deployed E2E)
- **Changes:**
  - Bổ sung workflow CD Azure `.github/workflows/cd-azure.yml` (Zero Secrets: Pre-deploy `.NET 10` build+test gate -> guarded SSH deploy `AZURE_SSH_HOST`/`AZURE_SSH_USER`/`AZURE_SSH_KEY` với `docker compose pull/up -d --build --wait` -> post-deploy `/health`, `/swagger/index.html`, `/` checks).
  - Lập báo cáo kiểm chứng môi trường thật `tests/evidence/deployed-e2e-report.md` kèm 6 screenshots Azure tại `tests/evidence/screenshots/deployed/`.
  - Đồng bộ URL live Azure (`https://ssi02-group05.eastasia.cloudapp.azure.com`, `/swagger/index.html`, `/health`) và trạng thái `13/14` deliverables (chỉ còn Demo Video) trong `README.md`, `docs/deployment.md`, `plans/MASTER-ROADMAP.md`, `plans/TV2-INTEGRATION-DEVOPS.md`, `plans/TV3-FRONTEND.md`, `plans/TV4-QA-DOCUMENTATION.md`, `AI-Usage/02-progress-timeline.md`, `AI-Usage/05-human-verification.md`, `AI-Usage/06-contribution-map.md`, `docs/report/*`.
- **Verification (Live Observed `2026-12-15` on `https://ssi02-group05.eastasia.cloudapp.azure.com`):**
  - **HTTPS / TLS / Health / Swagger:** Let's Encrypt cert valid (`TLS=0`, HTTP/2 via Caddy -> Kestrel `.NET 10`); `GET /` (`200`, `464.5 ms`), `GET /health` (`200`, `264.7 ms`, `{"status":"Healthy","database":"Connected"}`), `GET /api/health` (`200`, `349.3 ms`), `GET /swagger/index.html` (`200`, `304.4 ms`).
  - **Live Azure API, RBAC, History, Reports & XML (`37/37 PASSED`, non-destructive):** 4-role login & `/api/auth/me` (`200`); `/api/users` (`admin`/`manager` `200`, `librarian`/`reader` `403`); `/api/reports/dashboard` (`staff` `200`, `reader` `403`); cross-reader isolation (`403` on `/api/loans/11`, `/history`, `/api/penalties/5`); `7,312` books; `LoanStatusHistory` (`GET /api/loans/7/history`); Dashboard KPIs (`activeLoans=5`, `overdueLoans=2`, `availableCopies=12/21 = 57.14%`, `avg=17d`), `popular-titles` (`5`), `inactive-items` (`5000`), `drill-down?dimension=active` (`5`); XML export (`200`, `5062` bytes) & invalid XSD import (`400 XML_VALIDATION_FAILED`, `booksBefore=7312`, `booksAfter=7312`).
  - **Playwright Real-Browser E2E (`29/29 PASSED`):** Unauthenticated `/Loans` -> `/Account/Login?returnUrl=%2FLoans`; role-scoped nav menus (Admin/Librarian/Reader); Desktop `1440x900` across `/Dashboard` (2 Chart.js canvases), `/Books` (search `?q=Harry`, pagination `?page=2`, `/Books/Details/2400`), `/CatalogMeta`, `/Readers`, `/Loans`, `/Loans/Details/7`, `/Reservations`, `/Penalties`, `/Users`, `/XmlCatalog`; Mobile `390x844` `scrollWidth=390 == innerWidth=390` (`0px` overflow across `/Dashboard`, `/Books`, `/Loans`, `/Penalties`, `/XmlCatalog`); `0` console errors, `0` uncaught page errors, `0` HTTP `5xx`.
  - **YAML Validation:** `yaml.safe_load` PASS trên `.github/workflows/cd-azure.yml`, `.github/workflows/ci.yml`, `docker-compose.yml`.

---

## [2026-12-15] — Frontend `.NET 10` Upgrade & Regression Verification (`feat/complete-ssi02`)

- **Member / Scope:** Frontend `.NET 10` Alignment (`TV3` / `TV2` / `TV4` verification)
- **Changes:**
  - Nâng cấp `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj` từ `net8.0` lên `net10.0` (không có NuGet `PackageReference` phụ thuộc phiên bản .NET 8 cần nâng cấp).
  - Sửa cảnh báo deprecated `ASPDEPR005` trong `src/Frontend/LibraryManagement.Web/Program.cs`: chuyển `ForwardedHeadersOptions.KnownNetworks.Clear()` sang `KnownIPNetworks.Clear()`.
  - Cập nhật `docker/frontend.Dockerfile` từ `mcr.microsoft.com/dotnet/sdk:8.0` & `aspnet:8.0` lên `mcr.microsoft.com/dotnet/sdk:10.0` & `aspnet:10.0` (giữ nguyên non-root `USER app`).
  - Cập nhật `.github/workflows/ci.yml` (`backend-ci` & `frontend-ci` dùng `.NET 10.0.x`) và `.github/workflows/cd-frontend.yml.template` (`10.0.x`).
  - Đồng bộ tài liệu sang `.NET 10` trong `README.md`, `docs/architecture.md`, `docs/deployment.md`, `src/Frontend/README.md`, `plans/TV3-FRONTEND.md`, `plans/MASTER-ROADMAP.md`, `tests/evidence/e2e-verification-report.md`, và `CHANGELOG.md`.
- **Verification (Live Observed `2026-12-15` after `.NET 10` upgrade):**
  - **Format & Release Build (`mcr.microsoft.com/dotnet/sdk:10.0`):** `dotnet format LibraryManagement.Web.csproj --verify-no-changes` & `dotnet build -c Release` -> `0 Warning(s), 0 Error(s)`.
  - **xUnit Suite (`mcr.microsoft.com/dotnet/sdk:10.0`):** `Total: 45, Passed: 45, Failed: 0, Skipped: 0` (`6.59s`).
  - **Isolated Docker Compose Stack (`ssi02-verify` ports `1435`/`8082`/`3002`):** 3/3 containers `Healthy`; `frontend` container xác nhận `Microsoft.AspNetCore.App 10.0.16` chạy dưới `uid=1654(app)`.
  - **Live API & Concurrency (`http://localhost:8082`):** `31/31 PASSED` (4-role logins, RBAC, Register auto-membership, Borrow->Renew->Return + `LoanStatusHistory`, Concurrent borrow `[201, 409]`, Concurrent penalty pay `[201, 409]`, Admin self-lockout `409`, XML export & XSD `400` rollback, Dashboard + 5 drill-downs + CSV/JSON/XML export).
  - **Playwright Real-Browser E2E (`http://localhost:3002`, Desktop `1440x900` & Mobile `390x844`):** `50/50 PASSED` (Admin/Librarian/Reader logins & role nav, Dashboard KPIs + 2 charts + CSV export, Books/CatalogMeta/Readers/Loans+History/Reservations/Penalties/Users, XmlCatalog export + invalid XSD UI table, unauthenticated & active-session `401` redirect to `/Account/Login`, Mobile `scrollWidth=390 <= innerWidth=390` trên cả 9 màn hình, `0` console errors, `0` page errors, `0` HTTP 5xx).
  - **Teardown:** Đã dọn dẹp sạch `docker compose -p ssi02-verify down -v` và file tạm `/tmp`.

---

## [2026-12-15] — `feat/complete-ssi02` (TV1, TV2, TV3, TV4 Completion & E2E Verification)

- **Members:** `TV1` (Backend), `TV2` (Integration/DevOps), `TV3` (Frontend), `TV4` (QA, AI-Usage & Final Report)
- **Plan & Phase:**
  - `plans/TV1-BACKEND.md` — Phases 1–7 (`DONE`)
  - `plans/TV2-INTEGRATION-DEVOPS.md` — Phases 1–7 (`DONE`; GitHub Actions CI xanh trên `main` `d69abd8`), Phases 8–9 (`TODO` — `BLOCKED` chờ external cloud hosting target/credentials)
  - `plans/TV3-FRONTEND.md` — Phases 1–6 (`DONE`), Phase 7 (`IN PROGRESS` — Production config & local E2E `DONE`, public deploy `BLOCKED` chờ TV2 P8)
  - `plans/TV4-QA-DOCUMENTATION.md` — Phases 1–4 & 6 (`DONE`), Phase 5 (`IN PROGRESS` — Local Docker + Playwright E2E `DONE`, deployed URL E2E `BLOCKED`), Phase 7 (`IN PROGRESS` — Slides `DONE` & `demo-script.md` sẵn sàng, chưa ghi hình Demo Video MP4/link)
- **Changes:**
  - **Backend (`src/Backend/LibraryManagement/`):**
    - Bổ sung entity `LoanStatusHistory` (`loan_status_history`), EF Core migration `20261215131832_AddLoanStatusHistory`, seed 20 bản ghi status history, trả `statusHistory[]` trong `LoanResponse` và thêm `GET /api/loans/{id}/history` (có ownership check cho `READER`).
    - Tự động tạo `ACTIVE` `Standard` `Membership` (1 năm) trong cùng transaction khi gọi `POST /api/auth/register`.
    - Hardening concurrency trong `CirculationService`: đưa kiểm tra vào trong transaction kèm SQL Server `WITH (UPDLOCK, HOLDLOCK)` trên `readers`/`penalties` và atomic conditional `ExecuteUpdateAsync` trên `copies`/`loans`/`penalties` (kèm `SemaphoreSlim` fallback cho InMemory tests).
    - Bổ sung Admin-only `PUT /api/users/{id}/role` và `PUT /api/users/{id}/status`, chặn tự hạ quyền và tự vô hiệu hóa (`409 Conflict`); xóa template `WeatherForecast.cs` / `WeatherForecastController.cs`.
    - Giải quyết toàn bộ 6 nhóm chênh lệch contract FE–BE (`docs/api-contract.md §5.1`): 1-based pagination (`page`/`pageSize`/`size`), ISBN-13 có/không gạch nối + checksum, `sortBy`/`sortDir`, `{ fullName }`/`{ name }` Author, `membershipTypeId`/`tier`, `copyCode`/`copyId`, `conditionOnReturn`/`conditionNote`, alias `POST /api/penalties/{id}/pay` + `Waive` reason `1..255`.
  - **Frontend (`src/Frontend/LibraryManagement.Web/`):**
    - Thêm `ApiClient.GetPagedAsync<T>` và `PatchAsync`, đồng bộ toàn bộ 7 danh sách (`Books`, `CatalogMeta`, `Readers`, `Loans` + `StatusHistory`, `Reservations`, `Penalties`, `Users`).
    - Tách `UnauthorizedApiException` khỏi `ApiException` để `401` không bị nuốt mà luôn xóa session và chuyển hướng `/Account/Login`.
    - Bổ sung `[RequireRole("Administrator")] UsersController` + `Views/Users/Index.cshtml` quản trị role/status tài khoản.
    - Sửa lỗi tràn ngang footer trên mobile `390x844` (`site.css` / `_Layout.cshtml`) và thêm loading indicator trong `site.js`.
  - **QA, Evidence, Docs & Report (`tests/`, `docs/`, `plans/`, `AI-Usage/`, `README.md`):**
    - Tạo `tests/api-collection/` (`ssi02-library.http`, `ssi02-library.postman_collection.json`) và `tests/evidence/` (`test-plan.md`, `unit-integration-test-results.md`, `boundary-rule-revision.md`, `report-reconciliation.md`, `e2e-verification-report.md`, 6 screenshots Playwright).
    - Mở rộng `tests/LibraryManagement.Tests/` thêm `CirculationAndBusinessRulesTests.cs` và `RbacBoundaryAndConcurrencyTests.cs` (`45` xUnit tests).
    - Biên soạn `docs/report/SSI02-Group05-Final-Report.docx`, `docs/report/SSI02-Group05-Presentation.pptx`, `docs/report/demo-script.md`.
    - Đồng bộ `docs/api-contract.md`, `plans/*.md`, `AI-Usage/02..07.md`, và `README.md` (cập nhật 4-role demo accounts, lệnh test, và ghi rõ blockers trung thực).
- **Verification (Live Observed `2026-12-15`):**
  - **Build:** Backend `.NET 10` (`0 Error(s)`) & Frontend `.NET 8` (`0 Warning(s), 0 Error(s)`).
  - **xUnit Suite (`mcr.microsoft.com/dotnet/sdk:10.0`):** `Total: 45, Passed: 45, Failed: 0, Skipped: 0` (`6.42s`).
  - **Live Docker Compose Stack (SQL Server 2022 + Backend + Frontend):** 3/3 containers `Healthy`; 2 migrations applied; seed `7312` books, `24` copies, `7` users, `5` readers, `11` loans, `20` `loan_status_history`, `6` returns, `5` penalties, `7` reservations.
  - **Live API / RBAC / Concurrency / XML:** `27/27 PASS` (bao gồm concurrent borrow `[201, 409]`, concurrent double-pay `[201, 409]` `balance=0`, 4-role RBAC + Reader isolation `403`, Admin self-lockout `409`, XML export/import/rollback).
  - **SQL-vs-API Report Reconciliation (`2026-01-01`..`2026-12-31`):** `11/11 MATCH`.
  - **Playwright Real-Browser E2E:** Desktop `1440x900` & Mobile `390x844` (`scrollWidth=390 == innerWidth=390`), 401 redirect verified, `0` console errors, `0` uncaught page errors, `0` HTTP 5xx.
- **Remaining Blockers (Explicitly Unchecked):**
  - Public Cloud Deployment (`TV2 P8–P9`, `TV3 P7`, `TV4 P5` deployed URL E2E): chờ external cloud hosting target & credentials.
  - Demo Video recording (`TV4 P7-T2`, Deliverable #13): chưa có file MP4/link; kịch bản đã sẵn sàng tại `docs/report/demo-script.md`.

---

## [2026-12-15]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phases 1, 2, 4, 5, 6 (`DONE`), Phase 3 (`IN PROGRESS` chờ `TV2-P3-T4` push CI), Phase 7 (`IN PROGRESS` — TV2 glue + `/XmlCatalog` & `/Dashboard` verified; chênh lệch contract lõi TV1–TV3 ghi nhận ngoài phạm vi TV2), Phases 8–9 (`TODO`)
- **Changes:**
  - Tích hợp phần việc TV2 lên nền `origin/main` (`feat/tv2-main-integration`) bảo toàn 100% Entities, `LibraryDbContext`, `FirstMigration`, `CirculationService` và `SeedBooksFromCsvAsync` (`7.300` books) của TV1 cũng như tính năng MVC của TV3:
    - **Phase 4:** Cập nhật đồng bộ `schemas/library-catalog.xsd` & `src/Backend/LibraryManagement/Schemas/library-catalog.xsd` (`CopyCodeType` `[A-Za-z0-9\-]{4,30}`, `Publication minOccurs="0"`).
    - **Phase 5 (`XmlCatalogController` / `XmlCatalogService` / `XmlDtos`):** `DtdProcessing.Prohibit`, `XmlResolver = null`, `IsolationLevel.Serializable` rollback `409`, `400` `camelCase` `errors[]`, UTF-8 no-BOM export (lọc `Copies.Any() && BookAuthors.Any()` để không xuất 7.300 sách CSV chưa có bản sao).
    - **Phase 6 (`ReportsController` / `ReportService` / `ReportDtos`):** 7 chỉ số SSI-02 khớp `LoanStatus`/`CopyStatus` của `main`, `fromDate > toDate` -> `400`, flat `ReportDrillDownLoanDto` khớp TV3 `LoanDto` trên cả 6 dimensions, export CSV/JSON/XML (chống CSV formula injection CWE-1236, `MaxReportRows = 5000`).
    - **Phase 7 Integration Glue:** `Program.cs` (`ApiRoutePrefixConvention` `/api`, `/health` & `/api/health`, `DefaultCors`, gated `UseHttpsRedirection()`, `OnTokenValidated`, `UseSwagger()` mọi môi trường), `JwtTokenService.ResolveSecret`, alias không phá vỡ (`LoginResponse.Token`, `UserResponse.Id`/`Role`/`ReaderId`, `CategoryResponse.Id`, `MappingHelpers.ToUserResponseWithReaderId`), `DbSeeder` `Seed:DemoData`, và FE `DashboardController.LoadCategoriesAsync` (`PagedResult` + `List`) + gated `UseHttpsRedirection()`.
    - **Phase 2 & 3:** Kích hoạt 3 services mặc định trong `docker-compose.yml` (bỏ `profiles:`, yêu cầu `JWT_SECRET:?`, non-root `USER app` cho `docker/backend.Dockerfile` `.NET 10` & `docker/frontend.Dockerfile` `.NET 8`), cập nhật `scripts/up.sh`, `.env.example`, `.gitignore`, `.dockerignore`, `.github/workflows/ci.yml` (`.NET 10`+`8.0.x`+`.slnx`+xUnit+Docker) & `cd-backend.yml.template`.
    - **Hermetic Tests & Docs:** Tạo `tests/LibraryManagement.Tests/` (`34` xUnit tests), khôi phục `AI-Usage/README.md`, hợp nhất `AI-Usage/01..07.md` (`AI-TV1-*`, `AI-TV2-*`, `AI-TV3-*`), cập nhật `README.md`, `src/Backend/README.md`, `docs/*`, `plans/*`.
- **Verification (Live Observed `2026-12-15`):**
  - **Build & Format:** Backend `.NET 10` (`LibraryManagement.slnx`) & Frontend `.NET 8` (`LibraryManagement.Web.csproj`) `dotnet restore` / `dotnet format --verify-no-changes` / `dotnet build -c Release` -> `0 Error(s)`.
  - **xUnit (`tests/LibraryManagement.Tests/`):** `Total: 34, Passed: 34, Failed: 0, Skipped: 0`.
  - **Static & XSD:** `schemas/library-catalog.xsd` byte-identical với `src/Backend/LibraryManagement/Schemas/library-catalog.xsd`; `bash -n scripts/up.sh`, `docker compose config --quiet` PASS; `JWT_SECRET=""` fail-fast (`exit != 0`).
  - **Live Docker Compose E2E (`FRONTEND_PORT=3001`, `SEED_DEMO_DATA=true`):** 3 containers (`sqlserver`, `backend`, `frontend`) `Healthy`, non-root `uid=1654(app)`; DB seed `7312` books (`7300` CSV + `12` demo), `24` copies, `11` loans, `5` readers, `7` reservations, `5` penalties, `2` payments; `/api/reports/dashboard` KPIs (`activeLoans=5`, `overdueLoans=2`, `availableCopies=12`, `activeInventoryCopies=21`, `availabilityRatePercent=57.14`, `averageLoanDurationDays=17`), `popular-titles` (5), `inactive-items` (`5000` cap), 6 `drill-down` (`active=5`, `overdue=2`, `returned=6`, `category=405->9`, `month=2026-11->5`, `book=7308->2`) khớp 100%; XML import (`invalid-schema` `400`, `invalid-business` `409` rollback, `valid` `200` `3` pubs/`6` copies) + export (`200` UTF-8 no-BOM, `lxml` XSD valid); MVC `:3001` `Account/Login`, `/XmlCatalog`, `/Dashboard`, `/Dashboard/DrillDown`, `/Dashboard/Export`, `POST /XmlCatalog/Import` đạt `200`.

---

## [2026-12-14]

- **Member:** `TV3` (Frontend Lead)
- **Plan & Phase:** `plans/TV3-FRONTEND.md` — Phase 5, Phase 6 & Phase 7 Prep (`IN PROGRESS` — code & `dotnet publish -c Release` `DONE`, chờ tích hợp runtime Backend/TV2)
- **Changes:**
  - Mở rộng `IApiClient` / `ApiClient.cs` (`PostMultipartAsync` và `GetBytesAsync`).
  - Hoàn thiện **Phase 5 (`TV3-P5-T1`..`T3`)**: `XmlCatalogModels`, `XmlCatalogController` (`Index`, `Import`, `Export`), `Views/XmlCatalog/Index.cshtml` (loading state, bảng lỗi XSD 4 cột `camelCase`, `409` rollback banner).
  - Hoàn thiện **Phase 6 (`TV3-P6-T1`..`T4`)**: `DashboardModels`, `DashboardController` (`Index`, `DrillDown`, `Export`), `Views/Dashboard/Index.cshtml` & `_DrillDownPartial.cshtml` (4 KPI cards, 2 biểu đồ `Chart.js` CDN, 2 bảng responsive, filter chặn `fromDate > toDate`, modal drill-down và Export CSV/JSON/XML).
  - Rà soát **Phase 7 Prep**: thêm `appsettings.Production.json` (`BaseUrl` rỗng buộc đọc `ApiSettings__BaseUrl`), cấu hình `ForwardedHeadersOptions` & Session cookie policy trong `Program.cs`, cập nhật `docs/deployment.md` và bổ sung `AI-003` vào `AI-Usage/`.
- **Verification & Blockers:**
  - `dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release` pass (`0 Warning, 0 Error`).
  - `BLOCKED (Runtime & Deploy)`: Chờ TV1/TV2 hoàn tất Backend/XML/Reporting APIs và Deployed Backend URL.

---

## [2026-12-12]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Đồng bộ hạ tầng & xử lý review PR #2 (`docs/tv3-aspnet-frontend`)
- **Changes:**
  - Sửa các điểm review trên PR #2: sắp xếp lại thứ tự ngày trong `CHANGELOG.md`, cập nhật tên MVC Views và cơ chế xử lý `401` (`AuthHeaderHandler` + MVC Exception Filter/Middleware) trong `plans/TV3-FRONTEND.md`, đồng bộ `docs/api-contract.md` và `plans/MASTER-ROADMAP.md`.
  - Đồng bộ hạ tầng Frontend sang **ASP.NET Core MVC (.NET 8 LTS)**: cập nhật `docker/frontend.Dockerfile.template`, `docker-compose.yml` (`frontend` port `3000:8080`, `ApiSettings__BaseUrl`), `.env.example` (`API_BASE_URL`, `DOCKER_API_BASE_URL`), `scripts/up.sh`, `.github/workflows/ci.yml` (`frontend-ci` dùng `.NET 8` + `src/Frontend/**/*.csproj`), `.github/workflows/cd-frontend.yml.template`, `docs/deployment.md`, `README.md`, và `plans/TV2-INTEGRATION-DEVOPS.md`.
- **Verification:**
  - `Passed`: `docker compose --env-file .env.example config --quiet`, `docker compose --env-file .env.example --profile full config --quiet`, `bash -n scripts/up.sh`, và YAML syntax (`yaml.safe_load`) cho `docker-compose.yml`, `.github/workflows/ci.yml`, `.github/workflows/cd-frontend.yml.template`.

---

## [2026-12-14]

- **Member:** `TV3` (Frontend Lead)
- **Plan & Phase:** `plans/TV3-FRONTEND.md` — Phase 5, Phase 6 & Phase 7 Prep (`IN PROGRESS` — code & `dotnet publish -c Release` `DONE`, chờ tích hợp runtime Backend/TV2)
- **Changes:**
  - Mở rộng `IApiClient` / `ApiClient.cs` (`PostMultipartAsync` và `GetBytesAsync`).
  - Hoàn thiện **Phase 5 (`TV3-P5-T1`..`T3`)**: `XmlCatalogModels`, `XmlCatalogController` (`Index`, `Import`, `Export`), `Views/XmlCatalog/Index.cshtml` (loading state, bảng lỗi XSD 4 cột `camelCase`, `409` rollback banner).
  - Hoàn thiện **Phase 6 (`TV3-P6-T1`..`T4`)**: `DashboardModels`, `DashboardController` (`Index`, `DrillDown`, `Export`), `Views/Dashboard/Index.cshtml` & `_DrillDownPartial.cshtml` (4 KPI cards, 2 biểu đồ `Chart.js` CDN, 2 bảng responsive, filter chặn `fromDate > toDate`, modal drill-down và Export CSV/JSON/XML).
  - Rà soát **Phase 7 Prep**: thêm `appsettings.Production.json` (`BaseUrl` rỗng buộc đọc `ApiSettings__BaseUrl`), cấu hình `ForwardedHeadersOptions` & Session cookie policy trong `Program.cs`, cập nhật `docs/deployment.md` và bổ sung `AI-003` vào `AI-Usage/`.
- **Verification & Blockers:**
  - `dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release` pass (`0 Warning, 0 Error`).
  - `BLOCKED (Runtime & Deploy)`: Chờ TV1/TV2 hoàn tất Backend/XML/Reporting APIs và Deployed Backend URL.

---

## [2026-12-12]

- **Member:** `TV3` (Frontend Lead)
- **Plan & Phase:** `plans/TV3-FRONTEND.md` — Phase 3 & Phase 4 (`IN PROGRESS` — code & Release build `DONE`, chờ tích hợp runtime Backend)
- **Changes:**
  - Hoàn thiện **Phase 3 (`TV3-P3-T1`..`T3`)**: `PagedResult`, `CatalogueModels`, `ReaderModels`, `BooksController` (`Index`, `Details`, `Create`, `Edit`, `Delete`, `AddCopy`, `UpdateCopyStatus`), `CatalogMetaController` (`Authors`/`Categories`/`Publishers`), `ReadersController` (`Index`, `Details`, `Create`, `Edit`, `Delete`, `AddMembership`) và các Razor Views tương ứng.
  - Hoàn thiện **Phase 4 (`TV3-P4-T1`..`T3`)**: `LendingModels`, `LoansController` (`Index`, `Details` kèm `LoanStatusHistory`, `Create`, `Return`, `Renew`), `ReservationsController` (FIFO queue `Index`/`Create`/`Cancel`), `PenaltiesController` (`Index`/`Pay`/`Waive` phân quyền theo role) và nối toàn bộ menu trong `_Layout.cshtml`.
- **Verification & Blockers:**
  - `dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore` pass (`0 Warning, 0 Error`).
  - `BLOCKED (Runtime E2E)`: Chờ Backend được merge/chạy trên `src/Backend/` để kiểm thử luồng CRUD, mượn/trả/gia hạn/phạt thực tế.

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
