# Implementation Plan — TV4: QA, AI Docs & Report Lead

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **Objective:** Xây dựng Test Plan, thực hiện kiểm thử API, Boundary testing, Business Rule testing, XML/XSD testing, đối chiếu số liệu Report & E2E trên bản deployed; quản lý hồ sơ `AI-Usage/`, biên soạn Báo cáo cuối kỳ (20–30 trang), Presentation Slides, Demo Video (7–10 phút), Contribution table và rà soát 14 deliverables.
- **Dependencies:** `docs/` và `AI-Usage/` từ TV2; Backend APIs từ TV1 & TV2; Frontend & Deployed URLs từ TV2 & TV3.
- **Current status:** `IN PROGRESS` *(`2026-12-15`: P1 xong nội dung (chờ review chéo); P2 86/12, P3 29/6, P4 13/1/1 đã chạy thật; P5 tập dượt local 9/4/1 — chờ sửa BUG-01..19 rồi regression; P5 chính thức–P7 chờ deploy)*
- **Danh sách Phase:**
  - Phase 1: Test Planning & AI-Usage Setup
  - Phase 2: API & Business Rule Testing
  - Phase 3: Boundary & XML/XSD Testing
  - Phase 4: Aggregation & Integration Testing
  - Phase 5: End-to-End & Deployment Testing
  - Phase 6: Final Report
  - Phase 7: Slides, Demo Video & Submission
- **Expected deliverables:**
  - API Test Collection & Test Report / Evidence (`tests/api-collection/`, `tests/evidence/`)
  - Hồ sơ `AI-Usage/` hoàn chỉnh (>= 3 cases modified/rejected + 1 business rule chỉnh sửa sau boundary testing)
  - Final Report (20–30 trang), Presentation Slides, Demo Video (7–10 phút), Contribution Table

---

## Phase 1 – Test Planning & AI-Usage Setup

1. **Mục tiêu:** Thiết kế Test Plan tổng thể bám sát 100% yêu cầu SSI-02 và thiết lập quy trình nhắc các thành viên ghi nhận `AI-Usage/` xuyên suốt dự án.
2. **Điều kiện tiên quyết:** `docs/requirements.md`, `docs/api-contract.md`, `docs/integration.md` và `AI-Usage/` đã được TV2 khởi tạo.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P1-T1: Lập danh sách Test Cases (đủ 9 trường: `Test ID`, `Requirement/Task ID`, `Preconditions`, `Input`, `Test Steps`, `Expected Result`, `Actual Result`, `Pass/Fail`, `Evidence`) cho Positive, Negative, Boundary, **Concurrency** (đồng thời), **State Invariants** (`Copy`/`Reservation`), **Security** (JWT/RBAC + Ownership), **UI Resilience & Responsive** (`390px`, `401` redirect, loading/error), XML/XSD (0 partial update & UTF-8 round-trip), Report Reconciliation và E2E.
   - [x] TV4-P1-T2: Tạo API Test Collection (Postman / Thunder Client / `.http` files) dựa theo `docs/api-contract.md`.
   - [x] TV4-P1-T3: Hướng dẫn TV1, TV2, TV3 điền nhật ký vào `AI-Usage/01-ai-tool-register.md` đến `05-human-verification.md` sau mỗi phase (đảm bảo `03-prompt-log.md` lưu **complete prompt**), bao phủ đủ 6 hạng mục bắt buộc của SSI-02 (`catalogue`, `overdue logic`, `search`, `reports`, `tests`, `deployment`) và theo dõi quy trình Git Issues / PR / commit cá nhân của 4 thành viên.
