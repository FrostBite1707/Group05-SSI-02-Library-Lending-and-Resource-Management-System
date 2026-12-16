# 04 — Output Evaluation

Ghi nhận quá trình các thành viên (**TV1**, **TV2**, **TV3**) đánh giá phản biện kết quả do AI tạo ra theo mã định danh duy nhất (`AI-TV1-*`, `AI-TV2-*`, `AI-TV3-*`): AI làm tốt điểm nào, sai hoặc chưa phù hợp ở điểm nào, và con người đã chỉnh sửa/từ chối ra sao.

---

## `AI-TV2-001` — Đánh giá hạ tầng Repo, Docs, Plans, Docker & CI/CD (`2026-12-03`, `TV2`)

*(Trước đây ghi `AI-001`)*

- **Điểm đạt yêu cầu:**
  - Bao quát đầy đủ phạm vi đề tài SSI-02: 4 roles (`ADMINISTRATOR`, `LIBRARIAN`, `READER`, `LIBRARY_MANAGER`), nghiệp vụ mượn/trả/gia hạn/đặt trước/phạt, XML/XSD và 7 chỉ số tổng hợp báo cáo.
  - Phân tách trách nhiệm Single Primary Owner rõ ràng giữa TV1, TV2, TV3, TV4 để tránh trùng lặp công việc.
- **Điểm cần chỉnh sửa / loại bỏ (Human Review):**
  1. **Tránh overengineering:** Không chia nhỏ Backend thành nhiều tầng Clean Architecture phức tạp hay thêm Redis/Kafka/Kubernetes; giữ đúng mô hình 1 project ASP.NET Core Web API + 1 test project + 1 Frontend MVC.
  2. **Không tạo project BE/FE giả:** TV2 chưa được tự ý tạo sẵn `LibraryManagement.Api` hay SPA giả để làm CI xanh ảo; phần `backend-ci` trong `ci.yml` giữ dạng điều kiện chờ TV1 ở Phase 1–2.
  3. **Chính xác công cụ SQL Server 2022 CU16:** Kiểm tra và cố định đường dẫn `sqlcmd` là `/opt/mssql-tools18/bin/sqlcmd` (thay vì `/opt/mssql-tools/bin/sqlcmd` của các phiên bản cũ dễ gây lỗi healthcheck) kèm cờ `-C`.
- **Kết luận đánh giá:** `Modified` — Đã điều chỉnh trước khi hoàn tất các file cấu hình và tài liệu.

---

## `AI-TV1-002` — Đánh giá Thiết kế Database của Claude (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-002` TV1)*

- **Điểm đạt yêu cầu:**
  - Thiết kế đầy đủ 17 bảng nghiệp vụ và hỗ trợ (`1.1`–`1.17`) với tên cột, kiểu dữ liệu, `CHECK` constraints, `UNIQUE` constraints, partial unique indexes (1 `ACTIVE` membership/reader, 1 `ACTIVE` loan/copy, không trùng reservation `PENDING`/`READY` cho cùng reader + book), và bảng 22 quan hệ rõ ràng.
  - Đưa ra 13 Assumptions thực tế (tách `books` vs `copies`, `loans` vs `returns`, ISBN-13 không gạch nối đồng bộ XSD, `readers.user_id` nullable cho walk-in reader, soft delete bằng status `WITHDRAWN`/`CLOSED`).
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Thiếu 2 bảng đã khai báo ở phần mở đầu:** Phần giới thiệu ghi *"19 tables... XML import logging, and AI-use evidence"* và Quan hệ #22 liệt kê `xml_import_logs`, `ai_usage_logs`, nhưng nội dung chi tiết bị dừng ở `1.17 payments` (thiếu `1.18` và `1.19`).
  2. **Sai HTTP method trong Assumption #4:** Claude viết *"A scheduled job (or the `GET /penalties/calculate` endpoint) writes the penalties rows"* — thao tác tạo/cập nhật bản ghi phạt không được dùng `GET`.
  3. **Cú pháp PostgreSQL chưa khớp SQL Server:** Dùng regex `~`, ép kiểu `::date`, `CURRENT_DATE`, `BOOLEAN` theo PostgreSQL trong khi backend nhóm dùng SQL Server 2022 (`Microsoft.EntityFrameworkCore.SqlServer`).
