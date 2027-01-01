"""Read-only offline checks for this release. Run with Python 3.10+."""
import csv
import subprocess
import sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def check():
    with (ROOT / "legacy/screening.tsv").open(encoding="utf8", newline="") as file:
        rows = list(csv.DictReader(file, delimiter="\t"))
    counts = Counter(r["分类"] for r in rows)
    if len({r["id"] for r in rows}) != 696 or counts != {
        "原条隔离": 14, "同组暂缓": 44, "人工待核": 173, "初筛候选": 465
    }:
        raise ValueError("legacy inventory changed")
    print("Legacy index:", dict(counts), flush=True)
    for args in (["verify.py"], ["comparison/check.py"], ["rag/search.py", "--check"],
                 ["finetune/preflight.py"], ["hundred/hundred.py"]):
        subprocess.run([sys.executable, "-B", "-X", "utf8", *args], check=True, cwd=ROOT)
    print("PASS: snapshot checks complete. No training, generation or import.")


if __name__ == "__main__":
    check()