4. **Files cần tạo hoặc chỉnh sửa:** `tests/api-collection/*`, `tests/evidence/test-plan.md`, cập nhật `AI-Usage/`.
5. **Các bước thực hiện:** Đọc yêu cầu, viết test matrix (Input, Expected Status, Expected DB state), dựng collection mẫu.
6. **Output:** Test Plan và API Collection khung sẵn sàng kiểm thử.
7. **Acceptance criteria:**
   - [x] Bao phủ đủ tất cả business rules và 4 roles. *(5/5 BR, ma trận Role × Endpoint — `tests/evidence/test-plan.md` §3–§4)*
   - [x] Có kịch bản riêng cho boundary testing để rút ra ít nhất 1 điều chỉnh rule. *(22 case `TC-BND-*` + giả thuyết `BH-01..05` — §4.6, §5)*
8. **Cách kiểm thử:** Review chéo Test Plan với TV1 và TV2.
9. **Dependencies hoặc blockers:** Chờ TV1 & TV2 review chéo Test Plan (đặc biệt §1.0 đối chiếu contract ↔ code và §7 bug list).
10. **Trạng thái hoàn thành:** `IN PROGRESS` — `TV4-P1-T1..T3` xong (`2026-12-15`): `tests/evidence/test-plan.md` v1.1 (160 test cases), `tests/api-collection/` (10 `.http` theo API thật + runner), hướng dẫn §3 `AI-Usage/README.md`, tracker §4 `07-reflection.md`, nhật ký `AI-TV4-001`. Chuyển `DONE` sau review chéo.

---

## Phase 2 – API & Business Rule Testing

1. **Mục tiêu:** Kiểm thử thực tế toàn bộ APIs, phân quyền 4 roles và các business rules mượn/trả/gia hạn/đặt trước/tiền phạt của TV1.
2. **Điều kiện tiên quyết:** TV1 hoàn thành Phase 3–6 (có thể test incremental từng module ngay sau TV1 P3–P4 và P5–P6); TV4 Phase 1 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P2-T1: *(Đã chạy `2026-12-15`: JWT/RBAC/ownership 23/24 Pass — BUG-07 `LIBRARY_MANAGER` đọc `/users`; CRUD đủ, `201`+`Location`; có `__EFMigrationsHistory`; lệch mã lỗi 404/400 BUG-09, membership 200 BUG-08)* Chạy test bảo mật JWT & phân quyền/ownership (`401` khi thiếu token hoặc dùng token tự ký bằng key mẫu/sai; `403` khi sai role hoặc `Reader` truy cập dữ liệu độc giả khác, bao gồm xác minh `LibraryManager` gọi `POST /api/loans/{id}/renew` hoặc `/api/reservations` trả `403`; `POST /api/auth/register` không thể tự gán quyền `Administrator`), kiểm tra đầy đủ CRUD (`PUT`/`DELETE` Book & Reader, `GET /api/books/{id}/copies`, CRUD `Authors`/`Publishers`/`Categories`, `POST` trả `201 Created` + `Location`) và sự tồn tại của EF Core Migrations (`__EFMigrationsHistory`).
   - [x] TV4-P2-T2: *(Pass: `BORROW_LIMIT_EXCEEDED`, FIFO queue/READY/chuyển giao khi hủy)* Test rule giới hạn mượn sách (`Borrowing Limit`), hàng đợi đặt trước (`FIFO Reservation Queue`).
   - [x] TV4-P2-T3: *(Chặn quá hạn & PENDING: Pass; chặn khi người khác READY: **Fail** BUG-05)* Test chặn gia hạn khi quá hạn và chặn gia hạn khi có độc giả khác đang chờ.
   - [ ] TV4-P2-T4: *(Phạt/thanh toán/miễn phạt đã chạy — Pass trừ trả từng phần BUG-06; **không có `LoanStatusHistory`** BUG-01; Regression chờ TV1 sửa)* Test tính tiền phạt quá hạn, thanh toán, miễn phạt, kiểm tra `LoanStatusHistory` (kể cả phiếu quá hạn thực tế), và chạy **Regression Testing** sau khi TV1 sửa lỗi.
   - [x] TV4-P2-T5: *(Đã chạy ×5 lượt: (a) Pass, (b) **Fail** BUG-02, (c) **Fail** BUG-03, (d)(e)(f) Pass; thêm pay-vs-waive **Fail** BUG-04, double-return Pass)* Chạy **Concurrency, State-Invariant & Seed Consistency Testing**: (a) 2 request song song `POST /api/loans` cùng 1 `Copy` -> đúng 1 `201`, 1 `409`; (b) 2 request song song mượn 2 bản sao khác nhau khi độc giả còn 1 slot hạn mức -> đúng 1 `201`, 1 `409`; (c) 2 request song song `POST /api/penalties/{id}/pay` cùng 1 khoản phạt `Unpaid` -> đúng 1 `200`, 1 `409`, DB chỉ có 1 `Payment`; (d) `PUT /api/copies/{id}/status` trên bản sao đang mượn hoặc giữ chỗ `ReadyForPickup` trả `409`; (e) hủy `Reservation` `ReadyForPickup` chuyển bản sao cho người `Pending` kế tiếp hoặc trả `Copy -> Available`; (f) kiểm tra Seed Data nhất quán (`Renewal.NewDueDate == Loan.DueDate`).
