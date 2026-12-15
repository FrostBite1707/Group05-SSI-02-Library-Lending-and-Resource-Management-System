# 05 — Human Verification — Phần đóng góp của TV1

Lưu bằng chứng kiểm chứng thực tế do **TV1** thực hiện sau khi sử dụng hoặc chỉnh sửa output từ AI (phục vụ Pull Request gộp vào `AI-Usage/05-human-verification.md`). **Chỉ ghi kết quả đã chạy và quan sát trực tiếp.**

---

## `AI-002` — Kiểm chứng Thiết kế Database từ Claude (`2026-12-04`, `TV1`)

- **Trạng thái hiện tại:** `Passed (Schema & Rule Review)` | `Pending (Live SQL Server Migration)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Đọc & đối chiếu trực tiếp tài liệu `Database Design.docx` và `prompt log.docx`:**
     - Xác nhận đủ 17 bảng (`1.1 roles` .. `1.17 payments`), 22 quan hệ (`1`..`22`), Section 3 (Business rules & Reports) và Section 4 (13 Assumptions).
     - Ghi nhận thực tế các điểm không khớp cần sửa trước khi triển khai: thiếu mục `1.18`/`1.19` (`xml_import_logs`, `ai_usage_logs`), cú pháp PostgreSQL (`~`, `::date`, `CURRENT_DATE`), và `GET /penalties/calculate` ở Assumption #4.

---

## `AI-002` — Kiểm chứng chuyển đổi tài liệu & Build Tuần 1 ASP.NET Core MVC (`2026-12-11`, `TV3`)

- **Trạng thái hiện tại:** `Passed` (Build & kiểm tra nhất quán tài liệu) / `Pending` (Runtime E2E & responsive `390x844`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra nhất quán tài liệu (`rg -n -i "(react|vite|npm|node)" plans/TV3-FRONTEND.md src/Frontend/README.md docs/architecture.md docs/api-contract.md`):** Không còn hướng dẫn cài/chạy React, Vite hay npm trong kế hoạch và đặc tả Frontend.
  2. **Kiểm tra SDK (`dotnet --version`):** Trả về `8.0.133` sau khi cài `dotnet-sdk-8.0`.
  3. **Kiểm tra Release build (`dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore`):** Exited `0` — `Build succeeded. 0 Warning(s), 0 Error(s)`, xuất ra `bin/Release/net8.0/LibraryManagement.Web.dll`.
  4. **Kiểm tra Git (`git status -s` & `git log -n 6 --oneline`):** Toàn bộ 6 bước được commit sạch thành `e2a978e`..`dd41ef9` trên nhánh `feat/tv3-mvc-setup`, `git status` sạch, không commit `.env` hay `bin/`/`obj/`.

---

## `AI-003` — Kiểm chứng Build & Publish Phase 3–7 (`2026-12-14`, `TV3`)

- **Trạng thái hiện tại:** `Passed` (Build & Release Publish) / `Pending` (Runtime E2E & Deployed URL)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra Build Phase 3–6 (`dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`):** Exited `0` — `0 Warning(s), 0 Error(s)`.
  2. **Kiểm tra Release Publish (`dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release`):** Exited `0` — `0 Warning(s), 0 Error(s)`, gói publish tạo sạch tại `bin/Release/net8.0/publish/`.
  3. **Kiểm tra cấu hình & bảo mật:** `appsettings.Production.json` không chứa `localhost` hay secrets; `Program.cs` cấu hình `ForwardedHeadersOptions` và fail-fast nếu thiếu `ApiSettings:BaseUrl`.

---

## `AI-004` — Kiểm chứng Kịch bản Kiểm thử Thủ công Runtime (`2026-12-15`, `TV3`)

- **Trạng thái hiện tại:** `Pending` *(Đã hoàn tất kịch bản checklist; chờ Backend API chạy để thực thi và điền kết quả thực tế)*
- **Lệnh / Thao tác dự kiến chạy:**
  - Khởi chạy `LibraryManagement.Web` với `ApiSettings__BaseUrl` trỏ tới Backend API và thực thi lần lượt 6 nhóm kiểm thử (`401`, RBAC 4 roles, CRUD & Workflow, XML Import/Export, Dashboard/Drill-down/Export, Responsive `390x844`).

---

## Template kiểm chứng cho các lượt tiếp theo
## `AI-003` — Kiểm chứng Entities & `LibraryDbContext` (`2026-12-04`, `TV1`)

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Live SQL Server Migration & Schema Update)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra file & ánh xạ model (`Models/*.cs`, `Data/LibraryDbContext.cs`):** Đã kiểm tra trực tiếp 17 entity classes (`Role`, `User`, `Publisher`, `Author`, `Category`, `Book`, `BookAuthor`, `Copy`, `MembershipType`, `Reader`, `Membership`, `Loan`, `Return`, `Renewal`, `Reservation`, `Penalty`, `Payment`), `Models/Enums.cs` và toàn bộ cấu hình Fluent API (`HasIndex(...).HasFilter(...)`, `HasCheckConstraint`, `OnDelete(DeleteBehavior.Restrict)`).
  2. **Biên dịch dự án (`dotnet build` ngày `2026-12-04`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (4 cảnh báo NuGet có sẵn `NU1902` và `NU1903` trên package `System.Security.Cryptography.Pkcs` `10.0.0`, không có cảnh báo C# compiler nào). Output tạo `LibraryManagement -> bin\Debug\net10.0\LibraryManagement.dll` trong `00:00:03.56`.
  3. **Hạng mục chưa chạy (`Pending`):** Chưa chạy `dotnet ef migrations add` / `dotnet ef database update` trên SQL Server instance thật và chưa có schema 2 bảng `xml_import_logs`, `ai_usage_logs`.

---

## `AI-004` — Kiểm chứng Thiết kế DTO từ Claude (`2026-12-04`, `TV1`)

- **Trạng thái hiện tại:** `Passed (Design Review)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Đối chiếu đặc tả DTO Sections `0`–`14` với `Database Design.docx`:**
     - Xác nhận tất cả trường nhạy cảm (`password_hash`) và trường server-controlled (`due_date`, `issued_by`, `received_by`, `queue_position`, `penalty.amount`) được loại khỏi request DTO; xác nhận đã sửa endpoint tính phạt sang `POST /penalties/calculate`; ghi nhận Sections 11–12 (XML/AI) bỏ trống chờ TV2.

---

## `AI-005` — Kiểm chứng DTOs & Custom Validation (`2026-12-04`, `TV1`)

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Runtime HTTP ModelState & Swagger Inspection)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra cấu trúc & quy tắc validation (`DTOs/*.cs`):** Đã đọc và đối chiếu toàn bộ 11 file trong `DTOs/` gồm `ValidationAttributes.cs` (`Isbn13Attribute`, `PasswordComplexityAttribute`, `NotInFutureDateAttribute`, `PastDateAttribute`, `PublicationYearRangeAttribute`), `CommonDtos.cs`, `AuthAndUserDtos.cs`, `CatalogueDtos.cs`, `CopyDtos.cs`, `ReaderAndMembershipDtos.cs`, `LoanDtos.cs`, `ReturnDtos.cs`, `ReservationDtos.cs`, `PenaltyAndPaymentDtos.cs`, `DashboardDtos.cs`.
  2. **Biên dịch dự án (`dotnet build` ngày `2026-12-04`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (cảnh báo NuGet `NU1902`/`NU1903` có sẵn trên `System.Security.Cryptography.Pkcs` `10.0.0`). Thời gian build `00:00:05.43`.
  3. **Hạng mục chưa chạy (`Pending`):** Chưa chạy request HTTP thực tế để kiểm tra JSON serialization và phản hồi `400 Bad Request` (`fieldErrors`) từ runtime ASP.NET Core.

---

## `AI-006` — Kiểm chứng CRUD & Workflow REST API, JWT Auth & Exception Middleware (`2026-12-04`, `TV1`)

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

## `AI-007` — Kiểm chứng API Đăng ký Tài khoản `POST /auth/register` (`2026-12-05`, `TV1`)

- **Trạng thái hiện tại:** `Passed (Build)` | `Pending (Runtime HTTP Test)`
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra code sau chỉnh sửa:** Đọc trực tiếp `DTOs/AuthAndUserDtos.cs` (`RegisterAccountRequest`), `Services/ReaderService.cs` (`RegisterAccountAsync`), và `Controllers/AuthController.cs` (`[HttpPost("register")]`, `[AllowAnonymous]`), xác nhận không nhận `RoleName` từ request và ép `RoleName.READER` phía server.
  2. **Biên dịch dự án (`dotnet build` ngày `2026-12-05`):**
     - Kết quả quan sát: `Build succeeded.` — `0 Error(s)`, `4 Warning(s)` (4 cảnh báo NuGet `NU1902`/`NU1903` có sẵn trên `System.Security.Cryptography.Pkcs` `10.0.0`). Thời gian build `00:00:05.25`.
  3. **Hạng mục chưa chạy (`Pending`):** Chưa gọi thử `POST /auth/register` trên runtime server nối SQL Server thật để kiểm tra HTTP `201 Created`, JWT claim `reader_id` và case trùng username/email (`409 Conflict`).

---

## `AI-008` — Kiểm chứng Lọc CSV, Seed Database & API `GET /books` (`2026-12-15`, `TV1`)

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
