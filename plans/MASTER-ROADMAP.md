# Master Roadmap — Group 05 SSI-02: Library Lending and Resource Management System

> **Mục tiêu:** Điều phối tiến độ toàn dự án cho 4 thành viên, làm rõ dependencies, các luồng công việc song song và trạng thái hoàn thành tổng thể.

---

## 1. Phân công tổng quan (Single Primary Owner)

| Thành viên | Vai trò | Plan phụ trách | Phạm vi chính |
|---|---|---|---|
| **TV1** | Backend & Database Lead | [TV1-BACKEND.md](TV1-BACKEND.md) | ASP.NET Core Web API, ERD/Entities/`DbContext`, Migrations, Auth/RBAC, CRUD, Lending/Return/Renewal/Reservation, Penalty/Payment, Status History, Seed Data |
| **TV2** | Integration, Data & DevOps | [TV2-INTEGRATION-DEVOPS.md](TV2-INTEGRATION-DEVOPS.md) | Repo setup, Docker SQL Server, CI/CD, XML/XSD schema & samples, XML Import/Export APIs, Aggregation & Reporting APIs, Report Export, Deploy Backend+DB |
| **TV3** | Frontend Lead | [TV3-FRONTEND.md](TV3-FRONTEND.md) | Web Frontend setup, Auth UI, Role-based UI, Catalogue/Reader/Lending/Penalty screens, XML Import/Export UI, Dashboard (KPIs, Charts, Filters, Drill-down, Export), Deploy Frontend |
| **TV4** | QA, AI Docs & Report Lead | [TV4-QA-DOCUMENTATION.md](TV4-QA-DOCUMENTATION.md) | Test Plan, API/Boundary/Business Rule/XML/Report/E2E Testing, quản lý `AI-Usage/`, Final Report (20–30 trang), Slides, Demo Video (7–10 phút), Contribution table |

---

## 2. Biểu đồ Dependencies giữa các thành viên

```mermaid
flowchart LR
    TV2_INFRA["TV2 Foundation: Repo, SQL Server Docker, Infra CI (DONE)"] --> TV1_P12["TV1 P1-P2: Web API, Entities, DbContext, Migrations"]
    TV2_INFRA --> TV2_P4["TV2 P4: XML Data Contract & XSD (Song song)"]
    TV2_INFRA --> TV3_P1["TV3 P1-P3: Frontend Setup, Auth & Catalogue UI (theo api-contract.md)"]
    TV2_INFRA --> TV4_P1["TV4 P1: Test Plan & AI-Usage Setup"]

    TV1_P12 --> TV1_P34["TV1 P3-P4: Auth, Catalogue & Reader CRUD"]
    TV1_P12 --> TV2_P5["TV2 P5: XML Import/Export Service"]
    TV2_P4 --> TV2_P5
    TV2_P4 --> TV4_P3X["TV4 P3: Test XSD & 3 XML samples"]

    TV1_P34 --> TV4_P2A["TV4 P2: Test Auth/RBAC & CRUD (Incremental)"]
    TV1_P56["TV1 P5-P6: Lending, Return, Renewal, Reservation, Penalty"] --> TV2_P6["TV2 P6: Aggregation & Reporting APIs"]
    TV1_P56 --> TV4_P2B["TV4 P2-P3: Test Lending Rules & Boundary"]
    TV1_P7["TV1 P7: Validation & Seed Data"] --> TV4_P4["TV4 P4: Report Reconciliation"]
    TV2_P6 --> TV4_P4

    TV2_P5 --> TV2_P7["TV2 P7: Full-Stack Compose & FE-BE Integration"]
    TV2_P6 --> TV2_P7
    TV3_P46["TV3 P4-P6: Lending, XML & Dashboard UI"] --> TV2_P7

    TV2_P7 --> TV2_P8["TV2 P8: Deploy Backend & DB (lay Backend URL)"]
    TV2_P8 --> TV3_P7["TV3 P7: Deploy Frontend (tro ve Backend URL -> gui FE URL lai cho TV2 set CORS)"]
    TV3_P7 --> TV2_P9["TV2 P9: Update CORS & Verify Deployment"]
    TV2_P9 --> TV4_P5["TV4 P5: E2E Deployed Testing"]
    TV4_P5 --> TV4_P67["TV4 P6-P7: Final Report, Slides & Demo Video"]
```

