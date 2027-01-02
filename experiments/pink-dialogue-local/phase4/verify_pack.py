"""Verify the public Phase 4 edition with Python 3.10+, without a model or private inputs."""
from collections import Counter
from hashlib import sha256
from pathlib import Path
import json
import re
import unicodedata

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "author"
LABELS = {"auto_selected": "自动入选", "author_reviewed": "作者保留", "author_modified": "作者改写"}


def need(value, reason):
    if not value:
        raise ValueError(reason)


def read(name):
    def unique(pairs):
        item = dict(pairs)
        need(len(item) == len(pairs), f"{name} duplicate JSON field")
        return item
    return json.loads((OUT / name).read_text("utf-8"), object_pairs_hook=unique)


def filehash(path):
    return sha256(path.read_bytes()).hexdigest()


def text_hash(line):
    return sha256(json.dumps(line, ensure_ascii=False).encode("utf-8")).hexdigest()


def reading(pack, manifest):
    text = ["# 今天听我的 · 小粉第四册", "",
            "[整包](phase4.json)　·　[分包和导入说明](../README.md)", "",
            "三个选项分别承接同一个开场。标有「抽检」的十篇由系统随机抽取。", ""]
    for i, scene in enumerate(pack["scenes"]):
        if i % 25 == 0:
            text.extend([f"## {i // 25 + 1:02}　{manifest['themes'][i // 25]}", ""])
        sid = scene["id"]
        flag = "　·　抽检" if sid in manifest["sample"] else ""
        state = LABELS[manifest["lines"][sid + "_o"]["state"]]
        text.extend([f"### {sid[4:]}　{scene['title']}{flag}", "",
                     f"{scene['place']}　·　{scene['state']}", "",
                     f"**小粉**　{scene['lines'][0]}　（{state}）", "",
                     "| 玩家选择 | 小粉回应 | 审阅状态 |", "| --- | --- | --- |"])
        for c in scene["choices"]:
            label = LABELS[manifest["lines"][c["id"]]["state"]]
            text.append(f"| {c['label']} | {c['lines'][0]} | {label} |")
        text.append("")
    return "\n".join(text)


def verify():
    book, m = read("phase4.json"), read("decisions.json")
    stats, test = read("production.json"), read("game-tests.json")
    need(m["schema"] == "pink.phase4.archive.v1" and m["status"] == "review_archive", "manifest")
    need(all(m[k] is False for k in ("train_allowed", "rag_allowed", "automatic_training")), "scope")
    need(test["passed"] and test["output"].count("reject-duplicate") == 6, "import checks")
    upgrade = test["upgrade"]["output"]
    need(upgrade.count("upgrade/downgrade-blocked") == 5 and
         "pink_gemma_phase4_04 same-scenes-skipped" in upgrade and
         upgrade.count("disabled-kept phase3-unchanged") == 6, "upgrade checks")
    need(filehash(ROOT / "PackTest.cs") == test["hashes"]["PackTest.cs"], "test harness")
    need(filehash(OUT / "phase4.json") == stats["data_sha256"], "release checksum")
    need(len(m["themes"]) == 5 and len(m["sample"]) == len(set(m["sample"])) == 10, "sample")
    need(len(book["scenes"]) == 125 and len(m["lines"]) == 500, "edition size")
    for i in range(6):
        name = f"batch-{i:02}.json" if i else "phase4.json"
        p = read(name)
        need(filehash(OUT / name) == test["hashes"][name], "untested file " + name)
        need(set(p) == {"packId", "version", "name", "format", "scenes"}, name)
        need(p["packId"] == "pink_gemma_phase4" + (f"_{i:02}" if i else ""), name)
        need(p["version"] == stats["release"] == "0.1.1" and p["format"] == "pink.scene-choices.v1", name)
        if i:
            need(p["scenes"] == book["scenes"][25*(i-1):25*i], "split " + name)
            need(sum(s["id"] in m["sample"] for s in p["scenes"]) == 2, "sample " + name)
    ids, keys, texts, reviewed = set(), set(), set(), set()
    states, groups = Counter(), Counter()
    edited_openings = 0
    for scene in book["scenes"]:
        sid = scene["id"]
        need(re.fullmatch(r"ph4_r?[0-9]{3}", sid) and sid not in ids, sid)
        ids.add(sid)
        need(len(scene["choices"]) == len({c["label"] for c in scene["choices"]}) == 3, sid)
        need(scene["presentation"]["keepCurrentPose"] and scene["presentation"]["action"] == "None", sid)
        op_changed = m["lines"][sid + "_o"]["state"] == "author_modified"
        edited_openings += int(op_changed)
        for i, obj in enumerate([scene] + scene["choices"]):
            k = sid + "_" + "oabc"[i]
            need(k not in keys, k)
            keys.add(k)
            if i:
                need(obj["id"] == k and obj["next"] == "" and 1 <= len(obj["label"]) <= 8, k)
            need(len(obj["lines"]) == 1 and 1 <= len(obj["lines"][0]) <= 60, k)
            line = obj["lines"][0]
            need(re.fullmatch(r"[\u3400-\u9fff，、。？！…～—]+[。？！…～]", line), k)
            norm = re.sub(r"[\W_]+", "", unicodedata.normalize("NFKC", line)).lower()
            need(norm and norm not in texts, k + " duplicate")
            texts.add(norm)
            a = m["lines"][k]
            state = a["state"]
            need(state in LABELS and a["initial_state"] in ("pending", "auto_selected"), k)
            need(a["initial"] == a["source"] and a["source"].startswith(k + "_B"), k)
            need(text_hash(line) == a["final_hash"], k + " checksum")
            need((a["source_hash"] != a["final_hash"]) == (state == "author_modified"), k + " source")
            pending = a["initial_state"] == "pending"
            need(not (pending and sid in m["sample"]), k + " overlap")
            if pending or sid in m["sample"] or op_changed:
                need(state != "auto_selected", k + " unreviewed")
            if state != "auto_selected":
                reviewed.add(sid)
                groups["flagged" if pending else "sample" if sid in m["sample"] else "extra"] += 1
            states[state] += 1
    need(keys == m["lines"].keys() and len(texts) == 500, "line coverage")
    need(states == stats["final_states"] == {"author_reviewed": 188, "author_modified": 18, "auto_selected": 294}, states)
    need(groups == stats["review_groups"] == {"flagged": 161, "sample": 40, "extra": 5}, groups)
    need(edited_openings == 3 and stats["confirmed_branches"] == 3 * edited_openings, "openings")
    need(len(reviewed) == stats["distinct_reviewed_stories"] and sum(groups.values()) == stats["reviewed"], "review totals")
    need((OUT / "READING.md").read_text("utf-8") == reading(book, m), "reading copy")
    print("PASS 125 scenes / 500 lines / 6 game files", dict(states), dict(groups))
    print("SHA-256", stats["data_sha256"])


if __name__ == "__main__":
    verify()
