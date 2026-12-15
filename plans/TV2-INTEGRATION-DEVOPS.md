# Implementation Plan — TV2: Integration, Data & DevOps

- **Owner:** TV2 (Integration, Data & DevOps)
- **Objective:** Thiết lập hạ tầng repository, Docker/SQL Server, CI/CD, xây dựng giải pháp XML/XSD (import/export an toàn transaction), xây dựng các API tổng hợp dữ liệu (Aggregation & Reporting APIs + Export), hỗ trợ tích hợp FE–BE và triển khai Backend + Database lên môi trường thật.
- **Dependencies:** TV1 tạo `Models/`, `LibraryDbContext`, Backend solution (`src/Backend/LibraryManagement/LibraryManagement.slnx`, `.NET 10`) và `src/Backend/LibraryManagement/LibraryManagement.csproj` (cho bước kích hoạt full-stack Compose/CI ở Phase 2–3 và cho XML/Report Services ở Phase 5–6); TV3 tạo `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj` (`.NET 8`, cho bước kích hoạt Frontend Compose/CI và CORS).
- **Current status:** `IN PROGRESS` *(Phases 1–7 `DONE` & verified: CI xanh trên `main`, full-stack Docker Compose 3 services healthy, XML/XSD + 7 KPIs + 11/11 SQL-vs-API reconciliation + 45/45 xUnit + 27/27 Live API + Playwright E2E; Phases 8–9 `TODO` — `BLOCKED` chờ cloud hosting target/credentials)*
- **Danh sách Phase:**
  - Phase 1: Repository & Development Environment
  - Phase 2: Docker & SQL Server
  - Phase 3: CI/CD Foundation
  - Phase 4: XML Data Contract & XSD
  - Phase 5: XML Import/Export Integration
  - Phase 6: Data Aggregation & Reporting APIs
  - Phase 7: Backend–Frontend Integration
  - Phase 8: Backend & Database Deployment
  - Phase 9: Integration Verification
- **Expected deliverables:**
  - Repo structure, `docs/`, `plans/`, `README.md`, `CHANGELOG.md`, `AGENTS.md`, `AI-Usage/`
  - `docker-compose.yml` (3 services chạy mặc định, non-root `USER app`, `JWT_SECRET:?`, `SEED_DEMO_DATA`), `.env.example`, `.gitignore`, `.dockerignore`, `docker/backend.Dockerfile`, `docker/frontend.Dockerfile`, `scripts/up.sh`
  - `.github/workflows/ci.yml` (`code-quality`, `infrastructure-check`, `sqlserver-smoke-test`, `backend-ci` `.NET 10`+xUnit+Docker, `frontend-ci` `.NET 8`+Docker) và `cd-backend.yml.template`, `cd-frontend.yml.template`
  - `library-catalog.xsd` + 1 XML hợp lệ + 2 XML không hợp lệ + XML Import/Export APIs
  - Reporting/Dashboard/Drill-down/Export APIs + `tests/LibraryManagement.Tests/` (`45` hermetic xUnit tests)
  - Deployed Backend URL & Database hoạt động ổn định

---

## Phase 1 – Repository & Development Environment

1. **Mục tiêu:** Thiết lập cấu trúc repository, tài liệu kỹ thuật chung (`docs/`), lộ trình & kế hoạch 4 thành viên (`plans/`), các file quản lý (`README.md`, `CHANGELOG.md`, `AGENTS.md`) và khung `AI-Usage/`.
2. **Điều kiện tiên quyết:** Repository GitHub đã được tạo và clone về local.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P1-T1: Clone repository và kiểm tra remote/branch.
   - [x] TV2-P1-T2: Tạo bộ tài liệu kỹ thuật `docs/` (`requirements.md`, `architecture.md`, `api-contract.md`, `integration.md`, `deployment.md`).
   - [x] TV2-P1-T3: Tạo `plans/MASTER-ROADMAP.md` và 4 Plan cho TV1–TV4.
   - [x] TV2-P1-T4: Tạo `.gitignore`, `.dockerignore`, `.env.example`, `README.md`, `CHANGELOG.md`, `AGENTS.md`.
   - [x] TV2-P1-T5: Khởi tạo thư mục `AI-Usage/` theo đúng mẫu giảng viên.