- **Hành động chỉnh sửa hoặc từ chối:**
  - Chuyển đổi toàn bộ cú pháp sang SQL Server khi triển khai EF Core ở `AI-TV1-003`.
  - Đính chính endpoint batch tính phạt thành `POST /penalties/calculate` khi thiết kế DTO & API.
  - Không tự bịa cột cho `xml_import_logs` và `ai_usage_logs`, giữ ở trạng thái chờ schema chính thức.
- **Kết luận đánh giá:** `Modified` — Dùng làm nền tảng schema chính thức sau khi rà soát và hiệu chỉnh các lỗi trên.

---

## `AI-TV1-003` — Đánh giá Entities & EF Core `LibraryDbContext` (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-003` TV1)*

- **Điểm đạt yêu cầu:**
  - Ánh xạ chính xác 17 bảng (`1.1`–`1.17`) với `[Table]`, `[Column]` snake_case, khóa chính/khóa ngoại, kiểu `decimal(10,2)` / `decimal(8,2)` và toàn bộ quan hệ tương ứng.
  - Bổ sung `[NotMapped] IsOverdue` trên `Loan` đúng nguyên tắc derived status của thiết kế DB.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Ràng buộc unique trên cột nullable trong SQL Server:** Nếu chỉ dùng `.IsUnique()` mặc định cho `readers.user_id`, `loans.reservation_id`, `payments.reference_no`, SQL Server sẽ chỉ cho phép tối đa 1 dòng `NULL`.
  2. **Multiple cascade paths & T-SQL check constraints:** Cần chuyển `~` và `::date` sang T-SQL, đồng thời tránh `Cascade` đa nhánh gây lỗi khi chạy migration SQL Server.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Dùng `.HasFilter("[user_id] IS NOT NULL")` / `.HasFilter("[reservation_id] IS NOT NULL")` / `.HasFilter("[reference_no] IS NOT NULL")`, cùng `.HasFilter("[status] = 'ACTIVE'")` và `.HasFilter("[status] IN ('PENDING', 'READY')")`.
  - Dùng T-SQL `LIKE` / `NOT LIKE` / `CAST([loan_date] AS DATE)`, đặt `DeleteBehavior.Restrict` cho các FK hội tụ (giữ `Cascade` cho `book_authors -> books`).
- **Kết luận đánh giá:** `Modified` — Đạt yêu cầu biên dịch trên `.NET 10` + `EF Core SqlServer`.

---

## `AI-TV1-004` — Đánh giá Thiết kế DTO của Claude (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-004` TV1)*

- **Điểm đạt yêu cầu:**
  - Định hình rõ nguyên tắc an toàn dữ liệu (không lộ `password_hash`, không nhận `due_date`, `issued_by`, `queue_position`, `penalty.amount` từ client, tách hành động `POST /loans/{id}/renew` thay vì `PUT` đổi status).
  - Bổ sung `CreateBookRequest` với kiểm tra ISBN-13 checksum, `BookListItemResponse` nhẹ cho danh sách, summary DTOs (`BookSummary`, `CopySummary`, `ReaderSummary`, `UserSummary`) tránh payload phình to, và đính chính `POST /penalties/calculate`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Đánh số mục nhảy cóc (Section 10 -> Section 13):** Thiếu phần DTO cho XML Import/Export và AI Logs (Section 11–12), đúng với phạm vi backend lõi của TV1 nhưng cần ghi chú rõ để TV2 bổ sung sau.
  2. **Chưa lưu prompt gốc trong `prompt log.docx`:** Ô `Content` của `PromptID = 3` bị trống, cần bổ sung nếu truy xuất được từ lịch sử chat Claude.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Giữ phạm vi Sections 0–10, 13–14 cho DTO backend lõi của TV1; bổ sung ghi chú cho `ReturnLoanRequest` dùng chung và `CreatePaymentResponse` khi cài đặt C# ở `AI-TV1-005`.
- **Kết luận đánh giá:** `Modified` — Đạt chuẩn để chuyển sang cài đặt C# DTOs.

---

## `AI-TV1-005` — Đánh giá Bộ DTOs & Validation C# (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-005` TV1)*

