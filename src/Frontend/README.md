# Frontend Workspace (`src/Frontend/`)

- **Owner chính:** **TV3** (Frontend Lead)
- **Phối hợp:** **TV2** (hỗ trợ tích hợp XML/XSD UI, Dashboard APIs và CORS)

---

## 1. Công nghệ & Phạm vi màn hình

- **Stack đề xuất:** React + TypeScript + Vite (đơn giản, dễ deploy Cloudflare Pages / Vercel / GitHub Pages).
- **Biến môi trường:** Tạo `src/Frontend/.env.example` chứa `VITE_API_BASE_URL=http://localhost:8080/api` (khi Backend chạy Docker ở port `8080`, hoặc theo port Kestrel trong `launchSettings.json` khi chạy `dotnet run`; còn bản chạy trong Nginx Docker Compose dùng `/api` qua reverse proxy). Tuyệt đối không commit `.env`.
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
npm create vite@latest . -- --template react-ts
npm install
npm install react-router-dom axios

# Chạy dev server
npm run dev

# Kiểm tra lint & build trước khi push
npm run lint
npm run build
```

---

## 3. Tự động kích hoạt CI

Ngay khi TV3 push `src/Frontend/package.json`, job **`frontend-ci`** trong [ci.yml](../../.github/workflows/ci.yml) sẽ tự động cài dependencies (`npm ci` / `npm install`), chạy `npm run lint` (nếu có script `lint`) và `npm run build`.

---

## 4. Tài liệu liên quan

- [Plan TV3 — Frontend Lead](../../plans/TV3-FRONTEND.md)
- [API Contract & JSON DTOs](../../docs/api-contract.md)
- [Tích hợp XML/XSD & Dashboard Data](../../docs/integration.md)
