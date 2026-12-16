# 05 — Human Verification

Lưu bằng chứng kiểm chứng thực tế do các thành viên (**TV1**, **TV2**, **TV3**) thực hiện sau khi sử dụng hoặc chỉnh sửa output từ AI (sử dụng mã định danh duy nhất `AI-TV1-*`, `AI-TV2-*`, `AI-TV3-*`). **Chỉ ghi kết quả đã chạy và quan sát trực tiếp.**

---

## `AI-TV2-001` — Kiểm chứng hạ tầng Repository, Docker SQL Server & CI Foundation (`2026-12-03`, `TV2`)

*(Trước đây ghi `AI-001`)*

- **Trạng thái hiện tại:** `Passed` (xác minh thực tế Phase G hoàn tất `2026-12-03` & GitHub Actions `#47155567411`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra file, link & bảo mật (`find . -maxdepth 3 -not -path './.git*'`, đọc toàn bộ file cấu hình/tài liệu):** Không có project Backend/Frontend giả (`src/`, `*.csproj`, `package.json`), không có secrets bị lộ (`.env.example` chỉ chứa giá trị mẫu `ChangeMe_*`), toàn bộ link trong `README.md` trỏ đúng tới `docs/`, `plans/`, `AI-Usage/`.
  2. **Kiểm tra cú pháp YAML (`python3` `yaml.safe_load`):** `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`, `docker-compose.yml` đều exited `0` (`YAML OK`).
  3. **Kiểm tra `.gitignore` cho `.env` (`cp .env.example .env && git status --short`, `git check-ignore -v .env`):** `.env` không xuất hiện trong `git status --short`; `git check-ignore` khớp `.gitignore:24:.env`.
  4. **Kiểm tra Docker Compose (`docker compose config --quiet`):** Exited `0`.
  5. **Khởi động & Healthcheck SQL Server (`docker compose up -d --wait && docker compose ps`):** Exited `0`; container `ssi02-sqlserver` (`mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`) đạt trạng thái `Healthy` (`Up 5 seconds (healthy)`) trên `0.0.0.0:1433->1433/tcp`.
  6. **Kiểm tra kết nối `sqlcmd` & Persistence sau restart container:**
     - Chạy `docker exec ssi02-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b` tạo DB `SSI02_VerifyDb`, tạo bảng `SmokeTest(Id INT, Note NVARCHAR(50))`, chèn `(1, N'persist-ok')` và truy vấn -> trả về `1  persist-ok` (`(1 rows affected)`).
     - Chạy `docker compose down && docker compose up -d --wait` (không `-v`), truy vấn lại `SSI02_VerifyDb.dbo.SmokeTest` -> container recreated & `Healthy`, trả về `1  persist-ok` (`(1 rows affected)`).
  7. **Dọn dẹp & kiểm tra cuối (`docker compose down -v && rm -f .env`, `git status --short`):** Đã xóa container, network, volume `sqlserver_data` và `.env` tạm thời; `git status --short` chỉ liệt kê đúng các file dự kiến, không rò rỉ `.env` hay secrets.

---

## `AI-TV1-002` — Kiểm chứng Thiết kế Database từ Claude (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-002` TV1)*

- **Trạng thái hiện tại:** `Passed (Schema & Rule Review)` | `Pending (Live SQL Server Migration)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Đọc & đối chiếu trực tiếp tài liệu `Database Design.docx` và `prompt log.docx`:**
     - Xác nhận đủ 17 bảng (`1.1 roles` .. `1.17 payments`), 22 quan hệ (`1`..`22`), Section 3 (Business rules & Reports) và Section 4 (13 Assumptions).
     - Ghi nhận thực tế các điểm không khớp cần sửa trước khi triển khai: thiếu mục `1.18`/`1.19` (`xml_import_logs`, `ai_usage_logs`), cú pháp PostgreSQL (`~`, `::date`, `CURRENT_DATE`), và `GET /penalties/calculate` ở Assumption #4.

---

## `AI-TV1-003` — Kiểm chứng Entities & `LibraryDbContext` (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-003` TV1)*

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Live SQL Server Migration & Schema Update)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra file & ánh xạ model (`Models/*.cs`, `Data/LibraryDbContext.cs`):** Đã kiểm tra trực tiếp 17 entity classes (`Role`, `User`, `Publisher`, `Author`, `Category`, `Book`, `BookAuthor`, `Copy`, `MembershipType`, `Reader`, `Membership`, `Loan`, `Return`, `Renewal`, `Reservation`, `Penalty`, `Payment`), `Models/Enums.cs` và toàn bộ cấu hình Fluent API (`HasIndex(...).HasFilter(...)`, `HasCheckConstraint`, `OnDelete(DeleteBehavior.Restrict)`).
  2. **Biên dịch dự án (`dotnet build` ngày `2026-12-04`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (4 cảnh báo NuGet có sẵn `NU1902` và `NU1903` trên package `System.Security.Cryptography.Pkcs` `10.0.0`, không có cảnh báo C# compiler nào). Output tạo `LibraryManagement -> bin\Debug\net10.0\LibraryManagement.dll` trong `00:00:03.56`.
  3. **Hạng mục chưa chạy (`Pending`):** Chưa có schema 2 bảng `xml_import_logs`, `ai_usage_logs`.

---

## `AI-TV1-004` — Kiểm chứng Thiết kế DTO từ Claude (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-004` TV1)*

- **Trạng thái hiện tại:** `Passed (Design Review)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Đối chiếu đặc tả DTO Sections `0`–`14` với `Database Design.docx`:**
     - Xác nhận tất cả trường nhạy cảm (`password_hash`) và trường server-controlled (`due_date`, `issued_by`, `received_by`, `queue_position`, `penalty.amount`) được loại khỏi request DTO; xác nhận đã sửa endpoint tính phạt sang `POST /penalties/calculate`; ghi nhận Sections 11–12 (XML/AI) bỏ trống chờ TV2.

---

## `AI-TV1-005` — Kiểm chứng DTOs & Custom Validation (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-005` TV1)*

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Runtime HTTP ModelState & Swagger Inspection)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra cấu trúc & quy tắc validation (`DTOs/*.cs`):** Đã đọc và đối chiếu toàn bộ 11 file trong `DTOs/` gồm `ValidationAttributes.cs` (`Isbn13Attribute`, `PasswordComplexityAttribute`, `NotInFutureDateAttribute`, `PastDateAttribute`, `PublicationYearRangeAttribute`), `CommonDtos.cs`, `AuthAndUserDtos.cs`, `CatalogueDtos.cs`, `CopyDtos.cs`, `ReaderAndMembershipDtos.cs`, `LoanDtos.cs`, `ReturnDtos.cs`, `ReservationDtos.cs`, `PenaltyAndPaymentDtos.cs`, `DashboardDtos.cs`.
  2. **Biên dịch dự án (`dotnet build` ngày `2026-12-04`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (cảnh báo NuGet `NU1902`/`NU1903` có sẵn trên `System.Security.Cryptography.Pkcs` `10.0.0`). Thời gian build `00:00:05.43`.
  3. **Hạng mục chưa chạy (`Pending`):** Chưa chạy request HTTP thực tế để kiểm tra JSON serialization và phản hồi `400 Bad Request` (`fieldErrors`) từ runtime ASP.NET Core.

---

## `AI-TV1-006` — Kiểm chứng CRUD & Workflow REST API, JWT Auth & Exception Middleware (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-006` TV1)*

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Live SQL Server & Endpoint Integration Tests)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Cài package JWT (`dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 10.0.0`):** Exited `0`; cập nhật `LibraryManagement.csproj` và restore thành công `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.0` cùng `System.IdentityModel.Tokens.Jwt` `8.0.1`.
  2. **Lần build 1 (`dotnet build`):** Phát hiện lỗi biên dịch thực tế:
     `Program.cs(122,32): error CS1061: 'ActionContext' does not contain a definition for 'Request'...` (`1 Error(s)`, `Build FAILED`).
  3. **Chỉnh sửa & Build lại (`Program.cs:122` -> `context.HttpContext.Request.Path.Value`, sau đó chạy `dotnet build`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (4 cảnh báo NuGet `NU1902`/`NU1903` có sẵn). Thời gian build `00:00:03.67`.
  4. **Trạng thái Git:** Đã commit phần code API lên nhánh `backend` tại commit `9e5d8ad` (`API Backend`).
  5. **Hạng mục chưa chạy (`Pending`):** Chưa khởi động ứng dụng kết nối SQL Server thật để test đăng nhập JWT, tạo dữ liệu qua Swagger/HTTP, giao dịch mượn/gia hạn/trả/phạt, hoặc test các kịch bản biên (overdue, reservation queue, blockThreshold).

---

## `AI-TV1-007` — Kiểm chứng API Đăng ký Tài khoản `POST /auth/register` (`2026-12-05`, `TV1`)

*(Trước đây ghi `AI-007` TV1)*

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Runtime HTTP Test)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra code sau chỉnh sửa:** Đọc trực tiếp `DTOs/AuthAndUserDtos.cs` (`RegisterAccountRequest`), `Services/ReaderService.cs` (`RegisterAccountAsync`), và `Controllers/AuthController.cs` (`[HttpPost("register")]`, `[AllowAnonymous]`), xác nhận không nhận `RoleName` từ request và ép `RoleName.READER` phía server.
  2. **Biên dịch dự án (`dotnet build` ngày `2026-12-05`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (4 cảnh báo NuGet `NU1902`/`NU1903` có sẵn trên `System.Security.Cryptography.Pkcs` `10.0.0`). Thời gian build `00:00:05.25`.
  3. **Hạng mục chưa chạy (`Pending`):** Chưa gọi thử `POST /auth/register` trên runtime server nối SQL Server thật để kiểm tra HTTP `201 Created`, JWT claim `reader_id` và case trùng username/email (`409 Conflict`).

---

## `AI-TV2-002` — Kiểm chứng W3C XSD 1.0 Schema & 3 file XML mẫu (`2026-12-09`, `TV2`)

*(Trước đây ghi `AI-004` TV2)*

- **Trạng thái hiện tại:** `Passed` (xác minh thực tế `2026-12-09`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra W3C XSD 1.0 (`maven:3.9.11-eclipse-temurin-21`, Java `SchemaFactory` `W3C_XML_SCHEMA_NS_URI`):**
     - Biên dịch `schemas/library-catalog.xsd` thành công (`0 Error`).
     - `samples/xml/catalog-valid.xml`: `PASS` (3 đầu sách, nhiều tác giả, nhiều bản sao).
     - `samples/xml/catalog-invalid-business.xml`: `PASS` ở tầng XSD (chứa `COPY-DUP-001` trùng lặp để kiểm chứng rollback ở tầng Business/DB).
     - `samples/xml/catalog-invalid-schema.xml`: `FAIL` đúng như kỳ vọng với `9` lỗi schema (`ISBN=1234`, thiếu `<Authors>`, `Year=1200`, `code="CP"`, `status="Broken"`).
  2. **Kiểm tra 10 ca biên XSD:** `ISBN=1234`, `123456789`, `9780132350884`, `978-0-13-235088-4`, `0-306-40615-X`, `Title` toàn khoảng trắng, `Year` `1449`/`2101`, `CopyCode` ngắn, `Status` sai enum — đạt `10/10` (`100%`).

---

## `AI-TV3-002` — Kiểm chứng chuyển đổi tài liệu & Build Tuần 1 ASP.NET Core MVC (`2026-12-11`, `TV3`)

*(Trước đây ghi `AI-002` TV3)*

- **Trạng thái hiện tại:** `Passed` (Build & kiểm tra nhất quán tài liệu) / `Pending` (Runtime E2E & responsive `390x844`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra nhất quán tài liệu (`rg -n -i "(react|vite|npm|node)" plans/TV3-FRONTEND.md src/Frontend/README.md docs/architecture.md docs/api-contract.md`):** Không còn hướng dẫn cài/chạy React, Vite hay npm trong kế hoạch và đặc tả Frontend.
  2. **Kiểm tra SDK (`dotnet --version`):** Trả về `8.0.133` sau khi cài `dotnet-sdk-8.0`.
  3. **Kiểm tra Release build (`dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore`):** Exited `0` — `Build succeeded. 0 Warning(s), 0 Error(s)`, xuất ra `bin/Release/net8.0/LibraryManagement.Web.dll`.
  4. **Kiểm tra Git (`git status -s` & `git log -n 6 --oneline`):** Toàn bộ 6 bước được commit sạch thành `e2a978e`..`dd41ef9` trên nhánh `feat/tv3-mvc-setup`, `git status` sạch, không commit `.env` hay `bin/`/`obj/`.

---

## `AI-TV2-003` — Kiểm chứng Full-Stack Docker Compose, XML Round-Trip & 7 Chỉ số Báo cáo trên `origin/develop` (`2026-12-12`, `TV2`)

*(Trước đây ghi `AI-005` TV2)*

- **Trạng thái hiện tại:** `Passed` (xác minh thực tế trên Local Docker Stack `origin/develop` baseline `2026-12-12`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Static checks:** `yaml.safe_load` (`ci.yml`, `docker-compose.yml`), `docker compose --env-file .env.example config --quiet`, `bash -n scripts/up.sh`, kiểm tra `.editorconfig` (LF, UTF-8 no BOM) và `.gitignore` -> tất cả đạt.
  2. **Docker Compose 3 services (`docker compose up -d --build --wait` với `FRONTEND_PORT=3001` tạm):** Cả 3 containers (`ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend`) đạt trạng thái `healthy`; EF Core migration `20261205015752_FirstMigration` và `DbSeeder` chạy thành công.
  3. **API, Auth & XML/XSD:** `/health` (`200`), `/swagger/v1/swagger.json` (`200`), 4 demo logins (`200`), forged JWT (`401`), RBAC `reader1` (`403`), `catalog-invalid-schema.xml` (`400` với key `camelCase` + 0 thay đổi DB), `catalog-invalid-business.xml` (`409` rollback + 0 thay đổi DB), `catalog-valid.xml` (`200`, `3` books / `6` copies), `GET /api/xml/catalog/export` (`application/xml; charset=utf-8`, XML declaration `utf-8`, strict XML parse + round-trip XSD PASS).
  4. **Reports & MVC Integration:** Tạo 2 loans, trả 1 loan, kiểm chứng 7 chỉ số (`activeLoans=1`, `overdueLoans=1`, `availableCopies=1`, `activeInventoryCopies=5`, `availabilityRatePercent=20`, `averageLoanDurationDays=4`), 6 dimensions `drill-down`, `popular-titles`, `inactive-items`, `fromDate > toDate` -> `400` trên cả 5 endpoints, export `csv`/`json`/`xml`, và MVC `Account/Login` -> `Home/Index` qua `http://backend:8080/api` thành công.

---

## `AI-TV3-003` — Kiểm chứng Build & Publish Phase 3–7 (`2026-12-14`, `TV3`)

*(Trước đây ghi `AI-003` TV3)*

- **Trạng thái hiện tại:** `Passed` (Build & Release Publish) / `Pending` (Runtime E2E & Deployed URL)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra Build Phase 3–6 (`dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`):** Exited `0` — `0 Warning(s), 0 Error(s)`.
  2. **Kiểm tra Release Publish (`dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release`):** Exited `0` — `0 Warning(s), 0 Error(s)`, gói publish tạo sạch tại `bin/Release/net8.0/publish/`.
  3. **Kiểm tra cấu hình & bảo mật:** `appsettings.Production.json` không chứa `localhost` hay secrets; `Program.cs` cấu hình `ForwardedHeadersOptions` và fail-fast nếu thiếu `ApiSettings:BaseUrl`.

---

## `AI-TV1-008` — Kiểm chứng Lọc CSV, Seed Database & API `GET /books` (`2026-12-15`, `TV1`)

*(Trước đây ghi `AI-008` TV1)*

- **Trạng thái hiện tại:** `Passed (Build, Live SQL Server Seeding & Runtime GET /books API Test)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Lọc & làm sạch `google_books_dataset.csv` bằng script Python:**
     - Kết quả quan sát: `Filtered CSV written: 7300 rows, 10 columns, 8460146 bytes`. Kiểm tra 6 dòng đầu xác nhận đúng 10 cột (`isbn,title,subtitle,publisher,categories,publication_year,language,page_count,description,authors`).
  2. **Biên dịch dự án (`dotnet build` và `dotnet build --no-restore` ngày `2026-12-15`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)` (chỉ còn cảnh báo NuGet có sẵn `NU1902`/`NU1903` trên package `System.Security.Cryptography.Pkcs` `10.0.0`).
  3. **Khởi chạy ứng dụng & kiểm tra DB trên LocalDB `(localdb)\mssqllocaldb` (`LibraryManagementDb`):**
     - Log ứng dụng ghi nhận: `Seeded 7300 books, 1526 publishers, 404 categories, and 8072 authors from 'google_books_dataset.csv'.`
     - Truy vấn trực tiếp `sqlcmd` trả về số bản ghi thực tế: `books = 7300`, `publishers = 1526`, `categories = 404`, `authors = 8072`, `book_authors = 10314`.
  4. **Kiểm tra HTTP API thực tế trên `http://localhost:5204`:**
     - Đăng nhập `POST /auth/login` lấy JWT Bearer token, sau đó gọi `GET /books?page=0&size=5`: trả về JSON `totalItems: 7300`, `totalPages: 1460`, `items` gồm 5 cuốn sách kèm `bookId`, `isbn`, `title`, `authors`, `categoryName`, `publicationYear`.
     - Gọi `GET /books/1614`: trả về chi tiết sách `"Blade Runner" and the Cyberpunk Narrative...` kèm `publisher` (`GRIN Verlag`), `category` (`Literary Criticism`), `authors` (`Mike Gallo`), `publicationYear: 2018`, `language: "en"`, `pageCount: 22`, `description`.

---

## `AI-TV3-004` — Kiểm chứng Kịch bản Kiểm thử Thủ công Runtime (`2026-12-15`, `TV3`)

*(Trước đây ghi `AI-004` TV3)*

- **Trạng thái hiện tại:** `Passed` *(Đã thực thi đầy đủ 6 nhóm kiểm thử trên Docker Compose local bằng Playwright real browser — xem `AI-TV3-005` & `tests/evidence/e2e-verification-report.md`)*
- **Lệnh / Thao tác dự kiến chạy:**
  - Khởi chạy `LibraryManagement.Web` với `ApiSettings__BaseUrl` trỏ tới Backend API và thực thi lần lượt 6 nhóm kiểm thử (`401`, RBAC 4 roles, CRUD & Workflow, XML Import/Export, Dashboard/Drill-down/Export, Responsive `390x844`).

---

## `AI-TV2-004` — Kiểm chứng Tích hợp TV2 trên nền `origin/main` (`feat/tv2-main-integration`, `2026-12-15`, `TV2`)

- **Trạng thái hiện tại:** `Passed` *(Build/Format, `34/34` xUnit, XSD/Compose static checks & Live Full-Stack Docker Compose E2E `2026-12-15`)*
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Backend `.NET 10` (`mcr.microsoft.com/dotnet/sdk:10.0`):**
     - `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release` trên `src/Backend/LibraryManagement/LibraryManagement.slnx` -> `PASSED` (`0 Error(s)`, `0` lỗi format, 2 cảnh báo NuGet có sẵn `NU1902`/`NU1903` trên `System.Security.Cryptography.Pkcs` `10.0.0`).
  2. **Hermetic xUnit Tests (`tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj`, `mcr.microsoft.com/dotnet/sdk:10.0`):**
     - `dotnet format --verify-no-changes`, `dotnet build -c Release`, `dotnet test -c Release --no-build --verbosity normal` -> `Total tests: 34, Passed: 34, Failed: 0, Skipped: 0` (~9.3s).
  3. **Frontend `.NET 8` (`mcr.microsoft.com/dotnet/sdk:8.0`):**
     - `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release` trên `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj` -> `PASSED` (`0 Warning(s), 0 Error(s)`).
  4. **XSD & DevOps Static Checks:**
     - `diff -u schemas/library-catalog.xsd src/Backend/LibraryManagement/Schemas/library-catalog.xsd` -> identical.
     - `bash -n scripts/up.sh`, `docker compose --env-file .env.example config --quiet`, `yaml.safe_load` -> `PASSED`; `JWT_SECRET="" docker compose --env-file .env.example config --quiet` -> exit != 0 (fail-fast `:?`).
  5. **Live Full-Stack Docker Compose E2E (`FRONTEND_PORT=3001`, `SEED_DEMO_DATA=true`, `2026-12-15`):**
     - `docker compose up -d --build --wait` -> `ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend` đều `Healthy`; backend & frontend chạy với non-root `uid=1654(app)`.
     - `__EFMigrationsHistory`: `1` migration (`20261205015752_FirstMigration`), `18` tables. CSV + Demo seed hoàn tất không timeout: `users=7`, `roles=4`, `readers=5`, `membership_types=3`, `memberships=5`, `books=7312` (`7300` CSV + `12` demo), `authors=8081`, `categories=407`, `publishers=1527`, `copies=24` (`AVAILABLE=12`, `ON_LOAN=5`, `ON_HOLD=2`, `DAMAGED=2`, `LOST=2`, `WITHDRAWN=1`), `loans=11` (`ACTIVE=5`, `RETURNED=5`, `LOST=1`), `returns=6`, `renewals=2`, `reservations=7`, `penalties=5`, `payments=2`.
     - **Backend `:8080`:** `/health`, `/api/health`, `/swagger/index.html` (`200`); 4 demo logins (`200`, đủ `token`/`accessToken` & `user.id`/`userId`/`role`/`roleName`/`readerId`); forged/no JWT (`401`), RBAC `READER` `/api/reports/dashboard` (`403`), `LIBRARY_MANAGER` `/api/xml/catalog/import` (`403`), `READER` `/api/xml/catalog/export` (`403`).
     - **Reports (cửa sổ `2026-06-15`..`2026-12-15`):** `activeLoans=5`, `overdueLoans=2`, `availableCopies=12`, `activeInventoryCopies=21`, `availabilityRatePercent=57.14`, `averageLoanDurationDays=17`; `monthlyLendingVolume` (`2026-08=1, 09=1, 10=2, 11=5, 12=2`); `groupedByCategory` (`407` categories, khớp `21` copies/`12` avail/`11` loans); `popular-titles` (`5` rows); `inactive-items` (`5000` cap); 6 `drill-down` (`active=5`, `overdue=2`, `returned=6`, `category=405->9`, `month=2026-11->5`, `book=7308->2`); `fromDate > toDate` -> `400 INVALID_DATE_RANGE` trên cả 5 endpoints; export `csv`/`json`/`xml` (`200`, no BOM).
     - **XML:** `catalog-invalid-schema.xml` (`400 XML_VALIDATION_FAILED`, `camelCase` `errors[]`, 0 thay đổi DB), `catalog-invalid-business.xml` (`409 DUPLICATE_COPY_CODE` rollback, 0 thay đổi DB), `catalog-valid.xml` (`200`, `publicationsProcessed=3`, `booksCreated=1`, `copiesCreated=6`), `GET /api/xml/catalog/export` (`200`, UTF-8 no BOM, `13` publications, `30` copies, `lxml` XSD valid: `True`).
     - **Frontend MVC `:3001`:** `POST /Account/Login` (`librarian`, `manager` -> `302 /`), `GET /XmlCatalog`, `GET /Dashboard` (`409` options category select, KPIs `5`/`2`), `/Dashboard/DrillDown` (cả 6 dimensions `200`), `/Dashboard/Export` (`csv`/`json`/`xml` `200`), `POST /XmlCatalog/Import` (invalid schema / `409` / valid variant) `200`; dọn sạch `docker compose down -v` và `.env` tạm.

---

## `AI-TV1-009`, `AI-TV3-005`, `AI-TV4-001` — Kiểm chứng Hoàn thiện Hệ thống, Concurrency, SQL Reconciliation & Playwright E2E (`2026-12-15`, `TV1`, `TV3`, `TV4`)

- **Trạng thái hiện tại:** `Passed` *(xUnit `45/45`, Live Docker API/RBAC/Concurrency/XML `27/27`, SQL-vs-API Reconciliation `11/11`, Playwright Desktop `1440x900` + Mobile `390x844` E2E)*
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Build & Hermetic xUnit Suite (`mcr.microsoft.com/dotnet/sdk:10.0`):**
     - `dotnet build src/Backend/LibraryManagement/LibraryManagement.csproj -c Release` -> `Build succeeded. 0 Error(s)`.
     - `dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release` -> `Build succeeded. 0 Warning(s), 0 Error(s)`.
     - `dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release --logger "console;verbosity=normal"` -> `Total tests: 45, Passed: 45, Failed: 0, Skipped: 0` (`6.42s`).
  2. **Live Docker Compose Stack (SQL Server 2022 + Backend `.NET 10` + Frontend `.NET 8`):**
     - Cả 3 containers đạt `(healthy)`; áp dụng thành công 2 EF Core migrations (`20261205015752_FirstMigration`, `20261215131832_AddLoanStatusHistory`).
     - Kiểm tra `sqlcmd` seed counts: `books=7312`, `copies=24`, `users=7`, `readers=5`, `memberships=5`, `loans=11`, `loan_status_history=20`, `returns=6`, `penalties=5`, `reservations=7`.
  3. **Live API, RBAC, Concurrency & XML (`27/27 PASS`):**
     - `POST /api/auth/register` (`201`) tự tạo `ACTIVE` `Standard` membership -> mượn (`201`) & trả (`200`) được ngay.
     - 4-role RBAC & ownership: `READER` bị chặn `403` khi truy cập loan/history/renew/penalty của độc giả khác; `LIBRARIAN`/`READER` bị chặn `403` trên Admin `PUT /api/users/{id}/role` & `/status`; Admin tự hạ quyền/tự khóa bị chặn `409`.
     - `LoanStatusHistory`: `Create -> Renew -> Return` ghi `ACTIVE -> RENEWED -> RETURNED` tại `GET /api/loans/{id}/history`.
     - Concurrency trên SQL Server thật: 2 `POST /api/loans` song song cùng bản sao -> `[201, 409]`; 2 `POST /api/penalties/{id}/pay` song song -> `[201, 409]`, `status=PAID`, `balance=0`.
     - XML Catalog: export UTF-8 hợp lệ (`urn:ssi02:library-catalog:v1`), valid import `200`, invalid XSD `400` (`XML_VALIDATION_FAILED`, `0` bản ghi được chèn).
  4. **SQL-vs-API Report Reconciliation (`11/11 MATCH`, `2026-01-01`..`2026-12-31`):**
     - Khớp 100% giữa truy vấn `sqlcmd` và `/api/reports/*`: `activeLoans=5`, `overdueLoans=2`, `availableCopies=7`, `activeInventoryCopies=22`, `availabilityRatePercent=31.82`, `averageLoanDurationDays=6.38`, `periodLendingVolume=21`, `popularTitlesTop1=5`, `drill-down active=5 / overdue=2 / returned=16`.
  5. **Real-Browser Playwright E2E (Desktop `1440x900` & Mobile `390x844`):**
     - Phát hiện footer tràn ngang (`scrollWidth=455`) ở `390x844` -> sửa CSS -> build lại và xác minh `scrollWidth=390 == innerWidth=390` trên `/Dashboard`, `/Books`, `/Loans`, `/Penalties`, `/Users`.
     - Xác minh đăng nhập & menu phân quyền Admin/Librarian/Reader, Books/CatalogMeta/Readers/Loans+StatusHistory/Reservations/Penalties/Users/XmlCatalog/Dashboard, `401` xóa session & redirect `/Account/Login?returnUrl=%2FLoans`; 0 console errors, 0 uncaught page errors, 0 HTTP 5xx.
  6. **Hạng mục chưa chạy (trung thực ghi nhận):** Demo Video recording (`TV4 P7-T2`) chờ quay từ `docs/report/demo-script.md`.

---

## `AI-TV2-005` & `AI-TV4-002` — Kiểm chứng Triển khai Live Azure & Workflow CD (`2026-12-15`, `TV2`, `TV3`, `TV4`)

- **Trạng thái hiện tại:** `Passed` (`37/37` Live Azure API/TLS + `29/29` Playwright E2E trên `https://ssi02-group05.eastasia.cloudapp.azure.com`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **TLS, Health & Swagger (`curl` + `openssl s_client`):**
     - Chứng chỉ Let's Encrypt `CN=ssi02-group05.eastasia.cloudapp.azure.com` hợp lệ (`TLS=0`, HTTP/2 via Caddy -> Kestrel `.NET 10`).
     - `GET /` (`200`, `464.5 ms`), `GET /health` (`200`, `264.7 ms`, `{"status":"Healthy","database":"Connected"}`), `GET /api/health` (`200`, `349.3 ms`), `GET /swagger/index.html` (`200`, `304.4 ms`).
  2. **Live Azure API, RBAC, Ownership & XML Rollback (`37/37 PASS`, non-destructive):**
     - Login & `/api/auth/me` cho cả 4 roles (`admin`, `librarian`, `manager`, `reader`) -> `200 OK`.
     - RBAC: `/api/users` (`admin`/`manager` `200`, `librarian`/`reader` `403`); `/api/reports/dashboard` (`admin`/`manager`/`librarian` `200`, `reader` `403`); cross-reader isolation `403` trên `/api/loans/11`, `/api/loans/11/history`, `/api/penalties/5`.
     - Dữ liệu & Báo cáo: `GET /api/books` (`totalCount=7312`), `GET /api/loans` (`11`), `GET /api/loans/7/history` (`1`), `GET /api/penalties` (`5`), `GET /api/reservations` (`7`), `/api/reports/dashboard` (`activeLoans=5`, `overdueLoans=2`, `availableCopies=12`, `activeInventoryCopies=21`, `availabilityRatePercent=57.14`, `averageLoanDurationDays=17`), `popular-titles` (`5`), `inactive-items` (`5000`), `drill-down?dimension=active` (`5`).
     - XML: `GET /api/xml/catalog/export` (`200`, `5062` bytes valid XML), `POST /api/xml/catalog/import` với `samples/xml/catalog-invalid-schema.xml` (`400 XML_VALIDATION_FAILED`, `booksBefore=7312`, `booksAfter=7312`).
  3. **Playwright Real-Browser E2E (`https://ssi02-group05.eastasia.cloudapp.azure.com`, `29/29 PASS`):**
     - Unauthenticated `/Loans` -> redirect `/Account/Login?returnUrl=%2FLoans`.
     - Desktop `1440x900`: Admin (9 nav links), Librarian (8 links), Reader (5 links); kiểm tra `/Dashboard` (`2` Chart.js canvases), `/Books` (search `?q=Harry`, pagination `?page=2`, `/Books/Details/2400`), `/CatalogMeta`, `/Readers`, `/Loans`, `/Loans/Details/7` (`Status History (1)`), `/Reservations`, `/Penalties`, `/Users`, `/XmlCatalog`.
     - Mobile `390x844`: `scrollWidth=390 == innerWidth=390` (`0px` overflow) trên `/Dashboard`, `/Books`, `/Loans`, `/Penalties`, `/XmlCatalog`; `0` console errors, `0` uncaught page errors, `0` HTTP `5xx`.
     - Thu thập 6 screenshots Azure tại `tests/evidence/screenshots/deployed/` và báo cáo chi tiết tại `tests/evidence/deployed-e2e-report.md`.
  4. **CD Workflow Validation:** `.github/workflows/cd-azure.yml` vượt qua `python3 -c "import yaml; yaml.safe_load(...)"` và không chứa bất kỳ secret/IP/password nào.

---

## `AI-TV4-003` — Thực thi Phase 2 trên Backend thật (`2026-12-15`, `TV4`)

- **Trạng thái:** `Passed (executed)` cho việc chạy test; kết quả hệ thống: `86 Pass / 12 Fail` → chờ TV1 sửa rồi regression.
- **Môi trường:** `main` `d69abd8`; Backend `dotnet run --no-launch-profile` (`http://localhost:5204`, Development) với SQL Server LocalDB `MSSQLLocalDB`, DB riêng `LibraryManagementDb_TV4QA` (migration + seed tự chạy), `Jwt__Secret` sinh ngẫu nhiên cho phiên test (không lưu).
- **Lệnh đã chạy:** `python tests/api-collection/run_api_tests.py --base http://localhost:5204 --db <LocalDB QA> --rounds 5` (3 lần) → `python tests/api-collection/apply_results_to_plan.py tests/evidence/p2/results.json`.
- **Kết quả quan sát thực tế (run chính thức `1215123551`, 443 requests, 40.4s; 2 lần chạy trước `1215122911`, `1215123128` cùng tổng 86/12):**
  - `GET /health` 200 `Connected`; `__EFMigrationsHistory` 1 migration; 17 bảng; **không có bảng `LoanStatusHistory`**.
  - Auth/RBAC/Ownership: 23/24 Pass — `LIBRARY_MANAGER` `GET /api/users` trả `200` (contract: chỉ Administrator).
  - Business rules tuần tự: hạn mức 5 (`BORROW_LIMIT_EXCEEDED`), thẻ hết hạn, chặn phạt ≥ 10.00, phạt trễ 12 ngày = 12.00, chặn gia hạn quá hạn/PENDING, FIFO `READY` + chuyển giao khi hủy, không kẹt `ON_HOLD` — Pass. Gia hạn khi người khác `READY` → `200` (Fail).
  - Concurrency ×5: double-loan cùng copy 5/5 đúng (`201`+`409`, 1 loan mở); double-return 5/5 đúng; **last-slot sai 4/5 lượt (`201`+`201`, 6 loan)**; **double-payment sai 4/5 (2 payments)**; **pay+waive cả hai thành công 4/5** (2 lần chạy trước: 4–5/5).
  - SQL cuối phiên (cộng dồn dữ liệu QA của cả 3 lần chạy): `readers_over_limit=13`, `penalty_multi_payment_full=14`, `on_hold_without_ready=0`, `copy_with_2_active_loans=0`.
  - 0/72 response lỗi chứa stack trace/SQL.
- **Evidence:** `tests/evidence/p2/results.json`, `tests/evidence/p2/api-test-report.md`, `tests/evidence/test-plan.md` §4 (cột Actual/Pass-Fail/Evidence) & §7.

---

## `AI-TV4-004` — Thực thi Phase 3 & 4 (`2026-12-15`, `TV4`)

- **Trạng thái:** `Passed (executed)`; hệ thống: P3 `29 Pass / 6 Fail`, P4 `13 Pass / 1 Fail / 1 Blocked`.
- **Môi trường:** `main` `d69abd8`, Backend `dotnet run` `http://localhost:5204`; DB LocalDB mới: `LibraryManagementDb_TV4QA_P34` (Phase 4, Seed gốc) và `LibraryManagementDb_TV4QA_P3` (Phase 3); `xmllint` (libxml2, conda).
- **Kết quả quan sát thực tế:**
  - **P4 (run `1215124434`):** `activeLoans=5`, `overdueLoans=2`, `availableCopies=12`, `activeInventoryCopies=21`, `availabilityRatePercent=57.14`, `averageLoanDurationDays=17` — khớp SQL; monthly `2026-08..12 = 1,1,2,5,2` khớp; popular top 5 khớp; drill-down `active=5/overdue=2/returned=6`, category `405` = 9, book `7308` = 2 khớp; `fromDate > toDate` → `400 INVALID_DATE_RANGE` ×5; export 3 định dạng `activeLoans=5`; tạo 1 loan: `5→6`, available `13→12`, tháng `2→3`. **Lệch:** `inactive-items` 5000 dòng / SQL 7307.
  - **P3 (run `1215124606`):** `xmllint`: valid & invalid-business validates, invalid-schema exit 3 (lỗi ISBN dòng 4…); import valid `200` (+1 book, +6 copies); invalid-schema `400` (2 lỗi camelCase), invalid-business `409`, re-import `409` — row count 6 bảng không đổi; export `application/xml; charset=utf-8`, `xmllint` validates, tiêu đề tiếng Việt giữ nguyên. Biên: hạn mức 5/12, due hôm nay/hôm qua, thẻ hết hạn hôm nay/hôm qua, độ dài DTO, payment, trần phạt 25.00 — Pass. **Fail:** giữ chỗ quá hạn vẫn khóa bản sao (`409`, reservation vẫn `READY`); XML `Loaned/Reserved` tạo 2 bản sao mồ côi; năm 1200 export thành 1450; API không nhận ISBN-10/có gạch; nợ 9.00 vẫn mượn được.
- **Evidence:** `tests/evidence/p3/` (results.json, api-test-report.md, xmllint-samples.txt, xml-inputs/, export-roundtrip.xml), `tests/evidence/p4/` (results.json, api-test-report.md, report-export.csv/json/xml).

---

## `AI-TV4-005` — Tập dượt E2E local (`2026-12-15`, `TV4`)

- **Trạng thái:** `Passed (executed)`; hệ thống: **9 Pass / 4 Fail / 1 Blocked** (run `1215133721`).
- **Môi trường:** BE `http://localhost:5204` (LocalDB mới `LibraryManagementDb_TV4QA_P5L2`); FE `http://localhost:5113`, `ApiSettings__BaseUrl=http://localhost:5204/api`, `DOTNET_ROLL_FORWARD=Major` (máy chỉ có ASP.NET Core runtime 10.0.14 x64).
- **Kết quả quan sát thực tế:**
  - Đạt: 4 role đăng nhập qua form; menu đúng role; URL trái quyền → `/Account/AccessDenied`; chưa đăng nhập → Login kèm `returnUrl`; trả sách trễ qua FE ghi `returns`; Manager miễn phạt qua FE → `WAIVED`; upload XML: invalid-schema hiện bảng lỗi có dòng 4/6/17, DB không đổi, valid +6 bản sao; drill-down Active 5 dòng = KPI; form độc giả sai trả lại lỗi validation.
  - Lỗi: `/Books`, `/Loans`, `/Reservations`, `/Penalties`, `/CatalogMeta` trả `500` (`JsonException: could not be converted to List<...>`), `/Readers` "No readers found"; tạo loan trên FE không tạo bản ghi (`activeLoans` 5→5); thu phạt trên FE → penalty vẫn `UNPAID`; sau khi khóa tài khoản, request đầu vẫn `200` (trang Books), request thứ 2 mới về Login.
- **Evidence:** `tests/evidence/p5-local/results.json`, `tests/evidence/p5-local/api-test-report.md`.

---

## `AI-TV4-006` — Regression trên `main` `32412fc` (`2026-12-15`, `TV4`)

- **Trạng thái:** `Passed (executed)`; hệ thống: P2 **97 Pass / 3 Fail**, P3 **30 Pass / 6 Fail**, P4 **14 Pass / 1 Fail / 1 Blocked**, P5-local **13 Pass / 0 Fail / 1 Blocked**; xUnit nhóm **45/45**.
- **Môi trường:** git worktree `origin/main` `32412fc`; Backend `dotnet run --no-launch-profile` `http://localhost:5204` (Development, `Jwt__Secret` ngẫu nhiên qua biến môi trường); Frontend `net10.0` `http://localhost:5113`; LocalDB, DB mới cho từng lượt (`LibraryManagementDb_TV4QA_R2_*`, `R3_*`, `R4_P2`).
- **Lệnh đã chạy:** `run_api_tests.py --rounds 5` (3 lượt: 93/5 → thêm case 95/5 → cập nhật expected theo contract 97/3); `run_phase34_tests.py --phase 4` (13/1/1 → thêm case 14/1/1); `--phase 3` (28/7 → viết lại BND-018 29/6 → thêm XXE 30/6); `run_local_e2e.py` (11/2/1 → sửa marker 13/0/1); `dotnet test tests/LibraryManagement.Tests` → `Passed: 45, Failed: 0`.
- **Kết quả quan sát thực tế:**
  - Đã sửa (11): BUG-01 (bảng `loan_status_history`, chain `ACTIVE→RENEWED→RENEWED→RETURNED`), BUG-02/03/04 (5/5 lượt `[201, 409]`, 1 payment), BUG-08 (`201` + `Location`), BUG-16..19 (9/9 màn hình, tạo loan/thu phạt qua FE, `401` về Login ngay); BUG-06/07 đóng theo contract mới.
  - Còn mở: BUG-05 (renew `200` khi có reservation `READY`), BUG-09 (`404` thay vì `400`), BUG-10, BUG-11, BUG-12, BUG-13 (ISBN-10), BUG-14, BUG-15.
  - Case mới: Admin đổi role/status, tự hạ quyền/tự khóa `409` (Pass); register mượn ngay `201` (Pass); XXE `400 XML_VALIDATION_FAILED`, không lộ file, DB không đổi (Pass); CSV export thêm `'` trước `=`/`+`/`-`/`@` (Pass).
- **Evidence:** `tests/evidence/p2|p3|p4|p5-local/results.json` + `api-test-report.md`; kết quả trước regression trong commit `f51026a`.

---

## `AI-TV3-006` — Kiểm chứng Giao diện Warm Academic Library & `LibraryManagement.Web` (`2026-12-16`, `TV3`)

- **Trạng thái hiện tại:** `Passed` *(Visual Browser Preview, `dotnet format --verify-no-changes` & `dotnet build -c Release` trên `feat/tv3-ui-redesign` / PR #12)*
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Visual Browser Preview:** Mở trực tiếp 4 file preview HTML (`preview-warm-academic.html`, `preview-books.html`, `preview-loans.html`, `preview-login.html`) trên trình duyệt, kiểm tra chuyển trang qua lại, hiệu ứng nút nổi 3D, `pointerdown` trên menu, trạng thái nút Home khi ấn giữ, độ tương phản badge và error box đỏ.
  2. **Áp dụng vào `LibraryManagement.Web` & sửa review PR #12 (`feat/tv3-ui-redesign`):** Cập nhật theme vào `wwwroot/css/site.css`, `_Layout.cshtml`, `Home/Index.cshtml`, `Account/Login.cshtml`, `Dashboard/Index.cshtml`, `Readers/Index.cshtml` và bổ sung `Account/Profile.cshtml`; chuẩn hóa `displayRole` qua `AuthService.NormalizeRole(...)` trong `Profile.cshtml` và truy vấn `.navbar-warm .nav-link.active, .navbar-warm .navbar-brand.active` trong handler `pointerdown` của `_Layout.cshtml`.
  3. **Kiểm tra format (`docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet format src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --verify-no-changes`):** Exited `0` (sạch, không có lỗi format).
  4. **Kiểm tra Release build (`docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release`):** Exited `0` — `Build succeeded. 0 Warning(s), 0 Error(s)`, xuất `LibraryManagement.Web -> /src/src/Frontend/LibraryManagement.Web/bin/Release/net10.0/LibraryManagement.Web.dll`.
