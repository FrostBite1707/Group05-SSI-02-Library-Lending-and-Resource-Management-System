# 03 — Complete Prompt Log — Phần đóng góp của TV1

Lưu trữ **complete prompt log** (nguyên văn các prompt **TV1** đã sử dụng với **Claude Sonnet 5.5** và **Antigravity / Gemini 4.0 Hydrogen** theo Mục III tài liệu môn học, phục vụ Pull Request gộp vào `AI-Usage/03-prompt-log.md`). **Tuyệt đối không ghi mật khẩu thật, token, API key hoặc dữ liệu nhạy cảm (thay bằng `<REDACTED>` nếu có).**

---

## `AI-002`
- **Ngày & Thành viên:** `2026-12-04` — `TV1`
- **AI Tool & Model:** Claude — `Claude Sonnet 5.5` (nguồn: `prompt log.docx`, `PromptID = 1`)
- **Phase:** `TV1 Phase 1, 2` (`Database design`)
- **Complete Prompt:**
  > I am working on a Library Lending and Resource Management System project. Here are the project's requirements:
  > Project objective: Manage publications, physical copies, readers, lending, returns, renewals, reservations, overdue items, and penalties.
  > Required user roles: Administrator; Librarian; Reader; Library Manager.
  > Core data entities: Book, author, publisher, category, copy, reader, membership, loan, return, renewal, reservation, penalty, payment.
  > Main business workflow: Register publication -> register reader -> search/reserve -> loan -> renew or return -> calculate overdue and penalty -> settle or waive.
  > Business rules and validation: Enforce borrowing limits and reservation queue. Block renewal when overdue or another reader is waiting.
  > Required REST API scope: Catalogue, copies, readers, loans, returns, reservations, penalties, and dashboard endpoints.
  > XML and XSD requirement: XML publication/copy import/export; XSD validates ISBN, title, authors, category, year, copy code, and status.
  > Required data aggregation and reports: Show active and overdue loans, availability, monthly volume, popular titles, inactive items, and average loan duration.
  > Project-specific AI evidence: Record AI use for catalogue, overdue logic, search, reports, tests, and deployment; revise one rule after boundary testing.
  > End-to-end evidence: Demonstrate a frontend action calling the deployed API, updating the database, refreshing an aggregate report, and validating a relevant XML document against XSD.
  > Based on requirements above, design database for the system.
  > Return:
  > The table contains field name, description, data type, based on constraints.
  > Relationship between tables.
  > Any assumptions you made.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-002`, `04-output-evaluation.md#AI-002`, `05-human-verification.md#AI-002`

---

## `AI-002`
- **Ngày & Thành viên:** `2026-12-11` — `TV3`
- **Phase:** `TV3 Phase 1, 2` (Frontend Setup, Authentication & Role-based UI)
- **Complete Prompt:**
  > Đóng vai TV3 – Frontend Lead cho hệ thống SSI-02 (`Group05-SSI-02-Library-Lending-and-Resource-Management-System`). Dựa trên `docs/requirements.md`, `docs/api-contract.md` và `AGENTS.md`: (1) Liệt kê toàn bộ đầu việc Frontend và chia lộ trình theo 4 tuần; (2) Chuyển đổi kế hoạch và tài liệu Frontend (`plans/TV3-FRONTEND.md`, `src/Frontend/README.md`, `docs/architecture.md`, `docs/api-contract.md`, `docs/deployment.md`) sang **ASP.NET Core MVC / Razor Pages (.NET 8)**, không dùng Node.js/React/Vite và không sửa các file CI/Docker thuộc phạm vi TV2; (3) Triển khai từng bước khung Tuần 1 tại `src/Frontend/LibraryManagement.Web/` gồm: cấu hình `ApiSettings__BaseUrl`, `ApiClient` + `AuthHeaderHandler` + `UnauthorizedExceptionFilter` (xử lý `401` tập trung và parse error envelope `camelCase`), layout `_Layout.cshtml` responsive tới `390px`, `AuthService` lưu Session, `AccountController` (`Login`/`Register`/`Logout`/`AccessDenied`) và `RequireRoleAttribute` cho 4 roles (`Administrator`, `Librarian`, `Reader`, `LibraryManager`); (4) Kiểm chứng bằng `dotnet build --configuration Release` đạt 0 lỗi, không hardcode secrets và commit tách bạch từng bước trên nhánh tính năng `feat/tv3-mvc-setup` (tách từ `develop`, không commit thẳng lên `main`).
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-002`, `04-output-evaluation.md#AI-002`, `05-human-verification.md#AI-002`

