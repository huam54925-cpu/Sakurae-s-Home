"""Validate the self-contained Gemma pilot. Python 3.9+, no model or network.

Each job is reconstructed with its original role order. Input hashes cover
the complete job dict, output hashes cover the unmodified response string.
The published model digest, batch elapsed time and whole-device VRAM peak
are recorded measurements, not independently measurable from this archive.
Checks verify consistency, not authorship or quality of the responses.
"""
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path
from statistics import median

DOCUMENT_HASH = "9e632d018b9ce2259038715e5fc4566117bc84f1ec53adc6d60067d130b5632b"
MODES = {
    "开场": ("start", 34), "开场补抽": ("opening2", 20), "开场再检": ("opening3", 4),
    "作者补充展示式开场": ("show", 9), "first": ("first", 102), "control": ("control", 12),
    "定向补抽": ("revised", 54), "改开场后续写": ("revised", 15),
}


def digest(value):
    # Same JSON serialization as the original local job recorder.
    text = json.dumps(value, sort_keys=True, ensure_ascii=False)
    return sha256(text.encode("utf8")).hexdigest()


def check(ok, message):
    if not ok:
        raise ValueError(message)


def job(doc, row):
    """Recover the complete input for any draft, including its examples."""
    ref, *last = row["prompt"]
    ctx = doc["contexts"][ref]
    turns = [*ctx["messages"], last]
    lines = doc["prompt_lines"]
    messages = [
        {"role": "assistant" if i % 2 else "user", "content": "\n".join(lines[n] for n in ids)}
        for i, ids in enumerate(turns)
    ]
    args = {k: row[k] for k in ("key", "scene", "mode", "seed")}
    if row["branch"] is not None:
        args["branch"] = row["branch"]
    for k in ("examples", "prefix"):
        if k in ctx:
            args[k] = ctx[k]
    return dict(**args, messages=messages)