4. **Files cần tạo hoặc chỉnh sửa:** Toàn bộ `docs/*.md`, `plans/*.md`, `AI-Usage/*.md`, `README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`.
5. **Các bước thực hiện:** Tạo tài liệu, rà soát tính nhất quán giữa requirements, API contract, tích hợp và kế hoạch từng thành viên.
6. **Output:** Repository có đầy đủ cấu trúc chuẩn để 4 thành viên bắt đầu song song.
7. **Acceptance criteria:**
   - [x] Toàn bộ link tài liệu hợp lệ, không tạo project Backend/Frontend giả.
   - [x] `.env` được ignore bởi Git.
8. **Cách kiểm thử:** Kiểm tra danh sách file và chạy `git status`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 2 – Docker, SQL Server & Full-Stack Compose Prep

1. **Mục tiêu:** Cung cấp môi trường Microsoft SQL Server 2022 chạy riêng cho local dev qua Docker Compose, đồng thời chuẩn bị sẵn cấu hình 3 services (`sqlserver`, `backend`, `frontend` ASP.NET Core MVC) để chạy toàn bộ hệ thống bằng một lệnh `docker compose up -d --build` ngay khi có code từ TV1 và TV3.
2. **Điều kiện tiên quyết:** Docker và Docker Compose đã cài đặt trên máy; hoàn thành TV2 Phase 1.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P2-T1: Tạo `docker-compose.yml` với image chính thức `mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`.
   - [x] TV2-P2-T2: Cấu hình persistent volume `sqlserver_data:/var/opt/mssql`.
   - [x] TV2-P2-T3: Cấu hình environment variables đọc từ `.env` (không hardcode mật khẩu).
   - [x] TV2-P2-T4: Cấu hình health check bằng `/opt/mssql-tools18/bin/sqlcmd`.
   - [x] TV2-P2-T5: Tạo `docker/backend.Dockerfile.template` (đã cài `curl` cho `/health`) và hướng dẫn kết nối trong `docs/deployment.md` & `README.md`.
   - [x] TV2-P2-T6: Kiểm thử thực tế khởi động, kết nối SQL Server và tính bền vững dữ liệu (persistence) sau khi restart container.
   - [x] TV2-P2-T7: Chuẩn bị `docker/frontend.Dockerfile.template` (ASP.NET Core MVC `.NET 8`), cấu hình 3 services trong `docker-compose.yml` (dùng `profiles` chưa kích hoạt mặc định để không phá luồng local DB) và script `./scripts/up.sh`.
   - [x] TV2-P2-T8: Hoàn thiện `docker/backend.Dockerfile` (`.NET 10`, non-root `USER app`) khớp `src/Backend/LibraryManagement/LibraryManagement.csproj` và kiểm chứng `backend` container healthy.
   - [x] TV2-P2-T9: Hoàn thiện `docker/frontend.Dockerfile` (`.NET 8`, non-root `USER app`) khớp `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj` và kiểm chứng `frontend` container gọi được `http://backend:8080/api`.
   - [x] TV2-P2-T10: Bỏ `profiles:` trong `docker-compose.yml`, bắt buộc `JWT_SECRET:?`, và kiểm chứng toàn bộ 3 services (`sqlserver`, `backend`, `frontend`) chạy `Healthy` qua `docker compose up -d --build --wait`.
