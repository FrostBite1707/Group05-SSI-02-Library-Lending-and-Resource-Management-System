# Thiết kế Tích hợp XML/XSD và Báo cáo Thống kê — SSI-02

> **Phụ trách chính:** TV2 (Integration, Data & DevOps)  
> **Phối hợp:** TV1 (Entity & `DbContext`), TV3 (UI Import/Export & Dashboard), TV4 (Kiểm thử XML/XSD & đối chiếu số liệu)

---

## Phần A. Tích hợp XML / XSD (Publication & Copy Import/Export)

### 1. Cấu trúc dữ liệu XML chuẩn

Hệ thống trao đổi danh mục ấn phẩm (`Publication`) và các bản sao vật lý (`Copy`) theo phần tử gốc `<LibraryCatalog>`.

Các trường bắt buộc XSD phải kiểm tra theo đề bài SSI-02:
- `ISBN`
- `Title`
- `Authors` (ít nhất 1 `<Author>`)
- `Category`
- `Year` (`PublicationYear`)
- `CopyCode` (của từng bản sao)
- `Status` (của từng bản sao)

Ví dụ cấu trúc XML mục tiêu (sẽ chuẩn hóa chính thức thành `library-catalog.xsd` ở TV2 Phase 4):

```xml
<?xml version="1.0" encoding="utf-8"?>
<LibraryCatalog xmlns="urn:ssi02:library-catalog:v1" exportedAt="2026-12-03T10:00:00Z">
  <Publication>
    <ISBN>978-0132350884</ISBN>
    <Title>Clean Code</Title>
    <Authors>
      <Author>Robert C. Martin</Author>
    </Authors>
    <Category>Software Engineering</Category>
    <Publisher>Prentice Hall</Publisher>
    <Year>2008</Year>
    <Copies>
      <Copy code="COPY-CC-001" status="Available" />
      <Copy code="COPY-CC-002" status="Available" />
    </Copies>
  </Publication>
</LibraryCatalog>
```

### 2. Quy tắc kiểm tra XSD (`library-catalog.xsd`)

> **Lưu ý kỹ thuật W3C XSD 1.0:** `<xs:pattern>` tự động neo cả đầu và cuối chuỗi; **tuyệt đối không đặt `^` hoặc `$`** trong pattern của XSD (vì XSD 1.0 coi `^` và `$` là ký tự thường).

| Phần tử / Thuộc tính | Ràng buộc XSD |
|---|---|
| `LibraryCatalog/Publication` | `minOccurs="0"` `maxOccurs="unbounded"` *(cho phép export `<LibraryCatalog />` rỗng hợp lệ XSD)* |
| `ISBN` | `xs:string`, `minLength = 10`, `maxLength = 17`, pattern XSD 1.0: `97[89]([\- ]?[0-9]){10}|([0-9][\- ]?){9}[0-9Xx]` *(khớp chuẩn độ dài ISBN-13 đầu `978`/`979` + 10 chữ số, hoặc ISBN-10 gồm 9 chữ số + 1 chữ số/`X`/`x`; `XmlCatalogService.NormalizeToIsbn13` chuẩn hóa về 13 chữ số không gạch nối khi lưu DB)* |
| `Title` | `xs:string`, `minLength = 1`, `maxLength = 255`, không toàn khoảng trắng (`.*\S.*`) |
| `Authors/Author` | Ít nhất 1 phần tử (`minOccurs="1"`), `minLength = 1`, `maxLength = 150` |
| `Category` | `xs:string`, `minLength = 1`, `maxLength = 100` |
| `Publisher` | `xs:string` (bắt buộc trong `<Publication>`), `minLength = 1`, `maxLength = 150` |
| `Year` | `xs:integer`, khoảng hợp lệ từ `1450` đến `2100` |
| `Copy/@code` | `xs:string`, bắt buộc, pattern XSD 1.0: `[A-Za-z0-9\-]{4,30}` *(đồng bộ 100% với ràng buộc `CK_copies_copy_code` trong SQL Server; từ chối mã ngắn 3 ký tự hoặc dấu `_`; backend chuẩn hóa in hoa)* |
| `Copy/@status` | Enumeration: `Available`, `Loaned`, `Reserved`, `Damaged`, `Lost`, `Inactive` *(ánh xạ 1-1 với `CopyStatus` trên `main`: `AVAILABLE`, `ON_LOAN`, `ON_HOLD`, `DAMAGED`, `LOST`, `WITHDRAWN`)* |

