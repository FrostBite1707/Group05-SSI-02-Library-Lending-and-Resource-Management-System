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
| `ISBN` | `xs:string`, `minLength = 10`, `maxLength = 17`, pattern XSD 1.0: `97[89]([\- ]?[0-9]){10}|([0-9][\- ]?){9}[0-9Xx]` *(khớp chuẩn độ dài ISBN-13 đầu `978`/`979` + 10 chữ số, hoặc ISBN-10 gồm 9 chữ số + 1 chữ số/`X`/`x`, cho phép tối đa 1 dấu `-`/khoảng trắng giữa các chữ số; từ chối chuỗi ngắn/sai độ dài như `1234` hay `123456789`)* |
| `Title` | `xs:string`, `minLength = 1`, `maxLength = 255`, không toàn khoảng trắng (`.*\S.*`) |
| `Authors/Author` | Ít nhất 1 phần tử (`minOccurs="1"`), `minLength = 1` |
| `Category` | `xs:string`, `minLength = 1`, `maxLength = 100` |
| `Publisher` | `xs:string` (bắt buộc trong `<Publication>`), `minLength = 1`, `maxLength = 150` |
| `Year` | `xs:integer`, khoảng hợp lệ từ `1450` đến `2100` |
| `Copy/@code` | `xs:string`, bắt buộc, pattern XSD 1.0: `[A-Za-z0-9\-_]{3,50}` |
| `Copy/@status` | Enumeration: `Available`, `Loaned`, `Reserved`, `Damaged`, `Lost`, `Inactive` |

> **Quyết định mở về ISBN checksum:** Hiện tại đề xuất đơn giản cho cả XSD và Backend DTO là kiểm tra cấu trúc và độ dài ISBN-10/13 theo pattern trên, **chưa bắt buộc kiểm tra chữ số checksum** (mod 10/11); nhóm xác nhận trước TV2 Phase 4 nếu muốn bật thêm checksum ở Backend.

### 3. Quy trình XML Import & Export (Transaction-Safe & UTF-8 chuẩn)

#### 3.1. XML Import (Zero Partial Update)
1. **Bước 1 — Validate XSD trước khi đụng Database:**
   - Endpoint `POST /api/xml/catalog/import` nhận `multipart/form-data` với field `file` (tùy chọn nhận thêm raw XML body).
   - Đọc stream XML qua `XmlReader` kết hợp `XmlSchemaSet` (`ValidationType.Schema`).
   - Thu thập toàn bộ `ValidationEventArgs` (bao gồm `LineNumber`, `LinePosition`, `Severity`, `Message`).
   - Nếu có **bất kỳ lỗi nào**, trả ngay `400 Bad Request` theo error envelope chuẩn (`camelCase` ở cả mảng `errors[]`) kèm thông tin dòng/cột/mức độ/thông báo. Không mở transaction, không ghi bất kỳ dòng nào vào SQL Server.
2. **Bước 2 — Kiểm tra logic nghiệp vụ & trùng lặp trong Transaction:**
   - Mở transaction: `await using var tx = await _db.Database.BeginTransactionAsync();`
   - Kiểm tra trùng `CopyCode` trong cùng file XML và trong Database hiện tại; nếu trùng gọi `await tx.RollbackAsync()` và trả `409 Conflict` (**zero partial updates**).
   - Với `Category`, `Publisher`, `Author`: tìm theo tên (case-insensitive), tạo mới nếu chưa tồn tại.
   - Với `Book`: tìm theo `ISBN` — nếu chưa có thì tạo `Book` mới, nếu đã có thì giữ thông tin `Book` hiện tại và gắn thêm các `Copy` mới vào sách đó.
3. **Bước 3 — Commit:**
   - Nếu toàn bộ hợp lệ, gọi `await _db.SaveChangesAsync()` và `await tx.CommitAsync()`, trả `200 OK` với `{ publicationsProcessed, booksCreated, copiesCreated, message }`.

