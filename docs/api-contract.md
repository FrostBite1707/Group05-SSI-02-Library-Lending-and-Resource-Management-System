# API Contract — SSI-02: Library Lending and Resource Management System

> **Tài liệu dùng chung cho TV1 (Backend), TV2 (Integration/Reporting) và TV3 (Frontend).**  
> Mọi thay đổi endpoint hoặc payload cần cập nhật tại đây để tránh lệch contract khi tích hợp.

---

## 1. API Conventions

- **Base URL (Local):** `http://localhost:5000/api` (hoặc port HTTPS của Kestrel trong `launchSettings.json`).
- **Base URL (Deployed):** Cấu hình qua biến môi trường Frontend `VITE_API_BASE_URL`.
- **Format:** `application/json; charset=utf-8` (trừ XML import/export dùng `application/xml` hoặc `multipart/form-data`, và CSV export dùng `text/csv`).
- **Naming:** JSON property sử dụng `camelCase`.
- **Date/Time:** ISO-8601 UTC (`yyyy-MM-ddTHH:mm:ssZ`).
- **Pagination & Query Params chuẩn:**
  - `page` (mặc định `1`, >= 1)
  - `pageSize` (mặc định `10`, tối đa `100`)
  - `q` (từ khóa tìm kiếm)
  - `sortBy` (tên trường sắp xếp)
  - `sortDir` (`asc` | `desc`)

### Cấu trúc JSON phân trang chuẩn

```json
{
  "items": [],
  "page": 1,
  "pageSize": 10,
  "totalItems": 42,
  "totalPages": 5
}
```

---

## 2. Authentication & Authorization

- Cơ chế: **JWT Bearer Token** truyền trong header `Authorization: Bearer <token>`.
- 4 Roles chuẩn: `Administrator`, `Librarian`, `Reader`, `LibraryManager`.

| Method | Endpoint | Roles | Owner | Mô tả |
|---|---|---|---|---|
| `POST` | `/api/auth/login` | Public | TV1 | Đăng nhập, trả JWT token và thông tin user/role |
| `POST` | `/api/auth/register` | Public / Admin | TV1 | Đăng ký tài khoản Reader mới (hoặc Admin tạo user) |
| `GET` | `/api/auth/me` | Authenticated | TV1 | Lấy thông tin user và role hiện tại |

---

## 3. Danh sách Endpoints dự kiến (Tổng > 25 endpoints, vượt ngưỡng tối thiểu 12)

### 3.1. Catalogue & Copies (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/books` | Public / All | Tìm kiếm, lọc (`categoryId`, `publisherId`, `availableOnly`), sort, phân trang sách |
| `GET` | `/api/books/{id}` | Public / All | Chi tiết sách kèm danh sách tác giả và bản sao (`Copy`) |
| `POST` | `/api/books` | `Administrator`, `Librarian` | Tạo ấn phẩm mới |
| `PUT` | `/api/books/{id}` | `Administrator`, `Librarian` | Cập nhật ấn phẩm |
| `DELETE` | `/api/books/{id}` | `Administrator`, `Librarian` | Xóa/ngừng lưu hành ấn phẩm (chặn nếu còn bản sao đang mượn) |
| `GET` | `/api/books/{bookId}/copies` | Authenticated | Danh sách bản sao của một sách |
| `POST` | `/api/books/{bookId}/copies` | `Administrator`, `Librarian` | Thêm bản sao vật lý (`CopyCode`, `Status`) |
| `PUT` | `/api/copies/{id}/status` | `Administrator`, `Librarian` | Cập nhật trạng thái bản sao (`Available`, `Damaged`, `Lost`, `Inactive`) |
| `GET` / `POST` | `/api/authors`, `/api/publishers`, `/api/categories` | `All` (GET) / `Admin,Librarian` (POST/PUT) | CRUD danh mục tham chiếu |

### 3.2. Readers & Memberships (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/readers` | `Administrator`, `Librarian`, `LibraryManager` | Danh sách độc giả có search/filter/pagination |
| `GET` | `/api/readers/{id}` | `Administrator`, `Librarian`, `Reader` (chính mình) | Chi tiết độc giả, thẻ thành viên, lịch sử mượn |
| `POST` | `/api/readers` | `Administrator`, `Librarian` | Tạo hồ sơ độc giả mới |
| `PUT` | `/api/readers/{id}` | `Administrator`, `Librarian` | Cập nhật thông tin độc giả |
| `POST` | `/api/readers/{id}/memberships` | `Administrator`, `Librarian` | Cấp hoặc gia hạn thẻ `Membership` |

### 3.3. Lending, Return, Renewal & Reservation (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/loans` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Danh sách phiếu mượn (lọc theo `status`, `readerId`, `fromDate`, `toDate`) |
| `GET` | `/api/loans/{id}` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Chi tiết phiếu mượn kèm `LoanStatusHistory`, `Renewals`, `Return`, `Penalties` |
| `POST` | `/api/loans` | `Administrator`, `Librarian` | Tạo phiếu mượn (kiểm tra giới hạn mượn, thẻ còn hạn, hàng đợi đặt trước) |
| `POST` | `/api/loans/{id}/return` | `Administrator`, `Librarian` | Trả sách, cập nhật trạng thái bản sao, giữ cho reservation đầu hàng đợi nếu có, tạo penalty nếu quá hạn |
| `POST` | `/api/loans/{id}/renew` | `Administrator`, `Librarian`, `Reader` (phiếu của mình) | Gia hạn phiếu mượn (chặn nếu quá hạn hoặc có người đang đặt trước) |
| `GET` | `/api/reservations` | `Administrator`, `Librarian`, `Reader` (của mình) | Danh sách đặt trước |
| `POST` | `/api/reservations` | `Administrator`, `Librarian`, `Reader` | Đặt trước ấn phẩm vào hàng đợi FIFO |
| `DELETE` | `/api/reservations/{id}` | `Administrator`, `Librarian`, `Reader` (của mình) | Hủy đặt trước |

