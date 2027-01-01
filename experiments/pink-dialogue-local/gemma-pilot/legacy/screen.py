"""Rebuild a text-free triage index from the local legacy snapshot. Python 3.9+."""
import argparse
import collections
import hashlib
import json
from pathlib import Path
import re

SHA256 = "03aece17183558eecdae9a131d29a993d54e9b5fe3f88455c9256ddfa8a12095"
# Decisions after reading both sides of the flagged items in this snapshot.
HOLD = {
    "66687802c9298d": "选项引入邻居，回复延续邻里前提",
    "5ae0c3ecee3c9f": "投递分支引入别户人家",
    "ca7b9b469c7661": "回复引入快递事务",
    "adc18bc45ef831": "回复以快递到货为核心",
    "883ee00d9f6d1f": "回复引入楼下早餐摊",
    "f4e43525c66b4e": "选项和回复转向老街摊贩排队",
    "233db1d016b8aa": "开场预设与朋友聚会，回复延续群体叙述",
    "c1132efe28794f": "开场预设与朋友见面",
    "73684d538691f6": "回复引入桥下陌生人互动",
    "6a3d663849ea22": "回复引入第三位拍摄者",
    "03a881fdbc5ece": "嵌套故事引入整条街的居民",
    "ce66733363896b": "回复把店铺设为寻路条件",
    "34d4433a0ec5d2": "回复将找店设为出行目标",
    "l2rev_xl061_0": "话题预设快递职业，回复为拟人，隔离原题",
}
CHECK = {
    "89bb7ee3f87d9f": "鸟被称为邻居，需带上文",
    "cc2c94687bcd92": "鸟被称为邻居，需带上文",
    "ca659b5fd1cb83": "客人是鸟，需带上文",
    "dc84e622c6843d": "可能是双人点餐游戏",
    "e2599592ec26ee": "可能是双人点餐游戏",
    "6eb9611432bdfa": "隔壁指向玩家，复核空间关系",
}
SIGNALS = {
    "社区与配送": r"小区|街坊|物业|社区|邻|居委|隔壁|快递|外卖|楼上|楼下|单元楼|门卫|保安|串门|楼道|公寓|宿舍|停电|维修|驿站|快餐|收件|包裹|派件|配送|取件|跑腿|群聊|微信群|电梯|门铃|那户",
    "商业与公共场所": r"街|店|摊位|摆摊|早餐摊|糖画摊|点心铺|照相馆|商场|买|卖|支付|购物|付款|市场|餐厅|客人|点餐|菜场|超市|上班|下班|学校|医院|车站|车票|小巴|公交|地铁|邮局|投递|收银|检票",
    "第三人指代": r"阿姨|大爷|大妈|叔叔|爷爷|奶奶|妈妈|爸爸|孩子|老师|同学|同事|朋友|老板|店员|乘客|司机|行人|路人|游客|陌生人|大家|他们|她们|有人|别人|拍片的人|人群|他(?!们)|她(?!们)",
}
SPECIAL = {"story": "故事层与现实场景需分开", "care": "照护状态需单独核对",
           "travel": "旅行场景需核对地点", "greeting": "问候需核对前次约定"}


def screen(raw):
    if hashlib.sha256(raw).hexdigest() != SHA256:
        raise ValueError("输入快照不同，请先复核旧编号对应的语义。")
    rows = [r for r in json.loads(raw)["examples"] if r["split"] == "train"]
    ids = {r["id"] for r in rows}
    if len(rows) != 696 or len(ids) != 696 or not (set(HOLD) | set(CHECK)) <= ids:
        raise ValueError("训练记录或指定编号不匹配。")
    if any(not re.fullmatch("[a-z0-9_]+", i) for i in ids):
        raise ValueError("编号格式异常。")
    signals = {}
    for r in rows:
        signals[r["id"]] = [label + "/" + name for field, label in
                            (("prompt", "题面"), ("answer", "回复"))
                            for name, pattern in SIGNALS.items() if re.search(pattern, r[field])]
    blocked = {r["group"] for r in rows if r["id"] in HOLD}
    pending = {r["group"] for r in rows if r["id"] in CHECK or signals[r["id"]]
               or r["kind"] in SPECIAL}
    output = ["id\t分类\t原因\t筛查信号"]
    counts = collections.Counter()
    for r in sorted(rows, key=lambda x: x["id"]):
        i, g = r["id"], r["group"]
        if i in HOLD:
            status, reason = "原条隔离", HOLD[i]
        elif g in blocked:
            status, reason = "同组暂缓", "同组含隔离条目，先拆分或复核上下文"
        elif i in CHECK or r["kind"] in SPECIAL or signals[i]:
            status = "人工待核"
            reason = CHECK.get(i) or SPECIAL.get(r["kind"]) or "需分清实际事件、比喻或扮演"
        elif g in pending:
            status, reason = "人工待核", "同组有待核语境"
        else:
            status, reason = "初筛候选", "组内未触发本轮规则，未做逐句验收"
        counts[status] += 1
        output.append("\t".join((i, status, reason, "、".join(signals[i]) or "-")))
    return "\n".join(output) + "\n", counts


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path, help="本地原始 selection.json")
    parser.add_argument("--check", action="store_true", help="只核对已发布清单")
    args = parser.parse_args()
    report, counts = screen(args.source.read_bytes())
    dest = Path(__file__).with_name("screening.tsv")
    if args.check:
        if dest.read_text(encoding="utf-8") != report:
            raise SystemExit("清单与复算结果不符。")
        print("OK")
    else:
        dest.write_bytes(report.encode("utf-8"))
    print(dict(counts))
