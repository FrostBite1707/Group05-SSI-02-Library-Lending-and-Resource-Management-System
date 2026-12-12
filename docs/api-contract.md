# API Contract — SSI-02: Library Lending and Resource Management System

> **Tài liệu dùng chung cho TV1 (Backend), TV2 (Integration/Reporting) và TV3 (Frontend).**  
> Mọi thay đổi endpoint hoặc payload cần cập nhật tại đây để tránh lệch contract khi tích hợp.

---

## 1. API Conventions

- **Base URL (Local):**
  - Chạy Backend trực tiếp (`dotnet run`): theo port Kestrel trong `launchSettings.json` (ví dụ `http://localhost:5000/api` hoặc `http://localhost:5180/api`).
  - Chạy qua Docker Compose (`docker-compose.yml`): Backend ở `http://localhost:8080/api`; Web Frontend ASP.NET Core MVC gọi Backend qua `http://localhost:8080/api` (host) hoặc `http://backend:8080/api` (mạng nội bộ Docker Compose).
- **Base URL (Deployed):** Cấu hình qua biến môi trường Frontend `ApiSettings__BaseUrl` (trong `appsettings.json` hoặc environment variable).
- **Format:** `application/json; charset=utf-8` (trừ XML import dùng `multipart/form-data`, XML export dùng `application/xml; charset=utf-8` với XML declaration `encoding="utf-8"` khớp byte stream, và CSV export dùng `text/csv; charset=utf-8`).
- **Naming:** JSON property sử dụng `camelCase` đồng nhất cho **cả Controllers lẫn `ExceptionHandlingMiddleware`** (kể cả mọi object lồng trong mảng `errors[]`).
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
| `POST` | `/api/auth/login` | Public | TV1 | Đăng nhập, trả JWT token và `user` (`id, username, email, role, readerId`) |
| `POST` | `/api/auth/register` | Public | TV1 | Tự đăng ký tài khoản độc giả: **luôn gán cứng `Role = Reader`**, tự tạo `Reader` + `Membership` `Standard`, bỏ qua mọi field `role` nếu client gửi lên |
| `GET` | `/api/auth/me` | Authenticated | TV1 | Lấy thông tin user và role hiện tại |
| `GET` | `/api/users` | `Administrator` | TV1 | Danh sách tài khoản hệ thống |
| `POST` | `/api/users` | `Administrator` | TV1 | Admin tạo tài khoản cho nhân sự (`Librarian`, `LibraryManager`, `Administrator`) |
| `PUT` | `/api/users/{id}/role` | `Administrator` | TV1 | Cập nhật vai trò tài khoản |
| `PUT` | `/api/users/{id}/status` | `Administrator` | TV1 | Khóa / mở khóa tài khoản (`IsActive`) |

---

## 3. Danh sách Endpoints dự kiến (Tổng > 25 endpoints, vượt ngưỡng tối thiểu 12)

### 3.1. Catalogue & Copies (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/books` | Public / All | Tìm kiếm, lọc (`categoryId`, `publisherId`, `availableOnly`), sort, phân trang sách |
| `GET` | `/api/books/{id}` | Public / All | Chi tiết sách kèm danh sách tác giả và bản sao (`Copy`) |
| `POST` | `/api/books` | `Administrator`, `Librarian` | Tạo ấn phẩm mới (`201 Created` + `Location`; validate `ISBN` và kiểm tra tồn tại toàn bộ `authorIds`, `categoryId`, `publisherId`) |
| `PUT` | `/api/books/{id}` | `Administrator`, `Librarian` | Cập nhật ấn phẩm |
| `DELETE` | `/api/books/{id}` | `Administrator`, `Librarian` | Xóa/ngừng lưu hành ấn phẩm (chặn `409` nếu còn bản sao đang mượn hoặc giữ chỗ) |
| `GET` | `/api/books/{bookId}/copies` | Authenticated | Danh sách bản sao của một sách |
| `POST` | `/api/books/{bookId}/copies` | `Administrator`, `Librarian` | Thêm bản sao vật lý (`CopyCode`, `Status`) — trả `201 Created` + `Location` |
| `PUT` | `/api/copies/{id}/status` | `Administrator`, `Librarian` | Cập nhật trạng thái vận hành bản sao (`Available`, `Damaged`, `Lost`, `Inactive`); **chặn `409 Conflict`** nếu bản sao đang có `Loan` mở hoặc `Reservation` `ReadyForPickup`, và từ chối gán thủ công `Loaned`/`Reserved` |
| `GET` / `POST` / `PUT` / `DELETE` | `/api/authors`, `/api/publishers`, `/api/categories` | `All` (GET) / `Administrator`, `Librarian` (POST/PUT/DELETE) | CRUD danh mục tham chiếu (`POST` trả `201 Created`; `DELETE` chặn `409` nếu đang gắn với `Book`) |

