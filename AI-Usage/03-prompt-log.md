# 03 — Complete Prompt Log

Lưu trữ **complete prompt log** (nguyên văn các prompt đã sử dụng với AI của **TV1**, **TV2**, **TV3** theo Mục III tài liệu môn học, phân tách bằng ID duy nhất `AI-TV1-*`, `AI-TV2-*`, `AI-TV3-*`). **Tuyệt đối không ghi mật khẩu thật, token, API key hoặc dữ liệu nhạy cảm (thay bằng `<REDACTED>` nếu có).**

---

## `AI-TV2-001`
- **Ngày & Thành viên:** `2026-12-03` — `TV2` *(trước đây `AI-001`)*
- **Phase:** `TV2 Phase 1, 2, 3` (Repo & Dev Environment, Docker & SQL Server, CI/CD Foundation)
- **Complete Prompt:**
  > Đóng vai TV2 – Integration, Data & DevOps cho bài tập lớn nhóm 4 sinh viên môn Software Systems Integration (đề tài SSI-02: Library Lending and Resource Management System). Dựa trên tài liệu `Software Systems Integration Final Test Requirements.docx`, hãy: (1) Thiết kế bộ tài liệu kỹ thuật trong `docs/` (`requirements.md`, `architecture.md`, `api-contract.md`, `integration.md`, `deployment.md`); (2) Tạo `plans/MASTER-ROADMAP.md` và 4 file Plan chi tiết cho TV1–TV4 (mỗi Phase đủ 10 mục chuẩn); (3) Khởi tạo cấu trúc repo (`README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`, `AI-Usage/`); (4) Triển khai Docker Compose chạy SQL Server 2022 có persistent volume, health check, không hardcode mật khẩu và kiểm thử thực tế; (5) Thiết lập GitHub Actions CI cho hạ tầng và chuẩn bị CD template. Giữ kiến trúc đơn giản (ASP.NET Core Web API + EF Core + SQL Server + Web SPA, không Microservices/Redis/Kafka/CQRS), không tạo code BE/FE giả, không tự ý commit/push.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV2-001`, `04-output-evaluation.md#AI-TV2-001`, `05-human-verification.md#AI-TV2-001`

---

## `AI-TV1-002`
- **Ngày & Thành viên:** `2026-12-04` — `TV1` *(trước đây `AI-002` TV1)*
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
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-002`, `04-output-evaluation.md#AI-TV1-002`, `05-human-verification.md#AI-TV1-002`

---

## `AI-TV1-003`
- **Ngày & Thành viên:** `2026-12-04` — `TV1` *(trước đây `AI-003` TV1)*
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
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-003`, `04-output-evaluation.md#AI-TV1-003`, `05-human-verification.md#AI-TV1-003`

---

## `AI-TV1-004`
- **Ngày & Thành viên:** `2026-12-04` — `TV1` *(trước đây `AI-004` TV1)*
- **AI Tool & Model:** Claude — `Claude Sonnet 5.5` (nguồn: `prompt log.docx`, `PromptID = 3`)
- **Phase:** `TV1 Phase 3` (`DTO design`)
- **Complete Prompt:**
  > *(Ghi chú trung thực: Trong file `prompt log.docx`, dòng `PromptID = 3` ghi nhận `Model = Claude Sonnet 5.5`, `Phrase = DTO design`, nhưng ô `Content` chưa được dán nguyên văn prompt gốc. Output từ lượt Claude này là tài liệu `DTO Design: Library Lending and Resource Management System` Sections `0`–`14` được dùng trực tiếp làm đầu vào cho lượt `AI-TV1-005`. Cần TV1 dán bổ sung nguyên văn prompt từ lịch sử chat Claude nếu còn lưu trước khi nộp Final Report.)*
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-004`, `04-output-evaluation.md#AI-TV1-004`, `05-human-verification.md#AI-TV1-004`

---

