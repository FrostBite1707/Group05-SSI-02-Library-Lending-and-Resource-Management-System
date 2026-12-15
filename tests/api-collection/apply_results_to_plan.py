#!/usr/bin/env python3
"""Điền kết quả chạy thật từ results.json vào 3 cột cuối của tests/evidence/test-plan.md.

Chỉ cập nhật các dòng có Test ID xuất hiện trong results.json; các dòng khác giữ nguyên
(`Pending`). Dùng lại sau mỗi lần chạy regression:

  python tests/api-collection/apply_results_to_plan.py tests/evidence/p2/results.json
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path

PLAN = Path(__file__).resolve().parent.parent / "evidence" / "test-plan.md"
MAX_ACTUAL = 220


def cell(text: str) -> str:
    text = str(text).replace("|", "\\|").replace("\n", " ").strip()
    return text if len(text) <= MAX_ACTUAL else text[: MAX_ACTUAL - 1] + "…"


def main() -> int:
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    results_path = Path(sys.argv[1]).resolve()
    data = json.loads(results_path.read_text(encoding="utf-8"))
    run = data["meta"]["run"]
    evidence = f"`{results_path.parent.name}/results.json` run `{run}`"
    by_id = {r["id"]: r for r in data["results"] if r["id"].startswith("TC-")}

    lines = PLAN.read_text(encoding="utf-8").split("\n")
    updated = 0
    for i, line in enumerate(lines):
        m = re.match(r"^\| (TC-[A-Z0-9]+-\d{3}) \|", line)
        if not m or m.group(1) not in by_id:
            continue
        cells = line.split(" | ")
        if len(cells) != 9:
            continue
        r = by_id[m.group(1)]
        actual = r["actual"] + (f" — {r['note']}" if r.get("note") else "")
        cells[6] = cell(actual)
        cells[7] = f"**{r['result']}**"
        cells[8] = evidence + " |"
        lines[i] = " | ".join(cells)
        updated += 1
    PLAN.write_text("\n".join(lines), encoding="utf-8", newline="\n")
    missing = sorted(
        set(by_id)
        - {re.match(r"^\| (TC-[^ ]+) \|", ln).group(1) for ln in lines if re.match(r"^\| TC-", ln)}
    )
    print(f"Updated {updated} rows in {PLAN.name}; IDs in results but not in plan: {missing}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
