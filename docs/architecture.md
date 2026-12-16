# Kiến trúc Hệ thống — SSI-02: Library Lending and Resource Management System

> **Mục tiêu thiết kế:** Đơn giản, rõ ràng, dễ phát triển song song cho nhóm 4 sinh viên, đáp ứng đầy đủ yêu cầu tích hợp (REST/JSON, XML/XSD, Aggregation, Deployment). Không áp dụng Microservices, Kubernetes, Redis, Kafka, CQRS hay multi-layer abstraction dư thừa.

---

## 1. Technology Stack

| Thành phần | Công nghệ sử dụng | Ghi chú / Trạng thái quyết định |
|---|---|---|
| **Backend API** | ASP.NET Core Web API (`.NET 10`, `net10.0`, `LibraryManagement.slnx`) | TV1 triển khai tại `src/Backend/LibraryManagement/`; TV2 giữ nguyên cấu trúc & tích hợp XML/Reports/Glue |
| **ORM** | Entity Framework Core `10.0` | Sử dụng Code-First Migrations (`20261205015752_FirstMigration`, `MigrateAsync()`); không dùng `EnsureCreated()` |
| **Database** | Microsoft SQL Server 2022 (`2022-CU16-ubuntu-22.04`) | Chạy qua Docker Compose cho local & CI |
| **Frontend** | ASP.NET Core MVC / Razor Pages (`.NET 10`, `net10.0`) | Không dùng Node.js/React/Vite; gọi Backend API qua `HttpClient` (`src/Frontend/LibraryManagement.Web/`) |
| **API Integration** | RESTful API + JSON + Swagger/OpenAPI | `Swashbuckle.AspNetCore` |
| **XML Integration** | `System.Xml.Schema` (`XmlSchemaSet`, `XmlReader`) | Validate XSD trước khi mở/commit transaction DB |
| **Authentication** | JWT Bearer + Role-Based Authorization | 4 roles: `Administrator`, `Librarian`, `Reader`, `LibraryManager` |
| **Container & CI/CD** | Docker, Docker Compose, GitHub Actions | Không dùng Kubernetes hay Terraform |
| **Hosting** | Backend+DB & Frontend: Render / Railway / Azure / VPS | Chạy tách 2 tiers (Web Frontend gọi Deployed Backend URL) |

---

## 2. Kiến trúc tổng thể (Architecture Diagram)

```mermaid
flowchart LR
    User["Người dùng\n(Admin / Librarian / Reader / Manager)"] --> FE["Deployed Web Frontend\n(ASP.NET Core MVC / Razor)"]
    FE -- "HTTPS REST + JSON\nJWT Bearer Token" --> API["Deployed ASP.NET Core Web API\n(Controllers -> Services -> DbContext)"]
    FE -- "Upload XML / Download XML, CSV" --> API
    API -- "EF Core / SQL" --> DB[("Microsoft SQL Server 2022")]
    API -- "XmlSchemaSet" --> XSD["XSD Validator\n(library-catalog.xsd)"]
    API -- "Swagger / OpenAPI" --> Docs["Swagger UI (/swagger)"]
```

---

## 3. Cấu trúc Backend đề xuất (Đơn giản, không overengineering)

Ưu tiên một project ASP.NET Core Web API duy nhất (`src/Backend/LibraryManagement/`, solution `LibraryManagement.slnx`) kèm một test project (`tests/LibraryManagement.Tests/`), không tách thành nhiều Class Library/Clean Architecture layers phức tạp:

```text
src/Backend/LibraryManagement/
├── Controllers/        # 14 controllers của TV1 (gắn /api qua ApiRoutePrefixConvention) & XmlCatalogController, ReportsController (TV2)
├── Services/           # Business logic (TV1), XmlCatalogService & ReportService (TV2)
├── Models/             # 17 EF Core Entities + Enums.cs (TV1 sở hữu hoàn toàn)
├── DTOs/               # Request/Response DTOs + XmlDtos.cs, ReportDtos.cs (TV2)
├── Data/               # LibraryDbContext & DbSeeder (TV1 CSV 7.300 books + TV2 Seed:DemoData)
├── Migrations/         # EF Core Migrations (TV1: 20261205015752_FirstMigration)
├── Middleware/         # Global ExceptionHandlingMiddleware (camelCase ErrorResponse)
├── Exceptions/         # ApiException
├── Schemas/            # File XSD (library-catalog.xsd) copy từ /schemas dùng cho XML validation (TV2)
├── google_books_dataset.csv  # Bộ dữ liệu 7.300 sách đã lọc (TV1)
├── Program.cs          # DI, JWT Auth + OnTokenValidated, Swagger, DefaultCors, ApiRoutePrefixConvention, /health & /api/health
└── appsettings.json    # Config đọc từ environment variables / connection strings
```

