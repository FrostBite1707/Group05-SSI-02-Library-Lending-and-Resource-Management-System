# Kiến trúc Hệ thống — SSI-02: Library Lending and Resource Management System

> **Mục tiêu thiết kế:** Đơn giản, rõ ràng, dễ phát triển song song cho nhóm 4 sinh viên, đáp ứng đầy đủ yêu cầu tích hợp (REST/JSON, XML/XSD, Aggregation, Deployment). Không áp dụng Microservices, Kubernetes, Redis, Kafka, CQRS hay multi-layer abstraction dư thừa.

---

## 1. Technology Stack

| Thành phần | Công nghệ sử dụng | Ghi chú / Trạng thái quyết định |
|---|---|---|
| **Backend API** | ASP.NET Core Web API (.NET 8 LTS đề xuất) | Đã thống nhất ASP.NET Core Web API; phiên bản .NET 8 LTS chờ TV1 xác nhận |
| **ORM** | Entity Framework Core 8 | Sử dụng Code-First Migrations (`dotnet ef migrations add` / `MigrateAsync`); không dùng `EnsureCreated()` |
| **Database** | Microsoft SQL Server 2022 (`2022-CU16-ubuntu-22.04`) | Chạy qua Docker Compose cho local & CI |
| **Frontend** | React + TypeScript + Vite (đề xuất) | Đề xuất đơn giản, dễ deploy Cloudflare Pages / Vercel; chờ TV3 xác nhận |
| **API Integration** | RESTful API + JSON + Swagger/OpenAPI | `Swashbuckle.AspNetCore` |
| **XML Integration** | `System.Xml.Schema` (`XmlSchemaSet`, `XmlReader`) | Validate XSD trước khi mở/commit transaction DB |
| **Authentication** | JWT Bearer + Role-Based Authorization | 4 roles: `Administrator`, `Librarian`, `Reader`, `LibraryManager` |
| **Container & CI/CD** | Docker, Docker Compose, GitHub Actions | Không dùng Kubernetes hay Terraform |
| **Hosting** | Backend+DB: Render/Railway/Azure/VPS; Frontend: Cloudflare Pages / Vercel | Chờ nhóm thống nhất tài khoản hosting miễn phí phù hợp |

---

## 2. Kiến trúc tổng thể (Architecture Diagram)

```mermaid
flowchart LR
    User["Người dùng\n(Admin / Librarian / Reader / Manager)"] --> FE["Deployed Web Frontend\n(React / Vite SPA)"]
    FE -- "HTTPS REST + JSON\nJWT Bearer Token" --> API["Deployed ASP.NET Core Web API\n(Controllers -> Services -> DbContext)"]
    FE -- "Upload XML / Download XML, CSV" --> API
    API -- "EF Core / SQL" --> DB[("Microsoft SQL Server 2022")]
    API -- "XmlSchemaSet" --> XSD["XSD Validator\n(library-catalog.xsd)"]
    API -- "Swagger / OpenAPI" --> Docs["Swagger UI (/swagger)"]
```

---

## 3. Cấu trúc Backend đề xuất (Đơn giản, không overengineering)

Ưu tiên một project ASP.NET Core Web API duy nhất (`src/Backend/LibraryManagement.Api/`) kèm một test project (`tests/LibraryManagement.Tests/`), không tách thành nhiều Class Library/Clean Architecture layers phức tạp:

```text
src/Backend/LibraryManagement.Api/
├── Controllers/        # Nhận HTTP request, validate model, trả HTTP status codes (TV1 & TV2)
├── Services/           # Business logic, XML/XSD service, Report aggregation service (TV1 & TV2)
├── Models/             # EF Core Entities (TV1 sở hữu hoàn toàn)
├── DTOs/               # Request/Response DTOs (dùng chung theo api-contract.md)
├── Data/               # LibraryDbContext, EF Core Configurations, SeedData (TV1 sở hữu)
├── Migrations/         # EF Core Migrations (TV1)
├── Middleware/         # Global Exception Handling middleware (ProblemDetails)
├── Schemas/            # File XSD (library-catalog.xsd) dùng cho XML validation (TV2)
├── Program.cs          # DI, JWT Auth, Swagger, CORS, Middleware registration
└── appsettings.json    # Config đọc từ environment variables / connection strings
```