#### 3.2. XML Export (UTF-8 chuẩn & Round-Trip Verification)
- Endpoint `GET /api/xml/catalog/export` phải trả về `Content-Type: application/xml; charset=utf-8` với XML declaration `<?xml version="1.0" encoding="utf-8"?>` khớp 100% với byte stream UTF-8 thực tế.
- **Lưu ý kỹ thuật .NET bắt buộc:** Tuyệt đối **không dùng `StringWriter` mặc định** khi serialize XML (vì `StringWriter` mặc định tạo khai báo `encoding="utf-16"`, trong khi HTTP controller lại gửi bytes UTF-8 khiến parser XML chặt như `lxml`/`xmllint` lỗi không parse được). Bắt buộc ghi trực tiếp ra `MemoryStream` bằng `XmlWriter` với `Encoding = new UTF8Encoding(false)` (hoặc lớp `Utf8StringWriter` override `Encoding => Encoding.UTF8`).
- **Tiêu chí Round-Trip:** Raw bytes tải trực tiếp từ `GET /api/xml/catalog/export` phải parse chặt thành công và validate lại với `schemas/library-catalog.xsd` đạt 100%.

### 4. Mapping XML vào Entity của TV1

| XML Node | Entity đích (TV1) | Ghi chú mapping |
|---|---|---|
| `Publication/ISBN` | `Book.ISBN` | Khóa nghiệp vụ nhận diện ấn phẩm |
| `Publication/Title` | `Book.Title` | |
| `Publication/Year` | `Book.PublicationYear` | |
| `Publication/Category` | `Category.Name` -> `Book.CategoryId` | Lookup hoặc insert |
| `Publication/Publisher` | `Publisher.Name` -> `Book.PublisherId` | Lookup hoặc insert |
| `Publication/Authors/Author` | `Author.Name` -> `BookAuthor` | Lookup hoặc insert nhiều-nhiều |
| `Copies/Copy/@code` | `Copy.CopyCode` | Unique trong toàn hệ thống |
| `Copies/Copy/@status` | `Copy.Status` | Enum/string hợp lệ |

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

| # | Chỉ số SSI-02 | Công thức thống nhất |
|---|---|---|
| 1 | **Active loans** | Tổng số `Loan` đang mở chưa trả: `COUNT(Loan WHERE Loan.Return == null)` (bao gồm cả `Active`, `Renewed` và tập con `Overdue` đang chưa trả; UI hiển thị rõ số `Overdue` ngay bên cạnh). |
| 2 | **Overdue loans** | Tập con của các phiếu chưa trả đã quá hạn: `COUNT(Loan WHERE Loan.Return == null AND Loan.DueDate < DateTime.UtcNow)`. |
| 3 | **Availability** | `AvailableCopies = COUNT(Copy WHERE Copy.Status == 'Available')`.<br>`ActiveInventoryCopies = COUNT(Copy WHERE Copy.Status NOT IN ('Lost', 'Inactive'))` *(giữ `Damaged` trong mẫu số tài sản hiện hữu nhưng không `Available` — chờ nhóm xác nhận nếu muốn loại thêm `Damaged`)*.<br>`AvailabilityRatePercent = ActiveInventoryCopies == 0 ? 0 : ROUND((AvailableCopies * 100.0) / ActiveInventoryCopies, 2)`. |
| 4 | **Monthly lending volume** | Nhóm các `Loan` có `Loan.LoanDate BETWEEN fromDate AND toDate` theo `(Year(LoanDate), Month(LoanDate))` định dạng `yyyy-MM`, đếm `COUNT(Loan.Id)`. |
| 5 | **Popular titles** | Nhóm `Loan` có `Loan.LoanDate BETWEEN fromDate AND toDate` theo `BookId`, đếm `BorrowCount = COUNT(Loan.Id)`, sắp xếp giảm dần theo `BorrowCount` (rồi tăng dần theo `Title`), mặc định lấy **Top 5** (`top=5`). |
| 6 | **Inactive items** | Thống kê ở **mức `Book`**: trả về các `Book` có `LoansInPeriod == 0` (trong `[fromDate, toDate]`) **hoặc** có `InactiveOrLostCopies > 0` (số `Copy` thuộc `Book` có `Status IN ('Inactive', 'Lost', 'Damaged')`). |
| 7 | **Average loan duration** | Tính trên các `Loan` đã trả có `Loan.Return.ReturnDate BETWEEN fromDate AND toDate`: `ROUND(AVG(MAX(0, (Loan.Return.ReturnDate - Loan.LoanDate).TotalHours / 24.0)), 2)` (SQL: `ROUND(AVG(CASE WHEN ReturnDate > LoanDate THEN DATEDIFF(MINUTE, LoanDate, ReturnDate) / 1440.0 ELSE 0 END), 2)`). |

