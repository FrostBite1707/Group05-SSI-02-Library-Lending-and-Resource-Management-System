# Kết quả chạy API test — run `1215155635`

- Base URL: `http://localhost:5204` — SQL checks: `True` — concurrency rounds: `5`
- Kết thúc: `2026-12-15T15:57:29.451832+00:00` — 51.1s — 456 HTTP requests
- **Tổng: 97 Pass / 3 Fail / 0 Blocked**

| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |
|---|---|---|---|---|---|
| TC-AUTH-001 | Login librarian | 200 + accessToken, role LIBRARIAN, readerId null | 200 role=LIBRARIAN readerId=None | **Pass** |  |
| TC-AUTH-002 | Sai mật khẩu | 401 | 401 INVALID_CREDENTIALS | **Pass** |  |
| TC-AUTH-003 | Thiếu password | 400 + fieldErrors | 400 VALIDATION_FAILED | **Pass** |  |
| TC-AUTH-004 | GET /auth/me | 200 | 200 | **Pass** |  |
| TC-AUTH-005 | Register kèm role=ADMINISTRATOR | 201, role READER, có readerId | 201 role=READER readerId=7 | **Pass** |  |
| TC-AUTH-006 | Register trùng username | 409 | 409 DUPLICATE_USERNAME | **Pass** |  |
| TC-AUTH-007 | Độc giả vừa tự đăng ký mượn sách ngay | 201 (có membership ACTIVE Standard tự tạo) | 201 | **Pass** |  |
| TC-CAT-001 | Search books có phân trang | 200 + items/page/size/totalItems/totalPages | 200 keys=['items', 'page', 'pageSize', 'size', 'totalItems', 'totalPages'] | **Pass** |  |
| TC-CAT-002 | Lọc categoryId + availableOnly | mọi item có availableCopies > 0 | 200, 1 item | **Pass** |  |
| TC-CAT-003 | size=101 | 400 | 400 VALIDATION_FAILED | **Pass** |  |
| TC-CAT-004 | Tạo book | 201 + Location | 201 Location=http://localhost:5204/api/books/7317 | **Pass** |  |
| TC-CAT-005 | Trùng ISBN | 409 | 409 DUPLICATE_ISBN | **Pass** |  |
| TC-CAT-006 | ISBN '1234' | 400, không tạo bản ghi | 400 VALIDATION_FAILED; books 7317->7317 | **Pass** |  |
| TC-CAT-007 | authorIds không tồn tại | 400 | 404 AUTHOR_NOT_FOUND | **Fail** |  |
| TC-CAT-008 | authorIds rỗng / categoryId không tồn tại | 400 / 400 | 400 VALIDATION_FAILED / 404 CATEGORY_NOT_FOUND | **Fail** |  |
| TC-CAT-009 | Cập nhật book | 200 | 200 | **Pass** |  |
| TC-CAT-010 | Xóa book có copy đang mượn | 409 | 409 BOOK_IN_USE | **Pass** |  |
| TC-CAT-011 | Xóa book không có copy | 204, GET sau đó 404 | 204, GET 404 | **Pass** |  |
| TC-CAT-012 | Thêm copy | 201 + Location | 201 Location=http://localhost:5204/api/copies/29 | **Pass** |  |
| TC-CAT-013 | Trùng copyCode | 409 | 409 DUPLICATE_COPY_CODE | **Pass** |  |
| TC-CAT-014 | CRUD Authors/Publishers/Categories | POST 201 + Location; PUT 200; DELETE 204 | POST 201/201/201 Location=True; PUT 200; DELETE 204/204/204 | **Pass** |  |
| TC-CAT-015 | Xóa category đang dùng | 409 | 409 CATEGORY_IN_USE | **Pass** |  |
| TC-CAT-016 | Book không tồn tại | 404 | 404 BOOK_NOT_FOUND | **Pass** |  |
| TC-CONC-001 | 2 POST /loans song song cùng 1 copy (x5) | mỗi lượt đúng 1x201 + 1x409; 1 loan mở | [[[201, 409], 1], [[201, 409], 1], [[201, 409], 1], [[201, 409], 1], [[201, 409], 1]] | **Pass** |  |
| TC-CONC-002 | Còn 1 slot, 2 POST /loans song song 2 copy khác (x5) | mỗi lượt 1x201 + 1x409; tổng loan ACTIVE = 5 (MaxActiveLoans) | [[[201, 409], 5], [[201, 409], 5], [[201, 409], 5], [[201, 409], 5], [[201, 409], 5]] | **Pass** |  |
| TC-CONC-003 | 2 thanh toán đủ song song cùng penalty (x5) | 1 thành công + 1x409; đúng 1 payment | [[["201", "409 PENALTY_ALREADY_SETTLED"], 1], [["201", "409 PENALTY_ALREADY_SETTLED"], 1], [["201", "409 PENALTY_ALREADY_SETTLED"], 1], [["409 PENALTY_ALREADY_SETTLED", "201"], 1], [["409 PENALTY_ALREADY_SETTLED", "201"], 1]] | **Pass** |  |
| TC-CONC-004 | Pay và Waive song song (x5) | 1 thành công + 1x409; PAID có 1 payment HOẶC WAIVED có 0 | [[["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true], [["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true], [["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true], [["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true], [["201", "409 PENALTY_ALREADY_SETTLED"], {"status": "PAID", "amount_paid": 3.0, "pays": 1}, true]] | **Pass** |  |
| TC-CONC-005 | 2 POST /return song song cùng loan (x5) | 1x200 + 1x409; đúng 1 return | [[[200, 409], 1], [[200, 409], 1], [[200, 409], 1], [[200, 409], 1], [[200, 409], 1]] | **Pass** |  |
| TC-INV-001 | Đổi trạng thái copy đang ON_LOAN | 409 | 409 COPY_ON_LOAN | **Pass** |  |
| TC-INV-002 | Đổi trạng thái thủ công copy ON_HOLD | 409 | 409 COPY_ON_HOLD | **Pass** |  |
| TC-INV-003 | Gán thủ công ON_LOAN / ON_HOLD | 400 / 400 | 400 VALIDATION_FAILED / 400 VALIDATION_FAILED | **Pass** |  |
| TC-INV-004 | AVAILABLE -> DAMAGED -> AVAILABLE | 200 / 200 | 200 / 200 | **Pass** |  |
| TC-INV-005 | Hủy READY khi còn người PENDING | R2 -> READY nhận copy; copy vẫn ON_HOLD | cancel 200; R2=READY copy=QA1215155635-044; copyStatus=ON_HOLD | **Pass** |  |
| TC-INV-006 | Hủy READY khi hàng đợi rỗng | 200; copy -> AVAILABLE (không kẹt ON_HOLD) | 200; copy=AVAILABLE | **Pass** |  |
| TC-INV-008 | Bất biến toàn DB sau khi chạy P2 (SQL) | 0 ở mọi kiểm tra | {"on_hold_without_ready": 0, "on_loan_without_active_loan": 0, "copy_with_2_active_loans": 0, "penalty_multi_payment_full": 0, "readers_over_limit": 0} | **Pass** |  |
| TC-LOAN-001 | Tạo loan hợp lệ | 201 + Location, ACTIVE, dueDate = hôm nay + 14, copy ON_LOAN | 201 Location=True status=ACTIVE due=2026-12-29 copy=ON_LOAN | **Pass** |  |
| TC-LOAN-002 | Mượn copy đang ON_LOAN | 409 | 409 COPY_NOT_AVAILABLE | **Pass** |  |
| TC-LOAN-003 | Standard đủ 5 loan, mượn cuốn 6 | 5 x 201 rồi 409 BORROW_LIMIT_EXCEEDED | [201, 201, 201, 201, 201] -> 409 BORROW_LIMIT_EXCEEDED | **Pass** |  |
| TC-LOAN-004 | Thẻ hết hạn (hôm qua) | 409 | 409 MEMBERSHIP_EXPIRED | **Pass** |  |
| TC-LOAN-005 | Có phạt chưa trả >= ngưỡng (12 >= 10) | 409 UNPAID_PENALTIES_BLOCKED | 409 UNPAID_PENALTIES_BLOCKED | **Pass** |  |
| TC-LOAN-006 | Mượn copy DAMAGED | 409 | set DAMAGED 200; loan 409 COPY_NOT_AVAILABLE | **Pass** |  |
| TC-LOAN-007 | readerId không tồn tại | 404/400 (không 500) | 404 READER_NOT_FOUND | **Pass** |  |
| TC-PEN-001 | Danh sách penalties | 200 paged, có penalty UNPAID | 200 total=6 | **Pass** |  |
| TC-PEN-002 | Trả thiếu (5/12) và trả thừa (20/12) | contract (main 32412fc) cho trả từng phần: 201 PARTIALLY_PAID / thừa 400 | thiếu 201 (PARTIALLY_PAID) / thừa 400 PAYMENT_EXCEEDS_BALANCE | **Pass** |  |
| TC-PEN-003 | Thanh toán đủ phần còn lại | 200/201, penaltyStatus PAID | 201 PAID remaining=0 | **Pass** |  |
| TC-PEN-004 | Thanh toán lại / waive penalty đã PAID | 409 / 409 | 409 PENALTY_ALREADY_SETTLED / 409 PENALTY_ALREADY_SETTLED | **Pass** |  |
| TC-PEN-005 | LibraryManager waive có lý do | 200, WAIVED, lưu waiveReason, 0 payment | 200 WAIVED reason=Miễn phạt lần đầu (QA) payments=0 | **Pass** |  |
| TC-PEN-006 | Waive thiếu lý do | 400 | 400 VALIDATION_FAILED | **Pass** |  |
| TC-PEN-007 | Mượn lại sau khi đã thanh toán hết phạt | 201 | 201 | **Pass** |  |
| TC-RDR-001 | Danh sách readers | 200 paged | 200 | **Pass** |  |
| TC-RDR-002 | Tạo reader | 201 + Location | 201 Location=http://localhost:5204/api/readers/10 | **Pass** |  |
| TC-RDR-003 | Trùng email reader | 409 | 409 DUPLICATE_EMAIL | **Pass** |  |
| TC-RDR-004 | Cập nhật reader | 200 | 200 | **Pass** |  |
| TC-RDR-005 | Gia hạn/cấp membership Premium | 201 + Location (contract) | 201 Location=http://localhost:5204/api/readers/10 | **Pass** |  |
| TC-RDR-006 | Xóa reader còn loan mở | 409 | 409 READER_IN_USE | **Pass** |  |
| TC-RDR-007 | Email sai + thiếu fullName | 400 + fieldErrors camelCase | 400 VALIDATION_FAILED fields=['email', 'fullName'] | **Pass** |  |
| TC-REN-001 | Gia hạn hợp lệ | 200, newDueDate = dueDate + 7, renewalNumber 1 | 200 prev=2026-12-29 new=2027-01-05 n=1 | **Pass** |  |
| TC-REN-002 | Gia hạn loan quá hạn 1 ngày | 409 RENEWAL_BLOCKED_OVERDUE | 409 RENEWAL_BLOCKED_OVERDUE | **Pass** |  |
| TC-REN-003 | Gia hạn khi có reservation PENDING của người khác | 409 RENEWAL_BLOCKED_RESERVED | 409 RENEWAL_BLOCKED_RESERVED | **Pass** |  |
| TC-REN-004 | Gia hạn khi người khác có reservation READY | 409 (BR-04: Pending hoặc ReadyForPickup) | reservation=READY; renew 200 | **Fail** | CirculationService.RenewLoanAsync chỉ kiểm tra PENDING, bỏ sót READY |
| TC-REN-005 | Gia hạn sau khi reservation của người khác đã hủy | 200 | 200 | **Pass** |  |
| TC-REN-006 | Vượt số lần gia hạn (Standard max 2) | lần 2: 200, lần 3: 409 MAX_RENEWALS_REACHED | 200 / 409 MAX_RENEWALS_REACHED | **Pass** |  |
| TC-REN-007 | Reader tự gia hạn loan của mình | 200 | 200 | **Pass** |  |
| TC-RES-001 | Đặt trước khi hết copy | 201 + Location, PENDING, queuePosition 1 | 201 PENDING q=1 Location=True | **Pass** |  |
| TC-RES-002 | Người thứ 2 đặt trước | 201, queuePosition 2 | 201 q=2 | **Pass** |  |
| TC-RES-003 | Trả sách -> giữ cho người đầu hàng đợi | copy ON_HOLD; R1 READY + assignedCopy + holdExpiresAt; R2 PENDING | copy=ON_HOLD; R1=READY copy=QA1215155635-044 hold=2026-12-18T15:56:56.1400797; R2=PENDING | **Pass** |  |
| TC-RES-004 | Người khác mượn copy đang giữ | 409 | 409 COPY_NOT_AVAILABLE | **Pass** |  |
| TC-RES-005 | Chủ reservation mượn copy đang giữ | 201, reservation FULFILLED, copy ON_LOAN | 201 res=FULFILLED copy=ON_LOAN | **Pass** |  |
| TC-RES-006 | Đặt trước trùng | 409 | 409 DUPLICATE_RESERVATION | **Pass** |  |
| TC-RES-007 | Đặt trước khi còn copy AVAILABLE (OQ-05) | 409 (thiết kế: mượn trực tiếp) | 409 COPY_AVAILABLE_NO_RESERVATION | **Pass** |  |
| TC-RES-008 | Hủy reservation PENDING | 200, CANCELLED | 200 CANCELLED | **Pass** |  |
| TC-RES-009 | Hủy reservation đã FULFILLED | 409 | 409 RESERVATION_CANNOT_BE_CANCELLED | **Pass** |  |
| TC-RET-001 | Trả đúng hạn | 200, không penalty, copy AVAILABLE | 200 penalty=None copy=AVAILABLE | **Pass** |  |
| TC-RET-002 | Trả lần 2 | 409 | 409 LOAN_ALREADY_CLOSED | **Pass** |  |
| TC-RET-003 | Trả trễ 12 ngày (Standard 1.00/ngày, trần 25) | 200, penalty OVERDUE amount = 12.00, UNPAID | 200 daysOverdue=12 penalty=12.0 UNPAID | **Pass** |  |
| TC-RET-004 | GET /loans/{id} có statusHistory (REQ-HIST) | statusHistory theo thứ tự ACTIVE -> (RENEWED) -> RETURNED | chain=['ACTIVE', 'RENEWED', 'RENEWED', 'RETURNED'] | **Pass** |  |
| TC-SEC-001 | Không có token | 401 | 401 UNAUTHORIZED | **Pass** |  |
| TC-SEC-002 | JWT tự ký bằng secret mẫu .env.example | 401 | 401 UNAUTHORIZED | **Pass** |  |
| TC-SEC-003 | Token hỏng | 401 (không 500) | 401 UNAUTHORIZED | **Pass** |  |
| TC-SEC-005 | Librarian GET /users | 403 | 403 FORBIDDEN | **Pass** |  |
| TC-SEC-006 | Admin xem/khóa/mở khóa user | GET 200; khóa 200; token cũ của user bị khóa -> 401; mở khóa 200 | GET 200; khóa 200; token cũ 401; mở khóa 200 | **Pass** |  |
| TC-SEC-007 | LibraryManager renew | 403 | 403 FORBIDDEN | **Pass** |  |
| TC-SEC-008 | LibraryManager tạo reservation | 403 | 403 FORBIDDEN | **Pass** |  |
| TC-SEC-009 | Librarian/Reader waive | 403 / 403 | 403 / 403 | **Pass** |  |
| TC-SEC-010 | Reader gọi chức năng nhân viên | tất cả 403 | {"POST /books": 403, "POST /loans": 403, "POST payments": 403, "GET /reports/dashboard": 403, "GET /dashboard/summary": 403} | **Pass** |  |
| TC-SEC-011 | LibraryManager gọi chức năng thủ thư | tất cả 403 | {"POST /books": 403, "POST /loans": 403, "POST /xml/catalog/import": 403} | **Pass** |  |
| TC-SEC-012 | Reader xem hồ sơ reader khác | 403 | 403 FORBIDDEN | **Pass** |  |
| TC-SEC-013 | Reader xem/gia hạn loan của reader khác | 403 / 403 | 403 / 403 | **Pass** |  |
| TC-SEC-014 | Reader hủy reservation của reader khác | 403 | 403 FORBIDDEN | **Pass** |  |
| TC-SEC-015 | Reader lọc loans/penalties của reader khác | chỉ trả dữ liệu của chính mình | loans owners=[1], penalties owners=[1], me=1 | **Pass** |  |
| TC-SEC-016 | Reader đặt trước với readerId người khác | 201 gắn với chính mình hoặc 403 | 201 owner=1 | **Pass** |  |
| TC-SEC-017 | Không lộ stack trace/SQL trong body lỗi | 0 response lỗi chứa stack/SQL | 0 / 90 response lỗi | **Pass** |  |
| TC-SEC-018 | LibraryManager GET /users (contract main 32412fc: được đọc) / PUT status | 200 / 403 | 200 / 403 FORBIDDEN | **Pass** |  |
| TC-SEC-019 | Admin đổi role/status user khác; chặn tự hạ quyền & tự khóa | 201; 200 LIBRARY_MANAGER; 200; 401; 403; 409; 409; admin vẫn 200 ADMINISTRATOR | {"create": 201, "role->MANAGER": "200 LIBRARY_MANAGER", "status->inactive": 200, "token cũ sau khóa": 401, "librarian đổi role": 403, "tự hạ quyền": "409 SELF_ROLE_CHANGE_FORBIDDEN", "tự khóa": "409 SELF_DEACTIVATION_FORBIDDEN", "admin sau đó /me": "200 ADMINISTRATOR"} | **Pass** |  |
| TC-SMK-001 | GET /health | 200 Healthy | 200 Healthy/Connected | **Pass** |  |
| TC-SMK-002 | Swagger UI | 200 | 200 | **Pass** |  |
| TC-SMK-003 | __EFMigrationsHistory | >= 1 migration | 2 migration | **Pass** |  |
| TC-SMK-004 | Schema: bảng, filtered unique index, LoanStatusHistory | >=15 bảng; filtered unique loans(copy_id); unique returns(loan_id); có bảng LoanStatusHistory | 18 bảng; index=['IX_loans_copy_id', 'IX_loans_reservation_id', 'IX_payments_reference_no', 'IX_returns_loan_id']; bảng status history=1 | **Pass** |  |
| TC-SMK-005 | Seed data nhất quán (SQL) | 0 vi phạm ở mọi kiểm tra | {"renewal_last_vs_due": 0, "renewal_count_mismatch": 0, "on_loan_without_active_loan": 0, "on_hold_without_ready_reservation": 0, "active_loan_copy_not_on_loan": 0} | **Pass** |  |
| TC-SMK-006 | Đăng nhập 4 demo accounts | 4 x 200, role đúng | {"admin": "ADMINISTRATOR", "librarian": "LIBRARIAN", "manager": "LIBRARY_MANAGER", "reader": "READER"} | **Pass** |  |
