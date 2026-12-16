# EmberVault — Group 05 — SSI-02: Library Lending and Resource Management System

Dự án capstone **EmberVault** của **Nhóm 05** (4 thành viên) cho chủ đề **SSI-02: Library Lending and Resource Management System**. Hệ thống được thiết kế theo định hướng **đơn giản, rõ ràng, thực dụng (no overengineering)**, tập trung vào nghiệp vụ quản lý thư viện, tích hợp hệ thống (REST/JSON, XML/XSD), tổng hợp dữ liệu báo cáo (Data Aggregation & Reporting) và triển khai thực tế 2 tầng (Backend + Database và Web Frontend với giao diện **Warm Academic Library**).

---

## 1. Technology Stack

| Thành phần | Công nghệ sử dụng |
|---|---|
| **Backend API** | ASP.NET Core Web API (`.NET 10`, `net10.0`, `LibraryManagement.slnx`) |
| **Web Frontend** | ASP.NET Core MVC / Razor Pages (`.NET 10`, `net10.0`) |
| **ORM & Migrations** | Entity Framework Core `10.0` (Code-First Migrations) |
| **Database** | Microsoft SQL Server 2022 (`2022-CU16-ubuntu-22.04`) |
| **API & Integration** | RESTful API (JSON), Swagger / OpenAPI, XML & XSD Validation (`System.Xml.Schema`) |
| **Authentication & RBAC** | JWT Bearer Authentication + Role-Based Access Control (`Administrator`, `Librarian`, `Reader`, `LibraryManager`) |
| **Container & CI/CD** | Docker, Docker Compose, GitHub Actions |

---

## 2. Cấu trúc Repository

```text
Group05-SSI-02-Library-Lending-and-Resource-Management-System/
├── .github/                  # GitHub Actions CI + CD templates (Backend & Frontend)
├── AI-Usage/                 # Hồ sơ minh bạch sử dụng AI theo quy định môn học
├── docker/                   # Dockerfiles chính thức cho Backend (.NET 10) & Frontend (.NET 10, non-root USER app)
├── docs/                     # Tài liệu yêu cầu, kiến trúc, API contract, tích hợp, deployment & report/ (DOCX, PPTX, demo-script)
├── plans/                    # Master Roadmap & kế hoạch triển khai chi tiết cho TV1–TV4
├── samples/xml/              # Mẫu XML hợp lệ & không hợp lệ (TV2 Phase 4)
├── schemas/                  # XSD schema chuẩn kiểm tra XML (TV2 Phase 4)
├── scripts/                  # Script khởi chạy tự động 1 lệnh (`./scripts/up.sh`)
├── src/
│   ├── Backend/LibraryManagement/       # ASP.NET Core Web API .NET 10 (TV1 sở hữu, TV2 tích hợp XML/Reports/Glue)
│   └── Frontend/LibraryManagement.Web/  # ASP.NET Core MVC .NET 10 (TV3 sở hữu)
├── tests/
│   ├── LibraryManagement.Tests/         # 45 hermetic xUnit unit & integration tests (TV2 & TV4)
│   ├── api-collection/                  # Bộ REST Client (.http) & Postman v2.1 collection
│   └── evidence/                        # Test Plan, SQL reconciliation (11/11), Boundary revision, E2E report & 6 screenshots
├── .dockerignore             # Loại trừ file không cần thiết khi build Docker image (**/bin, **/obj, **/node_modules)
├── .editorconfig             # Chuẩn formatting thống nhất cho C#, Python, YAML, JSON, Markdown
├── .env.example              # Mẫu biến môi trường (tuyệt đối không commit .env)
├── .gitignore                # Quy tắc ignore cho .NET, Node/Vite, env secrets, IDE, test outputs
├── AGENTS.md                 # Quy tắc bắt buộc cho AI coding agents trong repository
├── CHANGELOG.md              # Nhật ký thay đổi theo ngày, thành viên và phase
├── docker-compose.yml        # Cấu hình 3 services (sqlserver, backend, frontend) + persistent volume + healthcheck
├── README.md                 # Tài liệu giới thiệu & hướng dẫn khởi chạy nhanh
└── ruff.toml                 # Cấu hình lint & format Python bằng Ruff
```

