# Implementation Plan — TV4: QA, AI Docs & Report Lead

- **Owner:** TV4 (QA, AI Docs & Report Lead)
- **Objective:** Xây dựng Test Plan, thực hiện kiểm thử API, Boundary testing, Business Rule testing, XML/XSD testing, đối chiếu số liệu Report & E2E trên bản deployed; quản lý hồ sơ `AI-Usage/`, biên soạn Báo cáo cuối kỳ (20–30 trang), Presentation Slides, Demo Video (7–10 phút), Contribution table và rà soát 14 deliverables.
- **Dependencies:** `docs/` và `AI-Usage/` từ TV2; Backend APIs từ TV1 & TV2; Frontend & Deployed URLs từ TV2 & TV3.
- **Current status:** `IN PROGRESS` *(Phases 1, 2, 3, 4, 6 `DONE` — 45/45 xUnit, 27/27 Live API, 11/11 SQL reconciliation, Boundary rule revision, Final Report DOCX, AI-Usage hoàn tất; Phase 5 `IN PROGRESS` — Local Docker + Playwright E2E `DONE`, public deployed URL E2E `BLOCKED` chờ TV2 P8 & TV3 P7; Phase 7 `IN PROGRESS` — Slides `DONE` & `demo-script.md` sẵn sàng, chưa ghi hình Demo Video MP4/link)*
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
   - [x] TV4-P1-T1: Lập danh sách Test Cases (`tests/evidence/test-plan.md`, đủ 9 trường) cho Positive, Negative, Boundary, Concurrency, State Invariants, Security/Ownership, UI Resilience & Responsive (`390x844`), XML/XSD, Report Reconciliation và E2E.
   - [x] TV4-P1-T2: Tạo API Test Collection (`tests/api-collection/ssi02-library.http` và `tests/api-collection/ssi02-library.postman_collection.json`) bao phủ 10 nhóm API theo `docs/api-contract.md`.
   - [x] TV4-P1-T3: Hoàn thiện nhật ký `AI-Usage/01..07.md` cho cả 4 thành viên, bao phủ đủ 6 hạng mục bắt buộc của SSI-02 (`catalogue`, `overdue logic`, `search`, `reports`, `tests`, `deployment`).
4. **Files cần tạo hoặc chỉnh sửa:** `tests/api-collection/*`, `tests/evidence/test-plan.md`, cập nhật `AI-Usage/`.
5. **Các bước thực hiện:** Đọc yêu cầu, viết test matrix (Input, Expected Status, Expected DB state), dựng collection mẫu.
6. **Output:** Test Plan và API Collection khung sẵn sàng kiểm thử.
7. **Acceptance criteria:**
   - [x] Bao phủ đủ tất cả business rules và 4 roles.
   - [x] Có kịch bản riêng cho boundary testing để rút ra điều chỉnh rule (`tests/evidence/boundary-rule-revision.md`).
8. **Cách kiểm thử:** Đối chiếu Test Plan và API Collection với `docs/api-contract.md` và mã nguồn thực tế.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 2 – API & Business Rule Testing

1. **Mục tiêu:** Kiểm thử thực tế toàn bộ APIs, phân quyền 4 roles và các business rules mượn/trả/gia hạn/đặt trước/tiền phạt của TV1.
2. **Điều kiện tiên quyết:** TV1 hoàn thành Phase 3–6 (có thể test incremental từng module ngay sau TV1 P3–P4 và P5–P6); TV4 Phase 1 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P2-T1: Chạy test bảo mật JWT & phân quyền/ownership (`401`/`403`, `READER` cross-reader isolation, Admin `PUT /api/users/{id}/role` & `/status` + self-demotion/self-lockout `409`), kiểm tra CRUD & 2 EF Core Migrations (`__EFMigrationsHistory`).
   - [x] TV4-P2-T2: Test rule giới hạn mượn sách (`Borrowing Limit`), tự tạo `Standard` membership khi register, và hàng đợi đặt trước (`FIFO Reservation Queue`).
   - [x] TV4-P2-T3: Test chặn gia hạn khi quá hạn, vượt giới hạn gia hạn, hoặc có độc giả khác đang đặt trước.
   - [x] TV4-P2-T4: Test tính tiền phạt quá hạn/hư hỏng, thanh toán (`/pay` & `/payments`, `PARTIALLY_PAID`), miễn phạt (`/waive`), `LoanStatusHistory` (`GET /api/loans/{id}/history`), và Regression Testing.
   - [x] TV4-P2-T5: Chạy **Concurrency, State-Invariant & Seed Consistency Testing**: (a) 2 request song song `POST /api/loans` cùng 1 `Copy` -> `[201, 409]`; (b) 2 request song song tại hạn mức còn 1 slot -> `[201, 409]`; (c) 2 request song song `POST /api/penalties/{id}/pay` -> `[201, 409]`, `balance = 0`; (d) `PUT`/`PATCH /api/copies/{id}/status` trên bản sao `ON_LOAN` -> `409`; (e) hủy `Reservation` giải phóng bản sao; (f) Seed Data nhất quán (`7.312` books, `20` `loan_status_history`).
