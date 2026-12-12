# Tests & QA Evidence (`tests/`)

- **Owner chính:** **TV4** (QA, AI Docs & Report Lead) và **TV1/TV2** (cho .NET Unit/Integration Tests)

---

## Cấu trúc thư mục dự kiến

```text
tests/
├── LibraryManagement.Tests/   # xUnit/NUnit test project cho business rules, XML/XSD, Reports (TV1 & TV2)
├── api-collection/            # Postman / Thunder Client / .http collection kiểm thử API (TV4)
└── evidence/                  # Kết quả chạy test thật: boundary test, XML/XSD, Report verification, E2E (TV4)
```

- Khi TV1/TV2 thêm `tests/**/*.csproj` (và gắn vào `LibraryManagement.sln`), job **`backend-ci`** trong [ci.yml](../.github/workflows/ci.yml) sẽ tự động chạy `dotnet test`.
- Chi tiết kịch bản kiểm thử xem tại [plans/TV4-QA-DOCUMENTATION.md](../plans/TV4-QA-DOCUMENTATION.md) và [docs/requirements.md](../docs/requirements.md).
