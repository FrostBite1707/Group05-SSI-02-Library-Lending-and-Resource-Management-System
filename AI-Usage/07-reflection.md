# 07 — Reflection & Mandatory Trackers

Tài liệu tổng hợp đánh giá phản biện về hiệu quả, rủi ro khi dùng AI của cả 4 thành viên (**TV1**, **TV2**, **TV3**, **TV4**) và theo dõi hai yêu cầu chấm điểm bắt buộc của đề tài **SSI-02**.

---

## 1. Tracker: Tối thiểu 3 trường hợp AI suggestion bị Modified hoặc Rejected

> **Yêu cầu bắt buộc:** Final Report phải phân tích chi tiết **>= 3 trường hợp** nhóm đã chỉnh sửa (`Modified`) hoặc từ chối (`Rejected`) đề xuất của AI kèm lý do kỹ thuật/nghiệp vụ xác thực. Dưới đây tổng hợp đầy đủ các trường hợp đã xác minh của **TV2** (4 trường hợp), **TV1** (4 trường hợp) và **TV3** (1 trường hợp).

| # | Mã lượt (`AI-ID`) | Thành viên | Mảng SSI-02 | Trạng thái | Tóm tắt đề xuất ban đầu & Lý do chỉnh sửa/từ chối |
|---|---|---|---|---|---|
| 1 | `AI-TV2-001` | `TV2` | Deployment / DevOps | `Modified` | Loại bỏ đề xuất kiến trúc phức tạp dư thừa (Microservices/CQRS/Redis), không tạo project BE/FE giả để làm xanh CI, và cố định đường dẫn `sqlcmd` sang `/opt/mssql-tools18/bin/sqlcmd` cho SQL Server 2022 CU16. |
| 2 | `AI-TV2-002` | `TV2` | XML / XSD | `Modified` | Sửa lỗi AI đặt neo `^` và `$` trong `<xs:pattern>` của W3C XSD 1.0 (vốn tự neo toàn chuỗi và coi `^`/`$` là ký tự literal), đồng thời siết `IsbnType` (`minLength=10`/`maxLength=17`) để từ chối chuỗi ngắn `1234`, `123456789`. |
| 3 | `AI-TV2-003` | `TV2` | XML Export / Docker | `Modified` | Từ chối dùng `StringWriter` mặc định của .NET khi serialize XML Export (vì sinh khai báo `encoding="utf-16"` lệch byte stream UTF-8 gây lỗi `lxml`/`xmllint`), thay bằng `MemoryStream` + `XmlWriter` với `new UTF8Encoding(false)` không BOM; chỉ gỡ `profiles:` sau khi kiểm chứng 3 container healthy. |
| 4 | `AI-TV2-004` | `TV2` | `main` Baseline Integration (XML / Reports / Security / DevOps) | `Rejected` & `Modified` | Từ chối sửa đè model/controller của TV1; sửa overload `MappingHelpers.ToUserResponse` thành `ToUserResponseWithReaderId` để giải quyết lỗi biên dịch `CS0121` ở `UsersController.cs`; lọc `ExportCatalogAsync` theo `Copies.Any() && BookAuthors.Any()` để 7.300 sách CSV chưa có bản sao không làm phình file XML export; sửa `CopyCodeType` về `[A-Za-z0-9\-]{4,30}` và `Publication minOccurs="0"`; suy diễn `Overdue` từ `LoanStatus.ACTIVE` trên `main`; trung hòa CSV formula injection CWE-1236; bắt buộc `JWT_SECRET:?` và non-root `USER app`. |
| 5 | `AI-TV1-002` | `TV1` | Catalogue & Schema (`Claude Sonnet 5.5`) | `Modified` | Claude thiết kế DB theo cú pháp PostgreSQL (`~`, `::date`, `CURRENT_DATE`), ghi nhầm `GET /penalties/calculate` trong Assumption #4 và nhắc tới 19 bảng (`xml_import_logs`, `ai_usage_logs`) nhưng bỏ sót chi tiết mục `1.18`–`1.19`. TV1 đính chính thành `POST /penalties/calculate`, đánh dấu chuyển đổi sang SQL Server và không tự bịa 2 bảng thiếu schema. |
| 6 | `AI-TV1-003` | `TV1` | Catalogue & Schema (EF Core) | `Modified` | Chuyển đổi toàn bộ `CHECK` từ PostgreSQL sang T-SQL (`LIKE`, `NOT LIKE`, `CAST`), bổ sung `.HasFilter(...)` cho cả các cột unique nullable (`readers.user_id`, `loans.reservation_id`, `payments.reference_no`) và đặt `DeleteBehavior.Restrict` để tránh lỗi multiple cascade paths của SQL Server. |
| 7 | `AI-TV1-004` / `AI-TV1-005` | `TV1` | DTO & Input Validation | `Modified` | Rà soát việc thiết kế DTO bỏ trống Section 11–12 (XML/AI logs chờ TV2); khi code C#, bổ sung `[JsonConverter(typeof(JsonStringEnumConverter))]` + `RoleName`/`RenewBlockReason` vào `Enums.cs`, mở rộng `ReturnLoanRequest` hỗ trợ cả `POST /loans/{loanId}/return` và `POST /returns`, và tách `CreatePaymentResponse : PaymentResponse`. |
| 8 | `AI-TV1-006` | `TV1` | Backend API & RBAC | `Modified` | Sửa lỗi biên dịch `CS1061` do AI gọi `context.Request.Path.Value` trên `ActionContext` tại `Program.cs:122` (đổi sang `context.HttpContext.Request.Path.Value`); chuẩn hóa toàn bộ phản hồi lỗi `400`/`401`/`403`/`404`/`409`/`500` về `ErrorResponse`; tách quyền dashboard giữa `LIBRARIAN` (operational) và `LIBRARY_MANAGER`/`ADMINISTRATOR` (analytics). |
| 9 | `AI-TV3-002` | `TV3` | Frontend Setup | `Modified` | Từ chối stack React + TypeScript + Vite (Node.js) do AI đề xuất mặc định, chuyển toàn bộ Frontend sang **ASP.NET Core MVC (.NET 8)** để đồng nhất hệ sinh thái `.NET` và tránh thêm runtime Node/npm. |
| 10 | `AI-TV1-009` / `AI-TV3-005` / `AI-TV4-001` | `TV1`, `TV3`, `TV4` | Completion, Concurrency, 401 & Mobile UX (`feat/complete-ssi02`) | `Modified` | Phát hiện và sửa 3 lỗi thực tế qua kiểm thử động: (a) `CirculationService.CreateLoanAsync` kiểm tra quota/copy ngoài transaction -> chuyển vào trong transaction với SQL Server `WITH (UPDLOCK, HOLDLOCK)` + atomic conditional `ExecuteUpdateAsync` (kèm `SemaphoreSlim` cho InMemory test); (b) `UnauthorizedApiException` kế thừa `ApiException` khiến controller `catch (ApiException)` nuốt lỗi `401` trước khi `UnauthorizedExceptionFilter` xóa session -> tách cây kế thừa để `401` luôn redirect `/Account/Login`; (c) Playwright viewport `390x844` phát hiện footer tràn ngang (`scrollWidth=455 > 390`) -> sửa CSS layout và xác minh lại `scrollWidth=390 == innerWidth=390`. |

