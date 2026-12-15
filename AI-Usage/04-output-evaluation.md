# 04 — Output Evaluation — Phần đóng góp của TV1

Ghi nhận quá trình **TV1** đánh giá phản biện kết quả do **Claude Sonnet 5.5** và **Antigravity / Gemini 4.0 Hydrogen** tạo ra (phục vụ Pull Request gộp vào `AI-Usage/04-output-evaluation.md`): AI làm tốt điểm nào, sai hoặc chưa phù hợp ở điểm nào, và con người đã chỉnh sửa/từ chối ra sao.

---

## `AI-002` — Đánh giá Thiết kế Database của Claude (`2026-12-04`, `TV1`)

- **Điểm đạt yêu cầu:**
  - Thiết kế đầy đủ 17 bảng nghiệp vụ và hỗ trợ (`1.1`–`1.17`) với tên cột, kiểu dữ liệu, `CHECK` constraints, `UNIQUE` constraints, partial unique indexes (1 `ACTIVE` membership/reader, 1 `ACTIVE` loan/copy, không trùng reservation `PENDING`/`READY` cho cùng reader + book), và bảng 22 quan hệ rõ ràng.
  - Đưa ra 13 Assumptions thực tế (tách `books` vs `copies`, `loans` vs `returns`, ISBN-13 không gạch nối đồng bộ XSD, `readers.user_id` nullable cho walk-in reader, soft delete bằng status `WITHDRAWN`/`CLOSED`).
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Thiếu 2 bảng đã khai báo ở phần mở đầu:** Phần giới thiệu ghi *"19 tables... XML import logging, and AI-use evidence"* và Quan hệ #22 liệt kê `xml_import_logs`, `ai_usage_logs`, nhưng nội dung chi tiết bị dừng ở `1.17 payments` (thiếu `1.18` và `1.19`).
  2. **Sai HTTP method trong Assumption #4:** Claude viết *"A scheduled job (or the `GET /penalties/calculate` endpoint) writes the penalties rows"* — thao tác tạo/cập nhật bản ghi phạt không được dùng `GET`.
  3. **Cú pháp PostgreSQL chưa khớp SQL Server:** Dùng regex `~`, ép kiểu `::date`, `CURRENT_DATE`, `BOOLEAN` theo PostgreSQL trong khi backend nhóm dùng SQL Server 2022 (`Microsoft.EntityFrameworkCore.SqlServer`).
- **Hành động chỉnh sửa hoặc từ chối:**
  - Chuyển đổi toàn bộ cú pháp sang SQL Server khi triển khai EF Core ở `AI-003`.
  - Đính chính endpoint batch tính phạt thành `POST /penalties/calculate` khi thiết kế DTO & API.
  - Không tự bịa cột cho `xml_import_logs` và `ai_usage_logs`, giữ ở trạng thái chờ schema chính thức.
- **Kết luận đánh giá:** `Modified` — Dùng làm nền tảng schema chính thức sau khi rà soát và hiệu chỉnh các lỗi trên.

---

## `AI-002` — Đánh giá chuyển đổi stack Frontend & Khung Tuần 1 (`2026-12-11`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Kiến trúc Frontend gọn nhẹ bằng ASP.NET Core MVC (.NET 8), bám sát `docs/api-contract.md` (`camelCase` error envelope, 4 roles chuẩn, xử lý `401` tập trung qua `AuthHeaderHandler` + `UnauthorizedExceptionFilter`).
  - Quy trình commit tách bạch theo từng bước (`e2a978e`..`dd41ef9`) trên nhánh tính năng `feat/tv3-mvc-setup`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Stack đề xuất ban đầu chưa phù hợp:** AI mặc định khởi tạo React + TypeScript + Vite (Node.js), phát sinh thêm runtime Node/npm ngoài hệ sinh thái `.NET` của Backend.
  2. **Ranh giới sở hữu hạ tầng:** Khi chuyển Frontend sang `.NET`, các cấu hình CI/Docker cũ của TV2 (`frontend-ci` dùng `npm`, `frontend.Dockerfile.template` dùng `node:20-alpine`) được giữ nguyên để TV2 chủ động đồng bộ ở bước tích hợp theo `AGENTS.md`.
- **Hành động chỉnh sửa hoặc từ chối:** TV3 dừng tiến trình khởi tạo Vite, yêu cầu chuyển toàn bộ kế hoạch sang ASP.NET Core MVC và chỉ cập nhật phạm vi Frontend (`plans/TV3-FRONTEND.md`, `src/Frontend/`, `docs/`).
- **Kết luận đánh giá:** `Modified` — Đã chuyển đổi sang ASP.NET Core MVC và build kiểm chứng thành công.

---

## `AI-003` — Đánh giá triển khai Phase 3–6 & Chuẩn bị Deploy Phase 7 (`2026-12-14`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Giao diện sử dụng dữ liệu thật qua `IApiClient`, hỗ trợ đầy đủ `camelCase` error envelope, `401` redirect và responsive Bootstrap tới `390px`.
  - `DashboardModels` hỗ trợ cả `availabilityRatePercent`/`averageLoanDurationDays` theo `docs/api-contract.md` và `availabilityRate`/`avgLoanDurationDays`; `DashboardController` chặn `fromDate > toDate` và từ chối `dimension=all`.
  - `appsettings.Production.json` để trống `ApiSettings:BaseUrl` để ép cấu hình qua biến môi trường `ApiSettings__BaseUrl`, kết hợp `ForwardedHeadersOptions` khi chạy sau reverse proxy.
