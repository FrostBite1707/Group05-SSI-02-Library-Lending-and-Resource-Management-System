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
| `SEED_DEMO_DATA` | Bật/tắt seed dữ liệu demo (`Seed__DemoData`) | Mặc định an toàn `false` trong `.env.example` (không tạo tài khoản demo với mật khẩu mặc định trên Production); đặt `true` khi chạy dev/demo local |
| `BOOTSTRAP_ADMIN_USERNAME` | Tên đăng nhập Admin khởi tạo lần đầu | Tùy chọn khi `SEED_DEMO_DATA=false`; để trống trong `.env.example` |
| `BOOTSTRAP_ADMIN_EMAIL` | Email Admin khởi tạo lần đầu | Tùy chọn khi `SEED_DEMO_DATA=false`; để trống trong `.env.example` |
| `BOOTSTRAP_ADMIN_PASSWORD` | Mật khẩu Admin khởi tạo lần đầu | Bắt buộc điền khi dùng bootstrap admin; **tuyệt đối không commit mật khẩu thật** vào Git |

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
- **Workflow:** `.github/workflows/cd-azure.yml` (kích hoạt khi `push` lên `main` thay đổi `src/**`, `docker/**`, `schemas/**`, `docker-compose.yml`, `.github/workflows/cd-azure.yml`, hoặc chạy tay `workflow_dispatch`).
- **Pre-deploy Gate:** Build Release Backend (`LibraryManagement.slnx`) + Frontend (`LibraryManagement.Web.csproj`) và chạy `dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release`.
- **Deploy via SSH + Docker Compose:** Workflow sử dụng `-p "$SSH_PORT"`, `StrictHostKeyChecking=accept-new`, `BatchMode=yes`, chạy từ tài khoản SSH đã thuộc nhóm `docker` (không cần `sudo`), `git pull --ff-only origin main` trong `AZURE_APP_DIR`, chạy `docker compose pull --ignore-pull-failures || true` + `docker compose up -d --build --wait`, và kiểm tra hậu deploy `https://ssi02-group05.eastasia.cloudapp.azure.com/health`, `/swagger/index.html`, `/`. (Nếu chưa cấu hình 3 secrets bắt buộc trên repo/fork, bước SSH tự động bỏ qua an toàn khi `push`.)

#### Hướng dẫn cấu hình 5 GitHub Repository Secrets cho Azure CD
Vào **GitHub Repository -> Settings -> Secrets and variables -> Actions -> New repository secret** và tạo đủ 5 secrets sau (tuyệt đối không lưu key/IP/password thật vào repository):

| Secret | Bắt buộc | Giá trị & Ghi chú |
|---|---|---|
| `AZURE_SSH_HOST` | Có | Domain hoặc IP public của Azure VM (ví dụ `ssi02-group05.eastasia.cloudapp.azure.com`) |
| `AZURE_SSH_USER` | Có | User SSH dùng riêng cho deploy trên Azure VM (đã thêm vào group `docker`) |
| `AZURE_SSH_PORT` | Tùy chọn | Port SSH trên VM; mặc định `22` nếu để trống hoặc không khai báo |
| `AZURE_APP_DIR` | Tùy chọn | Thư mục chứa Git repository trên VM (ví dụ `~/app` hoặc `~/group05-ssi02`); mặc định `~/app` nếu để trống |
| `AZURE_SSH_KEY` | Có | Private key của cặp khóa SSH **chuyên dụng cho CI/CD** (OpenSSH format) |

#### Chuẩn bị SSH User & Dedicated CI Key trên Azure VM
1. **Thêm deploy SSH user vào nhóm `docker`** (để chạy `docker compose` không cần `sudo`):
   ```bash
   sudo usermod -aG docker <AZURE_SSH_USER>
   # Mở phiên SSH mới và kiểm tra không cần sudo:
   docker ps && docker compose version
   ```
2. **Tạo dedicated CI SSH keypair** (không dùng chung key cá nhân):
   ```bash
   ssh-keygen -t ed25519 -C "github-actions-ssi02-cd" -f ~/.ssh/ssi02_cd_ed25519 -N ""
   # Thêm public key vào ~/.ssh/authorized_keys của <AZURE_SSH_USER> trên Azure VM:
   cat ~/.ssh/ssi02_cd_ed25519.pub >> ~/.ssh/authorized_keys
   chmod 700 ~/.ssh && chmod 600 ~/.ssh/authorized_keys
   ```
   Copy toàn bộ nội dung private key `~/.ssh/ssi02_cd_ed25519` vào GitHub Secret `AZURE_SSH_KEY`, sau đó xóa private key tạm khỏi máy local nếu không còn cần dùng.

> [!IMPORTANT]
> **Xác nhận chạy CD thật:** GitHub Actions CD **bắt buộc phải do repository owner** thêm đủ 5 secrets nói trên trên GitHub và kích hoạt một lượt chạy thực tế (`workflow_dispatch` hoặc merge/push vào `main`) để xác nhận deploy tự động xanh; tuyệt đối không đánh dấu CD live run là `PASS` khi chưa có lượt chạy thật trên GitHub Actions.

- **CD Templates tham khảo thêm:** `.github/workflows/cd-backend.yml.template` và `.github/workflows/cd-frontend.yml.template` (mẫu deploy tách riêng PaaS nếu cần).

---

## 7. Kiến trúc Deployment Live trên Azure (VM + Caddy HTTPS + Docker Compose)