---

## 2. Tracker: 1 Business Rule được chỉnh sửa sau Boundary Testing

> **Yêu cầu bắt buộc:** Ghi nhận ít nhất **1 business rule được rà soát và điều chỉnh** dựa trên kết quả kiểm thử giá trị biên (**Boundary Testing**) do TV4 phối hợp TV1/TV2 thực hiện.

- **Phần TV1 Core Circulation, Validation & Concurrency (`CirculationService.cs`, `ReaderService.cs`, `UsersController.cs`) — `RESOLVED` (Xem chi tiết bằng chứng tại [tests/evidence/boundary-rule-revision.md](../tests/evidence/boundary-rule-revision.md)):**
  - **Rule ban đầu trước Boundary & Concurrency Testing:**
    - `POST /api/auth/register` không tự tạo `Membership`, khiến người dùng vừa đăng ký xong không thể mượn/đặt trước sách ngay.
    - `CreateLoanAsync` kiểm tra `Membership`, `MaxActiveLoans`, `UnpaidPenalties` và `Copy.Status` **trước** khi mở transaction, tạo khe hở race condition khi 2 request mượn đồng thời cùng 1 `Copy` hoặc tại slot hạn mức cuối cùng; `CreatePaymentAsync`/`WaivePenaltyAsync` chưa khóa hàng chống thu phạt trùng.
    - `Loan` chưa lưu `LoanStatusHistory` khi chuyển trạng thái (`ACTIVE -> RENEWED -> OVERDUE -> RETURNED/LOST`); `POST /api/penalties/{id}/waive` yêu cầu `Reason` tối thiểu 5 ký tự (gây `400` với lý do ngắn hợp lệ từ UI); `Isbn13Attribute` từ chối ISBN-13 có dấu gạch nối chuẩn (ví dụ `978-0-13-235088-4`); `UsersController` chưa có `PUT /api/users/{id}/role` & `/status` và chưa chặn Admin tự hạ quyền/tự khóa.
  - **Kịch bản Boundary & Concurrency Testing phát hiện vấn đề & Rule sau khi chỉnh sửa (`VERIFIED`):**
    1. **Auto-Membership trên Register:** `POST /api/auth/register` tự tạo `Membership` `Standard` (`ACTIVE`, 1 năm) trong cùng transaction -> xác minh register xong mượn & trả sách được ngay (`201`/`200`).
    2. **Concurrency & Exact-Quota Boundary:** Đưa toàn bộ kiểm tra vào trong transaction kèm SQL Server `WITH (UPDLOCK, HOLDLOCK)` trên `readers`/`penalties` và atomic conditional `ExecuteUpdateAsync` trên `copies`/`loans`/`penalties` -> xác minh 2 request song song cùng `Copy` trả `[201, 409]`, tại slot cuối hạn mức trả `[201, 409]`, và thu phạt song song trả `[201, 409]` với `balance = 0` trên cả xUnit (`45/45`) lẫn SQL Server thật (`27/27`).
    3. **Overdue Due-Date Boundary & `LoanStatusHistory`:** Bổ sung bảng `loan_status_history` (migration `20261215131832_AddLoanStatusHistory`) và `GET /api/loans/{id}/history`; xác minh trả đúng ngày `DueDate` tạo `0` phạt, trả trễ tạo phạt đúng công thức và ghi chuỗi `ACTIVE -> OVERDUE -> RETURNED`.
    4. **Input Boundaries & Admin Self-Lockout Guard:** Chuẩn hóa ISBN-13 chấp nhận dấu gạch nối kèm kiểm tra checksum modulo-10; chỉnh `Waive` `reason` về `1..255` ký tự (`0`/`256` -> `400`, `255` -> `200`); chuẩn hóa pagination 1-based (`0 -> 1`); thêm `PUT /api/users/{id}/role` & `/status` chặn tự hạ quyền/tự vô hiệu hóa với `409 Conflict`.
  - **Kiểm chứng độc lập của TV4 (regression `2026-12-15` trên `main` `32412fc`, runner `tests/api-collection/`, DB LocalDB mới) — bằng chứng trước/sau cho rule đã chỉnh:**
    - `WaivePenaltyRequest.Reason`: **trước** (`d69abd8`, run `1215124606`) 4 ký tự → `400`, 5 → `200`; **sau** (run `1215155428`) rỗng / toàn khoảng trắng / 256 → `400`, 1 và 255 → `200` (`TC-BND-018`).
    - Register tự tạo membership: độc giả vừa đăng ký mượn ngay → `201` (`TC-AUTH-007`).
    - Concurrency: `TC-CONC-002/003/004` từ sai 4–5/5 lượt (BUG-02/03/04) → đúng 5/5 lượt; `TC-INV-008` = 0 vi phạm.
    - `LoanStatusHistory`: `TC-RET-004` chuỗi `ACTIVE → RENEWED → RENEWED → RETURNED`.
  - **Rule biên còn mở (chưa đổi code, ứng viên chỉnh tiếp):** hết hạn giữ chỗ `HoldExpiresAt` (BUG-10, `TC-BND-012`), ngưỡng nợ phạt `>= BlockThreshold` vs `> 0` (BUG-14, `TC-BND-023`), quy tắc năm xuất bản DTO/XSD/export (BUG-12, `TC-BND-020/026`), ISBN-10 qua API (BUG-13, `TC-BND-017`). Chi tiết: `tests/evidence/test-plan.md` §5, §7.
