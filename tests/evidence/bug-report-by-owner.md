# Bug Report theo người phụ trách — TV4 QA (`2026-12-15`)

> Nguồn: `tests/evidence/test-plan.md` §7 — kiểm thử thật trên `main` `d69abd8` (Backend `dotnet run` + LocalDB, Frontend MVC local).  
> Evidence: `tests/evidence/p2/` (API/Concurrency), `p3/` (Boundary/XML), `p4/` (Report), `p5-local/` (E2E qua Frontend).  
> Mỗi mục dưới đây viết sẵn để dán thành 1 GitHub Issue (tiêu đề = dòng `###`). Sau khi sửa, báo TV4 để chạy regression:  
> `python tests/api-collection/run_api_tests.py ...` / `run_phase34_tests.py --phase 3|4 ...` / `run_local_e2e.py ...` (xem `tests/api-collection/README.md`).

**Thứ tự ưu tiên đề xuất:** BUG-16, 17, 18 (chặn toàn bộ luồng E2E bắt buộc) → BUG-01 (yêu cầu bắt buộc của đề) → BUG-02, 03, 04 (sai tiền/hạn mức khi đồng thời) → các bug còn lại.

---

## TV1 — Backend & Database

### [BUG-01][Critical] Thiếu `LoanStatusHistory` (multi-step workflow có status history)
- **Test:** `TC-SMK-004`, `TC-RET-004`
- **Hiện tại:** DB không có bảng history; `GET /api/loans/{id}` không có `statusHistory`.
- **Mong đợi:** Mỗi chuyển trạng thái `Loan` (tạo, gia hạn, quá hạn, trả) ghi 1 bản ghi (`FromStatus`, `ToStatus`, `ChangedAt`, `ChangedBy`, `Note`) và trả về trong `GET /loans/{id}` — yêu cầu bắt buộc của đề bài (`docs/requirements.md` §6).

### [BUG-02][Critical] Vượt `MaxActiveLoans` khi 2 request mượn đồng thời
- **Test:** `TC-CONC-002`, `TC-INV-008`
- **Tái hiện:** Độc giả Standard có 4 loan mở; gửi đồng thời 2 `POST /api/loans` với 2 bản sao khác nhau → 4–5/5 lượt cả hai `201`, độc giả có 6 loan.
- **Nguyên nhân (đọc code):** `CirculationService.CreateLoanAsync` đếm loan mở **trước** khi mở transaction, không khóa hàng `readers`.
- **Gợi ý:** Mở transaction trước, `SELECT ... FROM readers WITH (UPDLOCK, HOLDLOCK) WHERE reader_id = @id` rồi mới đếm (như `docs/architecture.md` §7.1).

### [BUG-03][Critical] Thu tiền phạt 2 lần khi 2 thanh toán đồng thời
- **Test:** `TC-CONC-003`, `TC-INV-008`
- **Tái hiện:** 2 `POST /api/penalties/{id}/payments` đồng thời, mỗi request trả đủ tiền → 4–5/5 lượt cả hai `201`, có 2 bản ghi `payments`.
- **Gợi ý:** Cập nhật atomic có điều kiện (`UPDATE penalties SET ... WHERE penalty_id=@id AND status IN ('UNPAID','PARTIALLY_PAID') AND amount - amount_paid >= @amount`), kiểm tra `affectedRows == 1`, nếu 0 trả `409`.

### [BUG-04][High] Pay và Waive đồng thời cùng báo thành công
- **Test:** `TC-CONC-004`
- **Tái hiện:** `payments` (librarian) và `waive` (manager) đồng thời → cả hai thành công (`201` + `200`), DB cuối `PAID`, người duyệt miễn phạt được báo `WAIVED`.
- **Gợi ý:** Cùng cơ chế cập nhật atomic như BUG-03 cho `Waive` (`WHERE status = 'UNPAID'`).

### [BUG-05][High] Gia hạn không bị chặn khi người khác có reservation `READY`
- **Test:** `TC-REN-004`
- **Hiện tại:** `RenewLoanAsync` chỉ kiểm tra reservation `PENDING`.
- **Mong đợi (BR-04):** Chặn khi có reservation của độc giả khác ở `PENDING` **hoặc** `READY` → `409 RENEWAL_BLOCKED_RESERVED`.

### [BUG-10][High] Không có cơ chế hết hạn giữ chỗ (`HoldExpiresAt`)
- **Test:** `TC-BND-012`
- **Tái hiện:** Reservation `READY` có `hold_expires_at` đã qua → độc giả khác mượn bản sao nhận `409 COPY_NOT_AVAILABLE`, reservation vẫn `READY`, bản sao kẹt `ON_HOLD`.
- **Mong đợi (BR-02):** Reservation quá hạn → `EXPIRED`, bản sao chuyển cho người `PENDING` kế tiếp hoặc về `AVAILABLE` (lazy expiration khi mượn/trả/hủy là đủ).

### [BUG-07][Medium] `LIBRARY_MANAGER` đọc được `GET /api/users`
- **Test:** `TC-SEC-018` — Contract §2: `/api/users*` chỉ dành cho `Administrator`. Sửa `[Authorize(Roles = ...)]` của `UsersController` hoặc cập nhật contract nếu nhóm muốn Manager xem.

### [BUG-08][Low] `POST /readers/{id}/memberships` trả `200`, không có `Location`
- **Test:** `TC-RDR-005` — Contract yêu cầu `201 Created` + `Location`.

### [BUG-09][Low] `authorIds`/`categoryId` không tồn tại trả `404` thay vì `400`
- **Test:** `TC-CAT-007`, `TC-CAT-008` — Chọn 1 quy ước (contract ghi `400`) và cập nhật code hoặc contract.