### 3.2. Readers & Memberships (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/readers` | `Administrator`, `Librarian`, `LibraryManager` | Danh sách độc giả có search (`q`), sort, pagination trả chuẩn `PagedResult<ReaderDto>` |
| `GET` | `/api/readers/{id}` | `Administrator`, `Librarian`, `Reader` (chính mình -> khác ID trả `403`) | Chi tiết độc giả, thẻ thành viên, lịch sử mượn/phạt |
| `POST` | `/api/readers` | `Administrator`, `Librarian` | Tạo hồ sơ độc giả mới (`201 Created` + `Location`) |
| `PUT` | `/api/readers/{id}` | `Administrator`, `Librarian` | Cập nhật thông tin độc giả |
| `DELETE` | `/api/readers/{id}` | `Administrator`, `Librarian` | Xóa/ngừng hoạt động độc giả (chặn `409 Conflict` nếu còn `Loan` đang mở hoặc `Penalty` `Unpaid`) |
| `POST` | `/api/readers/{id}/memberships` | `Administrator`, `Librarian` | Cấp hoặc gia hạn thẻ `Membership` (`201 Created` + `Location`) |

### 3.3. Lending, Return, Renewal & Reservation (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/loans` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Danh sách phiếu mượn (lọc theo `status`, `readerId`, `fromDate`, `toDate`) |
| `GET` | `/api/loans/{id}` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Chi tiết phiếu mượn kèm `LoanStatusHistory`, `Renewals`, `Return`, `Penalties` |
| `POST` | `/api/loans` | `Administrator`, `Librarian` | Tạo phiếu mượn (`201 Created` + `Location`; kiểm tra giới hạn mượn, thẻ còn hạn, hàng đợi đặt trước, bảo vệ đồng thời bằng lock + filtered unique index -> `409 Conflict`) |
| `POST` | `/api/loans/{id}/return` | `Administrator`, `Librarian` | Trả sách, cập nhật trạng thái bản sao, giữ bản sao cho reservation đầu hàng đợi nếu có (`ReservedCopyId`), tạo penalty nếu quá hạn |
| `POST` | `/api/loans/{id}/renew` | `Administrator`, `Librarian`, `Reader` (phiếu của mình) | Gia hạn phiếu mượn — gắn tường minh `[Authorize(Roles = "Administrator,Librarian,Reader")]` + ownership (`LibraryManager` nhận `403 Forbidden`); chặn nếu quá hạn hoặc có người đang đặt trước |
| `GET` | `/api/reservations` | `Administrator`, `Librarian`, `Reader` (của mình) | Danh sách đặt trước |
| `POST` | `/api/reservations` | `Administrator`, `Librarian`, `Reader` | Đặt trước ấn phẩm vào hàng đợi FIFO (`201 Created` + `Location`; `LibraryManager` nhận `403`) |
| `DELETE` | `/api/reservations/{id}` | `Administrator`, `Librarian`, `Reader` (của mình) | Hủy đặt trước; nếu đang `ReadyForPickup`, trong cùng transaction phải chuyển `ReservedCopyId` cho `Reservation` `Pending` kế tiếp hoặc trả `Copy -> Available` |

