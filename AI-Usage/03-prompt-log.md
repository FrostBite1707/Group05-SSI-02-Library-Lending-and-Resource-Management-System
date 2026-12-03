# 03 — Prompt Log

Lưu trữ tóm tắt mục đích và ràng buộc của các prompt đã dùng với AI. **Không ghi mật khẩu, token, API key hoặc dữ liệu nhạy cảm.**

---

## `AI-001`
- **Ngày & Thành viên:** `2026-12-03` — `TV2`
- **Phase:** `TV2 Phase 1, 2, 3` (Repo & Dev Environment, Docker & SQL Server, CI/CD Foundation)
- **Tóm tắt Prompt:** Yêu cầu thiết kế bộ tài liệu kỹ thuật `docs/`, kế hoạch 4 thành viên `plans/`, file quản lý repo (`README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`), khung `AI-Usage/`, cấu hình Docker Compose cho SQL Server 2022 (`2022-CU16-ubuntu-22.04`) và GitHub Actions CI/CD phù hợp cho nhóm 4 sinh viên, đơn giản không overengineering và không tạo code BE/FE giả.
- **Ràng buộc quan trọng:** Tuân thủ đầy đủ nghiệp vụ SSI-02 (4 roles, XML/XSD transaction-safe, 7 chỉ số báo cáo, deploy 2 tầng), không commit `.env` hay secrets.
- **Tham chiếu kết quả:** `01-ai-tool-register.md#AI-001`, `04-output-evaluation.md#AI-001`

---

## Template cho các lượt tiếp theo

```markdown
## `AI-XXX`
- **Ngày & Thành viên:** `YYYY-MM-DD` — `TVx`
- **Phase:** ...
- **Tóm tắt Prompt:** ...
- **Ràng buộc quan trọng:** ...
- **Tham chiếu kết quả:** ...
```