> **Lưu ý:** Cả `schemas/library-catalog.xsd` và `src/Backend/LibraryManagement/Schemas/library-catalog.xsd` được giữ giống nhau từng byte (kiểm tra tự động trong CI).

### 3. Quy trình XML Import & Export (Transaction-Safe & UTF-8 chuẩn)

#### 3.1. XML Import (Zero Partial Update)
1. **Bước 1 — Validate XSD trước khi đụng Database:**
   - Endpoint `POST /api/xml/catalog/import` nhận `multipart/form-data` với field `file` hoặc `application/xml`/`text/xml` body (giới hạn `11 MB` multipart, `10 MB` payload XML).
   - Đọc stream XML qua `XmlReader` với `DtdProcessing.Prohibit`, `XmlResolver = null` (chống XXE) kết hợp `XmlSchemaSet` (`ValidationType.Schema`).
   - Thu thập toàn bộ `ValidationEventArgs` (bao gồm `LineNumber`, `LinePosition`, `Severity`, `Message`).
   - Nếu có **bất kỳ lỗi nào**, trả ngay `400 Bad Request` (`XmlValidationErrorResponse` dùng key `camelCase` cho cả mảng `errors[]`: `line`, `column`, `severity`, `message`). Không mở transaction, không ghi bất kỳ dòng nào vào SQL Server.
2. **Bước 2 — Kiểm tra logic nghiệp vụ & trùng lặp trong Transaction:**
   - Mở transaction cô lập cao: `await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);`
   - Kiểm tra trùng `CopyCode` (sau khi chuẩn hóa in hoa) trong cùng file XML và trong Database hiện tại; nếu trùng gọi rollback và trả `409 Conflict` (**zero partial updates**).
   - Với `Category`, `Publisher`, `Author`: tìm theo tên (case-insensitive), tạo mới nếu chưa tồn tại.
   - Với `Book`: chuẩn hóa ISBN-10/13 có gạch nối về 13 chữ số (`NormalizeToIsbn13`), tìm theo `Book.Isbn` — nếu chưa có thì tạo `Book` mới (gắn `CreatedBy`), nếu đã có thì giữ thông tin `Book` hiện tại và gắn thêm các `Copy` mới vào sách đó.
3. **Bước 3 — Commit:**
   - Nếu toàn bộ hợp lệ, gọi `await _db.SaveChangesAsync(ct)` và `await tx.CommitAsync(ct)`, trả `200 OK` với `{ publicationsProcessed, booksCreated, copiesCreated, message }`.

#### 3.2. XML Export (UTF-8 chuẩn & Round-Trip Verification)
- Endpoint `GET /api/xml/catalog/export` trả về `Content-Type: application/xml; charset=utf-8` với XML declaration `<?xml version="1.0" encoding="utf-8"?>` khớp 100% với byte stream UTF-8 không BOM (`MemoryStream` + `XmlWriter` với `new UTF8Encoding(false)`, **tuyệt đối không dùng `StringWriter` mặc định**).
- **Lọc dữ liệu export hợp lệ XSD:** `ExportCatalogAsync` lọc `.Where(b => b.Copies.Any() && b.BookAuthors.Any())` để các đầu sách nhập từ `google_books_dataset.csv` chưa có bản sao vật lý không làm phình response hoặc vi phạm `<Copies minOccurs="1">` của XSD.
- **Tiêu chí Round-Trip:** Raw bytes tải trực tiếp từ `GET /api/xml/catalog/export` parse chặt thành công và validate lại với `schemas/library-catalog.xsd` đạt 100%.

### 4. Mapping XML vào Entity của TV1

