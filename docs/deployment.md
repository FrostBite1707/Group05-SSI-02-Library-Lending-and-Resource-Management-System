# Hướng dẫn Môi trường, Docker & Deployment — SSI-02

> **Phụ trách chính:** TV2 (Integration, Data & DevOps)  
> **Phối hợp:** TV1 (Backend Migrations & Seed Data), TV3 (Frontend Deployment)

---

## 1. Môi trường phát triển Local (Prerequisites)

Cài đặt các công cụ tối thiểu sau trên máy phát triển:
- **Git** (`>= 2.40`)
- **Docker** & **Docker Compose** (v2+)
- **.NET SDK** (`.NET 10` SDK cho cả Backend Web API, xUnit tests & Web Frontend ASP.NET Core MVC; không yêu cầu Node.js)

---

## 2. Cấu hình Docker Compose & SQL Server

File [docker-compose.yml](../docker-compose.yml) cấu hình sẵn cả 3 services chạy mặc định (không dùng `profiles:`):
- **`sqlserver`**: `mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04` (`ssi02-sqlserver`), persistent volume `sqlserver_data:/var/opt/mssql`, port `${SQLSERVER_PORT:-1433}:1433`, healthcheck bằng `/opt/mssql-tools18/bin/sqlcmd`.
- **`backend`**: Build từ `docker/backend.Dockerfile` (`.NET 10` SDK/Runtime, chạy dưới non-root `USER app`, cài `curl`, copy `Schemas/library-catalog.xsd` & `google_books_dataset.csv`), chờ `sqlserver` healthy, chạy ở port `${BACKEND_PORT:-8080}:8080`, healthcheck `/health` (cũng có `/api/health`).
- **`frontend`**: Build từ `docker/frontend.Dockerfile` (`.NET 10` SDK/Runtime, chạy dưới non-root `USER app`, cài `curl`), chờ `backend` healthy, chạy ở port `${FRONTEND_PORT:-3000}:8080` và gọi Backend qua `ApiSettings__BaseUrl=${DOCKER_API_BASE_URL:-http://backend:8080/api}`.

### Khởi chạy toàn bộ hoặc riêng SQL Server
1. Tạo `.env` từ `.env.example` (bắt buộc cung cấp `MSSQL_SA_PASSWORD` và `JWT_SECRET` >= 32 ký tự — `docker-compose.yml` dùng `${JWT_SECRET:?Set JWT_SECRET in .env}` để fail-fast nếu thiếu và truyền cho cả `Jwt__Secret` lẫn `Jwt__SecretKey`).
2. Khởi chạy toàn bộ 3 services bằng một lệnh:
   ```bash
   docker compose up -d --build --wait
   # hoặc qua script tự động:
   ./scripts/up.sh
   ```
3. Khởi chạy riêng SQL Server khi phát triển local với `dotnet run`:
   ```bash
   docker compose up -d --wait sqlserver
   ```

---

## 3. Environment Variables & Bảo mật

Sao chép file mẫu thành `.env` (file `.env` đã nằm trong `.gitignore`, **tuyệt đối không commit lên Git**):

```bash
cp .env.example .env
```

Các biến chính trong `.env.example`:

