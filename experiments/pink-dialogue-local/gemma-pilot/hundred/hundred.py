"""Offline reconstruction and planning only. No generation, training or network."""
from pathlib import Path
from hashlib import sha256
import argparse
import json
import re
import unicodedata

HOME = Path(__file__).resolve().parent.parent
BASE = "2d7d996e8f7902439d34920a08e5df28c847ccd50c28b3e9ac37940c3c9b00f6"


def check(ok, message):
    if not ok:
        raise ValueError(message)


def compact(obj):
    return json.dumps(obj, ensure_ascii=False, separators=(",", ":"))


def rows(path):
    return [json.loads(x) for x in path.read_text("utf-8-sig").splitlines() if x.strip()]


def restore():
    pilot = json.loads((HOME / "pilot.json").read_bytes())
    chosen = {s["scene"]: s for s in pilot["selected"] if not s["diagnostic"]}
    lines = {r["key"]: r["output"] for r in pilot["drafts"]}
    review = {r["id"]: r for r in rows(HOME / "reviews.jsonl")}
    pack = json.loads((HOME / "pink-gemma-1.0.1.json").read_bytes())
    skip = {"gs01_biscuit", "gs01_heart"}
    check(pack["version"] == "1.0.1" and len(pack["scenes"]) == 27, "更新包不符")
    pack["scenes"] = [s for s in pack["scenes"] if s["id"] not in skip]
    pack["version"] = "1.0.0"
    used = set()
    for s in pack["scenes"]:
        sid = s["id"].removeprefix("gs01_")
        refs = chosen[sid]
        check(s["lines"] == [lines[refs["opening"]]], sid)
        used.add(refs["opening"])
        for letter, c in zip("abc", s["choices"], strict=True):
            bid = sid + "_" + letter
            r = review[bid]
            text = lines[refs[letter]]
            check(r["opening"] == s["lines"][0] and c["id"] == "gs01_" + bid, bid)
            if bid == "sky_a":
                check(c["lines"] == [r["rewrite"]] and text == r["selected_text"], bid)
                c["lines"] = [text]
            check(c["lines"] == [text], bid)
            used.add(refs[letter])
    payload = (compact(pack) + "\n").encode()
    check(len(used) == 100 and sha256(payload).hexdigest() == BASE, "旧包摘要不匹配")
    return payload


def norm(s):
    check(isinstance(s, str) and s.strip(), "需要非空文本")
    return "".join(unicodedata.normalize("NFKC", s).casefold().split())


def plan(scenes, done=()):
    check(isinstance(scenes, list) and len(scenes) == 25, "每批需要 25 篇")
    old = rows(HOME / "reviews.jsonl")
    ids = {r["group_id"] for r in old}
    facts = {norm(r["facts"]) for r in old}
    jobs = {}
    for s in scenes:
        sid = s["id"]
        check(re.fullmatch("[a-z][a-z0-9_]{0,39}", sid) and sid not in ids
              and not sid.startswith("gs01_"), "重复或非法编号 " + sid)
        ids.add(sid)
        fact = norm(s["facts"])
        check(fact not in facts, "情境重复 " + sid)
        facts.add(fact)
        branches = s["branches"]
        check(len(branches) == 3 and len({norm(b["button"]) for b in branches}) == 3
              and len({norm(b["player"]) for b in branches}) == 3, "分支应各自独立 " + sid)

        def add(slot, text, **extra):
            key = sid + ":" + slot
            seed = int(sha256(key.encode()).hexdigest()[:8], 16) & 0x7fffffff
            job = dict(key=key, seed=seed, messages=[dict(role="user", content=text)], **extra)
            job["input_hash"] = sha256(compact(job).encode()).hexdigest()
            jobs[key] = job
            return job

        norm(s["opening"])
        start = "你是小粉，只说一句自然的中文台词，不写动作或解释。\n" + s["facts"]
        opening = add("opening", start + "\n开场意图：" + s["opening"])
        for letter, b in zip("abc", branches):
            label = b["button"]
            check(len(label.encode("utf-16-le")) <= 16 and not re.search(r"[<>\x00-\x1f]", label),
                  "按钮超过八字或有非法字符 " + sid)
            norm(b["intent"])
            add(letter, start + "\n小粉：{{opening}}\n玩家：" + b["player"] + "\n接话要求：" + b["intent"],
                button=label, depends_on=opening["key"], opening_hash=opening["input_hash"])
    completed = {}
    for record in done:
        key = record["key"]
        check(key not in completed and key in jobs and record["input_hash"] == jobs[key]["input_hash"],
              "重复、未知或输入已改变的断点 " + key)
        norm(record["output"])
        completed[key] = record["output"]
    result = []
    for key, job in jobs.items():
        parent = job.get("depends_on")
        if key in completed:
            check(not parent or parent in completed, "断点缺少开场 " + key)
            continue
        if parent in completed:
            message = job["messages"][0]
            message["content"] = message["content"].replace("{{opening}}", completed[parent])
        result.append(job)
    return result


def write(path, payload):
    if path.exists():
        check(path.read_bytes() == payload, "目标已有其他内容，请另取文件名")
    else:
        with path.open("xb") as file:
            file.write(payload)


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--restore", type=Path)
    p.add_argument("--plan", type=Path)
    p.add_argument("--done", type=Path)
    p.add_argument("--out", type=Path)
    a = p.parse_args()
    if bool(a.plan) != bool(a.out) or (a.done and not a.plan):
        p.error("--plan 与 --out 配套使用，--done 仅用于计划")
    original = restore()
    print("1.0.0 OK: 25 x 4 = 100, SHA256", BASE)
    if a.restore:
        write(a.restore, original)
    if a.plan:
        tasks = plan(json.loads(a.plan.read_bytes()), rows(a.done) if a.done else [])
        write(a.out, "".join(compact(t) + "\n" for t in tasks).encode())
        print("Pending:", len(tasks))

