# Implementation Plan — TV3: Frontend Lead

- **Owner:** TV3 (Frontend Lead)
- **Objective:** Xây dựng Web Frontend (>= 5 business screens), giao diện đăng nhập & điều hướng theo vai trò (4 roles), client-side validation, tích hợp đầy đủ REST APIs của TV1 & TV2, màn hình XML Import/Export, Dashboard (KPIs, grouped table, 2 chart types, filters, drill-down, export) và deploy Frontend gọi được Deployed Backend.
- **Dependencies:** `docs/api-contract.md`; Backend Auth/CRUD của TV1; XML & Reporting APIs + Deployed Backend URL từ TV2.
- **Current status:** `IN PROGRESS`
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
2. **Điều kiện tiên quyết:** Đã cài .NET SDK (không dùng Node.js/npm/React); thống nhất dùng ASP.NET Core MVC/Razor Pages.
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
   - [ ] Ở viewport `390x844` không có thanh cuộn ngang ở cấp toàn trang (`scrollWidth <= innerWidth`).
8. **Cách kiểm thử:** Chạy `dotnet run` và `dotnet build`.
9. **Dependencies hoặc blockers:** Không phụ thuộc Node.js/npm.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Code & `dotnet build` `DONE`; chờ kiểm tra browser `390x844` khi chạy runtime)*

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
   - [ ] `Reader` không thấy menu quản lý hệ thống/XML import/Dashboard quản trị.
   - [ ] Khi API trả `401 Unauthorized` (ví dụ token hết hạn/sai), app tự động xóa session và chuyển về `/Account/Login`, không giữ giao diện đã đăng nhập.
   - [ ] Truy cập trái phép route chuyển về trang thông báo hoặc login.
8. **Cách kiểm thử:** Đăng nhập lần lượt bằng 4 demo accounts và kiểm tra menu/route.
9. **Dependencies hoặc blockers:** Phụ thuộc `POST /api/auth/login` của TV1.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Code & `dotnet build` `DONE`; chờ test đăng nhập thực tế với 4 demo accounts khi Backend chạy local)*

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
   - [ ] Client-side validation chặn input rỗng, sai năm xuất bản, sai định dạng ISBN hoặc vượt `maxLength` trước khi gọi API.
   - [ ] Có loading indicator khi tải danh mục/gửi form và hiển thị alert/banner lỗi khi API trả lỗi `503`/`500` (Controller không crash trang lỗi `500`, JS không phát sinh `unhandledrejection` trên console).
   - [ ] Hiển thị thông báo lỗi rõ ràng từ server khi trùng `ISBN` hoặc `CopyCode`.
8. **Cách kiểm thử:** Thao tác CRUD, tìm kiếm, phân trang và xem chi tiết trên trình duyệt.
9. **Dependencies hoặc blockers:** Phụ thuộc TV1 Phase 4.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Code & `dotnet build --configuration Release` `DONE`; chờ test CRUD thực tế với Backend)*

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
   - [ ] Xem được lịch sử chuyển trạng thái (`LoanStatusHistory`) của từng phiếu mượn.
   - [ ] Nút `Waive` chỉ hiển thị/thực thi được với `LibraryManager` hoặc `Administrator`.
8. **Cách kiểm thử:** Chạy toàn bộ vòng đời mượn -> gia hạn -> quá hạn -> trả -> thanh toán/miễn phạt trên UI.
9. **Dependencies hoặc blockers:** Phụ thuộc TV1 Phase 5–6.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Code & `dotnet build --configuration Release` `DONE`; chờ test vòng đời mượn/trả/phạt thực tế với Backend)*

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
   - [ ] Upload `catalog-valid.xml` báo thành công và thấy sách mới ở `Views/Books/Index.cshtml` (`Books`).
   - [ ] Upload `catalog-invalid-schema.xml` hiển thị bảng lỗi có giá trị thực ở cả 4 cột (`line`, `column`, `severity`, `message` — không bị hàng trắng/trống) và `catalog-invalid-business.xml` báo `409` không thay đổi dữ liệu.
   - [ ] File XML tải từ nút Export là UTF-8 hợp lệ mở/parse được sạch sẽ.