---

## `AI-003`
- **Ngày & Thành viên:** `2026-12-14` — `TV3`
- **Phase:** `TV3 Phase 3, 4, 5, 6, 7` (Catalogue, Lending, XML UI, Dashboard & Deployment Prep)
- **Complete Prompt:**
  > Dựa trên `docs/api-contract.md` và `docs/integration.md`, triển khai tiếp toàn bộ phần còn lại của TV3 trong `src/Frontend/LibraryManagement.Web/` (không dùng mock data, viết comment tiếng Anh): (1) Phase 3–4: `BooksController`, `CatalogMetaController`, `ReadersController`, `LoansController`, `ReservationsController`, `PenaltiesController` và Views; (2) Mở rộng `IApiClient`/`ApiClient.cs` với `PostMultipartAsync` và `GetBytesAsync`; (3) Phase 5: `XmlCatalogController` + View (upload `.xml`, bảng lỗi XSD 4 cột `camelCase`, `409` rollback, Export XML); (4) Phase 6: `DashboardController` + View + `_DrillDownPartial` (4 KPIs, 2 biểu đồ `Chart.js` CDN, 2 bảng, filter chặn `fromDate > toDate`, modal drill-down đúng ngữ cảnh và Export CSV/JSON/XML); (5) Phase 7 Prep: kiểm tra `appsettings.Production.json`, `ForwardedHeaders` trong `Program.cs`, cập nhật `docs/deployment.md`, `AI-Usage/` và chạy `dotnet publish -c Release`.
## `AI-003`
- **Ngày & Thành viên:** `2026-12-04` — `TV1`
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen` (nguồn: `prompt log.docx`, `PromptID = 2`)
- **Phase:** `TV1 Phase 2` (`Database Implementation`)
- **Complete Prompt:**
  > Here is the database design for Library and resource management system: 
  > Database Design: Library Lending and Resource Management System
  > The design targets a relational DBMS (PostgreSQL syntax; it ports easily to MySQL or SQL Server). It has 19 tables: 13 from the required entities, plus supporting tables for roles, users, authors-per-book, membership types, XML import logging, and AI-use evidence.
  > Notation: PK = primary key, FK = foreign key, UQ = unique, NN = not null.
  > 1. Tables
  > 1.1 roles (role_id, role_name, description)
  > 1.2 users (user_id, role_id, username, password_hash, full_name, email, is_active, created_at, last_login_at)
  > 1.3 publishers (publisher_id, name, country, website)
  > 1.4 authors (author_id, full_name, biography, birth_year)
  > 1.5 categories (category_id, name, parent_category_id, description)
  > 1.6 books (book_id, isbn, title, subtitle, publisher_id, category_id, publication_year, edition, language, page_count, description, created_at, created_by)
  > 1.7 book_authors (book_id, author_id, author_order)
  > 1.8 copies (copy_id, book_id, copy_code, status, condition_note, shelf_location, acquired_date, price, updated_at)
  > 1.9 membership_types (membership_type_id, name, max_active_loans, loan_days, max_renewals, renewal_days, max_reservations, fine_per_day, max_fine_per_loan, annual_fee, block_threshold)
  > 1.10 readers (reader_id, user_id, card_number, full_name, email, phone, address, date_of_birth, status, registered_at, registered_by)
  > 1.11 memberships (membership_id, reader_id, membership_type_id, start_date, end_date, status, fee_paid)
  > 1.12 loans (loan_id, reader_id, copy_id, membership_id, reservation_id, loan_date, due_date, renewal_count, status, issued_by)
  > 1.13 returns (return_id, loan_id, return_date, condition_on_return, days_overdue, received_by, notes)
  > 1.14 renewals (renewal_id, loan_id, renewed_at, previous_due_date, new_due_date, renewal_number, processed_by)
  > 1.15 reservations (reservation_id, reader_id, book_id, reserved_at, queue_position, status, assigned_copy_id, ready_at, hold_expires_at, cancelled_reason)
  > 1.16 penalties (penalty_id, loan_id, reader_id, penalty_type, days_overdue, rate_applied, amount, amount_paid, status, calculated_at, waived_by, waived_at, waive_reason)
  > 1.17 payments (payment_id, penalty_id, amount, payment_method, payment_date, reference_no, received_by)
  > 2. Relationships (1..22)
  > Based on requirements above, implement into C# class.
  > Return:
  *(Ghi chú: Toàn văn bảng chi tiết từng cột/kiểu dữ liệu/ràng buộc giống hệt tài liệu `Database Design.docx` mục `1.1`–`1.17` và `2. Relationships` trong `prompt log.docx`; không chứa secrets.)*
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-003`, `04-output-evaluation.md#AI-003`, `05-human-verification.md#AI-003`

