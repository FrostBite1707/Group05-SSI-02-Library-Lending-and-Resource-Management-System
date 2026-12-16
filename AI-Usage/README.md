# Hồ sơ Minh bạch Sử dụng AI (`AI-Usage/`)

> **Phụ trách tổng hợp:** TV4 (QA, AI Docs & Report Lead)  
> **Trách nhiệm cập nhật:** Cả 4 thành viên (TV1, TV2, TV3, TV4) sau mỗi lần sử dụng AI hỗ trợ.

---

## 1. Quy định bắt buộc (Theo tài liệu hướng dẫn môn học — Section III, VII, VIII)

1. **Khai báo đầy đủ & trung thực (Full Disclosure):** Mọi thành viên sử dụng công cụ AI (Coding Assistant, LLM, ChatGPT, Antigravity, Copilot, v.v.) cho mã nguồn, thiết kế, XML/XSD, SQL, Docker, CI/CD, kiểm thử hoặc tài liệu đều phải ghi nhận vào các file trong thư mục `AI-Usage/`.
2. **Tối thiểu 3 trường hợp Modified / Rejected trong Final Report:** Nhóm phải ghi lại ít nhất **3 trường hợp** đề xuất của AI bị thành viên **chỉnh sửa (Modified)** hoặc **từ chối (Rejected)** kèm lý do kỹ thuật/nghiệp vụ rõ ràng để đưa vào Final Report.
3. **Các mảng bằng chứng trọng tâm của đề tài SSI-02:**
   - **Catalogue & Schema:** Thiết kế Entities, ISBN/Copy uniqueness, XSD schema (`library-catalog.xsd`).
   - **Overdue & Lending Logic:** Tính quá hạn, gia hạn, hàng đợi đặt trước FIFO, phạt & miễn phạt, cộng **ít nhất 1 business rule được chỉnh sửa sau boundary testing**.
   - **Search, Filter, Sort & Pagination:** Truy vấn danh mục sách, lọc đa tiêu chí, phân trang.
   - **Aggregation & Reports:** Công thức tính 7 chỉ số SSI-02, drill-down và export CSV/JSON/XML.
   - **Tests & Boundary Cases:** API tests, XML rollback tests, boundary test cases.
   - **Deployment & DevOps:** Docker Compose SQL Server, CI/CD workflows, triển khai 2 tầng (Backend+DB & Frontend).
4. **Không bịa đặt bằng chứng (Zero Fabricated Evidence/Tests):** Tuyệt đối không ghi trạng thái `Passed` hay kết quả kiểm thử khi chưa chạy thực tế và quan sát output thật. Nếu chưa chạy kiểm chứng, ghi rõ `Pending` (ví dụ `Pending Phase G`).
5. **Bảo mật tuyệt đối (Zero Secrets):** Tuyệt đối không lưu mật khẩu thật, API keys, JWT secrets, connection strings production hoặc thông tin nhạy cảm vào bất kỳ file nào trong `AI-Usage/`.

---

## 2. Cấu trúc thư mục `AI-Usage/`

| File | Mục đích |
|---|---|
| [01-ai-tool-register.md](01-ai-tool-register.md) | Sổ đăng ký tổng hợp các lần sử dụng AI (đúng 5 cột chuẩn Section VII) |
| [02-progress-timeline.md](02-progress-timeline.md) | Nhật ký tiến trình chi tiết theo 8 trường chuẩn Section VIII |
| [03-prompt-log.md](03-prompt-log.md) | Lưu **complete prompt log** (nguyên văn prompt & ràng buộc, đã che/loại bỏ secrets) |
| [04-output-evaluation.md](04-output-evaluation.md) | Đánh giá chất lượng output của AI (điểm đúng, điểm sai/dư thừa, chỉnh sửa của người) |
| [05-human-verification.md](05-human-verification.md) | Bằng chứng kiểm chứng thực tế do thành viên thực hiện (build, test, Docker, SQL, UI) |
| [06-contribution-map.md](06-contribution-map.md) | Bản đồ phân công deliverables TV1–TV4 (phần AI hỗ trợ vs phần thành viên xác minh) |
| [07-reflection.md](07-reflection.md) | Tổng kết bài học rút ra, tracker >= 3 cases Modified/Rejected và 1 business rule chỉnh sửa sau boundary testing |

---

## 3. Quy trình ghi nhật ký sau mỗi Phase (Hướng dẫn của TV4 — `TV4-P1-T3`)

> Áp dụng cho **TV1, TV2, TV3, TV4**. TV4 rà soát tại mỗi milestone (M2–M5) và nhắc thành viên còn thiếu trước khi đóng Phase.

**Mỗi lượt dùng AI có ý nghĩa = 1 mã duy nhất `AI-TVx-NNN`** (đánh số riêng theo thành viên, ví dụ `AI-TV4-001`) để tránh trùng khi làm song song.

| Bước | File | Việc phải làm | Lỗi hay gặp cần tránh |
|---|---|---|---|
| 1 | `03-prompt-log.md` | Dán **nguyên văn toàn bộ prompt** (complete prompt); che secrets bằng `<REDACTED>` | Chỉ tóm tắt prompt; dán token/mật khẩu/connection string |
| 2 | `04-output-evaluation.md` | Điểm AI làm đúng, điểm sai/thiếu/dư thừa, hành động sửa/từ chối | Ghi chung chung "AI làm tốt" |
| 3 | `05-human-verification.md` | **Lệnh đã chạy + output thật** (HTTP status, `dotnet test`, row count SQL, screenshot ref) | Ghi `Passed` khi chưa chạy — phải để `Pending` |
| 4 | `02-progress-timeline.md` | Đủ **8 trường Section VIII** (`Initial state` → `Reflection`) | Thiếu `Decision` hoặc `Verification` |
| 5 | `01-ai-tool-register.md` | 1 dòng đúng **5 cột Section VII**, có commit hash sau khi commit | Thiếu commit hash / link chéo |
| 6 | `07-reflection.md` | `Decision = Modified/Rejected` → thêm vào tracker §1; cập nhật tracker 6 hạng mục §4 | Quên cập nhật tracker |

**Checklist cuối Phase (tự tick trong PR description):**
- [ ] Đủ 5 file `01`–`05` cho mọi mã `AI-TVx-NNN` mới, link chéo đúng mã.
- [ ] Không có secrets (`git diff --cached | grep -iE "password|secret|token|connectionstring"`).
- [ ] Trạng thái verification phản ánh đúng sự thật (`Passed` chỉ khi đã chạy thật).
- [ ] Commit/PR do chính thành viên thực hiện, PR có ít nhất 1 người review (Mục IV).