4. **Files cần tạo hoặc chỉnh sửa:** Cập nhật `tests/api-collection/*` và lưu bằng chứng chạy test thật tại `tests/evidence/`.
5. **Các bước thực hiện:** Chạy API collection qua Postman/Newman hoặc REST client và script gửi request đồng thời (parallel/barrier), ghi nhận bug cho TV1 sửa nếu fail.
6. **Output:** Bằng chứng API, Business Rule, Concurrency & State-Invariant testing đạt 100%.
7. **Acceptance criteria:**
   - [ ] Tất cả business rules trả đúng mã lỗi và thông báo; không phát sinh lỗi `500`. *(0 lỗi `500`; còn BUG-05/06/08/09)*
   - [ ] 0 trùng phiếu mượn mở, 0 vượt hạn mức mượn, 0 thu phạt 2 lần khi chạy đồng thời; 0 bản sao kẹt trạng thái `Reserved`; tồn tại bảng `__EFMigrationsHistory`. *(Đạt: 0 trùng phiếu, 0 kẹt `ON_HOLD`, có migrations. **Chưa đạt:** vượt hạn mức BUG-02, thu phạt 2 lần BUG-03)*
8. **Cách kiểm thử:** Thực thi lại toàn bộ collection sau khi TV1 fix bug (nếu có).
9. **Dependencies hoặc blockers:** TV1 sửa BUG-01..05, 07..09 (`tests/evidence/test-plan.md` §7); nhóm chốt BUG-06 (thanh toán toàn phần hay từng phần) và cập nhật `docs/api-contract.md` theo §1.0.
10. **Trạng thái hoàn thành:** `IN PROGRESS` — Đã thực thi `2026-12-15` bằng `tests/api-collection/run_api_tests.py` trên Backend `main` `d69abd8` (LocalDB QA): **86 Pass / 12 Fail / 0 Blocked** (98 case, concurrency ×5). Evidence: `tests/evidence/p2/`. **Next task:** regression sau khi TV1 sửa; song song bắt đầu Phase 3 (XML/XSD) & Phase 4 (đối chiếu Report) vì TV2 P4–P6 đã `DONE`.

---

## Phase 3 – Boundary & XML/XSD Testing