- **Phần TV2 XML/Reporting Boundary Adjustments (đã xác minh & áp dụng trong phạm vi TV2):**
  - **Biên `CopyCodeType` và `Publication minOccurs="0"` trong `library-catalog.xsd`:**
    - *Rule ban đầu:* XSD mẫu ban đầu cho phép `Copy/@code` theo `[A-Za-z0-9\-_]{3,50}` và bắt buộc `<Publication>` có ít nhất 1 phần tử (`minOccurs="1"`).
    - *Kịch bản biên phát hiện vấn đề:* Kiểm tra đối chiếu ràng buộc SQL Server `CK_copies_copy_code` (`[A-Z0-9-]{4,30}`) cho thấy mã `ABC` (3 ký tự) hoặc `COPY_01` (dấu `_`) pass XSD nhưng sẽ lỗi DB `CHECK` constraint; đồng thời export danh mục rỗng (`0` sách có bản sao) tạo `<LibraryCatalog />` bị XSD từ chối.
    - *Rule sau khi chỉnh sửa:* Chuẩn hóa `CopyCodeType` trong cả `schemas/library-catalog.xsd` và `src/Backend/LibraryManagement/Schemas/library-catalog.xsd` về `[A-Za-z0-9\-]{4,30}` (và uppercase hóa trong `XmlCatalogService`) + đặt `Publication minOccurs="0"`, đồng thời lọc `ExportCatalogAsync` theo `Copies.Any() && BookAuthors.Any()` để không xuất 7.300 sách CSV chưa có bản sao.