> **Lưu ý:** Thư mục làm việc cho từng phần đã có sẵn `README.md` hướng dẫn lệnh khởi tạo nhanh ([src/Backend/README.md](src/Backend/README.md), [src/Frontend/README.md](src/Frontend/README.md), [schemas/README.md](schemas/README.md), [samples/xml/README.md](samples/xml/README.md), [tests/README.md](tests/README.md)). Không tạo project code giả khi thành viên chưa bắt đầu.

---

## 3. Phân công trách nhiệm (4 thành viên)

| Thành viên | Vai trò | Thư mục làm việc | Phạm vi phụ trách chính |
|---|---|---|---|
| **TV1** | Backend & Database Lead | [src/Backend/](src/Backend/README.md) | Khởi tạo ASP.NET Core Web API, ERD, Entities, `LibraryDbContext`, EF Core Migrations, Auth/RBAC, CRUD APIs, Search/Filter/Sort/Pagination, Lending/Return/Renewal/Reservation, Overdue/Penalty/Payment, Status History, Seed Data |
| **TV2** | Integration, Data & DevOps | [schemas/](schemas/README.md), [samples/xml/](samples/xml/README.md), [src/Backend/](src/Backend/README.md) | Repo setup, Docker Compose & SQL Server, Environment config, CI/CD, XML/XSD schema & sample files, XML Import/Export APIs (transaction-safe), Data Aggregation & Reporting APIs, Export (CSV/JSON/XML), hỗ trợ FE–BE integration, Deploy Backend & DB |
| **TV3** | Frontend Lead | [src/Frontend/](src/Frontend/README.md) | Khởi tạo Web Frontend ASP.NET Core MVC, Auth UI, Role-based navigation, màn hình Catalogue/Reader/Lending/Penalty, Client-side validation, XML Import/Export UI, Dashboard (KPIs, Charts, Filters, Drill-down, Export UI), Deploy Frontend |
| **TV4** | QA, AI Docs & Report Lead | [tests/](tests/README.md), [AI-Usage/](AI-Usage/README.md) | Test Plan, API/Boundary/Business Rule/XML/Report/E2E testing, quản lý `AI-Usage/`, Final Report (20–30 trang), Presentation Slides, Demo Video (7–10 phút), Contribution table & rà soát deliverables |

---

## 4. Hướng dẫn khởi chạy tự động 1 lệnh (Docker Compose) & Kết nối ASP.NET Core

### Cách nhanh nhất (1 lệnh tự động)

```bash
./scripts/up.sh
```

Script sẽ tự động:
1. Tạo `.env` từ `.env.example` nếu chưa có.
2. Khởi chạy **SQL Server 2022** (`ssi02-sqlserver`) ở port `1433` và chờ `healthy`.
3. Tự động nhận diện nếu đã có `docker/backend.Dockerfile` + `src/Backend/**/*.csproj` và `docker/frontend.Dockerfile` + `src/Frontend/**/*.csproj` thì build & chạy luôn cả **Backend** (`http://localhost:8080`) và **Frontend** (`http://localhost:3000`, gọi Backend qua `http://backend:8080/api`).

### Trạng thái Full-Stack Docker Compose (`SQL Server + Backend + Frontend`)

- **3 services chạy mặc định (không dùng `profiles:`):** `sqlserver` (`1433`), `backend` (`8080`, `.NET 10` non-root `USER app`), và `frontend` (`3000`, `.NET 10` non-root `USER app`) đều được kích hoạt sẵn trong [docker-compose.yml](docker-compose.yml):
  ```bash
  cp .env.example .env   # Bắt buộc có JWT_SECRET (>= 32 ký tự) và MSSQL_SA_PASSWORD
  docker compose up -d --build --wait
  ```
- **Chạy riêng SQL Server cho local dev (`dotnet run`):**
  ```bash
  docker compose up -d --wait sqlserver
  ```
- **Các biến môi trường quan trọng trong Compose:**
  - `JWT_SECRET:?` (bắt buộc trong `.env`, fail-fast nếu thiếu hoặc `< 32` ký tự, truyền vào cả `Jwt__Secret` và `Jwt__SecretKey`).
  - `SEED_DEMO_DATA` (mặc định `true`, truyền vào `Seed__DemoData` để seed tài khoản demo và dữ liệu mẫu ngoài 7.300 sách CSV của TV1).

> [!NOTE]
> Với kiến trúc ASP.NET Core MVC, container `frontend` chạy tại `http://localhost:3000` (port `8080` trong container) và gọi Backend API qua mạng nội bộ Docker bằng biến môi trường `ApiSettings__BaseUrl=http://backend:8080/api`.

