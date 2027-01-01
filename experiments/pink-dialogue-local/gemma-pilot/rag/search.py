"""Offline tag lookup over the staged reference catalog. No model, network or writes."""
import argparse
import json
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parent
ALIASES = {
    "自己试": ("自己来", "自己做"), "帮忙": ("我来吧", "替你", "帮你"),
    "夸奖": ("真厉害", "做得好"), "收尾": ("好吧", "不聊了"),
    "安静": ("不说话", "别出声"), "休息": ("歇一会", "坐一会", "累了"),
    "回屋": ("回家", "回去"), "离开": ("走吧", "不坐了"),
    "木椅": ("长椅", "椅子"), "热气": ("水汽", "白气"),
    "水纹": ("涟漪", "波纹"), "分享": ("看看这个", "新东西"),
}


def load(name):
    return [json.loads(line) for line in (ROOT / name).read_text("utf8").splitlines()]


def search(cards, query, place="", time="", facts=(), preview=False):
    state = set(facts)
    concepts = {tag for tag, words in ALIASES.items()
                if any(w in query for w in (tag, *words))}
    # The query can veto a suggestion. Only explicit scene state can enable one.
    veto = state | (concepts & {"回屋", "离开"})
    best = {}
    for card in cards:
        kind = card["type"]
        if kind not in ("world", "character", "atmosphere"):
            continue
        eligible = (card["status"] == "approved" and card["author_approved"] is True
                    and card["rag_allowed"] is True and card["split"] == "train")
        if not eligible and not (preview and card["status"] == "draft"
                                 and card["split"] == "unassigned"):
            continue
        if kind == "atmosphere":
            gate = card["gate"]
            if place != gate["place"] or time not in gate["time"]:
                continue
            if not state.issuperset(gate["need"]) or veto.intersection(gate["deny"]):
                continue
        hit = [tag for tag in card["tags"] if tag in concepts or tag in query]
        if not hit or (kind in best and len(best[kind]["tags"]) >= len(hit)):
            continue
        field = {"world": "rule", "character": "behavior", "atmosphere": "sensory"}[kind]
        best[kind] = dict(id=card["id"], tags=hit, reference=card[field],
                          status=card["status"], preview_only=not eligible)
    return list(best.values())


def check(cards):
    def require(ok, label):
        if not ok:
            raise ValueError(label)

    refs = {r["id"] for r in load("sources.jsonl")}
    require(len(refs) == 10 and len({r["id"] for r in cards}) == 20, "inventory")
    require(Counter(r["type"] for r in cards) == {"world":4, "character":4, "atmosphere":12}, "types")
    for r in cards:
        require(r["source_ids"] and set(r["source_ids"]) <= refs, r["id"])
        require(r["status"] == "draft" and r["split"] == "unassigned" and all(
            r[k] is False for k in ("train_allowed", "rag_allowed", "author_approved")), r["id"])
        if r["type"] != "atmosphere":
            continue
        g = r["gate"]
        def match(facts, query=r["tags"][0], place=g["place"], time=g["time"][0], preview=True):
            return any(x["id"] == r["id"] for x in search(cards, query, place, time, facts, preview))
        need = g["need"]
        require(match(need) and not match(need, preview=False), "permission " + r["id"])
        require(not match(need, time="") and not match(need, place=""), "location/time")
        for f in need:
            require(not match(set(need) - {f}), "missing " + f)
        for f in g["deny"]:
            require(not match(need + [f]), "conflict " + f)
        if r["id"] == "a_b01_07":
            require(not match(need, "椅子就算啦，我想回家"), "player leaving")
    require(not search(cards, "帮你，坐一会儿，好吧"), "draft leaked")
    print("PASS: 20 draft cards, 10 source references, 12 conditional lookups, 0 active.")


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("query", nargs="?", default="")
    p.add_argument("--place", default="")
    p.add_argument("--time", default="")
    p.add_argument("--facts", nargs="*", default=[])
    p.add_argument("--preview", action="store_true", help="审稿预览，仅显示未核准资料的参考内容")
    p.add_argument("--check", action="store_true")
    args = p.parse_args()
    cards = load("cards.jsonl")
    if args.check:
        check(cards)
    else:
        print(json.dumps(search(cards, args.query, args.place, args.time, args.facts, args.preview),
                         ensure_ascii=False, indent=2))