---

## 3. Ứng viên cho Boundary Testing (TV4 — từ Phase 2, chạy chính thức ở TV4 Phase 3)

- Đã chạy chính thức ở TV4 Phase 3 (`run_phase34_tests.py --phase 3`) trên `d69abd8` và chạy lại trên `32412fc` — kết luận từng giả thuyết `BH-01..06` ở `tests/evidence/test-plan.md` §5.
- BR-04 chỉ chặn gia hạn khi reservation `PENDING`, bỏ sót `READY` (BUG-05, `TC-REN-004`) — vẫn còn trên `32412fc`.

---

## 4. Tracker: Bao phủ 6 hạng mục AI-Usage bắt buộc của SSI-02 (TV4 cập nhật `2026-12-15`)

| Hạng mục | Mã `AI-*` đã có | Trạng thái |
|---|---|---|
| `catalogue` | `AI-TV1-002`, `AI-TV1-003`, `AI-TV2-002` | Có |
| `overdue logic` | `AI-TV1-006`, `AI-TV1-009` | Có — rule revised sau boundary testing có bằng chứng trước/sau (§2) |
| `search` | `AI-TV1-006`, `AI-TV1-008` | Có |
| `reports` | `AI-TV2-003`, `AI-TV2-004` | Có |
| `tests` | `AI-TV3-004`, `AI-TV4-001`, `AI-TV4-003`..`AI-TV4-006` | Có |
| `deployment` | `AI-TV2-001`, `AI-TV2-004`, `AI-TV2-005`, `AI-TV3-003`, `AI-TV4-002` | Có — đã deploy Azure (theo `deployed-e2e-report.md`) |

