# Đặc tả Yêu cầu Hệ thống — SSI-02: Library Lending and Resource Management System

> **Nhóm thực hiện:** Group 05 (4 thành viên) — Môn Software Systems Integration (SSI)  
> **Mã đề tài:** SSI-02  
> **Trạng thái:** Baseline v1.0 (Tài liệu chuẩn chung cho cả 4 thành viên; các giá trị tham số nghiệp vụ chờ nhóm chốt chính thức)

---

## 1. Tổng quan đề tài

Hệ thống **Library Lending and Resource Management System (SSI-02)** quản lý tài liệu/ấn phẩm, bản sao vật lý, độc giả, thẻ thành viên, quy trình mượn – trả – gia hạn – đặt trước, quản lý quá hạn – tiền phạt – thanh toán/miễn phạt, tích hợp nhập/xuất dữ liệu XML có kiểm tra XSD, và cung cấp Dashboard thống kê tổng hợp.

Đây là bài tập lớn nhóm 4 sinh viên môn **Software Systems Integration**, định hướng kiến trúc gọn nhẹ, dễ hiểu, dễ tích hợp, dễ kiểm thử và dễ bảo vệ trước hội đồng; không mở rộng phạm vi nghiệp vụ ngoài yêu cầu giảng viên.

---

## 2. Yêu cầu nghiệp vụ (Business Requirements)

Theo tài liệu `Software Systems Integration Final Test Requirements.docx` (Mục I – SSI-02):

1. **Quản lý danh mục ấn phẩm và bản sao:**
   - Quản lý `Book` (ấn phẩm/sách), `Author` (tác giả), `Publisher` (nhà xuất bản), `Category` (thể loại), và `Copy` (bản sao vật lý với mã bản sao riêng và trạng thái lưu thông).
2. **Quản lý độc giả và thành viên:**
   - Quản lý hồ sơ `Reader` và gói/thẻ `Membership` (hạn sử dụng, trạng thái hoạt động, hạng mức mượn).
3. **Tìm kiếm và đặt trước sách:**
   - Tìm kiếm ấn phẩm theo từ khóa, tác giả, thể loại, nhà xuất bản, ISBN, tình trạng còn sách.
   - Đặt trước (`Reservation`) theo hàng đợi khi sách chưa có bản sao sẵn sàng.
4. **Mượn, trả và gia hạn sách:**
   - Quy trình nghiệp vụ chính: `Register publication -> Register reader -> Search/Reserve -> Loan -> Renew or Return -> Calculate overdue and penalty -> Settle or Waive`.
   - Lưu lịch sử chuyển trạng thái (`LoanStatusHistory`) cho multi-step workflow.
5. **Quản lý quá hạn, tiền phạt, thanh toán và miễn phạt:**
   - Tự động xác định phiếu mượn quá hạn, tính `Penalty` theo số ngày trễ, hỗ trợ thanh toán (`Payment`) hoặc miễn giảm phạt (`Waive`) bởi vai trò có thẩm quyền.

---

## 3. Vai trò người dùng (Required Roles)

| Role | Mã vai trò đề xuất | Quyền hạn chính |
|---|---|---|
| **Administrator** | `Administrator` | Quản lý tài khoản người dùng, phân quyền, cấu hình hệ thống, xem toàn bộ dữ liệu và audit/status history |
| **Librarian** | `Librarian` | Quản lý sách, tác giả, NXB, thể loại, bản sao, độc giả, thẻ thành viên; xử lý mượn, trả, gia hạn, đặt trước; thu tiền phạt; import/export XML |
| **Reader** | `Reader` | Tìm kiếm sách, xem chi tiết bản sao, đặt trước sách, xem lịch sử mượn/trả, tự gia hạn (nếu đủ điều kiện), xem tiền phạt cá nhân |
| **Library Manager** | `LibraryManager` | Xem Dashboard & báo cáo thống kê, drill-down dữ liệu, export báo cáo, duyệt miễn phạt (`Waive` penalty), theo dõi tồn kho/lưu thông |