## `AI-TV1-005`
- **Ngày & Thành viên:** `2026-12-04` — `TV1` *(trước đây `AI-005` TV1)*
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
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-005`, `04-output-evaluation.md#AI-TV1-005`, `05-human-verification.md#AI-TV1-005`

---

## `AI-TV1-006`
- **Ngày & Thành viên:** `2026-12-04` — `TV1` *(trước đây `AI-006` TV1)*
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
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-006`, `04-output-evaluation.md#AI-TV1-006`, `05-human-verification.md#AI-TV1-006`

---

## `AI-TV1-007`
- **Ngày & Thành viên:** `2026-12-05` — `TV1` *(trước đây `AI-007` TV1)*
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen`
- **Phase:** `TV1 Phase 4` (Authentication — Public Account Registration)
- **Complete Prompt:**
  > add register account api
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-007`, `04-output-evaluation.md#AI-TV1-007`, `05-human-verification.md#AI-TV1-007`

---

## `AI-TV2-002`
- **Ngày & Thành viên:** `2026-12-09` — `TV2` *(trước đây `AI-004` TV2)*
- **Phase:** `TV2 Phase 4` (XML Data Contract & XSD)
- **Complete Prompt:**
  > Đóng vai TV2 – Integration, Data & DevOps thực hiện Phase 4 (`plans/TV2-INTEGRATION-DEVOPS.md`) theo `docs/integration.md`: (1) Tạo `schemas/library-catalog.xsd` chuẩn W3C XSD 1.0 (`urn:ssi02:library-catalog:v1`) kiểm tra `ISBN` (10/13 chữ số, từ chối chuỗi ngắn như `1234`), `Title`, `Authors/Author` (`minOccurs="1"`), `Category`, `Publisher`, `Year` (`1450..2100`), `Copy/@code` và `Copy/@status`; (2) Tạo 3 file XML mẫu: `samples/xml/catalog-valid.xml` (>= 3 đầu sách hợp lệ), `samples/xml/catalog-invalid-schema.xml` (lỗi cấu trúc/kiểu XSD), và `samples/xml/catalog-invalid-business.xml` (hợp lệ XSD nhưng trùng `CopyCode` để kiểm thử rollback); (3) Kiểm thử thực tế cả 3 file và các biên regex bằng W3C XSD 1.0 validator, không chỉnh sửa code TV1/TV3 và không tự ý commit/push.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV2-002`, `04-output-evaluation.md#AI-TV2-002`, `05-human-verification.md#AI-TV2-002`

---

## `AI-TV3-002`
- **Ngày & Thành viên:** `2026-12-11` — `TV3` *(trước đây `AI-002` TV3)*
- **Phase:** `TV3 Phase 1, 2` (Frontend Setup, Authentication & Role-based UI)
- **Complete Prompt:**
  > Đóng vai TV3 – Frontend Lead cho hệ thống SSI-02 (`Group05-SSI-02-Library-Lending-and-Resource-Management-System`). Dựa trên `docs/requirements.md`, `docs/api-contract.md` và `AGENTS.md`: (1) Liệt kê toàn bộ đầu việc Frontend và chia lộ trình theo 4 tuần; (2) Chuyển đổi kế hoạch và tài liệu Frontend (`plans/TV3-FRONTEND.md`, `src/Frontend/README.md`, `docs/architecture.md`, `docs/api-contract.md`, `docs/deployment.md`) sang **ASP.NET Core MVC / Razor Pages (.NET 8)**, không dùng Node.js/React/Vite và không sửa các file CI/Docker thuộc phạm vi TV2; (3) Triển khai từng bước khung Tuần 1 tại `src/Frontend/LibraryManagement.Web/` gồm: cấu hình `ApiSettings__BaseUrl`, `ApiClient` + `AuthHeaderHandler` + `UnauthorizedExceptionFilter` (xử lý `401` tập trung và parse error envelope `camelCase`), layout `_Layout.cshtml` responsive tới `390px`, `AuthService` lưu Session, `AccountController` (`Login`/`Register`/`Logout`/`AccessDenied`) và `RequireRoleAttribute` cho 4 roles (`Administrator`, `Librarian`, `Reader`, `LibraryManager`); (4) Kiểm chứng bằng `dotnet build --configuration Release` đạt 0 lỗi, không hardcode secrets và commit tách bạch từng bước trên nhánh tính năng `feat/tv3-mvc-setup` (tách từ `develop`, không commit thẳng lên `main`).
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV3-002`, `04-output-evaluation.md#AI-TV3-002`, `05-human-verification.md#AI-TV3-002`