> **Nguyên tắc sở hữu:** TV1 sở hữu `Models/`, `Data/LibraryDbContext.cs`, và `Migrations/`. TV2 sử dụng lại trực tiếp `LibraryDbContext` và các Entity của TV1 để viết `XmlCatalogService` và `ReportService`, tuyệt đối không tạo thêm `DbContext` hay Entity trùng lặp.

---

## 4. Phân công trách nhiệm 4 thành viên (Single Primary Owner)

| Thành viên | Vai trò | Phạm vi sở hữu chính |
|---|---|---|
| **TV1** | Backend & Database Lead | Khởi tạo ASP.NET Core Web API, ERD & Schema, Entities, `DbContext`, Migrations, Auth/RBAC, CRUD APIs, Search/Filter/Sort/Pagination, Lending/Return/Renewal/Reservation, Overdue/Penalty/Payment, Status History, phối hợp Seed Data |
| **TV2** | Integration, Data & DevOps | Repo setup, Docker Compose & SQL Server, Environment config, CI/CD, XML/XSD schema & samples, XML Import/Export APIs (transaction-safe), Data Aggregation & Reporting APIs, Report Export, hỗ trợ FE–BE integration, Deploy Backend & DB |
| **TV3** | Frontend Lead | Khởi tạo Web Frontend, Auth UI, Role-based navigation, các màn hình nghiệp vụ, Client-side validation, tích hợp REST APIs, XML Import/Export UI, Dashboard (KPIs, Charts, Filters, Drill-down, Export UI), Deploy Frontend |
| **TV4** | QA, AI Docs & Report Lead | Test Plan, API testing, Boundary testing, Business rule testing, XML/XSD testing, Report verification, E2E testing, quản lý `AI-Usage/`, Final Report (20–30 trang), Presentation Slides, Demo Video (7–10 phút), Contribution table & checklist |

---

## 5. Use Case Diagram

```mermaid
flowchart LR
    Admin["Administrator"]
    Lib["Librarian"]
    Reader["Reader"]
    Mgr["Library Manager"]

    subgraph System["Library Lending and Resource Management System (SSI-02)"]
        UC1(["Quản lý Users & Phân quyền"])
        UC2(["Quản lý Book, Author, Publisher, Category, Copy"])
        UC3(["Quản lý Reader & Membership"])
        UC4(["Tìm kiếm sách & Đặt trước (Reservation)"])
        UC5(["Lập phiếu mượn & Trả sách (Loan/Return)"])
        UC5b(["Xem lịch sử & Gia hạn (View/Renew Loan)"])
        UC6(["Quản lý Phạt & Thanh toán (Penalty/Payment)"])
        UC7(["Miễn phạt (Waive Penalty)"])
        UC8(["Import / Export XML + Validate XSD"])
        UC9(["Xem Dashboard, Thống kê, Drill-down & Export Báo cáo"])
    end

    Admin --> UC1
    Admin --> UC2
    Admin --> UC9

    Lib --> UC2
    Lib --> UC3
    Lib --> UC5
    Lib --> UC5b
    Lib --> UC6
    Lib --> UC8

    Reader --> UC4
    Reader --> UC5b

    Mgr --> UC7
    Mgr --> UC9
```

---

## 6. ERD Đề xuất (TV1 xác nhận chính thức ở Phase 2)

