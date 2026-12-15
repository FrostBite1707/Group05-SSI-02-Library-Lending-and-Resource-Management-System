# Hướng dẫn Môi trường, Docker & Deployment — SSI-02

> **Phụ trách chính:** TV2 (Integration, Data & DevOps)  
> **Phối hợp:** TV1 (Backend Migrations & Seed Data), TV3 (Frontend Deployment)

---

## 1. Môi trường phát triển Local (Prerequisites)

Cài đặt các công cụ tối thiểu sau trên máy phát triển:
- **Git** (`>= 2.40`)
- **Docker** & **Docker Compose** (v2+)
- **.NET SDK** (`.NET 10` SDK cho Backend Web API & xUnit tests; `.NET 8 LTS` SDK cho Web Frontend ASP.NET Core MVC; không yêu cầu Node.js)

---

## 2. Cấu hình Docker Compose & SQL Server

File [docker-compose.yml](../docker-compose.yml) cấu hình sẵn cả 3 services chạy mặc định (không dùng `profiles:`):
- **`sqlserver`**: `mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04` (`ssi02-sqlserver`), persistent volume `sqlserver_data:/var/opt/mssql`, port `${SQLSERVER_PORT:-1433}:1433`, healthcheck bằng `/opt/mssql-tools18/bin/sqlcmd`.
- **`backend`**: Build từ `docker/backend.Dockerfile` (`.NET 10` SDK/Runtime, chạy dưới non-root `USER app`, cài `curl`, copy `Schemas/library-catalog.xsd` & `google_books_dataset.csv`), chờ `sqlserver` healthy, chạy ở port `${BACKEND_PORT:-8080}:8080`, healthcheck `/health` (cũng có `/api/health`).
- **`frontend`**: Build từ `docker/frontend.Dockerfile` (`.NET 8` SDK/Runtime, chạy dưới non-root `USER app`, cài `curl`), chờ `backend` healthy, chạy ở port `${FRONTEND_PORT:-3000}:8080` và gọi Backend qua `ApiSettings__BaseUrl=${DOCKER_API_BASE_URL:-http://backend:8080/api}`.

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
4. `backend-ci`: Cài `.NET 8.0.x` + `.NET 10.0.x` SDK, nhận diện `src/Backend/LibraryManagement/LibraryManagement.slnx`, chạy `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release`, **bắt buộc chạy `dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release`**, và build `docker/backend.Dockerfile`.
5. `frontend-ci`: Cài `.NET 8.0.x` SDK, nhận diện `src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`, chạy `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release`, và build `docker/frontend.Dockerfile`.

### CD Templates (chưa kích hoạt cho tới giai đoạn Deploy)
- `.github/workflows/cd-backend.yml.template`: Mẫu deploy Backend ASP.NET Core (`.NET 10`, `src/Backend/LibraryManagement/`), kiểm tra `/health` và smoke test (TV2 Phase 8).
- `.github/workflows/cd-frontend.yml.template`: Mẫu build (`dotnet publish -c Release`) và deploy Web Frontend ASP.NET Core MVC lên Render / Railway / Azure App Service / Docker kèm biến `ApiSettings__BaseUrl` (TV3 Phase 7).

---

## 7. Kế hoạch Deployment 2 tầng (Backend + Database và Web Frontend)

1. **Tầng Backend & Database (TV2 phụ trách):**
   - Chọn dịch vụ hỗ trợ ASP.NET Core + SQL Server (hoặc Azure SQL / Render / Railway / VPS chạy Docker Compose).
   - Thiết lập biến môi trường Production (`ConnectionStrings__DefaultConnection`, `Jwt__Secret`, `Cors__AllowedOrigins`).
   - Chạy EF Core Migrations & Seed Data tự động hoặc qua script một lần khi khởi động.
   - Đảm bảo bật Swagger ở môi trường demo (hoặc `/swagger`) và có endpoint `/health`.
2. **Tầng Web Frontend (TV3 phụ trách, TV2 hỗ trợ):**
   - Build bản production (`dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release`).
   - Deploy lên Render, Railway, Azure App Service hoặc VPS/Docker (tách riêng với tầng Backend).
   - Cấu hình biến môi trường `ApiSettings__BaseUrl` trỏ tới **Deployed Backend URL** (HTTPS, ví dụ `https://<deployed-backend-host>/api`); file `appsettings.Production.json` để trống `BaseUrl` nhằm buộc đọc từ environment variable và tránh fallback về `localhost`.
   - Gửi **Deployed Frontend URL** (`https://<deployed-frontend-host>`) cho TV2 cập nhật `CORS_ALLOWED_ORIGINS` trên Backend (nếu có request trực tiếp từ browser).
   - **Deployed Frontend URL:** *(Chờ điền sau khi TV2 hoàn tất Phase 8 & TV3 deploy Phase 7)*

---

## 8. Checklist kiểm tra sau Deployment

- [ ] Truy cập được Deployed Backend `/health` trả `200 OK`.
- [ ] Truy cập được Deployed Swagger UI (`/swagger`).
- [ ] Truy cập được Deployed Frontend URL (HTTPS, không lỗi Mixed Content / CORS).
- [ ] Đăng nhập thành công với cả 4 demo accounts (`Administrator`, `Librarian`, `Reader`, `LibraryManager`).
- [ ] Xác nhận Production không sử dụng `JWT_SECRET` / `MSSQL_SA_PASSWORD` mẫu từ `.env.example`, và token tự ký sai secret bị từ chối `401 Unauthorized`.
- [ ] Xác nhận EF Core Migrations đã áp dụng trên Database production (tồn tại bảng `__EFMigrationsHistory`).
- [ ] Thực hiện End-to-End flow: Thao tác trên Frontend -> gọi Deployed API -> cập nhật Database -> Dashboard KPIs & charts cập nhật đúng -> Validate & Import file XML đạt XSD thành công, và file XML sai bị từ chối với lỗi cụ thể.