---

## `AI-TV2-003`
- **Ngày & Thành viên:** `2026-12-12` — `TV2` *(trước đây `AI-005` TV2)*
- **Phase:** `TV2 Phase 2, 5, 6` (Docker Compose 3 services, XML Import/Export API, Reporting & Export APIs trên `origin/develop`)
- **Complete Prompt:**
  > Đóng vai TV2 – Integration, Data & DevOps đồng bộ nhánh `backend` với `origin/develop` và triển khai TV2 Phase 2, 5, 6: (1) Đưa project Backend của TV1 vào `src/Backend/LibraryManagement.Api/`, chuẩn hóa `/api/...`, `/health`, fail-fast `Jwt:Secret`, `Cors__AllowedOrigins`, DTO `camelCase` và `DbSeeder` (4 demo accounts); (2) Hoàn thiện `docker/backend.Dockerfile` (`.NET 10`), `docker/frontend.Dockerfile` (`.NET 8`), bỏ `profiles:` khỏi `docker-compose.yml` và cập nhật `.github/workflows/ci.yml` + `scripts/up.sh`; (3) Cài đặt `XmlCatalogService` & `XmlCatalogController` (`POST /api/xml/catalog/import` validate XSD trước khi mở transaction & rollback `409` khi trùng `CopyCode`, `GET /api/xml/catalog/export` xuất UTF-8 chuẩn round-trip); (4) Cài đặt `ReportService` & `ReportsController` (`/api/reports/dashboard`, `popular-titles`, `inactive-items`, `drill-down`, `export` `csv|json|xml`, chặn `fromDate > toDate` `400`); (5) Kiểm thử full-stack bằng `docker compose up -d --build --wait` với dữ liệu thực tế.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV2-003`, `04-output-evaluation.md#AI-TV2-003`, `05-human-verification.md#AI-TV2-003`

---

## `AI-TV3-003`
- **Ngày & Thành viên:** `2026-12-14` — `TV3` *(trước đây `AI-003` TV3)*
- **Phase:** `TV3 Phase 3, 4, 5, 6, 7` (Catalogue, Lending, XML UI, Dashboard & Deployment Prep)
- **Complete Prompt:**
  > Dựa trên `docs/api-contract.md` và `docs/integration.md`, triển khai tiếp toàn bộ phần còn lại của TV3 trong `src/Frontend/LibraryManagement.Web/` (không dùng mock data, viết comment tiếng Anh): (1) Phase 3–4: `BooksController`, `CatalogMetaController`, `ReadersController`, `LoansController`, `ReservationsController`, `PenaltiesController` và Views; (2) Mở rộng `IApiClient`/`ApiClient.cs` với `PostMultipartAsync` và `GetBytesAsync`; (3) Phase 5: `XmlCatalogController` + View (upload `.xml`, bảng lỗi XSD 4 cột `camelCase`, `409` rollback, Export XML); (4) Phase 6: `DashboardController` + View + `_DrillDownPartial` (4 KPIs, 2 biểu đồ `Chart.js` CDN, 2 bảng, filter chặn `fromDate > toDate`, modal drill-down đúng ngữ cảnh và Export CSV/JSON/XML); (5) Phase 7 Prep: kiểm tra `appsettings.Production.json`, `ForwardedHeaders` trong `Program.cs`, cập nhật `docs/deployment.md`, `AI-Usage/` và chạy `dotnet publish -c Release`.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV3-003`, `04-output-evaluation.md#AI-TV3-003`, `05-human-verification.md#AI-TV3-003`