> **Lưu ý phân quyền:** Cần đảm bảo ít nhất 2 roles có quyền khác nhau rõ rệt ở cả Backend (`[Authorize(Roles = ...)]`) và Frontend (ẩn/hiện menu, bảo vệ route). Nhóm triển khai đầy đủ cả 4 roles theo yêu cầu SSI-02.

---

## 4. Core Entities (13 Entities bắt buộc + Entities hỗ trợ)

13 Core Data Entities theo yêu cầu SSI-02:

1. `Book`: Thông tin ấn phẩm (ISBN, Title, PublicationYear, PublisherId, CategoryId, ...).
2. `Author`: Thông tin tác giả (quan hệ nhiều-nhiều với `Book` qua bảng nối `BookAuthor`).
3. `Publisher`: Nhà xuất bản.
4. `Category`: Thể loại sách.
5. `Copy`: Bản sao vật lý của `Book` (CopyCode duy nhất, Status: `Available`, `Loaned`, `Reserved`, `Damaged`, `Lost`, `Inactive`).
6. `Reader`: Hồ sơ độc giả (mã độc giả, họ tên, email, SĐT, liên kết tài khoản `User`).
7. `Membership`: Thẻ/hạng thành viên của `Reader` (`Tier` (`Standard`/`Premium`), `StartDate`, `ExpiryDate`, `MaxBorrowLimit`, `Status`).
8. `Loan`: Phiếu mượn (`ReaderId`, `CopyId`, `LoanDate`, `DueDate`, `Status`, `RenewalCount`).
9. `Return`: Phiếu/bản ghi trả sách gắn 1-1 với `Loan` (`LoanId`, `ReturnDate`, `ConditionNote`, `ProcessedByUserId`).
10. `Renewal`: Bản ghi gia hạn gắn với `Loan` (`LoanId`, `RenewedAt`, `OldDueDate`, `NewDueDate`).
11. `Reservation`: Đặt trước ấn phẩm theo hàng đợi FIFO (`ReaderId`, `BookId`, `ReservedCopyId` nullable, `ReservedAt`, `QueuePosition`, `Status`, `HoldExpiresAt`).
12. `Penalty`: Khoản phạt phát sinh do quá hạn hoặc hư hỏng/mất sách (`LoanId`, `ReaderId`, `Amount`, `Reason`, `Status`: `Unpaid`, `Paid`, `Waived`, `WaiveReason`, `CreatedAt`).
13. `Payment`: Giao dịch thanh toán cho `Penalty` (`PenaltyId`, `PaidAmount`, `PaidAt`, `Method`, `ReceivedByUserId`).

Entities hỗ trợ theo yêu cầu kỹ thuật chung:
- `User`: Tài khoản đăng nhập (Username/Email, PasswordHash, Role, IsActive).
- `LoanStatusHistory`: Lịch sử chuyển trạng thái của `Loan` (FromStatus, ToStatus, ChangedAt, ChangedBy, Note) phục vụ yêu cầu multi-step workflow có status history.

*(TV1 là chủ sở hữu chính thức của ERD, Entity classes và `DbContext`.)*

---

## 5. Business Rules & Tham số nghiệp vụ

