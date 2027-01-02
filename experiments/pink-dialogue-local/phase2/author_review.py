"""Verify the second-volume author selections against the public trial. No external packages."""
import argparse
from collections import Counter
from pathlib import Path
import json
from design import ROOT, RUN, read, need, digest, freeze, lines

OUT = ROOT / "author"


def source_choices(path, book):
    """One-time reduction of an all-kept export. Only public slot and candidate IDs leave this function."""
    from feedback import audit
    audit(path)
    export = read(path)
    ui = export["local_state"]
    need(not ui["drafts"], "There are unsaved edits")
    reviewed = []
    for row in export["records"]:
        slot = row["id"]
        decision = ui["reviews"][slot]
        need(row["action"] == decision["action"] == "keep", slot)
        need(not row["review_required"] and not row["opening_rejected"], slot)
        need(row["decision_text"] == row["source_text"], slot)
        need(row["source_key"] == decision["key"], slot)
        need(row["shown_keys"] == ui["seen"][slot], slot)
        if not slot.endswith("_o"):
            need(json.loads(decision["anchor"]) == [False, row["review_opening"]], slot)
        original = read(RUN / "raw" / (row["source_key"] + ".json"))
        need(original["output"] == row["decision_text"] and original["source"] == "local_gemma", slot)
        reviewed.append(dict(id=slot, pick=row["source_key"], multiple_shown=len(set(row["shown_keys"])) > 1))
    votes = []
    for row in export["duels"]:
        key = row["id"]
        need(row["vote"] == ui["votes"][key] and row["vote"] in ("left", "right"), key)
        need(type(row["trial_seen_before_vote"]) is bool and row["trial_seen_before_vote"] == ui["before"][key], key)
        votes.append(dict(id=key, pick=row["choice_key"], trial_shown_before_vote=row["trial_seen_before_vote"]))
    return dict(schema="pink.phase2.reviewed.v1", dataset_sha256=book["fingerprint"],
                train_allowed=False, rag_allowed=False, automatic_training=False,
                kept=reviewed, votes=votes)


def derive(book, decisions):
    need(decisions["dataset_sha256"] == book["fingerprint"] == digest(book["stories"]), "different dataset")
    need(all(decisions[k] is False for k in ("train_allowed", "rag_allowed", "automatic_training")), "flags")
    kept = {r["id"]: r for r in decisions["kept"]}
    votes = {r["id"]: r for r in decisions["votes"]}
    need(len(kept) == len(decisions["kept"]) == 100, "keep count")
    need(len(votes) == len(decisions["votes"]) == len(book["stories"]) == 25, "vote count")
    stories = []
    changes = []
    vote_count = Counter()
    order = Counter()
    shown = 0
    alternatives = 0
    seen_text = set()
    first_draw = retries = 0
    for s in book["stories"]:
        choices = []
        pair = s["pair"]
        v = votes[pair["id"]]
        keys = [o["key"] for o in pair["options"]]
        need(set(keys) == {pair["id"] + "_A1", pair["id"] + "_B1"}, pair["id"])
        need(v["pick"] in keys and type(v["trial_shown_before_vote"]) is bool, pair["id"])
        vote_count[v["pick"][-2]] += 1
        order["left" if keys[0] == v["pick"] else "right"] += 1
        shown += int(v["trial_shown_before_vote"])
        need(len(s["slots"]) == 4 and len(s["branches"]) == 3, s["id"])
        for i, x in enumerate(s["slots"]):
            slot = x["id"]
            need(slot == s["id"] + "_" + "oabc"[i], slot)
            choice = kept[slot]
            candidates = {c["key"]: c["text"] for c in x["candidates"]}
            key = choice["pick"]
            text = candidates[key]
            need(candidates[x["pick"]] == x["text"] and key.startswith(slot + "_B"), slot)
            need(text and text not in seen_text, slot)
            seen_text.add(text)
            alternatives += int(choice["multiple_shown"])
            if key != x["pick"]:
                need(choice["multiple_shown"], slot)
                changes.append(slot)
            number = int(key.rsplit("_B", 1)[1])
            first_draw += number == 1
            retries += number > (2 if i else 3)
            line = dict(id=slot, key=key, initial_key=x["pick"], text=text)
            if i == 0:
                opening = line
            else:
                br = s["branches"][i-1]
                need(br["id"] == slot, slot)
                choices.append(dict(**line, button=br["label"], player=br["player"],
                                    generated_with_opening=s["slots"][0]["pick"]))
        stories.append(dict(id=s["id"], title=s["title"], place=s["place"], time=s["time"],
                            facts=s["facts"], beat=s["beat"], story_only_memory=s["memory"],
                            opening=opening, branches=choices))
    stats = dict(scenes=len(stories), kept=len(seen_text), unchanged=100-len(changes),
                 switched=changes, rewrites=0, rejections=0, multiple_shown=alternatives,
                 first_draw_selected=first_draw, retry_selected=retries,
                 paired_votes=dict(vote_count), position=dict(order), trial_shown_before_vote=shown)
    return dict(schema="pink.phase2.reviewed-transcript.v1", source_sha256=book["fingerprint"],
                status="review_only", train_allowed=False, rag_allowed=False, automatic_training=False,
                stats=stats, scenes=stories)


def verify():
    book = read(RUN / "review.json")
    snapshot = derive(book, read(OUT / "decisions.json"))
    need(snapshot == read(OUT / "selected.json"), "review snapshot inconsistent")
    stats = snapshot["stats"]
    need(stats["unchanged"] == 95 and stats["multiple_shown"] == 15 and
         stats["switched"] == ["wake_c", "frame_b", "fog_b", "seat_b", "reverse_o"], "selection counts")
    need(stats["paired_votes"] == {"A": 9, "B": 16} and stats["trial_shown_before_vote"] == 25, "paired counts")
    need(stats["first_draw_selected"] == 28 and stats["retry_selected"] == 29, "draft rounds")
    engine = read(RUN / "engine.json")
    pre = read(RUN / "preflight.json")
    need(not engine["adapter"] and not pre["trained"] and pre["optimizer_steps"] == 0, "training status")
    need(len(pre["attention"]["q_proj"]) == 42 and len(pre["attention"]["v_proj"]) == 24, "text layers")
    count = pre["params"]
    estimate = (2 * (count["embedding"] + count["rest"]) + .5 * count["linear"]) / (2**30)
    need(round(estimate, 3) == pre["idealized_text_gib"], "weight estimate")
    meta = read(RUN / "metrics.json")
    retrieval = lines(RUN / "retrieval.jsonl")
    need(len({r["key"] for r in retrieval}) == len(retrieval) == meta["generated"] == 327, "calls")
    need(sum(bool(r["environment"]) for r in retrieval) == meta["card_requests"] == 184, "retrieval")
    need(len({c["key"] for s in book["stories"] for slot in s["slots"]
              for c in slot["candidates"]}) == meta["batch"] == 302, "production")
    print(json.dumps(stats, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--from-export", type=Path, help="Local-only audit of this trial's original all-kept export")
    args = parser.parse_args()
    if args.from_export:
        trial = read(RUN / "review.json")
        reduced = source_choices(args.from_export, trial)
        snapshot = derive(trial, reduced)
        freeze(OUT / "decisions.json", reduced)
        freeze(OUT / "selected.json", snapshot)
    verify()