Hệ thống đã được triển khai thực tế trên **Microsoft Azure** (region `eastasia`) sử dụng Docker Compose 3 services (`sqlserver`, `backend`, `frontend`) sau reverse proxy **Caddy** cấp chứng chỉ TLS tự động (Let's Encrypt):
- **Web Frontend (ASP.NET Core MVC `.NET 10`):** `https://ssi02-group05.eastasia.cloudapp.azure.com`
- **Backend API & Swagger UI (`.NET 10`):** `https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html` (các endpoint API tại `https://ssi02-group05.eastasia.cloudapp.azure.com/api/*`)
- **Health Check:** `https://ssi02-group05.eastasia.cloudapp.azure.com/health` (`200 OK`, `{"status":"Healthy","database":"Connected"}`)
- **Cấu hình bảo mật & Production Hardening:**
  - Frontend chạy container `.NET 10` non-root (`USER app`), nhận `ForwardedHeaders` từ Caddy và gọi Backend qua mạng nội bộ Docker (`ApiSettings__BaseUrl=http://backend:8080/api`).
  - `JWT_SECRET` (>= 32 ký tự) và `MSSQL_SA_PASSWORD` riêng cho môi trường Azure được lưu trong file `.env` trên server (không commit vào Git).
  - **Không dùng tài khoản demo mặc định trên Production:** Đặt `SEED_DEMO_DATA=false` trong `.env` trên server. Với database khởi tạo mới, dùng `BOOTSTRAP_ADMIN_USERNAME`, `BOOTSTRAP_ADMIN_EMAIL`, `BOOTSTRAP_ADMIN_PASSWORD` để tạo tài khoản `ADMINISTRATOR` ban đầu (hoặc đối với database đã seed trước đó: tạo một tài khoản `ADMINISTRATOR` riêng, kiểm tra đăng nhập `200 OK`, rồi vô hiệu hóa/khóa tài khoản `admin` mặc định qua `PUT /api/users/{id}/status` hoặc trang quản trị Users).
  - **Azure Network Security Group (NSG) / Firewall:** Chỉ mở public inbound cho port **`80`** (HTTP redirect sang HTTPS) và **`443`** (HTTPS qua Caddy); giới hạn SSH port **`22`** theo IP quản trị/CI cần thiết; **chặn hoàn toàn truy cập public** tới các port nội bộ **`1433`** (SQL Server), **`3000`** (Frontend), **`8080`** / **`8081`** (Backend API).

---

## 8. Checklist kiểm tra sau Deployment (Live Azure Verified `2026-12-15`)

- [x] Truy cập được Deployed Backend `/health` (`200 OK`, `Healthy`, `264.7 ms`) và `/api/health` (`200 OK`, `349.3 ms`).
- [x] Truy cập được Deployed Swagger UI (`https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html`, `200 OK`).
- [x] Truy cập được Deployed Frontend URL (`https://ssi02-group05.eastasia.cloudapp.azure.com/`, HTTPS/TLS hợp lệ, 0 lỗi Mixed Content / CORS / console / 5xx).
- [x] Đăng nhập thành công với cả 4 demo accounts (`Administrator`, `Librarian`, `Reader`, `LibraryManager`) cả qua API và trình duyệt Playwright.
- [x] Xác nhận Production dùng `JWT_SECRET` / `MSSQL_SA_PASSWORD` riêng ngoài `.env.example` (không commit secret), và RBAC + cross-reader isolation (`403`) hoạt động đúng.
- [x] Xác nhận EF Core Migrations (`FirstMigration`, `AddLoanStatusHistory`) và seed `7,312` books đã áp dụng trên SQL Server Azure.
- [x] Thực hiện kiểm chứng End-to-End (`37/37` API/TLS + `29/29` Playwright Desktop `1440x900` & Mobile `390x844` — chi tiết tại [`tests/evidence/deployed-e2e-report.md`](../tests/evidence/deployed-e2e-report.md)).

### Security & CD Hardening (`2026-12-16`)
- [x] **Azure Admin Rotation:** Đã tạo tài khoản quản trị riêng `group05admin` (`ADMINISTRATOR`, `POST /api/users` -> `201`), xác nhận đăng nhập `200 OK`, vô hiệu hóa tài khoản `admin` mặc định (`PUT /api/users/1/status` `isActive=false` -> `200 OK`), và kiểm chứng `admin` bị chặn đăng nhập (`401 ACCOUNT_DISABLED`).
- [x] **Azure Public Port Exposure Check (`ssi02-group05.eastasia.cloudapp.azure.com`):** Xác nhận chỉ ports `80` và `443` `OPEN`; các ports `1433`, `1434`, `3000`, `8080`, `8081` đều `CLOSED/FILTERED`.
- [x] **`DbSeeder` & `.env.example` Hardening:** `SEED_DEMO_DATA=false` mặc định (không seed tài khoản demo mặc định), hỗ trợ `BOOTSTRAP_ADMIN_USERNAME` / `BOOTSTRAP_ADMIN_EMAIL` / `BOOTSTRAP_ADMIN_PASSWORD` để khởi tạo Admin từ env vars (`51/51` xUnit tests pass).
- [ ] **GitHub Actions Azure CD Live Run:** Chờ repository owner cấu hình đủ 5 secrets (`AZURE_SSH_HOST`, `AZURE_SSH_USER`, `AZURE_SSH_PORT`, `AZURE_APP_DIR`, `AZURE_SSH_KEY`) trên GitHub và chạy `workflow_dispatch` / push `main` để xác nhận deploy tự động xanh.
