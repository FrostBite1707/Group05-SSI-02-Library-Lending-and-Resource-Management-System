# Phase 4 — Đối chiếu Report (SQL vs API vs Export) — run `1215155333`

- Base URL: `http://localhost:5204` — kết thúc `2026-12-15T15:53:51.820167+00:00`
- **Tổng: 14 Pass / 1 Fail / 1 Blocked**

| Test ID | Nội dung | Expected | Actual | Kết quả | Ghi chú |
|---|---|---|---|---|---|
| TC-RPT-001 | Active loans: API vs SQL (mặc định 6 tháng) | {"activeLoans": 5} | {"activeLoans": 5} | **Pass** |  |
| TC-RPT-002 | Overdue loans: API vs SQL (mặc định 6 tháng) | {"overdueLoans": 2} | {"overdueLoans": 2} | **Pass** |  |
| TC-RPT-003 | Availability: API vs SQL (mặc định 6 tháng) | {"availableCopies": 12, "activeInventoryCopies": 21, "availabilityRatePercent": 57.14} | {"availableCopies": 12, "activeInventoryCopies": 21, "availabilityRatePercent": 57.14} | **Pass** |  |
| TC-RPT-004 | Monthly lending volume: API vs SQL | {"2026-08": 1, "2026-09": 1, "2026-10": 2, "2026-11": 5, "2026-12": 2} | {"2026-08": 1, "2026-09": 1, "2026-10": 2, "2026-11": 5, "2026-12": 2} | **Pass** |  |
| TC-RPT-005 | Popular titles top 5 (count desc, title asc) | [[7308, 2], [7306, 2], [7301, 1], [7303, 1], [7305, 1]] | [[7308, 2], [7306, 2], [7301, 1], [7303, 1], [7305, 1]] | **Pass** |  |
| TC-RPT-006 | Inactive items (Book-level): số dòng API vs SQL | 7307 dòng (đủ toàn bộ, hoặc có phân trang/tổng số) | 5000 dòng | **Fail** | API cắt ở MaxReportRows=5000 không báo tổng/phân trang; SQL có 7307 sách |
| TC-RPT-007 | Average loan duration: API vs SQL (mặc định 6 tháng) | {"averageLoanDurationDays": 17.0} | {"averageLoanDurationDays": 17} | **Pass** |  |
| TC-RPT-008 | Lọc categoryId=405 + 2 khoảng ngày; snapshot KPI không đổi theo ngày | KPI/monthly/popular khớp SQL ở cả 2 khoảng; snapshot giống nhau | [{"window": ["2026-09-15", "2026-12-15"], "kpi": true, "monthly": true, "popular": true, "diff": {}}, {"window": ["2026-01-01", "2026-12-15"], "kpi": true, "monthly": true, "popular": true, "diff": {}}]; snapshot equal=True | **Pass** |  |
| TC-RPT-009 | fromDate > toDate trên 5 endpoint | 400 x5 | {"dashboard": "400 INVALID_DATE_RANGE", "popular-titles": "400 INVALID_DATE_RANGE", "inactive-items": "400 INVALID_DATE_RANGE", "drill-down": "400 INVALID_DATE_RANGE", "export": "400 INVALID_DATE_RANGE"} | **Pass** |  |
| TC-RPT-010 | Drill-down active/overdue/returned khớp KPI | active=5, overdue=2, returned(SQL)=6 | {"active": 5, "overdue": 2, "returned": 6} | **Pass** |  |
| TC-RPT-011 | Drill-down month=2026-12 giao một phần [2026-12-15, 2026-12-15] | số dòng = cột tháng trên chart = SQL (0) | drill=0, chart=0 | **Pass** |  |
| TC-RPT-012 | Drill-down category/book khớp groupedByCategory.loanCount / borrowCount | category=9, book=2 | category=9, book=2 | **Pass** |  |
| TC-RPT-013 | Export csv/json/xml khớp dashboard | 200 x3, Content-Type đúng, activeLoans=5 ở cả 3 file | {"csv": [200, "text/csv; charset=utf-8"], "json": [200, "application/json; charset=utf-8"], "xml": [200, "application/xml; charset=utf-8"]}; json=5 csv=5 xml=5 | **Pass** |  |
| TC-RPT-014 | Tạo 1 loan mới -> KPI cập nhật | activeLoans +1, availableCopies -1, monthly tháng hiện tại +1 | loan 201; active 5->6; available 13->12; month 2->3 | **Pass** |  |
| TC-RPT-015 | Bộ dữ liệu mẫu integration.md §4 | Seed tái tạo đúng bộ mẫu §4 | Seed thật (DbSeeder) không tái tạo bộ mẫu §4; đã đối chiếu trực tiếp trên seed thật ở TC-RPT-001..014 | **Blocked** |  |
| TC-RPT-016 | Export CSV với tiêu đề bắt đầu bằng = + - @ (CWE-1236) | Mọi ô chứa các tiêu đề này được thêm tiền tố ' (không thực thi công thức) | 200; {"=SUM(A1)": ["'=SUM(A1) 1215155333-5"], "+1+1": ["'+1+1 1215155333-7"], "-2+3": ["'-2+3 1215155333-9"], "@cmd": ["'@cmd 1215155333-11"]} | **Pass** |  |
