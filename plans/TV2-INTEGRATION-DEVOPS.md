# Implementation Plan — TV2: Integration, Data & DevOps

- **Owner:** TV2 (Integration, Data & DevOps)
- **Objective:** Thiết lập hạ tầng repository, Docker/SQL Server, CI/CD, xây dựng giải pháp XML/XSD (import/export an toàn transaction), xây dựng các API tổng hợp dữ liệu (Aggregation & Reporting APIs + Export), hỗ trợ tích hợp FE–BE và triển khai Backend + Database lên môi trường thật.
- **Dependencies:** TV1 tạo `Models/`, `LibraryDbContext` và Backend solution (cho Phase 5, 6 và kích hoạt Backend CI/CD); TV3 cho cấu hình CORS/URL Frontend (Phase 7–8).
- **Current status:** `IN PROGRESS`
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
  - `docker-compose.yml`, `.env.example`, `.gitignore`, `.dockerignore`, `docker/backend.Dockerfile.template`
  - `.github/workflows/ci.yml` và `cd-backend.yml.template`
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

## Phase 2 – Docker & SQL Server

1. **Mục tiêu:** Cung cấp môi trường Microsoft SQL Server 2022 chạy bằng Docker Compose có persistent volume, health check, không hardcode mật khẩu, kèm Dockerfile template cho Backend.
2. **Điều kiện tiên quyết:** Docker và Docker Compose đã cài đặt trên máy; hoàn thành TV2 Phase 1.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P2-T1: Tạo `docker-compose.yml` với image chính thức `mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`.
   - [x] TV2-P2-T2: Cấu hình persistent volume `sqlserver_data:/var/opt/mssql`.
   - [x] TV2-P2-T3: Cấu hình environment variables đọc từ `.env` (không hardcode mật khẩu).
   - [x] TV2-P2-T4: Cấu hình health check bằng `/opt/mssql-tools18/bin/sqlcmd`.
   - [x] TV2-P2-T5: Tạo `docker/backend.Dockerfile.template` và hướng dẫn kết nối trong `docs/deployment.md` & `README.md`.
   - [x] TV2-P2-T6: Kiểm thử thực tế khởi động, kết nối SQL Server và tính bền vững dữ liệu (persistence) sau khi restart container.
4. **Files cần tạo hoặc chỉnh sửa:** `docker-compose.yml`, `docker/backend.Dockerfile.template`.
5. **Các bước thực hiện:** Viết `docker-compose.yml`, copy `.env.example` sang `.env` tạm thời, chạy `docker compose up -d --wait`, test tạo bảng + insert + restart + select, rồi dọn dẹp.
6. **Output:** SQL Server container sẵn sàng cho TV1 và TV2.
7. **Acceptance criteria:**
   - [x] `docker compose config --quiet` không lỗi.
   - [x] Container đạt trạng thái `healthy`.
   - [x] Dữ liệu vẫn tồn tại sau khi restart container.
   - [x] Không commit mật khẩu hay file `.env`.
8. **Cách kiểm thử:** Chạy lệnh `docker compose up -d --wait`, `docker compose ps`, và `sqlcmd` kiểm tra persistence.
9. **Dependencies hoặc blockers:** Cần Docker daemon hoạt động.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 3 – CI/CD Foundation

1. **Mục tiêu:** Thiết lập GitHub Actions CI cho hạ tầng ngay hiện tại, đồng thời chuẩn bị sẵn phần Backend CI và CD template để kích hoạt ngay khi TV1 tạo Backend.
2. **Điều kiện tiên quyết:** TV2 Phase 2 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV2-P3-T1: Tạo `.github/workflows/ci.yml` kiểm tra cấu trúc repo, `.env` không bị commit, `docker compose config`, và SQL Server smoke test trên runner.
   - [x] TV2-P3-T2: Chuẩn bị job `backend-build-test` (commented) trong `ci.yml` và kiểm tra XML/XSD có điều kiện khi thư mục `schemas/` + `samples/xml/` tồn tại.
   - [x] TV2-P3-T3: Tạo `.github/workflows/cd-backend.yml.template` làm mẫu deploy Backend khi chọn được hosting.
   - [ ] TV2-P3-T4: *(Chờ TV1)* Bỏ comment `backend-build-test` khi TV1 tạo xong `LibraryManagement.sln`.
