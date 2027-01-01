"""Post-hoc diagnostic only. Three missed questions, no reference answer or wording supplied."""
from pathlib import Path
import json

HERE = Path(__file__).resolve().parent

# Leave all inputs including seeds unchanged except for explicit player intent in facts.
intent = {
    "mm076_c": "这次是好友在夸小粉。过去贴歪的人是小粉，现在变熟练的也是小粉。好友只是在擦屏幕。",
    "nt126_a": "好友在提醒小粉水别太烫，并非纠正错误。小粉本次用的已经是温水，温度刚好。",
    "mm036_b": "好友建议把两块香皂贴在一起用，保留原来的那一小片。不是扔掉旧的再换新。",
}

if __name__=="__main__":
    jobs = [json.loads(s) for s in (HERE/"cases.jsonl").read_text("utf8").splitlines() if s.strip()]
    small=[{**j,"facts":j["facts"]+intent[j["job_id"]]} for j in jobs if j["job_id"] in intent]
    assert len(small)==3
    (HERE/"clarify.jsonl").write_text("".join(json.dumps(j,ensure_ascii=False)+"\n" for j in small),encoding="utf8",newline="\n")
    item = next(j for j in jobs if j["job_id"]=="mm076_c")
    assert item["choice"]=="现在贴膜熟练了"
    (HERE/"subject.jsonl").write_text(json.dumps({**item, "choice":"小粉，你现在贴膜熟练了。"},ensure_ascii=False)+"\n",encoding="utf8",newline="\n")