8. **Cách kiểm thử:** Upload cả 3 file XML mẫu của TV2 trực tiếp trên UI.
9. **Dependencies hoặc blockers:** Phụ thuộc TV2 Phase 4–5.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Code & `dotnet publish -c Release` `DONE`; chờ test upload 3 mẫu XML với TV2 Phase 5)*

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
   - [ ] Đổi filter ngày/thể loại cập nhật lại các chỉ số theo kỳ, bảng và 2 biểu đồ đúng theo quy ước trong `docs/integration.md` (KPIs snapshot dùng `activeInventoryCopies`); chọn `fromDate > toDate` bị chặn và báo lỗi ngay trên UI.
   - [ ] Click drill-down từng KPI/bảng/biểu đồ hiển thị đúng tập bản ghi gốc khớp số đếm; mọi nút filter/export có loading state và không phát sinh crash `500` hay `unhandledrejection` khi API lỗi.
   - [ ] Export tải được file báo cáo về máy.
8. **Cách kiểm thử:** Tạo 1 phiếu mượn mới ở `Views/Loans/Index.cshtml`, quay lại `Views/Dashboard/Index.cshtml` xác nhận KPI tăng; test filter và export.
9. **Dependencies hoặc blockers:** Phụ thuộc TV2 Phase 6.
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Code & `dotnet publish -c Release` `DONE`; chờ test số liệu thật & drill-down với TV2 Phase 6)*

---

## Phase 7 – API Integration & Frontend Deployment

1. **Mục tiêu:** Hoàn tất tích hợp với Deployed Backend của TV2 và deploy Web Frontend ASP.NET Core MVC lên hosting public (Render / Railway / Azure App Service / Docker).
2. **Điều kiện tiên quyết:** TV3 Phase 3–6 `DONE`; TV2 Phase 8 (Deployed Backend URL) `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P7-T1: Cấu hình biến môi trường production `ApiSettings__BaseUrl` trỏ tới Deployed Backend URL của TV2.
   - [ ] TV3-P7-T2: Deploy Frontend, gửi **Deployed Frontend URL** cho TV2 cập nhật `CORS_ALLOWED_ORIGINS` trên Backend (nếu có request từ browser/JS), và kiểm tra gọi API thành công.
   - [ ] TV3-P7-T3: Kiểm tra toàn bộ routing MVC/Razor (refresh trang con không bị `404`).
   - [x] TV3-P7-T4: Ghi nhận nhật ký sử dụng AI của TV3 vào `AI-Usage/` cho phần Frontend UI & tích hợp API; rà soát không để lộ secrets/API keys trong source hoặc bản build.
4. **Files cần tạo hoặc chỉnh sửa:** Cấu hình publish/Docker cho Frontend nếu cần, `docs/deployment.md` (cập nhật URL Frontend).
5. **Các bước thực hiện:** `dotnet publish -c Release`, deploy, test toàn bộ luồng trên URL public.
6. **Output:** Deployed Web Frontend URL gọi trực tiếp Deployed Backend API.
7. **Acceptance criteria:**
   - [ ] Truy cập được bằng URL public (không phải localhost).
   - [ ] Không có lỗi CORS hay lỗi `500` / console error nghiêm trọng.
8. **Cách kiểm thử:** Mở Deployed Frontend URL, kiểm tra toàn bộ luồng đăng nhập, CRUD, XML và Dashboard đều gọi tới Deployed Backend thành công.
9. **Dependencies hoặc blockers:** Phụ thuộc TV2 Phase 8.
10. **Trạng thái hoàn thành:** `TODO`

---

## Overall Completion Checklist (TV3)

- [ ] Phase 1 – Frontend Setup
- [ ] Phase 2 – Authentication & Role-based UI
- [ ] Phase 3 – Catalogue, Copy & Reader Management
- [ ] Phase 4 – Lending & Business Workflow Screens
- [ ] Phase 5 – XML Import/Export UI
- [ ] Phase 6 – Dashboard, Charts, Filters & Reports
- [ ] Phase 7 – API Integration & Frontend Deployment
- [ ] Deployed Frontend hoạt động đầy đủ >= 5 screens và kết nối Deployed Backend.