| Biến môi trường | Ý nghĩa | Ghi chú |
|---|---|---|
| `MSSQL_PID` | Edition SQL Server (`Developer`) | Mặc định `Developer` cho local |
| `MSSQL_SA_PASSWORD` | Mật khẩu tài khoản `sa` | Phải đủ độ phức tạp (>=8 ký tự, hoa, thường, số, ký tự đặc biệt) |
| `SQLSERVER_PORT` | Port SQL Server trên host | Mặc định `1433` |
| `SQLSERVER_DB` | Tên Database của dự án | `LibraryManagementDb` |
| `ASPNETCORE_ENVIRONMENT` | Môi trường ASP.NET Core | `Development` (local) / `Production` (deploy) |
| `BACKEND_PORT` | Port Backend container map ra host | Mặc định `8080` |
| `FRONTEND_PORT` | Port Frontend MVC container map ra host | Mặc định `3000` (map tới container port `8080`) |
| `API_BASE_URL` | API URL khi chạy Frontend MVC local (`dotnet run`) | Mặc định `http://localhost:8080/api` (truyền cho `ApiSettings__BaseUrl`) |
| `DOCKER_API_BASE_URL` | API URL cho Frontend MVC trong Docker Compose | Mặc định `http://backend:8080/api` |
| `JWT_SECRET` | Khóa ký JWT token (>=32 ký tự) | Bắt buộc (`${JWT_SECRET:?}`) trong Compose; truyền vào cả `Jwt__Secret` và `Jwt__SecretKey`; **tuyệt đối không deploy bằng key mẫu** |
| `JWT_ISSUER` | `Jwt:Issuer` hợp lệ cho token | Mặc định `LibraryManagementApi` |
| `JWT_AUDIENCE` | `Jwt:Audience` hợp lệ cho token | Mặc định `LibraryManagementClient` |
| `CORS_ALLOWED_ORIGINS` | Các origin Frontend được phép gọi API | Mặc định `http://localhost:3000,http://localhost:3001,http://localhost:5000,http://localhost:5113,http://localhost:5200,https://localhost:7125` + URL deployed FE |
| `SEED_DEMO_DATA` | Bật/tắt seed dữ liệu demo (`Seed__DemoData`) | Mặc định `true` (tài khoản `librarian`/`manager`/`reader`, 12 sách, 24 bản sao, 11 phiếu mượn mẫu) |

---

## 4. Connection Strings cho ASP.NET Core

### Chạy Backend trực tiếp trên máy host (`dotnet run`) kết nối SQL Server trong Docker:

```text
Server=localhost,1433;Database=LibraryManagementDb;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=False;
```

### Chạy Backend trong Docker Compose cùng network với SQL Server:

```text
Server=sqlserver,1433;Database=LibraryManagementDb;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True;Encrypt=False;
```

---

## 5. Các lệnh CLI thiết yếu

### Docker & SQL Server

```bash
# Kiểm tra cấu hình compose hợp lệ
docker compose config --quiet

# Khởi động SQL Server ở chế độ nền và chờ healthy
docker compose up -d --wait

# Kiểm tra trạng thái container
docker compose ps

# Xem log SQL Server
docker compose logs -f sqlserver

# Kết nối thử bằng sqlcmd bên trong container
docker exec -it ssi02-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "<MSSQL_SA_PASSWORD>" -C -Q "SELECT @@VERSION"

# Dừng container (giữ nguyên dữ liệu volume)
docker compose down

# Dừng container và xóa sạch volume (cẩn thận: mất dữ liệu DB)
docker compose down -v
```

### ASP.NET Core & EF Core (dành cho TV1 & TV2 khi có Backend)

```bash
dotnet restore
dotnet build
dotnet test

# Tạo migration (chạy tại thư mục project API)
dotnet ef migrations add InitialCreate

# Áp dụng migration lên SQL Server
dotnet ef database update
```

---

## 6. Quy trình CI/CD (GitHub Actions)

### CI hiện tại (`.github/workflows/ci.yml`)
1. `code-quality`: Kiểm tra `.editorconfig` và `ruff.toml`, validate YAML (`docker-compose.yml`, `.github/workflows/*.yml`), và tự động chạy `ruff check .` + `ruff format --check .` khi repository có file `*.py`.
2. `infrastructure-check`: Kiểm tra cấu trúc repository bắt buộc, đảm bảo `.env` không bị tracked trong Git, kiểm tra `docker compose config` với `JWT_SECRET` và xác nhận `JWT_SECRET=""` fail-fast, đối chiếu byte-identity giữa `schemas/library-catalog.xsd` và `src/Backend/LibraryManagement/Schemas/library-catalog.xsd`, và chạy `xmllint` kiểm tra `samples/xml/*.xml`.
3. `sqlserver-smoke-test`: Khởi động container `sqlserver` (`docker compose up -d --wait sqlserver`), thực thi truy vấn `SELECT @@VERSION` và dọn dẹp container.
4. `backend-ci`: Cài `.NET 10.0.x` SDK, nhận diện `src/Backend/LibraryManagement/LibraryManagement.slnx`, chạy `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release`, **bắt buộc chạy `dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release`**, và build `docker/backend.Dockerfile`.
5. `frontend-ci`: Cài `.NET 10.0.x` SDK, nhận diện `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`, chạy `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release`, và build `docker/frontend.Dockerfile`.