- **Điểm cần lưu ý / tiếp tục xác minh:**
  - Toàn bộ luồng runtime (upload 3 mẫu XML, số liệu thật trên Dashboard, drill-down và deploy URL) ở trạng thái `Pending` cho tới khi TV1/TV2 hoàn thiện Backend và Deployed URL.
- **Kết luận đánh giá:** `Accepted` — Code biên dịch & publish sạch, sẵn sàng tích hợp khi Backend hoàn tất.

---

## `AI-004` — Đánh giá Kịch bản Kiểm thử Thủ công Runtime (`2026-12-15`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Trình tự kiểm thử hợp lý (xác thực `401` và phân quyền 4 roles trước khi đi vào CRUD, XML và Dashboard).
  - Bám sát các route thực tế của `LibraryManagement.Web` (`/Account/Login`, `/Account/AccessDenied`, `/XmlCatalog`, `/Dashboard`, `/Books?availableOnly=true`) và lệnh chạy trên shell `fish`.
- **Điểm cần lưu ý / tiếp tục xác minh:**
  - Toàn bộ các mục trong checklist chỉ mới ở trạng thái chuẩn bị (`Pending`), kết quả Pass/Fail thực tế sẽ được ghi nhận vào `05-human-verification.md` sau khi chạy cùng Backend API.
- **Kết luận đánh giá:** `Accepted` — Đủ điều kiện dùng cho kiểm thử thủ công Phase 1–6.

---

## Template đánh giá cho các lượt tiếp theo
## `AI-003` — Đánh giá Entities & EF Core `LibraryDbContext` (`2026-12-04`, `TV1`)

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

## `AI-004` — Đánh giá Thiết kế DTO của Claude (`2026-12-04`, `TV1`)

- **Điểm đạt yêu cầu:**
  - Định hình rõ nguyên tắc an toàn dữ liệu (không lộ `password_hash`, không nhận `due_date`, `issued_by`, `queue_position`, `penalty.amount` từ client, tách hành động `POST /loans/{id}/renew` thay vì `PUT` đổi status).
  - Bổ sung `CreateBookRequest` với kiểm tra ISBN-13 checksum, `BookListItemResponse` nhẹ cho danh sách, summary DTOs (`BookSummary`, `CopySummary`, `ReaderSummary`, `UserSummary`) tránh payload phình to, và đính chính `POST /penalties/calculate`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Đánh số mục nhảy cóc (Section 10 -> Section 13):** Thiếu phần DTO cho XML Import/Export và AI Logs (Section 11–12), đúng với phạm vi backend lõi của TV1 nhưng cần ghi chú rõ để TV2 bổ sung sau.
  2. **Chưa lưu prompt gốc trong `prompt log.docx`:** Ô `Content` của `PromptID = 3` bị trống, cần bổ sung nếu truy xuất được từ lịch sử chat Claude.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Giữ phạm vi Sections 0–10, 13–14 cho DTO backend lõi của TV1; bổ sung ghi chú cho `ReturnLoanRequest` dùng chung và `CreatePaymentResponse` khi cài đặt C# ở `AI-005`.
- **Kết luận đánh giá:** `Modified` — Đạt chuẩn để chuyển sang cài đặt C# DTOs.

---

## `AI-005` — Đánh giá Bộ DTOs & Validation C# (`2026-12-04`, `TV1`)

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

## `AI-006` — Đánh giá CRUD API, Services, RBAC & Exception Handling (`2026-12-04`, `TV1`)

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

## `AI-007` — Đánh giá API Đăng ký Tài khoản `POST /auth/register` (`2026-12-05`, `TV1`)

- **Điểm đạt yêu cầu:**
  - Tách biệt `POST /auth/register` (công khai) với `POST /users` (`ADMINISTRATOR`) và `POST /readers` (`ADMINISTRATOR,LIBRARIAN`).
  - Luôn ép role `READER` ở backend và liên kết hồ sơ `Reader` có sẵn nếu chưa có tài khoản (`UserId == null`).
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  - Không tự ý cấp `Membership` trả phí miễn phí khi tự đăng ký; tái sử dụng `GenerateUniqueCardNumberAsync` tránh trùng lặp code.
- **Hành động chỉnh sửa hoặc từ chối:**
  - Giữ nguyên luồng cấp/gia hạn membership qua nhân viên thư viện và trả về `201 Created` kèm `LoginResponse`.
- **Kết luận đánh giá:** `Accepted` — Phù hợp yêu cầu bảo mật và mô hình dữ liệu hiện tại.

---

## `AI-008` — Đánh giá Lọc CSV & Seed Dữ liệu Sách từ `google_books_dataset.csv` (`2026-12-15`, `TV1`)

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