### 3.4. Penalties & Payments (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/penalties` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (của mình) | Danh sách tiền phạt |
| `POST` | `/api/penalties/{id}/pay` | `Administrator`, `Librarian` | Ghi nhận thanh toán (`Payment`) bằng cập nhật atomic `Unpaid -> Paid` (chống thu trùng khi đồng thời -> `409 Conflict`; đề xuất full-payment-only: `paidAmount != Amount` trả `400`) |
| `POST` | `/api/penalties/{id}/waive` | `Administrator`, `LibraryManager` | Miễn phạt (`Waive`) có ghi lý do bằng cập nhật atomic `Unpaid -> Waived` |

### 3.5. XML Import / Export (TV2)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `POST` | `/api/xml/catalog/import` | `Administrator`, `Librarian` | Nhận file XML qua `multipart/form-data` (field `file`), validate XSD trước khi mở transaction (`400` nếu lỗi XSD với key `camelCase`, `409` rollback nếu trùng `CopyCode`) |
| `GET` | `/api/xml/catalog/export` | `Administrator`, `Librarian`, `LibraryManager` | Xuất danh mục sách & bản sao ra XML chuẩn XSD (`application/xml; charset=utf-8`, XML declaration `utf-8` khớp byte stream thực tế) |

### 3.6. Dashboard, Aggregation & Reports (TV2)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/reports/dashboard` | `Administrator`, `Librarian`, `LibraryManager` | Aggregate endpoint: Snapshot KPIs (`activeLoans`, `overdueLoans`, `availableCopies`, `activeInventoryCopies`, `availabilityRatePercent`), `averageLoanDurationDays`, `monthlyLendingVolume`, `groupedByCategory` theo `fromDate`, `toDate`, `categoryId` |
| `GET` | `/api/reports/popular-titles` | `Administrator`, `Librarian`, `LibraryManager` | Top sách được mượn nhiều nhất trong khoảng thời gian (`top` mặc định `5`) |
| `GET` | `/api/reports/inactive-items` | `Administrator`, `Librarian`, `LibraryManager` | Danh sách sách (Book-level) có `loansInPeriod == 0` hoặc có bản sao `Inactive`/`Lost`/`Damaged` |
| `GET` | `/api/reports/drill-down` | `Administrator`, `Librarian`, `LibraryManager` | Truy vấn `LoanDto[]` chi tiết theo `dimension=active\|overdue\|returned\|category\|month\|book` và `value` (nhánh `month` luôn giao với `[fromDate, toDate]` và `categoryId`; `returned` phục vụ `Average Loan Duration`; `Availability` xem phân rã bản sao) |
| `GET` | `/api/reports/export` | `Administrator`, `Librarian`, `LibraryManager` | Export báo cáo (`format=csv\|json\|xml`) |

> **Quy ước chung cho `/api/reports/*`:** Mặc định 6 tháng gần nhất; nếu `fromDate > toDate`, Backend **bắt buộc trả `400 Bad Request`**.

### 3.7. Health Check (TV1 / TV2)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/health` (hoặc `/api/health`) | Public | Kiểm tra API đang chạy và kết nối được SQL Server (dùng cho CI/CD & Post-deployment check) |

---

## 4. JSON Request / Response Contracts Chuẩn

