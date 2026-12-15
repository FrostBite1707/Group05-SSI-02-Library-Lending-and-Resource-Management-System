# Implementation Plan — TV1: Backend & Database Lead

- **Owner:** TV1 (Backend & Database Lead)
- **Objective:** Xây dựng ASP.NET Core Web API, thiết kế ERD & Database Schema, triển khai 13 core entities + `User` + `LoanStatusHistory`, Authentication/RBAC, toàn bộ CRUD & nghiệp vụ Lending/Return/Renewal/Reservation/Penalty/Payment, validation và Seed Data.
- **Dependencies:** Môi trường SQL Server Docker từ TV2 (Phase 2); xác nhận tham số nghiệp vụ từ cả nhóm.
- **Current status:** `DONE` *(Hoàn thành Phases 1–7 trên `feat/complete-ssi02`: 18 bảng gồm `loan_status_history`, 2 EF Core migrations, 4-role RBAC + Admin `/users/{id}/role` & `/status`, đồng bộ toàn bộ 6 chênh lệch contract FE–BE, hardening concurrency `UPDLOCK/HOLDLOCK` + atomic `ExecuteUpdateAsync`, CSV 7.300 sách + demo seed; xác minh 45/45 xUnit tests & 27/27 Live API/RBAC/Concurrency tests)*
- **Danh sách Phase:**
  - Phase 1: Backend Setup & Architecture
  - Phase 2: Database, Entities & EF Core
  - Phase 3: Authentication & Authorization
  - Phase 4: Catalogue, Copy & Reader CRUD APIs
  - Phase 5: Lending, Return, Renewal & Reservation
  - Phase 6: Overdue, Penalty & Payment
  - Phase 7: Validation, Seed Data & Backend Verification
- **Expected deliverables:**
  - Solution `src/Backend/LibraryManagement.Api/` + `tests/LibraryManagement.Tests/`
  - ERD chính thức, EF Core Migrations & Seed Data
  - Swagger UI hoạt động, >= 20 endpoints nghiệp vụ cốt lõi

---

## Phase 1 – Backend Setup & Architecture

1. **Mục tiêu:** Khởi tạo ASP.NET Core Web API project theo cấu trúc đơn giản (`Controllers`, `Services`, `Models`, `DTOs`, `Data`, `Middleware`), cấu hình Swagger, CORS, Global Exception Handling và `/health`.
2. **Điều kiện tiên quyết:** TV2 hoàn thành Docker SQL Server (`docker-compose.yml` và `.env.example`); TV1 cài đặt .NET 8 SDK.
3. **Checklist nhiệm vụ:**
   - [x] TV1-P1-T1: Tạo solution `LibraryManagement.slnx` và Web API project `src/Backend/LibraryManagement/` (`.NET 10`).
   - [x] TV1-P1-T2: Cài các NuGet packages cần thiết (`Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Swashbuckle.AspNetCore`).
   - [x] TV1-P1-T3: Cấu hình `appsettings.json` đọc connection string, JWT, CORS từ environment variables.
   - [x] TV1-P1-T4: Tạo Global Exception Handling middleware trả JSON Error Envelope thống nhất (`{ status, title, detail, errors? }`) cấu hình `JsonNamingPolicy.CamelCase` (khớp MVC cho cả object trong `errors[]`), map lỗi trùng unique index SQL (`2601`/`2627`) về `409 Conflict`, và ẩn `ex.Message`/SQL details/stack trace ở lỗi `500`.
   - [x] TV1-P1-T5: Cấu hình Swagger/OpenAPI (hỗ trợ Bearer Auth) và endpoint `/health` (`/api/health`), đồng thời dọn bỏ template `WeatherForecast*`.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `LibraryManagement.sln`
   - `src/Backend/LibraryManagement.Api/Program.cs`
   - `src/Backend/LibraryManagement.Api/Middleware/ExceptionHandlingMiddleware.cs`
   - `src/Backend/LibraryManagement.Api/appsettings.json`
