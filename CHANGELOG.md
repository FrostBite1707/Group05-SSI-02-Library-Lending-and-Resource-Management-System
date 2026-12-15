# Changelog

Mọi thay đổi quan trọng của dự án được ghi nhận theo ngày, thành viên thực hiện, Plan & Phase tương ứng và trạng thái kiểm thử thực tế. Chưa phát hành release version ở giai đoạn khởi tạo.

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
  - `AI-Usage/`: hướng dẫn ghi nhật ký §3 (`README.md`), tracker 6 hạng mục & ứng viên boundary (`07-reflection.md` §3–§4), nhật ký `AI-TV4-001` trong `01`–`05`.
- **Verification & Blockers:**
  - `Passed (executed)`: Backend `main` `d69abd8` chạy local (LocalDB DB riêng `LibraryManagementDb_TV4QA`); runner run `1215123551` (3 lần chạy cùng kết quả): **86 Pass / 12 Fail / 0 Blocked**, 443 requests, 0 lỗi `500`, 0 response lộ stack trace; `ruff check` + `ruff format --check` sạch.
  - **Bug chính cho TV1:** không có `LoanStatusHistory` (BUG-01); 2 request mượn song song vượt `MaxActiveLoans` (BUG-02, 4–5/5 lượt); thanh toán song song thu tiền 2 lần (BUG-03, 4–5/5); pay + waive cùng thành công (BUG-04); gia hạn khi người khác có reservation `READY` (BUG-05).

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
