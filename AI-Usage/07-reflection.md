# 07 — Reflection & Mandatory Trackers

Tài liệu tổng hợp đánh giá phản biện về hiệu quả, rủi ro khi dùng AI của các thành viên (**TV1**, **TV2**, **TV3**) và theo dõi hai yêu cầu chấm điểm bắt buộc của đề tài **SSI-02**.

---

## 1. Tracker: Tối thiểu 3 trường hợp AI suggestion bị Modified hoặc Rejected

> **Yêu cầu bắt buộc:** Final Report phải phân tích chi tiết **>= 3 trường hợp** nhóm đã chỉnh sửa (`Modified`) hoặc từ chối (`Rejected`) đề xuất của AI kèm lý do kỹ thuật/nghiệp vụ xác thực. Dưới đây tổng hợp đầy đủ các trường hợp đã xác minh của **TV2** (4 trường hợp), **TV1** (4 trường hợp) và **TV3** (1 trường hợp).

| # | Mã lượt (`AI-ID`) | Thành viên | Mảng SSI-02 | Trạng thái | Tóm tắt đề xuất ban đầu & Lý do chỉnh sửa/từ chối |
|---|---|---|---|---|---|
| 1 | `AI-TV2-001` | `TV2` | Deployment / DevOps | `Modified` | Loại bỏ đề xuất kiến trúc phức tạp dư thừa (Microservices/CQRS/Redis), không tạo project BE/FE giả để làm xanh CI, và cố định đường dẫn `sqlcmd` sang `/opt/mssql-tools18/bin/sqlcmd` cho SQL Server 2022 CU16. |
| 2 | `AI-TV2-002` | `TV2` | XML / XSD | `Modified` | Sửa lỗi AI đặt neo `^` và `$` trong `<xs:pattern>` của W3C XSD 1.0 (vốn tự neo toàn chuỗi và coi `^`/`$` là ký tự literal), đồng thời siết `IsbnType` (`minLength=10`/`maxLength=17`) để từ chối chuỗi ngắn `1234`, `123456789`. |
| 3 | `AI-TV2-003` | `TV2` | XML Export / Docker | `Modified` | Từ chối dùng `StringWriter` mặc định của .NET khi serialize XML Export (vì sinh khai báo `encoding="utf-16"` lệch byte stream UTF-8 gây lỗi `lxml`/`xmllint`), thay bằng `MemoryStream` + `XmlWriter` với `new UTF8Encoding(false)` không BOM; chỉ gỡ `profiles:` sau khi kiểm chứng 3 container healthy. |
| 4 | `AI-TV2-004` | `TV2` | `main` Baseline Integration (XML / Reports / Security / DevOps) | `Rejected` & `Modified` | Từ chối sửa đè model/controller của TV1; sửa overload `MappingHelpers.ToUserResponse` thành `ToUserResponseWithReaderId` để giải quyết lỗi biên dịch `CS0121` ở `UsersController.cs`; lọc `ExportCatalogAsync` theo `Copies.Any() && BookAuthors.Any()` để 7.300 sách CSV chưa có bản sao không làm phình file XML export; sửa `CopyCodeType` về `[A-Za-z0-9\-]{4,30}` và `Publication minOccurs="0"`; suy diễn `Overdue` từ `LoanStatus.ACTIVE` trên `main`; trung hòa CSV formula injection CWE-1236; bắt buộc `JWT_SECRET:?` và non-root `USER app`. |
| 5 | `AI-TV1-002` | `TV1` | Catalogue & Schema (`Claude Sonnet 5.5`) | `Modified` | Claude thiết kế DB theo cú pháp PostgreSQL (`~`, `::date`, `CURRENT_DATE`), ghi nhầm `GET /penalties/calculate` trong Assumption #4 và nhắc tới 19 bảng (`xml_import_logs`, `ai_usage_logs`) nhưng bỏ sót chi tiết mục `1.18`–`1.19`. TV1 đính chính thành `POST /penalties/calculate`, đánh dấu chuyển đổi sang SQL Server và không tự bịa 2 bảng thiếu schema. |
| 6 | `AI-TV1-003` | `TV1` | Catalogue & Schema (EF Core) | `Modified` | Chuyển đổi toàn bộ `CHECK` từ PostgreSQL sang T-SQL (`LIKE`, `NOT LIKE`, `CAST`), bổ sung `.HasFilter(...)` cho cả các cột unique nullable (`readers.user_id`, `loans.reservation_id`, `payments.reference_no`) và đặt `DeleteBehavior.Restrict` để tránh lỗi multiple cascade paths của SQL Server. |
| 7 | `AI-TV1-004` / `AI-TV1-005` | `TV1` | DTO & Input Validation | `Modified` | Rà soát việc thiết kế DTO bỏ trống Section 11–12 (XML/AI logs chờ TV2); khi code C#, bổ sung `[JsonConverter(typeof(JsonStringEnumConverter))]` + `RoleName`/`RenewBlockReason` vào `Enums.cs`, mở rộng `ReturnLoanRequest` hỗ trợ cả `POST /loans/{loanId}/return` và `POST /returns`, và tách `CreatePaymentResponse : PaymentResponse`. |
| 8 | `AI-TV1-006` | `TV1` | Backend API & RBAC | `Modified` | Sửa lỗi biên dịch `CS1061` do AI gọi `context.Request.Path.Value` trên `ActionContext` tại `Program.cs:122` (đổi sang `context.HttpContext.Request.Path.Value`); chuẩn hóa toàn bộ phản hồi lỗi `400`/`401`/`403`/`404`/`409`/`500` về `ErrorResponse`; tách quyền dashboard giữa `LIBRARIAN` (operational) và `LIBRARY_MANAGER`/`ADMINISTRATOR` (analytics). |
| 9 | `AI-TV3-002` | `TV3` | Frontend Setup | `Modified` | Từ chối stack React + TypeScript + Vite (Node.js) do AI đề xuất mặc định, chuyển toàn bộ Frontend sang **ASP.NET Core MVC (.NET 8)** để đồng nhất hệ sinh thái `.NET` và tránh thêm runtime Node/npm. |

