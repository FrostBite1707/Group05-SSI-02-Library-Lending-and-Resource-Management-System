# Implementation Plan — TV2: Integration, Data & DevOps

- **Owner:** TV2 (Integration, Data & DevOps)
- **Objective:** Thiết lập hạ tầng repository, Docker/SQL Server, CI/CD, xây dựng giải pháp XML/XSD (import/export an toàn transaction), xây dựng các API tổng hợp dữ liệu (Aggregation & Reporting APIs + Export), hỗ trợ tích hợp FE–BE và triển khai Backend + Database lên môi trường thật.
- **Dependencies:** TV1 tạo `Models/`, `LibraryDbContext`, Backend solution và `src/Backend/**/*.csproj` (cho bước kích hoạt full-stack Compose/CI ở Phase 2–3 và cho XML/Report Services ở Phase 5–6); TV3 tạo `src/Frontend/**/*.csproj` (cho bước kích hoạt Frontend Compose/CI và CORS). *(Lưu ý: Hạ tầng SQL Server Docker và Infra CI đã sẵn sàng, không chặn TV1/TV3 bắt đầu Phase 1.)*
- **Current status:** `IN PROGRESS` *(Phase 1, 2, 4, 5 `DONE`; Phase 3, 6, 7 `IN PROGRESS`; Phase 8, 9 `TODO`)*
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
  - `docker-compose.yml` (3 services với `profiles`), `.env.example`, `.gitignore`, `.dockerignore`, `docker/backend.Dockerfile.template`, `docker/frontend.Dockerfile.template`, `scripts/up.sh`
  - `.github/workflows/ci.yml` (`code-quality`, `infrastructure-check`, `sqlserver-smoke-test`, auto-conditional `backend-ci` & `frontend-ci`) và `cd-backend.yml.template`, `cd-frontend.yml.template`
  - `library-catalog.xsd` + 1 XML hợp lệ + 2 XML không hợp lệ + XML Import/Export APIs
  - Reporting/Dashboard/Drill-down/Export APIs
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
   - [x] TV2-P2-T8: Hoàn thiện `docker/backend.Dockerfile` khớp `LibraryManagement.csproj` (`net10.0`) và kiểm chứng `ssi02-backend` build & `healthy`.
   - [x] TV2-P2-T9: Hoàn thiện `docker/frontend.Dockerfile` khớp `LibraryManagement.Web.csproj` (`net8.0`) và kiểm chứng `ssi02-frontend` gọi được `http://backend:8080/api`.
   - [x] TV2-P2-T10: Bỏ `profiles:` trong `docker-compose.yml` và kiểm chứng toàn bộ 3 services (`sqlserver`, `backend`, `frontend`) chạy `healthy` qua một lệnh `docker compose up -d --build --wait`.
4. **Files cần tạo hoặc chỉnh sửa:** `docker-compose.yml`, `docker/backend.Dockerfile`, `docker/frontend.Dockerfile`, `docker/backend.Dockerfile.template`, `docker/frontend.Dockerfile.template`, `scripts/up.sh`, `.env.example`.
5. **Các bước thực hiện:** Cấu hình SQL Server + kích hoạt 2 Dockerfiles cho BE (`.NET 10`) và FE (`.NET 8`), bỏ `profiles:` để chạy 3 services bằng một lệnh, đồng bộ `scripts/up.sh`.
6. **Output:** Toàn bộ 3 containers (`ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend`) build và hoạt động ở trạng thái `healthy`.
7. **Acceptance criteria:**
   - [x] `docker compose --env-file .env.example config --quiet` không lỗi.
   - [x] `scripts/up.sh` pass `bash -n`.
   - [x] Container `ssi02-sqlserver` đạt trạng thái `healthy` và dữ liệu giữ nguyên sau restart.
   - [x] Không commit mật khẩu hay file `.env`, không tạo BE/FE giả.
   - [x] Toàn bộ 3 containers (`ssi02-sqlserver`, `ssi02-backend`, `ssi02-frontend`) lên `healthy` qua một lệnh `docker compose up -d --build --wait` *(đã kiểm chứng trên host với `FRONTEND_PORT=3001` trong `.env` tạm do `:3000` đang dùng bởi `ssi02-demo-frontend`)*.