---

## `AI-004`
- **Ngày & Thành viên:** `2026-12-15` — `TV3`
- **Phase:** `TV3 Runtime QA Prep` (Chuẩn bị kiểm thử tích hợp Frontend `LibraryManagement.Web`)
- **Complete Prompt:**
  > Tạo một kịch bản kiểm thử thủ công ngắn gọn dạng checklist theo đúng trình tự thực thi để test runtime toàn bộ Frontend (`LibraryManagement.Web`) khi nối với Backend API: (1) Kiểm tra `401 Unauthorized` (token hết hạn/sai tự xóa session và redirect `/Account/Login`); (2) Kiểm tra RBAC & 4 Demo Accounts (`Administrator`, `Librarian`, `Reader`, `LibraryManager`) — menu hiển thị và trang `403`; (3) Kiểm tra CRUD & Workflow cốt lõi (`Books`, `Copies`, `Readers`, `Loans` → `Renew` → `Return` → `Penalties` `Pay`/`Waive`, hiển thị lỗi `400`/`409`); (4) Kiểm tra Phase 5 XML Import (`catalog-valid.xml`, `catalog-invalid-schema.xml` đủ 4 cột lỗi, `catalog-invalid-business.xml` báo `409`) và XML Export UTF-8; (5) Kiểm tra Phase 6 Dashboard (filter ngày/thể loại, chặn `fromDate > toDate`, khớp số dòng Drill-down từng KPI/chart, `Availability Rate` sang `/Books?availableOnly=true`, Export đủ `CSV`/`JSON`/`XML`); (6) Kiểm tra Responsive `390x844` (`scrollWidth <= innerWidth`) trên tất cả các trang.
- **Ngày & Thành viên:** `2026-12-04` — `TV1`
- **AI Tool & Model:** Claude — `Claude Sonnet 5.5` (nguồn: `prompt log.docx`, `PromptID = 3`)
- **Phase:** `TV1 Phase 3` (`DTO design`)
- **Complete Prompt:**
  > *(Ghi chú trung thực: Trong file `prompt log.docx`, dòng `PromptID = 3` ghi nhận `Model = Claude Sonnet 5.5`, `Phrase = DTO design`, nhưng ô `Content` chưa được dán nguyên văn prompt gốc. Output từ lượt Claude này là tài liệu `DTO Design: Library Lending and Resource Management System` Sections `0`–`14` được dùng trực tiếp làm đầu vào cho lượt `AI-005`. Cần TV1 dán bổ sung nguyên văn prompt từ lịch sử chat Claude nếu còn lưu trước khi nộp Final Report.)*
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-004`, `04-output-evaluation.md#AI-004`, `05-human-verification.md#AI-004`

---

