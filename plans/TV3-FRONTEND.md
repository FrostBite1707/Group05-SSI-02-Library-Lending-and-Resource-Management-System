# Implementation Plan — TV3: Frontend Lead

- **Owner:** TV3 (Frontend Lead)
- **Objective:** Xây dựng Web Frontend (>= 5 business screens), giao diện đăng nhập & điều hướng theo vai trò (4 roles), client-side validation, tích hợp đầy đủ REST APIs của TV1 & TV2, màn hình XML Import/Export, Dashboard (KPIs, grouped table, 2 chart types, filters, drill-down, export) và deploy Frontend gọi được Deployed Backend.
- **Dependencies:** `docs/api-contract.md`; Backend Auth/CRUD của TV1; XML & Reporting APIs + Deployed Backend URL từ TV2.
- **Current status:** `TODO`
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

1. **Mục tiêu:** Khởi tạo Web Frontend (đề xuất React + TypeScript + Vite), cấu hình routing, HTTP client (Axios/Fetch wrapper đọc `VITE_API_BASE_URL`) và layout khung.
2. **Điều kiện tiên quyết:** Đã cài Node.js 20 LTS; thống nhất framework Frontend.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P1-T1: Khởi tạo project tại `src/Frontend/` bằng Vite (`react-ts`).
   - [ ] TV3-P1-T2: Cấu hình `.env.example` cho Frontend (`VITE_API_BASE_URL`), API client tự gắn JWT Bearer token, parse thống nhất error envelope `camelCase` (`{ status, title, detail, errors }`) và **xử lý tập trung `401 Unauthorized`** (tự xóa token/user session và điều hướng về `/login` kèm thông báo).
   - [ ] TV3-P1-T3: Tạo layout chung **responsive tới viewport mobile `390px`** (Sidebar/Navbar thu gọn được trên mobile, bảng bọc `overflow-x: auto`, chart co giãn theo container, Header hiển thị user & role, Toast/Banner thông báo lỗi API).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/package.json`, `src/Frontend/.env.example`, `src/Frontend/src/api/client.ts`, `src/Frontend/src/App.tsx`.
5. **Các bước thực hiện:** Chạy `npm create vite@latest`, cài router và thư viện chart (ví dụ `recharts` hoặc `chart.js`), tạo API client chuẩn.
6. **Output:** Khung Frontend chạy được trên dev server và build không lỗi.
7. **Acceptance criteria:**
   - [ ] `npm run build` thành công.
   - [ ] Đọc đúng biến môi trường `VITE_API_BASE_URL`.
   - [ ] Ở viewport `390x844` không có thanh cuộn ngang ở cấp toàn trang (`scrollWidth <= innerWidth`).
8. **Cách kiểm thử:** Chạy `npm run dev` và `npm run build`.
9. **Dependencies hoặc blockers:** Chờ nhóm/TV3 xác nhận framework nếu khác React + Vite.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 2 – Authentication & Role-based UI

1. **Mục tiêu:** Xây dựng màn hình Login/Register, lưu trạng thái phiên đăng nhập và phân quyền điều hướng (Role-based navigation & Protected Routes) cho 4 roles.
2. **Điều kiện tiên quyết:** TV3 Phase 1 `DONE`; TV1 Phase 3 (`/api/auth/*`) sẵn sàng để test thật.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P2-T1: Tạo trang Login & Register kèm client-side validation.
   - [ ] TV3-P2-T2: Tạo AuthContext lưu JWT token, thông tin user/role, logout, và đồng bộ với interceptor/handler `401` (xóa session ngay khi token hết hạn hoặc không hợp lệ).
   - [ ] TV3-P2-T3: Ẩn/hiện menu và chặn route theo vai trò (`Administrator`, `Librarian`, `Reader`, `LibraryManager`).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/src/pages/LoginPage.tsx`, `src/Frontend/src/context/AuthContext.tsx`, `src/Frontend/src/components/ProtectedRoute.tsx`.
5. **Các bước thực hiện:** Thiết kế form login, xử lý `401`/`403` từ API, cấu hình route guard.
6. **Output:** Đăng nhập và phân quyền giao diện hoạt động cho cả 4 roles.
7. **Acceptance criteria:**
   - [ ] `Reader` không thấy menu quản lý hệ thống/XML import/Dashboard quản trị.
   - [ ] Khi API trả `401 Unauthorized` (ví dụ token giả/sai trong `localStorage`), UI tự động xóa session và chuyển về `/login`, không giữ giao diện đã đăng nhập.
   - [ ] Truy cập trái phép route chuyển về trang thông báo hoặc login.
8. **Cách kiểm thử:** Đăng nhập lần lượt bằng 4 demo accounts và kiểm tra menu/route.
9. **Dependencies hoặc blockers:** Phụ thuộc `POST /api/auth/login` của TV1.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 3 – Catalogue, Copy & Reader Management

1. **Mục tiêu:** Xây dựng màn hình quản lý danh mục sách (`Book`, `Author`, `Publisher`, `Category`, `Copy`) và quản lý độc giả/thẻ thành viên (`Reader`, `Membership`).
2. **Điều kiện tiên quyết:** TV3 Phase 2 `DONE`; TV1 Phase 4 sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P3-T1: Màn hình Danh mục sách (search, lọc thể loại/NXB/còn sách, sort, pagination, **Detail view** xem chi tiết tác giả và danh sách bản sao), có **trạng thái loading** (khóa nút tìm kiếm khi đang fetch) và bọc `try/catch` cho toàn bộ async handlers để hiển thị lỗi rõ ràng (không `unhandledrejection`).
   - [ ] TV3-P3-T2: Form Thêm/Sửa (`POST`/`PUT`) sách, Quản lý danh mục tham chiếu (`Authors`, `Publishers`, `Categories`) & Quản lý bản sao (`CopyCode`, `Status`) có client-side validation (`maxLength`, định dạng ISBN) dành cho `Administrator`/`Librarian`.
   - [ ] TV3-P3-T3: Màn hình Quản lý Độc giả (Thêm/Sửa/Ngừng hoạt động `POST`/`PUT`/`DELETE`, **Detail view** xem chi tiết thẻ thành viên và lịch sử mượn/phạt) & Cấp/Gia hạn thẻ `Membership`, áp dụng `maxLength` khớp Backend (`FullName <= 150`, `Email <= 120`, ...).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/src/pages/BooksPage.tsx`, `src/Frontend/src/pages/BookDetailPage.tsx`, `src/Frontend/src/pages/ReadersPage.tsx`.
5. **Các bước thực hiện:** Xây dựng bảng phân trang, bộ lọc, modal/form tạo sửa và trang chi tiết.
6. **Output:** 2+ màn hình nghiệp vụ đầy đủ CRUD, search, filter, sort, pagination và detail view.
7. **Acceptance criteria:**
   - [ ] Client-side validation chặn input rỗng, sai năm xuất bản, sai định dạng ISBN hoặc vượt `maxLength` trước khi gọi API.
   - [ ] Có loading indicator khi tải danh mục và hiển thị banner/toast lỗi khi API trả lỗi `503`/`500` (không phát sinh `unhandledrejection` trên console).
   - [ ] Hiển thị thông báo lỗi rõ ràng từ server khi trùng `ISBN` hoặc `CopyCode`.
8. **Cách kiểm thử:** Thao tác CRUD, tìm kiếm, phân trang và xem chi tiết trên trình duyệt.
9. **Dependencies hoặc blockers:** Phụ thuộc TV1 Phase 4.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 4 – Lending & Business Workflow Screens

1. **Mục tiêu:** Xây dựng các màn hình Mượn – Trả – Gia hạn – Đặt trước (kèm xem `LoanStatusHistory`) và màn hình Phạt – Thanh toán – Miễn phạt.
2. **Điều kiện tiên quyết:** TV3 Phase 3 `DONE`; TV1 Phase 5–6 sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P4-T1: Màn hình Quản lý Mượn/Trả/Gia hạn (`LoansPage`): tạo phiếu mượn, trả sách, gia hạn, lọc trạng thái (`Active`, `Renewed`, `Overdue`, `Returned`), xem timeline `LoanStatusHistory`.
   - [ ] TV3-P4-T2: Màn hình Đặt trước (`ReservationsPage`): đặt trước sách khi hết bản sao sẵn sàng, xem vị trí hàng đợi, hủy đặt trước.
   - [ ] TV3-P4-T3: Màn hình Tiền phạt (`PenaltiesPage`): xem danh sách phạt, ghi nhận thanh toán (`Librarian`/`Administrator`), miễn phạt kèm lý do (`LibraryManager`/`Administrator`).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/src/pages/LoansPage.tsx`, `src/Frontend/src/pages/ReservationsPage.tsx`, `src/Frontend/src/pages/PenaltiesPage.tsx`.
5. **Các bước thực hiện:** Nối API Lending/Return/Renew/Reservation/Penalty theo đúng payload trong `docs/api-contract.md`, khóa nút và hiển thị loading state khi đang gửi request, bọc `try/catch` mọi handler và parse thống nhất JSON error envelope `{ status, title, detail, errors }` khi vi phạm business rule.
6. **Output:** Đầy đủ giao diện nghiệp vụ lưu thông & xử lý phạt.
7. **Acceptance criteria:**
   - [ ] Xem được lịch sử chuyển trạng thái (`LoanStatusHistory`) của từng phiếu mượn.
   - [ ] Nút `Waive` chỉ hiển thị/thực thi được với `LibraryManager` hoặc `Administrator`.
8. **Cách kiểm thử:** Chạy toàn bộ vòng đời mượn -> gia hạn -> quá hạn -> trả -> thanh toán/miễn phạt trên UI.
9. **Dependencies hoặc blockers:** Phụ thuộc TV1 Phase 5–6.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 5 – XML Import/Export UI

1. **Mục tiêu:** Xây dựng màn hình Upload/Import XML (hiển thị lỗi XSD chi tiết nếu sai) và nút Export danh mục XML.
2. **Điều kiện tiên quyết:** TV3 Phase 2 `DONE`; TV2 Phase 5 (`/api/xml/catalog/*`) sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P5-T1: Tạo trang `XmlCatalogPage`: chọn file `.xml` (client check đúng đuôi/dung lượng), gửi `POST /api/xml/catalog/import`.
   - [ ] TV3-P5-T2: Hiển thị kết quả thành công (số sách/bản sao đã import) hoặc bảng danh sách lỗi XSD đầy đủ giá trị thực (`line`, `column`, `severity`, `message` theo `camelCase` JSON từ Backend).
   - [ ] TV3-P5-T3: Nút tải xuống XML từ `GET /api/xml/catalog/export` (có `try/catch` + trạng thái loading).
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/src/pages/XmlCatalogPage.tsx`.
5. **Các bước thực hiện:** Tạo form upload `FormData` (field `file`), parse lỗi `400`/`409` từ `{ status, title, detail, errors }` (`camelCase`), tạo link download blob XML.
6. **Output:** Giao diện XML Import/Export trực quan phục vụ demo E2E.
7. **Acceptance criteria:**
   - [ ] Upload `catalog-valid.xml` báo thành công và thấy sách mới ở `BooksPage`.
   - [ ] Upload `catalog-invalid-schema.xml` hiển thị bảng lỗi có giá trị thực ở cả 4 cột (`line`, `column`, `severity`, `message` — không bị hàng trắng/trống) và `catalog-invalid-business.xml` báo `409` không thay đổi dữ liệu.
   - [ ] File XML tải từ nút Export là UTF-8 hợp lệ mở/parse được sạch sẽ.
8. **Cách kiểm thử:** Upload cả 3 file XML mẫu của TV2 trực tiếp trên UI.
9. **Dependencies hoặc blockers:** Phụ thuộc TV2 Phase 4–5.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 6 – Dashboard, Charts, Filters & Reports

1. **Mục tiêu:** Xây dựng trang Dashboard & Reports đáp ứng đầy đủ yêu cầu: >= 3 KPIs, 1 grouped summary table, 2 loại biểu đồ, Date filter, Business-dimension filter, Drill-down và Export báo cáo.
2. **Điều kiện tiên quyết:** TV3 Phase 2 `DONE`; TV2 Phase 6 (`/api/reports/*`) sẵn sàng.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P6-T1: Hiển thị 4 KPI cards (`Active Loans`, `Overdue Loans`, `Availability Rate`, `Avg Loan Duration`).
   - [ ] TV3-P6-T2: Hiển thị 2 loại biểu đồ khác nhau (ví dụ Bar/Line chart `Monthly Lending Volume` và Horizontal Bar/Doughnut chart `Popular Titles` hoặc `Availability by Category`).
   - [ ] TV3-P6-T3: Hiển thị Grouped Summary Table theo `Category` và danh sách `Inactive Items`.
   - [ ] TV3-P6-T4: Tích hợp Date filter mặc định 6 tháng gần nhất (`fromDate`, `toDate`, **chặn ngay trên UI nếu `fromDate > toDate`**) + Business-dimension filter (`categoryId`), tính năng Drill-down khớp chính xác từng nguồn click (`Active Loans` -> `dimension=active`, `Overdue Loans` -> `dimension=overdue`, `Avg Loan Duration` -> `dimension=returned`, dòng `Category` -> `dimension=category`, cột tháng -> `dimension=month`; **KPI `Availability Rate` mở phân rã tồn kho bản sao hoặc điều hướng Catalogue lọc còn sẵn — không gọi `dimension=all`**), và nút Export (`CSV`, `JSON`, `XML`) bọc `try/catch` + loading state.
4. **Files cần tạo hoặc chỉnh sửa:** `src/Frontend/src/pages/DashboardPage.tsx`, `src/Frontend/src/components/DrillDownModal.tsx`.
5. **Các bước thực hiện:** Gọi `/api/reports/dashboard`, `/popular-titles`, `/inactive-items`, `/drill-down`, `/export` bằng dữ liệu thật từ Backend (tuyệt đối không dùng fake/mock data ở bản hoàn chỉnh).
6. **Output:** Dashboard thống kê hoàn chỉnh cho `LibraryManager`, `Librarian`, `Administrator`.
7. **Acceptance criteria:**
   - [ ] Đổi filter ngày/thể loại cập nhật lại các chỉ số theo kỳ, bảng và 2 biểu đồ đúng theo quy ước trong `docs/integration.md` (KPIs snapshot dùng `activeInventoryCopies`); chọn `fromDate > toDate` bị chặn và báo lỗi ngay trên UI.
   - [ ] Click drill-down từng KPI/bảng/biểu đồ hiển thị đúng tập bản ghi gốc khớp số đếm; mọi nút filter/export có loading state và không phát sinh `unhandledrejection` khi API lỗi.
   - [ ] Export tải được file báo cáo về máy.
8. **Cách kiểm thử:** Tạo 1 phiếu mượn mới ở `LoansPage`, quay lại `DashboardPage` xác nhận KPI tăng; test filter và export.
9. **Dependencies hoặc blockers:** Phụ thuộc TV2 Phase 6.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 7 – API Integration & Frontend Deployment

1. **Mục tiêu:** Hoàn tất tích hợp với Deployed Backend của TV2 và deploy Web Frontend lên hosting public (Cloudflare Pages / Vercel / GitHub Pages).
2. **Điều kiện tiên quyết:** TV3 Phase 3–6 `DONE`; TV2 Phase 8 (Deployed Backend URL) `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV3-P7-T1: Cấu hình biến môi trường production `VITE_API_BASE_URL` trỏ tới Deployed Backend URL của TV2.
   - [ ] TV3-P7-T2: Deploy Frontend, gửi **Deployed Frontend URL** cho TV2 cập nhật `CORS_ALLOWED_ORIGINS` trên Backend, và kiểm tra gọi API thành công không lỗi CORS.
   - [ ] TV3-P7-T3: Kiểm tra SPA fallback routing (refresh trang con không bị `404`).
   - [ ] TV3-P7-T4: Ghi nhận nhật ký sử dụng AI của TV3 vào `AI-Usage/` cho phần Frontend UI & tích hợp API; rà soát không để lộ secrets/API keys trong source hoặc bản build.
4. **Files cần tạo hoặc chỉnh sửa:** Cấu hình deploy Frontend (`vercel.json` hoặc `_redirects` nếu cần), `docs/deployment.md` (cập nhật URL Frontend).
5. **Các bước thực hiện:** Build production, deploy, test toàn bộ luồng trên URL public.
6. **Output:** Deployed Web Frontend URL gọi trực tiếp Deployed Backend API.
7. **Acceptance criteria:**
   - [ ] Truy cập được bằng URL public (không phải localhost).
   - [ ] Không có lỗi CORS hay console error nghiêm trọng.
8. **Cách kiểm thử:** Mở DevTools tab Network trên Deployed Frontend URL, kiểm tra các API request đều gọi tới Deployed Backend và trả `200`/`201`.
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
