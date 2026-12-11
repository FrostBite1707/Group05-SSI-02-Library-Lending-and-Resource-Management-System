# 01 — AI Tool Register (Section VII)

Bảng đăng ký tập trung mọi lượt sử dụng AI trong dự án. Giữ nguyên đúng 5 cột theo mẫu Section VII của giảng viên.

| ID and date | Member and AI tool | Phase and purpose | Prompt reference and decision | Verification and commit |
|---|---|---|---|---|
| `AI-001` (`2026-12-03`) | `TV2` — Antigravity Coding Agent | `TV2 Phase 1–3`: Khởi tạo cấu trúc repo, bộ `docs/`, bộ `plans/`, `AI-Usage/`, cấu hình Docker Compose SQL Server 2022 và nền tảng GitHub Actions CI/CD | Xem `03-prompt-log.md#AI-001` — **Decision:** `Modified` (loại bỏ overengineering, không tạo project BE/FE giả, sửa đường dẫn `sqlcmd` sang `/opt/mssql-tools18/bin/sqlcmd`) | **Verification:** `Passed (Phase G & GitHub Actions #47155567411)` — Xem `05-human-verification.md#AI-001` / **Commits:** `b6fa418`..`004f7a6` |
| `AI-002` (`2026-12-11`) | `TV3` — Antigravity Coding Agent | `TV3 Phase 1–2`: Chuyển kiến trúc Frontend sang ASP.NET Core MVC (.NET 8) và triển khai khung Setup, `ApiClient`, `401` filter, `_Layout.cshtml` responsive `390px`, `AuthService`, `AccountController` và `RequireRoleAttribute` | Xem `03-prompt-log.md#AI-002` — **Decision:** `Modified` (từ chối stack React/Vite/Node.js đề xuất ban đầu, chuyển sang ASP.NET Core MVC) | **Verification:** `Passed (Build)` / `Pending (Runtime E2E)` — Xem `05-human-verification.md#AI-002` / **Commits:** `e2a978e`..`dd41ef9` |