| XML Node | Entity đích (TV1 trên `main`) | Ghi chú mapping |
|---|---|---|
| `Publication/ISBN` | `Book.Isbn` | Chuẩn hóa về 13 chữ số không gạch nối |
| `Publication/Title` | `Book.Title` | |
| `Publication/Year` | `Book.PublicationYear` | `short` (`1450..2100`) |
| `Publication/Category` | `Category.Name` -> `Book.CategoryId` | Lookup hoặc insert |
| `Publication/Publisher` | `Publisher.Name` -> `Book.PublisherId` | Lookup hoặc insert |
| `Publication/Authors/Author` | `Author.FullName` -> `BookAuthor` | Lookup hoặc insert nhiều-nhiều (`AuthorOrder` 1-based) |
| `Copies/Copy/@code` | `Copy.CopyCode` | Chuẩn hóa in hoa, pattern `[A-Z0-9-]{4,30}`, unique |
| `Copies/Copy/@status` | `Copy.Status` (`CopyStatus`) | `Available`↔`AVAILABLE`, `Loaned`↔`ON_LOAN`, `Reserved`↔`ON_HOLD`, `Damaged`↔`DAMAGED`, `Lost`↔`LOST`, `Inactive`↔`WITHDRAWN` |

### 5. Kế hoạch 3 file XML mẫu (TV2 Phase 4)

1. **`samples/xml/catalog-valid.xml`:** Chứa >= 3 đầu sách hợp lệ, nhiều tác giả, nhiều bản sao với trạng thái hợp lệ.
2. **`samples/xml/catalog-invalid-schema.xml`:** Vi phạm XSD (thiếu `<Authors>`, `ISBN` sai độ dài như `1234`, `Year` là `1200` hoặc chuỗi chữ, `status="Broken"`).
3. **`samples/xml/catalog-invalid-business.xml`:** Đúng cấu trúc XSD nhưng chứa `Copy/@code` bị trùng lặp trong cùng file hoặc thiếu dữ liệu nghiệp vụ để chứng minh cơ chế rollback không ghi một phần vào DB.

---

## Phần B. Data Aggregation, Dashboard & Reports

### 1. Công thức thống kê thống nhất cho 7 chỉ số SSI-02

> **Trạng thái quy ước:** Các quy ước dưới đây là **đề xuất đơn giản, nhất quán** cho toàn nhóm; nếu nhóm điều chỉnh lựa chọn nào trước TV2 Phase 6 cần cập nhật đồng bộ tại đây và `docs/api-contract.md`.

**Quy ước lọc & biên thời gian (Date Boundaries & Dimensions):**
- `fromDate` mặc định `DateTime.UtcNow.AddMonths(-6).Date` (`00:00:00.000Z`), `toDate` mặc định `DateTime.UtcNow.Date` (`23:59:59.999Z`) — **inclusive boundary**, thống nhất mặc định 6 tháng gần nhất giữa Backend API và Frontend UI.
- **Validate khoảng ngày:** Nếu `fromDate > toDate`, mọi endpoint `/api/reports/*` **bắt buộc trả `400 Bad Request`** theo error envelope chuẩn (không tự hoán đổi hay bỏ qua).
- `categoryId` (tùy chọn): áp dụng cho cả **Snapshot KPIs** và **Period Metrics**.
- **Phân tách phạm vi Date filter:**
  - **Snapshot KPIs (`ActiveLoans`, `OverdueLoans`, `Availability`):** Tính tại thời điểm hiện tại (`AsOfDate = DateTime.UtcNow`), lọc theo `categoryId` (nếu chọn), **không cắt theo `fromDate`/`toDate`** để phản ánh đúng tồn kho & số sách đang giữ hiện hành.
  - **Period Metrics (`MonthlyLendingVolume`, `PopularTitles`, `InactiveItems`, `AverageLoanDurationDays`, `GroupedByCategory.LoanCount`):** Lọc theo khoảng `[fromDate, toDate]` và `categoryId`.
- Lưu ý quan hệ dữ liệu: Phiếu mượn đã trả được xác định bằng **sự tồn tại của bản ghi `Return` (`Loan.Return != null`)**, không có cột `ReturnDate` trực tiếp trên bảng `Loan`.