### 3.4. Penalties & Payments (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/penalties` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (của mình) | Danh sách tiền phạt |
| `POST` | `/api/penalties/{id}/pay` | `Administrator`, `Librarian` | Ghi nhận thanh toán (`Payment`) |
| `POST` | `/api/penalties/{id}/waive` | `Administrator`, `LibraryManager` | Miễn phạt (`Waive`) có ghi lý do |

### 3.5. XML Import / Export (TV2)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `POST` | `/api/xml/catalog/import` | `Administrator`, `Librarian` | Nhận file XML (`multipart/form-data` hoặc raw XML), validate XSD trước khi ghi DB trong transaction |
| `GET` | `/api/xml/catalog/export` | `Administrator`, `Librarian`, `LibraryManager` | Xuất danh mục sách & bản sao ra XML chuẩn XSD (`application/xml`) |

### 3.6. Dashboard, Aggregation & Reports (TV2)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/reports/dashboard` | `Administrator`, `Librarian`, `LibraryManager` | Aggregate endpoint: KPIs, monthly lending volume, availability, grouped summary table theo `fromDate`, `toDate`, `categoryId` |
| `GET` | `/api/reports/popular-titles` | `Administrator`, `Librarian`, `LibraryManager` | Top sách được mượn nhiều nhất trong khoảng thời gian |
| `GET` | `/api/reports/inactive-items` | `Administrator`, `Librarian`, `LibraryManager` | Danh sách sách/bản sao không có lượt mượn trong khoảng thời gian hoặc ngừng lưu hành |
| `GET` | `/api/reports/drill-down` | `Administrator`, `Librarian`, `LibraryManager` | Truy vấn bản ghi chi tiết theo dimension (ví dụ click vào tháng/thể loại/overdue) |
| `GET` | `/api/reports/export` | `Administrator`, `Librarian`, `LibraryManager` | Export báo cáo (`format=csv|json|xml`) |

### 3.7. Health Check (TV1 / TV2)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/health` (hoặc `/api/health`) | Public | Kiểm tra API đang chạy và kết nối được SQL Server (dùng cho CI/CD & Post-deployment check) |

---

## 4. Ví dụ JSON Request / Response

### Tạo phiếu mượn (`POST /api/loans`)

Request:
```json
{
  "readerId": 12,
  "copyId": 45,
  "note": "Mượn đọc tại nhà"
}
```

Response `201 Created`:
```json
{
  "id": 108,
  "readerId": 12,
  "copyId": 45,
  "loanDate": "2026-12-03T10:00:00Z",
  "dueDate": "2026-12-17T10:00:00Z",
  "status": "Active",
  "renewalCount": 0
}
```

### Dashboard Report (`GET /api/reports/dashboard?fromDate=2026-01-01&toDate=2026-12-31&categoryId=2`)

Response `200 OK`:
```json
{
  "kpis": {
    "activeLoans": 24,
    "overdueLoans": 3,
    "availableCopies": 185,
    "totalCopies": 220,
    "availabilityRatePercent": 84.09,
    "averageLoanDurationDays": 9.4
  },
  "monthlyLendingVolume": [
    { "month": "2026-10", "loanCount": 32 },
    { "month": "2026-11", "loanCount": 41 }
  ],
  "groupedByCategory": [
    {
      "categoryId": 2,
      "categoryName": "Computer Science",
      "totalCopies": 60,
      "availableCopies": 48,
      "loanCount": 27,
      "overdueCount": 1
    }
  ]
}
```

---

## 5. HTTP Status Codes & Error Handling chuẩn

Backend sử dụng Global Exception Middleware trả về định dạng JSON thống nhất (RFC 7807 `ProblemDetails` hoặc error envelope):

| Status Code | Ý nghĩa & Trường hợp sử dụng |
|---|---|
| `200 OK` | Truy vấn, cập nhật, trả/gia hạn/thanh toán, export thành công |
| `201 Created` | Tạo mới tài nguyên (`Book`, `Reader`, `Loan`, `Reservation`, ...) |
| `204 No Content` | Xóa thành công |
| `400 Bad Request` | Dữ liệu đầu vào sai định dạng hoặc XML không đạt XSD (kèm danh sách lỗi chi tiết dòng/cột) |
| `401 Unauthorized` | Thiếu hoặc sai JWT token |
| `403 Forbidden` | Đã đăng nhập nhưng Role không có quyền thực hiện |
| `404 Not Found` | Không tìm thấy ID tài nguyên |
| `409 Conflict` | Xung đột nghiệp vụ (ví dụ: bản sao không ở trạng thái `Available`, trùng `ISBN`/`CopyCode`, vượt giới hạn mượn, không thể gia hạn do quá hạn hoặc có người đặt trước) |
| `422 Unprocessable Entity` | Vi phạm validation nghiệp vụ phức tạp (nếu tách riêng khỏi `400`) |
| `500 Internal Server Error` | Lỗi hệ thống không mong muốn (ẩn stack trace ở Production) |

Ví dụ lỗi `400 Bad Request` khi XML không hợp lệ:
```json
{
  "status": 400,
  "title": "XML Validation Failed",
  "detail": "Tài liệu XML không hợp lệ theo XSD schema.",
  "errors": [
    {
      "line": 14,
      "column": 8,
      "message": "The 'status' attribute is invalid - The value 'Broken' is invalid according to its datatype 'CopyStatusType'."
    }
  ]
}
```
