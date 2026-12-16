# Implementation Plan — TV3: Frontend Lead

- **Owner:** TV3 (Frontend Lead)
- **Objective:** Xây dựng Web Frontend (>= 5 business screens), giao diện đăng nhập & điều hướng theo vai trò (4 roles), client-side validation, tích hợp đầy đủ REST APIs của TV1 & TV2, màn hình XML Import/Export, Dashboard (KPIs, grouped table, 2 chart types, filters, drill-down, export) và deploy Frontend gọi được Deployed Backend.
- **Dependencies:** `docs/api-contract.md`; Backend Auth/CRUD của TV1; XML & Reporting APIs + Deployed Backend URL từ TV2.
- **Current status:** `DONE` *(Phases 1–7 `DONE`: đã đồng bộ lên `.NET 10` (`net10.0`), triển khai public trên Azure `https://ssi02-group05.eastasia.cloudapp.azure.com`, pass `29/29` Playwright E2E Desktop `1440x900` + Mobile `390x844`, và hoàn thiện giao diện **EmberVault — Warm Academic Library** + trang `/Account/Profile`)*
- **Danh sách Phase:**
  - Phase 1: Frontend Setup
  - Phase 2: Authentication & Role-based UI
  - Phase 3: Catalogue, Copy & Reader Management
  - Phase 4: Lending & Business Workflow Screens
  - Phase 5: XML Import/Export UI
  - Phase 6: Dashboard, Charts, Filters & Reports
  - Phase 7: API Integration & Frontend Deployment
- **Expected deliverables:**
  - Ứng dụng Web Frontend tại `src/Frontend/`
  - >= 5 màn hình nghiệp vụ đầy đủ CRUD, search/filter/sort/pagination, client-side validation
  - Dashboard trực quan + XML Import/Export UI
  - Deployed Frontend URL gọi được Deployed Backend

---

## Phase 1 – Frontend Setup

