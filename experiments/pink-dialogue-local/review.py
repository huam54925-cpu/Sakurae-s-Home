"""Display original replies without source/order labels; join editorial marks to untouched outputs.
Marks are Codex's screening, NOT user feedback, a final decision or training data.
"""
from pathlib import Path
import argparse
from collections import Counter
import hashlib
import json
import re
from statistics import median
from itertools import combinations
HERE = Path(__file__).resolve().parent
OLD = HERE / "baseline"
RESULTS = HERE / "results"


def read(path):
    return json.loads(path.read_text("utf-8-sig"))


def rows_from(path):
    return [json.loads(line) for line in path.read_text("utf-8-sig").splitlines() if line.strip()]


def digest(obj):
    data = json.dumps(obj, ensure_ascii=False, sort_keys=True).encode("utf8")
    return hashlib.sha256(data).hexdigest()


def index(path, key):
    data = rows_from(path)
    result = {key(r): r for r in data}
    if len(result) != len(data):
        raise ValueError(f"重复记录 {path}")
    return result


NAMES = {"old":"原 20B", "cpu37":"A 剧本", "chat37":"B 对话"}
CODES = {"A":"原句可用", "M":"需要润色", "T":"语气不合", "L":"前提或逻辑", "R":"人物错位",
         "D":"答非所问", "W":"语病或措辞", "F":"格式未过"}
PROBE = "p01_story"
RUNS = ("cpu37", "chat37")
JOBS = rows_from(HERE / "cases.jsonl")
GEMMA = {name: index(RESULTS / name / "raw.jsonl", lambda r: (r["job_id"], r["candidate"]))
         for name in (*RUNS, "intent3", "subject1")}
OSS = {i: index(RESULTS / "oss36" / f"draw{i}.jsonl", lambda r: r["job_id"]) for i in (1, 2, 3)}


def clean(r):
    # Reuse letters3/review_local.py, mapping complete chat stop to EOS.
    s = r["output"].strip()
    return (r.get("finish", r.get("stop")) in ("stop", "eos")
            and 6 <= len(s) <= 28 and s.endswith(("。", "！", "？"))
            and not any(w in s for w in ("轻轻", "悄悄", "暖暖", "仿佛"))
            and not re.search(r"玩家|小粉|选项|[A-Za-z0-9]|([一-龥])\1{3,}", s))

def group(j):
    jid = j["job_id"]
    old = read(RESULTS/"oss36/p01_story.json") if jid == PROBE else OSS[1][jid]
    assert (old["opening"], old["choice"]) == (j["opening"], j["choice"])
    rows = [("old", 1, old)]
    for r in RUNS:
        for i in range(1,4):
            res = GEMMA[r][jid, i]
            assert res["job_id"] == jid and res["candidate"] == i and res["seed"] == j["seed"]+(i-1)*1000003
            assert res["output_digest"] == digest(res["output"])
            rows.append((r, i, res))
    return sorted(rows, key=lambda x: digest([jid, x[0], x[1], 1107]))

def key(rows):
    return digest([r["output"] for _, _, r in rows])[:10]

def additional(j):
    old=OSS[1][j["job_id"]]
    rows=[]
    for i in (2,3):
        row=OSS[i][j["job_id"]]
        assert row["adapter_sha256"]==old["adapter_sha256"]
        assert row["parameters"]=={**old["parameters"],"seed":j["seed"]+(i-1)*1000003}
        assert all(row[k]==j[k] for k in ("choice","opening","job_id","scene_id"))
        rows.append(("old",i,row))
    return rows

def show_extra(start, end):
    for idx,j in enumerate(JOBS,1):
        if j["job_id"]==PROBE or not start<=idx<=end:
            continue
        try:
            rows=additional(j)
        except FileNotFoundError:
            print("生成中",idx)
            break
        print(f"{idx:02} {key(rows)} {j['opening']} / {j['choice']}")
        for _,_,r in rows:
            print(" " if clean(r) else "F", r["output"])

