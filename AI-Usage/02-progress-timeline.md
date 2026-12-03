# 02 — Progress Timeline (Section VIII)

Mỗi mục sử dụng AI đáng kể được ghi theo **đúng 8 trường chuẩn Section VIII** để phục vụ theo dõi tiến trình và tổng hợp vào Final Report.

---

## `AI-001` — Khởi tạo hạ tầng Repository, Tài liệu, Kế hoạch & Docker/CI Foundation (`2026-12-03`, `TV2`)

- **Initial state:** Repository mới được khởi tạo với `.git`, chưa có bộ tài liệu kỹ thuật (`docs/`), lộ trình 4 thành viên (`plans/`), cấu hình Docker SQL Server, CI/CD hay khung `AI-Usage/`.
- **AI action:** Đề xuất cấu trúc repository, soạn thảo bộ tài liệu `docs/` và `plans/` cho 4 thành viên, tạo cấu hình môi trường (`.gitignore`, `.dockerignore`, `.env.example`, `README.md`, `CHANGELOG.md`, `AGENTS.md`), khung `AI-Usage/`, `docker-compose.yml` và workflow `.github/workflows/ci.yml`.
- **AI output:** Bộ tài liệu phân tích yêu cầu SSI-02, thiết kế kiến trúc ASP.NET Core Web API + SQL Server 2022, API contract, tích hợp XML/XSD, Reporting APIs, roadmap cho TV1–TV4, cấu hình Docker Compose và CI/CD foundation.
- **Human evaluation:** TV2 rà soát đối chiếu với đề bài SSI-02 và thực tế nhóm 4 sinh viên: phát hiện cần tránh kiến trúc phức tạp dư thừa (Microservices/CQRS/Redis), không được tạo project Backend/Frontend giả để làm xanh CI, và đảm bảo healthcheck/lệnh kiểm tra dùng đúng đường dẫn `/opt/mssql-tools18/bin/sqlcmd` cho image SQL Server 2022 CU16 cũng như không hardcode mật khẩu.
- **Decision:** `Modified` — Chấp nhận cấu trúc tài liệu và hạ tầng cốt lõi nhưng siết lại phạm vi đơn giản (single Web API project + single SPA), giữ `backend-build-test` ở trạng thái template chờ TV1, và chuẩn hóa biến môi trường qua `.env.example`.
- **Implementation:** Tạo đầy đủ `docs/*.md`, `plans/*.md`, `README.md`, `CHANGELOG.md`, `AGENTS.md`, `.gitignore`, `.dockerignore`, `.env.example`, `AI-Usage/*.md`, `docker-compose.yml`, `docker/backend.Dockerfile.template`, `.github/workflows/ci.yml` và `cd-backend.yml.template`.
- **Verification:** `Passed (Phase G)` — Kiểm chứng thực tế thành công (`2026-12-03`): kiểm tra đầy đủ file & link hợp lệ (không có fake BE/FE projects, không lộ secrets), `yaml.safe_load` pass cả 3 file YAML, `.env` bị ignore bởi `.gitignore`, `docker compose config --quiet` exited `0`, container `ssi02-sqlserver` đạt `Healthy`, dữ liệu `SSI02_VerifyDb.dbo.SmokeTest` (`1  persist-ok`) giữ nguyên qua `docker compose down` + `up -d --wait`, và đã cleanup sạch (`docker compose down -v` + xóa `.env` tạm). Chi tiết tại `05-human-verification.md#AI-001`.
- **Reflection:** Việc tách rõ ranh giới sở hữu ngay từ Phase 1 giúp TV1–TV4 làm việc song song mà không xung đột file, đồng thời đặt sẵn cơ chế kiểm chứng thật thay vì CI giả tạo.

---

## Template cho các lượt tiếp theo (`AI-XXX`)

```markdown
## `AI-XXX` — <Tiêu đề ngắn> (`YYYY-MM-DD`, `TVx`)

- **Initial state:** ...
- **AI action:** ...
- **AI output:** ...
- **Human evaluation:** ...
- **Decision:** `Accepted` | `Modified` | `Rejected`
- **Implementation:** ...
- **Verification:** ...
- **Reflection:** ...
```
