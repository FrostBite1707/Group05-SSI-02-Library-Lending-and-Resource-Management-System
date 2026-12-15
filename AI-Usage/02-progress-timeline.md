# 02 — Progress Timeline (Section VIII) — Phần đóng góp của TV1

Mỗi mục sử dụng AI đáng kể của **TV1** (**Claude Sonnet 5.5** và **Antigravity / Gemini 4.0 Hydrogen**) được ghi theo **đúng 8 trường chuẩn Section VIII** để phục vụ theo dõi tiến trình và tổng hợp vào Final Report (phục vụ Pull Request gộp vào `AI-Usage/02-progress-timeline.md`).

---

## `AI-002` — Thiết kế Lược đồ Cơ sở dữ liệu bằng Claude (`2026-12-04`, `TV1`)

- **Initial state:** Nhóm đã có tài liệu yêu cầu đề tài SSI-02 (`Software Systems Integration Final Test Requirements.docx`), chưa có bản thiết kế bảng, kiểu dữ liệu, ràng buộc toàn vẹn và ma trận quan hệ chi tiết để bắt đầu code EF Core.
- **AI action:** Gửi yêu cầu đầy đủ của đề tài SSI-02 cho `Claude Sonnet 5.5` (lượt `PromptID = 1`, phase `Database design`) để đề xuất danh sách bảng, mô tả cột, kiểu dữ liệu, ràng buộc (`PK`, `FK`, `UQ`, `NN`, `CHECK`), quan hệ giữa các bảng và các giả định thiết kế.
- **AI output:** Tài liệu `Database Design.docx` mô tả thiết kế 19 bảng (17 bảng chi tiết `1.1`–`1.17`: `roles`, `users`, `publishers`, `authors`, `categories`, `books`, `book_authors`, `copies`, `membership_types`, `readers`, `memberships`, `loans`, `returns`, `renewals`, `reservations`, `penalties`, `payments`), bảng 22 quan hệ, mục 3 giải thích cách schema hỗ trợ business rules & 6 nhóm báo cáo, và 13 giả định ở mục 4.
- **Human evaluation:** TV1 kiểm tra kỹ tài liệu `Database Design.docx` và phát hiện 3 điểm cần chỉnh/lưu ý: (1) Claude viết theo cú pháp PostgreSQL (`isbn ~ '^[0-9]{13}$'`, `loan_date::date`, `WHERE status = 'ACTIVE'`), cần chuyển đổi sang T-SQL vì backend dùng SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`); (2) Phần mở đầu nêu 19 bảng và quan hệ #22 nhắc tới `xml_import_logs`, `ai_usage_logs`, nhưng Claude lại bỏ sót chi tiết mục `1.18` và `1.19`; (3) Ở Mục 4 (Assumptions, gạch đầu dòng #4), Claude viết nhầm endpoint tính phạt là `GET /penalties/calculate` (thay đổi dữ liệu phải là `POST`).
- **Decision:** `Modified` — Chấp nhận cấu trúc 17 bảng lõi, 22 quan hệ và các giả định nghiệp vụ (tách `books` vs `copies`, `loans` vs `returns`, 1 `ACTIVE` membership/reader, derived overdue); điều chỉnh sang SQL Server khi code EF Core, đính chính endpoint tính phạt thành `POST /penalties/calculate` ở bước DTO/API, và để 2 bảng log XML/AI chờ TV2/TV4 chốt schema.
- **Implementation:** Lưu bản thiết kế tại `Database Design.docx` và làm đầu vào trực tiếp cho lượt `AI-003` sinh C# entities & `LibraryDbContext`.
- **Verification:** `Passed (Schema & Rule Review)` / `Pending (Live SQL Server Migration)` — Đối chiếu thủ công 17 bảng và 22 quan hệ khớp với yêu cầu SSI-02; xem `05-human-verification.md#AI-002`.
- **Reflection:** Dùng Claude để thiết kế schema trước khi sinh code C# giúp thống nhất tên cột, ràng buộc và business rules rõ ràng, nhưng vẫn bắt buộc phải đối chiếu DBMS mục tiêu và rà soát sai sót bỏ sót bảng/sai HTTP method trong văn bản AI sinh ra.

---

## `AI-003` — Chuyển đổi Database Design thành C# Entities & `LibraryDbContext` (`2026-12-04`, `TV1`)

