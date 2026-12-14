# XML Schemas (`schemas/`)

- **Owner chính:** **TV2** (Integration, Data & DevOps — Phase 4)

Thư mục này chứa file XSD chuẩn dùng để validate dữ liệu nhập/xuất ấn phẩm và bản sao (`Book` & `Copy`):
- `library-catalog.xsd`: Kiểm tra bắt buộc `ISBN`, `Title`, `Authors`, `Category`, `Year`, `Copy/@code`, `Copy/@status`.

Ngay khi tồn tại đồng thời `schemas/*.xsd` và `samples/xml/*.xml`, workflow [ci.yml](../.github/workflows/ci.yml) sẽ tự động kích hoạt bước kiểm tra `xmllint`.

Chi tiết cấu trúc và quy tắc XSD xem tại [docs/integration.md](../docs/integration.md) và [plans/TV2-INTEGRATION-DEVOPS.md](../plans/TV2-INTEGRATION-DEVOPS.md).