---

## `AI-TV1-008`
- **Ngày & Thành viên:** `2026-12-15` — `TV1` *(trước đây `AI-008` TV1)*
- **AI Tool & Model:** Antigravity Coding Agent — `Gemini 4.0 Hydrogen`
- **Phase:** `TV1 Phase 4` (`Seed Data & CSV Filtering`)
- **Complete Prompt:**
  > tôi đang làm việc với dự án quản lý thư viện và tôi cần feed dữ liệu từ 1 file csv vào cơ sở dữ liệu. 1 số yêu cầu:
  > Đối chiếu các trường trong @[d:\Code\SoftwareIntegration\LibraryManagement\Models\Book.cs] và lọc bỏ những trường không cần thiết trong @[d:\Code\SoftwareIntegration\LibraryManagement\google_books_dataset.csv]. Đầu ra:
  > Dữ liệu đc khởi tạo và khi chạy api getbook có hiển thị các cuốn sách
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV1-008`, `04-output-evaluation.md#AI-TV1-008`, `05-human-verification.md#AI-TV1-008`

---

## `AI-TV3-004`
- **Ngày & Thành viên:** `2026-12-15` — `TV3` *(trước đây `AI-004` TV3)*
- **Phase:** `TV3 Runtime QA Prep` (Chuẩn bị kiểm thử tích hợp Frontend `LibraryManagement.Web`)
- **Complete Prompt:**
  > Tạo một kịch bản kiểm thử thủ công ngắn gọn dạng checklist theo đúng trình tự thực thi để test runtime toàn bộ Frontend (`LibraryManagement.Web`) khi nối với Backend API: (1) Kiểm tra `401 Unauthorized` (token hết hạn/sai tự xóa session và redirect `/Account/Login`); (2) Kiểm tra RBAC & 4 Demo Accounts (`Administrator`, `Librarian`, `Reader`, `LibraryManager`) — menu hiển thị và trang `403`; (3) Kiểm tra CRUD & Workflow cốt lõi (`Books`, `Copies`, `Readers`, `Loans` → `Renew` → `Return` → `Penalties` `Pay`/`Waive`, hiển thị lỗi `400`/`409`); (4) Kiểm tra Phase 5 XML Import (`catalog-valid.xml`, `catalog-invalid-schema.xml` đủ 4 cột lỗi, `catalog-invalid-business.xml` báo `409`) và XML Export UTF-8; (5) Kiểm tra Phase 6 Dashboard (filter ngày/thể loại, chặn `fromDate > toDate`, khớp số dòng Drill-down từng KPI/chart, `Availability Rate` sang `/Books?availableOnly=true`, Export đủ `CSV`/`JSON`/`XML`); (6) Kiểm tra Responsive `390x844` (`scrollWidth <= innerWidth`) trên tất cả các trang.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV3-004`, `04-output-evaluation.md#AI-TV3-004`, `05-human-verification.md#AI-TV3-004`

---