- **Điểm đạt yêu cầu:**
  - Bao phủ toàn bộ DTO cho 10 nhóm chức năng và giữ nguyên tắc bất biến (`Isbn`, `CopyCode`, `CardNumber` không có trong `Update*Request`).
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Enum serialization mặc định của `System.Text.Json`:** Nếu không cấu hình converter, enum C# sẽ serialize thành số nguyên thay vì chuỗi uppercase khớp với XSD/DB.
  2. **Tính dùng chung của `ReturnLoanRequest` và `PaymentResponse`:** Cần hỗ trợ cả `POST /loans/{loanId}/return` và `POST /returns`; ngoài ra response khi tạo payment cần thêm `penaltyStatus` và `remainingBalance` mà không làm phình `PenaltyResponse.Payments`.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Thêm `RoleName`, `RenewBlockReason` và `[JsonConverter(typeof(JsonStringEnumConverter))]` trực tiếp vào `Models/Enums.cs`.
  - Thêm `LoanId?` và `CopyCode?` vào `ReturnLoanRequest`; tạo `CreatePaymentResponse : PaymentResponse`; cài đặt `Isbn13Attribute` (modulo-10 checksum) và `PasswordComplexityAttribute`.
- **Kết luận đánh giá:** `Modified` — Hoàn chỉnh bộ DTO và validation.

---

## `AI-TV1-006` — Đánh giá CRUD API, Services, RBAC & Exception Handling (`2026-12-04`, `TV1`)

*(Trước đây ghi `AI-006` TV1)*

- **Điểm đạt yêu cầu:**
  - Triển khai đầy đủ 14 controllers, tách biệt 3 services (`ReaderService`, `CirculationService`, `DashboardService`), transaction an toàn khi đăng ký bạn đọc, tạo phiếu mượn, trả sách + tự động kích hoạt hàng đợi đặt trước `READY` và tính phạt.
  - Chuẩn hóa toàn bộ phản hồi lỗi (`400`, `401`, `403`, `404`, `409`, `500`) theo `ErrorResponse`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Lỗi biên dịch `CS1061` ở `Program.cs`:** AI viết `context.Request.Path.Value` trong `InvalidModelStateResponseFactory`, nhưng `ActionContext` phải đi qua `context.HttpContext.Request.Path.Value`.
  2. **Ranh giới phân quyền & secrets mẫu:** Tách quyền dashboard `LIBRARIAN` (3 API vận hành) vs `LIBRARY_MANAGER`/`ADMINISTRATOR` (cả 4 API phân tích); tách JWT secret/seed dev khỏi production config.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Sửa `Program.cs:122` và chạy lại `dotnet build` xác nhận `0 Error(s)`; áp dụng `[Authorize(Roles = ...)]` và kiểm tra chặt `User.IsReaderOnly()`.
- **Kết luận đánh giá:** `Modified` — Đã sửa lỗi build, hoàn thiện phân quyền và chuẩn hóa phản hồi lỗi.

---

## `AI-TV1-007` — Đánh giá API Đăng ký Tài khoản `POST /auth/register` (`2026-12-05`, `TV1`)

*(Trước đây ghi `AI-007` TV1)*

- **Điểm đạt yêu cầu:**
  - Tách biệt `POST /auth/register` (công khai) với `POST /users` (`ADMINISTRATOR`) và `POST /readers` (`ADMINISTRATOR,LIBRARIAN`).
  - Luôn ép role `READER` ở backend và liên kết hồ sơ `Reader` có sẵn nếu chưa có tài khoản (`UserId == null`).
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  - Không tự ý cấp `Membership` trả phí miễn phí khi tự đăng ký; tái sử dụng `GenerateUniqueCardNumberAsync` tránh trùng lặp code.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Giữ nguyên luồng cấp/gia hạn membership qua nhân viên thư viện và trả về `201 Created` kèm `LoginResponse`.
- **Kết luận đánh giá:** `Accepted` — Phù hợp yêu cầu bảo mật và mô hình dữ liệu hiện tại.

---

## `AI-TV2-002` — Đánh giá XML Schema (`library-catalog.xsd`) & 3 file mẫu (`2026-12-09`, `TV2`)

*(Trước đây ghi `AI-004` TV2)*

- **Điểm đạt yêu cầu:**
  - Cấu trúc `<LibraryCatalog>` rõ ràng (`Publication`, `Authors/Author`, `Copies/Copy`), đầy đủ 3 file mẫu kiểm thử cả schema error và business rollback.
