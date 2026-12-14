# Implementation Plan — TV1: Backend & Database Lead

- **Owner:** TV1 (Backend & Database Lead)
- **Objective:** Xây dựng ASP.NET Core Web API, thiết kế ERD & Database Schema, triển khai 13 core entities + `User` + `LoanStatusHistory`, Authentication/RBAC, toàn bộ CRUD & nghiệp vụ Lending/Return/Renewal/Reservation/Penalty/Payment, validation và Seed Data.
- **Dependencies:** Môi trường SQL Server Docker từ TV2 (Phase 2); xác nhận tham số nghiệp vụ từ cả nhóm.
- **Current status:** `TODO`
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
   - [ ] TV1-P1-T1: Tạo solution `LibraryManagement.sln` và Web API project `src/Backend/LibraryManagement.Api/`.
   - [ ] TV1-P1-T2: Cài các NuGet packages cần thiết (`Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Swashbuckle.AspNetCore`).
   - [ ] TV1-P1-T3: Cấu hình `appsettings.json` đọc connection string, JWT, CORS từ environment variables.
   - [ ] TV1-P1-T4: Tạo Global Exception Handling middleware trả JSON Error Envelope thống nhất (`{ status, title, detail, errors? }`) cấu hình `JsonNamingPolicy.CamelCase` (khớp MVC cho cả object trong `errors[]`), map lỗi trùng unique index SQL (`2601`/`2627`) về `409 Conflict`, và ẩn `ex.Message`/SQL details/stack trace ở lỗi `500`.
   - [ ] TV1-P1-T5: Cấu hình Swagger/OpenAPI (hỗ trợ Bearer Auth) và endpoint `/health`.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `LibraryManagement.sln`
   - `src/Backend/LibraryManagement.Api/Program.cs`
   - `src/Backend/LibraryManagement.Api/Middleware/ExceptionHandlingMiddleware.cs`
   - `src/Backend/LibraryManagement.Api/appsettings.json`
5. **Các bước thực hiện:** Chạy `dotnet new sln` và `dotnet new webapi`, tổ chức thư mục, cấu hình DI/Swagger/CORS/HealthCheck.
6. **Output:** Backend API chạy được local và hiển thị Swagger UI.
7. **Acceptance criteria:**
   - [ ] `dotnet build` thành công không lỗi.
   - [ ] `/swagger` mở được và `/health` trả `200 OK`.
   - [ ] Mọi JSON error từ `ExceptionHandlingMiddleware` (kể cả phần tử trong `errors[]`) dùng `camelCase`, và lỗi `500` không rò rỉ `ex.Message`/SQL.
8. **Cách kiểm thử:** Chạy `dotnet run` và kiểm tra `GET /health`, `GET /swagger/index.html`.
9. **Dependencies hoặc blockers:** Cần .NET 8 SDK trên máy TV1.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 2 – Database, Entities & EF Core