### Quy tắc bắt buộc từ đề bài
1. **Kiểm tra giới hạn mượn sách (`Borrowing Limit`) & tính nhất quán đồng thời:** Không cho phép tạo `Loan` mới nếu số phiếu mượn đang mở (`Loan.Return == null`, gồm `Active`, `Renewed`, `Overdue`) của độc giả đạt ngưỡng tối đa theo `Membership.MaxBorrowLimit`, hoặc thẻ hết hạn/không `Active`, hoặc đang có tiền phạt chưa thanh toán vượt ngưỡng cho phép. Ngay cả khi có nhiều request đồng thời, hệ thống vẫn phải đảm bảo tối đa 1 phiếu mượn mở cho mỗi `Copy` và không vượt `MaxBorrowLimit` của `Reader`.
2. **Tuân thủ hàng đợi đặt trước (`Reservation Queue`) & bất biến bản sao:** Khi bản sao được trả lại (`Return`) mà ấn phẩm (`Book`) đang có `Reservation` ở trạng thái chờ (`Pending`), bản sao chuyển sang `Reserved` và giữ cho độc giả đứng đầu hàng đợi (FIFO theo `QueuePosition`/`ReservedAt`, cập nhật `Status = ReadyForPickup`, `ReservedCopyId = Copy.Id`, `HoldExpiresAt`); người khác không được mượn trực tiếp bản sao này. Khi hủy hoặc hết hạn một đặt trước đang `ReadyForPickup`, hệ thống phải tự động chuyển bản sao đang giữ cho người `Pending` kế tiếp hoặc trả bản sao về `Available` (không để bản sao kẹt trạng thái `Reserved`), và cấm đổi trạng thái `Copy` thủ công khi bản sao đang có phiếu mượn mở hoặc giữ chỗ `ReadyForPickup`.
3. **Chặn gia hạn khi quá hạn (`Block Renewal When Overdue`):** Không cho phép `Renewal` nếu `Loan` đã quá hạn (`DateTime.UtcNow > DueDate` hoặc `Status == Overdue`).
4. **Chặn gia hạn khi có độc giả khác đang chờ (`Block Renewal When Reserved`):** Không cho phép `Renewal` nếu `Book` tương ứng đang có `Reservation` của độc giả khác ở trạng thái `Pending` hoặc `ReadyForPickup`.
5. **Xử lý quá hạn & miễn phạt:** Khi trả sách trễ hạn (`ReturnDate.Date > DueDate.Date`), tự động tạo `Penalty` với `Amount = (ReturnDate.Date - DueDate.Date).Days * DailyFineRate`. Chỉ `LibraryManager` hoặc `Administrator` mới có quyền miễn phạt (`Waive`) và bắt buộc nhập `WaiveReason`.

### Tham số số học (Đề xuất đơn giản — chờ nhóm thống nhất)

| Tham số | Giá trị đề xuất | Trạng thái |
|---|---|---|
| Số sách mượn tối đa — `Standard` | 5 cuốn | Đề xuất — chờ nhóm thống nhất |
| Số sách mượn tối đa — `Premium` | 8 cuốn | Đề xuất — chờ nhóm thống nhất |
| Thời hạn mượn mặc định | 14 ngày | Đề xuất — chờ nhóm thống nhất |
| Số lần gia hạn tối đa / phiếu | 1 lần (+7 ngày) | Đề xuất — chờ nhóm thống nhất |
| Thời gian giữ chỗ khi sách về | 3 ngày kể từ khi trả sách | Đề xuất — chờ nhóm thống nhất |
| Mức phạt quá hạn | 5.000 VND / ngày / bản sao | Đề xuất — chờ nhóm thống nhất |
| Ngưỡng phạt chưa đóng chặn mượn mới | `> 0 VND` (có bất kỳ phạt `Unpaid` nào) | Đề xuất đơn giản — chờ nhóm thống nhất |

### Quyết định nghiệp vụ mở (Đề xuất — chờ nhóm thống nhất)

| Chủ đề cần chốt | Đề xuất đơn giản | Phương án thay thế nếu đổi |
|---|---|---|
| Biên quá hạn `DueDate` | So sánh UTC timestamp (`DueDate < DateTime.UtcNow`) cho trạng thái `Overdue`/chặn gia hạn; phạt tính theo chênh lệch ngày lịch `(ReturnDate.Date - DueDate.Date).Days` | Chỉ tính quá hạn sau hết ngày `DueDate.Date 23:59:59Z` |
| `Overdue` trong `LoanStatusHistory` | Suy diễn động khi `GET` + ghi **1 lần** `Active/Renewed -> Overdue` khi trả sách trễ hạn (trước `Overdue -> Returned`) | Chỉ suy diễn động (không lưu row `Overdue` vào history) hoặc thêm bước đối soát thủ công |
| Thanh toán tiền phạt (`Payment`) | Thanh toán toàn phần 1 lần (`PaidAmount == Penalty.Amount`, từ chối thiếu/thừa `400`) | Cho phép trả từng phần nhiều lần (`SUM(PaidAmount) == Amount`) |
| Kiểm tra ISBN checksum | Kiểm tra cấu trúc & độ dài ISBN-10/13 (khớp XSD & DTO), chưa bắt buộc chữ số checksum | Bật kiểm tra thuật toán checksum mod 10/11 ở Backend |
| Xử lý hết hạn `HoldExpiresAt` (3 ngày) | Tự động chuyển `Expired` (lazy expiration) trong transaction khi mượn/trả/hủy đặt trước | Bổ sung endpoint hoặc worker đối soát định kỳ |