- **Điểm sai / thiếu phát hiện bởi con người:**
  1. **Lỗi tương thích W3C XSD 1.0 regex:** AI thường sinh `<xs:pattern value="^...$"/>` theo thói quen PCRE/JS; trong W3C XSD 1.0, `^` và `$` bị hiểu là ký tự chữ bình thường khiến mọi ISBN hợp lệ đều bị từ chối.
  2. **Kiểm tra độ dài `ISBN`:** Mẫu đơn giản ban đầu có nguy cơ cho lọt chuỗi ngắn (`1234`), cần ràng buộc rõ `minLength="10"` / `maxLength="17"` kết hợp pattern `97[89]([\- ]?[0-9]){10}|([0-9][\- ]?){9}[0-9Xx]`.
- **Hành động chỉnh sửa hoặc từ chối:** Loại bỏ hoàn toàn `^` và `$` trong `schemas/library-catalog.xsd`, thêm ràng buộc độ dài/năm `1450..2100` và kiểm thử 10 ca biên trên W3C XSD 1.0 validator.
- **Kết luận đánh giá:** `Modified` — Đạt 100% ca kiểm thử biên W3C XSD 1.0.

---

## `AI-TV3-002` — Đánh giá chuyển đổi stack Frontend & Khung Tuần 1 (`2026-12-11`, `TV3`)

*(Trước đây ghi `AI-002` TV3)*

- **Điểm đạt yêu cầu:**
  - Kiến trúc Frontend gọn nhẹ bằng ASP.NET Core MVC (.NET 8), bám sát `docs/api-contract.md` (`camelCase` error envelope, 4 roles chuẩn, xử lý `401` tập trung qua `AuthHeaderHandler` + `UnauthorizedExceptionFilter`).
  - Quy trình commit tách bạch theo từng bước (`e2a978e`..`dd41ef9`) trên nhánh tính năng `feat/tv3-mvc-setup`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Stack đề xuất ban đầu chưa phù hợp:** AI mặc định khởi tạo React + TypeScript + Vite (Node.js), phát sinh thêm runtime Node/npm ngoài hệ sinh thái `.NET` của Backend.
  2. **Ranh giới sở hữu hạ tầng:** Khi chuyển Frontend sang `.NET`, các cấu hình CI/Docker cũ của TV2 (`frontend-ci` dùng `npm`, `frontend.Dockerfile.template` dùng `node:20-alpine`) được giữ nguyên để TV2 chủ động đồng bộ ở bước tích hợp theo `AGENTS.md`.
- **Hành động chỉnh sửa hoặc từ chối:** TV3 dừng tiến trình khởi tạo Vite, yêu cầu chuyển toàn bộ kế hoạch sang ASP.NET Core MVC và chỉ cập nhật phạm vi Frontend (`plans/TV3-FRONTEND.md`, `src/Frontend/`, `docs/`).
- **Kết luận đánh giá:** `Modified` — Đã chuyển đổi sang ASP.NET Core MVC và build kiểm chứng thành công.

---

## `AI-TV2-003` — Đánh giá XML Import/Export & Reporting APIs trên `origin/develop` (`2026-12-12`, `TV2`)

*(Trước đây ghi `AI-005` TV2)*

- **Điểm đạt yêu cầu:**
  - `XmlCatalogService` tách riêng bước validate XSD trước khi mở transaction `DbContext`, thu thập lỗi kèm dòng/cột `camelCase`; `ReportService` cài đặt đủ 7 chỉ số SSI-02, 6 dimensions `drill-down` và export `csv`/`json`/`xml`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Encoding XML Export:** Đề xuất dùng `StringWriter` mặc định của .NET tạo XML declaration `encoding="utf-16"`, xung đột với byte stream HTTP UTF-8 (`lxml`/`xmllint` sẽ lỗi parse).
  2. **Đồng bộ container & dữ liệu mẫu:** `docker-compose.yml` ban đầu khóa cứng `profiles:`, cần kiểm chứng thực tế cả 3 container (`sqlserver`, `backend .NET 10`, `frontend .NET 8`) cùng chạy trước khi gỡ `profiles:`.
