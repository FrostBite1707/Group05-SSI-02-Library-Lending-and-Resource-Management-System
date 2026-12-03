# Group 05 — SSI-02: Library Lending and Resource Management System

Dự án capstone của **Nhóm 05** (4 thành viên) cho chủ đề **SSI-02: Library Lending and Resource Management System**. Hệ thống được thiết kế theo định hướng **đơn giản, rõ ràng, thực dụng (no overengineering)**, tập trung vào nghiệp vụ quản lý thư viện, tích hợp hệ thống (REST/JSON, XML/XSD), tổng hợp dữ liệu báo cáo (Data Aggregation & Reporting) và triển khai thực tế 2 tầng (Backend + Database và Web Frontend).

---

## 1. Technology Stack

| Thành phần | Công nghệ sử dụng |
|---|---|
| **Backend API** | ASP.NET Core Web API (.NET 8 LTS đề xuất) |
| **ORM & Migrations** | Entity Framework Core (Code-First Migrations) |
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
├── docker/                   # Dockerfile template cho Backend API
├── docs/                     # Tài liệu yêu cầu, kiến trúc, API contract, tích hợp, deployment
├── plans/                    # Master Roadmap & kế hoạch triển khai chi tiết cho TV1–TV4
├── samples/xml/              # Mẫu XML hợp lệ & không hợp lệ (TV2 Phase 4)
├── schemas/                  # XSD schema chuẩn kiểm tra XML (TV2 Phase 4)
├── src/
│   ├── Backend/              # Workspace ASP.NET Core Web API (TV1 sở hữu, TV2 tích hợp XML/Reports)
│   └── Frontend/             # Workspace Web Frontend SPA (TV3 sở hữu)
├── tests/                    # Unit/Integration tests, API collection & QA evidence (TV4, TV1, TV2)
├── .dockerignore             # Loại trừ file không cần thiết khi build Docker image
├── .editorconfig             # Chuẩn formatting thống nhất cho C#, Python, YAML, JSON, Markdown
├── .env.example              # Mẫu biến môi trường (tuyệt đối không commit .env)
├── .gitignore                # Quy tắc ignore cho .NET, Node/Vite, env secrets, IDE, test outputs
├── AGENTS.md                 # Quy tắc bắt buộc cho AI coding agents trong repository
├── CHANGELOG.md              # Nhật ký thay đổi theo ngày, thành viên và phase
├── docker-compose.yml        # Cấu hình SQL Server 2022 + persistent volume + healthcheck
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
| **TV3** | Frontend Lead | [src/Frontend/](src/Frontend/README.md) | Khởi tạo Web Frontend SPA, Auth UI, Role-based navigation, màn hình Catalogue/Reader/Lending/Penalty, Client-side validation, XML Import/Export UI, Dashboard (KPIs, Charts, Filters, Drill-down, Export UI), Deploy Frontend |
| **TV4** | QA, AI Docs & Report Lead | [tests/](tests/README.md), [AI-Usage/](AI-Usage/README.md) | Test Plan, API/Boundary/Business Rule/XML/Report/E2E testing, quản lý `AI-Usage/`, Final Report (20–30 trang), Presentation Slides, Demo Video (7–10 phút), Contribution table & rà soát deliverables |

---

## 4. Hướng dẫn khởi chạy nhanh SQL Server (Docker Compose) & Kết nối ASP.NET Core

### Bước 1: Tạo file `.env` từ mẫu

```bash
cp .env.example .env
```

Mở `.env` và chỉnh sửa `MSSQL_SA_PASSWORD` cùng `JWT_SECRET` nếu cần (lưu ý `MSSQL_SA_PASSWORD` phải đáp ứng chính sách độ phức tạp của SQL Server: tối thiểu 8 ký tự gồm chữ hoa, chữ thường, chữ số và ký tự đặc biệt). **Tuyệt đối không commit file `.env` lên Git.**

### Bước 2: Khởi động SQL Server 2022 qua Docker Compose

```bash
# Kiểm tra cấu hình compose hợp lệ
docker compose config --quiet

# Khởi động container SQL Server và chờ trạng thái healthy
docker compose up -d --wait

# Kiểm tra trạng thái container
docker compose ps
```

Kiểm tra kết nối trực tiếp bên trong container bằng `sqlcmd` (image CU16 dùng đường dẫn `mssql-tools18`):

```bash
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

## 5. Tài liệu kỹ thuật (`docs/`) & Kế hoạch (`plans/`)

### Tài liệu kỹ thuật (`docs/`)
- [Yêu cầu hệ thống & Business Rules](docs/requirements.md)
- [Kiến trúc hệ thống, Use Case & ERD](docs/architecture.md)
- [API Contract & DTOs](docs/api-contract.md)
- [Tích hợp XML/XSD & Aggregation Reporting](docs/integration.md)
- [Môi trường, Docker & Deployment](docs/deployment.md)

### Lộ trình & Kế hoạch từng thành viên (`plans/`)
- [Master Roadmap & Milestones](plans/MASTER-ROADMAP.md)
- [Plan TV1 — Backend & Database](plans/TV1-BACKEND.md)
- [Plan TV2 — Integration, Data & DevOps](plans/TV2-INTEGRATION-DEVOPS.md)
- [Plan TV3 — Frontend](plans/TV3-FRONTEND.md)
- [Plan TV4 — QA, AI Docs & Final Report](plans/TV4-QA-DOCUMENTATION.md)

### Hồ sơ sử dụng AI (`AI-Usage/`)
- [Quy định & Tổng quan AI-Usage](AI-Usage/README.md)