---

## 6. Yêu cầu kỹ thuật chung (Common Technical Requirements)

- **Kiến trúc bắt buộc:** ASP.NET Core Web API, Entity Framework Core, SQL Server, Web Frontend, RESTful API + JSON, XML/XSD, Aggregated Dashboard & Reports, Authentication & Role-Based Authorization, Deployment cả 2 tầng (Backend+DB và Frontend).
- **Phạm vi tối thiểu:**
  - >= 6 business entities có quan hệ (SSI-02 có 13 core entities).
  - >= 5 business screens (Catalogue & Copies, Readers & Memberships, Lending/Return/Renewal/Reservation, Penalties & Payments, XML Import/Export, Dashboard & Reports).
  - >= 12 meaningful API endpoints (thiết kế trong `docs/api-contract.md` > 25 endpoints).
  - Hỗ trợ CRUD, search, filter, sort, pagination và detail views.
  - Client-side validation (Frontend) và Server-side validation (Backend).
  - Exception handling thống nhất và HTTP status codes phù hợp (`400`, `401`, `403`, `404`, `409`, `422`, `500`).
  - Swagger / OpenAPI documentation.
  - Một multi-step workflow có status history (`LoanStatusHistory`).
  - Seed data đủ để kiểm thử mọi nghiệp vụ và hiển thị đầy đủ tất cả báo cáo.
- **XML/XSD:**
  - Import/export dữ liệu publication/copy.
  - XSD kiểm tra: `ISBN`, `title`, `authors`, `category`, `year`, `copy code`, `status`.
  - Validate XML trước khi thay đổi Database; trả về lỗi cụ thể khi XML không hợp lệ; rollback / không cập nhật Database một phần nếu import thất bại.
  - Có tối thiểu **1 file XML hợp lệ** và **2 file XML không hợp lệ**.
- **Aggregation & Reports:**
  - Đầy đủ 7 chỉ số SSI-02: `Active loans`, `Overdue loans`, `Availability`, `Monthly lending volume`, `Popular titles`, `Inactive items`, `Average loan duration`.
  - Dashboard có: >= 3 KPIs, >= 1 grouped summary table, >= 2 loại biểu đồ, Date filter, Business-dimension filter (ví dụ Category/Status), Drill-down tới bản ghi chi tiết, Aggregate API endpoint, và Export (CSV/JSON/XML).
  - Tài liệu hóa rõ công thức, grouping, date boundaries và cách xử lý cancelled/inactive records (chi tiết tại [integration.md](integration.md)).
- **Deployment:**
  - Backend + SQL Server deploy lên môi trường phù hợp; Web Frontend deploy và gọi được deployed Backend; không chỉ demo trên localhost.
- **End-to-End Evidence:**
  - Frontend action -> Deployed API -> Database update -> Aggregate report refresh -> XML validation against XSD.

---

## 7. Danh sách Deliverables bắt buộc (Mục V tài liệu giảng viên)