- **Hành động chỉnh sửa hoặc từ chối:** Từ chối dùng `StringWriter` mặc định; viết trực tiếp qua `MemoryStream` + `XmlWriter` với `new UTF8Encoding(false)` để xuất XML UTF-8 không BOM đạt round-trip XSD; gỡ `profiles:` sau khi chứng minh `docker compose up -d --build --wait` healthy.
- **Kết luận đánh giá:** `Modified` — Đã kiểm chứng runtime đầy đủ qua Docker Compose trên nhánh `origin/develop`.

---

## `AI-TV3-003` — Đánh giá triển khai Phase 3–6 & Chuẩn bị Deploy Phase 7 (`2026-12-14`, `TV3`)

*(Trước đây ghi `AI-003` TV3)*

- **Điểm đạt yêu cầu:**
  - Giao diện sử dụng dữ liệu thật qua `IApiClient`, hỗ trợ đầy đủ `camelCase` error envelope, `401` redirect và responsive Bootstrap tới `390px`.
  - `DashboardModels` hỗ trợ cả `availabilityRatePercent`/`averageLoanDurationDays` theo `docs/api-contract.md` và `availabilityRate`/`avgLoanDurationDays`; `DashboardController` chặn `fromDate > toDate` và từ chối `dimension=all`.
  - `appsettings.Production.json` để trống `ApiSettings:BaseUrl` để ép cấu hình qua biến môi trường `ApiSettings__BaseUrl`, kết hợp `ForwardedHeadersOptions` khi chạy sau reverse proxy.
- **Điểm cần lưu ý / tiếp tục xác minh:**
  - Toàn bộ luồng runtime (upload 3 mẫu XML, số liệu thật trên Dashboard, drill-down và deploy URL) ở trạng thái `Pending` cho tới khi TV1/TV2 hoàn thiện Backend và Deployed URL.
- **Kết luận đánh giá:** `Accepted` — Code biên dịch & publish sạch, sẵn sàng tích hợp khi Backend hoàn tất.

---

## `AI-TV1-008` — Đánh giá Lọc CSV & Seed Dữ liệu Sách từ `google_books_dataset.csv` (`2026-12-15`, `TV1`)

*(Trước đây ghi `AI-008` TV1)*

- **Điểm đạt yêu cầu:**
  - Đối chiếu chính xác từng thuộc tính của `Models/Book.cs` (`Isbn`, `Title`, `Subtitle`, `PublisherId`, `CategoryId`, `PublicationYear`, `Language`, `PageCount`, `Description`, `CreatedBy`) và quan hệ tác giả (`BookAuthors`/`Author`) mà `BooksController` (`GET /books`, `GET /books/{id}`) cần hiển thị.
  - Lọc bỏ đúng 11 cột thừa (`book_id`, `average_rating`, `ratings_count`, `preview_link`, `info_link`, `isbn_10`, `list_price`, `currency`, `buyable`, `search_category`, `thumbnail`) và chuẩn hóa dữ liệu đầu vào trước khi nạp.
  - Thiết kế `DbSeeder.SeedBooksFromCsvAsync` theo hướng idempotent (`if (await db.Books.AnyAsync()) return;`), xử lý theo batch 500 bản ghi trong transaction nên nạp 7.300 sách + bảng liên quan hoàn tất trong vài giây.
- **Điểm sai / thiếu / cần xử lý phát hiện trong quá trình kiểm tra:**
  1. **Ràng buộc dữ liệu thực tế trong CSV:** Có 809 dòng mang giá trị `page_count = 0.0` (vi phạm `CK_books_page_count`), nhiều dòng thiếu `isbn_13`, thiếu `title`/`published_date`, hoặc có biến thể chữ hoa/thường (`Random House` vs `RANDOM HOUSE`, `Fiction` vs `FICTION`) sẽ gây lỗi unique index trên collation mặc định của SQL Server.
  2. **Lỗi escape dấu nháy khi chạy lệnh Python lần đầu** và còn sót 2 file log tạm (`seed_out.log`, `seed_err.log`) sau khi dừng tiến trình test API; đã phát hiện và xử lý dọn sạch ngay trong phiên làm việc.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Chuyển `page_count <= 0` thành `null`, chuẩn hóa `language` về mã ISO 2 ký tự chữ thường, gán mặc định `"Unknown Publisher"` / `"Uncategorized"` khi thiếu, và chuẩn hóa key theo `OrdinalIgnoreCase` cả trong CSV lẫn `EnsureLookupAsync`.
  - Xóa 2 file log tạm và giữ nguyên `[Authorize]` trên `BooksController`.
