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
- **Pagination & Query Params chuẩn (đã thống nhất giữa TV1 Backend, TV2 Reports/XML và TV3 Frontend):**
  - Hợp đồng thống nhất: `page` **1-based** (mặc định `1`, truyền `0` được chuẩn hóa về `1`), `pageSize` / `size` (mặc định `20`, tối đa `100`), `q`, `sortBy` / `sort`, `sortDir`.
  - Response trả chuẩn `PagedResponse<T>` gồm `{ items, page, pageSize, size, totalItems, totalPages }` trên tất cả danh sách (`books`, `authors`, `publishers`, `categories`, `readers`, `loans`, `reservations`, `penalties`, `users`). Xem chi tiết đồng bộ tại [Mục 5.1](#51-đồng-bộ-contract-tv1-backend---tv3-frontend-resolved-trên-featcomplete-ssi02).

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

- **Prefix `/api` tự động (`ApiRoutePrefixConvention`):** Trên `main`, các controllers của TV1 khai báo route gốc (`[Route("auth")]`, `[Route("books")]`, ...) và được `ApiRoutePrefixConvention` trong `Program.cs` tự động gắn tiền tố `api/` khi khởi động để khớp `ApiSettings:BaseUrl = http://.../api` của Frontend; riêng `XmlCatalogController` (`api/xml/catalog`) và `ReportsController` (`api/reports`) khai báo trực tiếp `/api/...`.
- Cơ chế: **JWT Bearer Token** truyền trong header `Authorization: Bearer <token>` (kèm `OnTokenValidated` kiểm tra `IsActive` & `RoleName` trong DB).
- 4 Roles chuẩn: DB/Backend dùng `ADMINISTRATOR`, `LIBRARIAN`, `READER`, `LIBRARY_MANAGER`; Frontend `AuthService.NormalizeRole` ánh xạ sang `Administrator`, `Librarian`, `Reader`, `LibraryManager`.

| Method | Endpoint | Roles | Owner | Mô tả |
|---|---|---|---|---|
| `POST` | `/api/auth/login` | Public | TV1 (+TV2 glue) | Đăng nhập, trả cả trường TV1 (`accessToken`, `user.userId`, `user.roleName`) lẫn alias tương thích TV3 (`token`, `user.id`, `user.role`, `user.readerId`) |
| `POST` | `/api/auth/register` | Public | TV1 (+TV2 glue) | Tự đăng ký tài khoản độc giả (`READER`), tự động tạo `Reader` + `Membership` `Standard` (`ACTIVE`, 1 năm) trong cùng transaction, trả `201 Created` (`LoginResponse` kèm alias tương thích TV3). Mật khẩu >= 8 ký tự gồm hoa/thường/số/ký tự đặc biệt. |
| `GET` | `/api/auth/me` | Authenticated | TV1 (+TV2 glue) | Lấy `UserResponse` hiện tại (bao gồm `readerId`) |
| `GET` | `/api/users` | `ADMINISTRATOR`, `LIBRARY_MANAGER` | TV1 | Danh sách tài khoản hệ thống (`PagedResponse<UserResponse>`) |
| `POST` | `/api/users` | `ADMINISTRATOR` | TV1 | Admin tạo tài khoản cho nhân sự (`201 Created`) |
| `PUT` | `/api/users/{id}/role` | `ADMINISTRATOR` | TV1 | Admin đổi vai trò tài khoản (nhận `roleName` hoặc `role`); chặn tự hạ quyền chính mình (`409 Conflict`) |
| `PUT` | `/api/users/{id}/status` | `ADMINISTRATOR` | TV1 | Admin kích hoạt/vô hiệu hóa tài khoản (`{ isActive }`); chặn tự vô hiệu hóa chính mình (`409 Conflict`) |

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
| `GET` | `/api/loans` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Danh sách phiếu mượn (`PagedResponse<LoanResponse>`, lọc theo `status=ACTIVE\|RENEWED\|OVERDUE\|RETURNED\|LOST`, `readerId`, `fromDate`/`loanFrom`, `toDate`/`loanTo`) |
| `GET` | `/api/loans/{id}` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Chi tiết phiếu mượn kèm `statusHistory[]` (`LoanStatusHistory`), `renewals`, `return`, `penalties` |
| `GET` | `/api/loans/{id}/history` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (chỉ của mình) | Lịch sử chuyển trạng thái (`LoanStatusHistory[]`: `ACTIVE -> RENEWED -> OVERDUE -> RETURNED/LOST`) sắp xếp theo `changedAt`, có kiểm tra ownership cho `Reader` (`403`) |
| `POST` | `/api/loans` | `Administrator`, `Librarian` | Tạo phiếu mượn (`201 Created` + `Location`, nhận `copyCode` hoặc `copyId`; bảo vệ đồng thời trong transaction bằng SQL Server `WITH (UPDLOCK, HOLDLOCK)` trên `readers` + atomic conditional `ExecuteUpdateAsync` trên `copies` + filtered unique index -> `409 Conflict`) |
| `POST` | `/api/loans/{id}/return` | `Administrator`, `Librarian` | Trả sách (nhận tùy chọn `conditionOnReturn`/`conditionNote`/`notes`, mặc định `GOOD`), cập nhật atomic chống trả trùng (`409`), ghi `LoanStatusHistory` (`OVERDUE` nếu trễ rồi `RETURNED`/`LOST`), giữ bản sao cho reservation đầu hàng đợi nếu có, tạo penalty nếu quá hạn/hư hỏng/mất |
| `POST` | `/api/loans/{id}/renew` | `Administrator`, `Librarian`, `Reader` (phiếu của mình) | Gia hạn phiếu mượn — gắn tường minh `[Authorize(Roles = "Administrator,Librarian,Reader")]` + ownership (`LibraryManager` nhận `403 Forbidden`); chặn nếu quá hạn hoặc có người đang đặt trước |
| `GET` | `/api/reservations` | `Administrator`, `Librarian`, `Reader` (của mình) | Danh sách đặt trước |
| `POST` | `/api/reservations` | `Administrator`, `Librarian`, `Reader` | Đặt trước ấn phẩm vào hàng đợi FIFO (`201 Created` + `Location`; `LibraryManager` nhận `403`) |
| `DELETE` | `/api/reservations/{id}` | `Administrator`, `Librarian`, `Reader` (của mình) | Hủy đặt trước; nếu đang `ReadyForPickup`, trong cùng transaction phải chuyển `ReservedCopyId` cho `Reservation` `Pending` kế tiếp hoặc trả `Copy -> Available` |

### 3.4. Penalties & Payments (TV1)

| Method | Endpoint | Roles | Mô tả |
|---|---|---|---|
| `GET` | `/api/penalties` | `Administrator`, `Librarian`, `LibraryManager`, `Reader` (của mình) | Danh sách tiền phạt (`PagedResponse<PenaltyResponse>`, hỗ trợ lọc `UNPAID\|PARTIALLY_PAID\|PAID\|WAIVED`) |
| `POST` | `/api/penalties/{id}/pay` *(và `/payments`)* | `Administrator`, `Librarian` | Ghi nhận thanh toán (`Payment`, nhận `amount`/`paidAmount` + `paymentMethod`/`method`) trong transaction với row lock (`UPDLOCK, HOLDLOCK`) / atomic conditional update (chống thu trùng khi đồng thời -> `409 Conflict`, hỗ trợ thanh toán từng phần `PARTIALLY_PAID` và tất toán `PAID`) |
| `POST` | `/api/penalties/{id}/waive` | `Administrator`, `LibraryManager` | Miễn phạt (`Waive`) có ghi lý do (`reason` 1–255 ký tự) bằng cập nhật atomic (`Unpaid`/`PartiallyPaid` -> `Waived`) |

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
| `GET` | `/health` và `/api/health` | Public | Kiểm tra API đang chạy và kết nối được SQL Server (`CanConnectAsync()` -> `200 Healthy` / `503 Unhealthy`) |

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
- `GET /api/reports/drill-down?dimension=overdue&value=&fromDate=...&toDate=...`: trả mảng `ReportDrillDownLoanDto[]` phẳng khớp với `LoanDto` của TV3 (`id`, `readerId`, `readerName`, `copyId`, `copyCode`, `bookId`, `bookTitle`, `loanDate`, `dueDate`, `returnDate`, `status` [`Overdue` | `Active` | `Returned` | `Lost`], `renewalCount`).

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

Ví dụ lỗi `400 Bad Request` khi XML không hợp lệ (`XmlValidationErrorResponse`):
```json
{
  "timestamp": "2026-12-15T10:00:00Z",
  "status": 400,
  "title": "XML Validation Failed",
  "code": "XML_VALIDATION_FAILED",
  "detail": "XML document failed XSD schema validation (no database changes were made).",
  "message": "XML document failed XSD schema validation (no database changes were made).",
  "path": "/api/xml/catalog/import",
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

---

### 5.1. Đồng bộ Contract TV1 Backend <-> TV3 Frontend (`RESOLVED` trên `feat/complete-ssi02`)

Toàn bộ 6 nhóm chênh lệch contract trước đây giữa TV1 Backend (`src/Backend/LibraryManagement/`) và TV3 Frontend (`src/Frontend/LibraryManagement.Web/`) đã được **giải quyết và kiểm chứng E2E** (45/45 xUnit tests, 27/27 Live API/RBAC/Concurrency/XML tests, và Playwright Desktop `1440x900` + Mobile `390x844` E2E):

| Hạng mục | Trạng thái | Chi tiết đồng bộ Backend & Frontend |
|---|---|---|
| **1. Pagination & List Envelope** | `RESOLVED` | Backend chuyển sang `page` **1-based** (mặc định `1`, `0` -> `1`), hỗ trợ cả `pageSize` & `size`, trả `PagedResponse<T>` có đủ `pageSize` và `size`. Frontend `ApiClient.GetPagedAsync<T>` deserialize `PagedResponse<T>` (kèm fallback raw array) cho tất cả 7 màn hình danh sách (`Books`, `CatalogMeta`, `Readers`, `Loans`, `Reservations`, `Penalties`, `Users`). |
| **2. Auth Register, 401 & Admin Users** | `RESOLVED` | `POST /api/auth/register` tự động tạo `Membership` `Standard` (`ACTIVE`, 1 năm) trong cùng transaction và thống nhất quy tắc mật khẩu phức tạp (>= 8 ký tự, hoa/thường/số/ký tự đặc biệt) trên cả BE & FE. Bổ sung `PUT /api/users/{id}/role` và `PUT /api/users/{id}/status` (chặn tự hạ quyền/tự khóa `409 Conflict`) kèm màn hình `UsersController` cho `Administrator`. Sửa `UnauthorizedApiException` trên FE để `401` luôn xóa session và chuyển hướng `/Account/Login`. |
| **3. Books, Authors & Copies** | `RESOLVED` | Backend hỗ trợ ISBN-13 có hoặc không gạch nối (tự chuẩn hóa + kiểm tra checksum), hỗ trợ `sortBy`/`sortDir` + `sort`, chấp nhận `{ fullName }` hoặc `{ name }` khi tạo Author, trả `BookResponse.Copies` & flat aliases, hỗ trợ `PUT`/`PATCH /api/copies/{id}/status`. Frontend tách `BookDetailDto` khỏi `BookSummaryDto` để deserialize `AuthorDto[]` + nested `Category`/`Publisher` và gửi `{ fullName }` / ISBN chuẩn hóa. |
| **4. Readers & Memberships** | `RESOLVED` | Backend chấp nhận `membershipTypeId` hoặc `tier` (`Standard`/`Student`/`Premium`), `readerCode`/`durationMonths` tùy chọn, `POST /api/readers/{id}/memberships` trả `201 Created`, trả đầy đủ `memberships[]`. Frontend đồng bộ `ReaderDto`/`ReaderDetailDto`/`MembershipDto` (`readerId`, `cardNumber`, `currentMembership`, `memberships`) và thêm hạng `Student`. |
| **5. Loans, Returns & `LoanStatusHistory`** | `RESOLVED` | Backend bổ sung entity `LoanStatusHistory` + migration `20261215131832_AddLoanStatusHistory`, trả `statusHistory[]` trong `LoanResponse` và thêm `GET /api/loans/{id}/history`; `GET /api/loans` hỗ trợ `fromDate`/`toDate` & `status=ACTIVE\|RENEWED\|OVERDUE\|RETURNED\|LOST`; `POST /api/loans` nhận `copyCode` hoặc `copyId`; `POST /api/loans/{id}/return` nhận `conditionOnReturn`/`conditionNote`/`notes` (mặc định `GOOD`). Đồng thời hardening concurrency (`UPDLOCK, HOLDLOCK` + atomic `ExecuteUpdateAsync`). Frontend đồng bộ toàn bộ filter, form trả sách và timeline `StatusHistory`. |
| **6. Penalties & Payments** | `RESOLVED` | Backend mở alias `POST /api/penalties/{id}/pay` song song với `/payments` (nhận `amount`/`paidAmount` & `paymentMethod`/`method`), bảo vệ chống thu trùng bằng row lock/atomic update (`409 Conflict`), mở rộng `Waive` `reason` `1..255` ký tự. Frontend đồng bộ `PARTIALLY_PAID` (hiển thị số dư còn lại) và validation `Waive` `1..255` ký tự. |