## `AI-TV2-004`
- **Ngày & Thành viên:** `2026-12-15` — `TV2` (Multi-Agent Swarm)
- **Phase:** `TV2 Phase 2–7` (`main` Baseline Integration trên `feat/tv2-main-integration`)
- **Complete Prompt:**
  > Tích hợp toàn bộ phần việc TV2 (Phases 2–7: XML/XSD, Reporting/Dashboard APIs, Docker Compose 3 services, CI/CD, integration glue và xUnit tests) lên baseline `origin/main` (`feat/tv2-main-integration`) mà **tuyệt đối không sửa đè mã nguồn sở hữu của TV1 (`Models/`, `LibraryDbContext.cs`, `Migrations/`, `CirculationService.cs`, `google_books_dataset.csv`) và TV3 (`src/Frontend/LibraryManagement.Web/` trừ phần tối thiểu `UseHttpsRedirection` & `DashboardController.LoadCategoriesAsync`)**: (1) Đồng bộ `schemas/library-catalog.xsd` (`CopyCodeType` `[A-Za-z0-9\-]{4,30}`, `Publication minOccurs="0"`) và cài đặt `XmlCatalogController`/`XmlCatalogService` (`DtdProcessing.Prohibit`, `XmlResolver=null`, `IsolationLevel.Serializable`, UTF-8 no-BOM export bỏ qua sách CSV chưa có bản sao); (2) Cài đặt `ReportsController`/`ReportService` khớp `LoanStatus` của `main` và flat `ReportDrillDownLoanDto` khớp TV3 `LoanDto`, chống CSV CWE-1236; (3) Thêm `ApiRoutePrefixConvention` (`/api`), `/health` & `/api/health`, `DefaultCors`, `JwtTokenService.ResolveSecret`, `OnTokenValidated`, DTO aliases (`LoginResponse.Token`, `UserResponse.Id`/`Role`/`ReaderId`, `CategoryResponse.Id`), `DbSeeder` `Seed:DemoData`; (4) Tạo non-root `docker/backend.Dockerfile` (`.NET 10`) & `docker/frontend.Dockerfile` (`.NET 8`), bỏ `profiles:`, bắt buộc `JWT_SECRET:?`, cập nhật `ci.yml` và viết hermetic xUnit tests tại `tests/LibraryManagement.Tests/`; (5) Hợp nhất `AI-Usage/`, cập nhật `docs/*`, `plans/*`, `README.md`, `CHANGELOG.md` và xác minh bằng Docker Compose E2E thật.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV2-004`, `04-output-evaluation.md#AI-TV2-004`, `05-human-verification.md#AI-TV2-004`

---

## `AI-TV1-009`, `AI-TV3-005`, `AI-TV4-001` — Hoàn thiện Contract FE–BE, Concurrency, QA Suite, E2E & Báo cáo (`2026-12-15`, `TV1`, `TV3`, `TV4`)

- **Công cụ:** Antigravity Coding Agent & Multi-Agent Swarm
- **Nhiệm vụ / Mục tiêu:** Giải quyết toàn bộ 6 chênh lệch contract FE–BE (`docs/api-contract.md §5.1`), bổ sung `LoanStatusHistory` + migration, hardening concurrency (`UPDLOCK, HOLDLOCK` + atomic `ExecuteUpdateAsync`), bổ sung Admin `/users/{id}/role` & `/status` và `UsersController` UI, sửa lỗi `401` & tràn ngang mobile `390x844`, mở rộng xUnit (`45/45`), chạy kiểm chứng Live Docker Compose + SQL-vs-API (`11/11`) + Playwright E2E, và hoàn thiện bộ tài liệu QA, Final Report DOCX, Slides PPTX, Demo Script & `AI-Usage/`.
- **Tóm tắt Prompt điều phối:**
  - *Backend (`TV1`):* Bổ sung `LoanStatusHistory` + EF Core migration, auto-`Standard` membership khi register, hardening concurrency cho `CreateLoan`/`ReturnLoan`/`CreatePayment`/`WaivePenalty`, thêm `PUT /api/users/{id}/role` & `/status` (chặn tự hạ quyền/tự khóa `409`), đồng bộ 1-based pagination, ISBN-13 có gạch nối, `/pay`, `Waive` `1..255`, xóa `WeatherForecast*`.
  - *Frontend (`TV3`):* Đồng bộ `ApiClient.GetPagedAsync<T>`, tách `UnauthorizedApiException` khỏi `ApiException`, đồng bộ Books/CatalogMeta/Readers/Loans+StatusHistory/Reservations/Penalties, thêm Admin `UsersController` + View, sửa tràn ngang footer ở mobile `390x844`.
  - *QA & Report (`TV4`):* Tạo `tests/api-collection/` (`.http` & Postman v2.1), `tests/evidence/` (`test-plan.md`, `unit-integration-test-results.md`, `report-reconciliation.md`, `e2e-verification-report.md`, `boundary-rule-revision.md`, 6 screenshots), mở rộng `LibraryManagement.Tests` lên `45/45` tests, kiểm chứng Live Docker + `27/27` API + `11/11` SQL reconciliation + Playwright E2E, biên soạn Final Report DOCX, Slides PPTX, Demo Script và đồng bộ `plans/` + `AI-Usage/` với nguyên tắc trung thực tuyệt đối (không tick các hạng mục Public Cloud Deployment & Demo Video chưa thực hiện).