### CD Workflow đang hoạt động (`.github/workflows/cd-azure.yml`)
- **Workflow:** `.github/workflows/cd-azure.yml` (kích hoạt khi `push` lên `main` thay đổi `src/**`, `docker/**`, `schemas/**`, `docker-compose.yml`, hoặc chạy tay `workflow_dispatch`).
- **Pre-deploy Gate:** Build Release Backend (`LibraryManagement.slnx`) + Frontend (`LibraryManagement.Web.csproj`) và chạy `dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release`.
- **Deploy via SSH + Docker Compose:** Khi đã cấu hình đủ 3 GitHub Repository Secrets bắt buộc (`AZURE_SSH_HOST`, `AZURE_SSH_USER`, `AZURE_SSH_KEY` — tùy chọn `AZURE_SSH_PORT`, `AZURE_APP_DIR`; tuyệt đối không lưu secrets trong repo), workflow SSH vào Azure VM, `git pull --ff-only origin main`, chạy `docker compose pull --ignore-pull-failures || true` + `docker compose up -d --build --wait`, và kiểm tra hậu deploy `https://ssi02-group05.eastasia.cloudapp.azure.com/health`, `/swagger/index.html`, `/`. (Nếu chưa cấu hình `AZURE_SSH_*` trên repo/fork, bước SSH tự động bỏ qua an toàn khi `push`.)
- **CD Templates tham khảo thêm:** `.github/workflows/cd-backend.yml.template` và `.github/workflows/cd-frontend.yml.template` (mẫu deploy tách riêng PaaS nếu cần).

---

## 7. Kiến trúc Deployment Live trên Azure (VM + Caddy HTTPS + Docker Compose)

Hệ thống đã được triển khai thực tế trên **Microsoft Azure** (region `eastasia`) sử dụng Docker Compose 3 services (`sqlserver`, `backend`, `frontend`) sau reverse proxy **Caddy** cấp chứng chỉ TLS tự động (Let's Encrypt):
- **Web Frontend (ASP.NET Core MVC `.NET 10`):** `https://ssi02-group05.eastasia.cloudapp.azure.com`
- **Backend API & Swagger UI (`.NET 10`):** `https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html` (các endpoint API tại `https://ssi02-group05.eastasia.cloudapp.azure.com/api/*`)
- **Health Check:** `https://ssi02-group05.eastasia.cloudapp.azure.com/health` (`200 OK`, `{"status":"Healthy","database":"Connected"}`)
- **Cấu hình bảo mật & tích hợp:**
  - Frontend chạy container `.NET 10` non-root (`USER app`), nhận `ForwardedHeaders` từ Caddy và gọi Backend qua mạng nội bộ Docker (`ApiSettings__BaseUrl=http://backend:8080/api`).
  - `JWT_SECRET` (>= 32 ký tự) và `MSSQL_SA_PASSWORD` riêng cho môi trường Azure được lưu trong file `.env` trên server (không commit vào Git).

---

## 8. Checklist kiểm tra sau Deployment (Live Azure Verified `2026-12-15`)

- [x] Truy cập được Deployed Backend `/health` (`200 OK`, `Healthy`, `264.7 ms`) và `/api/health` (`200 OK`, `349.3 ms`).
- [x] Truy cập được Deployed Swagger UI (`https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html`, `200 OK`).
- [x] Truy cập được Deployed Frontend URL (`https://ssi02-group05.eastasia.cloudapp.azure.com/`, HTTPS/TLS hợp lệ, 0 lỗi Mixed Content / CORS / console / 5xx).
- [x] Đăng nhập thành công với cả 4 demo accounts (`Administrator`, `Librarian`, `Reader`, `LibraryManager`) cả qua API và trình duyệt Playwright.
- [x] Xác nhận Production dùng `JWT_SECRET` / `MSSQL_SA_PASSWORD` riêng ngoài `.env.example` (không commit secret), và RBAC + cross-reader isolation (`403`) hoạt động đúng.
- [x] Xác nhận EF Core Migrations (`FirstMigration`, `AddLoanStatusHistory`) và seed `7,312` books đã áp dụng trên SQL Server Azure.
- [x] Thực hiện kiểm chứng End-to-End (`37/37` API/TLS + `29/29` Playwright Desktop `1440x900` & Mobile `390x844` — chi tiết tại [`tests/evidence/deployed-e2e-report.md`](../tests/evidence/deployed-e2e-report.md)).
