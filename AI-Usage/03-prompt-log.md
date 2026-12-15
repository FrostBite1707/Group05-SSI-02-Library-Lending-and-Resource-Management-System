# 03 — Complete Prompt Log

Lưu trữ **complete prompt log** (nguyên văn các prompt đã sử dụng với AI theo Mục III tài liệu môn học). **Tuyệt đối không ghi mật khẩu thật, token, API key hoặc dữ liệu nhạy cảm (thay bằng `<REDACTED>` nếu có).**

---

## `AI-001`
- **Ngày & Thành viên:** `2026-12-03` — `TV2`
- **Phase:** `TV2 Phase 1, 2, 3` (Repo & Dev Environment, Docker & SQL Server, CI/CD Foundation)
- **Complete Prompt:**
  > Đóng vai TV2 – Integration, Data & DevOps cho bài tập lớn nhóm 4 sinh viên môn Software Systems Integration (đề tài SSI-02: Library Lending and Resource Management System). Dựa trên tài liệu `Software Systems Integration Final Test Requirements.docx`, hãy: (1) Thiết kế bộ tài liệu kỹ thuật trong `docs/` (`requirements.md`, `architecture.md`, `api-contract.md`, `integration.md`, `deployment.md`); (2) Tạo `plans/MASTER-ROADMAP.md` và 4 file Plan chi tiết cho TV1–TV4 (mỗi Phase đủ 10 mục chuẩn); (3) Khởi tạo cấu trúc repo (`README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`, `AI-Usage/`); (4) Triển khai Docker Compose chạy SQL Server 2022 có persistent volume, health check, không hardcode mật khẩu và kiểm thử thực tế; (5) Thiết lập GitHub Actions CI cho hạ tầng và chuẩn bị CD template. Giữ kiến trúc đơn giản (ASP.NET Core Web API + EF Core + SQL Server + Web SPA, không Microservices/Redis/Kafka/CQRS), không tạo code BE/FE giả, không tự ý commit/push.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-001`, `04-output-evaluation.md#AI-001`, `05-human-verification.md#AI-001`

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
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-003`, `04-output-evaluation.md#AI-003`, `05-human-verification.md#AI-003`

---

## `AI-004`
- **Ngày & Thành viên:** `2026-12-15` — `TV3`
- **Phase:** `TV3 Runtime QA Prep` (Chuẩn bị kiểm thử tích hợp Frontend `LibraryManagement.Web`)
- **Complete Prompt:**
  > Tạo một kịch bản kiểm thử thủ công ngắn gọn dạng checklist theo đúng trình tự thực thi để test runtime toàn bộ Frontend (`LibraryManagement.Web`) khi nối với Backend API: (1) Kiểm tra `401 Unauthorized` (token hết hạn/sai tự xóa session và redirect `/Account/Login`); (2) Kiểm tra RBAC & 4 Demo Accounts (`Administrator`, `Librarian`, `Reader`, `LibraryManager`) — menu hiển thị và trang `403`; (3) Kiểm tra CRUD & Workflow cốt lõi (`Books`, `Copies`, `Readers`, `Loans` → `Renew` → `Return` → `Penalties` `Pay`/`Waive`, hiển thị lỗi `400`/`409`); (4) Kiểm tra Phase 5 XML Import (`catalog-valid.xml`, `catalog-invalid-schema.xml` đủ 4 cột lỗi, `catalog-invalid-business.xml` báo `409`) và XML Export UTF-8; (5) Kiểm tra Phase 6 Dashboard (filter ngày/thể loại, chặn `fromDate > toDate`, khớp số dòng Drill-down từng KPI/chart, `Availability Rate` sang `/Books?availableOnly=true`, Export đủ `CSV`/`JSON`/`XML`); (6) Kiểm tra Responsive `390x844` (`scrollWidth <= innerWidth`) trên tất cả các trang.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-004`, `04-output-evaluation.md#AI-004`, `05-human-verification.md#AI-004`

---

## Template cho các lượt tiếp theo (`AI-XXX`)

```markdown
## `AI-XXX`
- **Ngày & Thành viên:** `YYYY-MM-DD` — `TVx`
- **Phase:** `TVx Phase y`
- **Complete Prompt:**
  > <Dán nguyên văn prompt đã gửi cho AI — đã che secrets nếu có>
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-XXX`, `04-output-evaluation.md#AI-XXX`
```