### 2. Xử lý Cancelled / Inactive Records

- **Cancelled / Expired `Reservation`:** Không tính vào hàng đợi đang chờ, không chặn gia hạn sách.
- **Inactive / Lost `Copy`:** Loại khỏi mẫu số `ActiveInventoryCopies` khi tính `AvailabilityRatePercent`, đồng thời hiển thị trong bảng `InactiveItems` ở mức `Book` để `LibraryManager` theo dõi.
- **Damaged `Copy`:** Không tính là `Available`, vẫn giữ trong `ActiveInventoryCopies` và được đánh dấu ở cột `InactiveOrLostCopies` của `InactiveItems` (chờ nhóm xác nhận lại nếu muốn tách riêng).
- **Waived `Penalty`:** Không cộng vào tổng tiền đã thu (`Payment`), giữ riêng trạng thái `Waived` kèm `WaiveReason`.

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

## 4. Bộ dữ liệu mẫu kiểm thử công thức thống kê (Khớp 100% công thức trên)

Giả sử trong Seed Data (filter `fromDate=2026-10-01`, `toDate=2026-12-31`, `categoryId=All`):

| Kịch bản dữ liệu mẫu | Giá trị mong đợi |
|---|---|
| 10 `Copy` hoạt động (`Available`: 6, `Loaned`: 3, `Reserved`: 1), 1 `Copy` `Damaged` (không Available), 2 `Copy` `Inactive`/`Lost` | `ActiveInventoryCopies = 11` (nếu giữ `Damaged`), `AvailableCopies = 6`, `AvailabilityRatePercent = ROUND(6 * 100.0 / 11, 2) = 54.55%` *(nếu bỏ `Damaged` sẽ là `60.00%` — TV2 & TV4 kiểm tra theo lựa chọn đã chốt của nhóm)* |
| 3 `Loan` chưa trả (`Loan.Return == null`): 2 phiếu còn hạn, 1 phiếu quá hạn (`DueDate < UtcNow`) | `ActiveLoans = 3`, `OverdueLoans = 1` |
| 2 `Loan` đã trả (`Loan.Return != null`) trong kỳ: phiếu A đúng `96 giờ` (`4.00 ngày`), phiếu B đúng `192 giờ` (`8.00 ngày`) | `AverageLoanDurationDays = (4.00 + 8.00) / 2 = 6.00` ngày |
| Tháng 10 có 2 phiếu mượn, Tháng 11 có 3 phiếu mượn | `MonthlyLendingVolume`: `2026-10 -> 2`, `2026-11 -> 3` |
| Sách X mượn 3 lần, Sách Y mượn 2 lần, Sách Z mượn 0 lần | `PopularTitles` (Top 5): #1 Sách X (3), #2 Sách Y (2); `InactiveItems` (Book-level): có Sách Z (`loansInPeriod = 0`) |

*(Khi TV1 hoàn thiện Seed Data chính thức ở Phase 7, TV2 và TV4 sẽ cập nhật lại bảng đối chiếu theo đúng dữ liệu seed thực tế.)*