> **Nguyên tắc sở hữu:** TV1 sở hữu `Models/`, `Data/LibraryDbContext.cs`, `Migrations/`, `Services/CirculationService.cs` và `google_books_dataset.csv`. TV2 sử dụng lại trực tiếp `LibraryDbContext` và các Entity của TV1 để viết `XmlCatalogService` và `ReportService`, tuyệt đối không tạo thêm `DbContext` hay Entity trùng lặp.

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

Giữ giải pháp thuần ASP.NET Core + EF Core + SQL Server (không dùng Redis/distributed lock hay abstraction phức tạp):

- **JWT Signing Key bắt buộc từ môi trường & kiểm tra user khi xác thực token:** `JwtTokenService.ResolveSecret` đọc theo thứ tự `Jwt:Secret` → `Jwt:SecretKey` → `JWT_SECRET` (tối thiểu 32 ký tự, chặn mọi giá trị placeholder bắt đầu bằng `ReplaceWith`), throw lỗi fail-fast nếu thiếu hoặc không hợp lệ; `JwtBearerEvents.OnTokenValidated` kiểm tra lại trạng thái `IsActive` và `RoleName` trong DB để từ chối `401` nếu tài khoản bị khóa hoặc đổi quyền.
- **Container & Export Security:** Cả container Backend và Frontend chạy dưới non-root `USER app`; `XmlCatalogService` tắt DTD (`DtdProcessing.Prohibit`, `XmlResolver = null`) và giới hạn payload `10 MB` (`11 MB` multipart); `ReportService` trung hòa CSV formula injection (CWE-1236) bằng dấu `'` trước `=`, `+`, `-`, `@`, `\t`, `\r`.
- **Xử lý đồng thời (Concurrency):** `XmlCatalogService` chạy trong `IsolationLevel.Serializable` + rollback `409 Conflict` khi trùng `CopyCode`. Ở tầng lưu thông lõi (`Loans`, `Penalties`, `Copies` thuộc phạm vi TV1), kiến trúc mục tiêu kết hợp transaction SQL Server, filtered unique indexes và khóa hàng (`UPDLOCK, HOLDLOCK`) như đề xuất ở mục 6–7 (`LoanStatusHistory` và khóa nâng cao hiện chưa có trong schema `main` của TV1 — ghi nhận để TV1 xem xét bổ sung ở pha rà soát lõi).

---

## 8. Các Technical Decisions & Trạng thái xác nhận trên `main`

| Hạng mục | Thực tế hiện tại / Quyết định | Người xác nhận | Trạng thái |
|---|---|---|---|
| Phiên bản .NET & EF Core | Backend `.NET 10` (`net10.0`) + `EF Core 10.0`; Frontend `.NET 10` (`net10.0`) | TV1 & TV3 | Đã chốt & đồng bộ `.NET 10` |
| Frontend Framework | ASP.NET Core MVC / Razor Pages (`.NET 10`) | TV3 | Đã chốt |
| Enum `CopyStatus` & `LoanStatus` trên `main` | `CopyStatus`: `AVAILABLE`, `ON_LOAN`, `ON_HOLD`, `DAMAGED`, `LOST`, `WITHDRAWN`; `LoanStatus`: `ACTIVE`, `RETURNED`, `LOST` (`Overdue` suy diễn động khi `Return == null && DueDate < today`) | TV1 & TV2 | Đã đồng bộ trong `XmlCatalogService` & `ReportService` |
| Quy ước 7 chỉ số Báo cáo | Chi tiết tại `docs/integration.md` (`ActiveLoans` gồm mọi phiếu `ACTIVE` chưa trả, `PopularTitles` Top 5, `AvgDuration` theo phút/1440, `InactiveItems` mức Book, `DAMAGED` giữ trong mẫu số `ActiveInventoryCopies`, loại `LOST`/`WITHDRAWN`) | TV2 & TV3 | Đã triển khai |
| Định dạng Export báo cáo | CSV (chống CWE-1236) + JSON + XML (UTF-8 no-BOM) | TV2 & TV3 | Đã triển khai |
| Hosting Backend & SQL Server / Frontend | Render / Railway / Azure Student / VPS | TV2 + TV3 | Chờ TV2 Phase 8 & TV3 Phase 7 |
