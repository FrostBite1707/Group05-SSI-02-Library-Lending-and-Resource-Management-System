# Backend Workspace (`src/Backend/`)

- **Owner chính:** **TV1** (Backend & Database Lead)
- **Phối hợp:** **TV2** (Integration, Data & DevOps — thêm XML/XSD và Reporting APIs dùng chung `LibraryDbContext`)

---

## 1. Cấu trúc thư mục mục tiêu

Đặt solution `LibraryManagement.sln` ở root repo (hoặc trong `src/Backend/`) và Web API project tại `src/Backend/LibraryManagement.Api/`:

```text
src/Backend/LibraryManagement.Api/
├── Controllers/        # TV1 (Auth, Catalogue, Readers, Loans, Penalties) & TV2 (XmlCatalog, Reports)
├── Services/           # Business logic, XmlCatalogService, ReportService
├── Models/             # EF Core Entities (TV1 sở hữu hoàn toàn)
├── DTOs/               # Request/Response DTOs khớp docs/api-contract.md
├── Data/               # LibraryDbContext & SeedData (TV1 sở hữu)
├── Migrations/         # EF Core Migrations (TV1)
├── Middleware/         # Global Exception Handling (ProblemDetails)
├── Schemas/            # Copy library-catalog.xsd từ /schemas (TV2)
├── Program.cs
└── appsettings.json
```

> **Quy tắc sở hữu:** TV1 sở hữu `Models/`, `Data/LibraryDbContext.cs`, và `Migrations/`. TV2 tái sử dụng trực tiếp `LibraryDbContext` và các Entity của TV1 cho `XmlCatalogService` và `ReportService`, không tạo `DbContext` riêng.

---

## 2. Lệnh khởi tạo nhanh cho TV1 (Phase 1)

Chạy tại root repository sau khi đã bật SQL Server Docker (`docker compose up -d --wait`):

```bash
# 1. Tạo solution và Web API project (.NET 8 LTS)
dotnet new sln -n LibraryManagement
dotnet new webapi -n LibraryManagement.Api -o src/Backend/LibraryManagement.Api --use-controllers
dotnet sln LibraryManagement.sln add src/Backend/LibraryManagement.Api/LibraryManagement.Api.csproj

# 2. Cài NuGet packages cốt lõi
cd src/Backend/LibraryManagement.Api
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 8.*
dotnet add package Microsoft.EntityFrameworkCore.Design --version 8.*
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 8.*
dotnet add package Swashbuckle.AspNetCore

# 3. Kiểm tra build
cd ../../..
dotnet build LibraryManagement.sln
```

### Connection String tới SQL Server Docker (local host)

```text
Server=localhost,1433;Database=LibraryManagementDb;User Id=sa;Password=<MSSQL_SA_PASSWORD trong .env>;TrustServerCertificate=True;Encrypt=False;
```

---

## 3. Tự động kích hoạt CI

Ngay khi TV1 push `LibraryManagement.sln` hoặc `src/Backend/**/*.csproj`, job **`backend-ci`** trong [ci.yml](../../.github/workflows/ci.yml) sẽ tự động chạy `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test` (khi có test project) và `docker build` (khi có `docker/backend.Dockerfile`).

---

## 4. Tài liệu liên quan

- [Plan TV1 — Backend & Database](../../plans/TV1-BACKEND.md)
- [Kiến trúc & ERD đề xuất](../../docs/architecture.md)
- [API Contract & JSON DTOs](../../docs/api-contract.md)
- [Hướng dẫn Docker & Deployment](../../docs/deployment.md)