### Auth (`POST /api/auth/login` & `POST /api/auth/register`)
- `POST /api/auth/login` Request: `{ "username": "librarian", "password": "Password123!" }`
- `POST /api/auth/register` Request: `{ "username": "reader3", "email": "r3@lib.local", "password": "Password123!", "fullName": "Le Van C", "phone": "0901234567" }`
- Auth Response (`200` / `201`):
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "user": { "id": 2, "username": "librarian", "email": "librarian@library.local", "role": "Librarian", "readerId": null }
}
```

### Books, Copies & Readers (TV1)
- `POST/PUT /api/books` Request: `{ "isbn": "978-0132350884", "title": "Clean Code", "publicationYear": 2008, "categoryId": 1, "publisherId": 1, "authorIds": [1] }`
  - **Validation bắt buộc:** Kiểm tra `isbn` đúng định dạng & độ dài ISBN-10/13 (khớp regex trong [integration.md](integration.md)), `authorIds` không rỗng, và xác minh **toàn bộ** `authorIds`, `categoryId`, `publisherId` tồn tại trong Database trước khi lưu (không tồn tại -> trả `400 Bad Request`, tuyệt đối không bỏ qua âm thầm).
- `POST /api/books/{bookId}/copies` Request: `{ "copyCode": "CP-CC-004", "status": "Available" }`
- `PUT /api/copies/{id}/status` Request: `{ "status": "Damaged" }` *(từ chối `409 Conflict` nếu bản sao đang có `Loan` mở hoặc giữ chỗ `ReadyForPickup`; từ chối `400` nếu cố gán `Loaned`/`Reserved`)*
- `POST/PUT /api/readers` Request: `{ "readerCode": "RD-004", "fullName": "Pham Thi D", "email": "d@lib.local", "phone": "0909000111", "tier": "Standard" }`
- `POST /api/readers/{id}/memberships` Request: `{ "tier": "Premium", "durationMonths": 12, "maxBorrowLimit": 8 }`
- **Giới hạn độ dài Request DTO (chống lỗi SQL truncation `500`):** Mọi Request DTO phải khai báo `[Required]`, `[MaxLength]`/`[StringLength]`, `[Range]` khớp độ dài cột Entity (`Book.ISBN`: 10–17, `Book.Title`: <= 255, `Copy.CopyCode`: 3–50, `Reader.ReaderCode`: <= 30, `Reader.FullName`: <= 150, `Reader.Email`: <= 120, `Reader.Phone`: <= 20, `WaiveReason`: <= 500) để dữ liệu quá dài luôn trả `400 Bad Request`.

### Lending, Return, Reservation & Penalties (TV1)
- `POST /api/loans` Request: `{ "readerId": 12, "copyId": 45, "note": "Mượn đọc tại nhà" }`
- `POST /api/loans` Response `201 Created`:
```json
{
  "id": 108,
  "readerId": 12,
  "readerName": "Nguyen Minh Anh",
  "copyId": 45,
  "copyCode": "CP-CC-002",
  "bookId": 1,
  "bookTitle": "Clean Code",
  "loanDate": "2026-12-03T10:00:00Z",
  "dueDate": "2026-12-17T10:00:00Z",
  "returnDate": null,
  "status": "Active",
  "renewalCount": 0
}
```
- `POST /api/loans/{id}/return` Request: `{ "conditionNote": "Good" }` -> Response `200`: `{ "message": "...", "copyStatus": "Available", "penaltyId": null, "penaltyAmount": 0 }`
- `POST /api/reservations` Request: `{ "readerId": 12, "bookId": 1 }` *(nếu role là `Reader`, Backend lấy `readerId` từ JWT claim để đảm bảo ownership)*
- `POST /api/penalties/{id}/pay` Request: `{ "paidAmount": 15000, "method": "Cash" }`
- `POST /api/penalties/{id}/waive` Request: `{ "reason": "Miễn phạt lần đầu" }`

### XML Import (`POST /api/xml/catalog/import`, `multipart/form-data` field `file`)
- Response `200 OK`:
```json
{
  "publicationsProcessed": 2,
  "booksCreated": 2,
  "copiesCreated": 3,
  "message": "Import thành công 2 ấn phẩm (2 sách mới, 3 bản sao mới)."
}
```

### Dashboard & Reports (`GET /api/reports/*`)
- `GET /api/reports/dashboard?fromDate=2026-06-01&toDate=2026-12-31&categoryId=2` Response `200 OK`:
```json
{
  "kpis": {
    "activeLoans": 24,
    "overdueLoans": 3,
    "availableCopies": 185,
    "activeInventoryCopies": 220,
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
      "categoryName": "Software Engineering",
      "totalCopies": 60,
      "availableCopies": 48,
      "loanCount": 27,
      "overdueCount": 1
    }
  ]
}
```
- `GET /api/reports/popular-titles?top=5`: `[ { "bookId": 1, "isbn": "978-0132350884", "title": "Clean Code", "categoryName": "Software Engineering", "borrowCount": 12 } ]`
- `GET /api/reports/inactive-items`: `[ { "bookId": 8, "isbn": "978-0262033848", "title": "...", "categoryName": "...", "totalCopies": 2, "inactiveOrLostCopies": 1, "loansInPeriod": 0 } ]`
- `GET /api/reports/drill-down?dimension=overdue&value=&fromDate=...&toDate=...`: trả mảng `LoanDto[]`.

---

## 5. HTTP Status Codes & Error Envelope thống nhất

Backend sử dụng Global Exception Middleware trả về **một JSON Error Envelope duy nhất** (`{ status, title, detail, errors? }`) cho mọi lỗi:
- **Bắt buộc `camelCase` ở middleware:** `ExceptionHandlingMiddleware` phải cấu hình `JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }` (đồng bộ với MVC Controllers) để mọi property — kể cả các phần tử bên trong mảng `errors[]` (`line`, `column`, `severity`, `message`) — luôn xuất ra ở dạng `camelCase`.
- **Tạo mới & Xung đột & Che lỗi `500`:** Mọi endpoint `POST` tạo tài nguyên trả `201 Created` kèm `Location` header; mọi xung đột đồng thời hoặc vi phạm unique index SQL (`2601`/`2627`) trả `409 Conflict`; lỗi `500 Internal Server Error` chỉ log chi tiết phía server và trả thông điệp chung an toàn ở `detail`, tuyệt đối **không rò rỉ `ex.Message`, câu lệnh SQL hay stack trace**.

| Status Code | Ý nghĩa & Trường hợp sử dụng |
|---|---|
| `200 OK` | Truy vấn, cập nhật, trả/gia hạn/thanh toán/miễn phạt, XML import, export thành công |
| `201 Created` | Tạo mới tài nguyên (`Book`, `Copy`, `Author`, `Publisher`, `Category`, `Reader`, `Membership`, `Loan`, `Reservation`, ...) kèm `Location` header |
| `204 No Content` | Xóa / hủy thành công |
| `400 Bad Request` | Dữ liệu đầu vào sai định dạng/validation DTO hoặc XML không đạt XSD (kèm `errors` dòng/cột) |
| `401 Unauthorized` | Thiếu hoặc sai JWT token |
| `403 Forbidden` | Đã đăng nhập nhưng Role không có quyền hoặc `Reader` truy cập tài nguyên của người khác |
| `404 Not Found` | Không tìm thấy ID tài nguyên |
| `409 Conflict` | Xung đột nghiệp vụ (trùng `ISBN`/`CopyCode`/`ReaderCode`, bản sao không `Available`, vượt giới hạn mượn, chặn gia hạn do quá hạn hoặc có người đặt trước, phạt đã đóng) |
| `500 Internal Server Error` | Lỗi hệ thống không mong muốn (ẩn stack trace ở Production) |

Ví dụ lỗi `400 Bad Request` khi XML không hợp lệ:
```json
{
  "status": 400,
  "title": "XML Validation Failed",
  "detail": "Tài liệu XML không hợp lệ theo XSD schema (Database chưa bị thay đổi).",
  "errors": [
    {
      "line": 14,
      "column": 8,
      "severity": "Error",
      "message": "The 'status' attribute is invalid - The value 'Broken' is invalid according to its datatype 'CopyStatusType'."
    }
  ]
}
```