---

## 3. Các công việc có thể làm song song

- **Ngay từ đầu (không phải chờ nhau):**
  - **TV2** đã xong Foundation (`Repo`, `docs/`, `plans/`, Docker SQL Server, Infra CI) và làm ngay **Phase 4 (XML/XSD + 3 file mẫu)** song song với TV1.
  - **TV1** làm **Phase 1–2** (Web API, Entities, `LibraryDbContext`, Migrations) kết nối SQL Server Docker sẵn có.
  - **TV3** làm **Phase 1–3** (Frontend setup, Auth & Catalogue UI) dựa trực tiếp trên `docs/api-contract.md` (không cần đợi TV1 xong hết mới dựng màn hình).
  - **TV4** làm **Phase 1** (Test Plan, API Collection khung, hướng dẫn `AI-Usage/`) ngay từ đầu và test incremental từng module ngay khi TV1/TV2 hoàn thành.
- **Giai đoạn tích hợp & deploy:**
  - Sau khi **TV2 Phase 8** deploy xong Backend+DB và gửi URL cho **TV3 Phase 7** deploy Frontend, **TV2** cập nhật `CORS_ALLOWED_ORIGINS` khớp URL Frontend rồi chuyển qua **TV4 Phase 5** kiểm thử E2E.

---

## 4. Milestones & Tiến độ dự kiến

| Milestone | Mô tả mục tiêu | Điều kiện đạt | Dự kiến |
|---|---|---|---|
| **M1 — Foundation & Infra** | Repo, Docs, Plans, Docker SQL Server, Full-Stack Compose prep, Infra CI sẵn sàng | SQL Server chạy healthy qua Docker Compose, GitHub Actions CI xanh | Tuần 1 (`DONE` — xác minh local & GitHub Actions `#47155567411` `2026-12-03`/`04`) |
| **M2 — Core Backend & DB** | Entities, Migrations, Auth, CRUD, Lending, Penalty, `LoanStatusHistory`, Concurrency & CSV Seed Data (`src/Backend/LibraryManagement/`) | Swagger đầy đủ, 2 migrations, CSV 7.300 + demo seed, 45/45 xUnit & 27/27 Live API | Tuần 2 (`DONE` — hoàn tất TV1 P1–P7 trên `feat/complete-ssi02`) |
| **M3 — Integration & FE** | XML/XSD Import/Export, Aggregation APIs, toàn bộ UI & Dashboard, đồng bộ 6 contract gaps FE–BE, nâng cấp Frontend `.NET 10`, Docker Compose 3 services & Playwright E2E | Toàn bộ màn hình MVC `.NET 10` (Books/CatalogMeta/Readers/Loans+History/Reservations/Penalties/Users/XmlCatalog/Dashboard) pass Desktop `1440x900` & Mobile `390x844` | Tuần 3 (`DONE` — TV2 P1–P7 & TV3 P1–P6 verified 100% qua Docker Compose + Playwright) |
| **M4 — Deployment & QA** | QA Test Suite, Boundary & SQL Reconciliation (`11/11`), Deploy lên Azure (Caddy HTTPS + Docker Compose), E2E Verification | QA/Boundary/SQL Reconciliation/Local & Azure Deployed E2E (`37/37` API + `29/29` Playwright) + `.github/workflows/cd-azure.yml` | Tuần 4 (`DONE` — Deployed & Verified trên Azure `2026-12-15`) |
| **M5 — Submission** | Final Report DOCX (20–30 trang), AI-Usage, Presentation Slides, Demo Script & Video 7–10 phút | Đủ 14 deliverables trong checklist | Trước hạn nộp (`IN PROGRESS` — `13/14` `DONE`; còn ghi hình Demo Video MP4/link từ `demo-script.md`) |

