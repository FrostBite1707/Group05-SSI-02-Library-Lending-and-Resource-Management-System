# Phase 5 — Tập dượt E2E local (FE MVC + BE) — run `1215133721`

- FE `http://localhost:5113` → BE `http://localhost:5204` — kết thúc `2026-12-15T13:37:44.422555+00:00`
- **Không thay thế** E2E chính thức trên Deployed FE + Deployed BE.
- **Tổng: 9 Pass / 4 Fail / 1 Blocked**

| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |
|---|---|---|---|---|---|
| TC-LOC-001 | Đăng nhập Frontend bằng 4 demo accounts (≈TC-E2E-006) | 4 x 302 về trang chủ | {"admin": "302->/", "librarian": "302->/", "manager": "302->/", "reader": "302->/"} | **Pass** |  |
| TC-LOC-002 | Menu theo vai trò (≈TC-UI-001) | {"admin": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "Reservations", "XmlCatalog"], "librarian": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "Reservations", "XmlCatalog"], "manager": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "XmlCatalog"], "reader": ["Books", "Loans", "Penalties", "Reservations"]} | {"admin": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "Reservations", "XmlCatalog"], "librarian": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "Reservations", "XmlCatalog"], "manager": ["Books", "Dashboard", "Loans", "Penalties", "Readers", "XmlCatalog"], "reader": ["Books", "Loans", "Penalties", "Reservations"]} | **Pass** |  |
| TC-LOC-003 | Truy cập URL trái quyền (≈TC-UI-001) | 302 -> /Account/AccessDenied | {"reader /Dashboard": "302->/Account/AccessDenied", "reader /Readers": "302->/Account/AccessDenied", "reader /CatalogMeta": "302->/Account/AccessDenied", "manager /CatalogMeta": "302->/Account/AccessDenied", "manager /Reservations": "302->/Account/AccessDenied"} | **Pass** |  |
| TC-LOC-004 | Chưa đăng nhập vào /Loans | 302 -> /Account/Login?returnUrl=/Loans | 302->/Account/Login?returnUrl=%2FLoans | **Pass** |  |
| TC-LOC-005 | 9 màn hình nghiệp vụ hiển thị dữ liệu seed, không báo lỗi | 200, có dữ liệu seed, 0 alert lỗi | 2/9 đạt; lỗi: {"librarian /Books": "HTTP 500", "librarian /Readers": "no data", "librarian /Loans": "HTTP 500", "librarian /Reservations": "HTTP 500", "librarian /Penalties": "HTTP 500", "librarian /CatalogMeta": "HTTP 500", "reader /Loans": "HTTP 500"} | **Fail** |  |
| TC-LOC-006 | Thủ thư tạo phiếu mượn trên Frontend -> API -> DB -> Dashboard (≈TC-E2E-002/003) | Loan được tạo trong DB, activeLoans +1 | POST 302->/Loans; loan trong DB=0; activeLoans 5->5; thông báo=[] | **Fail** | Frontend gửi {readerId, copyId} nhưng Backend yêu cầu copyCode |
| TC-LOC-007 | Trả sách trễ trên Frontend (≈TC-E2E-004) | Return được ghi, tạo penalty | POST 302->/Loans/Details/12; return trong DB=1; thông báo=[] | **Pass** |  |
| TC-LOC-008 | Thu tiền phạt trên Frontend (≈TC-E2E-004) | Penalty -> PAID | POST 302->/Penalties; status=UNPAID; thông báo=[] | **Fail** | Frontend gọi POST /penalties/{id}/pay; Backend dùng /penalties/{id}/payments |
| TC-LOC-009 | LibraryManager miễn phạt trên Frontend | Penalty -> WAIVED | POST 302->/Penalties; status=WAIVED; thông báo=[] | **Pass** |  |
| TC-LOC-010 | Upload 3 file XML trên Frontend (≈TC-E2E-005, TC-XML-008) | invalid-schema: bảng lỗi có số dòng, DB không đổi; invalid-business: báo xung đột, DB không đổi; valid: +6 bản sao | {"catalog-invalid-schema.xml": {"status": 200, "copiesDelta": 0, "lines": ["4", "17", "6", "6"]}, "catalog-invalid-business.xml": {"status": 200, "copiesDelta": 0, "lines": []}, "catalog-valid.xml": {"status": 200, "copiesDelta": 6, "lines": []}} | **Pass** |  |
| TC-LOC-011 | Drill-down KPI Active trên Frontend (≈TC-UI-007) | số dòng = activeLoans (5) | 200; 5 dòng | **Pass** |  |
| TC-LOC-012 | Backend trả 401 (tài khoản bị khóa) -> Frontend xóa session, về /Account/Login (≈TC-UI-002) | trước khóa: session còn hiệu lực (không về Login); request đầu tiên sau khóa: 302 -> /Account/Login | trước 500->None; sau 200->None (title 'Books Catalogue - SSI-02 Library'); tiếp 302->/Account/Login?returnUrl=%2FBooks | **Fail** |  |
| TC-LOC-013 | Form tạo độc giả sai dữ liệu (≈TC-UI-006) | Form có data-val (client validation); POST sai trả lại form 200 kèm lỗi, không 500 | data-val=True; POST 200; có thông báo lỗi=True | **Pass** |  |
| TC-LOC-014 | Viewport 390px / loading / unhandledrejection (≈TC-UI-003..005) | Kiểm tra trên trình duyệt thật | Chưa kiểm tra: cần trình duyệt (DevTools). Layout có meta viewport width=device-width | **Blocked** |  |