- **Tham chiếu kết quả:** `02-progress-timeline.md#AI-TV1-009`, `05-human-verification.md#AI-TV1-009`, `06-contribution-map.md`, `07-reflection.md`, `tests/evidence/boundary-rule-revision.md`

---

## `AI-TV4-003`
- **Ngày & Thành viên:** `2026-12-14`..`2026-12-15` — `TV4`
- **Phase:** `TV4 Phase 1–2` (Test Planning & AI-Usage Setup; API & Business Rule Testing)
- **Công cụ:** Claude Code (`Claude Opus 5.5`), chạy trực tiếp trong repository
- **Complete Prompt (các lượt liên tiếp trong cùng phiên, nguyên văn):**
  > tôi là TV4, hãy đọc nhiệm vụ ở plans/TV4-QA-DOCUMENTATION.md, xem đã làm được gì, những phần nào đủ điều kiện để hoàn thành và hoàn thành phần đó

  > tiep tuc di

  > tiep tuc nhiem vu tv4

  > clone lai project tai https://github.com/FrostBite1707/Group05-SSI-02-Library-Lending-and-Resource-Management-System.git

  > co, khoi phuc va tiep tuc nhiem vu tv4
- **Ngữ cảnh AI tự đọc:** `AGENTS.md`, `README.md`, `docs/*.md`, `plans/*.md`, `AI-Usage/*.md`, `CHANGELOG.md`, mã nguồn `src/Backend/LibraryManagement/**` (Controllers, DTOs, Services, Data, Models).
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV4-003`, `04-output-evaluation.md#AI-TV4-003`, `05-human-verification.md#AI-TV4-003`

---

## `AI-TV4-004`
- **Ngày & Thành viên:** `2026-12-15` — `TV4`
- **Phase:** `TV4 Phase 3–4` (Boundary & XML/XSD Testing; Aggregation & Integration Testing)
- **Công cụ:** Claude Code (`Claude Opus 5.5`)
- **Complete Prompt (nguyên văn):**
  > tiep tuc phase 3 va phase 4
- **Ngữ cảnh AI tự đọc:** `plans/TV4-QA-DOCUMENTATION.md`, `docs/integration.md`, `schemas/library-catalog.xsd`, `samples/xml/*`, `src/Backend/LibraryManagement/Services/{XmlCatalogService,ReportService,CirculationService}.cs`, `DTOs/ValidationAttributes.cs`, `DTOs/ReportDtos.cs`.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV4-004`, `04-output-evaluation.md#AI-TV4-004`, `05-human-verification.md#AI-TV4-004`

---

## `AI-TV4-005`
- **Ngày & Thành viên:** `2026-12-15` — `TV4`
- **Phase:** `TV4 Phase 5` (chuẩn bị — tập dượt E2E local)
- **Công cụ:** Claude Code (`Claude Opus 5.5`)
- **Complete Prompt (nguyên văn):**
  > tiep di
- **Ngữ cảnh AI tự đọc:** `src/Frontend/LibraryManagement.Web/**` (Program.cs, Controllers, Filters, Views/Shared/_Layout.cshtml), `plans/TV4-QA-DOCUMENTATION.md` Phase 5.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV4-005`, `04-output-evaluation.md#AI-TV4-005`, `05-human-verification.md#AI-TV4-005`

