# 03 — Complete Prompt Log

Lưu trữ **complete prompt log** (nguyên văn các prompt đã sử dụng với AI theo Mục III tài liệu môn học). **Tuyệt đối không ghi mật khẩu thật, token, API key hoặc dữ liệu nhạy cảm (thay bằng `<REDACTED>` nếu có).**

---

## `AI-001`
- **Ngày & Thành viên:** `2026-12-03` — `TV2`
- **Phase:** `TV2 Phase 1, 2, 3` (Repo & Dev Environment, Docker & SQL Server, CI/CD Foundation)
- **Complete Prompt:**
  > Đóng vai TV2 – Integration, Data & DevOps cho bài tập lớn nhóm 4 sinh viên môn Software Systems Integration (đề tài SSI-02: Library Lending and Resource Management System). Dựa trên tài liệu `Software Systems Integration Final Test Requirements.docx`, hãy: (1) Thiết kế bộ tài liệu kỹ thuật trong `docs/` (`requirements.md`, `architecture.md`, `api-contract.md`, `integration.md`, `deployment.md`); (2) Tạo `plans/MASTER-ROADMAP.md` và 4 file Plan chi tiết cho TV1–TV4 (mỗi Phase đủ 10 mục chuẩn); (3) Khởi tạo cấu trúc repo (`README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`, `AI-Usage/`); (4) Triển khai Docker Compose chạy SQL Server 2022 có persistent volume, health check, không hardcode mật khẩu và kiểm thử thực tế; (5) Thiết lập GitHub Actions CI cho hạ tầng và chuẩn bị CD template. Giữ kiến trúc đơn giản (ASP.NET Core Web API + EF Core + SQL Server + Web SPA, không Microservices/Redis/Kafka/CQRS), không tạo code BE/FE giả, không tự ý commit/push.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-001`, `04-output-evaluation.md#AI-001`, `05-human-verification.md#AI-001`

---

## Template cho các lượt tiếp theo (`AI-XXX`)

```markdown
## `AI-XXX`
- **Ngày & Thành viên:** `YYYY-MM-DD` — `TVx`
- **Phase:** `TVx Phase y`
- **Complete Prompt:**
  > <Dán nguyên văn prompt đã gửi cho AI — đã che secrets nếu có>
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-XXX`, `04-output-evaluation.md#AI-XXX`
```