1. **Mục tiêu:** Thực hiện Boundary testing cho nghiệp vụ (và ghi nhận **ít nhất 1 business rule được chỉnh sửa sau boundary testing** theo yêu cầu SSI-02) + kiểm thử XML/XSD (1 valid, 2 invalid, rollback không partial update).
2. **Điều kiện tiên quyết:** TV1 Phase 7 và TV2 Phase 4–5 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P3-T1: *(Đã chạy `2026-12-15`, 25 case `TC-BND-*`: 19 Pass / 5 Fail — BUG-10, 12, 13, 14)* Boundary test các giá trị biên (mượn đúng bằng `MaxBorrowLimit` vs vượt 1; trả đúng ngày `DueDate` vs trễ 1 ngày; gia hạn đúng ngày `DueDate` vs quá 1 ngày; thẻ hết hạn đúng ngày hiện tại; độ dài DTO `maxLength + 1` như `Reader.FullName` 151 ký tự -> phải trả `400`, không bao giờ `500`; `POST /api/books` với `ISBN` sai/ngắn như `1234` hoặc `authorIds` không tồn tại -> phải trả `400` và không tạo bản ghi).
   - [ ] TV4-P3-T2: *(Đã phát hiện: hết hạn giữ chỗ không được xử lý (BUG-10), ngưỡng nợ phạt lệch requirements (BUG-14), quy tắc năm xuất bản không thống nhất (BUG-12); chờ TV1/nhóm chỉnh rule rồi TV4 re-test)* Ghi nhận ít nhất 1 trường hợp boundary testing phát hiện bất cập/thiếu sót và phối hợp TV1 chỉnh sửa business rule, lưu vào `AI-Usage/` và báo cáo.
   - [x] TV4-P3-T3: *(11 case `TC-XML-*`: 10 Pass / 1 Fail — 0 partial update, lỗi XSD camelCase có dòng/cột, export UTF-8 round-trip + `xmllint` đạt; BUG-11 import tạo bản sao `ON_LOAN` mồ côi. Phần hiển thị lỗi trên UI (`TC-XML-008`) để Phase 5)* Test import `catalog-valid.xml` (DB tăng đúng số bản ghi), `catalog-invalid-schema.xml` (lỗi XSD dòng/cột ở dạng `camelCase` hiển thị đầy đủ trên UI không bị hàng trắng, `ISBN` ngắn `1234` bị XSD từ chối, DB giữ nguyên), `catalog-invalid-business.xml` (rollback hoàn toàn, DB không đổi một phần), và **test XML Export UTF-8 Round-Trip** (tải raw bytes từ `GET /api/xml/catalog/export`, kiểm tra XML declaration `utf-8`, parse chặt và validate lại với `library-catalog.xsd` đạt 100%).
4. **Files cần tạo hoặc chỉnh sửa:** Bằng chứng boundary & XML test, cập nhật `AI-Usage/02-progress-timeline.md`, `AI-Usage/05-human-verification.md`, `AI-Usage/07-reflection.md`.
5. **Các bước thực hiện:** Chạy test biên + test XML, kiểm tra row count SQL Server trước/sau mỗi lần import lỗi.
6. **Output:** Bằng chứng boundary testing (có 1 rule revised) và XML/XSD verification.
7. **Acceptance criteria:**
   - [ ] Có bằng chứng thật về 1 rule được hiệu chỉnh sau boundary testing. *(Có bằng chứng phát hiện — `tests/evidence/p3/`; chờ sửa + re-test)*
   - [x] 0 partial update khi import XML lỗi. *(TC-XML-003/004/005: row count 6 bảng không đổi)*
8. **Cách kiểm thử:** Kiểm tra DB trước và sau khi chạy 2 file XML không hợp lệ.
9. **Dependencies hoặc blockers:** TV1 sửa BUG-10 (hết hạn giữ chỗ), TV2 sửa BUG-11 (XML status) và BUG-12/13 (quy tắc năm/ISBN); nhóm chốt BUG-14 (ngưỡng nợ phạt) để có **1 rule chỉnh sửa sau boundary testing**.
10. **Trạng thái hoàn thành:** `IN PROGRESS` — Đã chạy `2026-12-15` (`run_phase34_tests.py --phase 3`, DB QA mới): **29 Pass / 6 Fail / 0 Blocked**. Evidence: `tests/evidence/p3/` (results, xmllint output, file XML đầu vào, export round-trip). **Next task:** re-test sau khi rule được chỉnh và ghi vào `AI-Usage/07-reflection.md` §2.

---

## Phase 4 – Aggregation & Integration Testing

