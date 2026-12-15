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
- **Pagination & Query Params chuẩn (đã triển khai trên TV2 Reports/XML vs TV1 Core):**
  - Hợp đồng mục tiêu cho TV3 Frontend: `page` (mặc định `1`, >= 1), `pageSize` (mặc định `10`, tối đa `100`), `q`, `sortBy`, `sortDir`.
  - *(Lưu ý thực tế trên `main`)*: Xem chi tiết các chênh lệch contract giữa TV1 Backend và TV3 Frontend (như 0-based `page=0`/`size=20` và `PagedResponse<T>`) tại [Mục 5.1](#51-ghi-nhận-chênh-lệch-contract-tv1-backend---tv3-frontend-trên-main-ngoài-phạm-vi-tv2).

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
| `POST` | `/api/auth/register` | Public | TV1 (+TV2 glue) | Tự đăng ký tài khoản độc giả (`READER`), trả `LoginResponse` kèm alias tương thích TV3 |
| `GET` | `/api/auth/me` | Authenticated | TV1 (+TV2 glue) | Lấy `UserResponse` hiện tại (bao gồm `readerId`) |
| `GET` | `/api/users` | `ADMINISTRATOR` | TV1 | Danh sách tài khoản hệ thống |
| `POST` | `/api/users` | `ADMINISTRATOR` | TV1 | Admin tạo tài khoản cho nhân sự |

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

### 5.1. Ghi nhận chênh lệch Contract TV1 Backend <-> TV3 Frontend trên `main` (Ngoài phạm vi TV2)

Sau khi PR #5 (`backend`) và PR #6 (`feat/tv3-mvc-setup`) được merge vào `main`, phần tích hợp của TV2 đã đồng bộ hoàn toàn các điểm thuộc phạm vi TV2 (`/api/*` prefix qua `ApiRoutePrefixConvention`, `/health` & `/api/health`, `/api/xml/catalog/*`, `/api/reports/*` kèm `ReportDrillDownLoanDto` khớp `LoanDto`, alias `LoginResponse`/`UserResponse`/`CategoryResponse.Id`, và `DashboardController.LoadCategoriesAsync` hỗ trợ cả `PagedResult` và `List`).

Tuy nhiên, theo quy tắc sở hữu `AGENTS.md` (TV2 không sửa đè code nghiệp vụ lõi của TV1 hoặc tính năng MVC của TV3), các chênh lệch contract liên nhóm dưới đây vẫn tồn tại trên `main` và cần TV1 + TV3 phối hợp thống nhất:

| Hạng mục | TV1 Backend (`src/Backend/LibraryManagement/`) | TV3 Frontend (`src/Frontend/LibraryManagement.Web/`) | Tác động hiện tại |
|---|---|---|---|
| **Pagination & List Envelope** | Dùng `page` **0-based** (`0`), `size` (`20`), trả `PagedResponse<T>` (`{ items, page, size, totalItems, totalPages }`) trên `GET /api/categories`, `/api/publishers`, `/api/authors`, `/api/loans`, `/api/reservations`, `/api/penalties` | Dùng `page` **1-based** (`1`), `pageSize` (`10`), và deserialize **raw `List<T>`** trên 6 endpoint list đó | 6 màn hình danh sách trên MVC có thể lỗi JSON deserialization (trừ `DashboardController` đã được TV2 patch hỗ trợ cả 2 định dạng cho `/api/categories`) |
| **Auth Register & Users** | `POST /api/auth/register` tạo `User` + `Reader` **không** tạo `Membership` và yêu cầu `PasswordComplexity` (>=8 ký tự + hoa/thường/số/ký tự đặc biệt); `UsersController` chưa có `PUT /api/users/{id}/role` & `/status` | Form đăng ký cho phép mật khẩu tối thiểu 6 ký tự; giả định có `Membership` sau khi đăng ký | Đăng ký mật khẩu 6–7 ký tự nhận `400`; user tự đăng ký chưa mượn được sách nếu chưa cấp membership |
| **Books & Authors** | `BookListItemResponse`/`BookResponse` dùng `bookId`, nested `AuthorResponse[]`, `[Isbn13]` (13 số không gạch nối + checksum), `sort=title\|year\|popularity`; `AuthorResponse` dùng `fullName` (`CreateAuthorRequest.FullName`) | `BookSummaryDto`/`BookDetailDto` dùng `id`, `authors: List<string>`, cho phép ISBN-10/13 có gạch nối, gửi `sortBy`/`sortDir`; `AuthorDto` dùng `name` (`POST /api/authors` gửi `{ name }`) | Lỗi `id == 0` hoặc mismatch `Authors`/`Name` và `400` khi gửi ISBN có gạch nối hoặc `{ name }` |
| **Readers & Memberships** | `ReaderResponse` dùng `readerId`, `cardNumber`, `currentMembership`; `POST /api/readers` & `POST /api/readers/{id}/memberships` yêu cầu `membershipTypeId` | `ReaderDto`/`ReaderDetailDto` dùng `id`, `readerCode`, `memberships`; gửi `tier`, `durationMonths`, `maxBorrowLimit` | `POST /api/readers` và `POST /api/readers/{id}/memberships` từ UI trả `400` do thiếu `membershipTypeId` |
| **Loans & Returns** | `GET /api/loans` lọc `status=ACTIVE\|RETURNED\|LOST`, `loanFrom`/`loanTo`; `POST /api/loans` yêu cầu `copyCode`; `POST /api/loans/{id}/return` yêu cầu `conditionOnReturn` (`GOOD\|DAMAGED\|LOST`); `LoanResponse` chưa có `statusHistory` | Lọc `Active\|Renewed\|Overdue\|Returned`, gửi `fromDate`/`toDate`; `Create` gửi `copyId`; `Return` gửi `conditionNote`; `LoanDetailDto` đọc `statusHistory` | Lọc `Renewed`/`Overdue`, tạo phiếu hoặc trả sách từ UI Loans bị `400` |
| **Penalties & Payments** | Endpoint thu tiền là `POST /api/penalties/{penaltyId}/payments` (`{ amount, paymentMethod }`); có trạng thái `PARTIALLY_PAID`; `Waive` `Reason` dài `5..255` ký tự | Gọi `POST /api/penalties/{id}/pay` (`{ paidAmount, method }`); lọc `Unpaid\|Paid\|Waived`; `Waive` `1..500` ký tự | `POST /api/penalties/{id}/pay` từ UI nhận `404 Not Found`; `Waive` `<5` ký tự nhận `400` |
