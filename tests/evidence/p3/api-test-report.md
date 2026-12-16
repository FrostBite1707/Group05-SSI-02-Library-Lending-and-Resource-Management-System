# Phase 3 — Boundary & XML/XSD — run `1215155428`

- Base URL: `http://localhost:5204` — kết thúc `2026-12-15T15:55:00.063262+00:00`
- **Tổng: 30 Pass / 6 Fail / 0 Blocked**

| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |
|---|---|---|---|---|---|
| TC-BND-001 | Standard 4 loan mở -> mượn cuốn thứ 5 | 201 | pre=[201, 201, 201, 201]; 201 | **Pass** |  |
| TC-BND-002 | Standard 5 loan mở -> mượn cuốn thứ 6 | 409 BORROW_LIMIT_EXCEEDED | 409 BORROW_LIMIT_EXCEEDED | **Pass** |  |
| TC-BND-003 | Premium (MaxActiveLoans=12): cuốn 12 / 13 | 201 / 409 | 11 loan trước={201}; 201 / 409 BORROW_LIMIT_EXCEEDED | **Pass** |  |
| TC-BND-004 | Trả đúng ngày DueDate (due = hôm nay) | overdue=false, daysOverdue 0, không penalty | GET overdue=False canRenew=True; return daysOverdue=0 penalty=None | **Pass** |  |
| TC-BND-005 | BH-01: trạng thái quá hạn và tiền phạt dùng cùng mốc ngày | Không có trường hợp 'Overdue nhưng phạt 0' (DueDate là DateOnly) | DueDate kiểu DateOnly: overdue khi today > DueDate, phạt = (today - DueDate) ngày — cùng một mốc | **Pass** | BH-01 không xảy ra do implementation dùng DateOnly cho DueDate |
| TC-BND-006 | Trả trễ 1 ngày (Standard 1.00/ngày) | penalty 1.00 UNPAID | daysOverdue=1 amount=1.0 | **Pass** |  |
| TC-BND-007 | Gia hạn đúng ngày DueDate | 200 | 200 | **Pass** |  |
| TC-BND-008 | Gia hạn trong ngày DueDate sau giờ hẹn | Như TC-BND-007 (DueDate không có giờ) | Gộp vào TC-BND-007: DueDate là DateOnly nên không có biên giờ trong ngày | **Pass** |  |
| TC-BND-009 | Gia hạn khi quá hạn 1 ngày | 409 RENEWAL_BLOCKED_OVERDUE | 409 RENEWAL_BLOCKED_OVERDUE | **Pass** |  |
| TC-BND-010 | Thẻ có end_date = hôm nay +0 ngày | 201 | 201 | **Pass** |  |
| TC-BND-011 | Thẻ có end_date = hôm nay -1 ngày | 409 | 409 MEMBERSHIP_EXPIRED | **Pass** |  |
| TC-BND-012 | Giữ chỗ READY đã quá HoldExpiresAt 1 phút, người khác mượn | Reservation -> EXPIRED, bản sao được giải phóng (loan 201) — BR-02 'hủy hoặc hết hạn' | loan 409 COPY_NOT_AVAILABLE; reservation=READY; copy=ON_HOLD | **Fail** | Không có cơ chế hết hạn giữ chỗ: HoldExpiresAt không được kiểm tra ở đâu |
| TC-BND-013 | Reader.fullName 120 / 121 / 151 ký tự | 201 / 400 / 400 (không 500) | 201 / 400 VALIDATION_FAILED / 400 VALIDATION_FAILED | **Pass** |  |
| TC-BND-014 | Email 150/151; Phone 20/21/6 ký tự | 201/400; 201/400/400 | 201/400; 201/400/400 | **Pass** |  |
| TC-BND-015 | Book.title 255 / 256 | 201 / 400 | 201 / 400 VALIDATION_FAILED | **Pass** |  |
| TC-BND-016 | CopyCode 3 / 4 / 30 / 31 ký tự | 400 / 201 / 201 / 400 | {"3": 400, "4": 201, "30": 201, "31": 400} | **Pass** |  |
| TC-BND-017 | ISBN qua API: 1234 / 12 số / 13 hợp lệ / sai checksum / có gạch / ISBN-10 | 400 / 400 / 201 / 400 / chấp nhận như XML (chuẩn hóa) / chấp nhận như XML (chuẩn hóa) | {"1234": 400, "12 digits": 400, "13 valid": 201, "13 bad checksum": 400, "978-hyphen": 201, "isbn10": 400} | **Fail** | API nhận ISBN-13 (kể cả có gạch) nhưng từ chối ISBN-10, trong khi XML import chuẩn hóa ISBN-10 -> 2 quy tắc ISBN khác nhau |
| TC-BND-018 | WaiveReason rỗng / toàn khoảng trắng / 256 / 1 / 255 ký tự | 400 / 400 / 400 / 200 / 200 (rule 1..255 sau revision) | {"0": 400, "blank": 400, "256": 400, "1": 200, "255": 200} | **Pass** |  |
| TC-BND-019 | Payment cho penalty 3.00: +0.01 / 0 / -1 / 0.001 rồi đúng số tiền | 400 x4, rồi 201 PAID | {"3.01": "400 PAYMENT_EXCEEDS_BALANCE", "0": "400 VALIDATION_FAILED", "-1": "400 VALIDATION_FAILED", "0.001": "400 VALIDATION_FAILED"}; exact 201 PAID | **Pass** |  |
| TC-BND-020 | publicationYear: API 999/1000/năm sau/năm sau+1/1449/2100 vs XML 2100 | Một quy tắc năm thống nhất giữa API DTO, XSD và export | API {"999": 400, "1000": 201, "2027": 201, "2028": 400, "1449": 201, "2100": 400}; XML Year=2100 import 200 | **Fail** | API cho 1000..năm sau, XSD cho 1450..2100: năm 1000-1449 tạo được qua API nhưng export bị Clamp thành 1450; năm 2100 nhập được qua XML nhưng API từ chối |
| TC-BND-021 | toDate = hôm nay (date-only) có bao gồm loan tạo hôm nay | loan 43 có trong drill-down (toDate inclusive 23:59:59.999) | included=True | **Pass** |  |
| TC-BND-022 | fromDate = toDate = hôm nay | monthly = SQL (21) | 21 | **Pass** |  |
| TC-BND-023 | Ngưỡng nợ phạt chặn mượn (Standard BlockThreshold=10.00): nợ 9.00 / 10.00 | Theo docs/requirements.md §5 (đề xuất): có bất kỳ phạt Unpaid nào (> 0) là chặn -> 409 / 409 | nợ 9.00 -> 201; nợ 10.00 -> 409 UNPAID_PENALTIES_BLOCKED | **Fail** | Code chặn theo BlockThreshold của loại thẻ (>= 10.00), lệch quy tắc '> 0' trong requirements |
| TC-BND-024 | Trần phạt MaxFinePerLoan=25.00: trễ 25 / 26 ngày | 25.00 / 25.00 | 25.00 / 25.00 | **Pass** |  |
| TC-BND-026 | Sách năm 1200 (API cho phép) xuất ra XML | Year=1200 (giữ nguyên dữ liệu) hoặc API từ chối ngay từ đầu | POST 201; export Year=1450 | **Fail** | Export âm thầm đổi dữ liệu (Math.Clamp 1450..2100) |
| TC-XML-001 | xmllint --schema 3 file mẫu | valid: validates; invalid-schema: fails (có dòng); invalid-business: validates | {"catalog-invalid-business.xml": 0, "catalog-invalid-schema.xml": 3, "catalog-valid.xml": 0} | **Pass** |  |
| TC-XML-002 | Import catalog-valid.xml | 200; copiesCreated=6; DB tăng đúng booksCreated/copiesCreated | 200 {"publicationsProcessed": 3, "booksCreated": 1, "copiesCreated": 6}; DB books +1, copies +6 | **Pass** |  |
| TC-XML-003 | Import catalog-invalid-schema.xml | 400; row count 6 bảng không đổi | 400 XML_VALIDATION_FAILED; unchanged=True; 2 lỗi, camelCase line/column/severity/message=True, có lỗi ISBN=True | **Pass** |  |
| TC-XML-004 | Import catalog-invalid-business.xml | 409; row count 6 bảng không đổi | 409 DUPLICATE_COPY_CODE; unchanged=True | **Pass** |  |
| TC-XML-005 | Import lại catalog-valid.xml | 409; row count 6 bảng không đổi | 409 DUPLICATE_COPY_CODE; unchanged=True | **Pass** |  |
| TC-XML-006 | Không phải XML / rỗng / thiếu field file | 400 x3 (không 500) | {"not-xml": "400 XML_VALIDATION_FAILED", "empty": "400 XML_FILE_REQUIRED", "no-file": "400 XML_FILE_REQUIRED"} | **Pass** |  |
| TC-XML-007 | Export UTF-8 round-trip + validate lại XSD | 200, application/xml; charset=utf-8, declaration utf-8, xmllint validates, tiếng Việt giữ nguyên | 200 application/xml; charset=utf-8; decl=<?xml version="1.0" encoding="utf-8"?>; xmllint exit 0; tiếng Việt round-trip=True; 14 publications | **Pass** |  |
| TC-XML-009 | LibraryManager import / Reader export | 403 / 403 | 403 / 403 | **Pass** |  |
| TC-XML-010 | Import copy status Loaned/Reserved (hợp lệ XSD) không có loan/reservation | Bị từ chối (400/409) hoặc map về trạng thái hợp lệ — 0 bản sao ON_LOAN/ON_HOLD mồ côi (BR-02) | xmllint exit 0; import 200; bản sao mồ côi=2 | **Fail** | Tạo bản sao ON_LOAN/ON_HOLD không có Loan/Reservation — vỡ bất biến Copy |
| TC-XML-011 | Import ISBN-10 '0306406152' (hợp lệ XSD) | 200, chuẩn hóa thành ISBN-13 9780306406157 | 200; isbn lưu=9780306406157 | **Pass** |  |
| TC-XML-012 | XML có DOCTYPE + external entity (XXE) | 400, DTD bị cấm, không lộ nội dung file, DB không đổi | 400 XML_VALIDATION_FAILED; lộ file=False; unchanged=True | **Pass** |  |