1. **Mục tiêu:** Kiểm chứng tính chính xác của 7 chỉ số báo cáo SSI-02, đối chiếu số liệu từ API với tính toán thủ công trên SQL Server và kiểm tra Export (CSV/JSON/XML).
2. **Điều kiện tiên quyết:** TV2 Phase 6 (`ReportsController`) `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P4-T1: *(SQL tính tay trên Seed Data gốc — `run_phase34_tests.py` hàm `sql_kpis`/`sql_monthly`/`sql_popular`/`sql_inactive`)* Truy vấn SQL trực tiếp trên Seed Data để tính tay 7 chỉ số (`Active loans`, `Overdue loans`, `Availability`, `Monthly volume`, `Popular titles`, `Inactive items`, `Average loan duration`).
   - [x] TV4-P4-T2: *(Khớp 100% KPI, monthly, popular, drill-down active/overdue/returned/category/book/month (giao một phần), 2 khoảng ngày × `categoryId`; `fromDate > toDate` → `400` ×5. Lệch: `inactive-items` cắt 5000/7307 dòng — BUG-15)* So sánh kết quả tính tay với response của `/api/reports/dashboard`, `/popular-titles`, `/inactive-items`, `/drill-down` theo nhiều filter (`fromDate`, `toDate`, `categoryId`); kiểm tra gửi `fromDate > toDate` trả `400 Bad Request`; xác minh `dimension=month` **luôn giao với `[fromDate, toDate]`** + `categoryId`, và số dòng drill-down của từng KPI (`active`, `overdue`, `returned`) khớp đúng với chỉ số trên Dashboard (KPI `Availability` mở phân rã bản sao, không trả `Loan` chung).
   - [x] TV4-P4-T3: *(Export csv/json/xml `200`, Content-Type đúng, `activeLoans` khớp dashboard ở cả 3 file — `tests/evidence/p4/report-export.*`)* Kiểm tra file Export tải về khớp số liệu hiển thị.
4. **Files cần tạo hoặc chỉnh sửa:** Báo cáo đối chiếu số liệu tại `tests/evidence/` (hoặc mục trong Final Report).
5. **Các bước thực hiện:** Chạy SQL đối chiếu và gọi API với các tổ hợp filter biên ngày.
6. **Output:** Bảng đối chứng số liệu Report khớp 100%.
7. **Acceptance criteria:**
   - [ ] Không sai lệch số liệu giữa SQL, API và UI Dashboard. *(SQL ↔ API ↔ Export: khớp, trừ BUG-15; so với UI Dashboard làm ở Phase 5)*
8. **Cách kiểm thử:** Tạo thêm 1 loan mới và xác minh `Active loans` và `Monthly volume` tăng đúng 1.
9. **Dependencies hoặc blockers:** TV2 sửa BUG-15 (tổng số/phân trang cho `inactive-items`); đối chiếu UI Dashboard cần Frontend chạy cùng Backend (gộp vào Phase 5).
10. **Trạng thái hoàn thành:** `IN PROGRESS` — Đã chạy `2026-12-15` (`run_phase34_tests.py --phase 4` trên Seed Data gốc): **13 Pass / 1 Fail / 1 Blocked** (`TC-RPT-015`: seed thật không tái tạo bộ mẫu §4, đã đối chiếu trực tiếp trên seed thật). Kiểm thử tăng 1 loan: `activeLoans` 5→6, `availableCopies` 13→12, tháng hiện tại 2→3. Evidence: `tests/evidence/p4/`.

---

## Phase 5 – End-to-End & Deployment Testing

1. **Mục tiêu:** Kiểm thử End-to-End hoàn chỉnh trên **Deployed Frontend URL + Deployed Backend URL** (tuyệt đối không chỉ chạy localhost).
2. **Điều kiện tiên quyết:** TV2 Phase 8–9 và TV3 Phase 7 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV4-P5-T1: Chạy kịch bản E2E đầy đủ: Đăng nhập Deployed Frontend -> Thực hiện thao tác nghiệp vụ (tạo phiếu mượn/trả) -> Deployed API -> DB update -> Refresh Dashboard thấy KPI thay đổi -> Upload & validate XML với XSD.
   - [ ] TV4-P5-T2: Kiểm tra trải nghiệm 4 roles trên bản deployed, kiểm tra client-side validation, thông báo lỗi, **responsive ở viewport mobile `390px`** (không tràn ngang), **tự xóa session & chuyển về `/login` khi gặp `401 Unauthorized`**, có loading state và **0 `unhandledrejection`** khi giả lập lỗi API trên danh mục/export/dashboard.
   - [ ] TV4-P5-T3: Thu thập screenshots/logs thật phục vụ Báo cáo và Demo Video, và chạy lại **Regression Testing** cho các lỗi đã sửa trước khi đóng băng bản demo.
4. **Files cần tạo hoặc chỉnh sửa:** Tài liệu E2E test evidence tại `tests/evidence/`, cập nhật `AI-Usage/05-human-verification.md`.
5. **Các bước thực hiện:** Thực hiện trực tiếp trên trình duyệt với URL production.
6. **Output:** Bằng chứng E2E trên hệ thống đã deploy.
7. **Acceptance criteria:**
   - [ ] Toàn bộ luồng E2E chạy thông suốt trên bản deploy public.
8. **Cách kiểm thử:** Quay màn hình và lưu HAR/Network screenshots chứng minh gọi Deployed API.
9. **Dependencies hoặc blockers:** Phụ thuộc Deploy cả 2 tầng (TV2 P8 & TV3 P7). Trước khi deploy cần TV3 + TV1 sửa BUG-16..18 (5 màn hình FE lỗi 500, tạo loan và thu phạt trên FE không hoạt động) — nếu không, luồng E2E bắt buộc (FE → API → DB → Dashboard) sẽ không chạy được.
10. **Trạng thái hoàn thành:** `TODO` *(chưa có bản deploy)* — Đã **tập dượt local** `2026-12-15` (`run_local_e2e.py`, run `1215133721`): **9 Pass / 4 Fail / 1 Blocked** — đăng nhập 4 role, menu/quyền, upload XML, drill-down, miễn phạt, trả sách, validation form đạt; lỗi BUG-16..19. Evidence: `tests/evidence/p5-local/`. **Next task:** chạy lại sau khi sửa BUG-16..18, rồi chạy chính thức trên URL deploy.

---

## Phase 6 – Final Report

1. **Mục tiêu:** Biên soạn Báo cáo cuối kỳ (20–30 trang) và hoàn thiện toàn bộ thư mục `AI-Usage/` đạt đầy đủ yêu cầu chấm điểm.
2. **Điều kiện tiên quyết:** TV4 Phase 2–5 `DONE`; toàn bộ thành viên gửi đủ nhật ký AI và phần đóng góp.
3. **Checklist nhiệm vụ:**
   - [ ] TV4-P6-T1: Tổng hợp và rà soát toàn bộ 7 file trong `AI-Usage/`, đảm bảo có >= 3 trường hợp AI suggestion bị sửa/từ chối và 1 rule sửa sau boundary testing, không lộ secrets.
   - [ ] TV4-P6-T2: Viết Final Report (20–30 trang) gồm: Giới thiệu, Yêu cầu & Business Rules, Kiến trúc & Use Case & ERD, Thiết kế API & XML/XSD, Công thức Aggregation & Reports, Triển khai & Deployment, Kiểm thử & Boundary results, Tổng hợp AI-Usage, Bảng đóng góp (Contribution table) có xác nhận của 4 thành viên.
   - [ ] TV4-P6-T3: Rà soát chéo toàn bộ số liệu, URLs, ảnh chụp trong báo cáo với hệ thống thật.
4. **Files cần tạo hoặc chỉnh sửa:** File báo cáo cuối kỳ (`docs/report/` hoặc file nộp theo quy định), hoàn thiện `AI-Usage/*.md`.
5. **Các bước thực hiện:** Tổng hợp tài liệu từ `docs/`, kết quả test từ Phase 2–5 và `AI-Usage/`.
6. **Output:** Final Report hoàn chỉnh (20–30 trang) và `AI-Usage/` đầy đủ.
7. **Acceptance criteria:**
   - [ ] Độ dài 20–30 trang, đủ sơ đồ Use Case, Architecture, ERD, công thức báo cáo, >= 3 AI modified/rejected cases, Contribution table có xác nhận 4 thành viên.
8. **Cách kiểm thử:** Kiểm tra từng mục so với Section V & Section VI của đề bài giảng viên.
9. **Dependencies hoặc blockers:** Cần dữ liệu thực tế từ TV1, TV2, TV3.
10. **Trạng thái hoàn thành:** `TODO`

---

## Phase 7 – Slides, Demo Video & Submission

1. **Mục tiêu:** Chuẩn bị Presentation Slides, quay Demo Video (7–10 phút), kiểm tra lại toàn bộ 14 deliverables và chuẩn bị bảo vệ (đảm bảo cả 4 thành viên hiểu toàn hệ thống).
2. **Điều kiện tiên quyết:** TV4 Phase 6 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV4-P7-T1: Thiết kế Presentation Slides ngắn gọn, rõ sơ đồ, demo flow và AI reflection.
   - [ ] TV4-P7-T2: Quay Video Demo (7–10 phút) thể hiện đủ: 4 roles, nghiệp vụ chính, E2E trên bản deployed, XML/XSD valid & invalid, Dashboard drill-down & export.
   - [ ] TV4-P7-T3: Kiểm tra lại 14 deliverables trong `plans/MASTER-ROADMAP.md` (bao gồm 4 demo accounts) và tổ chức buổi tập bảo vệ chéo cho cả 4 thành viên theo 5 câu hỏi Mục IX (giải thích quan hệ ERD, trace request FE -> Deployed API, chạy validate XML với XSD, tính tay lại 1 chỉ số Report, và giải trình 1 quyết định dùng AI).
4. **Files cần tạo hoặc chỉnh sửa:** Slides trình chiếu, link/file video demo, cập nhật cuối cùng `plans/MASTER-ROADMAP.md`.
5. **Các bước thực hiện:** Chuẩn bị kịch bản video, quay trên bản deployed, rà soát checklist nộp bài.
6. **Output:** Bộ sản phẩm hoàn chỉnh sẵn sàng nộp và bảo vệ.
7. **Acceptance criteria:**
   - [ ] Video dài 7–10 phút, âm thanh/hình ảnh rõ, chạy trên bản deployed.
   - [ ] 14/14 mục trong deliverables checklist đều đạt.
8. **Cách kiểm thử:** Xem lại toàn bộ video và kiểm tra mọi link nộp bài ở chế độ ẩn danh.
9. **Dependencies hoặc blockers:** Phụ thuộc toàn bộ nhóm.
10. **Trạng thái hoàn thành:** `TODO`

---

## Overall Completion Checklist (TV4)

- [ ] Phase 1 – Test Planning & AI-Usage Setup (`IN PROGRESS` — nội dung xong, chờ review chéo)
- [ ] Phase 2 – API & Business Rule Testing (`IN PROGRESS` — đã chạy 86/12, chờ TV1 sửa bug + regression)
- [ ] Phase 3 – Boundary & XML/XSD Testing (`IN PROGRESS` — đã chạy 29/6, chờ chỉnh rule + re-test)
- [ ] Phase 4 – Aggregation & Integration Testing (`IN PROGRESS` — 13/1/1, chờ BUG-15 + đối chiếu UI ở P5)
- [ ] Phase 5 – End-to-End & Deployment Testing (`TODO` — chờ deploy; tập dượt local 9/4/1)
- [ ] Phase 6 – Final Report
- [ ] Phase 7 – Slides, Demo Video & Submission
- [ ] Đủ 14/14 deliverables nộp bài và cả 4 thành viên sẵn sàng trả lời vấn đáp.
