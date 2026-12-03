# Master Roadmap — Group 05 SSI-02: Library Lending and Resource Management System

> **Mục tiêu:** Điều phối tiến độ toàn dự án cho 4 thành viên, làm rõ dependencies, các luồng công việc song song và trạng thái hoàn thành tổng thể.

---

## 1. Phân công tổng quan (Single Primary Owner)

| Thành viên | Vai trò | Plan phụ trách | Phạm vi chính |
|---|---|---|---|
| **TV1** | Backend & Database Lead | [TV1-BACKEND.md](file:///home/vxh/.gemini/antigravity/scratch/Group05-SSI-02-Library-Lending-and-Resource-Management-System/plans/TV1-BACKEND.md) | ASP.NET Core Web API, ERD/Entities/`DbContext`, Migrations, Auth/RBAC, CRUD, Lending/Return/Renewal/Reservation, Penalty/Payment, Status History, Seed Data |
| **TV2** | Integration, Data & DevOps | [TV2-INTEGRATION-DEVOPS.md](file:///home/vxh/.gemini/antigravity/scratch/Group05-SSI-02-Library-Lending-and-Resource-Management-System/plans/TV2-INTEGRATION-DEVOPS.md) | Repo setup, Docker SQL Server, CI/CD, XML/XSD schema & samples, XML Import/Export APIs, Aggregation & Reporting APIs, Report Export, Deploy Backend+DB |
| **TV3** | Frontend Lead | [TV3-FRONTEND.md](file:///home/vxh/.gemini/antigravity/scratch/Group05-SSI-02-Library-Lending-and-Resource-Management-System/plans/TV3-FRONTEND.md) | Web Frontend setup, Auth UI, Role-based UI, Catalogue/Reader/Lending/Penalty screens, XML Import/Export UI, Dashboard (KPIs, Charts, Filters, Drill-down, Export), Deploy Frontend |
| **TV4** | QA, AI Docs & Report Lead | [TV4-QA-DOCUMENTATION.md](file:///home/vxh/.gemini/antigravity/scratch/Group05-SSI-02-Library-Lending-and-Resource-Management-System/plans/TV4-QA-DOCUMENTATION.md) | Test Plan, API/Boundary/Business Rule/XML/Report/E2E Testing, quản lý `AI-Usage/`, Final Report (20–30 trang), Slides, Demo Video (7–10 phút), Contribution table |

---

## 2. Biểu đồ Dependencies giữa các thành viên

```mermaid
flowchart LR
    TV2_P123["TV2 P1-P3: Repo, Docker SQL Server, Infra CI"] --> TV1_P12["TV1 P1-P2: Web API, Entities, DbContext, Migrations"]
    TV2_P123 --> TV3_P1["TV3 P1: Frontend Setup & Routing"]
    TV2_P123 --> TV4_P1["TV4 P1: Test Plan & AI-Usage Setup"]

    TV1_P12 --> TV1_P34["TV1 P3-P4: Auth, Catalogue & Reader CRUD"]
    TV1_P12 --> TV2_P4["TV2 P4: XML Data Contract & XSD"]
    TV2_P4 --> TV2_P56["TV2 P5-P6: XML Import/Export & Reporting APIs"]
    TV1_P34 --> TV2_P56

    TV1_P34 --> TV3_P23["TV3 P2-P3: Auth UI & Catalogue/Reader UI"]
    TV1_P56["TV1 P5-P6: Lending, Return, Renewal, Reservation, Penalty"] --> TV3_P4["TV3 P4: Lending & Penalty UI"]
    TV2_P56 --> TV3_P56["TV3 P5-P6: XML UI & Dashboard/Reports UI"]

    TV1_P7["TV1 P7: Validation & Seed Data"] --> TV4_P234["TV4 P2-P4: API, Boundary, XML & Report QA"]
    TV2_P56 --> TV4_P234
    TV2_P8["TV2 P8: Deploy Backend & DB"] --> TV3_P7["TV3 P7: FE Integration & Deploy FE"]
    TV3_P7 --> TV4_P5["TV4 P5: E2E & Deployment Testing"]
    TV4_P5 --> TV4_P67["TV4 P6-P7: Final Report, Slides & Demo Video"]
```

---

## 3. Các công việc có thể làm song song

- **Giai đoạn khởi động (Tuần 1):**
  - **TV2** dựng Repo, `docs/`, `plans/`, Docker SQL Server, Infra CI.
  - **TV1** chốt ERD, các tham số nghiệp vụ và khởi tạo solution ASP.NET Core Web API.
  - **TV3** khởi tạo Frontend SPA (React + Vite + TypeScript) và layout khung theo `docs/api-contract.md`.
  - **TV4** thiết kế bộ test cases từ `docs/requirements.md` và thiết lập quy trình ghi chép `AI-Usage/`.
- **Giai đoạn phát triển lõi (Tuần 2–3):**
  - Sau khi TV1 xong `Models/` và `LibraryDbContext`, **TV1** làm tiếp Lending/Reservation/Penalty (P5–P6) song song với **TV2** làm XML/XSD và Reporting APIs (P4–P6), đồng thời **TV3** làm màn hình Auth & Catalogue (P2–P3) dựa trên Swagger/mock contract.
- **Giai đoạn hoàn thiện & kiểm thử (Tuần 4):**
  - **TV2** & **TV3** deploy Backend + Frontend; **TV4** chạy test E2E, thu thập bằng chứng và hoàn thiện Báo cáo + Slides + Video.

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
- [ ] 7. File XSD + 1 XML hợp lệ + 2 XML không hợp lệ.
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
| **TV2** | `IN PROGRESS` | Phase 1 `DONE`; Phase 2–3 `IN PROGRESS` (SQL Server, Full-Stack Compose/Nginx prep, Infra CI `DONE`; sẵn sàng qua Phase 4 XML/XSD) | Kích hoạt `backend`/`frontend` Docker Compose, `backend-ci`/`frontend-ci` & Phase 5–6 `BLOCKED` chờ TV1 (`src/Backend/`) và TV3 (`src/Frontend/`) |
| **TV3** | `TODO` | Phase 1: Frontend Setup | Chờ TV3 xác nhận framework & TV1 hoàn thành API Auth/CRUD |
| **TV4** | `TODO` | Phase 1: Test Planning & AI-Usage Setup | Có thể bắt đầu Phase 1 ngay dựa trên `docs/` |
