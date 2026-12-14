# 05 — Human Verification

Lưu bằng chứng kiểm chứng thực tế do con người (thành viên nhóm) thực hiện sau khi sử dụng hoặc chỉnh sửa output từ AI. **Chỉ ghi kết quả đã chạy và quan sát trực tiếp.**

---

## `AI-001` — Kiểm chứng hạ tầng Repository, Docker SQL Server & CI Foundation (`2026-12-03`, `TV2`)

- **Trạng thái hiện tại:** `Passed` (xác minh thực tế Phase G hoàn tất `2026-12-03`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra file, link & bảo mật (`find . -maxdepth 3 -not -path './.git*'`, đọc toàn bộ file cấu hình/tài liệu):** Không có project Backend/Frontend giả (`src/`, `*.csproj`, `package.json`), không có secrets bị lộ (`.env.example` chỉ chứa giá trị mẫu `ChangeMe_*`), toàn bộ link trong `README.md` trỏ đúng tới `docs/`, `plans/`, `AI-Usage/`.
  2. **Kiểm tra cú pháp YAML (`python3` `yaml.safe_load`):** `.github/workflows/ci.yml`, `.github/workflows/cd-backend.yml.template`, `docker-compose.yml` đều exited `0` (`YAML OK`).
  3. **Kiểm tra `.gitignore` cho `.env` (`cp .env.example .env && git status --short`, `git check-ignore -v .env`):** `.env` không xuất hiện trong `git status --short`; `git check-ignore` khớp `.gitignore:24:.env`.
  4. **Kiểm tra Docker Compose (`docker compose config --quiet`):** Exited `0`.
  5. **Khởi động & Healthcheck SQL Server (`docker compose up -d --wait && docker compose ps`):** Exited `0`; container `ssi02-sqlserver` (`mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`) đạt trạng thái `Healthy` (`Up 5 seconds (healthy)`) trên `0.0.0.0:1433->1433/tcp`.
  6. **Kiểm tra kết nối `sqlcmd` & Persistence sau restart container:**
     - Chạy `docker exec ssi02-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b` tạo DB `SSI02_VerifyDb`, tạo bảng `SmokeTest(Id INT, Note NVARCHAR(50))`, chèn `(1, N'persist-ok')` và truy vấn -> trả về `1  persist-ok` (`(1 rows affected)`).
     - Chạy `docker compose down && docker compose up -d --wait` (không `-v`), truy vấn lại `SSI02_VerifyDb.dbo.SmokeTest` -> container recreated & `Healthy`, trả về `1  persist-ok` (`(1 rows affected)`).
  7. **Dọn dẹp & kiểm tra cuối (`docker compose down -v && rm -f .env`, `git status --short`):** Đã xóa container, network, volume `sqlserver_data` và `.env` tạm thời; `git status --short` chỉ liệt kê đúng các file dự kiến, không rò rỉ `.env` hay secrets.

---

## Template kiểm chứng cho các lượt tiếp theo

```markdown
## `AI-XXX` — <Hạng mục kiểm chứng> (`YYYY-MM-DD`, `TVx`)

- **Trạng thái:** `Pending` | `Passed` | `Failed (Fixed in ...)`
- **Lệnh / Thao tác đã chạy:** ...
- **Kết quả quan sát thực tế (output / HTTP status / DB row count / screenshot ref):** ...
```