1. **Mục tiêu:** Khởi tạo Web Frontend bằng **ASP.NET Core MVC (hoặc Razor Pages)**, cấu hình routing, typed `HttpClient` + `DelegatingHandler` (đọc `ApiSettings__BaseUrl`) và layout khung (`_Layout.cshtml`).
2. **Điều kiện tiên quyết:** Đã cài `.NET 10` SDK (không dùng Node.js/npm/React); thống nhất dùng ASP.NET Core MVC/Razor Pages (`net10.0`).
3. **Checklist nhiệm vụ:**
   - [x] TV3-P1-T1: Khởi tạo project tại `src/Frontend/LibraryManagement.Web/` bằng `dotnet new mvc` (hoặc `dotnet new webapp`).
   - [x] TV3-P1-T2: Cấu hình `appsettings.json` / `src/Frontend/.env.example` (`ApiSettings__BaseUrl`), tạo `ApiClient` / `AuthHeaderHandler` (`DelegatingHandler` gắn JWT Bearer token từ Session/Cookie), parse thống nhất error envelope `camelCase` (`{ status, title, detail, errors }`) và **xử lý tập trung `401 Unauthorized`** (handler xóa token/session và ném `UnauthorizedApiException`; MVC `IExceptionFilter` hoặc Middleware bắt exception này để sign out và redirect về `/Account/Login` kèm thông báo; mọi MVC Controller action bọc `try/catch` hiển thị lỗi rõ ràng qua `TempData["ErrorMessage"]`/View banner, không crash `500`).
   - [x] TV3-P1-T3: Tạo layout chung `_Layout.cshtml` **responsive tới viewport mobile `390px`** (Sidebar/Navbar Bootstrap thu gọn được trên mobile, bảng bọc `.table-responsive` / `overflow-x: auto`, chart co giãn theo container, Header hiển thị user & role, Alert/Toast thông báo lỗi API).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`, `src/Frontend/LibraryManagement.Web/Program.cs`, `src/Frontend/LibraryManagement.Web/appsettings.json`, `src/Frontend/LibraryManagement.Web/Services/ApiClient.cs`, `src/Frontend/LibraryManagement.Web/Views/Shared/_Layout.cshtml`.
5. **Các bước thực hiện:** Chạy `dotnet new mvc`, cấu hình Cookie/Session + `HttpClient`, tích hợp Chart.js (qua CDN hoặc `wwwroot/lib/`), tạo API client chuẩn.
6. **Output:** Khung Frontend ASP.NET Core MVC chạy được local và build không lỗi.
7. **Acceptance criteria:**
   - [x] `dotnet build` thành công.
   - [x] Đọc đúng biến cấu hình `ApiSettings:BaseUrl` (`ApiSettings__BaseUrl`).
   - [x] Ở viewport `390x844` không có thanh cuộn ngang ở cấp toàn trang (`scrollWidth=390 <= innerWidth=390`, xác minh Playwright trên `/Dashboard`, `/Books`, `/Loans`, `/Penalties`, `/Users`).
8. **Cách kiểm thử:** `dotnet build -c Release` (`0 Warning, 0 Error`) và Playwright E2E trên Docker Compose (`1440x900` & `390x844`).
9. **Dependencies hoặc blockers:** Không phụ thuộc Node.js/npm.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 2 – Authentication & Role-based UI

1. **Mục tiêu:** Xây dựng màn hình Login/Register, lưu trạng thái phiên đăng nhập và phân quyền điều hướng (Role-based navigation & Protected Routes) cho 4 roles.
2. **Điều kiện tiên quyết:** TV3 Phase 1 `DONE`; TV1 Phase 3 (`/api/auth/*`) sẵn sàng để test thật.
3. **Checklist nhiệm vụ:**
   - [x] TV3-P2-T1: Tạo trang Login & Register (`AccountController` + Razor Views) kèm validation (`DataAnnotations` / client-side).
   - [x] TV3-P2-T2: Lưu JWT token và thông tin user/role an toàn trong Session/Cookie Auth (`HttpContext.Session` hoặc Cookie Claims), hỗ trợ logout và đồng bộ với handler `401` (xóa session ngay khi token hết hạn hoặc không hợp lệ).
   - [x] TV3-P2-T3: Ẩn/hiện menu trong `_Layout.cshtml` và chặn truy cập Controller/Action theo vai trò (`Administrator`, `Librarian`, `Reader`, `LibraryManager`).
4. **Files cần tạo hoặc chỉnh sửa:** `Controllers/AccountController.cs`, `Views/Account/Login.cshtml`, `Views/Account/Register.cshtml`, `Filters/RequireRoleAttribute.cs`.
5. **Các bước thực hiện:** Thiết kế form login, xử lý `401`/`403` từ API, cấu hình role filter/guard.
6. **Output:** Đăng nhập và phân quyền giao diện hoạt động cho cả 4 roles.
7. **Acceptance criteria:**
   - [x] `Reader` không thấy menu quản lý hệ thống/XML import/Dashboard quản trị (`Users` chỉ hiển thị cho `Administrator`).
   - [x] Khi API trả `401 Unauthorized` (token hết hạn/sai), `UnauthorizedApiException` tách khỏi `ApiException` -> tự động xóa session và chuyển về `/Account/Login?returnUrl=...`.
   - [x] Truy cập trái phép route chuyển về trang thông báo hoặc login.
8. **Cách kiểm thử:** Đã xác minh qua Playwright E2E trên Docker Compose với các role Admin, Librarian, Reader và kịch bản `401` session expiry.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 3 – Catalogue, Copy & Reader Management

1. **Mục tiêu:** Xây dựng màn hình quản lý danh mục sách (`Book`, `Author`, `Publisher`, `Category`, `Copy`) và quản lý độc giả/thẻ thành viên (`Reader`, `Membership`).
2. **Điều kiện tiên quyết:** TV3 Phase 2 `DONE`; TV1 Phase 4 sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [x] TV3-P3-T1: Màn hình Danh mục sách (`Views/Books/Index.cshtml` & `Details.cshtml`: search, lọc thể loại/NXB/còn sách, sort, pagination, **Detail view** xem chi tiết tác giả và danh sách bản sao), có **trạng thái loading** (khóa nút tìm kiếm/submit khi đang gửi request) và bọc `try/catch` ở Controller lẫn script JS (hiển thị banner lỗi khi API lỗi, không phát sinh `500` hoặc `unhandledrejection`).
   - [x] TV3-P3-T2: Form Thêm/Sửa (`POST`/`PUT`) sách, Quản lý danh mục tham chiếu (`Authors`, `Publishers`, `Categories`) & Quản lý bản sao (`CopyCode`, `Status`) có client-side validation (`maxLength`, định dạng ISBN) dành cho `Administrator`/`Librarian`.
   - [x] TV3-P3-T3: Màn hình Quản lý Độc giả (Thêm/Sửa/Ngừng hoạt động `POST`/`PUT`/`DELETE`, **Detail view** xem chi tiết thẻ thành viên và lịch sử mượn/phạt) & Cấp/Gia hạn thẻ `Membership`, áp dụng `maxLength` khớp Backend (`FullName <= 150`, `Email <= 120`, ...).
4. **Files cần tạo hoặc chỉnh sửa:** `Controllers/BooksController.cs`, `Controllers/ReadersController.cs`, `Views/Books/Index.cshtml`, `Views/Books/Details.cshtml`, `Views/Readers/Index.cshtml`.
5. **Các bước thực hiện:** Xây dựng bảng phân trang, bộ lọc, modal/form tạo sửa và trang chi tiết.
6. **Output:** 2+ màn hình nghiệp vụ đầy đủ CRUD, search, filter, sort, pagination và detail view.
7. **Acceptance criteria:**
   - [x] Client-side validation chặn input rỗng, sai năm xuất bản, sai định dạng ISBN (hỗ trợ chuẩn hóa ISBN-13 có/không gạch nối) hoặc vượt `maxLength` trước khi gọi API.
   - [x] Có loading indicator khi tải danh mục/gửi form (`site.js`) và hiển thị alert/banner lỗi rõ ràng, 0 lỗi `500` và 0 console/page error trên Playwright E2E.
   - [x] Hiển thị thông báo lỗi rõ ràng từ server khi trùng `ISBN`/`CopyCode`, đồng bộ hoàn toàn `PagedResponse<T>` qua `ApiClient.GetPagedAsync<T>` + bổ sung màn hình quản trị `UsersController` (`Administrator`).
8. **Cách kiểm thử:** Đã xác minh `Books`, `CatalogMeta`, `Readers`, `Users` trên Live Docker Compose + Playwright E2E.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 4 – Lending & Business Workflow Screens

1. **Mục tiêu:** Xây dựng các màn hình Mượn – Trả – Gia hạn – Đặt trước (kèm xem `LoanStatusHistory`) và màn hình Phạt – Thanh toán – Miễn phạt.
2. **Điều kiện tiên quyết:** TV3 Phase 3 `DONE`; TV1 Phase 5–6 sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [x] TV3-P4-T1: Màn hình Quản lý Mượn/Trả/Gia hạn (`Views/Loans/Index.cshtml`): tạo phiếu mượn, trả sách, gia hạn, lọc trạng thái (`Active`, `Renewed`, `Overdue`, `Returned`), xem timeline `LoanStatusHistory`.
   - [x] TV3-P4-T2: Màn hình Đặt trước (`Views/Reservations/Index.cshtml`): đặt trước sách khi hết bản sao sẵn sàng, xem vị trí hàng đợi, hủy đặt trước.
   - [x] TV3-P4-T3: Màn hình Tiền phạt (`Views/Penalties/Index.cshtml`): xem danh sách phạt, ghi nhận thanh toán (`Librarian`/`Administrator`), miễn phạt kèm lý do (`LibraryManager`/`Administrator`).
4. **Files cần tạo hoặc chỉnh sửa:** `Controllers/LoansController.cs`, `Controllers/ReservationsController.cs`, `Controllers/PenaltiesController.cs`, `Views/Loans/Index.cshtml`, `Views/Reservations/Index.cshtml`, `Views/Penalties/Index.cshtml`.
5. **Các bước thực hiện:** Nối API Lending/Return/Renew/Reservation/Penalty theo đúng payload trong `docs/api-contract.md`, khóa nút và hiển thị loading state khi đang gửi request, bọc `try/catch` mọi handler và parse thống nhất JSON error envelope `{ status, title, detail, errors }` khi vi phạm business rule.
6. **Output:** Đầy đủ giao diện nghiệp vụ lưu thông & xử lý phạt.
7. **Acceptance criteria:**
   - [x] Xem được lịch sử chuyển trạng thái (`LoanStatusHistory`) của từng phiếu mượn (đọc từ `LoanDetailDto.StatusHistory` kèm fallback `GET /api/loans/{id}/history`).
   - [x] Nút `Waive` chỉ hiển thị/thực thi được với `LibraryManager` hoặc `Administrator`; hỗ trợ `PARTIALLY_PAID` và `POST /api/penalties/{id}/pay`.
8. **Cách kiểm thử:** Đã xác minh trên Live Docker Compose + Playwright E2E (`Loans`, `Loan Details + StatusHistory`, `Reservations`, `Penalties`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 5 – XML Import/Export UI

1. **Mục tiêu:** Xây dựng màn hình Upload/Import XML (hiển thị lỗi XSD chi tiết nếu sai) và nút Export danh mục XML.
2. **Điều kiện tiên quyết:** TV3 Phase 2 `DONE`; TV2 Phase 5 (`/api/xml/catalog/*`) sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [x] TV3-P5-T1: Tạo `XmlCatalogController` & View: chọn file `.xml` (`IFormFile`, check đúng đuôi/dung lượng), gửi `POST /api/xml/catalog/import` (`MultipartFormDataContent` field `file`).
   - [x] TV3-P5-T2: Hiển thị kết quả thành công (số sách/bản sao đã import) hoặc bảng danh sách lỗi XSD đầy đủ giá trị thực (`line`, `column`, `severity`, `message` theo `camelCase` JSON từ Backend).
   - [x] TV3-P5-T3: Nút tải xuống XML từ `GET /api/xml/catalog/export` (stream file về browser kèm xử lý lỗi).
4. **Files cần tạo hoặc chỉnh sửa:** `Controllers/XmlCatalogController.cs`, `Views/XmlCatalog/Index.cshtml`.
5. **Các bước thực hiện:** Tạo form upload `enctype="multipart/form-data"` (field `file`), parse lỗi `400`/`409` từ `{ status, title, detail, errors }` (`camelCase`), trả `File(...)` để download XML.
6. **Output:** Giao diện XML Import/Export trực quan phục vụ demo E2E.
7. **Acceptance criteria:**
   - [x] Upload `catalog-valid.xml` báo thành công và thấy sách mới ở `Views/Books/Index.cshtml` (`Books`).
   - [x] Upload `catalog-invalid-schema.xml` hiển thị bảng lỗi có giá trị thực ở cả 4 cột (`line`, `column`, `severity`, `message`) và `catalog-invalid-business.xml` báo `409` không thay đổi dữ liệu.
   - [x] File XML tải từ nút Export là UTF-8 no-BOM hợp lệ (`urn:ssi02:library-catalog:v1`).
8. **Cách kiểm thử:** Đã xác minh qua Live Docker Compose (`POST /XmlCatalog/Import`, `GET /XmlCatalog/Export`) và Playwright E2E.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 6 – Dashboard, Charts, Filters & Reports

1. **Mục tiêu:** Xây dựng trang Dashboard & Reports đáp ứng đầy đủ yêu cầu: >= 3 KPIs, 1 grouped summary table, 2 loại biểu đồ, Date filter, Business-dimension filter, Drill-down và Export báo cáo.
2. **Điều kiện tiên quyết:** TV3 Phase 2 `DONE`; TV2 Phase 6 (`/api/reports/*`) sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [x] TV3-P6-T1: Hiển thị 4 KPI cards (`Active Loans`, `Overdue Loans`, `Availability Rate`, `Avg Loan Duration`).
   - [x] TV3-P6-T2: Hiển thị 2 loại biểu đồ khác nhau (ví dụ Bar/Line chart `Monthly Lending Volume` và Horizontal Bar/Doughnut chart `Popular Titles` hoặc `Availability by Category`).
   - [x] TV3-P6-T3: Hiển thị Grouped Summary Table theo `Category` và danh sách `Inactive Items`.
   - [x] TV3-P6-T4: Tích hợp Date filter mặc định 6 tháng gần nhất (`fromDate`, `toDate`, **chặn ngay trên UI nếu `fromDate > toDate`**) + Business-dimension filter (`categoryId`), tính năng Drill-down khớp chính xác từng nguồn click (`Active Loans` -> `dimension=active`, `Overdue Loans` -> `dimension=overdue`, `Avg Loan Duration` -> `dimension=returned`, dòng `Category` -> `dimension=category`, cột tháng -> `dimension=month`; **KPI `Availability Rate` mở phân rã tồn kho bản sao hoặc điều hướng Catalogue lọc còn sẵn — không gọi `dimension=all`**), và nút Export (`CSV`, `JSON`, `XML`) bọc `try/catch` + loading state.
4. **Files cần tạo hoặc chỉnh sửa:** `Controllers/DashboardController.cs`, `Views/Dashboard/Index.cshtml`, `Views/Dashboard/_DrillDownPartial.cshtml`.
5. **Các bước thực hiện:** Gọi `/api/reports/dashboard`, `/popular-titles`, `/inactive-items`, `/drill-down`, `/export` bằng dữ liệu thật từ Backend (tuyệt đối không dùng fake/mock data ở bản hoàn chỉnh).
6. **Output:** Dashboard thống kê hoàn chỉnh cho `LibraryManager`, `Librarian`, `Administrator`.
7. **Acceptance criteria:**
   - [x] Đổi filter ngày/thể loại cập nhật lại các chỉ số theo kỳ, bảng và 2 biểu đồ đúng theo quy ước trong `docs/integration.md`; chọn `fromDate > toDate` bị chặn và báo lỗi ngay trên UI.
   - [x] Click drill-down từng KPI/bảng/biểu đồ hiển thị đúng tập bản ghi gốc khớp 11/11 đối chiếu SQL-vs-API; không phát sinh lỗi `500` hay console error.
   - [x] Export tải được file báo cáo CSV/JSON/XML về máy.
8. **Cách kiểm thử:** Đã xác minh trên Live Docker Compose + Playwright E2E (`/Dashboard`, `/Dashboard/DrillDown`, `/Dashboard/Export`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 7 – API Integration & Frontend Deployment

1. **Mục tiêu:** Hoàn tất tích hợp với Deployed Backend của TV2 và deploy Web Frontend ASP.NET Core MVC lên hosting public (Render / Railway / Azure App Service / Docker).
2. **Điều kiện tiên quyết:** TV3 Phase 3–6 `DONE`; TV2 Phase 8 (Deployed Backend URL) `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV3-P7-T1: Cấu hình biến môi trường production `ApiSettings__BaseUrl` trong Docker Compose (`http://backend:8080/api`) sau Caddy HTTPS proxy trên Azure.
   - [x] TV3-P7-T2: Deploy Frontend tại `https://ssi02-group05.eastasia.cloudapp.azure.com`, xác nhận `ForwardedHeaders` và giao tiếp API với Backend thành công (`29/29` Playwright E2E).
   - [x] TV3-P7-T3: Kiểm tra toàn bộ routing MVC/Razor (`/Dashboard`, `/Books`, `/Books/Details/2400`, `/CatalogMeta`, `/Readers`, `/Loans`, `/Loans/Details/7`, `/Reservations`, `/Penalties`, `/Users`, `/XmlCatalog`) đều trả `200 OK`.
   - [x] TV3-P7-T4: Ghi nhận nhật ký sử dụng AI của TV3 vào `AI-Usage/` cho phần Frontend UI & tích hợp API; rà soát không để lộ secrets/API keys trong source hoặc bản build.
4. **Files cần tạo hoặc chỉnh sửa:** Cấu hình publish/Docker cho Frontend nếu cần, `docs/deployment.md` (cập nhật URL Frontend Azure).
5. **Các bước thực hiện:** Build `docker/frontend.Dockerfile` (`.NET 10`, non-root `USER app`), deploy trên Azure VM sau Caddy HTTPS, kiểm tra toàn bộ luồng bằng Playwright.
6. **Output:** Deployed Web Frontend URL `https://ssi02-group05.eastasia.cloudapp.azure.com` kết nối Backend API trên Azure.
7. **Acceptance criteria:**
   - [x] Truy cập được bằng URL public `https://ssi02-group05.eastasia.cloudapp.azure.com` (HTTPS Let's Encrypt hợp lệ).
   - [x] Không có lỗi CORS, Mixed Content, HTTP `5xx` (`0`), console error (`0`) hay uncaught page error (`0`).
8. **Cách kiểm thử:** Mở `https://ssi02-group05.eastasia.cloudapp.azure.com` qua Playwright Desktop (`1440x900`) và Mobile (`390x844`, `scrollWidth=390`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE` *(Deployed & Verified trên Azure `2026-12-15` — `29/29` Playwright E2E PASS)*

---

## Overall Completion Checklist (TV3)

- [x] Phase 1 – Frontend Setup (`DONE` — `.NET 10` (`net10.0`) Release build `0 Warning, 0 Error`, Mobile `390x844` zero overflow verified)
- [x] Phase 2 – Authentication & Role-based UI (`DONE` — 4 roles + `401` session clear redirect verified)
- [x] Phase 3 – Catalogue, Copy & Reader Management (`DONE` — + Admin `UsersController`, `GetPagedAsync<T>`)
- [x] Phase 4 – Lending & Business Workflow Screens (`DONE` — `LoanStatusHistory`, Reservations, Penalties `/pay` + `PARTIALLY_PAID`)
- [x] Phase 5 – XML Import/Export UI (`DONE` — verified E2E trên Docker Compose & Azure)
- [x] Phase 6 – Dashboard, Charts, Filters & Reports (`DONE` — verified E2E + 11/11 SQL reconciliation + Azure live)
- [x] Phase 7 – API Integration & Frontend Deployment (`DONE` — Deployed tại `https://ssi02-group05.eastasia.cloudapp.azure.com`, `29/29` Playwright E2E PASS)
- [x] Deployed Frontend hoạt động đầy đủ >= 5 screens và kết nối Deployed Backend (`https://ssi02-group05.eastasia.cloudapp.azure.com`).