---

## `AI-TV4-006`
- **Ngày & Thành viên:** `2026-12-15` — `TV4`
- **Phase:** `TV4 Phase 2–5` (regression sau PR #8, hợp nhất tài liệu, commit/PR)
- **Công cụ:** Claude Code (`Claude Opus 5.5`)
- **Complete Prompt (các lượt liên tiếp, nguyên văn):**
  > 1 va 2

  > commit va  tao pr cua

  > cach 2

  > xong

  > trong folder tv04 co gi

  > co, doi chieu va gop lai, neu on thi commit va tao pr
- **Ngữ cảnh AI tự đọc:** `D:\SSI\tv04` (bản sao phần TV4 của `feat/complete-ssi02`), `git diff d69abd8..origin/main` (Backend/Frontend/docs), `docs/api-contract.md` (bản mới), `tests/evidence/boundary-rule-revision.md`, `tests/LibraryManagement.Tests/*`, các file xung đột merge.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV4-006`, `04-output-evaluation.md#AI-TV4-006`, `05-human-verification.md#AI-TV4-006`

---

## `AI-TV3-006`
- **Ngày & Thành viên:** `2026-12-16` — `TV3`
- **Phase:** `TV3 UI Redesign Preview` (Thử nghiệm giao diện mới trên nhánh `feat/tv3-ui-redesign`)
- **Công cụ:** Antigravity Coding Agent
- **Complete Prompt:**
  > Chuyển sang nhánh Frontend (`feat/tv3-ui-redesign`), giữ nguyên mã nguồn `src/Frontend/LibraryManagement.Web/` (chưa áp dụng vào ứng dụng thật cho đến khi tôi xác nhận hoàn thành) và tạo bộ 4 trang preview HTML liên kết qua lại (`Dashboard`, `Books`, `Loans`, `Login`) theo phong cách **Warm Academic Library** với các yêu cầu sau:
  > 1. **Bảng màu & Hình ảnh:** Nền kem giấy `#FAF7F2`, card trắng `#FFFFFF` (viền `#E7E0D3`), header xanh rêu `#1F4E46` có viền nhấn vàng đồng `#B45309`; đồng bộ cùng một màu cho các KPI box có chức năng tương tự, đa dạng màu sắc hài hòa trong từng box nhưng không để chữ trùng màu nền; thêm hình minh họa SVG thư viện ở Hero banner và trang Login (không chèn ảnh vào bảng dữ liệu); toàn bộ box/input lỗi hiển thị nền đỏ `#FEF2F2` và viền đỏ `#DC2626`.
  > 2. **Typography & Spacing:** Dùng cặp font `Newsreader` + `Inter`, tăng cỡ chữ tổng thể (`17px`), tăng margin/padding cho chữ, card, ô bảng, textbox và trạng thái `on focus`; tăng kích thước và độ tương phản cho các badge `Status` và bỏ khung trắng bao quanh phần tên + role.
  > 3. **Nút nổi 3D & Header:** Tạo hiệu ứng nút nổi 3D (có trạng thái hover nhấc nhẹ, ấn lún xuống, và không đổi màu sau khi bấm) cho các nút thao tác, nút `View details`/`Details`, và nút role/profile màu vàng góc phải; nút menu đang chọn nổi màu vàng kem `#FEF3C7` còn các nút menu khác nổi màu xanh `#296258`, chiều cao nút trên header gọn hơn nhưng vẫn giữ nguyên tỉ lệ header; nút Home (`SSI-02 Library`) gồm icon + chữ nổi 3D, đổi màu tạm thời khi ấn giữ rồi trả lại màu cũ khi nhả; sử dụng `pointerdown` (kèm hoàn tác khi `pointerleave`/`pointercancel`) để nút menu đổi màu ngay khi vừa ấn xuống trước khi nhả chuột.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-TV3-006`, `04-output-evaluation.md#AI-TV3-006`, `05-human-verification.md#AI-TV3-006`