---

## TV2 — Integration, XML & Reports

### [BUG-11][High] XML import tạo bản sao `ON_LOAN`/`ON_HOLD` không có loan/reservation
- **Test:** `TC-XML-010` — Input: `tests/evidence/p3/xml-inputs/xml-status-loaned.xml` (hợp lệ XSD).
- **Hiện tại:** Import `200`, tạo 2 bản sao "mồ côi" không thể mượn/trả.
- **Gợi ý:** Từ chối `Loaned`/`Reserved` khi import (`400`) hoặc map về `AVAILABLE`; có thể bỏ 2 giá trị này khỏi enumeration XSD cho import.

### [BUG-15][Medium] `GET /reports/inactive-items` cắt 5000 dòng không báo
- **Test:** `TC-RPT-006` — Seed có 7307 sách thỏa điều kiện, API trả đúng 5000, không có tổng số/phân trang. Thêm `totalItems` hoặc phân trang, và hiển thị "đang xem 5000/7307" trên UI.

---

## TV1 + TV2 — Quy tắc dữ liệu không thống nhất

### [BUG-12][Medium] 3 quy tắc năm xuất bản khác nhau, export đổi dữ liệu âm thầm
- **Test:** `TC-BND-020`, `TC-BND-026`
- **Hiện tại:** DTO `1000..năm sau`; XSD `1450..2100`; export `Math.Clamp(1450, 2100)` → sách năm 1200 export thành 1450; XML nhập năm 2100 nhưng API từ chối.
- **Gợi ý:** Một quy tắc chung (ví dụ `1450..năm sau`) cho DTO + XSD, bỏ `Clamp` ở export.

### [BUG-13][Low] ISBN: API chỉ nhận 13 chữ số liền, XML lại chuẩn hóa ISBN-10/có gạch
- **Test:** `TC-BND-017`, `TC-XML-011` — Chọn 1 quy tắc (ví dụ API cũng chuẩn hóa như XML) và cập nhật `docs/api-contract.md`.

---

## TV3 (+ TV1 chốt contract) — Frontend ↔ Backend

> Nguyên nhân chung: Frontend được viết theo `docs/api-contract.md`, Backend thật khác contract (xem bảng đối chiếu `tests/evidence/test-plan.md` §1.0). TV1 + TV3 cần chốt **một** contract rồi một bên sửa theo.

### [BUG-16][Critical] 5 màn hình Frontend lỗi 500
- **Test:** `TC-LOC-005`
- **Hiện tại:** `/Books`, `/Loans`, `/Reservations`, `/Penalties`, `/CatalogMeta` → `500 JsonException: could not be converted to List<...>`; `/Readers` hiển thị "No readers found" dù có dữ liệu.
- **Nguyên nhân:** FE đọc `List<T>` từ `categories`, `publishers`, `authors`, `loans`, `reservations`, `penalties`; BE trả object phân trang `{ items, page, size, totalItems, totalPages }` (page bắt đầu từ 0, `size` thay cho `pageSize`).

### [BUG-17][Critical] Tạo phiếu mượn trên Frontend không tạo được loan
- **Test:** `TC-LOC-006`
- **Hiện tại:** FE gửi `{ readerId, copyId, note }`; BE yêu cầu `{ readerId | cardNumber, copyCode }` → `400`; người dùng bị chuyển về `/Loans` (đang lỗi 500) nên không thấy thông báo.

### [BUG-18][High] Thu tiền phạt trên Frontend không được ghi nhận
- **Test:** `TC-LOC-008`
- **Hiện tại:** FE gọi `POST /penalties/{id}/pay` với `{ paidAmount, method: "Cash" }`; BE chỉ có `POST /penalties/{id}/payments` với `{ amount, paymentMethod: "CASH" }`.
- **Liên quan (chưa kiểm được vì màn hình Books lỗi):** FE đổi trạng thái bản sao bằng `PUT /copies/{id}/status`, BE chỉ có `PATCH`; FE hủy reservation bằng `DELETE` (BE có hỗ trợ).

### [BUG-19][Low] Lỗi 401 bị controller nuốt, chưa chuyển về Login ngay
- **Test:** `TC-LOC-012`
- **Nguyên nhân:** `UnauthorizedApiException` kế thừa `ApiException`; các controller `catch (ApiException)` nên `UnauthorizedExceptionFilter` không chạy ở request đầu tiên.
- **Gợi ý:** Thêm `catch (UnauthorizedApiException) { throw; }` trước `catch (ApiException)` hoặc kiểm tra `StatusCode == 401` để rethrow.

---

## Cả nhóm — Cần chốt quyết định

### [BUG-06][Medium] Thanh toán toàn phần hay từng phần?
- **Test:** `TC-PEN-002` — Code cho trả từng phần (`PARTIALLY_PAID`), đề xuất trong `docs/requirements.md` là thanh toán toàn phần. Chốt 1 phương án và cập nhật code **hoặc** tài liệu.

### [BUG-14][Medium] Ngưỡng nợ phạt chặn mượn — **ứng viên "1 business rule chỉnh sửa sau boundary testing"**
- **Test:** `TC-BND-023` — Code: chặn khi `nợ >= BlockThreshold` (Standard 10.00, nợ 9.00 vẫn mượn được). Requirements đề xuất: có bất kỳ phạt `Unpaid` (> 0) là chặn.
- Sau khi nhóm chốt và TV1 sửa (code hoặc requirements), TV4 chạy lại `run_phase34_tests.py --phase 3` và ghi kết quả trước/sau vào `AI-Usage/07-reflection.md` §2.
