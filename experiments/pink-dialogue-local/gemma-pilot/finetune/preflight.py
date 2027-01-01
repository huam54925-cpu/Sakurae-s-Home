"""Read-only validation for this snapshot. Never launches a training job."""
from collections import Counter
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]


def index(name):
    records = [json.loads(s) for s in (ROOT / name).read_text("utf8").splitlines()]
    result = {x["id"]: x for x in records}
    if len(result) != len(records):
        raise ValueError("duplicate id in " + name)
    return result


def require(ok, label):
    if not ok:
        raise ValueError(label)


def check():
    engine = json.loads((ROOT / "pilot.json").read_bytes())["engine"]
    require(engine["model"] == "gemma4/e4b-it-q4_K_M" and engine["adapter"] is None, "base model")
    reviews = index("reviews.jsonl")
    sft, deferred, regression, pairs = [
        index("data/" + name + ".jsonl") for name in
        ("sft_candidates", "deferred", "regression", "edit_pairs_holdout")
    ]
    groups = [sft, deferred, regression]
    require([len(t) for t in groups] == [49, 23, 30], "unexpected split")
    require(Counter(k for t in groups for k in t) == Counter(reviews.keys()), "split coverage")
    for table in [reviews, *groups, pairs]:
        for k, r in table.items():
            require(r["group_id"] == reviews[k]["group_id"], k)
            require(r["train_allowed"] is False and r["rag_allowed"] is False, k)
    held = {r["group_id"] for r in regression.values()}
    require(len(held) == 10 and all(r["group_id"] not in held for t in (sft, deferred)
                                    for r in t.values()), "shared holdout scene")
    for k, r in sft.items():
        user, answer = r["messages"]
        require((user["role"], answer["role"]) == ("user", "assistant"), k)
        payload = json.loads(user["content"].splitlines()[-1])
        require(payload == {f: reviews[k][f] for f in
                            ("place", "time", "facts", "beat", "opening", "player")}, k)
        target = answer["content"]
        require(target.strip() and target == (reviews[k]["rewrite"] or reviews[k]["selected_text"]), k)
    require(len(pairs) == 4 and pairs.keys() <= regression.keys(), "contrast split")
    for k, pair in pairs.items():
        require(pair["prompt"] == regression[k]["messages"] and pair["use_for_dpo"] is False, k)
        require(pair["chosen"] == reviews[k]["rewrite"] == regression[k]["correction"]
                and pair["rejected"] == reviews[k]["selected_text"]
                and pair["chosen"] != pair["rejected"] and pair["chosen"].strip()
                and pair["rejected"].strip(), k)
    print(json.dumps(dict(model=engine["model"], sft_candidates=len(sft),
                          scenes=len({r["group_id"] for r in sft.values()}), held_out_scenes=len(held),
                          active_sft=0, active_dpo=0, trained=False, checkpoint=None)))


if __name__ == "__main__":
    check()