| # | Chỉ số SSI-02 | Công thức thống nhất (đồng bộ với `main` Entities) |
|---|---|---|
| 1 | **Active loans** | Tổng số `Loan` đang mở chưa trả: `COUNT(Loan WHERE Loan.Status == ACTIVE && Loan.Return == null)` (bao gồm cả tập con `Overdue` đang chưa trả; UI hiển thị rõ số `Overdue` ngay bên cạnh). |
| 2 | **Overdue loans** | Tập con của các phiếu chưa trả đã quá hạn: `COUNT(Loan WHERE Loan.Status == ACTIVE && Loan.Return == null && Loan.DueDate < todayUtc)`. |
| 3 | **Availability** | `AvailableCopies = COUNT(Copy WHERE Copy.Status == AVAILABLE)`.<br>`ActiveInventoryCopies = COUNT(Copy WHERE Copy.Status != LOST && Copy.Status != WITHDRAWN)` *(giữ `DAMAGED` trong mẫu số tài sản hiện hữu nhưng không `AVAILABLE`)*.<br>`AvailabilityRatePercent = ActiveInventoryCopies == 0 ? 0 : ROUND((AvailableCopies * 100.0) / ActiveInventoryCopies, 2)`. |
| 4 | **Monthly lending volume** | Nhóm các `Loan` có `Loan.LoanDate BETWEEN fromDate AND toDate` theo `(Year(LoanDate), Month(LoanDate))` định dạng `yyyy-MM`, đếm `COUNT(Loan.LoanId)`. |
| 5 | **Popular titles** | Nhóm `Loan` có `Loan.LoanDate BETWEEN fromDate AND toDate` theo `BookId`, đếm `BorrowCount = COUNT(Loan.LoanId)`, sắp xếp giảm dần theo `BorrowCount` (rồi tăng dần theo `Title`), mặc định lấy **Top 5** (`top=5`, giới hạn `1..100`). |
| 6 | **Inactive items** | Thống kê ở **mức `Book`**: trả về các `Book` có `LoansInPeriod == 0` (trong `[fromDate, toDate]`) **hoặc** có `InactiveOrLostCopies > 0` (số `Copy` thuộc `Book` có `Status IN (WITHDRAWN, LOST, DAMAGED)`), giới hạn `MaxReportRows = 5000`. |
| 7 | **Average loan duration** | Tính trên các `Return` có `ReturnDate BETWEEN fromDate AND toDate`: `ROUND(AVG(MAX(0, (Return.ReturnDate - Return.Loan.LoanDate).TotalHours / 24.0)), 2)` (SQL: `ROUND(AVG(CASE WHEN DATEDIFF(MINUTE, LoanDate, ReturnDate) > 0 THEN DATEDIFF(MINUTE, LoanDate, ReturnDate) / 1440.0 ELSE 0.0 END), 2)`). |

### 2. Xử lý Cancelled / Inactive Records & Bảo mật Export

- **Cancelled / Expired `Reservation`:** Không tính vào hàng đợi đang chờ, không chặn gia hạn sách.
- **Withdrawn / Lost `Copy`:** Loại khỏi mẫu số `ActiveInventoryCopies` khi tính `AvailabilityRatePercent`, đồng thời hiển thị trong bảng `InactiveItems` ở mức `Book` để `LibraryManager` theo dõi.
- **Damaged `Copy`:** Không tính là `AVAILABLE`, vẫn giữ trong `ActiveInventoryCopies` và được đếm ở cột `InactiveOrLostCopies` của `InactiveItems`.
- **Waived `Penalty`:** Không cộng vào tổng tiền đã thu (`Payment`), giữ riêng trạng thái `WAIVED` kèm `WaiveReason`.
- **Drill-down & Export:** `GET /api/reports/drill-down` trả `ReportDrillDownLoanDto[]` phẳng khớp `LoanDto` của TV3 (`id`, `readerId`, `readerName`, `copyId`, `copyCode`, `bookId`, `bookTitle`, `loanDate`, `dueDate`, `returnDate`, `status` [`Overdue`/`Active`/`Returned`/`Lost`], `renewalCount`), giới hạn `maxRows = 5000`. `GET /api/reports/export` xuất UTF-8 không BOM (`csv`/`json`/`xml`) và trung hòa CSV formula injection (CWE-1236) với các ô bắt đầu bằng `=`, `+`, `-`, `@`, `\t`, `\r`.