def originals(doc):
    rows, stats = doc["drafts"], doc["stats"]
    by_key = {r["key"]: r for r in rows}
    check(len(rows) == len(by_key) == stats["total"] == 250, "draft count or duplicate key")
    modes = Counter(r["mode"] for r in rows)
    check(modes == stats["modes"] == {m: v[1] for m, v in MODES.items()}, "mode distribution")
    jobs = {}
    for k, r in by_key.items():
        prefix = MODES[r["mode"]][0]
        scene, branch = r["scene"], r["branch"]
        if prefix in ("control", "first", "revised"):
            check(branch in [scene + "_" + c for c in "abc"], "branch " + k)
        else:
            check(branch is None, "opening " + k)
        check(k == prefix + "_" + (branch or scene), "key " + k)
        check(r["finish"] == "stop" and r["output"].strip(), "finish " + k)
        jobs[k] = job(doc, r)
        check(digest(jobs[k]) == r["input_hash"], "input hash " + k)
        check(digest(r["output"]) == r["output_hash"], "output hash " + k)
    ms = sorted(round(1000 * r["seconds"]) for r in rows)
    request = dict(sum=sum(ms), median=median(ms), p95=ms[(len(ms)*95-1)//100], max=ms[-1])
    check(ms[0] > 0 and stats["request_ms"] == request, "request timings")
    check(stats["elapsed_s"] == 195.15 and stats["peak_device_mib"] == 3231, "recorded measurements")
    return by_key, jobs


def selection(doc, rows, jobs):
    stats = doc["stats"]
    chosen, previous = [], []
    chapters = doc["selected"]
    scenes = {s["scene"] for s in chapters}
    check(len(scenes) == len(chapters) == stats["chapters"] == 34, "scene count")
    check(sum(s["diagnostic"] for s in chapters) == stats["diagnostic"] == 9, "diagnostic count")
    for s in chapters:
        opening = rows[s["opening"]]
        check(opening["scene"] == s["scene"] and opening["branch"] is None, "opening key")
        chosen.append(s["opening"])
        check(len(s["scores"]) == 2 and all(len(g) == 4 and set(g) <= set("AMX")
                                             for g in s["scores"]), "score order")
        for suffix in "abc":
            k = s[suffix]
            b = s["scene"] + "_" + suffix
            check(rows[k]["branch"] == b and rows[k]["mode"] != "control", "selected " + k)
            if opening["output"] not in jobs[k]["messages"][-1]["content"]:
                previous.append(b)
            chosen.append(k)
    check(len(set(chosen)) == stats["selected"] == 136, "selected count")
    check(previous == stats["rechecked_previous"], "previous openings")
    lines = [rows[k]["output"] for k in chosen]
    check(len(lines) - len(set(lines)) == stats["duplicate"] == 0, "duplicate outputs")
    check(sum(len(t) > 40 for t in lines) == stats["over40"] == 0, "length")
    check(sum(t.endswith("？") for t in lines) == stats["question_end"], "question count")
    a, b = ["".join(c["scores"][i] for c in chapters) for i in range(2)]
    main = [Counter("".join(c["scores"][i] for c in chapters if not c["diagnostic"])) for i in range(2)]
    tally = dict(first=Counter(a), peer=Counter(b), agree=sum(x == y for x, y in zip(a, b)),
                 both_A=sum(x == y == "A" for x, y in zip(a, b)), main=main[0], main_peer=main[1])
    check(tally == stats["scores"], "AI score distribution")


def comparison(doc, rows, jobs):
    pairs = doc["pairs"]
    ids = {p["id"] for p in pairs}
    check(len(ids) == len(pairs) == 12, "pair count")
    check(ids == {r["branch"] for r in rows.values() if r["mode"] == "control"}, "control ids")
    scores = [Counter(), Counter()]
    for p in pairs:
        bid = p["id"]
        check(sorted(p["shown_order"]) == ["control", "first"], "blind order " + bid)
        for arm in ("control", "first"):
            item = p[arm]
            k = item["key"]
            check(k == arm + "_" + bid and item["text"] == rows[k]["output"], "answer " + bid)
            check(len(item["votes"]) == 2 and set(item["votes"]) <= {0, 1}, "votes " + bid)
            for counter, vote in zip(scores, item["votes"]):
                counter[arm] += vote
        old, new = [jobs[p[arm]["key"]] for arm in ("control", "first")]
        check(old["seed"] == new["seed"] and old["examples"] == new["examples"], "seed/examples " + bid)
        a, b = old["messages"], new["messages"]
        check(a[0]["content"].splitlines()[-2:] == b[0]["content"].splitlines()[-2:]
              and a[1:4] == b[1:4], "few-shot text " + bid)
        x, y = [m[-1]["content"].splitlines() for m in (a, b)]
        check(x == [y[0], y[2], y[3]] and x[1:] == ["你刚说：" + p["pink"], "我说：" + p["player"]],
              "paired opening and player " + bid)
    check(scores == doc["stats"]["checks"] == [{"control": 4, "first": 12}] * 2, "pair scores")


def verify(doc):
    check(doc["schema"] == "pink.gemma-pilot.evidence.v1", "schema")
    rows, jobs = originals(doc)
    selection(doc, rows, jobs)
    comparison(doc, rows, jobs)
    check(digest(doc) == DOCUMENT_HASH, "archive digest (including engine, prompts and settings)")


if __name__ == "__main__":
    data = json.loads(Path(__file__).with_name("pilot.json").read_text("utf-8-sig"))
    verify(data)
    print("OK: 250 inputs + outputs, 34 openings + 102 replies, 9 diagnostic scenes.")
    print("12 paired questions, same seeds. Both reviews: control 4/12, guided first 12/12.")
    print("Request timing check (ms):", data["stats"]["request_ms"])
    print("Recorded batch time 195.15 s, whole-device peak 3231 MiB. Model:", data["engine"]["model"])