5. **Các bước thực hiện:** Chạy `dotnet new sln` và `dotnet new webapi`, tổ chức thư mục, cấu hình DI/Swagger/CORS/HealthCheck.
6. **Output:** Backend API chạy được local và hiển thị Swagger UI.
7. **Acceptance criteria:**
   - [x] `dotnet build` thành công không lỗi (`0 Error(s)`).
   - [x] `/swagger` mở được và `/health` (`/api/health`) trả `200 OK`.
   - [x] Mọi JSON error từ `ExceptionHandlingMiddleware` (kể cả phần tử trong `errors[]`) dùng `camelCase`, và lỗi `500` không rò rỉ `ex.Message`/SQL.
8. **Cách kiểm thử:** Chạy `dotnet build -c Release` trong Docker SDK `.NET 10` và kiểm tra `GET /health`, `GET /swagger/index.html` trên Docker Compose.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 2 – Database, Entities & EF Core

1. **Mục tiêu:** Chốt ERD chính thức, cài đặt đầy đủ 13 core entities SSI-02 + `User` + `LoanStatusHistory`, cấu hình `LibraryDbContext` và tạo EF Core Migration đầu tiên lên SQL Server Docker.
2. **Điều kiện tiên quyết:** TV1 Phase 1 `DONE`; SQL Server container của TV2 đang chạy healthy.
3. **Checklist nhiệm vụ:**
   - [x] TV1-P2-T1: Tạo 18 entities (`Role`, `User`, `Publisher`, `Author`, `Category`, `Book`, `BookAuthor`, `Copy`, `MembershipType`, `Reader`, `Membership`, `Loan`, `LoanStatusHistory`, `Return`, `Renewal`, `Reservation`, `Penalty`, `Payment`).
   - [x] TV1-P2-T2: Cấu hình `LibraryDbContext` với Fluent API (unique indexes, filtered unique indexes cho các cột nullable và `loans`/`memberships`/`reservations`, `HasMaxLength`, `decimal(18,2)`, `DeleteBehavior.Restrict` tránh multiple cascade paths của SQL Server, index `(LoanId, ChangedAt)` cho `loan_status_history`).
   - [x] TV1-P2-T3: Chạy EF Core Migrations (`20261205015752_FirstMigration` và `20261215131832_AddLoanStatusHistory`) lên SQL Server container (**không dùng `EnsureCreated()`**).
   - [x] TV1-P2-T4: Cập nhật ERD chính thức vào `docs/architecture.md` và Final Report.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Models/*.cs`
   - `src/Backend/LibraryManagement.Api/Data/LibraryDbContext.cs`
   - `src/Backend/LibraryManagement.Api/Migrations/*`
5. **Các bước thực hiện:** Viết entities, cấu hình `OnModelCreating`, tạo migration và cập nhật DB.
6. **Output:** Schema SQL Server hoàn chỉnh với đầy đủ bảng và ràng buộc.
7. **Acceptance criteria:**
   - [x] EF Core migrations (`FirstMigration`, `AddLoanStatusHistory`) chạy sạch không lỗi cascade path trên SQL Server 2022.
   - [x] Toàn bộ 18 bảng **và bảng `__EFMigrationsHistory`** xuất hiện trong SQL Server `LibraryManagementDb`, có filtered unique indexes.
8. **Cách kiểm thử:** Kiểm chứng qua `sqlcmd` trên Docker SQL Server (`2026-12-15`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 3 – Authentication & Authorization

1. **Mục tiêu:** Triển khai JWT Authentication và Role-Based Authorization cho 4 roles: `Administrator`, `Librarian`, `Reader`, `LibraryManager`.
2. **Điều kiện tiên quyết:** TV1 Phase 2 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV1-P3-T1: Tạo `JwtTokenService` / `AuthController` (hash password bằng `PasswordHasher<User>`, sinh JWT token); đọc `JWT_SECRET` (`Jwt:Secret` >= 32 ký tự) **bắt buộc từ biến môi trường, fail-fast nếu thiếu hoặc < 32 ký tự**.
   - [x] TV1-P3-T2: Tạo `AuthController` (`POST /api/auth/login`, `POST /api/auth/register` **luôn gán cứng `Role = READER`**, tự tạo kèm `Reader` + `Membership` `Standard` `ACTIVE` 1 năm trong cùng transaction và bỏ qua mọi field `role`, `GET /api/auth/me`).
   - [x] TV1-P3-T3: Gắn `[Authorize(Roles = ...)]` tường minh ở từng action và kiểm tra **ownership** cho `READER` (khác ID trả `403`, kiểm chứng trên loans, loan history, renew, reservations, penalties).
   - [x] TV1-P3-T4: Hoàn thiện endpoint quản trị tài khoản/vai trò chỉ dành cho `ADMINISTRATOR` (`GET /api/users`, `POST /api/users`, `PUT /api/users/{id}/role`, `PUT /api/users/{id}/status`) có chặn tự hạ quyền/tự vô hiệu hóa (`409 Conflict`).
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Services/AuthService.cs`
   - `src/Backend/LibraryManagement.Api/Controllers/AuthController.cs`
   - `src/Backend/LibraryManagement.Api/DTOs/AuthDtos.cs`
5. **Các bước thực hiện:** Cài đặt JWT validation trong `Program.cs`, viết login/register/me endpoints.
6. **Output:** API đăng nhập trả JWT token hợp lệ và phân biệt quyền 4 roles.
7. **Acceptance criteria:**
   - [x] Request không có token hoặc dùng token tự ký sai tới endpoint bảo vệ trả `401`.
   - [x] Thiếu `JWT_SECRET` (hoặc < 32 ký tự) ứng dụng fail-fast khi khởi động.
   - [x] Request sai role trả `403` (bao gồm `READER` truy cập tài nguyên người khác và `LIBRARIAN`/`READER` gọi Admin user endpoints).
8. **Cách kiểm thử:** Kiểm chứng qua `RbacBoundaryAndConcurrencyTests.cs` (45/45 xUnit) và 27/27 Live API tests.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 4 – Catalogue, Copy & Reader CRUD APIs

1. **Mục tiêu:** Hoàn thiện CRUD, search, filter, sort, pagination và detail views cho Books, Authors, Publishers, Categories, Copies, Readers và Memberships.
2. **Điều kiện tiên quyết:** TV1 Phase 3 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV1-P4-T1: Tạo `BooksController` (`GET` hỗ trợ 1-based `page`/`pageSize`/`size`, `q`, `categoryId`, `publisherId`, `availableOnly`, `sortBy`/`sortDir`/`sort`; `GET {id}` chi tiết kèm `Copies`; `POST` trả `201 Created`; `PUT`; `DELETE`; validate ISBN-13 có/không gạch nối + checksum).
   - [x] TV1-P4-T2: Tạo API quản lý `Authors` (chấp nhận `{ fullName }` hoặc `{ name }`), `Publishers`, `Categories` và `Copies` (`GET /api/books/{bookId}/copies`, `POST`, `PUT`/`PATCH /api/copies/{id}/status` **chặn `409 Conflict`** nếu bản sao đang `ON_LOAN`/`ON_HOLD`).
   - [x] TV1-P4-T3: Tạo `ReadersController` (`GET`, `GET {id}`, `POST` chấp nhận `membershipTypeId` hoặc `tier`, `PUT`, `DELETE`, `POST /api/readers/{id}/memberships` trả `201 Created`). Toàn bộ Request DTO có `[Required]` / `[MaxLength]` / `[StringLength]` khớp cột Entity.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `Controllers/BooksController.cs`, `Controllers/CopiesController.cs`, `Controllers/CatalogMetaController.cs`, `Controllers/ReadersController.cs`
   - `Services/BookService.cs`, `Services/ReaderService.cs`
   - `DTOs/BookDtos.cs`, `DTOs/ReaderDtos.cs`, `DTOs/PagedResult.cs`
5. **Các bước thực hiện:** Viết DTOs, Services với LINQ phân trang/lọc/sắp xếp, và Controllers.
6. **Output:** Nhóm API danh mục & độc giả khớp `docs/api-contract.md`.
7. **Acceptance criteria:**
   - [x] Search, filter, sort, pagination trả đúng cấu trúc `PagedResponse<T>` (1-based `page`, đủ `pageSize` & `size`).
   - [x] Mọi `POST` tạo mới trả `201 Created`; đủ `PUT`/`DELETE` cho Book, Reader và reference CRUD.
   - [x] Trùng `ISBN` hoặc `CopyCode` trả `409 Conflict`; `PUT`/`PATCH /api/copies/{id}/status` trên bản sao đang mượn trả `409`.
   - [x] `POST /api/books` với `ISBN` sai/sai checksum trả `400 Bad Request`; input vượt giới hạn trả `400`, không bao giờ `500`.
8. **Cách kiểm thử:** Kiểm chứng qua xUnit (`45/45`) và Live Docker Compose API + Playwright E2E.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 5 – Lending, Return, Renewal & Reservation

1. **Mục tiêu:** Triển khai đầy đủ luồng nghiệp vụ mượn, trả, gia hạn, đặt trước theo hàng đợi FIFO và lưu `LoanStatusHistory`.
2. **Điều kiện tiên quyết:** TV1 Phase 4 `DONE` và nhóm chốt các tham số số học (giới hạn mượn, số ngày mượn, số lần gia hạn).
3. **Checklist nhiệm vụ:**
   - [x] TV1-P5-T1: `LoansController` & `CirculationService` (`POST /api/loans` trả `201 Created`, nhận `copyCode` hoặc `copyId`): bảo vệ đồng thời trong transaction bằng SQL Server `WITH (UPDLOCK, HOLDLOCK)` trên `readers` + atomic conditional `ExecuteUpdateAsync` trên `copies` (`Status == expectedStatus -> ON_LOAN`) + InMemory `SemaphoreSlim` fallback, tạo `Loan` + `LoanStatusHistory` (`ACTIVE`).
   - [x] TV1-P5-T2: `POST /api/loans/{id}/return` trong transaction (atomic conditional `ExecuteUpdateAsync` trên `loans` chống trả 2 lần, tạo `Return`, ghi `LoanStatusHistory` `OVERDUE` nếu trễ rồi `RETURNED`/`LOST`, tạo phạt quá hạn/hư hỏng/mất, chuyển bản sao cho `Reservation` đầu FIFO nếu có hoặc trả `AVAILABLE`).
   - [x] TV1-P5-T3: `POST /api/loans/{id}/renew` kiểm tra role + ownership; chặn quá hạn, vượt giới hạn gia hạn, hoặc có người đặt trước; ghi `Renewal` và `LoanStatusHistory` (`RENEWED`).
   - [x] TV1-P5-T4: `ReservationsController` (FIFO `201 Created`, hủy đặt trước giải phóng `Copy -> AVAILABLE` hoặc chuyển người `Pending` kế tiếp, kiểm tra ownership `Reader`) và `GET /api/loans/{id}/history` trả đầy đủ `LoanStatusHistory[]`.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `Controllers/LoansController.cs`, `Controllers/ReservationsController.cs`
   - `Services/LoanService.cs`, `Services/ReservationService.cs`
   - `DTOs/LoanDtos.cs`, `DTOs/ReservationDtos.cs`
5. **Các bước thực hiện:** Cài đặt business rules trong `LoanService` kết hợp transaction, row lock (`UPDLOCK, HOLDLOCK`), atomic conditional update và filtered unique index (lưu ý: chỉ bọc read-check-write vào transaction `READ COMMITTED` mặc định là không đủ chống race).
6. **Output:** Quy trình multi-step workflow có status history hoạt động chuẩn xác và an toàn khi request đồng thời.
7. **Acceptance criteria:**
   - [x] Không thể mượn quá giới hạn hoặc mượn bản sao đang được giữ cho người khác.
   - [x] Chạy đồng thời 2 request mượn cùng 1 `Copy` -> đúng `[201, 409]` (xác minh cả xUnit và SQL Server thật); 2 request mượn đồng thời tại hạn mức còn 1 slot -> `[201, 409]`.
   - [x] Hủy `Reservation` `READY` giải phóng bản sao sang `AVAILABLE` hoặc chuyển người `PENDING` kế tiếp.
   - [x] Không thể gia hạn khi quá hạn hoặc khi có người đang đặt trước.
   - [x] `GET /api/loans/{id}` và `GET /api/loans/{id}/history` trả đầy đủ `statusHistory` (`ACTIVE -> RENEWED -> RETURNED` / `OVERDUE -> RETURNED`).
8. **Cách kiểm thử:** Đã xác minh qua `CirculationAndBusinessRulesTests.cs`, `RbacBoundaryAndConcurrencyTests.cs` (`45/45` xUnit) và 27/27 Live API tests trên SQL Server thật.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 6 – Overdue, Penalty & Payment

1. **Mục tiêu:** Xử lý quá hạn, tự động tính tiền phạt khi trả trễ (hoặc đồng bộ trạng thái quá hạn), thu tiền phạt (`Payment`) và miễn phạt (`Waive`).
2. **Điều kiện tiên quyết:** TV1 Phase 5 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV1-P6-T1: Logic tính & tạo phạt quá hạn/hư hỏng/mất trong `CirculationService`, đồng bộ trạng thái quá hạn động và ghi `LoanStatusHistory` (`ACTIVE -> OVERDUE -> RETURNED`).
   - [x] TV1-P6-T2: `PenaltiesController` (`GET /api/penalties`, `POST /api/penalties/{id}/pay` & `/payments`, `POST /api/penalties/{id}/waive`) chạy trong transaction với SQL Server row lock (`UPDLOCK, HOLDLOCK`) / atomic conditional `ExecuteUpdateAsync` (chống thu trùng khi đồng thời -> `[201, 409]`, hỗ trợ `PARTIALLY_PAID` và `PAID`).
   - [x] TV1-P6-T3: Đảm bảo chỉ `LIBRARY_MANAGER` hoặc `ADMINISTRATOR` được `Waive` (`LIBRARIAN`/`READER` nhận `403`), bắt buộc có `reason` (`1..255` ký tự).
4. **Files cần tạo hoặc chỉnh sửa:**
   - `Controllers/PenaltiesController.cs`
   - `Services/PenaltyService.cs`
   - `DTOs/PenaltyDtos.cs`
5. **Các bước thực hiện:** Tích hợp sinh `Penalty` trong luồng `Return`, cài đặt `Pay` (atomic + tạo `Payment`) và `Waive`.
6. **Output:** API quản lý tiền phạt, thanh toán và miễn phạt hoàn chỉnh.
7. **Acceptance criteria:**
   - [x] Trả trễ tạo đúng số tiền phạt theo công thức; trả đúng hạn `DueDate` tạo `0` phạt.
   - [x] Gửi đồng thời 2 request `POST /api/penalties/{id}/pay` cho cùng 1 khoản phạt -> đúng `[201, 409]`, DB chỉ có 1 `Payment`, không thu thừa (`balance = 0`).
   - [x] `READER` hoặc `LIBRARIAN` gọi `/waive` nhận `403 Forbidden`.
8. **Cách kiểm thử:** Xác minh qua xUnit (`45/45`) và Live Docker Compose SQL Server (`27/27`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 7 – Validation, Seed Data & Backend Verification

1. **Mục tiêu:** Hoàn thiện server-side validation, tạo Seed Data phong phú đủ cho mọi báo cáo và 4 demo accounts, chạy kiểm thử toàn bộ Backend.
2. **Điều kiện tiên quyết:** TV1 Phase 6 `DONE`; phối hợp TV2 về dữ liệu mẫu phục vụ 7 chỉ số báo cáo.
3. **Checklist nhiệm vụ:**
   - [x] TV1-P7-T1: Rà soát Data Annotations (`[Required]`, `[MaxLength]`, `[Range]`, `Isbn13Attribute`, `PasswordComplexityAttribute`) khớp Entity để input biên luôn trả `400`, không rò lỗi `500`.
   - [x] TV1-P7-T2: `DbSeeder.cs` với `7.300` sách CSV + `12` sách demo (`7.312` tổng), `24` bản sao đủ trạng thái, `7` users (4 roles demo accounts: `admin`, `librarian`, `manager`, `reader` + `reader2`–`reader4`), `11` loans, `20` `loan_status_history`, `6` returns, `5` penalties, `7` reservations nhất quán hoàn toàn.
   - [x] TV1-P7-T3: Bổ sung bộ test nghiệp vụ, RBAC/ownership, boundary, concurrency và state-invariant trong `tests/LibraryManagement.Tests/` (`45` xUnit tests).
   - [x] TV1-P7-T4: Chạy `dotnet test -c Release` xác nhận `45/45 PASSED` (`0 Failed, 0 Skipped`) và CI xanh trên `main`.
   - [x] TV1-P7-T5: Ghi nhận đầy đủ nhật ký sử dụng AI của TV1 vào `AI-Usage/` (`AI-TV1-002`..`AI-TV1-009`) và công khai danh sách 4 demo accounts trong `README.md`.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Data/SeedData.cs`
   - `tests/LibraryManagement.Tests/*.cs`
5. **Các bước thực hiện:** Viết `SeedData` idempotent (chỉ seed khi DB trống), chạy migration + seed + `dotnet test`.
6. **Output:** Backend hoàn chỉnh, có sẵn dữ liệu demo và test suite.
7. **Acceptance criteria:**
   - [x] Khởi động API trên DB sạch áp dụng 2 EF Core Migrations (có `__EFMigrationsHistory`), tự tạo dữ liệu seed nhất quán và 4 role demo accounts.
   - [x] `dotnet test` (bao gồm concurrency, RBAC, boundary & invariant tests) pass `45/45` (`100%`).
8. **Cách kiểm thử:** Xác minh qua Docker Compose sạch (`sqlserver` + `backend` + `frontend`) và `dotnet test -c Release`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Overall Completion Checklist (TV1)

- [x] Phase 1 – Backend Setup & Architecture (`DONE`)
- [x] Phase 2 – Database, Entities & EF Core (`DONE` — 18 tables, 2 migrations)
- [x] Phase 3 – Authentication & Authorization (`DONE` — 4 roles + Admin `/users/{id}/role`, `/status`)
- [x] Phase 4 – Catalogue, Copy & Reader CRUD APIs (`DONE` — 1-based pagination & FE–BE aligned)
- [x] Phase 5 – Lending, Return, Renewal & Reservation (`DONE` — `LoanStatusHistory` + concurrency hardened)
- [x] Phase 6 – Overdue, Penalty & Payment (`DONE` — atomic `/pay`, `/payments`, `/waive`)
- [x] Phase 7 – Validation, Seed Data & Backend Verification (`DONE` — 45/45 xUnit, 27/27 Live API)
- [x] Tất cả deliverables của TV1 đã được TV4 kiểm thử và đối chiếu với `docs/api-contract.md`.