def show(start, end):
    for idx,j in enumerate(JOBS,1):
        if not start <= idx <= end:
            continue
        try:
            rows = group(j)
        except FileNotFoundError:
            print(f"生成中，已备齐前 {idx-1} 题")
            break
        print(f"\n{idx:02} {key(rows)} {j['opening']} / {j['choice']}  [{j['facts']}]")
        for i, (_,_,r) in enumerate(rows,1):
            print(i, " " if clean(r) else "F", r["output"])

def check_inputs():
    a,b = [read(HERE/"results"/r/"settings.json") for r in RUNS]
    for k in ("model","digest","layers","threads","sampling","api","jobs_digest"):
        assert a[k] == b[k], k
    assert a["jobs_digest"] == digest(JOBS)
    assert len(JOBS)==len(set(j["job_id"] for j in JOBS))==37
    normal = [j for j in JOBS if j["job_id"]!=PROBE]
    assert len(normal)==36 and set(Counter(j["category"] for j in normal).values()) == {6}
    assert set(Counter(j["scene_id"] for j in normal).values()) == {3}
    cfg = read(RESULTS / "oss36/config.json")
    old_jobs = {j["job_id"]: j for j in cfg["jobs"]}
    history = index(OLD / "history.jsonl", lambda row: row["job_id"])
    assert len(history) == 120
    assert all((row["status"] == "verbatim") == row["same_text"] for row in history.values())
    assert len(old_jobs) == 36 and all(OSS[i].keys() == old_jobs.keys() for i in OSS)
    for j in normal:
        jid = j["job_id"]
        assert all(j[k] == old_jobs[jid][k] for k in ("seed", "category", "place", "opening", "choice"))
        assert history[jid]["format_pass"] == bool(clean(OSS[1][jid]))
        assert OSS[1][jid]["parameters"]["seed"] == j["seed"]
        assert OSS[1][jid]["adapter_sha256"] == cfg["base"]["adapter_sha256"]
    for name, expected in (("cpu37",111), ("chat37",111), ("intent3",9), ("subject1",3)):
        assert len(GEMMA[name]) == expected
    for folder in (*RUNS, "intent3", "subject1", "oss36"):
        session, = (RESULTS / folder).glob("20*.json")
        recorded = read(session)
        samples = []
        for line in session.with_suffix(".csv").read_text("utf8").splitlines():
            values = line.split(",")
            if len(values) == 4 and values[1].strip().isdigit():
                samples.append(int(values[1]))
        assert recorded["gpu"] == dict(samples=len(samples), first_mib=samples[0],
                                      max_mib=max(samples), last_mib=samples[-1])
        assert recorded["finished"] == recorded["tasks"] == (72 if folder == "oss36" else len(GEMMA[folder]))
    return dict(full=Counter(h["status"] for h in history.values()),
                replay=Counter(history[j["job_id"]]["status"] for j in normal),
                old_format=sum(h["format_pass"] for h in history.values()),
                same_not_happened=len({h["not_happened"] for h in history.values()}),
                old_starts_woba=sum(h["starts_woba"] for h in history.values()),
                old_over28=sum(h["chars"] > 28 for h in history.values()))


