# Frontend Workspace (`src/Frontend/`)

- **Owner chính:** **TV3** (Frontend Lead)
- **Phối hợp:** **TV2** (hỗ trợ tích hợp XML/XSD UI, Dashboard APIs và CORS)

---

## 1. Công nghệ & Phạm vi màn hình

- **Stack:** ASP.NET Core MVC / Razor Pages (.NET 8 LTS, không dùng Node.js/React/Vite; có thể dùng Bootstrap + Chart.js qua CDN cho giao diện & biểu đồ).
- **Biến môi trường:** Tạo `src/Frontend/.env.example` (hoặc cấu hình trong `appsettings.json`) chứa `ApiSettings__BaseUrl=http://localhost:8080/api` (khi Backend chạy Docker ở port `8080`, hoặc theo port Kestrel trong `launchSettings.json` khi chạy `dotnet run`; khi chạy trong Docker Compose nội bộ có thể trỏ `http://backend:8080/api`). Tuyệt đối không commit `.env` hoặc secrets.
- **Tối thiểu >= 5 màn hình nghiệp vụ:**
  1. Login / Register & Role-based Navigation (`Administrator`, `Librarian`, `Reader`, `LibraryManager`)
  2. Catalogue & Copies (CRUD, search, filter, sort, pagination, detail view)
  3. Readers & Memberships (quản lý độc giả và thẻ thành viên)
  4. Lending, Return, Renewal, Reservation & Penalties (kèm `LoanStatusHistory` và Waive penalty)
  5. XML Import / Export UI (hiển thị chi tiết lỗi XSD theo dòng/cột)
  6. Dashboard & Reports (KPIs, grouped table, >= 2 loại biểu đồ, Date & Category filters, Drill-down, Export CSV/JSON/XML)

---

## 2. Lệnh khởi tạo nhanh cho TV3 (Phase 1)

```bash
cd src/Frontend
dotnet new mvc -n LibraryManagement.Web -o LibraryManagement.Web
cd LibraryManagement.Web

# Chạy local
dotnet run

# Kiểm tra build trước khi push
dotnet build --configuration Release
```

---

## 3. Lưu ý CI/CD

- Frontend dùng `.NET` (`src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`), không dùng Node.js/npm. (Job `frontend-ci` và `docker/frontend.Dockerfile.template` của TV2 sẽ cần đồng bộ sang `.NET` khi TV2 tích hợp Full-Stack Compose).

---

## 4. Tài liệu liên quan

- [Plan TV3 — Frontend Lead](../../plans/TV3-FRONTEND.md)
- [API Contract & JSON DTOs](../../docs/api-contract.md)
- [Tích hợp XML/XSD & Dashboard Data](../../docs/integration.md)