---

## 5. Checklist toàn bộ Deliverables bắt buộc (14 mục theo tài liệu giảng viên)

- [x] 1. Repository URL và commit history có đóng góp của 4 thành viên.
- [x] 2. Deployed Backend API URL (`https://ssi02-group05.eastasia.cloudapp.azure.com/swagger/index.html`, `/api/*`, `/health` `200 OK` — TV2 Phases 8–9 `DONE`).
- [x] 3. Deployed Web Frontend URL (`https://ssi02-group05.eastasia.cloudapp.azure.com`, HTTPS Caddy + `.NET 10` MVC — TV3 Phase 7 `DONE`).
- [x] 4. Demonstration accounts cho 4 roles (`admin`, `librarian`, `manager`, `reader` trong `DbSeeder.cs` & `README.md`).
- [x] 5. Database migrations (`FirstMigration`, `AddLoanStatusHistory`) và seed data (`7.312` books, `24` copies, `11` loans, `20` status history, `5` penalties, `7` reservations) đủ cho mọi báo cáo.
- [x] 6. Swagger / OpenAPI documentation (`/swagger`).
- [x] 7. File XSD (`schemas/library-catalog.xsd`) + 1 XML hợp lệ + 2 XML không hợp lệ (`samples/xml/`).
- [x] 8. API test collection (`tests/api-collection/`) và bằng chứng kiểm thử (`45/45` xUnit, `37/37` Azure API/TLS, `11/11` SQL reconciliation, `29/29` Azure Playwright E2E tại `tests/evidence/deployed-e2e-report.md`).
- [x] 9. Use case, Architecture và ERD diagrams (`docs/architecture.md` & Final Report).
- [x] 10. Báo cáo cuối kỳ (`docs/report/SSI02-Group05-Final-Report.docx`).
- [x] 11. Thư mục `AI-Usage/` đầy đủ (9+ cases modified/rejected + boundary-rule revision tại `tests/evidence/boundary-rule-revision.md`).
- [x] 12. Bảng đóng góp (`Contribution table` trong `AI-Usage/06-contribution-map.md` & Final Report).
- [ ] 13. Video demo (7–10 phút) *(Chưa có file MP4/link; kịch bản chi tiết sẵn sàng quay trên bản Azure tại `docs/report/demo-script.md`)*.
- [x] 14. Presentation slides bảo vệ (`docs/report/SSI02-Group05-Presentation.pptx`).

---

## 6. Tổng hợp trạng thái hiện tại của 4 thành viên