4. **Files cần tạo hoặc chỉnh sửa:** `docker-compose.yml`, `docker/backend.Dockerfile`, `docker/frontend.Dockerfile`, `scripts/up.sh`, `.env.example`, `.dockerignore`.
5. **Các bước thực hiện:** Chuyển đổi từ `.template` sang `docker/backend.Dockerfile` & `docker/frontend.Dockerfile` chạy non-root `USER app`, bỏ `profiles:`, bắt buộc `JWT_SECRET:?`, và kiểm chứng full-stack 3 container healthy.
6. **Output:** Hệ thống 3 containers (`ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend`) khởi chạy bằng một lệnh `docker compose up -d --build --wait`.
7. **Acceptance criteria:**
   - [x] `docker compose --env-file .env.example config --quiet` không lỗi và `JWT_SECRET=""` fail-fast (`exit != 0`).
   - [x] `scripts/up.sh` pass `bash -n`.
   - [x] Container `ssi02-sqlserver` đạt trạng thái `healthy` và dữ liệu giữ nguyên sau restart.
   - [x] Không commit mật khẩu hay file `.env`, không tạo BE/FE giả.
   - [x] Toàn bộ 3 containers (`ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend`) lên `Healthy` qua `docker compose up -d --build --wait` (`uid=1654(app)`).
8. **Cách kiểm thử:** Đã chạy `docker compose up -d --build --wait` (`FRONTEND_PORT=3001`), kiểm tra `/health`, `/api/health` và Frontend MVC gọi `http://backend:8080/api`.
9. **Dependencies hoặc blockers:** Đã hoàn tất sau khi `main` có `src/Backend/LibraryManagement/` và `src/Frontend/LibraryManagement.Web/`.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 3 – CI/CD Foundation