### Chạy thủ công từng bước (khi cần tùy chỉnh `.env`)

1. Tạo file `.env` từ mẫu (không commit lên Git):
   ```bash
   cp .env.example .env
   ```
   *(Lưu ý `MSSQL_SA_PASSWORD` phải tối thiểu 8 ký tự gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt.)*

2. Khởi động SQL Server 2022 và kiểm tra kết nối (image CU16 dùng đường dẫn `mssql-tools18`):
   ```bash
   docker compose config --quiet
   docker compose up -d --wait
   docker compose ps
   docker exec -it ssi02-sqlserver /opt/mssql-tools18/bin/sqlcmd \
     -S localhost -U sa -P "<MSSQL_SA_PASSWORD>" -C -Q "SELECT @@VERSION"
   ```

### Bước 3: Connection String cho ASP.NET Core

- **Khi chạy Backend trực tiếp trên máy host (`dotnet run`)** kết nối tới SQL Server trong Docker:

```text
Server=localhost,1433;Database=LibraryManagementDb;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=False;
```

- **Khi chạy Backend trong cùng Docker network với service `sqlserver`**:

```text
Server=sqlserver,1433;Database=LibraryManagementDb;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=False;
```

Chi tiết các lệnh quản trị DB, EF Core Migrations và cấu hình CI/CD xem thêm tại [docs/deployment.md](docs/deployment.md).

---

## 5. Tài khoản Demo (`SEED_DEMO_DATA=true`)

Khi khởi chạy với `SEED_DEMO_DATA=true` (mặc định trong `docker-compose.yml`), hệ thống tự động áp dụng 2 EF Core Migrations (`FirstMigration`, `AddLoanStatusHistory`) và seed `7.300` đầu sách CSV + `12` sách demo (`7.312` tổng), `24` bản sao, `11` phiếu mượn, `20` bản ghi `LoanStatusHistory`, `5` tiền phạt, `7` đặt trước cùng các tài khoản demo cho đủ 4 vai trò:

| Role | Username | Email | Mật khẩu Demo | Phạm vi chính |
|---|---|---|---|---|
| **Administrator** | `admin` | `admin@library.local` | `Admin@1234` | Toàn quyền hệ thống + Quản trị tài khoản (`/Users`, đổi role/status) |
| **Librarian** | `librarian` | `librarian@library.local` | `Librarian@1234` | Quản lý Sách/Bản sao, Độc giả, Mượn/Trả/Gia hạn, Thu phạt, XML Import/Export |
| **LibraryManager** | `manager` | `manager@library.local` | `Manager@1234` | Dashboard KPIs, Báo cáo, Drill-down, Export (CSV/JSON/XML), Miễn phạt (`Waive`) |
| **Reader** | `reader` *(cùng `reader2`–`reader4`)* | `reader@library.local` | `Reader@1234` | Tra cứu danh mục, đặt trước sách, xem/gia hạn phiếu mượn & tiền phạt của chính mình |

> **Lưu ý môi trường Azure Live:** Tài khoản `admin` mặc định đã được vô hiệu hóa (`401 ACCOUNT_DISABLED`) trên môi trường live và thay thế bằng tài khoản quản trị riêng `group05admin` (`group05admin@library.local`). Các tài khoản `librarian`, `manager`, `reader` vẫn hoạt động bình thường.
>
> **URL truy cập local (Docker Compose mặc định):**
> - Web Frontend (ASP.NET Core MVC): `http://localhost:3000`
> - Backend API & Swagger UI: `http://localhost:8080/swagger` (`/health`, `/api/health`)
> - SQL Server 2022: `localhost,1433`

---

## 6. Kiểm thử (Testing & Verification)

### Chạy bộ xUnit Tests (`45/45 PASSED`)

Nếu máy có sẵn `.NET 10 SDK`:
```bash
dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release --logger "console;verbosity=normal"
```

Hoặc chạy hoàn toàn trong Docker (không cần cài `.NET SDK` trên host):
```bash
docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release --logger "console;verbosity=normal"
```

### Build Backend & Frontend

```bash
# Backend (.NET 10)
docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet build src/Backend/LibraryManagement/LibraryManagement.csproj -c Release

# Frontend (.NET 10)
docker run --rm -v "$PWD":/src -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release
```