8. **Cách kiểm thử:** Chạy `docker compose up -d --build --wait`, kiểm tra `docker compose ps`, `/health` và MVC login qua `http://backend:8080/api`.
9. **Dependencies hoặc blockers:** Không còn blocker local.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 3 – CI/CD Foundation

1. **Mục tiêu:** Thiết lập GitHub Actions CI cho hạ tầng và kiểm tra chất lượng code ngay hiện tại, đồng thời chuẩn bị sẵn `backend-ci`, `frontend-ci` (tự kích hoạt khi có code) và CD templates.
2. **Điều kiện tiên quyết:** TV2 Phase 2 phần hạ tầng `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P3-T1: Tạo `.github/workflows/ci.yml` kiểm tra cấu trúc repo, `.env` không bị commit, `docker compose config`, `code-quality` (`.editorconfig`, `ruff.toml`, YAML) và SQL Server smoke test trên runner.
   - [x] TV2-P3-T2: Cài đặt job `backend-ci` và `frontend-ci` tự động nhận diện code thật trong `ci.yml`, kèm kiểm tra XML/XSD có điều kiện khi `schemas/` + `samples/xml/` tồn tại.
   - [x] TV2-P3-T3: Tạo `.github/workflows/cd-backend.yml.template` và `.github/workflows/cd-frontend.yml.template`.
   - [ ] TV2-P3-T4 *(chờ push/PR)*: Đã cập nhật `.github/workflows/ci.yml` hỗ trợ `.NET 10` / `LibraryManagement.slnx` / `.NET 8` và `sqlserver` smoke test; chờ push/PR lên GitHub để xác nhận `backend-ci` và `frontend-ci` chạy xanh thực tế trên runner.
4. **Files cần tạo hoặc chỉnh sửa:** `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`, `.github/workflows/cd-frontend.yml.template`, `.editorconfig`, `ruff.toml`.
5. **Các bước thực hiện:** Viết workflow YAML chuẩn xác, không tạo build/test giả để CI xanh ảo.
6. **Output:** Pipeline CI hạ tầng chạy xanh trên GitHub Actions; `ci.yml` đã sẵn sàng cho BE (`.NET 10`) và FE (`.NET 8`).
7. **Acceptance criteria:**
   - [x] `ci.yml` pass `Code Quality & Format Check`, `Infrastructure & Contract Check` và `SQL Server Container Smoke Test` trên GitHub Actions (`#47155567411`), và đã kiểm tra `yaml.safe_load` sau khi cập nhật `.NET 10` / `.slnx`.
   - [x] Không có step build/test giả (`backend-ci` và `frontend-ci` hiển thị `skipped` trung thực khi chưa có code).