| Thành viên | Trạng thái tổng thể | Phase đang mở / Tiếp theo | Blockers hiện tại |
|---|---|---|---|
| **TV1** | `DONE` (P1–P7) | Hoàn tất 18 Entities (`LoanStatusHistory`), 2 EF Core Migrations, 4-role RBAC + Admin `/users/{id}/role` & `/status`, đồng bộ 6 contract gaps FE–BE, hardening concurrency (`UPDLOCK/HOLDLOCK` + atomic `ExecuteUpdateAsync`), CSV `7.300` + demo seed (`45/45` xUnit, `27/27` Live API) | Không có |
| **TV2** | `DONE` (P1–P9) | Hoàn tất **Phases 1–9**: CI xanh, Docker Compose 3 services non-root, XML/XSD rollback & UTF-8 round-trip, 7 KPIs + `11/11` SQL reconciliation, deploy Azure VM + Caddy HTTPS (`https://ssi02-group05.eastasia.cloudapp.azure.com`), workflow `.github/workflows/cd-azure.yml` & xác minh `37/37` Live Azure API/TLS | Không có |
| **TV3** | `DONE` (P1–P7) | Hoàn tất **Phases 1–7**: `.NET 10` (`net10.0`) MVC, Production config (`appsettings.Production.json`, `ForwardedHeaders`), 6 contract gaps + `UsersController` + `401` session clear; deploy public Azure `https://ssi02-group05.eastasia.cloudapp.azure.com` và pass `29/29` Playwright Desktop (`1440x900`) & Mobile (`390x844`, `0px` overflow) | Không có |
| **TV4** | `IN PROGRESS` (P1, P3, P5, P6 `DONE`; P2, P4 chờ sửa bug; P7 chờ Demo Video) | Test Plan v1.3 (183 case, hợp nhất với bản PR #8), `.http`/Postman, runner Python + evidence thật; **regression độc lập trên `main` `32412fc`:** P2 97/3, P3 30/6, P4 14/1/1, P5 local 13/0/1, xUnit nhóm 45/45 — 11/19 bug đã đóng; Boundary rule revision có bằng chứng trước/sau (`TC-BND-018`); Live Azure E2E (`deployed-e2e-report.md`), Final Report DOCX, Slides, `demo-script.md` | **Bug còn mở** (`tests/evidence/bug-report-by-owner.md`): TV1 BUG-05 (gia hạn khi có reservation `READY`), BUG-09, BUG-10; TV2 BUG-11, BUG-15; TV1+TV2 BUG-12, BUG-13; nhóm chốt BUG-14, OQ-07. **P7 Demo Video** chưa ghi hình (`13/14` deliverables) |

---

## 7. Quy trình Git & Cộng tác nhóm (Đáp ứng Mục IV đề bài)

- **Shared Repository & Issues:** Mỗi thành viên tạo GitHub Issue hoặc tham chiếu mã task (`TVx-Py-Tz`) trước khi code.
- **Branching & Peer Review:** Tạo nhánh riêng theo tính năng (ví dụ `feat/tv1-entities`, `feat/tv2-xml-xsd`, `feat/tv3-dashboard`, `docs/tv4-test-plan`) và mở **Pull Request** có thành viên khác review trước khi merge vào `main`/`develop`.
- **Commit History rõ ràng:** Mọi thành viên đều phải có commit thật thể hiện đóng góp cá nhân; không gộp toàn bộ code vào một tài khoản.

---

## 8. Checklist Chống Rớt & Chuẩn bị Bảo vệ (Đáp ứng Mục IX đề bài)

**5 điều kiện bắt buộc để bài nộp không bị coi là Incomplete:**
- [x] Frontend đã deploy gọi trực tiếp **Deployed Backend URL** (trên Azure `https://ssi02-group05.eastasia.cloudapp.azure.com`, xác minh `29/29` Playwright E2E).
- [x] Cả 2 tầng (Backend + Database và Web Frontend) đều được deploy và truy cập được qua HTTPS (`https://ssi02-group05.eastasia.cloudapp.azure.com`, `/swagger/index.html`, `/health`).
- [x] XML import/export có **validate bằng XSD** trước khi ghi DB và chặn partial update (`400`/`409` rollback + UTF-8 round-trip verified).
- [x] Báo cáo & Dashboard có **aggregation thật** (đủ 7 chỉ số SSI-02 + 4 KPIs + grouped table + 2 charts + filters + 6 drill-downs + CSV/JSON/XML export, `11/11` SQL-vs-API MATCH).
- [x] Đầy đủ thư mục **`AI-Usage/`** (9+ trường hợp AI suggestion bị sửa/từ chối và boundary-rule revision tại `tests/evidence/boundary-rule-revision.md`).

**5 kỹ năng vấn đáp mọi thành viên phải tự thực hiện được khi bảo vệ:**
1. Giải thích bất kỳ quan hệ/khóa ngoại nào trong ERD 13+ entities.
2. Trace một thao tác từ giao diện Frontend -> HTTP request -> Controller -> Service -> SQL Server.
3. Chạy và giải thích cách validate XML hợp lệ / không hợp lệ với `library-catalog.xsd`.
4. Tự tính lại bằng tay một con số trên Dashboard/Report từ dữ liệu gốc.
5. Giải trình một quyết định thiết kế hoặc chỉnh sửa code có sự hỗ trợ của AI.