### API Collections & Bằng chứng Kiểm thử
- **REST Client / Postman:** [tests/api-collection/ssi02-library.http](tests/api-collection/ssi02-library.http) và [tests/api-collection/ssi02-library.postman_collection.json](tests/api-collection/ssi02-library.postman_collection.json).
- **Bằng chứng kiểm thử (`tests/evidence/`):** [test-plan.md](tests/evidence/test-plan.md), [unit-integration-test-results.md](tests/evidence/unit-integration-test-results.md) (`45/45` xUnit), [boundary-rule-revision.md](tests/evidence/boundary-rule-revision.md), [report-reconciliation.md](tests/evidence/report-reconciliation.md) (`11/11` SQL-vs-API MATCH), [e2e-verification-report.md](tests/evidence/e2e-verification-report.md) (Local Docker + Playwright), và [deployed-e2e-report.md](tests/evidence/deployed-e2e-report.md) (`37/37` Live Azure API/TLS + `29/29` Playwright E2E trên Azure kèm 6 screenshots tại `tests/evidence/screenshots/deployed/`).

---

## 7. Live Deployment (Azure) & Trạng thái

- **Live Deployed URLs (Azure + Caddy HTTPS + Docker Compose):**
  - **Web Frontend (ASP.NET Core MVC `.NET 10`):** `https://ssi02-group05.eastasia.cloudapp.azure.com`
  - **Backend API & Swagger UI (`.NET 10`):** `https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html` (`/api/*`)
  - **Health Check:** `https://ssi02-group05.eastasia.cloudapp.azure.com/health` (`200 OK` / `Healthy`)
- **Local / Self-Hosted Docker Compose (`READY & VERIFIED`):** Dùng `docker-compose.yml`, `docker/backend.Dockerfile` (`.NET 10`, non-root `USER app`), `docker/frontend.Dockerfile` (`.NET 10`, non-root `USER app`).
- **GitHub Actions CI/CD:** CI tại [`.github/workflows/ci.yml`](.github/workflows/ci.yml) và Azure CD workflow tại [`.github/workflows/cd-azure.yml`](.github/workflows/cd-azure.yml) (chạy build/test gate `.NET 10`, triển khai SSH + `docker compose up -d --build --wait` khi cấu hình GitHub Secrets `AZURE_SSH_HOST`, `AZURE_SSH_USER`, `AZURE_SSH_KEY`, và kiểm tra hậu deploy `/health`). Xem chi tiết tại [docs/deployment.md](docs/deployment.md).

---

## 8. Tài liệu kỹ thuật (`docs/`), Báo cáo (`docs/report/`) & Kế hoạch (`plans/`)

### Tài liệu kỹ thuật (`docs/`)
- [Yêu cầu hệ thống & Business Rules](docs/requirements.md)
- [Kiến trúc hệ thống, Use Case & ERD](docs/architecture.md)
- [API Contract & DTOs](docs/api-contract.md)
- [Tích hợp XML/XSD & Aggregation Reporting](docs/integration.md)
- [Môi trường, Docker & Deployment](docs/deployment.md)

### Báo cáo cuối kỳ, Slides & Kịch bản Demo (`docs/report/`)
- Final Report (DOCX — `EmberVault`, kèm ảnh thực tế giao diện mới): `docs/report/SSI02-Group05-Final-Report.docx`
- Presentation Slides (PPTX — `EmberVault`, theme Warm Academic Library, 11 slides): `docs/report/EmberVault-SSI02-Group05-Presentation.pptx`
- Presentation Slides (bản gốc): `docs/report/SSI02-Group05-Presentation.pptx`
- Demo Script (sẵn sàng ghi hình video 7–10 phút): `docs/report/demo-script.md`

### Lộ trình & Kế hoạch từng thành viên (`plans/`)
- [Master Roadmap & Milestones](plans/MASTER-ROADMAP.md)
- [Plan TV1 — Backend & Database](plans/TV1-BACKEND.md)
- [Plan TV2 — Integration, Data & DevOps](plans/TV2-INTEGRATION-DEVOPS.md)
- [Plan TV3 — Frontend](plans/TV3-FRONTEND.md)
- [Plan TV4 — QA, AI Docs & Final Report](plans/TV4-QA-DOCUMENTATION.md)

### Hồ sơ sử dụng AI (`AI-Usage/`)
- [Quy định & Tổng quan AI-Usage](AI-Usage/README.md)