8. **Cách kiểm thử:** Kiểm tra YAML syntax (`yaml.safe_load`) và xem kết quả GitHub Actions sau khi push/PR.
9. **Dependencies hoặc blockers:** Task `TV2-P3-T4` chờ push/PR nhánh `backend` / `develop` lên GitHub.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Infra CI `DONE`; đã cập nhật `ci.yml` cho BE `.NET 10` + FE `.NET 8`, chờ chạy thực tế trên GitHub Actions)*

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
   - [x] TV2-P5-T1: Cài đặt XSD validation bằng `XmlSchemaSet` + `XmlReader` (`DtdProcessing.Prohibit`) trả về `400 Bad Request` kèm mảng `errors[]` dùng key **`camelCase`** (`line`, `column`, `severity`, `message`) khớp middleware của TV1 và UI của TV3.
   - [x] TV2-P5-T2: Cài đặt `ImportCatalogAsync` chạy trong `BeginTransactionAsync()`, map XML vào `Book`, `Author`, `Publisher`, `Category`, `Copy`, rollback hoàn toàn nếu có bất kỳ lỗi nào (`409 Conflict` khi trùng `CopyCode`).
   - [x] TV2-P5-T3: Cài đặt `ExportCatalogAsync` xuất danh mục từ `LibraryDbContext` ra XML chuẩn `library-catalog.xsd`; ghi trực tiếp ra UTF-8 `MemoryStream`/`XmlWriter` (`new UTF8Encoding(false)`), trả `Content-Type: application/xml; charset=utf-8` với XML declaration `encoding="utf-8"`.
   - [x] TV2-P5-T4: Expose `POST /api/xml/catalog/import` và `GET /api/xml/catalog/export` với phân quyền phù hợp (`ADMINISTRATOR`, `LIBRARIAN`; `LIBRARY_MANAGER` cho export).
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Schemas/library-catalog.xsd`
   - `src/Backend/LibraryManagement.Api/Services/XmlCatalogService.cs`
   - `src/Backend/LibraryManagement.Api/Controllers/XmlCatalogController.cs`
   - `src/Backend/LibraryManagement.Api/DTOs/XmlDtos.cs`
5. **Các bước thực hiện:** Viết service đọc `library-catalog.xsd`, validate trước transaction, thực hiện upsert/insert trong transaction, viết endpoint upload/download UTF-8.
6. **Output:** XML Import/Export API hoàn chỉnh.
7. **Acceptance criteria:**
   - [x] File `catalog-valid.xml` import thành công (`200 OK`, `3` đầu sách, `6` bản sao) vào SQL Server.
   - [x] File `catalog-invalid-schema.xml` bị từ chối (`400 Bad Request`) ở bước XSD trước khi mở transaction, DB không đổi, và JSON lỗi trả key `camelCase` (`line`, `column`, `severity`, `message`).
   - [x] File `catalog-invalid-business.xml` trả `409 Conflict` và rollback sạch sẽ, DB không có dữ liệu nửa vời.
   - [x] **Round-trip test:** Raw bytes tải trực tiếp từ `GET /api/xml/catalog/export` (không chỉnh sửa) mang XML declaration `encoding="utf-8"` (không BOM), parse chặt thành công và pass validate lại với `schemas/library-catalog.xsd` (re-import đi qua XSD tới bước check trùng `CopyCode` trả `409`).
8. **Cách kiểm thử:** Integration test qua Docker stack với `catalog-valid.xml` và 2 file invalid, kiểm tra row count DB trước/sau import lỗi, và tải raw bytes từ `/api/xml/catalog/export` chạy strict parse + XSD validation.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 6 – Data Aggregation & Reporting APIs

1. **Mục tiêu:** Cài đặt `ReportService` và `ReportsController` cung cấp đầy đủ 7 chỉ số SSI-02, lọc ngày & dimension, drill-down và export (CSV/JSON/XML).
2. **Điều kiện tiên quyết:** TV1 Phase 2 (`LibraryDbContext`) và Phase 5–6 (lưu thông `Loan`/`Return`) `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P6-T1: Cài đặt `GET /api/reports/dashboard` (KPIs: `activeLoans`, `overdueLoans`, `availableCopies`, `activeInventoryCopies`, `availabilityRatePercent`, `averageLoanDurationDays`; `monthlyLendingVolume`; `groupedByCategory`) kèm **validate `fromDate > toDate` trả `400 Bad Request`** trên mọi endpoint `/api/reports/*`.
   - [x] TV2-P6-T2: Cài đặt `GET /api/reports/popular-titles` và `GET /api/reports/inactive-items`.
   - [x] TV2-P6-T3: Cài đặt `GET /api/reports/drill-down` hỗ trợ đúng từng predicate (`active`, `overdue`, `returned`, `category`, `month`, `book`), đảm bảo nhánh `month` **luôn giao với `[fromDate, toDate]`** và `categoryId`.
   - [x] TV2-P6-T4: Cài đặt `GET /api/reports/export` hỗ trợ định dạng `csv`, `json`, `xml`.
   - [ ] TV2-P6-T5: Cập nhật bảng bộ dữ liệu mẫu & kết quả kỳ vọng trong `docs/integration.md` khớp đúng Seed Data thật của TV1 (hiện `DbSeeder` mới seed 4 users & 3 membership types, chưa seed sách/phiếu mượn mẫu).
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Services/ReportService.cs`
   - `src/Backend/LibraryManagement.Api/Controllers/ReportsController.cs`
   - `src/Backend/LibraryManagement.Api/DTOs/ReportDtos.cs`
5. **Các bước thực hiện:** Viết truy vấn EF Core / LINQ khớp đúng công thức trong `docs/integration.md`, xử lý date boundaries UTC inclusive, validate `fromDate <= toDate` và loại trừ `LOST`/`WITHDRAWN` khỏi `activeInventoryCopies` (giữ `DAMAGED`).
6. **Output:** Bộ API tổng hợp và xuất báo cáo đầy đủ.
7. **Acceptance criteria:**
   - [x] Các số liệu khớp 100% khi đối chiếu trực tiếp trên DB (`catalog-valid.xml` + 2 loans, 1 return, 1 overdue, 1 copy `WITHDRAWN`, 1 copy `DAMAGED`).
   - [x] Gửi `fromDate > toDate` tới `/api/reports/*` trả `400 Bad Request` (đã kiểm chứng cả 5 endpoints).
   - [x] Tổng số dòng trả về từ `drill-down` (`active`, `overdue`, `returned`, `category`, `month`, `book`) khớp 100% với KPI/dòng bảng/cột biểu đồ tương ứng trong cùng filter.
   - [x] File export CSV/JSON/XML tải được với UTF-8 chuẩn (`encoding="utf-8"` trên XML, parse hợp lệ trên JSON/XML, cấu trúc CSV đúng).
8. **Cách kiểm thử:** Kiểm chứng runtime toàn bộ `/api/reports/*` qua Docker Compose; đối chiếu cùng TV4 khi chốt seed data sách/phiếu mượn.
9. **Dependencies hoặc blockers:** `TV2-P6-T5` chờ TV1/nhóm bổ sung seed data sách & giao dịch mẫu (nếu cần) để cập nhật bảng đối chiếu `docs/integration.md`.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(toàn bộ API & Export `TV2-P6-T1`–`T4` `DONE` và đã kiểm chứng runtime; còn `TV2-P6-T5` cập nhật `docs/integration.md`)*

---

## Phase 7 – Backend–Frontend Integration

1. **Mục tiêu:** Phối hợp TV3 đảm bảo Frontend ASP.NET Core MVC gọi trơn tru toàn bộ API (Auth, CRUD, Lending, XML Import/Export, Dashboard & Export), kiểm chứng chạy full-stack qua Docker Compose (`http://backend:8080/api`) và sửa lỗi CORS/validation nếu có.
2. **Điều kiện tiên quyết:** TV1 hoàn thành APIs; TV2 Phase 5–6 `DONE`; TV3 sẵn sàng các Views & Controllers ASP.NET Core MVC.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P7-T1: Kiểm tra và chuẩn hóa CORS policy (`DefaultCors`) hỗ trợ `Cors__AllowedOrigins` chuỗi phân cách dấu phẩy (`http://localhost:3000,http://localhost:5000,http://localhost:5200`).
   - [x] TV2-P7-T2: Kích hoạt full-stack `docker compose up -d --build` (Backend + Frontend MVC gọi `http://backend:8080/api`) và kiểm chứng MVC `Account/Login` -> `Home/Index` chạy thành công qua mạng Docker.
   - [ ] TV2-P7-T3 *(chờ TV3)*: Khớp payload JSON giữa Frontend và Backend cho XML upload và Dashboard charts/drill-down khi TV3 hoàn thiện các Views/Controllers tương ứng (`src/Frontend/` hiện mới có `AccountController` và `HomeController`).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Backend/LibraryManagement.Api/Program.cs` (CORS đã hoàn thiện), `docs/api-contract.md` (nếu có tinh chỉnh).
5. **Các bước thực hiện:** Chạy full stack local qua Docker và kiểm tra request giữa Frontend MVC -> Backend API.
6. **Output:** Hạ tầng FE -> BE -> DB & luồng Auth MVC hoạt động thông suốt ở local; chờ màn hình nghiệp vụ TV3.
7. **Acceptance criteria:**
   - [ ] Không có lỗi CORS hoặc mismatch JSON contract trên toàn bộ màn hình nghiệp vụ (Auth MVC -> BE đã pass; XML/Dashboard UI chờ TV3).
8. **Cách kiểm thử:** Test luồng tạo loan -> dashboard tự động tăng -> import XML từ giao diện TV3.
9. **Dependencies hoặc blockers:** `TV2-P7-T3` phụ thuộc tiến độ các màn hình CRUD/XML/Dashboard của TV3.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(CORS & Docker Compose Auth FE->BE `DONE`; chờ màn hình XML/Dashboard của TV3 cho `TV2-P7-T3`)*

---

## Phase 8 – Backend & Database Deployment

1. **Mục tiêu:** Triển khai ASP.NET Core Web API và SQL Server lên môi trường public (không chỉ localhost), chạy migration và seed data, cập nhật Dockerfile/CD nếu cần.
2. **Điều kiện tiên quyết:** Cả nhóm chốt nền tảng hosting; TV1 Phase 7 và TV2 Phase 7 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P8-T1: Hoàn thiện `docker/backend.Dockerfile` từ `docker/backend.Dockerfile.template` (kèm copy `schemas/library-catalog.xsd`).
   - [ ] TV2-P8-T2: Thiết lập SQL Server và Backend service trên hosting đã chọn kèm biến môi trường Production (`CORS_ALLOWED_ORIGINS` tạm cho phép local dev hoặc wildcard an toàn trước khi có URL Frontend); **tuyệt đối không deploy với `JWT_SECRET` hoặc `MSSQL_SA_PASSWORD` mẫu từ `.env.example`** (`JWT_SECRET` mới >= 32 ký tự).
   - [ ] TV2-P8-T3: Chạy EF Core Migrations & Seed Data lên Database production và gửi **Deployed Backend URL** cho TV3 (Phase 7) để deploy Frontend; sau khi nhận **Deployed Frontend URL** từ TV3, cập nhật `CORS_ALLOWED_ORIGINS` khớp chính xác URL đó.
   - [ ] TV2-P8-T4: Kích hoạt hoặc cập nhật workflow CD (`cd-backend.yml`) nếu dùng GitHub Actions.
   - [ ] TV2-P8-T5: Ghi nhận đầy đủ nhật ký sử dụng AI của TV2 vào `AI-Usage/` cho các hạng mục bắt buộc của SSI-02 (`reports`, `deployment`).
4. **Files cần tạo hoặc chỉnh sửa:** `docker/backend.Dockerfile`, `.github/workflows/cd-backend.yml`, `docs/deployment.md` (ghi URL thật).
5. **Các bước thực hiện:** Build image, cấu hình env secrets trên host, deploy API, chạy migration và kiểm tra `/health`, `/swagger`.
6. **Output:** Deployed Backend API URL và Database hoạt động public qua HTTPS.
7. **Acceptance criteria:**
   - [ ] `/health` và `/swagger` truy cập được từ Internet.
   - [ ] Production dùng `JWT_SECRET` riêng (>= 32 ký tự, không phải giá trị mẫu), token tự ký sai secret nhận `401 Unauthorized`, và DB production có bảng `__EFMigrationsHistory`.
   - [ ] 4 demo accounts đăng nhập được trên môi trường deployed.
8. **Cách kiểm thử:** Gọi API deployed từ Postman/curl và xác nhận không lỗi CORS khi Deployed Frontend của TV3 gọi vào.
9. **Dependencies hoặc blockers:** Không bị chặn bởi TV3 để deploy Backend; chỉ cần URL Frontend từ TV3 ở bước cập nhật lại `CORS_ALLOWED_ORIGINS` sau khi TV3 Phase 7 deploy xong.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 9 – Integration Verification

1. **Mục tiêu:** Kiểm chứng cuối cùng toàn bộ phần tích hợp trên môi trường thật: End-to-End flow (Frontend action -> Deployed API -> DB update -> Dashboard refresh -> XML/XSD validation) và bàn giao cho TV4 nghiệm thu.
2. **Điều kiện tiên quyết:** TV2 Phase 8 và TV3 Phase 7 (Deploy Frontend) `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P9-T1: Thực hiện smoke test sau deploy theo checklist trong `docs/deployment.md`.
   - [ ] TV2-P9-T2: Phối hợp TV4 chạy E2E demo kịch bản mượn/trả -> refresh dashboard -> import XML hợp lệ & từ chối 2 XML lỗi trên môi trường deployed.
   - [ ] TV2-P9-T3: Ghi nhận đầy đủ bằng chứng vào `AI-Usage/` và `CHANGELOG.md`.
4. **Files cần tạo hoặc chỉnh sửa:** `CHANGELOG.md`, `AI-Usage/05-human-verification.md`.
5. **Các bước thực hiện:** Thực hiện end-to-end test trên bản deploy, chụp/lưu log kết quả thực tế.
6. **Output:** Xác nhận hệ thống sẵn sàng cho TV4 quay video demo và bảo vệ.
7. **Acceptance criteria:**
   - [ ] Tất cả kiểm tra sau deployment đều pass.
8. **Cách kiểm thử:** Chạy trực tiếp trên Deployed Frontend URL kết nối Deployed Backend URL.
9. **Dependencies hoặc blockers:** Phụ thuộc Deploy Backend (TV2 P8) và Deploy Frontend (TV3 P7).
10. **Trạng thái hoàn thành:** `TODO`

---

## Overall Completion Checklist (TV2)

- [x] Phase 1 – Repository & Development Environment
- [x] Phase 2 – Docker, SQL Server & Full-Stack Compose Prep *(3 containers `sqlserver`, `backend`, `frontend` đã build & `healthy` qua `docker compose up -d --build --wait`)*
- [ ] Phase 3 – CI/CD Foundation *(Infra CI `DONE`; đã cập nhật `ci.yml` cho `.NET 10`/`.slnx`/`.NET 8`, chờ push/PR để xác nhận `backend-ci` & `frontend-ci` chạy xanh trên GitHub Actions)*
- [x] Phase 4 – XML Data Contract & XSD *(đã tạo `schemas/library-catalog.xsd` + 3 mẫu XML và kiểm chứng W3C XSD 1.0)*
- [x] Phase 5 – XML Import/Export Integration *(đã cài đặt & kiểm chứng thực tế `catalog-valid.xml` 200, `catalog-invalid-schema.xml` 400 `camelCase` + 0 DB change, `catalog-invalid-business.xml` 409 rollback + 0 DB change, round-trip `export` UTF-8 + XSD)*
- [ ] Phase 6 – Data Aggregation & Reporting APIs *(toàn bộ `/api/reports/*` & export `csv`/`json`/`xml` đã `DONE` và kiểm chứng runtime; còn `TV2-P6-T5` cập nhật bảng mẫu `docs/integration.md` khớp Seed Data thật)*
- [ ] Phase 7 – Backend–Frontend Integration *(CORS & Docker Compose Auth FE->BE đã kiểm chứng; chờ màn hình XML/Dashboard của TV3 cho `TV2-P7-T3`)*
- [ ] Phase 8 – Backend & Database Deployment *(chưa triển khai lên môi trường public)*
- [ ] Phase 9 – Integration Verification *(chờ hoàn thành Phase 7–8 để kiểm chứng trên môi trường public)*
- [ ] Xác nhận toàn bộ tích hợp XML/XSD, Aggregation & Deployment hoạt động trên môi trường public.
