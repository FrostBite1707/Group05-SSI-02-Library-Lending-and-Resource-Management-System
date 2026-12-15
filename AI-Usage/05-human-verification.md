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

## `AI-002` — Kiểm chứng chuyển đổi tài liệu & Build Tuần 1 ASP.NET Core MVC (`2026-12-11`, `TV3`)

- **Trạng thái hiện tại:** `Passed` (Build & kiểm tra nhất quán tài liệu) / `Pending` (Runtime E2E & responsive `390x844`)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra nhất quán tài liệu (`rg -n -i "(react|vite|npm|node)" plans/TV3-FRONTEND.md src/Frontend/README.md docs/architecture.md docs/api-contract.md`):** Không còn hướng dẫn cài/chạy React, Vite hay npm trong kế hoạch và đặc tả Frontend.
  2. **Kiểm tra SDK (`dotnet --version`):** Trả về `8.0.133` sau khi cài `dotnet-sdk-8.0`.
  3. **Kiểm tra Release build (`dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj --configuration Release --no-restore`):** Exited `0` — `Build succeeded. 0 Warning(s), 0 Error(s)`, xuất ra `bin/Release/net8.0/LibraryManagement.Web.dll`.
  4. **Kiểm tra Git (`git status -s` & `git log -n 6 --oneline`):** Toàn bộ 6 bước được commit sạch thành `e2a978e`..`dd41ef9` trên nhánh `feat/tv3-mvc-setup`, `git status` sạch, không commit `.env` hay `bin/`/`obj/`.

---

## `AI-003` — Kiểm chứng Build & Publish Phase 3–7 (`2026-12-14`, `TV3`)

- **Trạng thái hiện tại:** `Passed` (Build & Release Publish) / `Pending` (Runtime E2E & Deployed URL)
- **Lệnh / Thao tác đã chạy & Kết quả quan sát thực tế:**
  1. **Kiểm tra Build Phase 3–6 (`dotnet build src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj`):** Exited `0` — `0 Warning(s), 0 Error(s)`.
  2. **Kiểm tra Release Publish (`dotnet publish src/Frontend/LibraryManagement.Web/LibraryManagement.Web.csproj -c Release`):** Exited `0` — `0 Warning(s), 0 Error(s)`, gói publish tạo sạch tại `bin/Release/net8.0/publish/`.
  3. **Kiểm tra cấu hình & bảo mật:** `appsettings.Production.json` không chứa `localhost` hay secrets; `Program.cs` cấu hình `ForwardedHeadersOptions` và fail-fast nếu thiếu `ApiSettings:BaseUrl`.

---

## `AI-004` — Kiểm chứng Kịch bản Kiểm thử Thủ công Runtime (`2026-12-15`, `TV3`)

- **Trạng thái hiện tại:** `Pending` *(Đã hoàn tất kịch bản checklist; chờ Backend API chạy để thực thi và điền kết quả thực tế)*
- **Lệnh / Thao tác dự kiến chạy:**
  - Khởi chạy `LibraryManagement.Web` với `ApiSettings__BaseUrl` trỏ tới Backend API và thực thi lần lượt 6 nhóm kiểm thử (`401`, RBAC 4 roles, CRUD & Workflow, XML Import/Export, Dashboard/Drill-down/Export, Responsive `390x844`).

---

## Template kiểm chứng cho các lượt tiếp theo

```markdown
## `AI-XXX` — <Hạng mục kiểm chứng> (`YYYY-MM-DD`, `TVx`)

- **Trạng thái:** `Pending` | `Passed` | `Failed (Fixed in ...)`
- **Lệnh / Thao tác đã chạy:** ...
- **Kết quả quan sát thực tế (output / HTTP status / DB row count / screenshot ref):** ...
```