- **Kết luận đánh giá:** `Accepted` — Dữ liệu CSV sạch, seeding ổn định và API `GET /books` hiển thị đúng dữ liệu sách.

---

## `AI-TV3-004` — Đánh giá Kịch bản Kiểm thử Thủ công Runtime (`2026-12-15`, `TV3`)

*(Trước đây ghi `AI-004` TV3)*

- **Điểm đạt yêu cầu:**
  - Trình tự kiểm thử hợp lý (xác thực `401` và phân quyền 4 roles trước khi đi vào CRUD, XML và Dashboard).
  - Bám sát các route thực tế của `LibraryManagement.Web` (`/Account/Login`, `/Account/AccessDenied`, `/XmlCatalog`, `/Dashboard`, `/Books?availableOnly=true`) và lệnh chạy trên shell `fish`.
- **Điểm cần lưu ý / tiếp tục xác minh:**
  - Toàn bộ các mục trong checklist chỉ mới ở trạng thái chuẩn bị (`Pending`), kết quả Pass/Fail thực tế sẽ được ghi nhận vào `05-human-verification.md` sau khi chạy cùng Backend API.
- **Kết luận đánh giá:** `Accepted` — Đủ điều kiện dùng cho kiểm thử thủ công Phase 1–6.

---

## `AI-TV2-004` — Đánh giá Tích hợp TV2 trên nền `origin/main` (`2026-12-15`, `TV2`)

- **Điểm đạt yêu cầu:**
  - Tái sử dụng đúng các thành phần đã kiểm chứng của TV2 (`XmlCatalogService`, `ReportService`, `JwtTokenService.ResolveSecret`, `ApiRoutePrefixConvention`, `DefaultCors`, Dockerfiles non-root `USER app`, `ci.yml` `.NET 10`+`.NET 8`) mà không xâm phạm mã nguồn `Models/`, `LibraryDbContext.cs`, `Migrations/`, `CirculationService.cs`, `google_books_dataset.csv` của TV1 hay các màn hình nghiệp vụ của TV3.
  - `ReportService` xuất `ReportDrillDownLoanDto` phẳng khớp TV3 `LoanDto` (`id`, `readerId`, `copyCode`, `status` = `Overdue`/`Active`/`Returned`/`Lost`, `renewalCount`) và trung hòa CWE-1236 trên CSV export.
- **Điểm sai / thiếu / xung đột phát hiện khi tích hợp lên `main`:**
  1. **Lỗi biên dịch `CS0121` trong TV1 `UsersController.cs`:** Ban đầu thêm overload `MappingHelpers.ToUserResponse(User, long?)` làm `Users.Select(MappingHelpers.ToUserResponse)` bị ambiguous với `Func<User, int, UserResponse>` của LINQ. Đã đổi tên thành `MappingHelpers.ToUserResponseWithReaderId` để giữ nguyên `UsersController.cs` của TV1.
  2. **Nguy cơ phình file XML Export từ 7.300 sách CSV:** `main` có sẵn 7.300 sách từ `google_books_dataset.csv` chưa có bản sao vật lý (`Copies`); cần giữ điều kiện `Copies.Any() && BookAuthors.Any()` trong `ExportCatalogAsync` để chỉ export các đầu sách có bản sao hợp lệ XSD.
  3. **Khác biệt `LoanStatus` và `CopyStatus` trên `main`:** `main` chỉ có `LoanStatus` (`ACTIVE`, `RETURNED`, `LOST`) và `CopyStatus` (`AVAILABLE`, `ON_LOAN`, `ON_HOLD`, `DAMAGED`, `LOST`, `WITHDRAWN`), không có `RENEWED`/`OVERDUE`/`Inactive`; cần ánh xạ tường minh sang trạng thái XSD và suy diễn `Overdue` động khi `Return == null && Status == ACTIVE && DueDate < today`.
  4. **Chênh lệch contract liên nhóm TV1 BE <-> TV3 FE:** Phát hiện TV1 trả `PagedResponse<T>` trên 6 endpoint list mà TV3 deserialize `List<T>`, cùng khác biệt DTO/route ở `Books`, `Readers`, `Loans`, `Penalties` — thuộc phạm vi TV1/TV3 nên ghi nhận minh bạch trong `docs/api-contract.md` thay vì tự ý sửa đè code thành viên khác.
