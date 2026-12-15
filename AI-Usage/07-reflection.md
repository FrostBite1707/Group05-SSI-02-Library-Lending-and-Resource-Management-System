# 07 — Reflection & Mandatory Trackers — Phần đóng góp của TV1

Tài liệu tổng hợp đánh giá phản biện về hiệu quả, rủi ro khi dùng AI (**Claude Sonnet 5.5** và **Antigravity / Gemini 4.0 Hydrogen**) của **TV1** và cập nhật hai yêu cầu chấm điểm bắt buộc của đề tài **SSI-02** (phục vụ Pull Request gộp vào `AI-Usage/07-reflection.md`).

---

## 1. Tracker: Tối thiểu 3 trường hợp AI suggestion bị Modified hoặc Rejected

> **Yêu cầu bắt buộc:** Final Report phải phân tích chi tiết **>= 3 trường hợp** nhóm đã chỉnh sửa (`Modified`) hoặc từ chối (`Rejected`) đề xuất của AI kèm lý do kỹ thuật/nghiệp vụ xác thực.

| # | Mã lượt (`AI-ID`) | Thành viên | Mảng SSI-02 | Trạng thái | Tóm tắt đề xuất ban đầu & Lý do chỉnh sửa/từ chối |
|---|---|---|---|---|---|
| 1 | `AI-002` | `TV1` (`Claude Sonnet 5.5`) | Catalogue & Schema | `Modified` | Claude thiết kế DB theo cú pháp PostgreSQL (`~`, `::date`, `CURRENT_DATE`), ghi nhầm `GET /penalties/calculate` trong Assumption #4 và nhắc tới 19 bảng (`xml_import_logs`, `ai_usage_logs`) nhưng bỏ sót chi tiết mục `1.18`–`1.19`. TV1 đính chính thành `POST /penalties/calculate`, đánh dấu chuyển đổi sang SQL Server và không tự bịa 2 bảng thiếu schema. |
| 2 | `AI-003` | `TV1` (`Gemini 4.0 Hydrogen`) | Catalogue & Schema (EF Core) | `Modified` | Chuyển đổi toàn bộ `CHECK` từ PostgreSQL sang T-SQL (`LIKE`, `NOT LIKE`, `CAST`), bổ sung `.HasFilter(...)` cho cả các cột unique nullable (`readers.user_id`, `loans.reservation_id`, `payments.reference_no`) và đặt `DeleteBehavior.Restrict` để tránh lỗi multiple cascade paths của SQL Server. |
| 3 | `AI-004` / `AI-005` | `TV1` (`Claude Sonnet 5.5` & `Gemini 4.0 Hydrogen`) | DTO & Input Validation | `Modified` | Rà soát việc thiết kế DTO bỏ trống Section 11–12 (XML/AI logs chờ TV2); khi code C#, bổ sung `[JsonConverter(typeof(JsonStringEnumConverter))]` + `RoleName`/`RenewBlockReason` vào `Enums.cs`, mở rộng `ReturnLoanRequest` hỗ trợ cả `POST /loans/{loanId}/return` và `POST /returns`, và tách `CreatePaymentResponse : PaymentResponse`. |
| 4 | `AI-006` | `TV1` (`Gemini 4.0 Hydrogen`) | Backend API & RBAC | `Modified` | Sửa lỗi biên dịch `CS1061` do AI gọi `context.Request.Path.Value` trên `ActionContext` tại `Program.cs:122` (đổi sang `context.HttpContext.Request.Path.Value`); chuẩn hóa toàn bộ phản hồi lỗi `400`/`401`/`403`/`404`/`409`/`500` về `ErrorResponse`; tách quyền dashboard giữa `LIBRARIAN` (operational) và `LIBRARY_MANAGER`/`ADMINISTRATOR` (analytics). |

---

## 2. Tracker: 1 Business Rule được chỉnh sửa sau Boundary Testing

> **Yêu cầu bắt buộc:** Ghi nhận ít nhất **1 business rule được rà soát và điều chỉnh** dựa trên kết quả kiểm thử giá trị biên (**Boundary Testing**) do TV4 phối hợp TV1/TV2 thực hiện.

- **Trạng thái hiện tại:** `Pending` (TV1 đã hoàn thành triển khai rule ban đầu trong `CirculationService.cs` và biên dịch đạt; đang chờ chạy EF Core migration lên SQL Server và thực hiện Boundary Testing cùng TV4).
- **Rule ban đầu hiện có trong code (`CirculationService.cs`):**
  - Quá hạn: `today > loan.DueDate` chặn gia hạn (`RENEWAL_BLOCKED_OVERDUE`); tính số ngày quá hạn `today.DayNumber - loan.DueDate.DayNumber`; phạt tối đa theo `MaxFinePerLoan`.
  - Giới hạn mượn & ngưỡng chặn phạt: `activeLoansCount >= MaxActiveLoans` -> chặn; `unpaidPenalties >= BlockThreshold` -> chặn (`UNPAID_PENALTIES_BLOCKED`).
  - Đặt trước: chỉ cho phép khi chưa có bản sao `AVAILABLE` (`COPY_AVAILABLE_NO_RESERVATION`); giữ chỗ `HoldExpirationDays = 3` ngày khi bản sao trả ở trạng thái `GOOD`.