```mermaid
erDiagram
    User ||--o| Reader : "links to"
    Category ||--o{ Book : "classifies"
    Publisher ||--o{ Book : "publishes"
    Book ||--o{ BookAuthor : "written by"
    Author ||--o{ BookAuthor : "writes"
    Book ||--o{ Copy : "has physical"
    Book ||--o{ Reservation : "reserved via"
    Reader ||--o{ Membership : "holds"
    Reader ||--o{ Reservation : "places"
    Reader ||--o{ Loan : "borrows"
    Copy ||--o{ Loan : "lent in"
    Copy ||--o{ Reservation : "held for"
    Loan ||--o| Return : "closed by"
    Loan ||--o{ Renewal : "extended by"
    Loan ||--o{ LoanStatusHistory : "tracks"
    Loan ||--o{ Penalty : "incurs"
    Reader ||--o{ Penalty : "owes"
    Penalty ||--o{ Payment : "settled by"

    User {
        int Id PK
        string Username
        string Email
        string PasswordHash
        string Role
        bool IsActive
    }
    Book {
        int Id PK
        string ISBN
        string Title
        int PublicationYear
        int CategoryId FK
        int PublisherId FK
    }
    Author {
        int Id PK
        string Name
    }
    Publisher {
        int Id PK
        string Name
    }
    Category {
        int Id PK
        string Name
    }
    BookAuthor {
        int BookId PK,FK
        int AuthorId PK,FK
    }
    Copy {
        int Id PK
        int BookId FK
        string CopyCode
        string Status
    }
    Reader {
        int Id PK
        int UserId FK
        string ReaderCode
        string FullName
        string Email
        string Phone
    }
    Membership {
        int Id PK
        int ReaderId FK
        string Tier
        datetime StartDate
        datetime ExpiryDate
        int MaxBorrowLimit
        string Status
    }
    Loan {
        int Id PK
        int ReaderId FK
        int CopyId FK
        datetime LoanDate
        datetime DueDate
        string Status
        int RenewalCount
    }
    Return {
        int Id PK
        int LoanId FK
        datetime ReturnDate
        string ConditionNote
        int ProcessedByUserId
    }
    Renewal {
        int Id PK
        int LoanId FK
        datetime RenewedAt
        datetime OldDueDate
        datetime NewDueDate
    }
    Reservation {
        int Id PK
        int ReaderId FK
        int BookId FK
        int ReservedCopyId FK "nullable"
        datetime ReservedAt
        int QueuePosition
        string Status
        datetime HoldExpiresAt
    }
    LoanStatusHistory {
        int Id PK
        int LoanId FK
        string FromStatus
        string ToStatus
        datetime ChangedAt
        string ChangedBy
        string Note
    }
    Penalty {
        int Id PK
        int LoanId FK
        int ReaderId FK
        decimal Amount
        string Reason
        string Status
        string WaiveReason
        datetime CreatedAt
    }
    Payment {
        int Id PK
        int PenaltyId FK
        decimal PaidAmount
        datetime PaidAt
        string Method
        int ReceivedByUserId
    }
```

> **Lưu ý thiết kế Entity cho TV1:** Dùng `decimal(18,2)` cho `Penalty.Amount` và `Payment.PaidAmount`; thiết lập `DeleteBehavior.Restrict` cho các quan hệ FK để tránh lỗi multiple cascade paths trên SQL Server. Bổ sung **Filtered Unique Index** `IX_Loans_CopyId_Open` trên `Loans(CopyId) WHERE Status <> 'Returned'`, unique index trên `Returns(LoanId)` và `Payments(PenaltyId)` *(nếu chốt full-payment-only)* để bảo vệ toàn vẹn dữ liệu ở tầng SQL Server.

---

## 7. Business Workflow chính (Multi-Step Workflow có Status History)

```mermaid
flowchart LR
    A["Register Publication & Copies\n(Copy: Available)"] --> B["Register Reader & Membership\n(Active)"]
    B --> C["Search Book"]
    C -- "Copy Available" --> D["Create Loan\n(Loan: Active, Copy: Loaned)"]
    C -- "No Copy Available" --> R["Create Reservation\n(Reservation: Pending - FIFO)"]
    R -- "Copy Returned & Fulfilled" --> D
    D -- "Renew (Not Overdue & No Waiting Queue)" --> D2["Renewal Recorded\n(DueDate Extended)"]
    D2 --> D
    D -- "Past DueDate" --> O["Loan: Overdue"]
    D -- "Return On Time" --> RT["Return Recorded\n(Loan: Returned, Copy: Available/Reserved)"]
    O -- "Return Late" --> RT2["Return + Penalty Created\n(Penalty: Unpaid)"]
    RT2 -- "Librarian Collects" --> P["Payment Recorded\n(Penalty: Paid)"]
    RT2 -- "Manager Approves Waive" --> W["Penalty: Waived"]
```

Mọi chuyển đổi trạng thái của `Loan` (`Active -> Renewed`, `Active/Renewed -> Overdue`, `Active/Renewed/Overdue -> Returned`) đều phải ghi nhận bản ghi vào `LoanStatusHistory` kèm thời điểm (`ChangedAt`), người thực hiện (`ChangedBy`) và ghi chú (`Note`).

