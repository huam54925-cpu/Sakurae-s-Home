"""核对公开的 36 题和 192 条小粉原稿。只读，不调用模型。"""
import json
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent
MODELS = ("gemma", "oss")
GRADES = {"可留", "轻改", "重写"}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def read(name):
    return [json.loads(s) for s in (ROOT / name).read_text(encoding="utf-8").splitlines()]


questions = read("cases.jsonl")
cases = {c["id"]: c for c in questions}
require(len(cases) == len(questions), "题号重复")
controls = [i for i, c in cases.items() if c["control"]]
scenes = Counter(c["scene_id"] for c in cases.values())
require(len(cases) == 36 and len(scenes) == 12 and set(scenes.values()) == {3}, "场景分组异常")
require(Counter(cases[i]["scene_id"] for i in controls) == dict.fromkeys(scenes, 1), "对照题异常")
drafts = {}
for r in read("drafts.jsonl"):
    i, mode, n = r["id"], r["mode"], r["n"]
    key = r["model"], i, mode, n
    require(r["model"] in MODELS and key not in drafts and r["grade"] in GRADES, key)
    require((mode == "C" and n in (1, 2)) or (mode in ("A", "B") and i in controls and n == 1), key)
    require(r["peer"] in GRADES if mode == "C" else r["peer"] is None, key)
    require(r["seed"] == cases[i]["seed"] + (n - 1) * 1000003, key)
    require(r["split"] == "test" and r["train_allowed"] is False and r["rag_allowed"] is False, key)
    require(r["output"] or (key == ("oss", "bench_b", "C", 1) and r["grade"] == "重写"), key)
    drafts[key] = r
require(len(drafts) == 192, "稿数不符")

# 对照只取每个场景预选的一题，复用主测 C 的首稿。
for model, target in zip(MODELS, [(17, 25, 27, 4, 7, 8), (5, 6, 7, 1, 0, 2)]):
    def keep(i, mode="C", n=1, judge="grade"):
        return drafts[model, i, mode, n][judge] == "可留"

    first = sum(keep(i) for i in cases)
    both = [sum(any(keep(i, "C", n, j) for n in (1, 2)) for i in cases)
            for j in ("grade", "peer")]
    abc = [sum(keep(i, mode) for i in controls) for mode in "ABC"]
    require((first, *both, *abc) == target, (model, first, both, abc))
    print(model, f"主评首稿 {first}/36，两稿至少一稿可留 {both[0]}/36，复评 {both[1]}/36",
          "，A/B/C", " ".join(f"{k}/12" for k in abc))
main = [r for r in drafts.values() if r["mode"] == "C"]
agree = sum(r["grade"] == r["peer"] for r in main)
require(len(main) == 144 and agree == 128, "主测评分不符")
print(f"共 {len(drafts)} 稿，主测两次评分一致 {agree}/{len(main)}")