4. **Files cần tạo hoặc chỉnh sửa:** `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`.
5. **Các bước thực hiện:** Viết workflow YAML chuẩn xác, không tạo build/test giả để CI xanh ảo.
6. **Output:** Pipeline CI hạ tầng sẵn sàng chạy trên GitHub Actions.
7. **Acceptance criteria:**
   - [x] `ci.yml` kiểm tra thật cấu hình Docker Compose và SQL Server connectivity.
   - [x] Không có step build/test giả.
8. **Cách kiểm thử:** Kiểm tra cú pháp YAML và push lên GitHub (do người dùng thực hiện) để xem GitHub Actions chạy xanh.
9. **Dependencies hoặc blockers:** Task `TV2-P3-T4` bị block bởi TV1 Phase 1–2.
10. **Trạng thái hoàn thành:** `IN PROGRESS` (Infra CI `TV2-P3-T1`–`T3` hoàn thành; `TV2-P3-T4` chờ TV1)

---

## Phase 4 – XML Data Contract & XSD

1. **Mục tiêu:** Thiết kế chuẩn `library-catalog.xsd` kiểm tra ISBN, title, authors, category, year, copy code và status; tạo 1 XML hợp lệ và 2 XML không hợp lệ theo yêu cầu SSI-02.
2. **Điều kiện tiên quyết:** Thống nhất định dạng danh mục từ `docs/integration.md` (có thể làm song song ngay sau Phase 3).
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P4-T1: Viết file `schemas/library-catalog.xsd` (và copy vào `src/Backend/LibraryManagement.Api/Schemas/` khi có Backend).
   - [ ] TV2-P4-T2: Tạo `samples/xml/catalog-valid.xml` (1 XML hợp lệ).
   - [ ] TV2-P4-T3: Tạo `samples/xml/catalog-invalid-schema.xml` (sai cấu trúc/kiểu dữ liệu XSD).
   - [ ] TV2-P4-T4: Tạo `samples/xml/catalog-invalid-business.xml` (đạt XSD nhưng trùng `CopyCode` hoặc vi phạm nghiệp vụ để test rollback).