### Bảng chuyển đổi trạng thái chuẩn (State Transitions)

| Entity | Các giá trị `Status` hợp lệ | Quy tắc chuyển đổi & Lưu ý |
|---|---|---|
| **Loan** | `Active`, `Renewed`, `Overdue`, `Returned` | Tạo mới -> `Active`. Gia hạn (nếu chưa quá hạn, không có `Reservation` khác chờ, chưa vượt số lần gia hạn) -> `Renewed`. Quá `DueDate` mà `Return == null` -> hiển thị/tính động là `Overdue` (`DueDate < DateTime.UtcNow`) khi query; *(đề xuất chờ nhóm chốt)* ghi **1 lần** chuyển `Active/Renewed -> Overdue` vào `LoanStatusHistory` khi trả sách trễ hạn (ngay trước `Overdue -> Returned`) để không trùng lặp lịch sử trên mỗi `GET`. Trả sách -> `Returned` (trạng thái kết thúc). |
| **Copy** | `Available`, `Loaned`, `Reserved`, `Damaged`, `Lost`, `Inactive` | `Available` -> `Loaned` (khi tạo `Loan`). Khi trả sách: nếu có `Reservation` `Pending` đầu hàng đợi FIFO -> `Reserved`, ngược lại -> `Available`. **Bất biến:** Cấm đổi trạng thái qua `PUT /api/copies/{id}/status` khi bản sao đang có `Loan` mở (`Return == null`) hoặc đang giữ chỗ `ReadyForPickup` (`409 Conflict`), và không cho gán thủ công `Loaned`/`Reserved`. `Damaged` / `Lost` / `Inactive` không cho mượn. |
| **Reservation** | `Pending`, `ReadyForPickup`, `Fulfilled`, `Cancelled`, `Expired` | Tạo mới -> `Pending` (`QueuePosition` tăng dần, `ReservedCopyId = null`). Khi bản sao trả về -> `ReadyForPickup` (gắn `ReservedCopyId = Copy.Id`, `HoldExpiresAt = ReturnDate + 3 ngày`). Người đặt tới mượn -> `Fulfilled`. Độc giả hủy (`Cancelled`) hoặc quá `HoldExpiresAt` (`Expired`): nếu đang ở trạng thái `ReadyForPickup`, trong **cùng transaction** phải chuyển `ReservedCopyId` cho `Reservation` `Pending` kế tiếp theo FIFO (cập nhật `HoldExpiresAt` mới) hoặc trả `Copy.Status -> Available` nếu hàng đợi rỗng; không cho hủy bản ghi đã kết thúc. |
| **Penalty** | `Unpaid`, `Paid`, `Waived` | Tự động tạo `Unpaid` khi trả sách trễ hạn (`ReturnDate.Date > DueDate.Date`). Thu đủ tiền (`Payment`, *(đề xuất full-payment-only)* `PaidAmount == Amount`) -> cập nhật atomic `Paid`. `LibraryManager`/`Administrator` miễn phạt kèm `WaiveReason` -> cập nhật atomic `Waived`. |

### 7.1. Nguyên tắc Bảo mật & Xử lý Đồng thời (Security & Concurrency Invariants)

Giữ giải pháp thuần ASP.NET Core 8 + EF Core + SQL Server (không dùng Redis/distributed lock hay abstraction phức tạp):