1. **Mục tiêu:** Chốt ERD chính thức, cài đặt đầy đủ 13 core entities SSI-02 + `User` + `LoanStatusHistory`, cấu hình `LibraryDbContext` và tạo EF Core Migration đầu tiên lên SQL Server Docker.
2. **Điều kiện tiên quyết:** TV1 Phase 1 `DONE`; SQL Server container của TV2 đang chạy healthy.
3. **Checklist nhiệm vụ:**
   - [ ] TV1-P2-T1: Tạo 13 core entities (`Book`, `Author`, `Publisher`, `Category`, `Copy`, `Reader`, `Membership` dùng `Tier`, `Loan`, `Return` map bảng `Returns` với `ProcessedByUserId`, `Renewal`, `Reservation` có thêm `ReservedCopyId` nullable FK trỏ `Copy`, `Penalty` với `WaiveReason` & `CreatedAt`, `Payment` dùng `Method` & `ReceivedByUserId`) và `User`, `LoanStatusHistory`, `BookAuthor`.
   - [ ] TV1-P2-T2: Cấu hình `LibraryDbContext` với Fluent API (unique index cho `Book.ISBN`, `Copy.CopyCode`, `User.Username`, `User.Email`, `Reader.ReaderCode`, `Returns.LoanId`, `Payments.PenaltyId` nếu chốt full-payment-only; **Filtered Unique Index** `IX_Loans_CopyId_Open` trên `Loans(CopyId) WHERE Status <> 'Returned'`; `HasMaxLength` tường minh cho mọi cột chuỗi; `decimal(18,2)` cho `Penalty.Amount` và `Payment.PaidAmount`; dùng `DeleteBehavior.Restrict` tránh multiple cascade paths của SQL Server).
   - [ ] TV1-P2-T3: Chạy `dotnet ef migrations add InitialCreate` và `dotnet ef database update` lên SQL Server container (**tuyệt đối không dùng `Database.EnsureCreated()` / `EnsureCreatedAsync()`**, phải dùng EF Core Migrations thực sự).
   - [ ] TV1-P2-T4: Cập nhật ERD chính thức vào `docs/architecture.md` nếu có điều chỉnh.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Models/*.cs`
   - `src/Backend/LibraryManagement.Api/Data/LibraryDbContext.cs`
   - `src/Backend/LibraryManagement.Api/Migrations/*`
5. **Các bước thực hiện:** Viết entities, cấu hình `OnModelCreating`, tạo migration và cập nhật DB.
6. **Output:** Schema SQL Server hoàn chỉnh với đầy đủ bảng và ràng buộc.
7. **Acceptance criteria:**
   - [ ] `dotnet ef database update` chạy sạch không lỗi cascade path.
   - [ ] Toàn bộ 15+ bảng **và bảng `__EFMigrationsHistory`** xuất hiện trong SQL Server `LibraryManagementDb`, có filtered unique index `IX_Loans_CopyId_Open`.
8. **Cách kiểm thử:** Dùng `sqlcmd` kiểm tra `SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES`.
9. **Dependencies hoặc blockers:** TV2 cần `LibraryDbContext` và `Models/` xong trước khi bắt đầu Phase 5–6.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 3 – Authentication & Authorization

1. **Mục tiêu:** Triển khai JWT Authentication và Role-Based Authorization cho 4 roles: `Administrator`, `Librarian`, `Reader`, `LibraryManager`.
2. **Điều kiện tiên quyết:** TV1 Phase 2 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV1-P3-T1: Tạo `AuthService` (hash password bằng `BCrypt` hoặc `PasswordHasher<User>`, sinh JWT token); cấu hình đọc `JWT_SECRET` (`Jwt:Secret` >= 32 ký tự) **bắt buộc từ biến môi trường/cấu hình, tuyệt đối không dùng hardcoded fallback secret** (throw lỗi fail-fast lúc startup nếu thiếu hoặc < 32 ký tự).
   - [ ] TV1-P3-T2: Tạo `AuthController` (`POST /api/auth/login`, `POST /api/auth/register` **luôn gán cứng `Role = Reader`**, tự tạo kèm `Reader` + `Membership` `Standard` và bỏ qua mọi field `role` nếu client gửi lên, `GET /api/auth/me`).
   - [ ] TV1-P3-T3: Gắn `[Authorize(Roles = ...)]` tường minh ở **từng action** theo `docs/api-contract.md` (không chỉ đặt `[Authorize]` chung ở cấp controller; đặc biệt `POST /api/loans/{id}/renew` chỉ cho `Administrator,Librarian,Reader` + ownership) và cài đặt kiểm tra **ownership** (khi role là `Reader`, chỉ truy cập/gia hạn/hủy dữ liệu của chính mình, khác ID trả `403`).
   - [ ] TV1-P3-T4: Tạo endpoint quản trị tài khoản/vai trò chỉ dành cho `Administrator` (`GET /api/users`, `POST /api/users`, `PUT /api/users/{id}/role`, `PUT /api/users/{id}/status`) để thể hiện rõ khác biệt phân quyền giữa `Administrator` và `Librarian`.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Services/AuthService.cs`
   - `src/Backend/LibraryManagement.Api/Controllers/AuthController.cs`
   - `src/Backend/LibraryManagement.Api/DTOs/AuthDtos.cs`
5. **Các bước thực hiện:** Cài đặt JWT validation trong `Program.cs`, viết login/register/me endpoints.
6. **Output:** API đăng nhập trả JWT token hợp lệ và phân biệt quyền 4 roles.
7. **Acceptance criteria:**
   - [ ] Request không có token hoặc dùng token tự ký bằng key mẫu/sai tới endpoint bảo vệ trả `401`.
   - [ ] Thiếu `JWT_SECRET` (hoặc < 32 ký tự) ứng dụng fail-fast khi khởi động, không fallback key mẫu.
   - [ ] Request sai role trả `403` (bao gồm `LibraryManager` gọi `/renew` hoặc tạo `Reservation` phải trả `403`).
8. **Cách kiểm thử:** Test qua Swagger Authorize hoặc curl/HTTP client với token từng role (`401` khi thiếu token, `403` khi sai role hoặc `Reader` truy cập phiếu/hồ sơ của độc giả khác, và `POST /api/auth/register` không thể tự cấp quyền `Administrator`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 4 – Catalogue, Copy & Reader CRUD APIs

1. **Mục tiêu:** Hoàn thiện CRUD, search, filter, sort, pagination và detail views cho Books, Authors, Publishers, Categories, Copies, Readers và Memberships.
2. **Điều kiện tiên quyết:** TV1 Phase 3 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV1-P4-T1: Tạo `BooksController` (`GET` có `q`, `categoryId`, `publisherId`, `availableOnly`, `sortBy`, `sortDir`, `page`, `pageSize`; `GET {id}` chi tiết; `POST` trả `201 Created` + `Location`; `PUT`; `DELETE`). Validate `ISBN` khớp chuẩn ISBN-10/13 trong `docs/integration.md`, bắt buộc `authorIds` không rỗng, và xác minh **toàn bộ** `authorIds`, `categoryId`, `publisherId` tồn tại trong DB trước khi lưu (không tồn tại -> `400 Bad Request`, không bỏ qua âm thầm).
   - [ ] TV1-P4-T2: Tạo API quản lý `Authors`, `Publishers`, `Categories` (full CRUD `GET`/`POST`/`PUT`/`DELETE`, `POST` trả `201 Created`) và `Copies` (`GET /api/books/{bookId}/copies`, `POST /api/books/{bookId}/copies` trả `201 Created`, `PUT /api/copies/{id}/status` **chặn `409 Conflict`** nếu bản sao đang có `Loan` mở hoặc giữ chỗ `ReadyForPickup`, và từ chối gán thủ công `Loaned`/`Reserved`).
   - [ ] TV1-P4-T3: Tạo `ReadersController` (`GET`, `GET {id}`, `POST` trả `201 Created` + `Location`, `PUT /api/readers/{id}`, `DELETE /api/readers/{id}` chặn `409` nếu còn loan mở/penalty `Unpaid`, `POST /api/readers/{id}/memberships` trả `201 Created`). Toàn bộ Request DTO có `[Required]` / `[MaxLength]` / `[StringLength]` khớp cột Entity.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `Controllers/BooksController.cs`, `Controllers/CopiesController.cs`, `Controllers/CatalogMetaController.cs`, `Controllers/ReadersController.cs`
   - `Services/BookService.cs`, `Services/ReaderService.cs`
   - `DTOs/BookDtos.cs`, `DTOs/ReaderDtos.cs`, `DTOs/PagedResult.cs`
5. **Các bước thực hiện:** Viết DTOs, Services với LINQ phân trang/lọc/sắp xếp, và Controllers.
6. **Output:** Nhóm API danh mục & độc giả khớp `docs/api-contract.md`.
7. **Acceptance criteria:**
   - [ ] Search, filter, sort, pagination trả đúng cấu trúc `PagedResult`.
   - [ ] Mọi `POST` tạo mới trả `201 Created` kèm `Location` header; đủ `PUT`/`DELETE` cho Book, Reader và reference CRUD.
   - [ ] Trùng `ISBN` hoặc `CopyCode` trả `409 Conflict`; `PUT /api/copies/{id}/status` trên bản sao đang mượn hoặc giữ chỗ `ReadyForPickup` trả `409`.
   - [ ] `POST /api/books` với `ISBN` sai (`1234`) hoặc `authorIds` không tồn tại trả `400 Bad Request`; input vượt `MaxLength` (ví dụ `Reader.FullName` 151 ký tự) trả `400`, không bao giờ `500`.
8. **Cách kiểm thử:** Kiểm tra từng endpoint CRUD và trường hợp trùng khóa trên Swagger.
9. **Dependencies hoặc blockers:** TV3 chờ các API này để tích hợp màn hình Catalogue & Readers.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 5 – Lending, Return, Renewal & Reservation

1. **Mục tiêu:** Triển khai đầy đủ luồng nghiệp vụ mượn, trả, gia hạn, đặt trước theo hàng đợi FIFO và lưu `LoanStatusHistory`.
2. **Điều kiện tiên quyết:** TV1 Phase 4 `DONE` và nhóm chốt các tham số số học (giới hạn mượn, số ngày mượn, số lần gia hạn).
3. **Checklist nhiệm vụ:**
   - [ ] TV1-P5-T1: Tạo `LoansController` & `LoanService` (`POST /api/loans` trả `201 Created` + `Location`): bảo vệ đồng thời thực sự trong transaction bằng cách khóa hàng `Reader` (`SELECT Id FROM Readers WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ReaderId`) trước khi kiểm tra `Membership Active`, phạt `Unpaid`, và `openLoans < MaxBorrowLimit`; sau đó thực hiện atomic conditional `UPDATE Copies SET Status = 'Loaned' WHERE Id = @CopyId AND Status = @ExpectedStatus` (`affectedRows == 1`) + Filtered Unique Index `IX_Loans_CopyId_Open` rồi mới tạo `Loan` + `LoanStatusHistory`.
   - [ ] TV1-P5-T2: Triển khai `POST /api/loans/{id}/return` trong transaction (cập nhật atomic `Loan.Status -> Returned` chống trả 2 lần, tạo `Return`; nếu trễ hạn ghi nhận transition `Active/Renewed -> Overdue` rồi `Overdue -> Returned` theo phương án chốt của nhóm và gọi `PenaltyService`; kiểm tra lazy expiration các `Reservation` quá `HoldExpiresAt`; nếu có `Pending` đầu FIFO thì gắn `ReservedCopyId = Copy.Id`, `Status = ReadyForPickup` và giữ `Copy.Status = Reserved`; ngược lại `Copy.Status = Available`).
   - [ ] TV1-P5-T3: Triển khai `POST /api/loans/{id}/renew` gắn tường minh `[Authorize(Roles = "Administrator,Librarian,Reader")]` + ownership (`LibraryManager` nhận `403`); chặn nếu quá hạn, có `Reservation` `Pending`/`ReadyForPickup` của độc giả khác hoặc vượt số lần gia hạn tối đa; cập nhật `Loan.Status -> Renewed`, ghi `Renewal` và `LoanStatusHistory`.
   - [ ] TV1-P5-T4: Triển khai `ReservationsController` (tạo đặt trước FIFO `201 Created`; `DELETE /api/reservations/{id}` trong transaction — nếu hủy bản ghi đang `ReadyForPickup`, phải chuyển `ReservedCopyId` cho `Reservation` `Pending` kế tiếp với `HoldExpiresAt` mới hoặc trả `Copy.Status -> Available` nếu hàng đợi rỗng; kiểm tra ownership của `Reader`).
4. **Files cần tạo hoặc chỉnh sửa:**
   - `Controllers/LoansController.cs`, `Controllers/ReservationsController.cs`
   - `Services/LoanService.cs`, `Services/ReservationService.cs`
   - `DTOs/LoanDtos.cs`, `DTOs/ReservationDtos.cs`
5. **Các bước thực hiện:** Cài đặt business rules trong `LoanService` kết hợp transaction, row lock (`UPDLOCK, HOLDLOCK`), atomic conditional update và filtered unique index (lưu ý: chỉ bọc read-check-write vào transaction `READ COMMITTED` mặc định là không đủ chống race).
6. **Output:** Quy trình multi-step workflow có status history hoạt động chuẩn xác và an toàn khi request đồng thời.
7. **Acceptance criteria:**
   - [ ] Không thể mượn quá giới hạn hoặc mượn bản sao đang được giữ cho người khác.
   - [ ] Chạy đồng thời (concurrent) 2 request mượn cùng 1 `Copy` -> chỉ 1 `201` và 1 `409`; chạy đồng thời 2 request mượn 2 bản sao khác nhau khi độc giả còn đúng 1 slot hạn mức -> chỉ 1 `201` và 1 `409`.
   - [ ] Hủy `Reservation` `ReadyForPickup` giải phóng bản sao sang `Available` hoặc chuyển người `Pending` kế tiếp (không kẹt `Reserved`).
   - [ ] Không thể gia hạn khi quá hạn hoặc khi có người đang đặt trước; `LibraryManager` gọi `/renew` nhận `403`.
   - [ ] `GET /api/loans/{id}` trả đầy đủ `statusHistory`.
8. **Cách kiểm thử:** Viết unit/integration tests cho từng rule mượn, trả, gia hạn, hàng đợi, **kèm test chạy đồng thời (parallel tasks/barrier)** chứng minh không trùng phiếu và không vượt hạn mức.
9. **Dependencies hoặc blockers:** Chờ nhóm xác nhận giá trị tham số mặc định.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 6 – Overdue, Penalty & Payment

1. **Mục tiêu:** Xử lý quá hạn, tự động tính tiền phạt khi trả trễ (hoặc đồng bộ trạng thái quá hạn), thu tiền phạt (`Payment`) và miễn phạt (`Waive`).
2. **Điều kiện tiên quyết:** TV1 Phase 5 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV1-P6-T1: Tạo `PenaltyService` sở hữu logic tính & tạo phạt quá hạn (`CalculateAndCreateOverduePenaltyAsync`: `(ReturnDate.Date - DueDate.Date).Days * DailyFineRate`) để `LoansController.Return` gọi dùng chung, đồng bộ trạng thái `Overdue` động khi truy vấn (`DueDate < DateTime.UtcNow && Return == null`) và ghi 1 lần `Active/Renewed -> Overdue` vào `LoanStatusHistory` khi trả trễ (theo lựa chọn đã chốt của nhóm).
   - [ ] TV1-P6-T2: Tạo `PenaltiesController` (`GET /api/penalties`, `POST /api/penalties/{id}/pay`, `POST /api/penalties/{id}/waive`); cài đặt `Pay` và `Waive` trong transaction với **cập nhật atomic có điều kiện** (`UPDATE Penalties SET Status = 'Paid' WHERE Id = @Id AND Status = 'Unpaid'`, tương tự cho `Waived`), kiểm tra `affectedRows == 1` trước khi chèn `Payment` (từ chối `409 Conflict` nếu đã thu/miễn; theo đề xuất full-payment-only, từ chối `400` nếu `paidAmount != penalty.Amount`).
   - [ ] TV1-P6-T3: Đảm bảo chỉ `LibraryManager` hoặc `Administrator` được `Waive`, bắt buộc có lý do.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `Controllers/PenaltiesController.cs`
   - `Services/PenaltyService.cs`
   - `DTOs/PenaltyDtos.cs`
5. **Các bước thực hiện:** Tích hợp sinh `Penalty` trong luồng `Return`, cài đặt `Pay` (atomic + tạo `Payment`) và `Waive`.
6. **Output:** API quản lý tiền phạt, thanh toán và miễn phạt hoàn chỉnh.
7. **Acceptance criteria:**
   - [ ] Trả trễ tạo đúng số tiền phạt theo công thức.
   - [ ] Gửi đồng thời 2 request `POST /api/penalties/{id}/pay` cho cùng 1 khoản phạt -> đúng 1 `200 OK`, 1 `409 Conflict`, DB chỉ có duy nhất 1 `Payment`; trả thiếu/thừa (nếu giữ full-payment-only) nhận `400`.
   - [ ] `Reader` hoặc `Librarian` gọi `/waive` nhận `403 Forbidden`.
8. **Cách kiểm thử:** Tạo loan quá hạn (hoặc seed dữ liệu quá hạn), gọi `/return`, kiểm tra `/penalties`, test đồng thời `/pay` và test `/waive`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 7 – Validation, Seed Data & Backend Verification

1. **Mục tiêu:** Hoàn thiện server-side validation, tạo Seed Data phong phú đủ cho mọi báo cáo và 4 demo accounts, chạy kiểm thử toàn bộ Backend.
2. **Điều kiện tiên quyết:** TV1 Phase 6 `DONE`; phối hợp TV2 về dữ liệu mẫu phục vụ 7 chỉ số báo cáo.
3. **Checklist nhiệm vụ:**
   - [ ] TV1-P7-T1: Rà soát Data Annotations (`[Required]`, `[MaxLength]`, `[Range]`) & server-side validation cho tất cả DTOs khớp 100% độ dài Entity để không bao giờ rò lỗi SQL truncation `500`.
   - [ ] TV1-P7-T2: Tạo `DbInitializer` / `SeedData.cs` với 4 demo accounts (`admin`, `librarian`, `manager`, `reader1` — công khai mật khẩu demo rõ ràng), >= 10 đầu sách, >= 20 bản sao (đủ `Available`, `Loaned`, `Reserved`, `Damaged`, `Lost`, `Inactive`), dữ liệu mượn/trả rải nhiều tháng khớp bảng mẫu trong `docs/integration.md`, sách inactive, phiếu quá hạn và tiền phạt; kiểm tra **nhất quán nội bộ Seed Data** (`Renewal.NewDueDate` của lần gia hạn cuối == `Loan.DueDate`, `Loan.RenewalCount` == số `Renewal`, `Loan.Status` khớp `LoanStatusHistory` cuối, `Copy.Status` khớp `Loan`/`Reservation` mở).
   - [ ] TV1-P7-T3: Viết unit/integration tests cho các business rules cốt lõi, concurrency tests (double-loan, borrow-limit, double-pay), state-invariant tests (`Copy`/`Reservation`) và boundary `MaxLength` trong `tests/LibraryManagement.Tests/`.
   - [ ] TV1-P7-T4: Chạy `dotnet test` và xác nhận xanh toàn bộ trước khi báo TV2 kích hoạt CI Backend.
   - [ ] TV1-P7-T5: Ghi nhận đầy đủ nhật ký sử dụng AI của TV1 vào `AI-Usage/` cho các hạng mục bắt buộc của SSI-02 (`catalogue`, `search`, `overdue logic`) và lập danh sách thông tin đăng nhập 4 demo accounts cho nhóm/giảng viên.
4. **Files cần tạo hoặc chỉnh sửa:**
   - `src/Backend/LibraryManagement.Api/Data/SeedData.cs`
   - `tests/LibraryManagement.Tests/*.cs`
5. **Các bước thực hiện:** Viết `SeedData` idempotent (chỉ seed khi DB trống), chạy migration + seed + `dotnet test`.
6. **Output:** Backend hoàn chỉnh, có sẵn dữ liệu demo và test suite.
7. **Acceptance criteria:**
   - [ ] Khởi động API trên DB sạch áp dụng EF Core Migrations (có `__EFMigrationsHistory`), tự tạo dữ liệu seed nhất quán và 4 demo accounts.
   - [ ] `dotnet test` (bao gồm concurrency & invariant tests) pass 100%.
8. **Cách kiểm thử:** Xóa/reset DB thử, chạy `dotnet run` và `dotnet test`.
9. **Dependencies hoặc blockers:** Phối hợp TV2 cho dữ liệu test báo cáo.
10. **Trạng thái hoàn thành:** `TODO`

---

## Overall Completion Checklist (TV1)

- [ ] Phase 1 – Backend Setup & Architecture (`TODO`)
- [ ] Phase 2 – Database, Entities & EF Core (`TODO`)
- [ ] Phase 3 – Authentication & Authorization (`TODO`)
- [ ] Phase 4 – Catalogue, Copy & Reader CRUD APIs (`TODO`)
- [ ] Phase 5 – Lending, Return, Renewal & Reservation (`TODO`)
- [ ] Phase 6 – Overdue, Penalty & Payment (`TODO`)
- [ ] Phase 7 – Validation, Seed Data & Backend Verification (`TODO`)
- [ ] Tất cả deliverables của TV1 đã được TV4 kiểm thử và đối chiếu với `docs/api-contract.md`.
