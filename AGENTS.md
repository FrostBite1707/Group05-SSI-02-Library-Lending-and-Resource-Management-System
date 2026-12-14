# AGENTS.md — Quy tắc làm việc cho AI Coding Agents

Tài liệu này quy định các nguyên tắc bắt buộc khi bất kỳ AI coding agent nào hỗ trợ thành viên trong repository **Group 05 — SSI-02 Library Lending and Resource Management System**.

## 1. Đọc ngữ cảnh trước khi hành động
- Luôn đọc [README.md](README.md), các tài liệu liên quan trong [docs/](docs/), [plans/MASTER-ROADMAP.md](plans/MASTER-ROADMAP.md) và file Plan của đúng thành viên phụ trách (`plans/TV1-BACKEND.md`, `plans/TV2-INTEGRATION-DEVOPS.md`, `plans/TV3-FRONTEND.md`, hoặc `plans/TV4-QA-DOCUMENTATION.md`).
- Kiểm tra mã nguồn thực tế, cấu trúc thư mục hiện tại và trạng thái checklist trong Plan trước khi viết code hoặc sửa file.

## 2. Phạm vi thực thi & Sở hữu công việc
- **Chỉ thực hiện đúng Phase được giao.** Không tự ý chuyển sang Phase khác hoặc làm trước nội dung chưa được yêu cầu.
- **Không làm thay phần việc của thành viên khác** (ví dụ: không tạo Entity/DbContext thay TV1, không sửa Frontend thay TV3, không viết code giả/placeholder để làm xanh build hoặc CI).
- Tuân thủ kiến trúc đơn giản (no overengineering): không tự ý thêm Microservices, Redis, Kafka, CQRS hay abstraction dư thừa ngoài `docs/architecture.md`.

## 3. Kiểm thử & Cập nhật nhật ký
- Chạy đầy đủ kiểm thử liên quan (build, unit/integration test, Docker/XML validation hoặc kiểm tra cú pháp thực tế) và chỉ báo cáo kết quả đã quan sát trực tiếp từ output thật.
- Sau khi hoàn thành công việc trong Phase, cập nhật trạng thái checklist trong file Plan tương ứng, bổ sung mục vào [CHANGELOG.md](CHANGELOG.md) và ghi nhận nhật ký AI vào `AI-Usage/` nếu có sử dụng AI.
- Ghi rõ các **blockers** (nếu bị phụ thuộc bởi thành viên/phase khác) và **next task** tiếp theo.

## 4. Giới hạn thao tác Git & Deployment
- **Tuyệt đối không tự động `git commit`, `git push`, `git merge` hoặc deploy lên môi trường production** khi chưa có yêu cầu trực tiếp từ thành viên phụ trách.
- **Tuyệt đối không ghi secrets, mật khẩu thật, connection string thật hoặc API keys** vào mã nguồn, tài liệu hay `AI-Usage/`.
