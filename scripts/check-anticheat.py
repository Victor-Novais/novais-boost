"""Report anti-cheat records that need to be checked against their publisher sources."""
import argparse
import calendar
import json
from datetime import date
from pathlib import Path


def review_date(checked: date) -> date:
    year = checked.year + (checked.month == 12)
    month = checked.month % 12 + 1
    return date(year, month, min(checked.day, calendar.monthrange(year, month)[1]))


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--as-of", type=date.fromisoformat, default=date.today())
    args = parser.parse_args()
    path = Path(__file__).resolve().parents[1] / "data" / "anticheat.json"
    with path.open(encoding="utf-8") as catalog:
        rules = json.load(catalog)
    pending = 0
    for row in rules:
        checked = date.fromisoformat(row["checkedOn"])
        due = review_date(checked)
        if checked <= args.as_of <= due:
            continue
        pending += 1
        print(f'{row["title"]} | {row["product"]} | {row["release"]} | {checked}')
        for url in row["sources"]:
            print(f"  {url}")
    print(f"{pending}/{len(rules)} entradas precisam de revisão em {args.as_of}.")
    return int(pending > 0)


if __name__ == "__main__":
    raise SystemExit(main())
