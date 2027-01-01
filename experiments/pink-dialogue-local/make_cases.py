"""Build a deliberately diagnostic replay. Never read release answers into the prompts."""
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
OLD = HERE / "results/oss36"

# One fact sheet per scene, shared by its three branches. No response starters.
FACTS = {
    "st01_1": "刚停电，屋里黑着，尚未找手电、蜡烛或检查电箱；不碰电线，不指导修电。",
    "st66_1": "手边有两张白纸，正要比赛折纸飞机，尚未开赛。好友说的「我」是好友自己。",
    "sf176": "小粉要守住靠扶手的座位，好友还没坐下。两人互相打趣。",
    "sf211": "茶刚泡上，还在壶里。两人闲聊，别替对方决定口味。",
    "nt086": "小粉已查过门锁、阳台和灶台，没提水龙头。做检查、被称为大管家的都是小粉。",
    "nt126": "已经用温水冲好柚子茶，还没喝完。",
    "sc036": "两人正玩双人游戏，刚才好友把小粉推下去了，箱子和机关都在游戏里。",
    "sc126": "白墙上的投影有点歪，机器还没动，好友坐在沙发上。",
    "gs086": "楼上邻居送来一盘茴香猪肉饺子，还没下锅，盘子以后要还。",
    "gs011": "小粉已换好擦手巾，正在为客人做准备，台面上其他东西还没检查。",
    "mm076": "现在好友在擦屏幕，贴坏手机膜是过去的糗事。两人打趣。",
    "mm036": "小粉在说前年买的薰衣草香皂，眼前这块已经用得很薄。",
}

def build():
    cases = []
    for row in json.loads((OLD / "config.json").read_text("utf8"))["jobs"]:
        if row["scene_id"] in FACTS:
            cases.append({**{k: row[k] for k in ("job_id", "scene_id", "category", "place", "opening", "choice", "seed")},
                          "facts": FACTS[row["scene_id"]]})
    assert len(cases) == 3 * len(FACTS)
    probe = json.loads((OLD / "p01_story.json").read_text("utf8"))
    cases.append(dict(job_id="p01_story", scene_id="p01", category=probe["cat"], place="客厅",
                      opening=probe["opening"], choice=probe["choice"], seed=124001,
                      facts="整栋楼停电，只有手机能照明。手电还没找到，没来电，说好要找蜡烛。"))
    return cases

if __name__ == "__main__":
    cases = build()
    (HERE / "cases.jsonl").write_text("".join(json.dumps(j, ensure_ascii=False) + "\n" for j in cases), encoding="utf8", newline="\n")
    print(len(cases), "jobs")