def summarize(stats):
    rows=["## 同题比较", "",
          "六类题材各选两篇，每篇三个分支。前四项按分支计，三稿中有多句可用也只算一次。最右列按篇计。",
          "", "| 设置 | 首稿 | 前两稿中有可用稿 | 三稿中有可用稿 | 取第一条格式合格稿后可用 | 三分支都能选出可用稿 |",
          "|---|---:|---:|---:|---:|---:|"]
    for s,name in NAMES.items():
        d=stats[s]
        rows.append(f"| {name} | {d['first_hit']}/36 | {d['two_hit']}/36 | {d['any_hit']}/36 | {d['first_passing_format_hit']}/36 | {d['complete_scenes']}/12 |")
    rows+=["", "旧版曾逐字采用 5/36 条。Codex 本次按统一标准重评了原稿，见上表的首稿列。三稿列假设逐句审阅，不代表软件会自动选中。",
           "", "旧 20B 沿用原提示、输出层适配器、6 层 GPU、2 路并发。Gemma 4 E4B 使用 6 线程纯 CPU、单路，额外提供逐场事实和初集两段示例，同题同种子。两种 Gemma 提示的语气、格式和长度要求一起变了。跨模型仅比较整套工作方式。",
           "", "A、B 的全程计时包括各自的加载和额外复测题，20B 只计本次补抽。显存为 nvidia-smi 每约半秒一次的整卡读数。",
           "", "| 设置 | 新生成 | 含加载秒数 | 整卡显存采样最高值 | 格式过关 | 单条初筛可用 |",
           "|---|---:|---:|---:|---:|---:|"]
    for s,name in NAMES.items():
        d=stats[s]
        logs=d["sessions"]
        peak=max(l["gpu"]["max_mib"] for l in logs)
        rows.append(f"| {name} | {sum(l['finished'] for l in logs)} | {sum(l['total_s'] for l in logs):.1f} | {peak} MiB | {d['format_pass']}/108 | {d['grades']['A']}/108 |")
    rows+=["", "后两列都只看 36 个主测分支的 108 句，包含历史 20B 首稿。格式按旧脚本的正常结束、6 至 28 字、句末标点和禁用词检查。先判格式，再判内容。",
           "", "题目经过挑选，有同篇相关性。这里没有测试新开场、长线剧情、微调后的变化或正式入包结果。",
           "", "## 原始记录", "", "题目见 [cases.jsonl](cases.jsonl)，结果和采样日志见 [results](results/)，逐条标记见 [review.json](review.json)。[汇总脚本](review.py) 可以用已保存的原稿和标记重算，无需启动模型。", ""]
    rows += ["## 对抽样顺序的检查", "",
             "同一分支的三个候选可以组成三对。更换配对后，下表的数字也会变化。每列都按 36 个分支计算。",
             "", "| 设置 | 第一和第二稿 | 第一和第三稿 | 第二和第三稿 |", "|---|---:|---:|---:|"]
    for src, name in NAMES.items():
        combos=stats[src]["pair_hits"]
        rows.append(f"| {name} | {combos['12']} | {combos['13']} | {combos['23']} |")
    rows+=["", "B 组第三稿在当前顺序下额外挽回两题。抽取顺序会影响这个数字。换一批未见过的题目后还需重新验证。",""]
    return rows

def add_intent():
    out=HERE/"results/intent3"
    cfg=read(out/"settings.json")
    main=read(HERE/"results/chat37/settings.json")
    assert all(main[k]==v for k,v in cfg.items() if k not in ("jobs_digest","prompt_digest"))
    ref={j["job_id"]:j for j in JOBS}
    sample=rows_from(HERE/"clarify.jsonl")
    assert len(sample)==3
    rows=["## 已知错题单独复测", "",
          "Codex 挑出 B 组三稿都没有通过的三道题，把玩家意图和动作归属写得更具体。其他输入和种子沿用 B 组。这是看过错题后的诊断，不并入主测。", ""]
    for j in sample:
        jid=j["job_id"]
        before=ref[jid]
        assert {**j,"facts":before["facts"]}==before and j["facts"].startswith(before["facts"])
        rows.extend(["### "+j["choice"], "", "补充信息　"+j["facts"][len(before["facts"]):], "",
                     "| 顺序 | 原 B 组 | 补充信息后 |","|---|---|---|"])
        for i in range(1,4):
            prev=GEMMA["chat37"][jid, i]
            new=GEMMA["intent3"][jid, i]
            assert prev["seed"]==new["seed"] and digest(new["output"])==new["output_digest"]
            rows.append(f"| {i} | {prev['output']} | {new['output']} |")
        rows.append("")
    alt=HERE/"results/subject1"
    if (HERE/"subject.jsonl").exists():
        one,=rows_from(HERE/"subject.jsonl")
        jid=one["job_id"]
        assert jid=="mm076_c" and one=={**ref[jid],"choice":"小粉，你现在贴膜熟练了。"}
        assert all(main[k]==v for k,v in read(alt/"settings.json").items() if k not in ("jobs_digest","prompt_digest"))
        rows.extend(["### 同一道贴膜题，直接补全玩家的主语", "",
                     "恢复 B 组原背景，只把本地模型读到的玩家发言写成「"+one["choice"]+"」。游戏里的原按钮没改。沿用同一组三个种子，仅用于定位这道题的错因。", ""])
        for i in range(1,4):
            new=GEMMA["subject1"][jid, i]
            assert new["seed"]==one["seed"]+1000003*(i-1) and digest(new["output"])==new["output_digest"]
            rows.append(f"{i}. {new['output']}")
        rows.append("")
    return rows