- **JWT Signing Key bắt buộc từ môi trường:** `JWT_SECRET` (`Jwt:Secret`, tối thiểu 32 ký tự) **phải** đọc từ biến môi trường/cấu hình; **tuyệt đối không có hardcoded fallback secret** trong `Program.cs` (throw lỗi fail-fast khi thiếu hoặc quá ngắn).
- **Đảm bảo nhất quán thực sự khi có request đồng thời:** Chỉ bọc các bước kiểm tra rồi ghi vào transaction `READ COMMITTED` mặc định **không ngăn được race condition**. TV1 áp dụng 3 cơ chế khóa/atomic ở tầng SQL Server:
  1. *Một bản sao tối đa 1 phiếu mượn mở:* Kết hợp **Filtered Unique Index** `IX_Loans_CopyId_Open ON Loans(CopyId) WHERE Status <> 'Returned'` + cập nhật có điều kiện bên trong transaction (`UPDATE Copies SET Status = 'Loaned' WHERE Id = @CopyId AND Status = @ExpectedStatus`, kiểm tra `affectedRows == 1`), map xung đột/trùng khóa (`2601`/`2627`) về `409 Conflict`.
  2. *Không vượt giới hạn mượn của độc giả (`MaxBorrowLimit`):* Trong cùng transaction tạo `Loan`, khóa hàng độc giả trước khi đếm phiếu mở (`SELECT Id FROM Readers WITH (UPDLOCK, HOLDLOCK) WHERE Id = @ReaderId`) rồi mới kiểm tra `Membership`, phạt `Unpaid`, đếm `openLoans < MaxBorrowLimit` và ghi `Loan`.
  3. *Một khoản phạt chỉ được thu/miễn 1 lần:* Trong transaction của `Pay`/`Waive`, thực hiện cập nhật có điều kiện (`UPDATE Penalties SET Status = 'Paid' WHERE Id = @Id AND Status = 'Unpaid'`, tương tự cho `Waived`), kiểm tra `affectedRows == 1` trước khi chèn `Payment` + Unique Index `Payments(PenaltyId)` (theo đề xuất full-payment-only); trả `409 Conflict` nếu `affectedRows == 0` hoặc trùng khóa.

---

## 8. Các Technical Decisions chưa được xác nhận

| Hạng mục | Đề xuất đơn giản hiện tại | Người xác nhận | Thời hạn |
|---|---|---|---|
| Phiên bản .NET & EF Core | .NET 8.0 LTS + EF Core 8.0 | TV1 | Trước TV1 Phase 1 |
| Frontend Framework | React 18 + TypeScript + Vite | TV3 | Trước TV3 Phase 1 |
| Tham số nghiệp vụ | 5/8 sách, 14 ngày, gia hạn 1 lần +7 ngày, giữ chỗ 3 ngày, phạt 5.000 VND/ngày, chặn mượn khi có phạt `Unpaid > 0` | Cả nhóm | Trước TV1 Phase 5 |
| Biên quá hạn `DueDate` | So sánh mốc UTC timestamp (`DueDate < DateTime.UtcNow`) để xác định `Overdue`/chặn gia hạn; tính ngày phạt theo `(ReturnDate.Date - DueDate.Date).Days` | Cả nhóm + TV1 | Trước TV1 Phase 5 |
| `Overdue` trong `LoanStatusHistory` | Suy diễn động khi `GET` + tự động ghi **1 lần** `Active/Renewed -> Overdue` khi trả sách trễ hạn (trước `Overdue -> Returned`) | Cả nhóm + TV1 | Trước TV1 Phase 6 |
| Chính sách thanh toán phạt (`Payment`) | Thanh toán toàn phần 1 lần (`PaidAmount == Penalty.Amount`, từ chối trả thiếu/thừa `400`) kèm unique index `Payments(PenaltyId)` | Cả nhóm + TV1 | Trước TV1 Phase 6 |
| Kiểm tra ISBN checksum | Chỉ kiểm tra cấu trúc và độ dài ISBN-10/13 (khớp XSD và DTO), chưa bắt buộc checksum mod 10/11 | Cả nhóm + TV2 | Trước TV2 Phase 4 |
| Xử lý hết hạn giữ chỗ (`HoldExpiresAt`) | Lazy expiration tự động trong transaction khi mượn/trả/hủy đặt trước (không cần background worker) | Cả nhóm + TV1 | Trước TV1 Phase 5 |
| Quy ước 7 chỉ số Báo cáo | Chi tiết tại `docs/integration.md` (`ActiveLoans` gồm mọi phiếu chưa trả, `PopularTitles` Top 5, `AvgDuration` theo giờ/24, `InactiveItems` mức Book, `Damaged` giữ trong mẫu số Availability) | Cả nhóm + TV2 | Trước TV2 Phase 6 |
| Hosting Backend & SQL Server | Render / Railway / Azure Student / VPS | TV2 + nhóm | Trước TV2 Phase 8 |
| Hosting Frontend | Cloudflare Pages / Vercel / GitHub Pages | TV3 + TV2 | Trước TV3 Phase 7 |
| Định dạng Export báo cáo | CSV + JSON + XML | TV2 + TV3 | Trước TV2 Phase 6 |