1. **Mục tiêu:** Thiết lập GitHub Actions CI cho hạ tầng và kiểm tra chất lượng code ngay hiện tại, đồng thời chuẩn bị sẵn `backend-ci`, `frontend-ci` (tự kích hoạt khi có code) và CD templates.
2. **Điều kiện tiên quyết:** TV2 Phase 2 phần hạ tầng `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P3-T1: Tạo `.github/workflows/ci.yml` kiểm tra cấu trúc repo, `.env` không bị commit, `docker compose config`, `code-quality` (`.editorconfig`, `ruff.toml`, YAML) và SQL Server smoke test trên runner.
   - [x] TV2-P3-T2: Cài đặt job `backend-ci` và `frontend-ci` tự động nhận diện code thật trong `ci.yml`, kèm kiểm tra XML/XSD có điều kiện khi `schemas/` + `samples/xml/` tồn tại.
   - [x] TV2-P3-T3: Tạo `.github/workflows/cd-backend.yml.template` và `.github/workflows/cd-frontend.yml.template`.
   - [x] TV2-P3-T4: Xác nhận `backend-ci` (`.NET 10`, `.slnx`, xUnit tests, Docker build) và `frontend-ci` (`.NET 8`, Docker build) chạy xanh thực tế trên GitHub Actions trên `main` (`d69abd8`, PR #7) và xác minh local `45/45` xUnit tests trên `feat/complete-ssi02`.
4. **Files cần tạo hoặc chỉnh sửa:** `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`, `.github/workflows/cd-frontend.yml.template`, `.editorconfig`, `ruff.toml`.
5. **Các bước thực hiện:** Cập nhật `ci.yml` hỗ trợ `LibraryManagement.slnx`, `.NET 8.0.x` + `10.0.x`, kiểm tra byte-identity XSD + `xmllint`, `JWT_SECRET=""` fail-fast, bắt buộc chạy `tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj` và build cả 2 Dockerfiles.
6. **Output:** Pipeline CI đầy đủ sẵn sàng chạy thực tế trên GitHub Actions; các lệnh build/format/test/compose đã xác minh local trong Docker SDK.
7. **Acceptance criteria:**
   - [x] `ci.yml` pass YAML validation và các lệnh thành phần đã pass local (`dotnet format`, `dotnet build`, `34/34` `dotnet test`, XSD parity).
   - [x] `TV2-P3-T4`: GitHub Actions CI trên `main` (`d69abd8`) & PR #7 hoàn tất xanh `backend-ci` và `frontend-ci` (`✓`); nhánh `feat/complete-ssi02` pass `45/45` xUnit tests & Release build.
8. **Cách kiểm thử:** Kiểm tra `yaml.safe_load`, chạy local trong Docker SDK và xác nhận run GitHub Actions xanh trên `main`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 4 – XML Data Contract & XSD

1. **Mục tiêu:** Thiết kế chuẩn `library-catalog.xsd` kiểm tra ISBN, title, authors, category, year, copy code và status; tạo 1 XML hợp lệ và 2 XML không hợp lệ theo yêu cầu SSI-02 *(lưu ý theo Mục II đề bài: XSLT không bắt buộc, giữ đúng phạm vi đơn giản)*.
2. **Điều kiện tiên quyết:** Thống nhất định dạng danh mục từ `docs/integration.md` (có thể làm song song ngay sau Phase 3).
3. **Checklist nhiệm vụ:**
   - [x] TV2-P4-T1: Viết file `schemas/library-catalog.xsd` (và copy vào `src/Backend/LibraryManagement.Api/Schemas/` khi có Backend), áp dụng pattern `ISBN` chuẩn độ dài ISBN-10/13 (`minLength = 10`, `maxLength = 17`, `97[89]([\- ]?[0-9]){10}|([0-9][\- ]?){9}[0-9Xx]`) khớp `docs/integration.md`.
   - [x] TV2-P4-T2: Tạo `samples/xml/catalog-valid.xml` (1 XML hợp lệ).
   - [x] TV2-P4-T3: Tạo `samples/xml/catalog-invalid-schema.xml` (sai cấu trúc/kiểu dữ liệu XSD, bao gồm cả `ISBN` sai độ dài như `1234`, thiếu `<Authors>`, `Year` ngoài khoảng, `status="Broken"`).
   - [x] TV2-P4-T4: Tạo `samples/xml/catalog-invalid-business.xml` (đạt XSD nhưng trùng `CopyCode` hoặc vi phạm nghiệp vụ để test rollback).
4. **Files cần tạo hoặc chỉnh sửa:** `schemas/library-catalog.xsd`, `samples/xml/*.xml`.
5. **Các bước thực hiện:** Định nghĩa XSD complexType/simpleType/enum, tạo 3 mẫu XML và kiểm thử bằng validator (`xmllint` hoặc Python `xmlschema`/C# `XmlSchemaSet`/JDK Xerces XSD 1.0).
6. **Output:** Bộ XSD và 3 file XML mẫu hoàn chỉnh.
7. **Acceptance criteria:**
   - [x] `catalog-valid.xml` pass XSD; các ISBN-13 (`978-0132350884`, `978-0-13-235088-4`) và ISBN-10 (`0-306-40615-X`) hợp lệ.
   - [x] `catalog-invalid-schema.xml` fail XSD với thông báo lỗi rõ ràng; các chuỗi `ISBN` quá ngắn/sai độ dài như `1234` hay `123456789` **bắt buộc fail XSD**.
8. **Cách kiểm thử:** Chạy validator kiểm tra cả 3 file XML với `library-catalog.xsd`.
9. **Dependencies hoặc blockers:** Không có *(lưu ý nhỏ: khi có `src/Backend/LibraryManagement.Api/` từ TV1 sẽ copy thêm `library-catalog.xsd` vào `Schemas/` ở đầu Phase 5)*.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 5 – XML Import/Export Integration

1. **Mục tiêu:** Xây dựng `XmlCatalogService` và `XmlCatalogController` tái sử dụng trực tiếp `LibraryDbContext` và Entities của TV1 để import/export XML an toàn tuyệt đối (zero partial update).
2. **Điều kiện tiên quyết:** TV1 Phase 2 (`Models/` và `LibraryDbContext`) `DONE`; TV2 Phase 4 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P5-T1: Cài đặt XSD validation bằng `XmlSchemaSet` + `XmlReader` (`DtdProcessing.Prohibit`, `XmlResolver = null`) trả về `400 Bad Request` kèm mảng `errors[]` dùng key **`camelCase`** (`line`, `column`, `severity`, `message`) khớp UI của TV3.
   - [x] TV2-P5-T2: Cài đặt `ImportCatalogAsync` chạy trong `BeginTransactionAsync(IsolationLevel.Serializable)`, map XML vào `Book`, `Author`, `Publisher`, `Category`, `Copy`, rollback hoàn toàn (`409 Conflict`) nếu trùng `CopyCode`.
   - [x] TV2-P5-T3: Cài đặt `ExportCatalogAsync` xuất danh mục từ `LibraryDbContext` (lọc `Copies.Any() && BookAuthors.Any()`) ra XML chuẩn `library-catalog.xsd` bằng `MemoryStream`/`XmlWriter` (`new UTF8Encoding(false)` không BOM), trả `Content-Type: application/xml; charset=utf-8`.
   - [x] TV2-P5-T4: Expose `POST /api/xml/catalog/import` (`ADMINISTRATOR,LIBRARIAN`) và `GET /api/xml/catalog/export` (`ADMINISTRATOR,LIBRARIAN,LIBRARY_MANAGER`).
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement/Services/XmlCatalogService.cs`
   - `src/Backend/LibraryManagement/Controllers/XmlCatalogController.cs`
   - `src/Backend/LibraryManagement/DTOs/XmlDtos.cs`
   - `src/Backend/LibraryManagement/Schemas/library-catalog.xsd`
5. **Các bước thực hiện:** Đồng bộ `CopyCodeType` `[A-Za-z0-9\-]{4,30}` & `Publication minOccurs="0"`, đọc XSD từ `Schemas/`, validate trước transaction, upsert/insert trong transaction, viết endpoint upload/download UTF-8.
6. **Output:** XML Import/Export API hoàn chỉnh và đã kiểm chứng unit + live Docker E2E.
7. **Acceptance criteria:**
   - [x] File `catalog-valid.xml` import thành công (`200 OK`, `publicationsProcessed=3`, `booksCreated=1`, `copiesCreated=6`).
   - [x] File `catalog-invalid-schema.xml` bị từ chối ở bước XSD trước khi mở transaction (`400`), DB không đổi, và JSON lỗi trả key `camelCase` (`line`, `column`, `severity`, `message`).
   - [x] File `catalog-invalid-business.xml` rollback sạch sẽ (`409 DUPLICATE_COPY_CODE`), DB không có dữ liệu nửa vời.
   - [x] **Round-trip test:** Raw bytes tải trực tiếp từ `GET /api/xml/catalog/export` mang XML declaration `encoding="utf-8"` (no BOM), `13` publications, `30` copies, parse chặt (`lxml`) và validate lại với `schemas/library-catalog.xsd` PASS 100%.
8. **Cách kiểm thử:** Đã chạy unit test (`tests/LibraryManagement.Tests/`) và Live Docker Compose E2E (`2026-12-15`).
9. **Dependencies hoặc blockers:** Không có (đã tích hợp lên `LibraryDbContext` của TV1 trên `main`).
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 6 – Data Aggregation & Reporting APIs

1. **Mục tiêu:** Cài đặt `ReportService` và `ReportsController` cung cấp đầy đủ 7 chỉ số SSI-02, lọc ngày & dimension, drill-down và export (CSV/JSON/XML).
2. **Điều kiện tiên quyết:** TV1 Phase 2 (`LibraryDbContext`) và Phase 5–6 (lưu thông `Loan`/`Return`) `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P6-T1: Cài đặt `GET /api/reports/dashboard` (KPIs: `activeLoans`, `overdueLoans`, `availableCopies`, `activeInventoryCopies`, `availabilityRatePercent`, `averageLoanDurationDays`; `monthlyLendingVolume`; `groupedByCategory`) kèm **validate `fromDate > toDate` trả `400 Bad Request`** trên mọi endpoint `/api/reports/*`.
   - [x] TV2-P6-T2: Cài đặt `GET /api/reports/popular-titles` và `GET /api/reports/inactive-items`.
   - [x] TV2-P6-T3: Cài đặt `GET /api/reports/drill-down` trả flat `ReportDrillDownLoanDto[]` khớp `LoanDto` của TV3 trên cả 6 dimensions (`active`, `overdue`, `returned`, `category`, `month` giao `[fromDate, toDate]`, `book`).
   - [x] TV2-P6-T4: Cài đặt `GET /api/reports/export` hỗ trợ `csv`, `json`, `xml` (UTF-8 no-BOM, chống CSV formula injection CWE-1236, `MaxReportRows = 5000`).
   - [x] TV2-P6-T5: Cập nhật bảng đối chiếu số liệu thực tế Seed Data + `/api/reports/*` trong `docs/integration.md` Section 4.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement/Services/ReportService.cs`
   - `src/Backend/LibraryManagement/Controllers/ReportsController.cs`
   - `src/Backend/LibraryManagement/DTOs/ReportDtos.cs`
   - `docs/integration.md` (Section 4)
5. **Các bước thực hiện:** Viết truy vấn EF Core / LINQ khớp công thức trong `docs/integration.md` trên `LoanStatus`/`CopyStatus` của `main`, validate `fromDate <= toDate`, đối chiếu số liệu Seed thực tế.
6. **Output:** Bộ API tổng hợp và xuất báo cáo đầy đủ, đã kiểm chứng xUnit & Live Docker E2E.
7. **Acceptance criteria:**
   - [x] Các số liệu khớp 100% với dữ liệu Seed (`activeLoans=5`, `overdueLoans=2`, `availableCopies=12`, `activeInventoryCopies=21`, `availabilityRatePercent=57.14`, `averageLoanDurationDays=17`).
   - [x] Gửi `fromDate > toDate` tới `/api/reports/*` trả `400 Bad Request` (`INVALID_DATE_RANGE`) trên cả 5 endpoints.
   - [x] Tổng số dòng trả về từ `drill-down` (`active=5`, `overdue=2`, `returned=6`, `category=405->9`, `month=2026-11->5`, `book=7308->2`) khớp 100%.
   - [x] File export CSV/JSON/XML tải được không BOM, trung hòa CWE-1236.
8. **Cách kiểm thử:** Đã kiểm chứng qua `tests/LibraryManagement.Tests/` (`34/34` pass) và Live Docker Compose E2E (`2026-12-15`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 7 – Backend–Frontend Integration

1. **Mục tiêu:** Phối hợp TV3 đảm bảo Frontend ASP.NET Core MVC gọi trơn tru toàn bộ API (Auth, CRUD, Lending, XML Import/Export, Dashboard & Export), kiểm chứng chạy full-stack qua Docker Compose (`http://backend:8080/api`) và sửa lỗi CORS/validation nếu có.
2. **Điều kiện tiên quyết:** TV1 hoàn thành APIs; TV2 Phase 5–6 `DONE`; TV3 sẵn sàng các Views & Controllers ASP.NET Core MVC.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P7-T1: Chuẩn hóa CORS policy (`DefaultCors`), `/api` prefix (`ApiRoutePrefixConvention`), `/health` & `/api/health`, `JwtTokenService.ResolveSecret`, `OnTokenValidated`, và alias `LoginResponse`/`UserResponse`/`CategoryResponse.Id`.
   - [x] TV2-P7-T2: Kích hoạt full-stack `docker compose up -d --build --wait` (Backend `.NET 10` + Frontend MVC `.NET 8` gọi `http://backend:8080/api`) và kiểm chứng E2E cho `/Account/Login`, `/XmlCatalog` (Import/Export), và `/Dashboard` (KPIs, Drill-down, Export).
   - [x] TV2-P7-T3: Khớp payload JSON giữa Frontend và Backend cho XML upload và Dashboard charts/drill-down (`DashboardController.LoadCategoriesAsync` + `ReportDrillDownLoanDto`); ghi nhận trung thực các chênh lệch contract liên nhóm TV1 BE <-> TV3 FE ngoài phạm vi TV2 vào `docs/api-contract.md` mục 5.1.
4. **Files cần tạo hoặc chỉnh sửa:** `src/Backend/LibraryManagement/Program.cs`, `Services/JwtTokenService.cs`, `DTOs/AuthAndUserDtos.cs`, `DTOs/CatalogueDtos.cs`, `Controllers/AuthController.cs`, `Services/MappingHelpers.cs`, `Data/DbSeeder.cs`, `src/Frontend/LibraryManagement.Web/Program.cs`, `Controllers/DashboardController.cs`, `docs/api-contract.md`.
5. **Các bước thực hiện:** Chạy full stack Docker Compose (`FRONTEND_PORT=3001`) và kiểm tra request giữa Frontend MVC -> Backend API.
6. **Output:** Luồng TV2 BE–FE (`/Account/Login`, `/XmlCatalog`, `/Dashboard`) hoạt động thông suốt qua Docker Compose; chênh lệch contract lõi TV1–TV3 được ghi nhận rõ ràng.
7. **Acceptance criteria:**
   - [x] Không có lỗi CORS hoặc mismatch JSON contract trên `/Account/Login`, `/XmlCatalog`, `/Dashboard`.
   - [x] Đồng bộ toàn bộ 6 chênh lệch contract lõi giữa TV1 Backend và TV3 Frontend (`docs/api-contract.md` mục 5.1 `RESOLVED`) và kiểm chứng 100% qua Live Docker Compose + 27/27 Live API + Playwright Desktop (`1440x900`) & Mobile (`390x844`) E2E.
8. **Cách kiểm thử:** Đã kiểm chứng full-stack Docker Compose (`sqlserver`, `backend`, `frontend` đều `Healthy`), 27/27 Live API, 11/11 SQL-vs-API reconciliation và Playwright real-browser E2E (0 console error, 0 HTTP 5xx).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 8 – Backend & Database Deployment

1. **Mục tiêu:** Triển khai ASP.NET Core Web API và SQL Server lên môi trường public (không chỉ localhost), chạy migration và seed data, cập nhật Dockerfile/CD nếu cần.
2. **Điều kiện tiên quyết:** Cả nhóm chốt nền tảng hosting; TV1 Phase 7 và TV2 Phase 7 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P8-T1: Hoàn thiện `docker/backend.Dockerfile` (`.NET 10`, non-root `USER app`, copy `Schemas/library-catalog.xsd`).
   - [x] TV2-P8-T2: Thiết lập SQL Server 2022 và Backend service trên Azure VM (Caddy HTTPS + Docker Compose) kèm `.env` Production riêng ngoài `.env.example` (tuyệt đối không commit secrets).
   - [x] TV2-P8-T3: Chạy EF Core Migrations (`FirstMigration`, `AddLoanStatusHistory`) & Seed Data (`7,312` books) lên SQL Server Azure và kết nối Frontend với Backend qua Docker internal network (`ApiSettings__BaseUrl=http://backend:8080/api`) cùng public HTTPS Caddy (`https://ssi02-group05.eastasia.cloudapp.azure.com`).
   - [x] TV2-P8-T4: Thêm workflow CD Azure `.github/workflows/cd-azure.yml` (Pre-deploy `.NET 10` build+test gate -> SSH + `docker compose pull/up -d --build --wait` khi có `AZURE_SSH_*` secrets -> post-deploy `/health` check).
   - [x] TV2-P8-T5: Ghi nhận đầy đủ nhật ký sử dụng AI của TV2 vào `AI-Usage/` cho các hạng mục bắt buộc của SSI-02 (`reports`, `deployment`).
4. **Files cần tạo hoặc chỉnh sửa:** `docker/backend.Dockerfile`, `.github/workflows/cd-azure.yml`, `docs/deployment.md`.
5. **Các bước thực hiện:** Build image, cấu hình `.env` trên Azure VM, deploy qua Docker Compose + Caddy HTTPS, chạy migration và kiểm tra `/health`, `/swagger`.
6. **Output:** Deployed Backend API (`https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html`, `/api/*`, `/health`) hoạt động public qua HTTPS.
7. **Acceptance criteria:**
   - [x] `/health` (`200 OK`, `Healthy`) và `/swagger/index.html` (`200 OK`) truy cập được từ Internet.
   - [x] Production dùng `JWT_SECRET` & `MSSQL_SA_PASSWORD` riêng (không commit secret), DB có `__EFMigrationsHistory` (`2` migrations).
   - [x] 4 demo accounts (`admin`, `librarian`, `manager`, `reader`) đăng nhập được trên Azure (`37/37` API/TLS PASS).
8. **Cách kiểm thử:** Gọi API deployed từ HTTPS/curl/Python verification script và xác nhận Frontend MVC hoạt động không lỗi CORS/5xx.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE` *(Deployed & Verified trên Azure `2026-12-15`)*

---

## Phase 9 – Integration Verification

1. **Mục tiêu:** Kiểm chứng cuối cùng toàn bộ phần tích hợp trên môi trường thật: End-to-End flow (Frontend action -> Deployed API -> DB update -> Dashboard refresh -> XML/XSD validation) và bàn giao cho TV4 nghiệm thu.
2. **Điều kiện tiên quyết:** TV2 Phase 8 và TV3 Phase 7 (Deploy Frontend) `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P9-T1: Thực hiện smoke test sau deploy theo checklist trong `docs/deployment.md` (`/`, `/health`, `/api/health`, `/swagger/index.html` đều `200 OK`, TLS hợp lệ).
   - [x] TV2-P9-T2: Phối hợp TV4 chạy E2E trên Azure (`https://ssi02-group05.eastasia.cloudapp.azure.com`): 4-role auth/RBAC, cross-reader isolation `403`, `LoanStatusHistory`, Dashboard KPIs/charts/drill-down, XML export & invalid XSD import `400` rollback (`37/37` API + `29/29` Playwright PASS).
   - [x] TV2-P9-T3: Ghi nhận đầy đủ bằng chứng vào `tests/evidence/deployed-e2e-report.md`, `AI-Usage/` và `CHANGELOG.md`.
4. **Files cần tạo hoặc chỉnh sửa:** `CHANGELOG.md`, `AI-Usage/05-human-verification.md`, `tests/evidence/deployed-e2e-report.md`.
5. **Các bước thực hiện:** Thực hiện end-to-end test trên bản Azure deploy, lưu kết quả và 6 screenshots thực tế.
6. **Output:** Xác nhận hệ thống Azure sẵn sàng cho TV4 quay video demo và bảo vệ.
7. **Acceptance criteria:**
   - [x] Tất cả kiểm tra sau deployment đều pass (`37/37` Live API/TLS + `29/29` Playwright E2E).
8. **Cách kiểm thử:** Chạy trực tiếp trên `https://ssi02-group05.eastasia.cloudapp.azure.com`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE` *(Verified trên Azure `2026-12-15` — xem `tests/evidence/deployed-e2e-report.md`)*

---

## Overall Completion Checklist (TV2)

- [x] Phase 1 – Repository & Development Environment (`DONE`)
- [x] Phase 2 – Docker, SQL Server & Full-Stack Compose (`DONE` — 3 services mặc định, non-root `USER app`, verified `Healthy`)
- [x] Phase 3 – CI/CD Foundation (`DONE` — GitHub Actions CI xanh trên `main` `d69abd8` & PR #7; `.github/workflows/cd-azure.yml` đã thêm & validate YAML)
- [x] Phase 4 – XML Data Contract & XSD (`DONE` — `schemas/library-catalog.xsd` đồng bộ `Schemas/library-catalog.xsd` + 3 mẫu XML)
- [x] Phase 5 – XML Import/Export Integration (`DONE` — `XmlCatalogController`/`Service`, rollback `409`, export UTF-8 no-BOM round-trip XSD)
- [x] Phase 6 – Data Aggregation & Reporting APIs (`DONE` — `ReportsController`/`Service`, 7 KPIs, 6 drill-downs, 11/11 SQL reconciliation, CWE-1236 export)
- [x] Phase 7 – Backend–Frontend Integration (`DONE` — toàn bộ 6 contract gaps TV1–TV3 đã resolved & verified E2E qua Docker Compose + Playwright)
- [x] Phase 8 – Backend & Database Deployment (`DONE` — Azure VM + Caddy HTTPS + Docker Compose + `.github/workflows/cd-azure.yml`, `https://ssi02-group05.eastasia.cloudapp.azure.com/health` `200 OK`)
- [x] Phase 9 – Integration Verification (`DONE` — `37/37` Live Azure API/TLS + `29/29` Playwright E2E PASS)
- [x] Xác nhận toàn bộ tích hợp XML/XSD, Aggregation & Deployment hoạt động trên môi trường public (`https://ssi02-group05.eastasia.cloudapp.azure.com`).
