# 07 — Reflection & Mandatory Trackers

Tài liệu tổng hợp đánh giá phản biện về hiệu quả, rủi ro khi dùng AI và theo dõi hai yêu cầu chấm điểm bắt buộc của đề tài **SSI-02**.

---

## 1. Tracker: Tối thiểu 3 trường hợp AI suggestion bị Modified hoặc Rejected

> **Yêu cầu bắt buộc:** Final Report phải phân tích chi tiết **>= 3 trường hợp** nhóm đã chỉnh sửa (`Modified`) hoặc từ chối (`Rejected`) đề xuất của AI kèm lý do kỹ thuật/nghiệp vụ xác thực.

| # | Mã lượt (`AI-ID`) | Thành viên | Mảng SSI-02 | Trạng thái | Tóm tắt đề xuất ban đầu & Lý do chỉnh sửa/từ chối |
|---|---|---|---|---|---|
| 1 | `AI-001` | `TV2` | Deployment / DevOps | `Modified` | Loại bỏ đề xuất kiến trúc phức tạp dư thừa (multi-layer abstraction, dịch vụ phụ trợ không cần thiết) và giữ `backend-build-test` ở dạng template chờ TV1 thay vì tạo project BE/FE giả; đồng thời chuẩn hóa `sqlcmd` sang `/opt/mssql-tools18/bin/sqlcmd` cho SQL Server 2022 CU16. |
| 2 | `Pending` | `TV1` / `TV2` | *(Catalogue / Overdue / XML / Reports)* | `Pending` | *(Sẽ cập nhật khi phát sinh trong Phase triển khai Backend/XML/Reporting).* |
| 3 | `Pending` | `TV3` / `TV4` | *(Search / Frontend / Tests)* | `Pending` | *(Sẽ cập nhật khi phát sinh trong Phase triển khai Frontend/QA).* |

---

## 2. Tracker: 1 Business Rule được chỉnh sửa sau Boundary Testing

> **Yêu cầu bắt buộc:** Ghi nhận ít nhất **1 business rule được rà soát và điều chỉnh** dựa trên kết quả kiểm thử giá trị biên (**Boundary Testing**) do TV4 phối hợp TV1/TV2 thực hiện.

- **Trạng thái hiện tại:** `Pending` (sẽ thực hiện ở `TV4 Phase 3` sau khi TV1 hoàn thành nghiệp vụ lõi ở `TV1 Phase 5–7`).
- **Rule ban đầu:** *(Ghi rõ quy tắc trước khi test biên, ví dụ: điều kiện ngày `DueDate`, ngưỡng `MaxBorrowLimit`, hoặc quy tắc gia hạn/phạt).*
- **Kịch bản Boundary Testing phát hiện vấn đề:** *(Ghi rõ input biên, hành vi sai/chưa chặt chẽ quan sát được).*
- **Rule sau khi chỉnh sửa:** *(Ghi rõ điều chỉnh trong code/spec và kết quả re-test đạt).*

---

## 3. Nhận xét & Bài học kinh nghiệm (Tổng kết cuối kỳ)

- **Giai đoạn khởi tạo (`2026-12-03`):** AI giúp tăng tốc việc chuẩn hóa tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`) và khung kiểm soát chất lượng (`AI-Usage/`), nhưng con người bắt buộc phải kiểm soát phạm vi để tránh overengineering, tránh tạo mã giả và đảm bảo mọi thông số môi trường (như image SQL Server và path `sqlcmd`) khớp thực tế.
- **Giai đoạn khởi tạo Frontend (`2026-12-11`):** Khi AI đề xuất stack React/Vite theo thói quen phổ biến, TV3 chủ động đánh giá sự tương thích của nhóm, từ chối phụ thuộc Node.js và điều chỉnh sang ASP.NET Core MVC (.NET 8) cùng quy trình commit từng bước có kiểm chứng `dotnet build --configuration Release` sạch lỗi.
- *(Các thành viên tiếp tục bổ sung nhận xét qua từng milestone M2–M5 trước khi tổng hợp vào Final Report).*