1. Repository URL và commit history có đóng góp rõ ràng của 4 thành viên.
2. Deployed Backend API URL (kèm Swagger UI).
3. Deployed Web Frontend URL.
4. Demonstration accounts cho tất cả các roles (`Administrator`, `Librarian`, `Reader`, `LibraryManager`).
5. Database migrations và seed data.
6. Swagger / OpenAPI documentation.
7. 1 file XML hợp lệ, 2 file XML không hợp lệ, và file XSD.
8. API test collection và evidence kiểm thử.
9. Use case diagram, Architecture diagram, Database diagram (ERD).
10. Báo cáo cuối kỳ (khoảng 20–30 trang).
11. Thư mục `AI-Usage` đầy đủ (có >= 3 trường hợp AI suggestion được modified/rejected trong báo cáo cuối kỳ, và 1 business rule chỉnh sửa sau boundary testing).
12. Bảng đóng góp (`Contribution table`) có xác nhận của tất cả thành viên.
13. Video demo 7–10 phút.
14. Presentation slides bảo vệ đồ án.

---

## 8. Bảng chấm điểm (Assessment Rubric — Mục VI)

| Hạng mục đánh giá | Trọng số |
|---|---:|
| Requirements, business rules, architecture, database | 1.00 |
| ASP.NET Core RESTful API backend | 1.75 |
| Frontend completeness and usability | 1.25 |
| Frontend-backend integration and JSON contracts | 1.00 |
| XML and XSD validation | 0.75 |
| Data aggregation, dashboard, and reports | 1.25 |
| Security, validation, error handling, and tests | 0.75 |
| AI disclosure, prompts, progress, and verification | 1.00 |
| Deployment of backend and frontend | 0.75 |
| Repository, documentation, demonstration, defence | 0.50 |
| **Tổng điểm** | **10.00** |

> **Quy tắc bắt buộc khi bảo vệ:** *If students do not understand what they did, the score will be set to 0.* Mọi thành viên phải nắm rõ luồng dữ liệu, quan hệ database, công thức báo cáo và cách kiểm tra XML/XSD.

---

## 9. Bảng đối chiếu Yêu cầu — Thành viên — Plan

| Nhóm yêu cầu | Owner chính | Phối hợp | Plan & Phase phụ trách |
|---|---|---|---|
| Repo setup, Docker SQL Server, CI/CD | TV2 | TV1 | `TV2-INTEGRATION-DEVOPS.md` (P1, P2, P3) |
| ERD, Entities, DbContext, Migrations | TV1 | TV2 | `TV1-BACKEND.md` (P1, P2) |
| Auth, RBAC, Seed data | TV1 | TV2 | `TV1-BACKEND.md` (P3, P7) |
| CRUD (Books, Authors, Publishers, Categories, Copies, Readers, Memberships) | TV1 | TV3 | `TV1-BACKEND.md` (P4) |
| Lending, Return, Renewal, Reservation, StatusHistory, Penalty, Payment | TV1 | TV4 | `TV1-BACKEND.md` (P5, P6, P7) |
| XML/XSD Schema, 3 XML samples, Import/Export API (transaction rollback) | TV2 | TV1 | `TV2-INTEGRATION-DEVOPS.md` (P4, P5) |
| Data Aggregation, Dashboard APIs, Report Export | TV2 | TV1, TV3 | `TV2-INTEGRATION-DEVOPS.md` (P6) |
| Frontend Setup, Auth UI, Business Screens, Validation | TV3 | TV1 | `TV3-FRONTEND.md` (P1, P2, P3, P4) |
| Frontend XML UI, Dashboard, Charts, Filters, Drill-down, Export UI | TV3 | TV2 | `TV3-FRONTEND.md` (P5, P6) |
| Backend + DB Deployment & FE-BE Integration | TV2 | TV3 | `TV2-INTEGRATION-DEVOPS.md` (P7, P8, P9) |
| Frontend Deployment | TV3 | TV2 | `TV3-FRONTEND.md` (P7) |
| Test Plan, API/Boundary/XML/Report/E2E Testing | TV4 | TV1, TV2, TV3 | `TV4-QA-DOCUMENTATION.md` (P1–P5) |
| AI-Usage governance, Final Report (20–30 trang), Slides, Demo Video | TV4 | Cả nhóm | `TV4-QA-DOCUMENTATION.md` (P1, P6, P7) |
