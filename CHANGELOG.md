# Changelog

Mọi thay đổi quan trọng của dự án được ghi nhận theo ngày, thành viên thực hiện, Plan & Phase tương ứng và trạng thái kiểm thử thực tế. Chưa phát hành release version ở giai đoạn khởi tạo.

---

## [2026-12-04]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phase 2 (`IN PROGRESS`: SQL Server & Full-Stack Compose/Nginx Prep `DONE`, kích hoạt BE/FE `BLOCKED` chờ TV1 & TV3), Phase 3 (`IN PROGRESS`)
- **Changes:**
  - Bổ sung `docker/frontend.Dockerfile.template`, `docker/nginx.conf` (phục vụ React/Vite SPA và reverse proxy `/api/` -> `http://backend:8080`), và kích hoạt cài `curl` trong `docker/backend.Dockerfile.template` cho healthcheck.
  - Cập nhật `docker-compose.yml` cấu hình đầy đủ cả 3 services (`sqlserver`, `backend`, `frontend` dùng `profiles` chưa kích hoạt mặc định) và cập nhật `.env.example` (`DOCKER_VITE_API_BASE_URL=/api`).
  - Tạo script 1 lệnh `./scripts/up.sh` tự động tạo `.env` (nếu thiếu), bật SQL Server và tự động build/chạy Backend + Frontend ngay khi có source code & Dockerfile.
  - Cập nhật `README.md`, `docs/deployment.md`, `plans/TV2-INTEGRATION-DEVOPS.md` (bổ sung `TV2-P2-T7`..`T10`, dependencies với TV1 & TV3, checklist) và `plans/MASTER-ROADMAP.md`.
- **Verification & Blockers:**
  - `Passed` phần hiện có: `docker compose config --quiet` (mô phỏng CI), `docker compose --profile full config --quiet`, `nginx -t` trên `docker/nginx.conf`, `bash -n scripts/up.sh`, `docker compose up -d --wait sqlserver` (`ssi02-sqlserver` healthy), và `./scripts/up.sh`.
  - `BLOCKED`: Chưa kích hoạt và chưa kiểm thử container `backend` và `frontend` vì chưa có source code thật từ TV1 (`src/Backend/`) và TV3 (`src/Frontend/`).

---

## [2026-12-03]

- **Member:** `TV2` (Integration, Data & DevOps)
- **Plan & Phase:** `plans/TV2-INTEGRATION-DEVOPS.md` — Phase 1 (`DONE`), Phase 2 (`DONE`), Phase 3 (`IN PROGRESS` — Infra CI `TV2-P3-T1`–`T3` hoàn thành, `TV2-P3-T4` chờ TV1)
- **Changes:**
  - Khởi tạo bộ tài liệu kỹ thuật trong `docs/` (`requirements.md`, `architecture.md`, `api-contract.md`, `integration.md`, `deployment.md`).
  - Khởi tạo lộ trình tổng thể `plans/MASTER-ROADMAP.md` và kế hoạch chi tiết cho 4 thành viên (`TV1-BACKEND.md`, `TV2-INTEGRATION-DEVOPS.md`, `TV3-FRONTEND.md`, `TV4-QA-DOCUMENTATION.md`).
  - Thiết lập cấu trúc repository nền tảng: `.gitignore`, `.dockerignore`, `.env.example`, `README.md`, `CHANGELOG.md`, `AGENTS.md`.
  - Khởi tạo đầy đủ khung hồ sơ minh bạch AI trong `AI-Usage/` (`README.md` và các file `01`–`07`) với entry thực tế `AI-001`.
  - Thiết lập hạ tầng Docker SQL Server 2022 (`docker-compose.yml`, `docker/backend.Dockerfile.template`) và nền tảng CI/CD (`.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`).
  - Bổ sung `.editorconfig`, `ruff.toml` và job `code-quality` trong `.github/workflows/ci.yml` (validate YAML, `ruff check`/`ruff format` có điều kiện cho Python, kèm template `dotnet format` cho C# Backend và ESLint cho Frontend).
  - Hoàn thiện Base cho cả 4 thành viên (`src/Backend/README.md`, `src/Frontend/README.md`, `schemas/README.md`, `samples/xml/README.md`, `tests/README.md`), nâng cấp `ci.yml` để tự động nhận diện và chạy `backend-ci` + `frontend-ci` khi có code thật, đồng thời bổ sung `.github/workflows/cd-frontend.yml.template`.
- **Verification:** `Passed (Phase G)` — Đã kiểm chứng thực tế:
  - Toàn bộ file cấu trúc, link trong `README.md` và zero fake BE/FE projects / zero secrets.
  - YAML syntax (`python3` `yaml.safe_load`) pass trên `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template` và `docker-compose.yml`.
  - `.env` tạm thời được `.gitignore` loại trừ (`git check-ignore -v .env` -> `.gitignore:24:.env`).
  - `docker compose config --quiet` exited `0`; `docker compose up -d --wait` đưa container `ssi02-sqlserver` (`mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`) lên trạng thái `Healthy` trên port `1433`.
  - Test persistence bằng `/opt/mssql-tools18/bin/sqlcmd` (tạo DB `SSI02_VerifyDb`, bảng `SmokeTest`, insert `(1, N'persist-ok')`, `docker compose down` không `-v` rồi `up -d --wait`, select lại ra đúng `1  persist-ok`).
  - Dọn sạch môi trường bằng `docker compose down -v` và xóa `.env` tạm thời; `git status --short` sạch và không lộ secrets.
