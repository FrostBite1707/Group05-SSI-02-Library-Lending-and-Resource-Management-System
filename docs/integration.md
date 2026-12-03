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

| Phần tử / Thuộc tính | Ràng buộc XSD |
|---|---|
| `ISBN` | Pattern chuẩn ISBN-10 hoặc ISBN-13 (ví dụ `^(97[89][- ]?)?[0-9]{9,13}[0-9Xx]?$` hoặc chuỗi non-empty giới hạn 10–20 ký tự) |
| `Title` | `xs:string`, `minLength = 1`, `maxLength = 255` |
| `Authors/Author` | Ít nhất 1 phần tử (`minOccurs="1"`), `minLength = 1` |
| `Category` | `xs:string`, `minLength = 1`, `maxLength = 100` |
| `Publisher` | `xs:string`, `minLength = 1`, `maxLength = 150` |
| `Year` | `xs:integer`, khoảng hợp lệ từ `1450` đến `2100` |
| `Copy/@code` | `xs:string`, bắt buộc, pattern `^[A-Za-z0-9\-_]{3,50}$` |
| `Copy/@status` | Enumeration: `Available`, `Loaned`, `Reserved`, `Damaged`, `Lost`, `Inactive` |

### 3. Quy trình XML Import & Transaction Handling (Zero Partial Update)

1. **Bước 1 — Validate XSD trước khi đụng Database:**
   - Đọc stream XML qua `XmlReader` kết hợp `XmlSchemaSet` (`ValidationType.Schema`).
   - Thu thập toàn bộ `ValidationEventArgs` (bao gồm `LineNumber`, `LinePosition`, `Severity`, `Message`).
   - Nếu có **bất kỳ lỗi nào**, trả ngay `400 Bad Request` kèm danh sách lỗi chi tiết. Không mở transaction, không ghi bất kỳ dòng nào vào SQL Server.
2. **Bước 2 — Kiểm tra logic nghiệp vụ & trùng lặp trong Transaction:**
   - Mở transaction: `await using var tx = await _db.Database.BeginTransactionAsync();`
   - Kiểm tra trùng `CopyCode` trong file XML và trong Database hiện tại.
   - Với `Category`, `Publisher`, `Author`: tìm theo tên (case-insensitive), tạo mới nếu chưa tồn tại.
   - Với `Book`: tìm theo `ISBN` (hoặc tạo mới), gắn các `Copy`.
   - Nếu xảy ra lỗi (ví dụ trùng `CopyCode` ở bản ghi thứ 3), gọi `await tx.RollbackAsync()` và trả `409 Conflict` / `400 Bad Request` với thông báo cụ thể. **Không cập nhật Database một phần.**
3. **Bước 3 — Commit:**
   - Nếu toàn bộ hợp lệ, gọi `await _db.SaveChangesAsync()` và `await tx.CommitAsync()`.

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
2. **`samples/xml/catalog-invalid-schema.xml`:** Vi phạm XSD (thiếu `<Authors>`, `Year` là `1200` hoặc chuỗi chữ, `status="Broken"`).
3. **`samples/xml/catalog-invalid-business.xml`:** Đúng cấu trúc XSD nhưng chứa `Copy/@code` bị trùng lặp trong cùng file hoặc thiếu dữ liệu nghiệp vụ để chứng minh cơ chế rollback không ghi một phần vào DB.

---

## Phần B. Data Aggregation, Dashboard & Reports

### 1. Công thức thống kê cho 7 chỉ số SSI-02

Quy ước chung:
- Tham số lọc ngày: `fromDate` (mặc định đầu năm/30 ngày gần nhất, tính từ `00:00:00Z`) và `toDate` (tính đến `23:59:59.999Z` cùng ngày — **inclusive boundary**).
- Tham số chiều nghiệp vụ (business dimension): `categoryId` (tùy chọn), `loanStatus` (tùy chọn).
- `AsOfDate` cho trạng thái hiện tại là thời điểm UTC hiện tại (`DateTime.UtcNow`).

