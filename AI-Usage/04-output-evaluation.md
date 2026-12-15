# 04 — Output Evaluation

Ghi nhận quá trình thành viên đánh giá phản biện kết quả do AI tạo ra: AI làm tốt điểm nào, sai hoặc chưa phù hợp ở điểm nào, và con người đã chỉnh sửa/từ chối ra sao.

---

## `AI-001` — Đánh giá hạ tầng Repo, Docs, Plans, Docker & CI/CD (`2026-12-03`, `TV2`)

- **Điểm đạt yêu cầu:**
  - Bao quát đầy đủ phạm vi đề tài SSI-02: 4 roles (`Administrator`, `Librarian`, `Reader`, `LibraryManager`), nghiệp vụ mượn/trả/gia hạn/đặt trước/phạt, XML/XSD và 7 chỉ số tổng hợp báo cáo.
  - Phân tách trách nhiệm Single Primary Owner rõ ràng giữa TV1, TV2, TV3, TV4 để tránh trùng lặp công việc.
- **Điểm cần chỉnh sửa / loại bỏ (Human Review):**
  1. **Tránh overengineering:** Không chia nhỏ Backend thành nhiều tầng Clean Architecture phức tạp hay thêm Redis/Kafka/Kubernetes; giữ đúng mô hình 1 project ASP.NET Core Web API (`LibraryManagement.Api`) + 1 test project + 1 SPA Frontend.
  2. **Không tạo project BE/FE giả:** TV2 chưa được tự ý tạo sẵn `LibraryManagement.Api` hay React app giả để làm CI xanh ảo; phần `backend-build-test` trong `ci.yml` giữ dạng template có chú thích chờ TV1 ở Phase 1–2.
  3. **Chính xác công cụ SQL Server 2022 CU16:** Kiểm tra và cố định đường dẫn `sqlcmd` là `/opt/mssql-tools18/bin/sqlcmd` (thay vì `/opt/mssql-tools/bin/sqlcmd` của các phiên bản cũ dễ gây lỗi healthcheck) kèm cờ `-C` tin cậy chứng chỉ local.
- **Kết luận đánh giá:** `Modified` — Đã điều chỉnh trước khi hoàn tất các file cấu hình và tài liệu.

---

## `AI-002` — Đánh giá chuyển đổi stack Frontend & Khung Tuần 1 (`2026-12-11`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Kiến trúc Frontend gọn nhẹ bằng ASP.NET Core MVC (.NET 8), bám sát `docs/api-contract.md` (`camelCase` error envelope, 4 roles chuẩn, xử lý `401` tập trung qua `AuthHeaderHandler` + `UnauthorizedExceptionFilter`).
  - Quy trình commit tách bạch theo từng bước (`e2a978e`..`dd41ef9`) trên nhánh tính năng `feat/tv3-mvc-setup`.
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:**
  1. **Stack đề xuất ban đầu chưa phù hợp:** AI mặc định khởi tạo React + TypeScript + Vite (Node.js), phát sinh thêm runtime Node/npm ngoài hệ sinh thái `.NET` của Backend.
  2. **Ranh giới sở hữu hạ tầng:** Khi chuyển Frontend sang `.NET`, các cấu hình CI/Docker cũ của TV2 (`frontend-ci` dùng `npm`, `frontend.Dockerfile.template` dùng `node:20-alpine`) được giữ nguyên để TV2 chủ động đồng bộ ở bước tích hợp theo `AGENTS.md`.
- **Hành động chỉnh sửa hoặc từ chối:** TV3 dừng tiến trình khởi tạo Vite, yêu cầu chuyển toàn bộ kế hoạch sang ASP.NET Core MVC và chỉ cập nhật phạm vi Frontend (`plans/TV3-FRONTEND.md`, `src/Frontend/`, `docs/`).
- **Kết luận đánh giá:** `Modified` — Đã chuyển đổi sang ASP.NET Core MVC và build kiểm chứng thành công.

---

## `AI-003` — Đánh giá triển khai Phase 3–6 & Chuẩn bị Deploy Phase 7 (`2026-12-14`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Giao diện sử dụng dữ liệu thật qua `IApiClient`, hỗ trợ đầy đủ `camelCase` error envelope, `401` redirect và responsive Bootstrap tới `390px`.
  - `DashboardModels` hỗ trợ cả `availabilityRatePercent`/`averageLoanDurationDays` theo `docs/api-contract.md` và `availabilityRate`/`avgLoanDurationDays`; `DashboardController` chặn `fromDate > toDate` và từ chối `dimension=all`.
  - `appsettings.Production.json` để trống `ApiSettings:BaseUrl` để ép cấu hình qua biến môi trường `ApiSettings__BaseUrl`, kết hợp `ForwardedHeadersOptions` khi chạy sau reverse proxy.
- **Điểm cần lưu ý / tiếp tục xác minh:**
  - Toàn bộ luồng runtime (upload 3 mẫu XML, số liệu thật trên Dashboard, drill-down và deploy URL) ở trạng thái `Pending` cho tới khi TV1/TV2 hoàn thiện Backend và Deployed URL.
- **Kết luận đánh giá:** `Accepted` — Code biên dịch & publish sạch, sẵn sàng tích hợp khi Backend hoàn tất.

---

## `AI-004` — Đánh giá Kịch bản Kiểm thử Thủ công Runtime (`2026-12-15`, `TV3`)

- **Điểm đạt yêu cầu:**
  - Trình tự kiểm thử hợp lý (xác thực `401` và phân quyền 4 roles trước khi đi vào CRUD, XML và Dashboard).
  - Bám sát các route thực tế của `LibraryManagement.Web` (`/Account/Login`, `/Account/AccessDenied`, `/XmlCatalog`, `/Dashboard`, `/Books?availableOnly=true`) và lệnh chạy trên shell `fish`.
- **Điểm cần lưu ý / tiếp tục xác minh:**
  - Toàn bộ các mục trong checklist chỉ mới ở trạng thái chuẩn bị (`Pending`), kết quả Pass/Fail thực tế sẽ được ghi nhận vào `05-human-verification.md` sau khi chạy cùng Backend API.
- **Kết luận đánh giá:** `Accepted` — Đủ điều kiện dùng cho kiểm thử thủ công Phase 1–6.

---

## Template đánh giá cho các lượt tiếp theo

```markdown
## `AI-XXX` — <Tiêu đề> (`YYYY-MM-DD`, `TVx`)

- **Điểm đạt yêu cầu:** ...
- **Điểm sai / thiếu / dư thừa phát hiện bởi con người:** ...
- **Hành động chỉnh sửa hoặc từ chối:** ...
- **Kết luận đánh giá:** `Accepted` | `Modified` | `Rejected`
```