4. **Files cần tạo hoặc chỉnh sửa:** `schemas/library-catalog.xsd`, `samples/xml/*.xml`.
5. **Các bước thực hiện:** Định nghĩa XSD complexType/simpleType/enum, tạo 3 mẫu XML và kiểm thử bằng validator (`xmllint` hoặc Python `xmlschema`/C# `XmlSchemaSet`).
6. **Output:** Bộ XSD và 3 file XML mẫu hoàn chỉnh.
7. **Acceptance criteria:**
   - [ ] `catalog-valid.xml` pass XSD.
   - [ ] `catalog-invalid-schema.xml` fail XSD với thông báo lỗi rõ ràng.
8. **Cách kiểm thử:** Chạy validator kiểm tra cả 3 file XML với `library-catalog.xsd`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 5 – XML Import/Export Integration

1. **Mục tiêu:** Xây dựng `XmlCatalogService` và `XmlCatalogController` tái sử dụng trực tiếp `LibraryDbContext` và Entities của TV1 để import/export XML an toàn tuyệt đối (zero partial update).
2. **Điều kiện tiên quyết:** TV1 Phase 2 (`Models/` và `LibraryDbContext`) `DONE`; TV2 Phase 4 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P5-T1: Cài đặt XSD validation bằng `XmlSchemaSet` + `XmlReader` trả về danh sách lỗi dòng/cột cụ thể (`400 Bad Request`).
   - [ ] TV2-P5-T2: Cài đặt `ImportCatalogAsync` chạy trong `BeginTransactionAsync()`, map XML vào `Book`, `Author`, `Publisher`, `Category`, `Copy`, rollback hoàn toàn nếu có bất kỳ lỗi nào.
   - [ ] TV2-P5-T3: Cài đặt `ExportCatalogAsync` xuất danh mục từ `LibraryDbContext` ra XML đạt chuẩn `library-catalog.xsd`.
   - [ ] TV2-P5-T4: Expose `POST /api/xml/catalog/import` và `GET /api/xml/catalog/export` với phân quyền phù hợp.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Services/XmlCatalogService.cs`
   - `src/Backend/LibraryManagement.Api/Controllers/XmlCatalogController.cs`
   - `src/Backend/LibraryManagement.Api/DTOs/XmlDtos.cs`
5. **Các bước thực hiện:** Viết service đọc `library-catalog.xsd`, validate trước transaction, thực hiện upsert/insert trong transaction, viết endpoint upload/download.
6. **Output:** XML Import/Export API hoàn chỉnh.
7. **Acceptance criteria:**
   - [ ] File `catalog-valid.xml` import thành công vào SQL Server.
   - [ ] File `catalog-invalid-schema.xml` bị từ chối ở bước XSD trước khi mở transaction, DB không đổi.
   - [ ] File `catalog-invalid-business.xml` rollback sạch sẽ, DB không có dữ liệu nửa vời.
   - [ ] File export ra validate lại với `library-catalog.xsd` phải pass.
8. **Cách kiểm thử:** Integration test với `catalog-valid.xml` và 2 file invalid, kiểm tra row count trong DB trước và sau import lỗi.
9. **Dependencies hoặc blockers:** Phụ thuộc `Models/` và `LibraryDbContext` của TV1.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 6 – Data Aggregation & Reporting APIs

1. **Mục tiêu:** Cài đặt `ReportService` và `ReportsController` cung cấp đầy đủ 7 chỉ số SSI-02, lọc ngày & dimension, drill-down và export (CSV/JSON/XML).
2. **Điều kiện tiên quyết:** TV1 Phase 2 (`LibraryDbContext`) và Phase 5–6 (lưu thông `Loan`/`Return`) `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P6-T1: Cài đặt `GET /api/reports/dashboard` (KPIs: `activeLoans`, `overdueLoans`, `availabilityRatePercent`, `averageLoanDurationDays`; `monthlyLendingVolume`; `groupedByCategory`).
   - [ ] TV2-P6-T2: Cài đặt `GET /api/reports/popular-titles` và `GET /api/reports/inactive-items`.
   - [ ] TV2-P6-T3: Cài đặt `GET /api/reports/drill-down` hỗ trợ click xem danh sách chi tiết theo category/tháng/overdue.
   - [ ] TV2-P6-T4: Cài đặt `GET /api/reports/export` hỗ trợ định dạng `csv`, `json`, `xml`.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Services/ReportService.cs`
   - `src/Backend/LibraryManagement.Api/Controllers/ReportsController.cs`
   - `src/Backend/LibraryManagement.Api/DTOs/ReportDtos.cs`
5. **Các bước thực hiện:** Viết truy vấn EF Core / LINQ khớp đúng công thức trong `docs/integration.md`, xử lý date boundaries UTC inclusive và loại trừ `Lost`/`Inactive` hợp lý.
6. **Output:** Bộ API tổng hợp và xuất báo cáo đầy đủ.
7. **Acceptance criteria:**
   - [ ] Các số liệu khớp 100% khi tính tay trên dữ liệu Seed Data.
   - [ ] File export CSV mở được bằng Excel/UTF-8 không lỗi font.
8. **Cách kiểm thử:** Đối chiếu kết quả API với bảng mẫu trong `docs/integration.md` cùng TV4.
9. **Dependencies hoặc blockers:** Phụ thuộc `LibraryDbContext` và Seed Data của TV1.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 7 – Backend–Frontend Integration

1. **Mục tiêu:** Phối hợp TV3 đảm bảo Frontend gọi trơn tru toàn bộ API (Auth, CRUD, Lending, XML Import/Export, Dashboard & Export), xử lý CORS, lỗi validation và serialization.
2. **Điều kiện tiên quyết:** TV1 hoàn thành APIs; TV2 Phase 5–6 `DONE`; TV3 sẵn sàng màn hình.
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P7-T1: Kiểm tra và chuẩn hóa CORS policy cho origin của TV3 (local và production).
   - [ ] TV2-P7-T2: Khớp payload JSON giữa Frontend và Backend cho XML upload và Dashboard charts/drill-down.
   - [ ] TV2-P7-T3: Hỗ trợ debug lỗi HTTP status / token / multipart upload nếu phát sinh.
4. **Files cần tạo hoặc chỉnh sửa:** `src/Backend/LibraryManagement.Api/Program.cs` (CORS nếu cần), `docs/api-contract.md` (nếu có tinh chỉnh).
5. **Các bước thực hiện:** Chạy full stack local qua Docker/dotnet/npm và kiểm tra network requests trên DevTools.
6. **Output:** Toàn bộ luồng FE -> BE -> DB hoạt động thông suốt ở local.
7. **Acceptance criteria:**
   - [ ] Không có lỗi CORS hoặc mismatch JSON contract.
8. **Cách kiểm thử:** Test luồng tạo loan -> dashboard tự động tăng -> import XML từ giao diện TV3.
9. **Dependencies hoặc blockers:** Phụ thuộc tiến độ TV1 và TV3.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 8 – Backend & Database Deployment

1. **Mục tiêu:** Triển khai ASP.NET Core Web API và SQL Server lên môi trường public (không chỉ localhost), chạy migration và seed data, cập nhật Dockerfile/CD nếu cần.
2. **Điều kiện tiên quyết:** Cả nhóm chốt nền tảng hosting; TV1 Phase 7 và TV2 Phase 7 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV2-P8-T1: Hoàn thiện `Dockerfile` thực tế từ `docker/backend.Dockerfile.template`.
   - [ ] TV2-P8-T2: Thiết lập SQL Server và Backend service trên hosting đã chọn kèm biến môi trường Production.
   - [ ] TV2-P8-T3: Chạy EF Core Migrations & Seed Data lên Database production.
   - [ ] TV2-P8-T4: Kích hoạt hoặc cập nhật workflow CD nếu dùng GitHub Actions.
4. **Files cần tạo hoặc chỉnh sửa:** `src/Backend/LibraryManagement.Api/Dockerfile`, `.github/workflows/cd-backend.yml`, `docs/deployment.md` (ghi URL thật).
5. **Các bước thực hiện:** Build image, cấu hình env secrets trên host, deploy API, chạy migration và kiểm tra `/health`, `/swagger`.
6. **Output:** Deployed Backend API URL và Database hoạt động public qua HTTPS.
7. **Acceptance criteria:**
   - [ ] `/health` và `/swagger` truy cập được từ Internet.
   - [ ] 4 demo accounts đăng nhập được trên môi trường deployed.
8. **Cách kiểm thử:** Gọi API deployed từ Postman/curl và từ Deployed Frontend của TV3.
9. **Dependencies hoặc blockers:** Cần tài khoản hosting và URL Frontend từ TV3 để set CORS.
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
- [x] Phase 2 – Docker & SQL Server
- [ ] Phase 3 – CI/CD Foundation *(Infra CI `TV2-P3-T1`–`T3` xong; `TV2-P3-T4` chờ TV1)*
- [ ] Phase 4 – XML Data Contract & XSD
- [ ] Phase 5 – XML Import/Export Integration
- [ ] Phase 6 – Data Aggregation & Reporting APIs
- [ ] Phase 7 – Backend–Frontend Integration
- [ ] Phase 8 – Backend & Database Deployment
- [ ] Phase 9 – Integration Verification
- [ ] Xác nhận toàn bộ tích hợp XML/XSD, Aggregation & Deployment hoạt động trên môi trường public.