4. **Files cần tạo hoặc chỉnh sửa:** Cập nhật `tests/api-collection/*` và lưu bằng chứng chạy test thật tại `tests/evidence/`.
5. **Các bước thực hiện:** Chạy API collection qua Postman/Newman hoặc REST client và script gửi request đồng thời (parallel/barrier), ghi nhận bug cho TV1 sửa nếu fail.
6. **Output:** Bằng chứng API, Business Rule, Concurrency & State-Invariant testing đạt 100%.
7. **Acceptance criteria:**
   - [x] Tất cả business rules trả đúng mã lỗi và thông báo; không phát sinh lỗi `500` (`45/45` xUnit PASSED, `27/27` Live API PASSED).
   - [x] 0 trùng phiếu mượn mở, 0 vượt hạn mức mượn, 0 thu phạt 2 lần khi chạy đồng thời trên cả xUnit lẫn SQL Server thật; tồn tại `__EFMigrationsHistory`.
8. **Cách kiểm thử:** Xem `tests/evidence/unit-integration-test-results.md` và `tests/evidence/e2e-verification-report.md`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 3 – Boundary & XML/XSD Testing

1. **Mục tiêu:** Thực hiện Boundary testing cho nghiệp vụ (và ghi nhận **ít nhất 1 business rule được chỉnh sửa sau boundary testing** theo yêu cầu SSI-02) + kiểm thử XML/XSD (1 valid, 2 invalid, rollback không partial update).
2. **Điều kiện tiên quyết:** TV1 Phase 7 và TV2 Phase 4–5 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P3-T1: Boundary test các giá trị biên (mượn đúng bằng `MaxActiveLoans` vs vượt 1; trả đúng ngày `DueDate` `0` phạt vs trễ ngày; `ISBN` sai/sai checksum -> `400`; mật khẩu yếu -> `400`; `Waive` reason `0`/`256` -> `400`, `255` -> `200`; `fromDate > toDate` -> `400`).
   - [x] TV4-P3-T2: Ghi nhận bằng chứng hiệu chỉnh business rules & boundary hardening sau kiểm thử biên tại `tests/evidence/boundary-rule-revision.md` và `AI-Usage/07-reflection.md`.
   - [x] TV4-P3-T3: Test import `catalog-valid.xml` (`200`), `catalog-invalid-schema.xml` (`400`, `camelCase` `errors[]`, 0 thay đổi DB), `catalog-invalid-business.xml` (`409` rollback, 0 thay đổi DB), và XML Export UTF-8 Round-Trip (`urn:ssi02:library-catalog:v1` PASS XSD).
4. **Files cần tạo hoặc chỉnh sửa:** Bằng chứng boundary & XML test, cập nhật `AI-Usage/02-progress-timeline.md`, `AI-Usage/05-human-verification.md`, `AI-Usage/07-reflection.md`.
5. **Các bước thực hiện:** Chạy test biên + test XML, kiểm tra row count SQL Server trước/sau mỗi lần import lỗi.
6. **Output:** Bằng chứng boundary testing (có 1 rule revised) và XML/XSD verification.
7. **Acceptance criteria:**
   - [x] Có bằng chứng thật về hiệu chỉnh rule sau boundary testing (`tests/evidence/boundary-rule-revision.md`).
   - [x] 0 partial update khi import XML lỗi.
8. **Cách kiểm thử:** Đã kiểm chứng qua xUnit (`45/45`) và Live Docker SQL Server (`27/27`).
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 4 – Aggregation & Integration Testing

