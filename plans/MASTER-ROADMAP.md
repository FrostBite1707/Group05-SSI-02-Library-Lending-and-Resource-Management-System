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
| **M2 — Core Backend & DB** | Entities, Migrations, Auth, CRUD, Lending, Penalty & Seed Data | Swagger đầy đủ, pass API & rule cơ bản | Tuần 2 |
| **M3 — Integration & FE** | XML/XSD Import/Export, Aggregation APIs, toàn bộ UI & Dashboard | FE gọi được BE local, XML rollback hoạt động | Tuần 3 |
| **M4 — Deployment & QA** | Deploy 2 tiers (BE+DB & FE), E2E Verification, Boundary test | FE gọi được Deployed BE, TV4 xác nhận báo cáo | Tuần 4 |
| **M5 — Submission** | Final Report (20–30 trang), AI-Usage, Slides, Video 7–10 phút | Đủ 14 deliverables trong checklist | Trước hạn nộp |

---

## 5. Checklist toàn bộ Deliverables bắt buộc (14 mục theo tài liệu giảng viên)

- [ ] 1. Repository URL và commit history có đóng góp của 4 thành viên.
- [ ] 2. Deployed Backend API URL.
- [ ] 3. Deployed Web Frontend URL.
- [ ] 4. Demonstration accounts cho 4 roles (`Administrator`, `Librarian`, `Reader`, `LibraryManager`).
- [ ] 5. Database migrations và seed data đủ cho mọi báo cáo.
- [ ] 6. Swagger / OpenAPI documentation.
- [x] 7. File XSD + 1 XML hợp lệ + 2 XML không hợp lệ.
- [ ] 8. API test collection và bằng chứng kiểm thử.
- [ ] 9. Use case, Architecture và ERD diagrams.
- [ ] 10. Báo cáo cuối kỳ (20–30 trang).
- [ ] 11. Thư mục `AI-Usage` đầy đủ (>= 3 cases modified/rejected trong báo cáo + 1 rule chỉnh sửa sau boundary testing).
- [ ] 12. Bảng đóng góp (`Contribution table`) có xác nhận của cả 4 thành viên.
- [ ] 13. Video demo (7–10 phút).
- [ ] 14. Presentation slides bảo vệ.

---

## 6. Tổng hợp trạng thái hiện tại của 4 thành viên

| Thành viên | Trạng thái tổng thể | Phase đang mở / Tiếp theo | Blockers hiện tại |
|---|---|---|---|
| **TV1** | `TODO` | Phase 1: Backend Setup & Architecture | Chờ chốt phiên bản .NET 8 LTS & tham số nghiệp vụ |
| **TV2** | `IN PROGRESS` | Đã xong Foundation (Phase 1, SQL Server & Compose prep, Infra CI) và **Phase 4 (XML/XSD + 3 mẫu XML)**; đã đồng bộ Compose/CI sang ASP.NET Core MVC; tiếp theo chờ **Phase 5–6** | Kích hoạt full-stack `docker/backend.Dockerfile`, `docker/frontend.Dockerfile`, `backend-ci`/`frontend-ci` & Phase 5–6 chờ TV1 (`src/Backend/`) và TV3 (`src/Frontend/`) |
| **TV3** | `TODO` | Phase 1: Frontend Setup (ASP.NET Core MVC) | Đã chốt **ASP.NET Core MVC / Razor Pages (.NET 8 LTS)**; chờ TV1 hoàn thành API Auth/CRUD để tích hợp |
| **TV4** | `TODO` | Phase 1: Test Planning & AI-Usage Setup | Có thể bắt đầu Phase 1 ngay dựa trên `docs/` |

---

## 7. Quy trình Git & Cộng tác nhóm (Đáp ứng Mục IV đề bài)

- **Shared Repository & Issues:** Mỗi thành viên tạo GitHub Issue hoặc tham chiếu mã task (`TVx-Py-Tz`) trước khi code.
- **Branching & Peer Review:** Tạo nhánh riêng theo tính năng (ví dụ `feat/tv1-entities`, `feat/tv2-xml-xsd`, `feat/tv3-dashboard`, `docs/tv4-test-plan`) và mở **Pull Request** có thành viên khác review trước khi merge vào `main`/`develop`.
- **Commit History rõ ràng:** Mọi thành viên đều phải có commit thật thể hiện đóng góp cá nhân; không gộp toàn bộ code vào một tài khoản.

---

## 8. Checklist Chống Rớt & Chuẩn bị Bảo vệ (Đáp ứng Mục IX đề bài)

**5 điều kiện bắt buộc để bài nộp không bị coi là Incomplete:**
- [ ] Frontend đã deploy gọi trực tiếp **Deployed Backend URL** (không chỉ demo localhost).
- [ ] Cả 2 tầng (Backend + Database và Web Frontend) đều được deploy và truy cập được.
- [ ] XML import/export có **validate bằng XSD** trước khi ghi DB và chặn partial update.
- [ ] Báo cáo & Dashboard có **aggregation thật** (đủ 7 chỉ số SSI-02 + 3 KPIs + grouped table + 2 charts + filters + drill-down + export).
- [ ] Đầy đủ thư mục **`AI-Usage/`** (có >= 3 trường hợp AI suggestion bị sửa/từ chối trong báo cáo và 1 rule sửa sau boundary testing).

**5 kỹ năng vấn đáp mọi thành viên phải tự thực hiện được khi bảo vệ:**
1. Giải thích bất kỳ quan hệ/khóa ngoại nào trong ERD 13+ entities.
2. Trace một thao tác từ giao diện Frontend -> HTTP request -> Controller -> Service -> SQL Server.
3. Chạy và giải thích cách validate XML hợp lệ / không hợp lệ với `library-catalog.xsd`.
4. Tự tính lại bằng tay một con số trên Dashboard/Report từ dữ liệu gốc.
5. Giải trình một quyết định thiết kế hoặc chỉnh sửa code có sự hỗ trợ của AI.
