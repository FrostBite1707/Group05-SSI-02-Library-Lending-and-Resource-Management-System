# Bug Report theo người phụ trách — TV4 QA (`2026-12-15`, cập nhật sau regression `main` `32412fc`)

> Nguồn: `tests/evidence/test-plan.md` §7. Phát hiện lần đầu trên `main` `d69abd8`; **chạy lại toàn bộ trên `main` `32412fc`** (sau PR #8), mỗi phase một DB LocalDB mới.  
> Evidence: `tests/evidence/p2/` (API/Concurrency), `p3/` (Boundary/XML), `p4/` (Report), `p5-local/` (E2E qua Frontend).  
> Mỗi mục **còn mở** dưới đây viết sẵn để dán thành 1 GitHub Issue (tiêu đề = dòng `###`). Sau khi sửa, báo TV4 chạy regression bằng `run_api_tests.py` / `run_phase34_tests.py --phase 3|4` / `run_local_e2e.py` (xem `tests/api-collection/README.md`).

## Tổng quan

| | Trước (`d69abd8`) | Sau (`32412fc`) |
|---|---|---|
| P2 API / Business Rules / Concurrency | 86 Pass / 12 Fail | **97 Pass / 3 Fail** |
| P3 Boundary / XML | 29 Pass / 6 Fail | **30 Pass / 6 Fail** (thêm XXE) |
| P4 Report | 13 Pass / 1 Fail / 1 Blocked | **14 Pass / 1 Fail / 1 Blocked** (thêm CSV injection) |
| P5 tập dượt local qua Frontend | 9 Pass / 4 Fail / 1 Blocked | **13 Pass / 0 Fail / 1 Blocked** |
| Bug mở | 19 | **8** (BUG-05, 09, 10, 11, 12, 13, 14, 15) + OQ-07 cần chốt |

**Đã đóng (11):**

| Bug | Nội dung | Cách đóng | Re-test |
|---|---|---|---|
| BUG-01 | Thiếu `LoanStatusHistory` | Code (PR #8) | `TC-SMK-004`, `TC-RET-004` Pass |
| BUG-02 | Vượt hạn mức khi mượn đồng thời | Code (PR #8) | `TC-CONC-002` 5/5 |
| BUG-03 | Thu phạt 2 lần khi đồng thời | Code (PR #8) | `TC-CONC-003` 5/5 |
| BUG-04 | Pay + Waive cùng thành công | Code (PR #8) | `TC-CONC-004` 5/5 |
| BUG-06 | Trả từng phần hay toàn phần | Contract chọn trả từng phần | `TC-PEN-002` Pass |
| BUG-07 | Manager đọc `/api/users` | Contract cho phép (chỉ đọc) | `TC-SEC-018` Pass (`200` đọc / `403` sửa) |
| BUG-08 | Membership trả `200` thiếu `Location` | Code (PR #8) | `TC-RDR-005` Pass |
| BUG-16 | 5 màn hình FE lỗi 500 | Code (PR #8) | `TC-LOC-005` 9/9 |
| BUG-17 | Tạo loan trên FE thất bại | Code (PR #8) | `TC-LOC-006` Pass |
| BUG-18 | Thu phạt trên FE không ghi nhận | Code (PR #8) | `TC-LOC-008` Pass |
| BUG-19 | FE nuốt lỗi `401` | Code (PR #8) | `TC-LOC-012` Pass |

**Thứ tự ưu tiên đề xuất cho bug còn mở:** BUG-05, BUG-10 (vi phạm BR-04/BR-02) → BUG-11 (vỡ bất biến bản sao) → BUG-14 (chốt rule) → BUG-15 → BUG-09, 12, 13.

---

## TV1 — Backend & Database

### [BUG-05][High] Gia hạn không bị chặn khi người khác có reservation `READY`
- **Test:** `TC-REN-004` — vẫn Fail trên `32412fc`.
- **Hiện tại:** `RenewLoanAsync` chỉ kiểm tra reservation `PENDING`; reservation `READY` → renew vẫn `200`.
- **Mong đợi (BR-04, contract §3 "chặn gia hạn do … có người đặt trước"):** Chặn khi có reservation của độc giả khác ở `PENDING` **hoặc** `READY` → `409 RENEWAL_BLOCKED_RESERVED`.
- **Ghi chú:** xUnit `RenewLoan_..._ReservationBlock` của nhóm chỉ phủ `PENDING`, nên bộ 45/45 không bắt được lỗi này.

### [BUG-10][High] Không có cơ chế hết hạn giữ chỗ (`HoldExpiresAt`)
- **Test:** `TC-BND-012` — vẫn Fail trên `32412fc`.
- **Tái hiện:** Reservation `READY` có `hold_expires_at` đã qua → độc giả khác mượn bản sao nhận `409 COPY_NOT_AVAILABLE`, reservation vẫn `READY`, bản sao kẹt `ON_HOLD`.
- **Mong đợi (BR-02, `docs/requirements.md` bảng đề xuất "lazy expiration"):** Reservation quá hạn → `EXPIRED`, bản sao chuyển cho người `PENDING` kế tiếp hoặc về `AVAILABLE` khi mượn/trả/hủy.

### [BUG-09][Low] `authorIds`/`categoryId` không tồn tại trả `404` thay vì `400`
- **Test:** `TC-CAT-007`, `TC-CAT-008` — vẫn Fail.
- Contract mới (validation `POST/PUT /api/books`) ghi rõ "không tồn tại → `400 Bad Request`"; code trả `404 AUTHOR_NOT_FOUND`/`CATEGORY_NOT_FOUND`. Sửa code hoặc sửa lại contract cho khớp.

---

## TV2 — Integration, XML & Reports

### [BUG-11][High] XML import tạo bản sao `ON_LOAN`/`ON_HOLD` không có loan/reservation
- **Test:** `TC-XML-010` — vẫn Fail. Input: `tests/evidence/p3/xml-inputs/xml-status-loaned.xml` (hợp lệ XSD).
- **Hiện tại:** Import `200`, tạo 2 bản sao "mồ côi" không thể mượn/trả.
- **Gợi ý:** Từ chối `Loaned`/`Reserved` khi import (`400`) hoặc map về `AVAILABLE`; có thể bỏ 2 giá trị này khỏi enumeration XSD cho import.

### [BUG-15][Medium] `GET /reports/inactive-items` cắt 5000 dòng không báo
- **Test:** `TC-RPT-006` — vẫn Fail (API trả đúng 5000, SQL có hơn 7300 sách thỏa điều kiện). `deployed-e2e-report.md` của nhóm cũng ghi nhận bảng "Inactive Items (5000)".
- **Gợi ý:** Thêm `totalItems` hoặc phân trang, và hiển thị "đang xem 5000/N" trên UI.

---

## TV1 + TV2 — Quy tắc dữ liệu không thống nhất

### [BUG-12][Medium] 3 quy tắc năm xuất bản khác nhau, export đổi dữ liệu âm thầm
- **Test:** `TC-BND-020`, `TC-BND-026` — vẫn Fail.
- **Hiện tại:** DTO `1000..năm sau`; XSD `1450..2100`; export `Math.Clamp(1450, 2100)` → sách năm 1200 export thành 1450; XML nhập năm 2100 nhưng API từ chối.
- **Gợi ý:** Một quy tắc chung (ví dụ `1450..năm sau`) cho DTO + XSD, bỏ `Clamp` ở export.

### [BUG-13][Low] ISBN-10: API từ chối, XML import và contract lại chấp nhận
- **Test:** `TC-BND-017` — **sửa một phần**: `32412fc` đã nhận ISBN-13 có gạch; ISBN-10 (`0306406152`) vẫn `400` qua API, trong khi XML import chuẩn hóa ISBN-10 → ISBN-13 (`TC-XML-011`) và contract ghi "ISBN-10/13".
- **Gợi ý:** API chuẩn hóa ISBN-10 giống XML import, hoặc contract ghi rõ "API chỉ nhận ISBN-13".

---

## Cả nhóm — Cần chốt quyết định

### [BUG-14][Medium] Ngưỡng nợ phạt chặn mượn
- **Test:** `TC-BND-023` — không đổi: code chặn khi `nợ >= BlockThreshold` (Standard 10.00, nợ 9.00 vẫn mượn được); `docs/requirements.md` đề xuất `> 0`, test plan trên `main` (`TC-CIR-04`) cũng mong đợi `> 0`.
- Chốt 1 quy tắc rồi sửa code **hoặc** requirements; TV4 chạy lại `run_phase34_tests.py --phase 3`.

### [OQ-07] Độc giả đang có phiếu quá hạn có bị chặn mượn mới?
- Test plan trên `main` (`TC-CIR-03`) mong đợi `409`, nhưng `docs/requirements.md` không có rule này và code không kiểm tra. Nếu nhóm chốt "có", TV1 thêm rule và TV4 bổ sung case.

### Tài liệu cần cập nhật theo quyết định đã chốt
- `docs/requirements.md` bảng "Chủ đề cần chốt": dòng thanh toán vẫn ghi đề xuất "toàn phần", trong khi code và contract đã chọn trả từng phần (BUG-06).