## Template cho các lượt tiếp theo (`AI-XXX`)
## `AI-005`
- **Ngày & Thành viên:** `2026-12-04` — `TV1`
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen` (nguồn: `prompt log.docx`, `PromptID = 4`)
- **Phase:** `TV1 Phase 3` (`DTO implementation`)
- **Complete Prompt:**
  > DTO Design: Library Lending and Resource Management System
  > 0. Design principles (Never expose internal or secret fields; Server-controlled fields are never accepted in requests; State changes are actions, not field edits; Responses are shaped for the screen; Naming: camelCase JSON, ISO-8601 dates, money as decimal numbers; Validation mirrors the DB and XSD)
  > 1. Common DTOs (PagedResponse<T>, ErrorResponse, Summary DTOs: BookSummary, CopySummary, ReaderSummary, UserSummary)
  > 2. Authentication and users (LoginRequest, CreateUserRequest, UpdateUserRequest, LoginResponse, UserResponse)
  > 3. Catalogue endpoints (Publishers, Authors, Categories, Books: CreateBookRequest, UpdateBookRequest, BookSearchRequest, BookResponse, BookListItemResponse)
  > 4. Copies endpoints (CreateCopyRequest, UpdateCopyRequest, ChangeCopyStatusRequest, CopyResponse, CopyAvailabilityResponse)
  > 5. Readers and memberships (RegisterReaderRequest, UpdateReaderRequest, ChangeReaderStatusRequest, RenewMembershipRequest, ReaderResponse, MembershipResponse, MembershipTypeRequest, MembershipTypeResponse)
  > 6. Loans (CreateLoanRequest, RenewLoanRequest, LoanSearchRequest, LoanResponse, RenewalResponse, RenewalHistoryItem)
  > 7. Returns (ReturnLoanRequest, ReturnResponse)
  > 8. Reservations (CreateReservationRequest, CancelReservationRequest, ReservationSearchRequest, ReservationResponse)
  > 9. Penalties and payments (CalculatePenaltiesRequest, WaivePenaltyRequest, CreatePaymentRequest, PenaltySearchRequest, PenaltyResponse, PaymentResponse)
  > 10. Dashboard and reports (DashboardSummaryResponse, LoanStatusReportResponse, AvailabilityReportResponse, MonthlyVolumeResponse, PopularTitlesResponse, InactiveItemsResponse, AverageLoanDurationResponse)
  > 13. Role access summary
  > 14. Assumptions
  > Based on DTO design, implement DTO in C# class
  *(Ghi chú: Prompt gốc gửi cho Gemini đính kèm đầy đủ bảng mô tả từng field, kiểu dữ liệu và validation của các mục `0`–`14`; không chứa secrets.)*
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-005`, `04-output-evaluation.md#AI-005`, `05-human-verification.md#AI-005`

---

## `AI-006`
- **Ngày & Thành viên:** `2026-12-04` — `TV1`
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen`
- **Phase:** `TV1 Phase 4, 5, 6, 7` (CRUD & Workflow REST API, Validation, Exception Handling)
- **Complete Prompt:**
  > Here are the requirements for Library Lending and Resource Management System project:
  > Project objective: Manage publications, physical copies, readers, lending, returns, renewals, reservations, overdue items, and penalties.
  > Required user roles: Administrator; Librarian; Reader; Library Manager.
  > Core data entities: Book, author, publisher, category, copy, reader, membership, loan, return, renewal, reservation, penalty, payment.
  > Main business workflow: Register publication -> register reader -> search/reserve -> loan -> renew or return -> calculate overdue and penalty -> settle or waive.
  > Business rules and validation: Enforce borrowing limits and reservation queue. Block renewal when overdue or another reader is waiting.
  > Required REST API scope: Catalogue, copies, readers, loans, returns, reservations, penalties, and dashboard endpoints.
  > Required data aggregation and reports: Show active and overdue loans, availability, monthly volume, popular titles, inactive items, and average loan duration.
  > Based on requirements above, implement CRUD API for each data entities. The constraints are:
  > •	Server-side validation for input data 
  > •	If invalid data input occurs, exception handling and appropriate HTTP status codes.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-006`, `04-output-evaluation.md#AI-006`, `05-human-verification.md#AI-006`

---

## `AI-007`
- **Ngày & Thành viên:** `2026-12-05` — `TV1`
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen`
- **Phase:** `TV1 Phase 4` (Authentication — Public Account Registration)
- **Complete Prompt:**
  > add register account api
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-007`, `04-output-evaluation.md#AI-007`, `05-human-verification.md#AI-007`

---

## `AI-008`
- **Ngày & Thành viên:** `2026-12-15` — `TV1`
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen`
- **Phase:** `TV1 Phase 4` (`Seed Data & CSV Filtering`)
- **Complete Prompt:**
  > tôi đang làm việc với dự án quản lý thư viện và tôi cần feed dữ liệu từ 1 file csv vào cơ sở dữ liệu. 1 số yêu cầu:
  > Đối chiếu các trường trong @[d:\Code\SoftwareIntegration\LibraryManagement\Models\Book.cs] và lọc bỏ những trường không cần thiết trong @[d:\Code\SoftwareIntegration\LibraryManagement\google_books_dataset.csv]. Đầu ra:
  > Dữ liệu đc khởi tạo và khi chạy api getbook có hiển thị các cuốn sách
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-008`, `04-output-evaluation.md#AI-008`, `05-human-verification.md#AI-008`