- **Initial state:** Project `LibraryManagement` (.NET 10, `Microsoft.EntityFrameworkCore.SqlServer` 10.0.0) mới chỉ có 3 class rỗng (`Models/Book.cs`, `Models/Category.cs`, `Models/User.cs`), chưa có enums, chưa có 14 entity còn lại và chưa có `LibraryDbContext`.
- **AI action:** Đưa nội dung 17 bảng và 22 quan hệ từ `Database Design.docx` vào `Antigravity / Gemini 4.0 Hydrogen` (lượt `PromptID = 2`, phase `Database Implementation`) để sinh toàn bộ C# entity classes và cấu hình EF Core `DbContext`.
- **AI output:** 17 entity classes trong `Models/` có Data Annotations (`[Table]`, `[Key]`, `[Column]`, `[MaxLength]`, `[Range]`, `[RegularExpression]`, `[ForeignKey]`), `Models/Enums.cs` (9 enums trạng thái/phương thức), và `Data/LibraryDbContext.cs` cấu hình composite key `book_authors`, enum-to-string conversions, check constraints, filtered unique indexes và delete behaviors.
- **Human evaluation:** TV1 rà soát đối chiếu với provider SQL Server của dự án: (1) Chuyển các `CHECK` PostgreSQL (`~`, `::date`) sang T-SQL `LIKE` / `NOT LIKE` và `CAST([loan_date] AS DATE)`; (2) Cấu hình `.HasFilter(...)` cho partial unique indexes (`memberships`, `loans`, `reservations`) và các cột unique nullable (`readers.user_id`, `loans.reservation_id`, `payments.reference_no`); (3) Đặt `DeleteBehavior.Restrict` cho các FK hội tụ (giữ `Cascade` cho `book_authors -> books`) tránh lỗi multiple cascade paths; (4) Không tự đoán cột cho `xml_import_logs` và `ai_usage_logs` chưa có schema.
- **Decision:** `Modified` — Chấp nhận 17 entity và điều chỉnh toàn bộ ràng buộc trong `LibraryDbContext` tương thích T-SQL / SQL Server.
- **Implementation:** Cập nhật `Models/Book.cs`, `Models/Category.cs`, `Models/User.cs`; tạo `Models/Enums.cs`, `Models/Role.cs`, `Models/Publisher.cs`, `Models/Author.cs`, `Models/BookAuthor.cs`, `Models/Copy.cs`, `Models/MembershipType.cs`, `Models/Reader.cs`, `Models/Membership.cs`, `Models/Loan.cs`, `Models/Return.cs`, `Models/Renewal.cs`, `Models/Reservation.cs`, `Models/Penalty.cs`, `Models/Payment.cs`, và `Data/LibraryDbContext.cs`.
- **Verification:** `Passed (Build)` / `Pending (Live SQL Server Migration)` — Chạy `dotnet build` ngày `2026-12-04` đạt `Build succeeded`, `0 Error(s)` (4 cảnh báo NuGet có sẵn `NU1902`/`NU1903`). Chi tiết tại `05-human-verification.md#AI-003`.
- **Reflection:** Việc chuyển đổi schema PostgreSQL sang EF Core SQL Server đòi hỏi kiểm tra kỹ các khác biệt về filtered unique index với cột `NULL` và quy tắc multiple cascade paths của SQL Server.

---

## `AI-004` — Thiết kế Bộ DTO & Hợp đồng API bằng Claude (`2026-12-04`, `TV1`)

