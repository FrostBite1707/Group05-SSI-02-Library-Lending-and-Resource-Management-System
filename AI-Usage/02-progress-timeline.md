# 02 — Progress Timeline (Section VIII)

Mỗi mục sử dụng AI đáng kể của các thành viên (**TV1**, **TV2**, **TV3**) được ghi theo **đúng 8 trường chuẩn Section VIII** với mã định danh duy nhất (`AI-TV1-*`, `AI-TV2-*`, `AI-TV3-*`) để phục vụ theo dõi tiến trình và tổng hợp vào Final Report.

---

## `AI-TV2-001` — Khởi tạo hạ tầng Repository, Tài liệu, Kế hoạch & Docker/CI Foundation (`2026-12-03`, `TV2`)

*(Trước đây ghi `AI-001`)*

- **Initial state:** Repository mới được khởi tạo với `.git`, chưa có bộ tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`), cấu hình Docker SQL Server, CI/CD hay khung `AI-Usage/`.
- **AI action:** Đề xuất cấu trúc repository, soạn thảo bộ tài liệu `docs/` và `plans/` cho 4 thành viên, tạo cấu hình môi trường (`.gitignore`, `.dockerignore`, `.env.example`, `README.md`, `CHANGELOG.md`, `AGENTS.md`), khung `AI-Usage/`, `docker-compose.yml` và workflow `.github/workflows/ci.yml`.
- **AI output:** Bộ tài liệu phân tích yêu cầu SSI-02, thiết kế kiến trúc ASP.NET Core Web API + SQL Server 2022, API contract, tích hợp XML/XSD, Reporting APIs, roadmap cho TV1–TV4, cấu hình Docker Compose và CI/CD foundation.
- **Human evaluation:** TV2 rà soát đối chiếu với đề bài SSI-02 và thực tế nhóm 4 sinh viên: phát hiện cần tránh kiến trúc phức tạp dư thừa (Microservices/CQRS/Redis), không được tạo project Backend/Frontend giả để làm xanh CI, và đảm bảo healthcheck/lệnh kiểm tra dùng đúng đường dẫn `/opt/mssql-tools18/bin/sqlcmd` cho image SQL Server 2022 CU16 cũng như không hardcode mật khẩu.
- **Decision:** `Modified` — Chấp nhận cấu trúc tài liệu và hạ tầng cốt lõi nhưng siết lại phạm vi đơn giản (single Web API project + single Frontend MVC), giữ `backend-ci` ở trạng thái điều kiện chờ TV1, và chuẩn hóa biến môi trường qua `.env.example`.
- **Implementation:** Tạo đầy đủ `docs/*.md`, `plans/*.md`, `README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`, `AI-Usage/*.md`, `docker-compose.yml`, `docker/backend.Dockerfile.template`, `.github/workflows/ci.yml` và `cd-backend.yml.template`.
- **Verification:** `Passed (Phase G & GitHub Actions #47155567411)` — Kiểm chứng thực tế thành công (`2026-12-03`): không có fake BE/FE projects, không lộ secrets, `yaml.safe_load` pass cả 3 file YAML, `.env` bị ignore bởi `.gitignore`, `docker compose config --quiet` exited `0`, container `ssi02-sqlserver` đạt `Healthy`, dữ liệu `SSI02_VerifyDb.dbo.SmokeTest` (`1  persist-ok`) giữ nguyên qua `docker compose down` + `up -d --wait`. Chi tiết tại `05-human-verification.md#AI-TV2-001`.
- **Reflection:** Việc tách rõ ranh giới sở hữu ngay từ Phase 1 giúp TV1–TV4 làm việc song song mà không xung đột file, đồng thời đặt sẵn cơ chế kiểm chứng thật thay vì CI giả tạo.

---

## `AI-TV1-002` — Thiết kế Lược đồ Cơ sở dữ liệu bằng Claude (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-002` TV1)*

- **Initial state:** Nhóm đã có tài liệu yêu cầu đề tài SSI-02 (`Software Systems Integration Final Test Requirements.docx`), chưa có bản thiết kế bảng, kiểu dữ liệu, ràng buộc toàn vẹn và ma trận quan hệ chi tiết để bắt đầu code EF Core.
- **AI action:** Gửi yêu cầu đầy đủ của đề tài SSI-02 cho `Claude Sonnet 5.5` (lượt `PromptID = 1`, phase `Database design`) để đề xuất danh sách bảng, mô tả cột, kiểu dữ liệu, ràng buộc (`PK`, `FK`, `UQ`, `NN`, `CHECK`), quan hệ giữa các bảng và các giả định thiết kế.
- **AI output:** Tài liệu `Database Design.docx` mô tả thiết kế 19 bảng (17 bảng chi tiết `1.1`–`1.17`: `roles`, `users`, `publishers`, `authors`, `categories`, `books`, `book_authors`, `copies`, `membership_types`, `readers`, `memberships`, `loans`, `returns`, `renewals`, `reservations`, `penalties`, `payments`), bảng 22 quan hệ, mục 3 giải thích cách schema hỗ trợ business rules & 6 nhóm báo cáo, và 13 giả định ở mục 4.
- **Human evaluation:** TV1 kiểm tra kỹ tài liệu `Database Design.docx` và phát hiện 3 điểm cần chỉnh/lưu ý: (1) Claude viết theo cú pháp PostgreSQL (`isbn ~ '^[0-9]{13}$'`, `loan_date::date`, `WHERE status = 'ACTIVE'`), cần chuyển đổi sang T-SQL vì backend dùng SQL Server (`Microsoft.EntityFrameworkCore.SqlServer`); (2) Phần mở đầu nêu 19 bảng và quan hệ #22 nhắc tới `xml_import_logs`, `ai_usage_logs`, nhưng Claude lại bỏ sót chi tiết mục `1.18` và `1.19`; (3) Ở Mục 4 (Assumptions, gạch đầu dòng #4), Claude viết nhầm endpoint tính phạt là `GET /penalties/calculate` (thay đổi dữ liệu phải là `POST`).
- **Decision:** `Modified` — Chấp nhận cấu trúc 17 bảng lõi, 22 quan hệ và các giả định nghiệp vụ (tách `books` vs `copies`, `loans` vs `returns`, 1 `ACTIVE` membership/reader, derived overdue); điều chỉnh sang SQL Server khi code EF Core, đính chính endpoint tính phạt thành `POST /penalties/calculate` ở bước DTO/API, và để 2 bảng log XML/AI chờ TV2/TV4 chốt schema.
- **Implementation:** Lưu bản thiết kế tại `Database Design.docx` và làm đầu vào trực tiếp cho lượt `AI-TV1-003` sinh C# entities & `LibraryDbContext`.
- **Verification:** `Passed (Schema & Rule Review)` / `Pending (Live SQL Server Migration)` — Đối chiếu thủ công 17 bảng và 22 quan hệ khớp với yêu cầu SSI-02; xem `05-human-verification.md#AI-TV1-002`.
- **Reflection:** Dùng Claude để thiết kế schema trước khi sinh code C# giúp thống nhất tên cột, ràng buộc và business rules rõ ràng, nhưng vẫn bắt buộc phải đối chiếu DBMS mục tiêu và rà soát sai sót bỏ sót bảng/sai HTTP method trong văn bản AI sinh ra.

---

## `AI-TV1-003` — Chuyển đổi Database Design thành C# Entities & `LibraryDbContext` (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-003` TV1)*

- **Initial state:** Project `LibraryManagement` (.NET 10, `Microsoft.EntityFrameworkCore.SqlServer` 10.0.0) mới chỉ có 3 class rỗng (`Models/Book.cs`, `Models/Category.cs`, `Models/User.cs`), chưa có enums, chưa có 14 entity còn lại và chưa có `LibraryDbContext`.
- **AI action:** Đưa nội dung 17 bảng và 22 quan hệ từ `Database Design.docx` vào `Antigravity / Gemini 4.0 Hydrogen` (lượt `PromptID = 2`, phase `Database Implementation`) để sinh toàn bộ C# entity classes và cấu hình EF Core `DbContext`.
- **AI output:** 17 entity classes trong `Models/` có Data Annotations (`[Table]`, `[Key]`, `[Column]`, `[MaxLength]`, `[Range]`, `[RegularExpression]`, `[ForeignKey]`), `Models/Enums.cs` (9 enums trạng thái/phương thức), và `Data/LibraryDbContext.cs` cấu hình composite key `book_authors`, enum-to-string conversions, check constraints, filtered unique indexes và delete behaviors.
- **Human evaluation:** TV1 rà soát đối chiếu với provider SQL Server của dự án: (1) Chuyển các `CHECK` PostgreSQL (`~`, `::date`) sang T-SQL `LIKE` / `NOT LIKE` và `CAST([loan_date] AS DATE)`; (2) Cấu hình `.HasFilter(...)` cho partial unique indexes (`memberships`, `loans`, `reservations`) và các cột unique nullable (`readers.user_id`, `loans.reservation_id`, `payments.reference_no`); (3) Đặt `DeleteBehavior.Restrict` cho các FK hội tụ (giữ `Cascade` cho `book_authors -> books`) tránh lỗi multiple cascade paths; (4) Không tự đoán cột cho `xml_import_logs` và `ai_usage_logs` chưa có schema.
- **Decision:** `Modified` — Chấp nhận 17 entity và điều chỉnh toàn bộ ràng buộc trong `LibraryDbContext` tương thích T-SQL / SQL Server.
- **Implementation:** Cập nhật `Models/Book.cs`, `Models/Category.cs`, `Models/User.cs`; tạo `Models/Enums.cs`, `Models/Role.cs`, `Models/Publisher.cs`, `Models/Author.cs`, `Models/BookAuthor.cs`, `Models/Copy.cs`, `Models/MembershipType.cs`, `Models/Reader.cs`, `Models/Membership.cs`, `Models/Loan.cs`, `Models/Return.cs`, `Models/Renewal.cs`, `Models/Reservation.cs`, `Models/Penalty.cs`, `Models/Payment.cs`, và `Data/LibraryDbContext.cs`.
- **Verification:** `Passed (Build)` / `Pending (Live SQL Server Migration)` — Chạy `dotnet build` ngày `2026-12-04` đạt `Build succeeded`, `0 Error(s)` (4 cảnh báo NuGet có sẵn `NU1902`/`NU1903`). Chi tiết tại `05-human-verification.md#AI-TV1-003`.
- **Reflection:** Việc chuyển đổi schema PostgreSQL sang EF Core SQL Server đòi hỏi kiểm tra kỹ các khác biệt về filtered unique index với cột `NULL` và quy tắc multiple cascade paths của SQL Server.

---

## `AI-TV1-004` — Thiết kế Bộ DTO & Hợp đồng API bằng Claude (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-004` TV1)*

- **Initial state:** Đã có `Database Design.docx` nhưng chưa có thiết kế chi tiết cho từng Request/Response DTO, quy tắc ẩn trường nhạy cảm, phân biệt DTO chi tiết vs danh sách, hay ma trận phân quyền theo 4 roles.
- **AI action:** Sử dụng `Claude Sonnet 5.5` (lượt `PromptID = 3`, phase `DTO design`) để thiết kế đặc tả DTO cho toàn bộ hệ thống (Sections 0–14).
- **AI output:** Tài liệu DTO Design gồm: Section 0 (6 nguyên tắc thiết kế), Section 1 (Common/Paged/Error/Summary DTOs), Sections 2–9 (Auth/Users, Catalogue, Copies, Readers/Memberships, Loans, Returns, Reservations, Penalties/Payments), Section 10 (7 Dashboard/Report DTOs), Section 13 (Role access summary), Section 14 (8 Assumptions), đồng thời sửa phương thức tính phạt thành `POST /penalties/calculate`.
- **Human evaluation:** TV1 rà soát phát hiện: (1) Đánh số mục trong tài liệu nhảy từ Section 10 sang Section 13 (bỏ qua Section 11–12 XML import/export và AI logs — phù hợp vì mảng đó thuộc TV2/TV4); (2) Cần làm rõ trường hợp `POST /returns` vs `POST /loans/{loanId}/return` để tránh trùng lặp DTO khi cài đặt C#; (3) Nguyên văn prompt gửi cho Claude ở lượt này chưa được dán lại vào ô Content của `prompt log.docx`.
- **Decision:** `Modified` — Chấp nhận cấu trúc DTO và ma trận phân quyền Section 13; đánh dấu cần lưu bổ sung prompt gốc trong `03-prompt-log.md` nếu còn lịch sử chat Claude, và tinh chỉnh chi tiết kỹ thuật khi sang bước code C# (`AI-TV1-005`).
- **Implementation:** Bản thiết kế DTO Sections 0–14 dùng làm đầu vào trực tiếp cho lượt `AI-TV1-005`.
- **Verification:** `Passed (Design Review)` — Rà soát khớp 100% với 17 bảng trong `Database Design.docx` và 4 roles của SSI-02; xem `05-human-verification.md#AI-TV1-004`.
- **Reflection:** Thiết kế DTO tách riêng ở bước trung gian với Claude giúp ngăn ngừa lỗi lộ `password_hash`, ngăn client truyền `due_date`/`issued_by`, và định hình sẵn `ErrorResponse` chuẩn trước khi viết code.

---

## `AI-TV1-005` — Triển khai DTOs & Custom Validation Attributes (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-005` TV1)*

- **Initial state:** Thư mục `DTOs/` đang trống; chưa có Request/Response/Search/Dashboard DTOs hay custom validation cho ISBN-13 checksum và password complexity.
- **AI action:** Đưa đặc tả DTO Design từ `AI-TV1-004` vào `Antigravity / Gemini 4.0 Hydrogen` (lượt `PromptID = 4`, phase `DTO implementation`) để sinh toàn bộ DTO classes và validation attributes trong `DTOs/`.
- **AI output:** 11 file trong `DTOs/` (`ValidationAttributes.cs`, `CommonDtos.cs`, `AuthAndUserDtos.cs`, `CatalogueDtos.cs`, `CopyDtos.cs`, `ReaderAndMembershipDtos.cs`, `LoanDtos.cs`, `ReturnDtos.cs`, `ReservationDtos.cs`, `PenaltyAndPaymentDtos.cs`, `DashboardDtos.cs`) và cập nhật `Models/Enums.cs`.
- **Human evaluation:** TV1 kiểm tra: bổ sung `RoleName`, `RenewBlockReason` và `[JsonConverter(typeof(JsonStringEnumConverter))]` vào `Models/Enums.cs` để JSON serialize đúng dạng chuỗi uppercase; cho phép `ReturnLoanRequest` nhận tùy chọn `LoanId`/`CopyCode` để dùng chung cho cả `POST /loans/{loanId}/return` và `POST /returns`; tách `CreatePaymentResponse : PaymentResponse` để giữ sạch `PenaltyResponse.Payments`; cài đặt `Isbn13Attribute` kiểm tra cả checksum modulo-10.
- **Decision:** `Modified` — Chấp nhận bộ DTO và bổ sung cấu trúc enum JSON serialization + kế thừa `CreatePaymentResponse`/`ReturnLoanRequest`.
- **Implementation:** Tạo 11 file trong `DTOs/` và cập nhật `Models/Enums.cs`.
- **Verification:** `Passed (Build)` / `Pending (Runtime Swagger & Validation Tests)` — Chạy `dotnet build` ngày `2026-12-04` đạt `Build succeeded`, `0 Error(s)`. Chi tiết tại `05-human-verification.md#AI-TV1-005`.
- **Reflection:** Đóng gói các quy tắc phức tạp (ISBN-13 checksum, password complexity, kiểm tra ngày) vào `ValidationAttribute` giúp tái sử dụng nhất quán giữa nhiều DTO mà không lặp logic trong controller.

---

## `AI-TV1-006` — Triển khai CRUD API, Business Services, RBAC & Exception Handling (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-006` TV1)*

- **Initial state:** Project mới chỉ có `WeatherForecastController.cs` mẫu và `Program.cs` mặc định; chưa có xác thực JWT, chưa có phân quyền 4 roles, chưa có service nghiệp vụ, chưa có global exception handling hay các CRUD/Report controllers.
- **AI action:** Cài package `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.0`; xây dựng tầng Exceptions, Middleware, Auth/JWT, Services (`ReaderService`, `CirculationService`, `DashboardService`), `DbSeeder`, 14 API Controllers và cấu hình `Program.cs` + `appsettings.json` với `Antigravity / Gemini 4.0 Hydrogen`.
- **AI output:** Toàn bộ 14 controllers (`/auth`, `/users`, `/publishers`, `/authors`, `/categories`, `/books`, `/copies`, `/membership-types`, `/readers`, `/loans`, `/returns`, `/reservations`, `/penalties`, `/dashboard`), global `ExceptionHandlingMiddleware`, `InvalidModelStateResponseFactory`, JWT Bearer authentication/authorization, và Swagger/OpenAPI.
- **Human evaluation:** TV1 phát hiện: (1) Lần build 1 gặp lỗi `CS1061` tại `Program.cs:122` do `ActionContext` không có `Request` trực tiếp (sửa thành `context.HttpContext.Request.Path.Value`); (2) Xác minh các quy tắc chặn gia hạn (`RENEWAL_BLOCKED_OVERDUE`, `MAX_RENEWALS_REACHED`, `RENEWAL_BLOCKED_RESERVED`), gán `READY` cho hàng đợi reservation khi trả sách `GOOD`, kiểm tra cycle danh mục; (3) Tách quyền dashboard `LIBRARIAN` (operational) vs `LIBRARY_MANAGER`/`ADMINISTRATOR` (analytics) và tách secrets khi deploy.
- **Decision:** `Modified` — Sửa lỗi `CS1061` ở `Program.cs`, chuẩn hóa `ErrorResponse` cho cả `401`/`403` JWT events và `400` validation errors, hoàn thiện RBAC.
- **Implementation:** Cập nhật `LibraryManagement.csproj`, `Program.cs`, `appsettings.json`; tạo `Exceptions/ApiException.cs`, `Middleware/ExceptionHandlingMiddleware.cs`, `Services/*.cs`, `Data/DbSeeder.cs`, và 14 controllers trong `Controllers/`. Đã commit lên nhánh `backend` (`9e5d8ad`).
- **Verification:** `Passed (Build)` / `Pending (Live SQL Server & Endpoint Tests)` — Sau khi sửa `Program.cs:122`, chạy `dotnet build` đạt `Build succeeded`, `0 Error(s)`. Chi tiết tại `05-human-verification.md#AI-TV1-006`.
- **Reflection:** AI tăng tốc dựng 14 controllers và 3 services phức tạp, nhưng vẫn cần con người phát hiện lỗi API của framework (`ActionContext.HttpContext`) và kiểm tra kỹ transaction/RBAC.

---

## `AI-TV1-007` — Bổ sung API Đăng ký Tài khoản Công khai `POST /auth/register` (`2026-12-05`, `TV1`)

*(Trước đây ghi `AI-007` TV1)*

- **Initial state:** `AuthController` mới có `POST /auth/login` và `GET /auth/me`; chưa có endpoint công khai để người dùng tự đăng ký tài khoản `READER`.
- **AI action:** Thêm `RegisterAccountRequest` vào `DTOs/AuthAndUserDtos.cs`, bổ sung `RegisterAccountAsync` vào `Services/ReaderService.cs`, và thêm action `POST /auth/register` vào `Controllers/AuthController.cs` bằng `Antigravity / Gemini 4.0 Hydrogen`.
- **AI output:** Endpoint `[AllowAnonymous] POST /auth/register` trả về `201 Created` kèm `LoginResponse` (JWT chứa `reader_id` và `UserResponse`), trả về `400` nếu sai validation hoặc `409` nếu trùng username/email.
- **Human evaluation:** TV1 kiểm tra an toàn bảo mật: `RegisterAccountRequest` không nhận `RoleName`, backend luôn ép role `READER` để chống leo thang đặc quyền; nếu thủ thư đã tạo hồ sơ `Reader` cùng email chưa có login (`UserId == null`) thì tự động liên kết thay vì tạo trùng; không tự cấp `Membership` trả phí miễn phí.
- **Decision:** `Accepted` — Chấp nhận thiết kế và mã nguồn sau khi rà soát bảo mật và biên dịch thành công.
- **Implementation:** Chỉnh sửa `DTOs/AuthAndUserDtos.cs`, `Services/ReaderService.cs`, và `Controllers/AuthController.cs` (PR #5 `359f7cb`).
- **Verification:** `Passed (Build)` / `Pending (Runtime HTTP Test)` — Chạy `dotnet build` ngày `2026-12-05` đạt `Build succeeded`, `0 Error(s)`. Chi tiết tại `05-human-verification.md#AI-TV1-007`.
- **Reflection:** Tái sử dụng `ReaderService.GenerateUniqueCardNumberAsync` giúp tránh lặp logic sinh mã thẻ và giữ đồng bộ giữa luồng đăng ký tại quầy và tự đăng ký online.

---

## `AI-TV2-002` — Thiết kế XML Schema (`library-catalog.xsd`) & 3 Bộ XML Mẫu (`2026-12-09`, `TV2`)

*(Trước đây ghi `AI-004` TV2)*

- **Initial state:** Thư mục `schemas/` và `samples/xml/` mới chỉ có `README.md` hướng dẫn, chưa có XSD schema và XML mẫu để kiểm thử.
- **AI action:** Tạo `schemas/library-catalog.xsd` (`urn:ssi02:library-catalog:v1`) và 3 file mẫu: `catalog-valid.xml`, `catalog-invalid-schema.xml`, `catalog-invalid-business.xml`.
- **AI output:** Bộ XSD định nghĩa các kiểu dữ liệu `IsbnType`, `TitleType`, `AuthorNameType`, `CategoryType`, `PublisherType`, `PublicationYearType`, `CopyCodeType`, `CopyStatusType` và 3 file XML đối chứng.
- **Human evaluation:** TV2 rà soát các biểu thức `<xs:pattern>` phát hiện W3C XSD 1.0 không dùng `^` và `$` như regex PCRE/JavaScript (sẽ khớp sai ký tự literal `^`/`$`), đồng thời cần kiểm tra chặt `ISBN` ngắn (`1234`, `123456789`).
- **Decision:** `Modified` — Bỏ hoàn toàn neo `^`/`$`, đặt `minLength="10"` / `maxLength="17"` kết hợp pattern ISBN-10/13 chuẩn và kiểm thử 10 ca biên bằng W3C XSD 1.0 validator.
- **Implementation:** Hoàn thiện `schemas/library-catalog.xsd` và `samples/xml/*.xml` tại commit `df46bf1` (merged PR #1 `4f4af86`).
- **Verification:** `Passed` — Kiểm chứng bằng W3C XSD 1.0 Validator (`maven:3.9.11-eclipse-temurin-21`): `catalog-valid.xml` PASS, `catalog-invalid-business.xml` PASS XSD, `catalog-invalid-schema.xml` FAIL đúng 9 lỗi schema, 10/10 ca biên đạt.
- **Reflection:** Việc kiểm chứng ngay bằng W3C XSD 1.0 validator thực tế giúp phát hiện sớm bẫy regex `^...$` trước khi tích hợp vào Backend C#.

---

## `AI-TV3-002` — Chuyển đổi kiến trúc Frontend sang ASP.NET Core MVC & Triển khai Khung Tuần 1 (`2026-12-11`, `TV3`)

*(Trước đây ghi `AI-002` TV3)*

- **Initial state:** Thư mục `src/Frontend/` chưa có mã nguồn (chỉ có `README.md` khung); tài liệu `plans/TV3-FRONTEND.md` và `docs/` đang định hướng React + TypeScript + Vite (Node.js).
- **AI action:** Ban đầu AI khởi tạo template Vite `react-ts`; theo yêu cầu loại bỏ Node.js/React của TV3, AI chuyển đổi toàn bộ kế hoạch/tài liệu Frontend sang **ASP.NET Core MVC (.NET 8)** và triển khai từng bước khung nền tảng Tuần 1 (`TV3 Phase 1–2`).
- **AI output:** Project `src/Frontend/LibraryManagement.Web/` gồm tầng giao tiếp REST (`ApiClient`, `AuthHeaderHandler`, `UnauthorizedExceptionFilter` xử lý `401`), giao diện khung (`_Layout.cshtml`, `site.css` responsive `390px`), quản lý phiên (`AuthService`, `AuthSessionKeys`), xác thực (`AccountController` + `Login`/`Register`/`AccessDenied` Views) và phân quyền (`RequireRoleAttribute` cho 4 roles).
- **Human evaluation:** TV3 dừng tiến trình `create-vite`, từ chối đề xuất Node.js/React để đồng nhất công nghệ `.NET` với Backend, lựa chọn mô hình ASP.NET Core MVC gọi REST API qua `HttpClient` (`ApiSettings__BaseUrl`) và yêu cầu tách commit rõ ràng theo từng bước trên nhánh tính năng `feat/tv3-mvc-setup`.
- **Decision:** `Modified` — Từ chối stack React/Vite/Node.js đề xuất ban đầu, giữ nguyên hợp đồng `docs/api-contract.md` và triển khai Frontend trên ASP.NET Core MVC (.NET 8).
- **Implementation:** Cập nhật `plans/TV3-FRONTEND.md`, `src/Frontend/README.md`, `docs/architecture.md`, `docs/api-contract.md`, `docs/deployment.md`, `CHANGELOG.md`; cài đặt `.NET 8.0 SDK` (`8.0.133`) và hoàn thiện `src/Frontend/LibraryManagement.Web/` qua các commit `e2a978e`..`dd41ef9` (PR #3 `24dda0e`, PR #6 `22710f3`).
- **Verification:** `Passed (Build)` — `dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore` đạt `0 Warning(s), 0 Error(s)`. `Pending (Runtime)` — Kiểm thử giao diện `390x844` và đăng nhập thực tế 4 demo accounts chờ tích hợp Backend.
- **Reflection:** Việc chốt lại công nghệ ngay đầu Tuần 1 giúp loại bỏ chi phí chuyển đổi về sau, giữ kiến trúc 2 tầng tách biệt qua REST API và tạo tiền đề thuận lợi cho việc mở rộng các màn hình nghiệp vụ ở Phase 3–6.

---

## `AI-TV2-003` — Tích hợp Docker Compose 3 Services, XML Import/Export & Reporting APIs trên `origin/develop` (`2026-12-12`, `TV2`)

*(Trước đây ghi `AI-005` TV2)*

- **Initial state:** Nhánh `backend` của TV1 chưa tích hợp với `develop`, `docker-compose.yml` vẫn khóa `backend`/`frontend` dưới `profiles:`, chưa có `XmlCatalogService` và `ReportService`.
- **AI action:** Đồng bộ Backend vào `src/Backend/LibraryManagement.Api/` (trên nhánh `origin/develop` PR #4), hoàn thiện `docker/backend.Dockerfile` (`.NET 10`) & `docker/frontend.Dockerfile` (`.NET 8`), cập nhật `.github/workflows/ci.yml` & `scripts/up.sh`, cài đặt `XmlCatalogService`/`XmlCatalogController` (`TV2 Phase 5`) và `ReportService`/`ReportsController` (`TV2 Phase 6`).
- **AI output:** Hệ thống 3 container chạy cùng nhau (`sqlserver`, `backend`, `frontend`), endpoint `/api/xml/catalog/import` & `/export` và 5 endpoints `/api/reports/*` (dashboard, popular-titles, inactive-items, drill-down, export `csv`/`json`/`xml`).
- **Human evaluation:** TV2 từ chối dùng `StringWriter` mặc định khi export XML (tránh khai báo `encoding="utf-16"` lệch byte stream UTF-8), kiểm tra chặt tính nhất quán giữa 6 `drill-down` dimensions và KPIs, và chỉ bỏ `profiles:` sau khi chứng minh `docker compose up -d --build --wait` lên `healthy` cả 3 services.
- **Decision:** `Modified` — Dùng `MemoryStream` + `XmlWriter` với `new UTF8Encoding(false)` để xuất XML UTF-8 không BOM đạt round-trip XSD; cập nhật `ci.yml` hỗ trợ `.NET 10` / `.slnx` / `.NET 8`.
- **Implementation:** Hoàn tất qua các commit `fd59364`..`085bd96` trên nhánh `origin/develop` (PR #4).
- **Verification:** `Passed (Local Docker Stack on origin/develop baseline)` — 3 container `healthy`, kiểm chứng XML valid (`200`), invalid-schema (`400` `camelCase`), invalid-business (`409` rollback), export round-trip XSD, 7 chỉ số SSI-02 + 6 drill-downs + export CSV/JSON/XML và MVC `Account/Login` -> `Home/Index` (`2026-12-12`).
- **Reflection:** Thử nghiệm round-trip bằng strict XML parser + XSD validator ngay sau khi code giúp loại bỏ hoàn toàn lỗi lệch encoding UTF-8/UTF-16.

---

## `AI-TV3-003` — Triển khai Phase 3–6 (Catalogue, Lending, XML UI, Dashboard) & Chuẩn bị Deploy Phase 7 (`2026-12-14`, `TV3`)

*(Trước đây ghi `AI-003` TV3)*

- **Initial state:** Khung Tuần 1 (Phase 1–2) của `LibraryManagement.Web` đã hoàn tất, chưa có các màn hình nghiệp vụ, XML Import/Export UI, Dashboard/Reports và cấu hình Production.
- **AI action:** Triển khai tuần tự Phase 3 (`Books`, `CatalogMeta`, `Readers`), Phase 4 (`Loans`, `Reservations`, `Penalties`), mở rộng `ApiClient` (`PostMultipartAsync`, `GetBytesAsync`), Phase 5 (`XmlCatalogController`), Phase 6 (`DashboardController` + `Chart.js` + Modal Drill-down + Export) và rà soát Phase 7 (`appsettings.Production.json`, `ForwardedHeadersOptions`, `docs/deployment.md`).
- **AI output:** Đầy đủ Controllers, ViewModels và Razor Views responsive `390px` bám sát `docs/api-contract.md` và `docs/integration.md`, không dùng mock data và không lưu secrets.
- **Human evaluation:** TV3 kiểm tra phân quyền từng action (chặn `LibraryManager` ở `Import`/`Renew`/`Reserve`, chặn `Reader` ở `Waive`), kiểm tra `Availability Rate` điều hướng `/Books?availableOnly=true` thay vì gọi `dimension=all`, và xác nhận gói `dotnet publish -c Release`.
- **Decision:** `Accepted` — Toàn bộ màn hình và cấu hình tuân thủ hợp đồng API và quy tắc bảo mật của nhóm.
- **Implementation:** Cập nhật `src/Frontend/LibraryManagement.Web/`, `docs/deployment.md`, `plans/TV3-FRONTEND.md`, `CHANGELOG.md` và `AI-Usage/` (PR #6 `22710f3`).
- **Verification:** `Passed (Build & Publish)` — `dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release` thành công (`0 Warning(s), 0 Error(s)`). `Pending (Runtime)` — Kiểm thử E2E chờ Backend/TV2 APIs và Deployed URL.
- **Reflection:** Tách riêng `IApiClient` với `AuthHeaderHandler` và `UnauthorizedExceptionFilter` giúp tất cả màn hình Phase 3–6 tái sử dụng cơ chế JWT/`401` đồng nhất mà không lặp lại code xử lý lỗi.

---

## `AI-TV1-008` — Lọc CSV `google_books_dataset.csv` theo `Book.cs`, Seed Dữ liệu & Kiểm chứng `GET /books` (`2026-12-15`, `TV1`)

*(Trước đây ghi `AI-008` TV1)*

- **Initial state:** Trong dự án đã có file `google_books_dataset.csv` (21 cột, 15.147 dòng, ~15,3 MB) chứa nhiều trường dư thừa so với `Models/Book.cs` và các dòng thiếu `isbn_13`, thiếu năm xuất bản hoặc sai định dạng; bảng `books`, `publishers`, `categories`, `authors`, `book_authors` trong `LibraryManagementDb` trên LocalDB đều đang có `0` bản ghi.
- **AI action:** Đối chiếu từng trường của `Models/Book.cs` và `Controllers/BooksController.cs` với `google_books_dataset.csv`; chạy script Python lọc bỏ 11 cột không cần thiết và làm sạch các dòng không hợp lệ; bổ sung logic `SeedBooksFromCsvAsync` vào `Data/DbSeeder.cs` (kèm cấu hình copy CSV trong `LibraryManagement.csproj`); khởi chạy ứng dụng để seed vào SQL Server LocalDB và gọi kiểm thử `POST /auth/login`, `GET /books?page=0&size=5`, `GET /books/1614` bằng `Antigravity / Gemini 4.0 Hydrogen`.
- **AI output:**
  - File `google_books_dataset.csv` được lọc còn 10 cột (`isbn`, `title`, `subtitle`, `publisher`, `categories`, `publication_year`, `language`, `page_count`, `description`, `authors`) và `7.300` dòng hợp lệ (~8,46 MB).
  - `Data/DbSeeder.cs` đọc CSV qua `TextFieldParser`, upsert `Publisher`/`Category`/`Author` (so khớp không phân biệt hoa/thường `OrdinalIgnoreCase`), chèn `Book` + `BookAuthor` theo batch 500 bản ghi trong transaction với `AutoDetectChangesEnabled = false`.
- **Human evaluation:** TV1 rà soát các ràng buộc thực tế của SQL Server & `Book.cs`: (1) Loại bỏ `book_id` chuỗi Google Books vì `Book.BookId` là `long` identity tự tăng; (2) Xử lý 809 dòng có `page_count = 0.0` thành `null` để không vi phạm check constraint `CK_books_page_count` (`> 0` hoặc `NULL`); (3) Chuẩn hóa case-insensitive cho `publisher`, `categories`, `authors` để tránh lỗi unique index trên SQL Server collation; (4) Xác nhận `GET /books` yêu cầu JWT (`[Authorize]`) và trả về đầy đủ danh sách cùng chi tiết sách.
- **Decision:** `Accepted` — Chấp nhận file CSV đã lọc, cơ chế seed idempotent trong `DbSeeder.cs` và kết quả kiểm chứng thực tế trên LocalDB & HTTP API.
- **Implementation:** Cập nhật `google_books_dataset.csv`, `Data/DbSeeder.cs`, `LibraryManagement.csproj` (PR #5 `60f4a00`).
- **Verification:** `Passed (Build, Live SQL Server Seeding & Runtime GET /books API Test)` — `sqlcmd` xác nhận `7.300` books, `1.526` publishers, `404` categories, `8.072` authors, `10.314` book_authors; `GET /books?page=0&size=5` trả `totalItems: 7300`. Chi tiết tại `05-human-verification.md#AI-TV1-008`.
- **Reflection:** Phân tích dữ liệu CSV trước khi nạp (kiểm tra null, `page_count = 0.0`, trùng lặp hoa/thường và giới hạn độ dài cột) giúp tránh lỗi constraint khi chạy migration/seeding hàng loạt trên SQL Server.

---

## `AI-TV3-004` — Xây dựng Kịch bản Kiểm thử Thủ công Runtime cho Frontend (`2026-12-15`, `TV3`)

*(Trước đây ghi `AI-004` TV3)*

- **Initial state:** Toàn bộ mã nguồn Frontend Phase 1–6 và cấu hình Production Phase 7 Prep đã biên dịch & publish sạch, cần kịch bản kiểm thử thủ công theo trình tự để thực thi ngay khi kết nối Backend API.
- **AI action:** Tổng hợp và sắp xếp checklist kiểm thử thủ công 6 nhóm theo trình tự phụ thuộc thực tế (`401` → RBAC 4 roles → CRUD & Workflow → XML Import/Export → Dashboard/Drill-down/Export → Responsive `390x844`).
- **AI output:** Kịch bản kiểm thử kèm lệnh khởi chạy `fish` (`ApiSettings__BaseUrl`) và biểu thức kiểm tra `document.documentElement.scrollWidth <= window.innerWidth` trên Console.
- **Human evaluation:** TV3 rà soát đối chiếu với từng route/action thực tế đã cài đặt (`AccountController`, `XmlCatalogController`, `DashboardController`, `PenaltiesController`) và xác nhận đầy đủ các nhánh kiểm tra phân quyền & điều kiện biên.
- **Decision:** `Accepted` — Checklist bao phủ đủ toàn bộ acceptance criteria của `plans/TV3-FRONTEND.md`.
- **Implementation:** Sử dụng trực tiếp làm tài liệu chạy test thủ công khi Backend chạy cùng; cập nhật nhật ký vào `AI-Usage/` (PR #6 `4657038`).
- **Verification:** `Pending` — Chờ Backend API chạy local hoặc Deployed URL để thực thi và ghi nhận kết quả Pass/Fail thực tế.
- **Reflection:** Chuẩn hóa sẵn kịch bản kiểm thử theo đúng thứ tự (`401` và RBAC trước nghiệp vụ) giúp phát hiện sớm lỗi phân quyền hoặc cấu hình session trước khi kiểm thử các luồng dữ liệu phức tạp.

---

## `AI-TV2-004` — Tích hợp TV2 trên nền `origin/main` (`feat/tv2-main-integration`, Phases 2–7 & Tests) (`2026-12-15`, `TV2`)

- **Initial state:** Sau khi PR #5 (`backend`) và PR #6 (`feat/tv3-mvc-setup`) được merge vào `origin/main` (`22710f3`), `main` có Backend của TV1 tại `src/Backend/LibraryManagement/` (`.NET 10`, `LibraryManagement.slnx`, `google_books_dataset.csv` 7.300 sách) và Frontend của TV3 tại `src/Frontend/LibraryManagement.Web/` (`.NET 8`), nhưng thiếu XML/Reports APIs, thiếu Dockerfiles active (`backend`/`frontend` bị khóa trong `profiles:`), thiếu `/api` route prefix/CORS/`/health`, `ci.yml` dùng `.NET 8` cho Backend `net10.0`, và thiếu `tests/LibraryManagement.Tests/`.
- **AI action:** Khởi chạy swarm kiểm toán & tích hợp trên nhánh `feat/tv2-main-integration` bảo toàn 100% mã nguồn sở hữu của TV1 (`Models/`, `LibraryDbContext.cs`, `Migrations/`, `CirculationService.cs`, `google_books_dataset.csv`, `SeedBooksFromCsvAsync`) và TV3:
  1. Cập nhật `schemas/library-catalog.xsd` & `src/Backend/LibraryManagement/Schemas/library-catalog.xsd` (`CopyCodeType` `[A-Za-z0-9\-]{4,30}`, `Publication minOccurs="0"`).
  2. Triển khai `XmlCatalogController`/`XmlCatalogService`/`XmlDtos` và `ReportsController`/`ReportService`/`ReportDtos` tương thích mô hình `main` (`LoanStatus` `ACTIVE`/`RETURNED`/`LOST`, `CopyStatus` `AVAILABLE`/`ON_LOAN`/`ON_HOLD`/`DAMAGED`/`LOST`/`WITHDRAWN`, flat `ReportDrillDownLoanDto`, CSV CWE-1236).
  3. Bổ sung integration glue trong `Program.cs` (`ApiRoutePrefixConvention`, `/health` & `/api/health`, `DefaultCors`, gated `UseHttpsRedirection()`, `OnTokenValidated`, `UseSwagger()` mọi môi trường), `JwtTokenService.ResolveSecret`, non-breaking DTO aliases (`LoginResponse.Token`, `UserResponse.Id`/`Role`/`ReaderId`, `CategoryResponse.Id`, `MappingHelpers.ToUserResponseWithReaderId`), `DbSeeder` `Seed:DemoData`, và FE `DashboardController.LoadCategoriesAsync` (`PagedResult` + `List`) + gated `UseHttpsRedirection()`.
  4. Tạo `docker/backend.Dockerfile` (`.NET 10`, non-root `USER app`) & `docker/frontend.Dockerfile` (`.NET 8`, non-root `USER app`), bỏ `profiles:` trong `docker-compose.yml`, bắt buộc `JWT_SECRET:?`, cập nhật `.github/workflows/ci.yml` (`.NET 10`+`8.0.x`+`.slnx`+xUnit+Docker) & `cd-backend.yml.template`, xây dựng bộ test hermetic xUnit `tests/LibraryManagement.Tests/` và cập nhật đồng bộ `docs/`, `plans/`, `AI-Usage/`.
- **AI output:** Toàn bộ lớp tích hợp XML, Reporting, Docker Compose 3 services, CI/CD, test suite xUnit và bộ tài liệu đồng bộ `main`.
- **Human evaluation:** Giữ ranh giới sở hữu theo `AGENTS.md`: từ chối sửa đè model/controller cốt lõi của TV1; phát hiện và đổi tên `ToUserResponseWithReaderId` để tránh lỗi biên dịch `CS0121` ở `UsersController.cs`; lọc `ExportCatalogAsync` theo `Copies.Any() && BookAuthors.Any()` để 7.300 sách CSV chưa có bản sao không làm phình XML export; suy diễn `Overdue` từ `LoanStatus.ACTIVE && Return == null && DueDate < today`; ghi nhận trung thực các chênh lệch contract TV1 BE <-> TV3 FE ngoài phạm vi TV2 vào `docs/api-contract.md`.
- **Decision:** `Rejected` & `Modified` — Tái sử dụng thiết kế đã kiểm chứng từ `origin/develop` nhưng điều chỉnh triệt để để khớp `origin/main` mà không xâm phạm mã nguồn TV1/TV3.
- **Implementation:** Thực hiện trên nhánh `feat/tv2-main-integration` (working tree, chưa commit/push theo quy tắc `AGENTS.md`).
- **Verification:** `Passed` — Xác minh đầy đủ Backend `.NET 10` & Frontend `.NET 8` build/format xanh, XSD/XmlSchemaSet, `bash -n`, `docker compose config`, `JWT_SECRET=""` fail-fast, `yaml.safe_load`, `34/34` xUnit, Live Docker E2E và GitHub Actions CI xanh trên `main` (`d69abd8`, PR #7). Chi tiết tại `05-human-verification.md#AI-TV2-004`.
- **Reflection:** Tích hợp lên nền `main` sau khi TV1 và TV3 đã merge độc lập đòi hỏi phân biệt rạch ròi phần thuộc phạm vi tích hợp TV2 (`ApiRoutePrefixConvention`, DTO aliases, XML/Reports, DevOps) với các chênh lệch hợp đồng liên nhóm cần ghi nhận minh bạch để TV1/TV3 phối hợp xử lý.

---

## `AI-TV1-009` — Hoàn thiện Backend Contract, `LoanStatusHistory`, Concurrency Hardening & Admin User Endpoints (`2026-12-15`, `TV1`)

- **Initial state:** Backend trên `main` (`d69abd8`) còn 6 chênh lệch contract với Frontend (`docs/api-contract.md §5.1`), thiếu bảng `loan_status_history`, kiểm tra quota/copy trong `CreateLoanAsync` chạy trước `BeginTransactionAsync`, thiếu `PUT /api/users/{id}/role` & `/status`, và còn file template `WeatherForecast*`.
- **AI action:** Triển khai đồng bộ trên nhánh `feat/complete-ssi02`: bổ sung entity `LoanStatusHistory` + migration `20261215131832_AddLoanStatusHistory` + `GET /api/loans/{id}/history`; tự tạo `Standard` `Membership` khi `POST /api/auth/register`; hardening concurrency (`WITH (UPDLOCK, HOLDLOCK)` + atomic conditional `ExecuteUpdateAsync` + `SemaphoreSlim` fallback cho InMemory) cho `CreateLoan`, `ReturnLoan`, `CreatePayment`, `WaivePenalty`; thêm `PUT /api/users/{id}/role` & `/status` (chặn tự hạ quyền/tự khóa `409`); đồng bộ 1-based pagination, ISBN-13 có gạch nối, `POST /api/penalties/{id}/pay`, `Waive` `1..255` ký tự; xóa `WeatherForecast*`.
- **AI output:** Mã nguồn cập nhật trong `src/Backend/LibraryManagement/` cùng EF Core migration thứ 2.
- **Human evaluation:** Kiểm tra tránh breaking change với TV2 XML/Reports và giữ chặt quy tắc bảo mật (chặn self-demotion/self-deactivation `409`, kiểm tra `Reader` ownership trên `/api/loans/{id}/history`, giữ độ phức tạp mật khẩu >= 8 ký tự).
- **Decision:** `Modified` — Áp dụng đầy đủ hardening concurrency và tương thích ngược cả alias TV1 và TV3.
- **Implementation:** Cập nhật `Models/LoanStatusHistory.cs`, `Migrations/20261215131832_AddLoanStatusHistory.cs`, `Services/CirculationService.cs`, `Services/ReaderService.cs`, `Controllers/LoansController.cs`, `Controllers/UsersController.cs`, `Controllers/PenaltiesController.cs`, `DTOs/*.cs`, `Data/DbSeeder.cs`.
- **Verification:** `Passed` — `dotnet build -c Release` (`0 Error(s)`), `45/45` xUnit tests PASSED, `27/27` Live API/RBAC/Concurrency/XML tests trên SQL Server thật PASSED. Chi tiết tại `05-human-verification.md#AI-TV1-009`.
- **Reflection:** Kiểm thử đồng thời thật trên SQL Server (2 request song song -> `[201, 409]`) khẳng định việc đặt lock `UPDLOCK, HOLDLOCK` kết hợp atomic `ExecuteUpdateAsync` mới triệt tiêu được race condition thực sự.

---

## `AI-TV3-005` — Đồng bộ Frontend Contract, Sửa lỗi `401`, Admin `UsersController` & Mobile `390x844` (`2026-12-15`, `TV3`)

- **Initial state:** Frontend MVC trên `main` gặp mismatch deserialization `PagedResponse<T>` trên 6 danh sách, `UnauthorizedApiException` kế thừa `ApiException` làm controller nuốt lỗi `401`, thiếu màn hình quản trị `Users`, và viewport `390x844` bị tràn ngang footer (`scrollWidth=455`).
- **AI action:** Bổ sung `ApiClient.GetPagedAsync<T>` & `PatchAsync`, tách `UnauthorizedApiException` khỏi `ApiException`, đồng bộ models/controllers/views (`Books`, `CatalogMeta`, `Readers`, `Loans` + `StatusHistory`, `Reservations`, `Penalties`), thêm `[RequireRole("Administrator")] UsersController` + `Views/Users/Index.cshtml`, và sửa CSS responsive `site.css` / `_Layout.cshtml`.
- **AI output:** Toàn bộ cập nhật trong `src/Frontend/LibraryManagement.Web/`.
- **Human evaluation:** Xác minh trực tiếp lỗi `401` không bị nuốt khi token hết hạn, xác minh phân quyền UI 4 roles, và kiểm chứng lại bằng Playwright sau khi sửa lỗi tràn ngang footer `390x844`.
- **Decision:** `Modified` — Chấp nhận và sửa bổ sung CSS sau khi Playwright phát hiện footer overflow `455px`.
- **Implementation:** Cập nhật `Services/ApiClient.cs`, `Models/*`, `Controllers/*`, `Views/*`, `wwwroot/css/site.css`, `wwwroot/js/site.js`.
- **Verification:** `Passed` — `dotnet build -c Release` (`0 Warning, 0 Error`), Playwright E2E Desktop (`1440x900`) & Mobile (`390x844`, `scrollWidth=390 == innerWidth=390`), 0 lỗi console/HTTP 5xx. Chi tiết tại `05-human-verification.md#AI-TV3-005`.
- **Reflection:** Chạy trình duyệt thật ở kích thước mobile giúp phát hiện ngay lỗi CSS nhỏ (`footer` tràn ngang) mà kiểm tra build hay đọc code tĩnh không thấy được.

---

## `AI-TV4-001` — Hoàn thiện QA Test Suite, Bằng chứng Kiểm thử, Báo cáo Cuối kỳ & Slides (`2026-12-15`, `TV4`)

- **Initial state:** Chưa có `tests/api-collection/`, `tests/evidence/`, bộ test concurrency/RBAC/boundary cho TV1, bảng đối chiếu SQL-vs-API, Final Report DOCX, Presentation Slides hay Demo Script.
- **AI action:** Tạo `tests/api-collection/` (`.http` & Postman v2.1), `tests/evidence/` (`test-plan.md`, `unit-integration-test-results.md`, `report-reconciliation.md`, `e2e-verification-report.md`, `boundary-rule-revision.md`, 6 screenshots Playwright), bổ sung 11 xUnit tests (`CirculationAndBusinessRulesTests.cs`, `RbacBoundaryAndConcurrencyTests.cs`), và biên soạn `docs/report/` (`SSI02-Group05-Final-Report.docx`, `SSI02-Group05-Presentation.pptx`, `demo-script.md`).
- **AI output:** Bộ sản phẩm QA, báo cáo DOCX, slides PPTX và kịch bản demo đầy đủ bằng chứng thật.
- **Human evaluation:** Kiểm tra tuyệt đối không bịa số liệu, không bịa URL deploy public, đối chiếu 100% số liệu trong báo cáo với output thực thi (`45/45` xUnit, `27/27` Live API, `11/11` SQL-vs-API reconciliation), và giữ trạng thái chưa tick cho Public Cloud Deployment & Demo Video recording.
- **Decision:** `Accepted` (sau kiểm chứng chéo số liệu và cấu trúc tài liệu).
- **Implementation:** Tạo và cập nhật `tests/api-collection/*`, `tests/evidence/*`, `tests/LibraryManagement.Tests/*`, `docs/report/*`, `plans/*`, `AI-Usage/*`.
- **Verification:** `Passed` — `dotnet test -c Release` `45/45 PASSED`, `27/27` Live API PASSED, `11/11` SQL-vs-API MATCH, Playwright Desktop+Mobile E2E PASSED. Chi tiết tại `05-human-verification.md#AI-TV4-001`.
- **Reflection:** Việc tách rõ bằng chứng kiểm thử thật (`tests/evidence/`) và quy tắc trung thực cho các hạng mục chưa triển khai public giúp hồ sơ bàn giao minh bạch và có thể tự tin bảo vệ trước hội đồng.

---

## `AI-TV2-005` & `AI-TV4-002` — Azure Live Deployment Verification & GitHub Actions CD Wiring (`2026-12-15`, `TV2`, `TV3`, `TV4`)

- **Initial state:** Hệ thống đã được triển khai thực tế lên Azure (`https://ssi02-group05.eastasia.cloudapp.azure.com` qua Caddy HTTPS + Docker Compose), nhưng repository chưa có workflow CD Azure active và chưa có bộ kiểm chứng live + screenshots trên môi trường deployed.
- **AI action:**
  1. Tạo `.github/workflows/cd-azure.yml` (Zero Secrets) gồm Pre-deploy `.NET 10` build+test gate, bước SSH deploy (`AZURE_SSH_HOST`, `AZURE_SSH_USER`, `AZURE_SSH_KEY`) chạy `docker compose pull/up -d --build --wait`, và post-deploy health/Swagger/Frontend verification.
  2. Chạy bộ kiểm chứng non-destructive trên Azure: TLS/HTTPS, `/health`, `/api/health`, `/swagger/index.html`, `/`, 4-role login & RBAC, cross-reader isolation `403`, `7,312` books, `LoanStatusHistory`, Reports KPIs/drill-down, XML export & invalid XSD import `400` rollback (`37/37` PASS), cùng Playwright real-browser E2E Desktop `1440x900` & Mobile `390x844` (`29/29` PASS, `0` console/page/5xx errors, `scrollWidth=390`).
  3. Cập nhật đồng bộ `tests/evidence/deployed-e2e-report.md`, `tests/evidence/screenshots/deployed/*.png` (6 ảnh), `README.md`, `docs/deployment.md`, `plans/*.md`, `docs/report/*`, và `CHANGELOG.md`.
- **AI output:** `.github/workflows/cd-azure.yml`, `tests/evidence/deployed-e2e-report.md`, 6 screenshots Azure và bộ tài liệu đồng bộ trạng thái `13/14` deliverables.
- **Human evaluation:** Xác minh tuyệt đối không lưu IP, mật khẩu, hoặc private key vào `.github/workflows/cd-azure.yml` hay bất kỳ file tài liệu nào; ghi nhận observation thật về bảng `Inactive Items (5000)` trên `/Dashboard` (render toàn bộ 5,000 rows vào DOM nên ảnh full-page quá lớn, chuyển chụp viewport `1440x1100` để giữ bằng chứng rõ nét).
- **Decision:** `Modified` — Chỉnh cách gate GitHub Secrets qua step output (`configured=true/false`) để tránh lỗi syntax GitHub Actions và an toàn trên fork/PR không có secrets.
- **Implementation:** Tạo `.github/workflows/cd-azure.yml`, `tests/evidence/deployed-e2e-report.md`, `tests/evidence/screenshots/deployed/01..06*.png`, cập nhật docs/plans/report.
- **Verification:** `Passed` — `37/37` Live Azure API/TLS checks + `29/29` Playwright real-browser checks + `yaml.safe_load` hợp lệ. Chi tiết tại `05-human-verification.md#AI-TV2-005`.
- **Reflection:** Việc kiểm thử trực tiếp trên URL HTTPS thật sau reverse proxy Caddy xác nhận `ForwardedHeaders` và TLS Let's Encrypt hoạt động đồng bộ, không gặp lỗi Mixed Content hay tràn ngang trên mobile.

---

## `AI-TV4-003` — Test Plan, API Collection & chạy thật Phase 2 (API, Business Rule, Concurrency) (`2026-12-14`..`15`, `TV4`)

- **Initial state:** `2026-12-14`: chỉ có `docs/` Baseline v1.0, chưa có code. `2026-12-15`: `main` (`d69abd8`) đã có Backend TV1 (`src/Backend/LibraryManagement`, .NET 10), Frontend MVC TV3, XML/Reports TV2; `tests/` chưa có Test Plan, API collection hay evidence của TV4.
- **AI action:** (1) Soạn Test Plan từ `docs/` (ma trận Role × Endpoint, 5 giả thuyết boundary `BH-01..05`, SQL đối soát); (2) dựng collection `.http`; (3) sau khi đồng bộ `main`, đọc code Backend thật (controllers, DTO, `CirculationService`, `DbSeeder`, `LibraryDbContext`), lập bảng đối chiếu contract ↔ implementation, viết runner `run_api_tests.py` (stdlib, tự tạo dữ liệu, request song song có barrier, kiểm tra DB qua SqlClient) và `apply_results_to_plan.py`; (4) chạy Backend trên LocalDB riêng `LibraryManagementDb_TV4QA` và thực thi Phase 2.
- **AI output:** `tests/evidence/test-plan.md` v1.1 (160 test cases, §1.0 đối chiếu contract, §7 BUG-01..09), `tests/api-collection/` (10 file `.http` đã chỉnh theo API thật, runner, README), evidence `tests/evidence/p2/results.json` + `api-test-report.md`.
- **Human evaluation:** `Pending` — TV4 cần đọc lại Expected Result và 9 bug; TV1 xác nhận BUG-01..05/07..09, nhóm chốt BUG-06 (full vs partial payment).
- **Decision:** `Pending`
- **Implementation:** Các file nêu trên; cập nhật `plans/TV4-QA-DOCUMENTATION.md` (P1, P2), `plans/MASTER-ROADMAP.md`, `CHANGELOG.md`, `AI-Usage/README.md` §3 (hướng dẫn ghi nhật ký), `07-reflection.md` §4–§5.
- **Verification:** Runner chạy thật 3 lần (`1215122911`, `1215123128`, `1215123551` — cả 3 cùng tổng 86/12; các test đồng thời sai 4–5/5 lượt mỗi lần), lần chính thức `1215123551` (sau khi thêm che token trong evidence): **86 Pass / 12 Fail / 0 Blocked**, 443 HTTP requests; `ruff check`/`ruff format --check` sạch; `00-smoke.http` & `08-reports.http` chạy trên Backend trả đúng mã mong đợi.
- **Reflection:** Test plan viết trước theo contract lệch khá nhiều so với code thật (role, route, enum, phân trang) — phải đọc code và đối chiếu trước khi chạy, và ghi rõ lệch nào là bug nghiệp vụ, lệch nào chỉ là cú pháp contract. Test đồng thời là nhóm phát hiện lỗi nghiêm trọng nhất (vượt hạn mức, thu phạt 2 lần) mà test tuần tự không thấy.

---

## `AI-TV4-004` — Boundary, XML/XSD & đối chiếu Report (Phase 3–4) (`2026-12-15`, `TV4`)

- **Initial state:** Phase 2 đã chạy (86/12). Có `schemas/library-catalog.xsd`, 3 file XML mẫu, `XmlCatalogService`, `ReportService` (TV2 P4–P6 `DONE`); test plan nhóm Boundary còn viết theo contract v1.0.
- **AI action:** Đọc `XmlCatalogService`, `ReportService`, `ValidationAttributes`, `CirculationService` để lấy giới hạn thật; viết `run_phase34_tests.py` (SQL tính tay 7 chỉ số, drill-down, export; import XML + đếm 6 bảng trước/sau; `xmllint` validate độc lập; test biên ngày/hạn mức/độ dài/tiền/ngưỡng phạt/hết hạn giữ chỗ); chạy trên 2 DB QA mới; cập nhật test plan, `07-boundary.http`.
- **AI output:** Evidence `tests/evidence/p3/`, `tests/evidence/p4/`; test plan v1.2 (165 case, BH-01..06 có kết luận, BUG-10..15).
- **Human evaluation:** `Pending` — TV4 xác nhận Expected của `TC-BND-020/023` (phụ thuộc quyết định nhóm) và chọn rule sẽ chỉnh sau boundary testing.
- **Decision:** `Pending`
- **Implementation:** Như trên; plan TV4 P3/P4, `MASTER-ROADMAP.md`, `CHANGELOG.md`.
- **Verification:** P4 run `1215124434` (Seed gốc): 13/1/1; P3 run `1215124606` (DB mới): 29/6/0. Lần chạy P3 đầu tiên bị ngắt giữa chừng do lỗi runner (2 phase dùng chung bộ đếm → trùng email) nên đã sửa runner và chạy lại trên DB mới, không dùng kết quả lần lỗi.
- **Reflection:** Kiểm thử biên có giá trị nhất khi đối chiếu **nhiều lớp cùng một quy tắc** (DTO ↔ XSD ↔ export ↔ requirements): lỗi năm xuất bản, ISBN và trạng thái bản sao trong XML chỉ lộ ra khi so các lớp với nhau, không phải khi test từng endpoint riêng lẻ.

---

## `AI-TV4-005` — Tập dượt E2E local qua Frontend MVC (`2026-12-15`, `TV4`)

- **Initial state:** P2–P4 đã chạy trên API. Chưa có bản deploy (TV2 P8, TV3 P7 `TODO`), nên Phase 5 chính thức chưa thể chạy.
- **AI action:** Đọc Frontend MVC (`Program.cs`, controllers, `RequireRoleAttribute`, `UnauthorizedExceptionFilter`, views); viết `run_local_e2e.py` mô phỏng trình duyệt (cookie + antiforgery); chạy FE + BE local trên LocalDB mới.
- **AI output:** Evidence `tests/evidence/p5-local/`, test plan §4.11, BUG-16..19.
- **Human evaluation:** `Pending` — TV4 xác nhận lại bằng trình duyệt thật (đặc biệt 5 màn hình lỗi 500) trước khi gửi TV3.
- **Decision:** `Pending`
- **Implementation:** Như trên; plan TV4 P5, `MASTER-ROADMAP.md`, `CHANGELOG.md`.
- **Verification:** Run `1215133721`: 9/4/1. Lần chạy đầu cho kết quả nhiễu (token antiforgery lấy từ trang 500, alert ẩn của Dashboard bị đếm) — AI tự phát hiện khi kiểm tra thủ công HTML, sửa runner, chạy lại trên DB mới.
- **Reflection:** Kết quả "Fail" của test tự động phải được kiểm tra lại tận gốc (đọc HTML thật) trước khi báo bug: 2 trong 5 Fail của lần đầu là lỗi của chính runner.

---

## `AI-TV4-006` — Đối chiếu với PR #8, regression trên `main` `32412fc` & hợp nhất tài liệu (`2026-12-15`, `TV4`)

- **Initial state:** PR #9 (`docs/tv4-test-plan`, dựa trên `d69abd8`) vừa mở thì PR #8 (`feat/complete-ssi02`) đã merge vào `main` (`32412fc`): sửa nhiều bug TV4 báo, thêm test plan và nhật ký `AI-TV4-001/002` khác. PR #9 xung đột 8 file tài liệu; hai bộ tài liệu có kết luận trái ngược (PR #8 ghi P1–P6 `DONE`, TV4 ghi 19 bug mở).
- **AI action:** (1) Tạo worktree `main` mới, chạy Backend/Frontend thật trên LocalDB, mỗi phase một DB mới; (2) chạy lại `run_api_tests.py`, `run_phase34_tests.py --phase 3|4`, `run_local_e2e.py` và `dotnet test` bộ xUnit của nhóm; (3) so kết quả trước/sau từng case; (4) đọc diff code + contract mới để phân loại Fail còn lại là bug thật, rule đã đổi có chủ đích, hay runner lỗi thời; (5) thêm 4 case phủ phần PR #8 có mà runner chưa có (Admin role/status, register auto-membership, XXE, CSV injection); (6) merge `origin/main`, gộp `test-plan.md` (thêm §10 ánh xạ ID), `07-reflection.md`, plan, CHANGELOG; đánh số lại nhật ký TV4 cũ thành `AI-TV4-003..005`.
- **AI output:** `tests/evidence/test-plan.md` v1.3, `bug-report-by-owner.md` (8 bug còn mở + OQ-07), evidence `p2|p3|p4|p5-local` chạy lại, runner cập nhật.
- **Human evaluation:** `Pending` — TV4 xác nhận cách gộp (giữ test plan v1.3 làm bản chính, bản PR #8 tham chiếu qua git) và trạng thái phase trong plan.
- **Decision:** `Pending`
- **Implementation:** `tests/api-collection/run_api_tests.py`, `run_phase34_tests.py`, `run_local_e2e.py`; `tests/evidence/*`; `AI-Usage/01..07`; `plans/TV4-QA-DOCUMENTATION.md`, `plans/MASTER-ROADMAP.md`, `CHANGELOG.md`.
- **Verification:** P2 run `1215155204` → 95/5, sau khi cập nhật expected theo contract mới run cuối 97/3; P3 run `1215155428` 30/6; P4 run `1215155333` 14/1/1; P5-local run `1215154544` 13/0/1; xUnit 45/45; `ruff check` + `ruff format --check` sạch.
- **Reflection:** Một Fail sau khi code thay đổi có 3 nguồn khác nhau và phải tách bạch trước khi báo: bug thật (BUG-05), rule được đổi có chủ đích (waive reason `5→1`, Manager đọc `/users`, trả từng phần — cập nhật expected theo contract mới, ghi rõ lý do), và runner lỗi thời (marker màn hình phụ thuộc thứ tự sắp xếp). Ngược lại, bộ test xanh của nhóm chưa phủ `READY` nên không bắt được BUG-05.

---

## `AI-TV3-006` — Thiết kế & Tinh chỉnh Preview Giao diện Warm Academic Library (`2026-12-16`, `TV3`)

- **Initial state:** Frontend `LibraryManagement.Web` đang dùng giao diện Bootstrap mặc định (xanh dương); TV3 muốn thử nghiệm phong cách mới (**Warm Academic Library**) trên nhánh riêng `feat/tv3-ui-redesign` ở dạng các trang preview liên kết nhau trước khi áp dụng thật vào Razor Views.
- **AI action:** Đề xuất 3 phương án theme, tạo 4 trang preview HTML liên kết nhau (`preview-warm-academic.html`, `preview-books.html`, `preview-loans.html`, `preview-login.html`) và tinh chỉnh chi tiết theo từng phản hồi trực quan của TV3.
- **AI output:** Bộ 4 trang preview sử dụng bảng màu kem/xanh rêu/vàng đồng (`#FAF7F2`, `#1F4E46`, `#B45309`), font `Newsreader` + `Inter` (`17px`), nút nổi 3D (`.btn-3d`), menu `pointerdown` chuyển trạng thái ngay khi ấn (kèm hoàn tác `pointerleave`/`pointercancel`), nút Home icon+chữ đổi màu tạm khi ấn, SVG minh họa thư viện, và error box đỏ toàn khung.
- **Human evaluation:** TV3 kiểm tra từng chi tiết trên trình duyệt thực tế và yêu cầu sửa: đồng bộ màu 4 KPI box cùng chức năng, không để chữ trùng màu nền box, bỏ khung bao quanh tên/role, tăng kích thước badge trạng thái, chuyển nút role thành nút nổi 3D, hạ chiều cao nút header giữ tỉ lệ thanh điều hướng, và giữ nguyên code Frontend thật cho tới khi chốt hoàn toàn.
- **Decision:** `Modified` — Điều chỉnh nhiều vòng trên bản preview theo đánh giá trực quan của TV3, giữ `src/Frontend/LibraryManagement.Web/` nguyên vẹn.
- **Implementation:** Cập nhật nhánh `feat/tv3-ui-redesign` và 4 file preview HTML trong thư mục scratch; ghi nhận nhật ký `AI-TV3-006` vào `AI-Usage/`.
- **Verification:** `Passed (Visual Browser Preview)` — TV3 mở và kiểm tra trực tiếp trên trình duyệt; `Pending` áp dụng vào `_Layout.cshtml`/`site.css` và build Docker.
- **Reflection:** Việc dựng bộ preview HTML độc lập giúp tinh chỉnh nhanh chi tiết UI/UX (màu sắc, tương phản badge, hiệu ứng nút 3D) mà không phải rebuild container Docker sau mỗi lần thử nghiệm nhỏ.
