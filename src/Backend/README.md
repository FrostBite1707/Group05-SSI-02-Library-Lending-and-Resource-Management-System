# Backend Workspace (`src/Backend/LibraryManagement/`)

- **Owner chính:** **TV1** (Backend & Database Lead)
- **Phối hợp:** **TV2** (Integration, Data & DevOps — bổ sung XML/XSD, Reporting APIs và integration glue dùng chung `LibraryDbContext`)

---

## 1. Cấu trúc thư mục thực tế (`.NET 10`)

Solution nằm tại `src/Backend/LibraryManagement/LibraryManagement.slnx` và Web API project tại `src/Backend/LibraryManagement/LibraryManagement.csproj` (`TargetFramework: net10.0`, EF Core `10.0.0`):

```text
src/Backend/LibraryManagement/
├── Controllers/        # 14 controllers của TV1 (tự động gắn prefix /api qua ApiRoutePrefixConvention) + XmlCatalogController & ReportsController (TV2)
├── Services/           # ReaderService, CirculationService, DashboardService, JwtTokenService, MappingHelpers (TV1) & XmlCatalogService, ReportService (TV2)
├── Models/             # 17 EF Core Entities + Enums.cs (TV1 sở hữu hoàn toàn)
├── DTOs/               # Request/Response DTOs + XmlDtos.cs, ReportDtos.cs (TV2)
├── Data/               # LibraryDbContext & DbSeeder (TV1 CSV 7.300 books + TV2 Seed:DemoData)
├── Migrations/         # EF Core Migrations (20261205015752_FirstMigration)
├── Middleware/         # ExceptionHandlingMiddleware (camelCase ErrorResponse)
├── Exceptions/         # ApiException
├── Schemas/            # Copy library-catalog.xsd từ /schemas (TV2)
├── google_books_dataset.csv  # Bộ dữ liệu 7.300 sách đã lọc (TV1)
├── Program.cs          # DI, JWT/OnTokenValidated, DefaultCors, ApiRoutePrefixConvention, /health & /api/health, Swagger
├── appsettings.json
├── LibraryManagement.csproj
└── LibraryManagement.slnx
```

> **Quy tắc sở hữu:** TV1 sở hữu `Models/`, `Data/LibraryDbContext.cs`, `Migrations/`, `Services/CirculationService.cs`, `google_books_dataset.csv` và các controllers nghiệp vụ lõi. TV2 tái sử dụng trực tiếp `LibraryDbContext` và các Entity của TV1 cho `XmlCatalogService` và `ReportService`, không tạo `DbContext` riêng.

---

## 2. Lệnh Build, Test & Chạy Local (`.NET 10` SDK / Docker)

```bash
# Restore, format check & build Release
dotnet restore src/Backend/LibraryManagement/LibraryManagement.slnx
dotnet format src/Backend/LibraryManagement/LibraryManagement.slnx --verify-no-changes --no-restore
dotnet build src/Backend/LibraryManagement/LibraryManagement.slnx -c Release --no-restore

# Chạy bộ test hermetic xUnit (không cần SQL Server ngoài)
dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release
```

### Quy ước runtime & cấu hình quan trọng

- **Route prefix `/api`:** Toàn bộ controllers của TV1 (`[Route("auth")]`, `[Route("books")]`, ...) được `ApiRoutePrefixConvention` trong `Program.cs` tự động gắn tiền tố `/api/*`; các controller mới của TV2 (`XmlCatalogController`, `ReportsController`) khai báo trực tiếp `[Route("api/xml/catalog")]` và `[Route("api/reports")]`.
- **Health check:** `GET /health` và `GET /api/health` (`AllowAnonymous`) kiểm tra `db.Database.CanConnectAsync()` (`200` / `503`).
- **JWT Secret (Fail-fast):** `JwtTokenService.ResolveSecret` đọc theo thứ tự `Jwt:Secret` → `Jwt:SecretKey` → `JWT_SECRET` (từ chối nếu thiếu, `< 32` ký tự, hoặc bắt đầu bằng `ReplaceWith`); `appsettings.json` để trống `SecretKey` để ép cấu hình qua env/Docker/UserSecrets.
- **Demo seeding (`Seed:DemoData`):** Mặc định bật ở `Development` hoặc khi `Seed__DemoData=true` (`SEED_DEMO_DATA=true` trong `.env`), bổ sung 3 tài khoản demo (`librarian@library.local`, `manager@library.local`, `reader@library.local`), bạn đọc, bản sao, phiếu mượn nhiều tháng, đặt trước và phạt phục vụ Reporting & E2E.

### Connection String tới SQL Server Docker (local host)

```text
Server=localhost,1433;Database=LibraryManagementDb;User Id=sa;Password=<MSSQL_SA_PASSWORD trong .env>;TrustServerCertificate=True;Encrypt=False;
```

---

## 3. Tự động kích hoạt CI

Job **`backend-ci`** trong [ci.yml](../../.github/workflows/ci.yml) tự động nhận diện `src/Backend/LibraryManagement/LibraryManagement.slnx`, cài `.NET 10.0.x` SDK, chạy `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release`, `dotnet test tests/LibraryManagement.Tests/LibraryManagement.Tests.csproj -c Release`, và build `docker/backend.Dockerfile`.

---

## 4. Tài liệu liên quan

- [Plan TV1 — Backend & Database](../../plans/TV1-BACKEND.md)
- [Kiến trúc & ERD](../../docs/architecture.md)
- [API Contract & JSON DTOs](../../docs/api-contract.md)
- [Hướng dẫn Docker & Deployment](../../docs/deployment.md)