---

## 2. Tracker: 1 Business Rule được chỉnh sửa sau Boundary Testing

> **Yêu cầu bắt buộc:** Ghi nhận ít nhất **1 business rule được rà soát và điều chỉnh** dựa trên kết quả kiểm thử giá trị biên (**Boundary Testing**) do TV4 phối hợp TV1/TV2 thực hiện.

- **Phần TV1 Core Circulation (`CirculationService.cs`) — `Pending` (Chờ TV4 Boundary Testing chính thức):**
  - **Rule ban đầu hiện có trong code TV1 (`CirculationService.cs`):**
    - Quá hạn: `today > loan.DueDate` chặn gia hạn (`RENEWAL_BLOCKED_OVERDUE`); tính số ngày quá hạn `today.DayNumber - loan.DueDate.DayNumber`; phạt tối đa theo `MaxFinePerLoan`.
    - Giới hạn mượn & ngưỡng chặn phạt: `activeLoansCount >= MaxActiveLoans` -> chặn; `unpaidPenalties >= BlockThreshold` -> chặn (`UNPAID_PENALTIES_BLOCKED`).
    - Đặt trước: chỉ cho phép khi chưa có bản sao `AVAILABLE` (`COPY_AVAILABLE_NO_RESERVATION`); giữ chỗ `HoldExpirationDays = 3` ngày khi bản sao trả ở trạng thái `GOOD`.
  - **Kịch bản Boundary Testing phát hiện vấn đề & Rule chỉnh sửa:** `Pending` *(sẽ bổ sung sau khi TV4 chạy test biên trên API kết nối SQL Server thật).*