- **Initial state:** Đã có `Database Design.docx` nhưng chưa có thiết kế chi tiết cho từng Request/Response DTO, quy tắc ẩn trường nhạy cảm, phân biệt DTO chi tiết vs danh sách, hay ma trận phân quyền theo 4 roles.
- **AI action:** Sử dụng `Claude Sonnet 5.5` (lượt `PromptID = 3`, phase `DTO design`) để thiết kế đặc tả DTO cho toàn bộ hệ thống (Sections 0–14).
- **AI output:** Tài liệu DTO Design gồm: Section 0 (6 nguyên tắc thiết kế), Section 1 (Common/Paged/Error/Summary DTOs), Sections 2–9 (Auth/Users, Catalogue, Copies, Readers/Memberships, Loans, Returns, Reservations, Penalties/Payments), Section 10 (7 Dashboard/Report DTOs), Section 13 (Role access summary), Section 14 (8 Assumptions), đồng thời sửa phương thức tính phạt thành `POST /penalties/calculate`.
- **Human evaluation:** TV1 rà soát phát hiện: (1) Đánh số mục trong tài liệu nhảy từ Section 10 sang Section 13 (bỏ qua Section 11–12 XML import/export và AI logs — phù hợp vì mảng đó thuộc TV2/TV4); (2) Cần làm rõ trường hợp `POST /returns` vs `POST /loans/{loanId}/return` để tránh trùng lặp DTO khi cài đặt C#; (3) Nguyên văn prompt gửi cho Claude ở lượt này chưa được dán lại vào ô Content của `prompt log.docx`.
- **Decision:** `Modified` — Chấp nhận cấu trúc DTO và ma trận phân quyền Section 13; đánh dấu cần lưu bổ sung prompt gốc trong `03-prompt-log.md` nếu còn lịch sử chat Claude, và tinh chỉnh chi tiết kỹ thuật khi sang bước code C# (`AI-005`).
- **Implementation:** Bản thiết kế DTO Sections 0–14 dùng làm đầu vào trực tiếp cho lượt `AI-005`.
- **Verification:** `Passed (Design Review)` — Rà soát khớp 100% với 17 bảng trong `Database Design.docx` và 4 roles của SSI-02; xem `05-human-verification.md#AI-004`.
- **Reflection:** Thiết kế DTO tách riêng ở bước trung gian với Claude giúp ngăn ngừa lỗi lộ `password_hash`, ngăn client truyền `due_date`/`issued_by`, và định hình sẵn `ErrorResponse` chuẩn trước khi viết code.

---

## `AI-005` — Triển khai DTOs & Custom Validation Attributes (`2026-12-04`, `TV1`)

- **Initial state:** Thư mục `DTOs/` đang trống; chưa có Request/Response/Search/Dashboard DTOs hay custom validation cho ISBN-13 checksum và password complexity.
- **AI action:** Đưa đặc tả DTO Design từ `AI-004` vào `Antigravity / Gemini 4.0 Hydrogen` (lượt `PromptID = 4`, phase `DTO implementation`) để sinh toàn bộ DTO classes và validation attributes trong `DTOs/`.
- **AI output:** 11 file trong `DTOs/` (`ValidationAttributes.cs`, `CommonDtos.cs`, `AuthAndUserDtos.cs`, `CatalogueDtos.cs`, `CopyDtos.cs`, `ReaderAndMembershipDtos.cs`, `LoanDtos.cs`, `ReturnDtos.cs`, `ReservationDtos.cs`, `PenaltyAndPaymentDtos.cs`, `DashboardDtos.cs`) và cập nhật `Models/Enums.cs`.
- **Human evaluation:** TV1 kiểm tra: bổ sung `RoleName`, `RenewBlockReason` và `[JsonConverter(typeof(JsonStringEnumConverter))]` vào `Models/Enums.cs` để JSON serialize đúng dạng chuỗi uppercase; cho phép `ReturnLoanRequest` nhận tùy chọn `LoanId`/`CopyCode` để dùng chung cho cả `POST /loans/{loanId}/return` và `POST /returns`; tách `CreatePaymentResponse : PaymentResponse` để giữ sạch `PenaltyResponse.Payments`; cài đặt `Isbn13Attribute` kiểm tra cả checksum modulo-10.
- **Decision:** `Modified` — Chấp nhận bộ DTO và bổ sung cấu trúc enum JSON serialization + kế thừa `CreatePaymentResponse`/`ReturnLoanRequest`.
- **Implementation:** Tạo 11 file trong `DTOs/` và cập nhật `Models/Enums.cs`.
- **Verification:** `Passed (Build)` / `Pending (Runtime Swagger & Validation Tests)` — Chạy `dotnet build` ngày `2026-12-04` đạt `Build succeeded`, `0 Error(s)`. Chi tiết tại `05-human-verification.md#AI-005`.
- **Reflection:** Đóng gói các quy tắc phức tạp (ISBN-13 checksum, password complexity, kiểm tra ngày) vào `ValidationAttribute` giúp tái sử dụng nhất quán giữa nhiều DTO mà không lặp logic trong controller.

---

## `AI-006` — Triển khai CRUD API, Business Services, RBAC & Exception Handling (`2026-12-04`, `TV1`)