def report(write=False):
    historical=check_inputs()
    marks = {}
    for line in (HERE/"marks.txt").read_text("utf8").splitlines():
        if line.strip() and not line.startswith("#"):
            n, sig, codes = line.split()
            assert int(n) not in marks and len(codes)==7 and set(codes)<=set(CODES)
            marks[int(n)] = (sig,codes)
    assert set(marks)==set(range(1,38))
    more={}
    for line in (HERE/"marks20.txt").read_text("utf8").splitlines():
        if line.strip() and not line.startswith("#"):
            n,sig,codes=line.split()
            assert int(n) not in more and len(codes)==2 and set(codes)<=set(CODES)
            more[int(n)]=(sig,codes)
    assert set(more)==set(range(1,37))
    flat=[]
    notes=["# 小粉 · 逐题原稿与初筛", "",
           "每题有一份历史原稿和两组本地新稿。原 20B 第 1 条为历史原稿，第 2、3 条沿用旧配置补抽。A 为 Gemma 剧本提示，B 为 Gemma 多轮对话。\n",
           "首批七句打乱来源后由 Codex 初筛。调试时看过部分原稿，20B 追加的两条单独评。每句只记一个主要问题。作者尚未验收。\n",
           "“原句可用”要求通过旧格式规则，回应本次选择，角色和前提成立，口语自然，符合小粉与熟友的日常相处。\n",
           "最后一题是独立复测，未计入前 36 个分支的比率。", ""]
    for n,j in enumerate(JOBS,1):
        jid=j["job_id"]
        rows=group(j)
        sig,codes=marks[n]
        assert sig==key(rows), (n,sig,key(rows))
        if jid!=PROBE:
            extra=additional(j)
            assert key(extra)==more[n][0]
            codes+=more[n][1]
            rows+=extra
        notes.extend([f"## {n:02}　{j['choice']}　·　{jid}", "", "小粉刚说　"+j["opening"], "",
                      "Gemma 的补充背景　"+j["facts"], "", "| 来源 | 原稿 | Codex 初筛 |", "|---|---|---|"])
        for (src,i,r),code in sorted(zip(rows,codes), key=lambda t:(list(NAMES).index(t[0][0]),t[0][1])):
            assert clean(r)==(code!="F"), (n,code,r["output"])
            flat.append(dict(job_id=jid, scene=j["scene_id"], category=j["category"], source=src,
                             num=i, text=r["output"], grade=code, format_pass=bool(clean(r)),
                             sec=r.get("seconds"), ordinal=n))
            notes.append(f"| {NAMES[src]} {i} | {r['output']} | {CODES[code]} |")
        notes.append("")
    assert len(flat)==331
    stats={"history":historical,"test_branches":36,"extra_probe":PROBE,"user_evaluation":None,
           "reviewer":"Codex, same-task editorial screening, not independent human review", "codes":CODES}
    for src in NAMES:
        allrows=[x for x in flat if x["source"]==src]
        rs=[x for x in allrows if x["job_id"]!=PROBE]
        items=[[x for x in rs if x["ordinal"]==i] for i in range(1,37)]
        first=[rr[0] for rr in items]
        selected=[next((x for x in row if x["format_pass"]),None) for row in items]
        hit=lambda x:x is not None and x["grade"]=="A"
        hits=[sum(map(hit,rr)) for rr in items]
        info=dict(n=len(rs),format_pass=sum(x["format_pass"] for x in rs),
                  first_format=sum(x["format_pass"] for x in first),
                  first_hit=sum(map(hit,first)), first_passing_format_hit=sum(map(hit,selected)),
                  any_hit=sum(h>0 for h in hits), all_fail_ids=[rr[0]["job_id"] for rr,h in zip(items,hits) if h==0],
                  two_hit=sum(any(map(hit,rr[:2])) for rr in items), hit_counts=Counter(hits),
                  grades=Counter(x["grade"] for x in rs), first_grades=Counter(x["grade"] for x in first),
                  starts_ni=sum(x["text"].startswith("你") for x in rs),
                  starts_woba=sum(x["text"].startswith("我把") for x in rs),
                  distinct=len(set(x["text"] for x in rs)), probe=[x["grade"] for x in allrows if x["job_id"]==PROBE],
                  by_category={k:sum(h>0 and rr[0]["category"]==k for rr,h in zip(items,hits))
                               for k in sorted(set(x["category"] for x in rs))})
        folder="oss36" if src=="old" else src
        logs=[read(p) for p in (HERE/"results"/folder).glob("20*.json")]
        assert sum(r["finished"] for r in logs)==(72 if src=="old" else 111)
        info["sessions"]=logs
        info["by_candidate_hit"]=[sum(hit(rr[i]) for rr in items) for i in range(3)]
        info["pair_hits"]={str(i+1)+str(k+1):sum(hit(rr[i]) or hit(rr[k]) for rr in items)
                           for i,k in combinations(range(3),2)}
        full=Counter(rr[0]["scene"] for rr,h in zip(items,hits) if h)
        info["complete_scenes"]=sum(n==3 for n in full.values())
        info["stop_on_hit_requests"]=sum(next((x["num"] for x in rr if hit(x)),3) for rr in items)
        if src in RUNS:
            info["first36_request_s"]=round(sum(x["sec"] for x in first),2)
            info["first_two36_request_s"]=round(sum(x["sec"] for x in rs if x["num"]<3),2)
            info["median_request_s"]=median(x["sec"] for x in allrows)
            info["time36_request_s"]=round(sum(x["sec"] for x in rs),2)
        stats[src]=info
    stats["paired_A_B_any"]=Counter("".join(str(int(j["job_id"] not in stats[src]["all_fail_ids"])) for src in RUNS) for j in JOBS if j["job_id"]!=PROBE)
    notes[7:7]=summarize(stats)+add_intent()
    for name, data in (("metrics", stats), ("review", flat)):
        path = HERE/f"{name}.json"
        payload = json.dumps(data,ensure_ascii=False,indent=2)+"\n"
        if write:
            path.write_text(payload,encoding="utf8",newline="\n")
        elif read(path) != json.loads(payload):
            raise ValueError(f"{path.name} 与复算结果不同")
    path = HERE/"逐题初筛.md"
    if write:
        path.write_text("\n".join(notes),encoding="utf8",newline="\n")
    elif path.read_text("utf8") != "\n".join(notes):
        raise ValueError("逐题初筛.md 与记录不符")
    for src in NAMES:
        info = stats[src]
        print(NAMES[src], *(info[k] for k in ("first_hit","two_hit","any_hit")), "out of 36")
    print("Checks passed. 324 main replies, 7 outage replays and 12 diagnostic replies.")


if __name__=="__main__":
    if not __debug__:
        raise RuntimeError("请关闭 Python 的 -O 优化以启用校验")
    p = argparse.ArgumentParser()
    p.add_argument("--write",action="store_true",help="重新生成同目录中的统计和初筛文件")
    p.add_argument("--show", type=int, nargs=2)
    p.add_argument("--more", type=int, nargs=2)
    a=p.parse_args()
    if a.show: show(*a.show)
    elif a.more: show_extra(*a.more)
    else: report(a.write)