- **Hành động chỉnh sửa hoặc từ chối:** Áp dụng `Rejected` & `Modified` cho toàn bộ 4 điểm trên; bảo toàn `SeedBooksFromCsvAsync` và bổ sung `Seed:DemoData` idempotent; thêm `DashboardController.LoadCategoriesAsync` hỗ trợ cả `PagedResult<CategoryDto>` và `List<CategoryDto>`.
- **Kết luận đánh giá:** `Rejected` & `Modified` — Đã pass build/format/XSD/Compose static checks; đang chờ `@tv2-verifier` xác minh Live Docker Compose E2E và bộ tests `tests/LibraryManagement.Tests/`.

---

## `AI-TV4-003` — Đánh giá Test Plan, Runner & kết quả Phase 2 (`2026-12-15`, `TV4`)

- **Điểm đạt yêu cầu (AI tự kiểm, chờ TV4 xác nhận):** Bao phủ 5/5 business rules, 4 roles + Anonymous, concurrency (a)–(c) theo `TV4-P2-T5` và thêm pay-vs-waive, double-return; mọi kết quả lấy từ output thật; không commit mật khẩu (dùng `.env` bị ignore); runner không đụng DB của thành viên khác (DB QA riêng).
- **Điểm AI đã tự sửa trong quá trình làm (cần TV4 biết khi bảo vệ):**
  1. Test plan v1.0 viết theo contract (`/pay`, `copyId`, `token`, role PascalCase) — sai so với code thật; đã thêm §1.0 đối chiếu và sửa collection.
  2. Ban đầu runner tìm copy bằng `GET /copies?q=` — API không hỗ trợ `q`, đổi sang lọc `bookId`.
  3. Nhãn `startedUtc` trong evidence thực chất là thời điểm kết thúc — đổi thành `finishedUtc`.
- **Điểm cần TV4/TV1/TV2 soát kỹ:** Expected Result dựa trên đề bài + đề xuất nhóm; 4 case Fail thuộc loại "lệch contract" (BUG-06..09) có thể được giải quyết bằng sửa tài liệu thay vì sửa code — cần nhóm quyết định.
- **Hành động chỉnh sửa hoặc từ chối:** `Pending` (ghi sau khi review).
- **Kết luận đánh giá:** `Pending`

---

## `AI-TV4-004` — Đánh giá runner & kết quả Phase 3–4 (`2026-12-15`, `TV4`)

- **Điểm đạt yêu cầu (AI tự kiểm, chờ TV4 xác nhận):** SQL tính tay viết độc lập với LINQ của `ReportService` (đối chiếu thật, không chép công thức); validate XSD bằng công cụ độc lập (`xmllint`, không dùng `XmlSchemaSet` của Backend); Phase 4 chạy trên Seed Data gốc chưa có dữ liệu test.
- **Điểm AI đã tự sửa:** (1) runner sinh email trùng giữa Phase 3 và 4 → lần chạy P3 đầu bị ngắt, kết quả bị loại; (2) case `TC-XML-002` trong lần chạy lại thứ nhất fail do DB đã có file mẫu từ lần bị ngắt → chạy lại trên DB mới; (3) Expected nhóm Boundary đổi từ contract v1.0 sang giới hạn thật (ví dụ `fullName` 120 chứ không phải 150).
- **Điểm cần TV4/nhóm soát kỹ:** `TC-BND-017/020/023` có Expected dựa trên nguyên tắc "một quy tắc thống nhất" / requirements đề xuất — có thể kết luận ngược nếu nhóm chọn sửa tài liệu thay vì sửa code.
- **Hành động chỉnh sửa hoặc từ chối:** `Pending`.
- **Kết luận đánh giá:** `Pending`

---

## `AI-TV4-005` — Đánh giá tập dượt E2E local (`2026-12-15`, `TV4`)