- **Initial state:** Project mới chỉ có `WeatherForecastController.cs` mẫu và `Program.cs` mặc định; chưa có xác thực JWT, chưa có phân quyền 4 roles, chưa có service nghiệp vụ, chưa có global exception handling hay các CRUD/Report controllers.
- **AI action:** Cài package `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.0`; xây dựng tầng Exceptions, Middleware, Auth/JWT, Services (`ReaderService`, `CirculationService`, `DashboardService`), `DbSeeder`, 14 API Controllers và cấu hình `Program.cs` + `appsettings.json` với `Antigravity / Gemini 4.0 Hydrogen`.
- **AI output:** Toàn bộ 14 controllers (`/auth`, `/users`, `/publishers`, `/authors`, `/categories`, `/books`, `/copies`, `/membership-types`, `/readers`, `/loans`, `/returns`, `/reservations`, `/penalties`, `/dashboard`), global `ExceptionHandlingMiddleware`, `InvalidModelStateResponseFactory`, JWT Bearer authentication/authorization, và Swagger/OpenAPI.
- **Human evaluation:** TV1 phát hiện: (1) Lần build 1 gặp lỗi `CS1061` tại `Program.cs:122` do `ActionContext` không có `Request` trực tiếp (sửa thành `context.HttpContext.Request.Path.Value`); (2) Xác minh các quy tắc chặn gia hạn (`RENEWAL_BLOCKED_OVERDUE`, `MAX_RENEWALS_REACHED`, `RENEWAL_BLOCKED_RESERVED`), gán `READY` cho hàng đợi reservation khi trả sách `GOOD`, kiểm tra cycle danh mục; (3) Tách quyền dashboard `LIBRARIAN` (operational) vs `LIBRARY_MANAGER`/`ADMINISTRATOR` (analytics) và tách secrets khi deploy.
- **Decision:** `Modified` — Sửa lỗi `CS1061` ở `Program.cs`, chuẩn hóa `ErrorResponse` cho cả `401`/`403` JWT events và `400` validation errors, hoàn thiện RBAC.
- **Implementation:** Cập nhật `LibraryManagement.csproj`, `Program.cs`, `appsettings.json`; tạo `Exceptions/ApiException.cs`, `Middleware/ExceptionHandlingMiddleware.cs`, `Services/*.cs`, `Data/DbSeeder.cs`, và 14 controllers trong `Controllers/`. Đã commit lên nhánh `backend` (`9e5d8ad`).
- **Verification:** `Passed (Build)` / `Pending (Live SQL Server & Endpoint Tests)` — Sau khi sửa `Program.cs:122`, chạy `dotnet build` đạt `Build succeeded`, `0 Error(s)`. Chi tiết tại `05-human-verification.md#AI-006`.
- **Reflection:** AI tăng tốc dựng 14 controllers và 3 services phức tạp, nhưng vẫn cần con người phát hiện lỗi API của framework (`ActionContext.HttpContext`) và kiểm tra kỹ transaction/RBAC.

---

## `AI-007` — Bổ sung API Đăng ký Tài khoản Công khai `POST /auth/register` (`2026-12-05`, `TV1`)

- **Initial state:** `AuthController` mới có `POST /auth/login` và `GET /auth/me`; chưa có endpoint công khai để người dùng tự đăng ký tài khoản `READER`.
- **AI action:** Thêm `RegisterAccountRequest` vào `DTOs/AuthAndUserDtos.cs`, bổ sung `RegisterAccountAsync` vào `Services/ReaderService.cs`, và thêm action `POST /auth/register` vào `Controllers/AuthController.cs` bằng `Antigravity / Gemini 4.0 Hydrogen`.
- **AI output:** Endpoint `[AllowAnonymous] POST /auth/register` trả về `201 Created` kèm `LoginResponse` (JWT chứa `reader_id` và `UserResponse`), trả về `400` nếu sai validation hoặc `409` nếu trùng username/email.
- **Human evaluation:** TV1 kiểm tra an toàn bảo mật: `RegisterAccountRequest` không nhận `RoleName`, backend luôn ép role `READER` để chống leo thang đặc quyền; nếu thủ thư đã tạo hồ sơ `Reader` cùng email chưa có login (`UserId == null`) thì tự động liên kết thay vì tạo trùng; không tự cấp `Membership` trả phí miễn phí.
- **Decision:** `Accepted` — Chấp nhận thiết kế và mã nguồn sau khi rà soát bảo mật và biên dịch thành công.
- **Implementation:** Chỉnh sửa `DTOs/AuthAndUserDtos.cs`, `Services/ReaderService.cs`, và `Controllers/AuthController.cs`.
- **Verification:** `Passed (Build)` / `Pending (Runtime HTTP Test)` — Chạy `dotnet build` ngày `2026-12-05` đạt `Build succeeded`, `0 Error(s)`. Chi tiết tại `05-human-verification.md#AI-007`.
- **Reflection:** Tái sử dụng `ReaderService.GenerateUniqueCardNumberAsync` giúp tránh lặp logic sinh mã thẻ và giữ đồng bộ giữa luồng đăng ký tại quầy và tự đăng ký online.