**Git (Mục IV):** mọi thành viên cần commit/PR cá nhân. Phần TV4 (P1–P5, regression sau PR #8) nằm ở PR #9 (nhánh `docs/tv4-test-plan`).

---

## 5. Nhận xét & Bài học kinh nghiệm (Tổng hợp TV1, TV2, TV3, TV4)

- **Giai đoạn khởi tạo (`2026-12-03`, TV2):** AI giúp tăng tốc việc chuẩn hóa tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`) và khung kiểm soát chất lượng (`AI-Usage/`), nhưng con người bắt buộc phải kiểm soát phạm vi để tránh overengineering, tránh tạo mã giả và đảm bảo mọi thông số môi trường (như image SQL Server và path `/opt/mssql-tools18/bin/sqlcmd`) khớp thực tế.
- **Giai đoạn thiết kế & triển khai Backend lõi (`2026-12-04`–`2026-12-05`, TV1):** Kết hợp `Claude Sonnet 5.5` cho bước thiết kế DB/DTO và `Gemini 4.0 Hydrogen` cho bước sinh code C# giúp phân tách rõ tầng thiết kế và cài đặt; tuy nhiên vẫn phải đọc phản biện từng mục để sửa lỗi PostgreSQL vs SQL Server, bỏ sót bảng log, sai HTTP method (`GET` -> `POST /penalties/calculate`), và lỗi biên dịch framework (`ActionContext.HttpContext`).
- **Giai đoạn Frontend MVC & XML/XSD (`2026-12-09`–`2026-12-14`, TV2 & TV3):** Kiểm chứng bằng công cụ thật (W3C XSD 1.0 validator, `.NET 8` Release build/publish) giúp phát hiện nhanh lỗi regex `^...$` trong XSD 1.0 và loại bỏ sớm sự phụ thuộc Node.js/Vite.
- **Giai đoạn Seed CSV & Tích hợp trên nền `main` (`2026-12-15`, TV1 & TV2):** Khảo sát dữ liệu CSV trước khi seed là bắt buộc (`page_count = 0.0` -> `null`, gộp hoa/thường theo collation SQL Server). Khi tích hợp TV2 lên `main` (`src/Backend/LibraryManagement/`), việc giữ nguyên ranh giới sở hữu TV1/TV3 theo `AGENTS.md` đòi hỏi dùng cơ chế không xâm lấn (`ApiRoutePrefixConvention`, non-breaking DTO aliases, `ToUserResponseWithReaderId`) đồng thời ghi nhận trung thực các chênh lệch contract TV1 BE <-> TV3 FE để nhóm xử lý minh bạch.
- **Giai đoạn QA Phase 1–2 (`2026-12-14`–`2026-12-15`, TV4):** Test plan viết trước từ tài liệu cần được đối chiếu lại với code thật trước khi chạy (role, route, enum, phân trang khác contract). Test đồng thời (barrier) phát hiện 3 lỗi nghiêm trọng mà test tuần tự bỏ sót: vượt `MaxActiveLoans`, thu phạt 2 lần, pay/waive cùng thành công — bằng chứng rằng kiểm tra rồi ghi trong transaction mặc định không chống được race condition.
- **Giai đoạn Hoàn thiện Contract, Concurrency, QA & E2E (`2026-12-15`, TV1, TV3 & TV4 trên `feat/complete-ssi02`):** Kiểm thử thực tế trên trình duyệt thật (Playwright) và SQL Server thật chứng minh giá trị không thể thay thế của human/automated verification: phát hiện sớm lỗi `UnauthorizedApiException` bị nuốt bởi `catch (ApiException)`, lỗi tràn ngang footer ở mobile `390x844` (`455px`), và các khe hở race condition ngoài transaction — tất cả đều được sửa dứt điểm và xác minh xanh (`45/45` xUnit, `27/27` Live API, `11/11` SQL-vs-API reconciliation, `0` lỗi console/HTTP 5xx). Đồng thời nhóm giữ nguyên tắc trung thực tuyệt đối: không đánh dấu hoàn thành các hạng mục còn chờ yếu tố bên ngoài (Public Cloud Deployment TV2 P8–P9 / TV3 P7 và quay Demo Video MP4).
- **Giai đoạn đối chiếu & regression sau PR #8 (`2026-12-15`, TV4):** Hai nhánh làm song song đã tạo ra hai test plan và hai bộ nhật ký `AI-TV4-*` trùng số; khi gộp, TV4 giữ ID đã merge trên `main` và đánh số lại phần của mình (`AI-TV4-003..006`). Chạy lại runner độc lập trên code mới xác nhận 11/19 bug đã đóng, nhưng cũng cho thấy một bộ test xanh (`45/45`) chưa đủ để kết luận `DONE`: BUG-05 (gia hạn khi có reservation `READY`) vẫn còn vì xUnit chỉ phủ trạng thái `PENDING`.
