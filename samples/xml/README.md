# XML Sample Files (`samples/xml/`)

- **Owner chính:** **TV2** (Integration, Data & DevOps — Phase 4)
- **Phối hợp:** **TV4** (Kiểm thử XML/XSD — Phase 3)

Thư mục này lưu tối thiểu 3 file XML mẫu theo yêu cầu SSI-02:
1. `catalog-valid.xml` — 1 file XML hợp lệ chuẩn XSD.
2. `catalog-invalid-schema.xml` — 1 file XML sai cấu trúc/kiểu dữ liệu XSD (CI kiểm tra tự động bằng `xmllint` và yêu cầu phải fail).
3. `catalog-invalid-business.xml` — 1 file XML đúng XSD nhưng vi phạm logic nghiệp vụ (ví dụ trùng `Copy/@code`) để kiểm chứng transaction rollback không cập nhật Database một phần.

Chi tiết xem tại [docs/integration.md](../docs/integration.md).