---

## `AI-008` — Lọc CSV `google_books_dataset.csv` theo `Book.cs`, Seed Dữ liệu & Kiểm chứng `GET /books` (`2026-12-15`, `TV1`)

- **Initial state:** Trong dự án đã có file `google_books_dataset.csv` (21 cột, 15.147 dòng, ~15,3 MB) chứa nhiều trường dư thừa so với `Models/Book.cs` và các dòng thiếu `isbn_13`, thiếu năm xuất bản hoặc sai định dạng; bảng `books`, `publishers`, `categories`, `authors`, `book_authors` trong `LibraryManagementDb` trên LocalDB đều đang có `0` bản ghi.
- **AI action:** Đối chiếu từng trường của `Models/Book.cs` và `Controllers/BooksController.cs` với `google_books_dataset.csv`; chạy script Python lọc bỏ 11 cột không cần thiết và làm sạch các dòng không hợp lệ; bổ sung logic `SeedBooksFromCsvAsync` vào `Data/DbSeeder.cs` (kèm cấu hình copy CSV trong `LibraryManagement.csproj`); khởi chạy ứng dụng để seed vào SQL Server LocalDB và gọi kiểm thử `POST /auth/login`, `GET /books?page=0&size=5`, `GET /books/1614` bằng `Antigravity / Gemini 4.0 Hydrogen`.
- **AI output:**
  - File `google_books_dataset.csv` được lọc còn 10 cột (`isbn`, `title`, `subtitle`, `publisher`, `categories`, `publication_year`, `language`, `page_count`, `description`, `authors`) và `7.300` dòng hợp lệ (~8,46 MB).
  - `Data/DbSeeder.cs` đọc CSV qua `TextFieldParser`, upsert `Publisher`/`Category`/`Author` (so khớp không phân biệt hoa/thường `OrdinalIgnoreCase`), chèn `Book` + `BookAuthor` theo batch 500 bản ghi trong transaction với `AutoDetectChangesEnabled = false`.
- **Human evaluation:** TV1 rà soát các ràng buộc thực tế của SQL Server & `Book.cs`: (1) Loại bỏ `book_id` chuỗi Google Books vì `Book.BookId` là `long` identity tự tăng; (2) Xử lý 809 dòng có `page_count = 0.0` thành `null` để không vi phạm check constraint `CK_books_page_count` (`> 0` hoặc `NULL`); (3) Chuẩn hóa case-insensitive cho `publisher`, `categories`, `authors` để tránh lỗi unique index trên SQL Server collation; (4) Xác nhận `GET /books` yêu cầu JWT (`[Authorize]`) và trả về đầy đủ danh sách cùng chi tiết sách.
- **Decision:** `Accepted` — Chấp nhận file CSV đã lọc, cơ chế seed idempotent trong `DbSeeder.cs` và kết quả kiểm chứng thực tế trên LocalDB & HTTP API.
- **Implementation:** Cập nhật `google_books_dataset.csv`, `Data/DbSeeder.cs`, `LibraryManagement.csproj`.
- **Verification:** `Passed (Build, Live SQL Server Seeding & Runtime GET /books API Test)` — `sqlcmd` xác nhận `7.300` books, `1.526` publishers, `404` categories, `8.072` authors, `10.314` book_authors; `GET /books?page=0&size=5` trả `totalItems: 7300`. Chi tiết tại `05-human-verification.md#AI-008`.
- **Reflection:** Phân tích dữ liệu CSV trước khi nạp (kiểm tra null, `page_count = 0.0`, trùng lặp hoa/thường và giới hạn độ dài cột) giúp tránh lỗi constraint khi chạy migration/seeding hàng loạt trên SQL Server.