1. **Mục tiêu:** Kiểm chứng tính chính xác của 7 chỉ số báo cáo SSI-02, đối chiếu số liệu từ API với tính toán thủ công trên SQL Server và kiểm tra Export (CSV/JSON/XML).
2. **Điều kiện tiên quyết:** TV2 Phase 6 (`ReportsController`) `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P4-T1: Truy vấn SQL trực tiếp trên SQL Server (`sqlcmd`) tính tay toàn bộ 11 chỉ số/dimensions báo cáo (`activeLoans=5`, `overdueLoans=2`, `availableCopies=7`, `activeInventoryCopies=22`, `availabilityRatePercent=31.82`, `averageLoanDurationDays=6.38`, `periodLendingVolume=21`, `popularTitlesTop1=5`, `drill-down active=5/overdue=2/returned=16`).
   - [x] TV4-P4-T2: Đối chiếu 11/11 chỉ số SQL-vs-API khớp 100% (`tests/evidence/report-reconciliation.md`); kiểm tra `fromDate > toDate` trả `400 Bad Request`.
   - [x] TV4-P4-T3: Kiểm tra file Export CSV/JSON/XML tải về hợp lệ, khớp dữ liệu, không BOM, chống CWE-1236.
4. **Files cần tạo hoặc chỉnh sửa:** Báo cáo đối chiếu số liệu tại `tests/evidence/` (hoặc mục trong Final Report).
5. **Các bước thực hiện:** Chạy SQL đối chiếu và gọi API với các tổ hợp filter biên ngày.
6. **Output:** Bảng đối chứng số liệu Report khớp 100%.
7. **Acceptance criteria:**
   - [x] Không sai lệch số liệu giữa SQL, API và UI Dashboard (`11/11 MATCH`).
8. **Cách kiểm thử:** Xem `tests/evidence/report-reconciliation.md`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 5 – End-to-End & Deployment Testing

1. **Mục tiêu:** Kiểm thử End-to-End hoàn chỉnh trên **Deployed Frontend URL + Deployed Backend URL** (tuyệt đối không chỉ chạy localhost).
2. **Điều kiện tiên quyết:** TV2 Phase 8–9 và TV3 Phase 7 `DONE`.
3. **Checklist nhiệm vụ:**
   - [ ] TV4-P5-T1 *(Local Docker E2E `DONE`; Public Deployed E2E `BLOCKED` chờ TV2 P8 & TV3 P7)*: Đã chạy E2E đầy đủ trên Docker Compose local (`27/27` Live API + Playwright real browser); chờ URL public để chạy lại trên môi trường deployed.
   - [ ] TV4-P5-T2 *(Local Docker + Playwright E2E `DONE`; Public Deployed E2E `BLOCKED` chờ TV2 P8 & TV3 P7)*: Đã xác minh trên Docker Compose: 4-role nav, `390x844` `scrollWidth=390 == innerWidth=390` (sau khi phát hiện & sửa lỗi tràn footer `455px`), `401` xóa session & redirect `/Account/Login?returnUrl=%2FLoans`, 0 console error, 0 page error, 0 HTTP 5xx; chờ xác minh lại trên URL public.
   - [x] TV4-P5-T3: Đã thu thập 6 screenshots Playwright thật (`tests/evidence/screenshots/`), lập báo cáo `tests/evidence/e2e-verification-report.md` và chạy Regression Testing sau sửa lỗi mobile overflow (`390x844`).
4. **Files cần tạo hoặc chỉnh sửa:** Tài liệu E2E test evidence tại `tests/evidence/`, cập nhật `AI-Usage/05-human-verification.md`.
5. **Các bước thực hiện:** Thực hiện trực tiếp trên trình duyệt với URL production.
6. **Output:** Bằng chứng E2E trên hệ thống đã deploy.
7. **Acceptance criteria:**
   - [ ] Toàn bộ luồng E2E chạy thông suốt trên bản deploy public.
8. **Cách kiểm thử:** Quay màn hình và lưu HAR/Network screenshots chứng minh gọi Deployed API.
9. **Dependencies hoặc blockers:** **BLOCKED (External):** Phần E2E trên public URL phụ thuộc Deploy cả 2 tầng (TV2 P8 & TV3 P7). *(Phần Local Docker Compose + Playwright E2E đã PASS 100%.)*
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Local Docker + Playwright E2E `DONE`; Public Deployed E2E `BLOCKED` chờ TV2 P8 & TV3 P7)*

---

## Phase 6 – Final Report

1. **Mục tiêu:** Biên soạn Báo cáo cuối kỳ (20–30 trang) và hoàn thiện toàn bộ thư mục `AI-Usage/` đạt đầy đủ yêu cầu chấm điểm.
2. **Điều kiện tiên quyết:** TV4 Phase 2–5 `DONE`; toàn bộ thành viên gửi đủ nhật ký AI và phần đóng góp.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P6-T1: Tổng hợp và rà soát toàn bộ 7 file trong `AI-Usage/` (9+ trường hợp `Modified`/`Rejected`, boundary-rule revision `tests/evidence/boundary-rule-revision.md`, 0 secrets).
   - [x] TV4-P6-T2: Biên soạn Final Report DOCX hoàn chỉnh tại `docs/report/SSI02-Group05-Final-Report.docx` (đầy đủ 13 mục SSI-02, bảng đối chiếu 11/11 SQL-vs-API, ảnh chụp Playwright thật, tổng hợp AI-Usage & Contribution table).
   - [x] TV4-P6-T3: Rà soát chéo toàn bộ số liệu (`45/45` xUnit, `27/27` Live API, `11/11` SQL reconciliation), ảnh chụp thật và ghi nhận trung thực trạng thái public deployment pending.
4. **Files cần tạo hoặc chỉnh sửa:** File báo cáo cuối kỳ (`docs/report/` hoặc file nộp theo quy định), hoàn thiện `AI-Usage/*.md`.
5. **Các bước thực hiện:** Tổng hợp tài liệu từ `docs/`, kết quả test từ Phase 2–5 và `AI-Usage/`.
6. **Output:** Final Report hoàn chỉnh (20–30 trang) và `AI-Usage/` đầy đủ.
7. **Acceptance criteria:**
   - [x] Final Report (`docs/report/SSI02-Group05-Final-Report.docx`) đạt yêu cầu nội dung, sơ đồ, công thức báo cáo, >= 3 AI modified/rejected cases, boundary-rule revision và Contribution table.
8. **Cách kiểm thử:** Xác minh cấu trúc DOCX bằng Python (`python-docx`) và đối chiếu chéo số liệu với `tests/evidence/`.
9. **Dependencies hoặc blockers:** Không có.
10. **Trạng thái hoàn thành:** `DONE`

---

## Phase 7 – Slides, Demo Video & Submission

1. **Mục tiêu:** Chuẩn bị Presentation Slides, quay Demo Video (7–10 phút), kiểm tra lại toàn bộ 14 deliverables và chuẩn bị bảo vệ (đảm bảo cả 4 thành viên hiểu toàn hệ thống).
2. **Điều kiện tiên quyết:** TV4 Phase 6 `DONE`.
3. **Checklist nhiệm vụ:**
   - [x] TV4-P7-T1: Thiết kế Presentation Slides tại `docs/report/SSI02-Group05-Presentation.pptx` (kèm ảnh chụp Playwright thật, bảng KPI & kết quả kiểm thử).
   - [ ] TV4-P7-T2 *(Chưa ghi hình MP4/link)*: Quay Video Demo (7–10 phút) — **đã chuẩn bị sẵn kịch bản từng bước tại `docs/report/demo-script.md` sẵn sàng ghi hình** (chờ thành viên nhóm quay & đính kèm link/MP4).
   - [ ] TV4-P7-T3: Rà soát cuối cùng 14 deliverables trong `plans/MASTER-ROADMAP.md` (hiện đạt `11/14`; còn 3 mục chờ bên ngoài: Deployed BE URL, Deployed FE URL, Demo Video) và tổ chức buổi tập bảo vệ chéo 4 thành viên.
4. **Files cần tạo hoặc chỉnh sửa:** Slides trình chiếu, link/file video demo, cập nhật cuối cùng `plans/MASTER-ROADMAP.md`.
5. **Các bước thực hiện:** Chuẩn bị kịch bản video, quay trên bản deployed, rà soát checklist nộp bài.
6. **Output:** Bộ sản phẩm hoàn chỉnh sẵn sàng nộp và bảo vệ.
7. **Acceptance criteria:**
   - [ ] Video dài 7–10 phút, âm thanh/hình ảnh rõ, chạy trên bản deployed.
   - [ ] 14/14 mục trong deliverables checklist đều đạt.
8. **Cách kiểm thử:** Xem lại toàn bộ video và kiểm tra mọi link nộp bài ở chế độ ẩn danh.
9. **Dependencies hoặc blockers:** Chờ ghi hình Demo Video (đã có `docs/report/demo-script.md`) và URL public deployment (TV2 P8 & TV3 P7).
10. **Trạng thái hoàn thành:** `IN PROGRESS` *(Slides `DONE`, Demo Script `DONE`; chờ ghi hình Demo Video & public URLs)*

---

## Overall Completion Checklist (TV4)

- [x] Phase 1 – Test Planning & AI-Usage Setup (`DONE` — `test-plan.md`, `.http` & Postman collections)
- [x] Phase 2 – API & Business Rule Testing (`DONE` — `45/45` xUnit, `27/27` Live API/RBAC/Concurrency)
- [x] Phase 3 – Boundary & XML/XSD Testing (`DONE` — `boundary-rule-revision.md` + XML rollback & UTF-8 round-trip)
- [x] Phase 4 – Aggregation & Integration Testing (`DONE` — `11/11` SQL-vs-API reconciliation in `report-reconciliation.md`)
- [ ] Phase 5 – End-to-End & Deployment Testing (`IN PROGRESS` — Local Docker + Playwright Desktop/Mobile E2E `DONE`; Public Deployed E2E **BLOCKED** chờ TV2 P8 & TV3 P7)
- [x] Phase 6 – Final Report (`DONE` — `docs/report/SSI02-Group05-Final-Report.docx` & `AI-Usage/01..07.md`)
- [ ] Phase 7 – Slides, Demo Video & Submission (`IN PROGRESS` — Slides `DONE`, `demo-script.md` ready; Demo Video recording pending)
- [ ] Đủ 14/14 deliverables nộp bài *(hiện đạt 11/14; còn Deployed BE URL, Deployed FE URL, Demo Video)*.