| # | Chỉ số SSI-02 | Công thức & Logic tính toán |
|---|---|---|
| 1 | **Active loans** | Số bản ghi `Loan` có `Status IN ('Active', 'Renewed')` (hoặc chưa có `ReturnDate`), lọc theo `Category` nếu chọn filter. |
| 2 | **Overdue loans** | Số bản ghi `Loan` chưa trả (`ReturnDate IS NULL`) và `DueDate < DateTime.UtcNow` (hoặc `Status == 'Overdue'`). |
| 3 | **Availability** | `AvailableCopies = COUNT(Copy WHERE Status == 'Available')`.<br>`ActiveInventoryCopies = COUNT(Copy WHERE Status NOT IN ('Lost', 'Inactive'))`.<br>`AvailabilityRate (%) = ActiveInventoryCopies == 0 ? 0 : ROUND((AvailableCopies * 100.0) / ActiveInventoryCopies, 2)`. |
| 4 | **Monthly lending volume** | Nhóm các bản ghi `Loan` có `LoanDate BETWEEN fromDate AND toDate` theo `(Year(LoanDate), Month(LoanDate))`, đếm `COUNT(Loan.Id)`. |
| 5 | **Popular titles** | Nhóm `Loan` (trong `fromDate..toDate`) theo `BookId`, đếm số lượt mượn `BorrowCount`, sắp xếp giảm dần theo `BorrowCount`, lấy Top N (mặc định Top 5 hoặc Top 10). |
| 6 | **Inactive items** | Các `Book` hoặc `Copy` không có lượt `Loan` nào trong khoảng `[fromDate, toDate]`, hoặc `Copy.Status IN ('Inactive', 'Damaged', 'Lost')` (hiển thị kèm lý do/trạng thái phân biệt rõ). |
| 7 | **Average loan duration** | Tính trên các `Loan` đã có `ReturnDate` trong khoảng `[fromDate, toDate]`: `AVG(DATEDIFF(DAY, LoanDate, ReturnDate))` (hoặc tính theo giờ chia 24.0 làm tròn 2 chữ số thập phân; giá trị tối thiểu 0 ngày). |

### 2. Xử lý Cancelled / Inactive Records

- **Cancelled `Reservation`:** Không tính vào hàng đợi đang chờ, không chặn gia hạn sách.
- **Inactive / Lost `Copy`:** Loại khỏi mẫu số `ActiveInventoryCopies` khi tính tỷ lệ `Availability` để phản ánh đúng số sách có thể phục vụ, đồng thời vẫn thống kê riêng trong danh sách **Inactive items** để `LibraryManager` theo dõi.
- **Waived `Penalty`:** Không cộng vào tổng tiền đã thu (`Payment`), giữ riêng trạng thái `Waived` để audit.

### 3. Yêu cầu Dashboard & Reports

- **Ít nhất 3 KPIs:**
  1. `Active Loans` (Số phiếu đang mượn)
  2. `Overdue Loans` (Số phiếu quá hạn)
  3. `Availability Rate (%)` (Tỷ lệ bản sao sẵn sàng)
  4. *(Bổ sung)* `Average Loan Duration (days)`
- **1 Grouped Summary Table:** Thống kê theo `Category` (`CategoryName`, `TotalCopies`, `AvailableCopies`, `LoanCount`, `OverdueCount`).
- **2 loại biểu đồ:**
  1. **Bar / Line Chart:** `Monthly Lending Volume` (Lưu lượng mượn theo tháng).
  2. **Horizontal Bar / Doughnut Chart:** `Popular Titles` hoặc `Copy Status / Category Availability`.
- **Filters:**
  - Date filter: `fromDate`, `toDate`.
  - Business-dimension filter: `categoryId` (Thể loại) / `status`.
- **Drill-down:** Click vào một dòng trong bảng thống kê theo `Category`, hoặc thẻ KPI `Overdue Loans`, hoặc cột tháng -> gọi `GET /api/reports/drill-down` hiển thị danh sách bản ghi `Loan` / `Copy` chi tiết tương ứng.
- **Export:** Tải xuống báo cáo tổng hợp ở định dạng `CSV`, `JSON` hoặc `XML` qua `GET /api/reports/export?format=csv`.

---

## 4. Bộ dữ liệu mẫu kiểm thử công thức thống kê (Cho TV4 đối chiếu)

Giả sử trong Seed Data (khi filter từ `2026-10-01` đến `2026-12-31`, `Category = All`):

| Kịch bản dữ liệu mẫu | Giá trị mong đợi |
|---|---|
| 10 `Copy` đang lưu thông (`Available`: 6, `Loaned`: 3, `Reserved`: 1), 2 `Copy` `Inactive`/`Lost` | `ActiveInventoryCopies = 10`, `AvailableCopies = 6`, `AvailabilityRate = 60.00%` |
| 3 `Loan` chưa trả: 2 phiếu còn hạn, 1 phiếu quá hạn | `ActiveLoans` (đang mở chưa trả) = 3 (trong đó `OverdueLoans` = 1; tách rõ 2 `Active` + 1 `Overdue` trên UI) |
| 2 `Loan` đã trả trong kỳ: phiếu A mượn 4 ngày, phiếu B mượn 8 ngày | `AverageLoanDurationDays = (4 + 8) / 2 = 6.00` ngày |
| Tháng 10 có 2 phiếu mượn, Tháng 11 có 3 phiếu mượn | `MonthlyVolume`: `2026-10 -> 2`, `2026-11 -> 3` |
| Sách X mượn 3 lần, Sách Y mượn 2 lần, Sách Z mượn 0 lần | `PopularTitles`: #1 Sách X (3), #2 Sách Y (2); `InactiveItems`: có Sách Z |

*(Khi TV1 hoàn thiện Seed Data chính thức ở Phase 7, TV2 và TV4 sẽ cập nhật lại bảng đối chiếu theo đúng dữ liệu seed thực tế.)*