### 3. Yêu cầu Dashboard & Reports

- **Ít nhất 3 KPIs:** `ActiveLoans`, `OverdueLoans`, `AvailabilityRatePercent` (+ `AverageLoanDurationDays`).
- **1 Grouped Summary Table:** Thống kê theo `Category` (`categoryId`, `categoryName`, `totalCopies` = `ActiveInventoryCopies` của thể loại, `availableCopies`, `loanCount` trong `[fromDate, toDate]`, `overdueCount` đang quá hạn).
- **2 loại biểu đồ:**
  1. **Bar / Line Chart:** `MonthlyLendingVolume`.
  2. **Pie / Horizontal Bar Chart:** `PopularTitles` (Top 5).
- **Filters:** Date filter (`fromDate`, `toDate`) + Business-dimension filter (`categoryId`).
- **Drill-down:** `GET /api/reports/drill-down?dimension=active|overdue|returned|category|month|book&value=...&fromDate=...&toDate=...&categoryId=...` trả danh sách `LoanDto[]` chi tiết theo từng ngữ cảnh click, đảm bảo số dòng khớp 100% với KPI/bảng/biểu đồ nguồn:

| Nguồn click trên Dashboard | Tham số `dimension` & `value` | Tập bản ghi trả về |
|---|---|---|
| KPI **Active Loans** | `dimension=active` | Tất cả `Loan` chưa trả (`Loan.Return == null`), lọc theo `categoryId` (Snapshot, không cắt theo `fromDate`/`toDate`) |
| KPI **Overdue Loans** | `dimension=overdue` | Tất cả `Loan` chưa trả đã quá hạn (`Loan.Return == null && Loan.DueDate < DateTime.UtcNow`), lọc theo `categoryId` (Snapshot) |
| KPI **Average Loan Duration** | `dimension=returned` | Tất cả `Loan` đã trả trong kỳ (`Loan.Return != null && Loan.Return.ReturnDate BETWEEN fromDate AND toDate`), lọc theo `categoryId` |
| Dòng **Grouped Summary Table** | `dimension=category&value={categoryId}` | Các `Loan` thuộc thể loại `value` có `LoanDate BETWEEN fromDate AND toDate` (khớp cột `loanCount`) |
| Cột **Monthly Lending Volume** | `dimension=month&value=yyyy-MM` | Các `Loan` có `LoanDate` thuộc tháng `yyyy-MM` **giao với** khoảng `[fromDate, toDate]` và lọc theo `categoryId` |
| Mục **Popular Titles** *(tùy chọn)* | `dimension=book&value={bookId}` | Các `Loan` của ấn phẩm `value` có `LoanDate BETWEEN fromDate AND toDate` |

  - **Quy ước riêng cho KPI Availability Rate:** Vì chỉ số `Availability` tính ở **mức `Copy`**, tuyệt đối **không** ánh xạ sang danh sách `Loan` chung (`dimension=all`). Khi click KPI `Availability Rate`, UI hiển thị phân rã tồn kho bản sao theo `groupedByCategory` hoặc điều hướng tới màn hình Danh mục/Bản sao lọc theo `categoryId` / `availableOnly=true`.
- **Export:** `GET /api/reports/export?format=csv|json|xml&fromDate=...&toDate=...&categoryId=...`.

---

## 4. Bộ dữ liệu mẫu & Đối chiếu thực tế Seed Data (`TV2-P6-T5`)

Đã kiểm chứng thực tế trên Docker Compose (`SEED_DEMO_DATA=true`, mặc định cửa sổ 6 tháng `2026-06-15`..`2026-12-15`, trước khi import XML):