- **Phần TV2 XML/Reporting Boundary Adjustments (đã xác minh & áp dụng trong phạm vi TV2):**
  - **Biên `CopyCodeType` và `Publication minOccurs="0"` trong `library-catalog.xsd`:**
    - *Rule ban đầu:* XSD mẫu ban đầu cho phép `Copy/@code` theo `[A-Za-z0-9\-_]{3,50}` và bắt buộc `<Publication>` có ít nhất 1 phần tử (`minOccurs="1"`).
    - *Kịch bản biên phát hiện vấn đề:* Kiểm tra đối chiếu ràng buộc SQL Server `CK_copies_copy_code` (`[A-Z0-9-]{4,30}`) cho thấy mã `ABC` (3 ký tự) hoặc `COPY_01` (dấu `_`) pass XSD nhưng sẽ lỗi DB `CHECK` constraint; đồng thời export danh mục rỗng (`0` sách có bản sao) tạo `<LibraryCatalog />` bị XSD từ chối.
    - *Rule sau khi chỉnh sửa:* Chuẩn hóa `CopyCodeType` trong cả `schemas/library-catalog.xsd` và `src/Backend/LibraryManagement/Schemas/library-catalog.xsd` về `[A-Za-z0-9\-]{4,30}` (và uppercase hóa trong `XmlCatalogService`) + đặt `Publication minOccurs="0"`, đồng thời lọc `ExportCatalogAsync` theo `Copies.Any() && BookAuthors.Any()` để không xuất 7.300 sách CSV chưa có bản sao.

---

## 3. Nhận xét & Bài học kinh nghiệm (Tổng hợp TV1, TV2, TV3)

- **Giai đoạn khởi tạo (`2026-12-03`, TV2):** AI giúp tăng tốc việc chuẩn hóa tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`) và khung kiểm soát chất lượng (`AI-Usage/`), nhưng con người bắt buộc phải kiểm soát phạm vi để tránh overengineering, tránh tạo mã giả và đảm bảo mọi thông số môi trường (như image SQL Server và path `/opt/mssql-tools18/bin/sqlcmd`) khớp thực tế.
- **Giai đoạn thiết kế & triển khai Backend lõi (`2026-12-04`–`2026-12-05`, TV1):** Kết hợp `Claude Sonnet 5.5` cho bước thiết kế DB/DTO và `Gemini 4.0 Hydrogen` cho bước sinh code C# giúp phân tách rõ tầng thiết kế và cài đặt; tuy nhiên vẫn phải đọc phản biện từng mục để sửa lỗi PostgreSQL vs SQL Server, bỏ sót bảng log, sai HTTP method (`GET` -> `POST /penalties/calculate`), và lỗi biên dịch framework (`ActionContext.HttpContext`).
- **Giai đoạn Frontend MVC & XML/XSD (`2026-12-09`–`2026-12-14`, TV2 & TV3):** Kiểm chứng bằng công cụ thật (W3C XSD 1.0 validator, `.NET 8` Release build/publish) giúp phát hiện nhanh lỗi regex `^...$` trong XSD 1.0 và loại bỏ sớm sự phụ thuộc Node.js/Vite.
- **Giai đoạn Seed CSV & Tích hợp trên nền `main` (`2026-12-15`, TV1 & TV2):** Khảo sát dữ liệu CSV trước khi seed là bắt buộc (`page_count = 0.0` -> `null`, gộp hoa/thường theo collation SQL Server). Khi tích hợp TV2 lên `main` (`src/Backend/LibraryManagement/`), việc giữ nguyên ranh giới sở hữu TV1/TV3 theo `AGENTS.md` đòi hỏi dùng cơ chế không xâm lấn (`ApiRoutePrefixConvention`, non-breaking DTO aliases, `ToUserResponseWithReaderId`) đồng thời ghi nhận trung thực các chênh lệch contract TV1 BE <-> TV3 FE ngoài phạm vi TV2 trong `docs/api-contract.md` để nhóm xử lý minh bạch.
