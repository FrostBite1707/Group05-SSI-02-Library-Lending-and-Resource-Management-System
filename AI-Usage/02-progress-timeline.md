# 02 — Progress Timeline (Section VIII)

Mỗi mục sử dụng AI đáng kể được ghi theo **đúng 8 trường chuẩn Section VIII** để phục vụ theo dõi tiến trình và tổng hợp vào Final Report.

---

## `AI-001` — Khởi tạo hạ tầng Repository, Tài liệu, Kế hoạch & Docker/CI Foundation (`2026-12-03`, `TV2`)

- **Initial state:** Repository mới được khởi tạo với `.git`, chưa có bộ tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`), cấu hình Docker SQL Server, CI/CD hay khung `AI-Usage/`.
- **AI action:** Đề xuất cấu trúc repository, soạn thảo bộ tài liệu `docs/` và `plans/` cho 4 thành viên, tạo cấu hình môi trường (`.gitignore`, `.dockerignore`, `.env.example`, `README.md`, `CHANGELOG.md`, `AGENTS.md`), khung `AI-Usage/`, `docker-compose.yml` và workflow `.github/workflows/ci.yml`.
- **AI output:** Bộ tài liệu phân tích yêu cầu SSI-02, thiết kế kiến trúc ASP.NET Core Web API + SQL Server 2022, API contract, tích hợp XML/XSD, Reporting APIs, roadmap cho TV1–TV4, cấu hình Docker Compose và CI/CD foundation.
- **Human evaluation:** TV2 rà soát đối chiếu với đề bài SSI-02 và thực tế nhóm 4 sinh viên: phát hiện cần tránh kiến trúc phức tạp dư thừa (Microservices/CQRS/Redis), không được tạo project Backend/Frontend giả để làm xanh CI, và đảm bảo healthcheck/lệnh kiểm tra dùng đúng đường dẫn `/opt/mssql-tools18/bin/sqlcmd` cho image SQL Server 2022 CU16 cũng như không hardcode mật khẩu.
- **Decision:** `Modified` — Chấp nhận cấu trúc tài liệu và hạ tầng cốt lõi nhưng siết lại phạm vi đơn giản (single Web API project + single SPA), giữ `backend-build-test` ở trạng thái template chờ TV1, và chuẩn hóa biến môi trường qua `.env.example`.
- **Implementation:** Tạo đầy đủ `docs/*.md`, `plans/*.md`, `README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`, `AI-Usage/*.md`, `docker-compose.yml`, `docker/backend.Dockerfile.template`, `.github/workflows/ci.yml` và `cd-backend.yml.template`.
- **Verification:** `Passed (Phase G)` — Kiểm chứng thực tế thành công (`2026-12-03`): kiểm tra đầy đủ file & link hợp lệ (không có fake BE/FE projects, không lộ secrets), `yaml.safe_load` pass cả 3 file YAML, `.env` bị ignore bởi `.gitignore`, `docker compose config --quiet` exited `0`, container `ssi02-sqlserver` đạt `Healthy`, dữ liệu `SSI02_VerifyDb.dbo.SmokeTest` (`1  persist-ok`) giữ nguyên qua `docker compose down` + `up -d --wait`, và đã cleanup sạch (`docker compose down -v` + xóa `.env` tạm). Chi tiết tại `05-human-verification.md#AI-001`.
- **Reflection:** Việc tách rõ ranh giới sở hữu ngay từ Phase 1 giúp TV1–TV4 làm việc song song mà không xung đột file, đồng thời đặt sẵn cơ chế kiểm chứng thật thay vì CI giả tạo.

---

## `AI-002` — Chuyển đổi kiến trúc Frontend sang ASP.NET Core MVC & Triển khai Khung Tuần 1 (`2026-12-11`, `TV3`)

- **Initial state:** Thư mục `src/Frontend/` chưa có mã nguồn (chỉ có `README.md` khung); tài liệu `plans/TV3-FRONTEND.md` và `docs/` đang định hướng React + TypeScript + Vite (Node.js).
- **AI action:** Ban đầu AI khởi tạo template Vite `react-ts`; theo yêu cầu loại bỏ Node.js/React của TV3, AI chuyển đổi toàn bộ kế hoạch/tài liệu Frontend sang **ASP.NET Core MVC (.NET 8)** và triển khai từng bước khung nền tảng Tuần 1 (`TV3 Phase 1–2`).
- **AI output:** Project `src/Frontend/LibraryManagement.Web/` gồm tầng giao tiếp REST (`ApiClient`, `AuthHeaderHandler`, `UnauthorizedExceptionFilter` xử lý `401`), giao diện khung (`_Layout.cshtml`, `site.css` responsive `390px`), quản lý phiên (`AuthService`, `AuthSessionKeys`), xác thực (`AccountController` + `Login`/`Register`/`AccessDenied` Views) và phân quyền (`RequireRoleAttribute` cho 4 roles).
- **Human evaluation:** TV3 dừng tiến trình `create-vite`, từ chối đề xuất Node.js/React để đồng nhất công nghệ `.NET 8` với Backend, lựa chọn mô hình ASP.NET Core MVC gọi REST API qua `HttpClient` (`ApiSettings__BaseUrl`) và yêu cầu tách commit rõ ràng theo từng bước trên nhánh tính năng `feat/tv3-mvc-setup`.
- **Decision:** `Modified` — Từ chối stack React/Vite/Node.js đề xuất ban đầu, giữ nguyên hợp đồng `docs/api-contract.md` và triển khai Frontend trên ASP.NET Core MVC (.NET 8).
- **Implementation:** Cập nhật `plans/TV3-FRONTEND.md`, `src/Frontend/README.md`, `docs/architecture.md`, `docs/api-contract.md`, `docs/deployment.md`, `CHANGELOG.md`; cài đặt `.NET 8.0 SDK` (`8.0.133`) và hoàn thiện `src/Frontend/LibraryManagement.Web/` qua các commit `e2a978e`..`dd41ef9`.
- **Verification:** `Passed (Build)` — `dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore` đạt `0 Warning(s), 0 Error(s)`. `Pending (Runtime)` — Kiểm thử giao diện `390x844` và đăng nhập thực tế 4 demo accounts chờ tích hợp Backend.
- **Reflection:** Việc chốt lại công nghệ ngay đầu Tuần 1 giúp loại bỏ chi phí chuyển đổi về sau, giữ kiến trúc 2 tầng tách biệt qua REST API và tạo tiền đề thuận lợi cho việc mở rộng các màn hình nghiệp vụ ở Phase 3–6.

---

## `AI-003` — Triển khai Phase 3–6 (Catalogue, Lending, XML UI, Dashboard) & Chuẩn bị Deploy Phase 7 (`2026-12-14`, `TV3`)

- **Initial state:** Khung Tuần 1 (Phase 1–2) của `LibraryManagement.Web` đã hoàn tất, chưa có các màn hình nghiệp vụ, XML Import/Export UI, Dashboard/Reports và cấu hình Production.
- **AI action:** Triển khai tuần tự Phase 3 (`Books`, `CatalogMeta`, `Readers`), Phase 4 (`Loans`, `Reservations`, `Penalties`), mở rộng `ApiClient` (`PostMultipartAsync`, `GetBytesAsync`), Phase 5 (`XmlCatalogController`), Phase 6 (`DashboardController` + `Chart.js` + Modal Drill-down + Export) và rà soát Phase 7 (`appsettings.Production.json`, `ForwardedHeadersOptions`, `docs/deployment.md`).
- **AI output:** Đầy đủ Controllers, ViewModels và Razor Views responsive `390px` bám sát `docs/api-contract.md` và `docs/integration.md`, không dùng mock data và không lưu secrets.
- **Human evaluation:** TV3 kiểm tra phân quyền từng action (chặn `LibraryManager` ở `Import`/`Renew`/`Reserve`, chặn `Reader` ở `Waive`), kiểm tra `Availability Rate` điều hướng `/Books?availableOnly=true` thay vì gọi `dimension=all`, và xác nhận gói `dotnet publish -c Release`.
- **Decision:** `Accepted` — Toàn bộ màn hình và cấu hình tuân thủ hợp đồng API và quy tắc bảo mật của nhóm.
- **Implementation:** Cập nhật `src/Frontend/LibraryManagement.Web/`, `docs/deployment.md`, `plans/TV3-FRONTEND.md`, `CHANGELOG.md` và `AI-Usage/`.
- **Verification:** `Passed (Build & Publish)` — `dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release` thành công (`0 Warning(s), 0 Error(s)`). `Pending (Runtime)` — Kiểm thử E2E chờ Backend/TV2 APIs và Deployed URL.
- **Reflection:** Tách riêng `IApiClient` với `AuthHeaderHandler` và `UnauthorizedExceptionFilter` giúp tất cả màn hình Phase 3–6 tái sử dụng cơ chế JWT/`401` đồng nhất mà không lặp lại code xử lý lỗi.

---

## `AI-004` — Xây dựng Kịch bản Kiểm thử Thủ công Runtime cho Frontend (`2026-12-15`, `TV3`)

- **Initial state:** Toàn bộ mã nguồn Frontend Phase 1–6 và cấu hình Production Phase 7 Prep đã biên dịch & publish sạch, cần kịch bản kiểm thử thủ công theo trình tự để thực thi ngay khi kết nối Backend API.
- **AI action:** Tổng hợp và sắp xếp checklist kiểm thử thủ công 6 nhóm theo trình tự phụ thuộc thực tế (`401` → RBAC 4 roles → CRUD & Workflow → XML Import/Export → Dashboard/Drill-down/Export → Responsive `390x844`).
- **AI output:** Kịch bản kiểm thử kèm lệnh khởi chạy `fish` (`ApiSettings__BaseUrl`) và biểu thức kiểm tra `document.documentElement.scrollWidth <= window.innerWidth` trên Console.
- **Human evaluation:** TV3 rà soát đối chiếu với từng route/action thực tế đã cài đặt (`AccountController`, `XmlCatalogController`, `DashboardController`, `PenaltiesController`) và xác nhận đầy đủ các nhánh kiểm tra phân quyền & điều kiện biên.
- **Decision:** `Accepted` — Checklist bao phủ đủ toàn bộ acceptance criteria của `plans/TV3-FRONTEND.md`.
- **Implementation:** Sử dụng trực tiếp làm tài liệu chạy test thủ công khi Backend chạy cùng; cập nhật nhật ký vào `AI-Usage/`.
- **Verification:** `Pending` — Chờ Backend API chạy local hoặc Deployed URL để thực thi và ghi nhận kết quả Pass/Fail thực tế.
- **Reflection:** Chuẩn hóa sẵn kịch bản kiểm thử theo đúng thứ tự (`401` và RBAC trước nghiệp vụ) giúp phát hiện sớm lỗi phân quyền hoặc cấu hình session trước khi kiểm thử các luồng dữ liệu phức tạp.

---

## Template cho các lượt tiếp theo (`AI-XXX`)

```markdown
## `AI-XXX` — <Tiêu đề ngắn> (`YYYY-MM-DD`, `TVx`)

- **Initial state:** ...
- **AI action:** ...
- **AI output:** ...
- **Human evaluation:** ...
- **Decision:** `Accepted` | `Modified` | `Rejected`
- **Implementation:** ...
- **Verification:** ...
- **Reflection:** ...
```