### 4.1. Thống kê Seed Data thực tế trong SQL Server (`LibraryManagementDb`)
- **Database & Migrations:** `__EFMigrationsHistory` áp dụng `20261205015752_FirstMigration` (18 bảng).
- **TV1 CSV Seed + TV2 Demo Seed:** `users = 7`, `roles = 4`, `readers = 5`, `membership_types = 3`, `memberships = 5`, `books = 7312` (`7300` sách CSV + `12` sách demo), `authors = 8081`, `categories = 407`, `publishers = 1527`, `copies = 24` (`AVAILABLE = 12`, `ON_LOAN = 5`, `ON_HOLD = 2`, `DAMAGED = 2`, `LOST = 2`, `WITHDRAWN = 1`), `loans = 11` (`ACTIVE = 5`, `RETURNED = 5`, `LOST = 1`), `returns = 6`, `renewals = 2`, `reservations = 7` (`PENDING = 2`, `READY = 2`, `FULFILLED = 1`, `EXPIRED = 1`, `CANCELLED = 1`), `penalties = 5`, `payments = 2`.

### 4.2. Đối chiếu kết quả Live `/api/reports/*` (Khớp 100% công thức)

| Endpoint / Chỉ số | Giá trị thực tế quan sát | Đối chiếu công thức (`Phần B`) |
|---|---|---|
| `kpis.activeLoans` | `5` | `COUNT(Loan WHERE Status == ACTIVE && Return == null) = 5` |
| `kpis.overdueLoans` | `2` | Tập con trong 5 phiếu mở có `DueDate < todayUtc` (`2` phiếu `Overdue`, `3` phiếu `Active`) |
| `kpis.availableCopies` | `12` | `COUNT(Copy WHERE Status == AVAILABLE) = 12` |
| `kpis.activeInventoryCopies` | `21` | `24 - 2 (LOST) - 1 (WITHDRAWN) = 21` (giữ `2` `DAMAGED` trong mẫu số) |
| `kpis.availabilityRatePercent` | `57.14` | `ROUND(12 * 100.0 / 21, 2) = 57.14%` |
| `kpis.averageLoanDurationDays` | `17` | Trung bình cộng trên `6` bản ghi `Return` trong kỳ (`5` trả + `1` mất có bản ghi trả) |
| `monthlyLendingVolume` | `2026-08: 1`, `2026-09: 1`, `2026-10: 2`, `2026-11: 5`, `2026-12: 2` | Tổng `1 + 1 + 2 + 5 + 2 = 11` phiếu mượn theo tháng |
| `groupedByCategory` | `407` categories; các nhóm có bản sao: `Software Engineering` (`13` total / `6` avail / `9` loans / `2` overdue), `Databases & Systems` (`2/0/1/0`), `Algorithms & Theory` (`1/1/1/0`), `Mathematics` (`2/2/0/0`), `Science fiction` (`3/3/0/0`) | Tổng `13 + 2 + 1 + 2 + 3 = 21` `ActiveInventoryCopies`, `6 + 0 + 1 + 2 + 3 = 12` `AvailableCopies`, `9 + 1 + 1 = 11` `LoanCount` |
| `popular-titles` (`top=5`) | `Code Complete` (`2`), `The Pragmatic Programmer` (`2`), `Clean Code` (`1`), `Design Patterns` (`1`), `Designing Data-Intensive Applications` (`1`) | Top 5 đầu sách được mượn nhiều nhất trong kỳ |
| `inactive-items` | `5000` dòng (chạm trần `MaxReportRows = 5000` do gồm `~7300` sách CSV chưa có bản sao; sách có bản sao gồm `Foundation`: `2` copies / `1` inactive, `Dune`: `2/0`, `TAOCP Vol.1`: `2/0`) | Khớp quy tắc `LoansInPeriod == 0 \|\| InactiveOrLostCopies > 0` |
| `drill-down` (6 dimensions) | `active = 5`, `overdue = 2`, `returned = 6` (`5` Returned + `1` Lost có bản ghi `Return`), `category (405 - Software Engineering) = 9`, `month (2026-11) = 5` (`2026-12 = 2`, `2026-08 = 1`), `book (7308 - Code Complete) = 2` | Khớp 100% với KPI, bảng `groupedByCategory`, biểu đồ tháng và `popular-titles` |