- **Kịch bản Boundary Testing phát hiện vấn đề:** `Pending` *(sẽ bổ sung sau khi TV4 chạy test biên trên API kết nối SQL Server thật).*
- **Rule sau khi chỉnh sửa:** `Pending` *(sẽ cập nhật diff code & kết quả re-test thực tế).*

---

## 3. Nhận xét & Bài học kinh nghiệm của TV1 (Phối hợp đa mô hình Claude + Gemini)

- **Giai đoạn khởi tạo (`2026-12-03`):** AI giúp tăng tốc việc chuẩn hóa tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`) và khung kiểm soát chất lượng (`AI-Usage/`), nhưng con người bắt buộc phải kiểm soát phạm vi để tránh overengineering, tránh tạo mã giả và đảm bảo mọi thông số môi trường (như image SQL Server và path `sqlcmd`) khớp thực tế.
- **Giai đoạn khởi tạo Frontend (`2026-12-11`):** Khi AI đề xuất stack React/Vite theo thói quen phổ biến, TV3 chủ động đánh giá sự tương thích của nhóm, từ chối phụ thuộc Node.js và điều chỉnh sang ASP.NET Core MVC (.NET 8) cùng quy trình commit từng bước có kiểm chứng `dotnet build --configuration Release` sạch lỗi.
- *(Các thành viên tiếp tục bổ sung nhận xét qua từng milestone M2–M5 trước khi tổng hợp vào Final Report).*
- **Hiệu quả khi kết hợp hai AI (Claude thiết kế -> Gemini cài đặt):** Dùng `Claude Sonnet 5.5` cho bước thiết kế kiến trúc dữ liệu (`Database Design.docx`) và hợp đồng DTO trước khi đưa sang `Antigravity / Gemini 4.0 Hydrogen` để sinh code C# giúp phân tách rõ tầng thiết kế và tầng cài đặt, tránh code mò ngay từ đầu.
- **Rủi ro & Hạn chế đã gặp:**
  1. **Thiếu đồng bộ giữa phần tóm tắt và chi tiết của AI:** Claude tuyên bố 19 bảng nhưng chỉ xuất 17 bảng chi tiết (`1.1`–`1.17`), nhảy số mục DTO (`10` -> `13`), và nhầm phương thức `GET /penalties/calculate` ở bước DB Design. Nếu không đọc phản biện từng mục, lỗi sẽ lan thẳng vào code.
  2. **Lệch DBMS giữa tài liệu và môi trường thật:** Tài liệu DB viết theo PostgreSQL nhưng project cài `Microsoft.EntityFrameworkCore.SqlServer`, buộc TV1 phải điều chỉnh T-SQL `CHECK`, `HasFilter` và `DeleteBehavior.Restrict`.
  3. **Thiếu sót khi lưu prompt log:** Ở lượt `PromptID = 3` (`DTO design` với Claude) trong `prompt log.docx`, ô nội dung prompt chưa được dán lại; nhóm cần duy trì thói quen lưu prompt ngay sau mỗi phiên chat để đảm bảo minh bạch tuyệt đối.
  4. **Lỗi API nội bộ & giới hạn của `dotnet build`:** Gemini vẫn có thể nhầm thuộc tính `ActionContext.Request` (`CS1061`), và `dotnet build` chưa kiểm chứng được hành vi SQL/LINQ lúc chạy thật — toàn bộ migration và HTTP/boundary tests vẫn phải chạy trên SQL Server thật ở bước tiếp theo.

---

## 4. Cập nhật bổ sung (`AI-008` — Lọc CSV & Seed Dữ liệu Sách, `2026-12-15`, `TV1`)

- **Khảo sát dữ liệu trước khi seed là bắt buộc:** Nếu nạp thẳng `google_books_dataset.csv` gốc vào SQL Server sẽ vấp ngay 3 lỗi thực tế: (1) cột `page_count` có 809 dòng giá trị `0.0` vi phạm `CK_books_page_count`, (2) dữ liệu thô có các biến thể chữ hoa/thường cho cùng `publisher`/`categories`/`authors` gây lỗi `UNIQUE` index trên SQL Server collation, và (3) hơn một nửa số dòng thiếu `isbn_13`.
- **Hiệu năng & tính idempotent khi seed dữ liệu lớn:** Sử dụng transaction kết hợp tắt `AutoDetectChangesEnabled` theo từng batch 500 bản ghi và kiểm tra `AnyAsync()` đầu hàm giúp nạp `7.300` sách nhanh chóng và an toàn cho các lần khởi động lại sau.
- **Kiểm chứng đầu cuối (End-to-End):** Không dừng ở `dotnet build` mà đã chạy ứng dụng kết nối LocalDB thật, xác nhận số dòng bằng `sqlcmd` và gọi thử `POST /auth/login` + `GET /books` để chắc chắn API trả dữ liệu đúng định dạng DTO.