- **Điểm đạt (AI tự kiểm):** Đi qua đúng tầng Frontend (không gọi thẳng API) để kiểm luồng người dùng; xác minh kết quả bằng DB/API độc lập; ghi rõ đây là tập dượt, không đánh dấu `TC-E2E-*` là đã chạy.
- **Điểm AI đã tự sửa:** (1) lấy antiforgery token từ trang lỗi 500 → POST bị `400` giả; (2) đếm alert nằm trong `<script>`/`d-none` của Dashboard → báo lỗi giả; (3) test `401` ban đầu dùng trang đang lỗi 500 làm mốc "trước khi khóa".
- **Điểm cần TV4 soát:** Chạy FE bằng `DOTNET_ROLL_FORWARD=Major` (runtime 10 thay vì 8) — nên chạy lại trên máy có .NET 8 hoặc Docker `frontend` để chắc không có khác biệt runtime; 390px/loading chưa kiểm (cần trình duyệt).
- **Hành động chỉnh sửa hoặc từ chối:** `Pending`.
- **Kết luận đánh giá:** `Pending`

---

## `AI-TV4-006` — Đánh giá regression & hợp nhất sau PR #8 (`2026-12-15`, `TV4`)

- **Điểm đạt (AI tự kiểm):** Không chép số liệu của PR #8 mà chạy lại độc lập; mỗi phase một DB mới; so trước/sau theo từng Test ID; tự chạy `dotnet test` để xác nhận 45/45 thay vì trích dẫn.
- **Điểm AI đã tự sửa:** (1) `TC-BND-018` chuyển Fail do rule đổi `5..255 → 1..255` có chủ đích — viết lại case theo rule mới (thêm biên rỗng/khoảng trắng), giữ kết quả cũ làm bằng chứng "trước"; (2) `TC-LOC-002/005` Fail giả do Admin có thêm menu `Users` và marker phụ thuộc thứ tự sắp xếp — kiểm HTML thật rồi mới sửa runner; (3) `TC-RET-004` trước chỉ kiểm có key "history" — siết thành kiểm chuỗi `ACTIVE → … → RETURNED`; (4) `TC-SEC-018`, `TC-PEN-002` đổi expected theo contract mới (có ghi lý do, đóng BUG-06/07 theo contract chứ không theo code).
- **Điểm cần TV4 soát:** Cách gộp `test-plan.md` (giữ v1.3, PR #8 qua §10 + git); trạng thái phase trong plan (P2/P4 để `IN PROGRESS` vì BUG-05, BUG-15 chạm tiêu chí nghiệm thu); `TC-SEC-019` có thao tác tự hạ quyền Admin (runner tự khôi phục qua SQL nếu guard hỏng — chỉ chạy trên DB QA); OQ-07.
- **Hành động chỉnh sửa hoặc từ chối:** `Pending`.
- **Kết luận đánh giá:** `Pending`

---

## `AI-TV3-006` — Đánh giá Preview Giao diện Warm Academic Library (`2026-12-16`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Bộ 4 trang preview liên kết trơn tru (`Dashboard`, `Books`, `Loans`, `Login`), giữ được bản sắc thư viện học thuật, dễ đọc trên nền kem và không ảnh hưởng tới code `.NET 10` đang chạy ổn định.
  - Xử lý tốt hiệu ứng nút nổi 3D không bị Bootstrap override màu sau khi click, đồng thời bắt `pointerdown` kèm hoàn tác `pointerleave`/`pointercancel` cho cảm giác phản hồi tức thì.
- **Điểm sai / thiếu / chưa ưng ý phát hiện bởi con người:**
  1. Ban đầu AI tô 4 KPI box bằng 4 màu khác nhau (xanh, đỏ, trắng, vàng) gây rối mắt và dễ nhầm với hộp báo lỗi; cũng có lúc đặt chữ xanh trên nền xanh làm giảm độ tương phản.
  2. Badge `Status` và nút role ban đầu nhỏ, chật, có khung thừa bao quanh tên + role; nút trên header cao làm header mất cân đối khi lên 3D.
- **Hành động chỉnh sửa hoặc từ chối:** Yêu cầu AI đồng bộ 4 KPI box cùng tông, tách màu chữ khỏi màu nền box, làm to & đậm badge, bỏ khung thừa ở name tag, hạ chiều cao nút header và bổ sung nút Home icon+chữ đổi màu tạm khi ấn.
- **Kết luận đánh giá:** `Modified` — Đã tinh chỉnh đạt yêu cầu trên bản preview, chờ TV3 xác nhận hoàn thành để áp dụng vào `LibraryManagement.Web`.
