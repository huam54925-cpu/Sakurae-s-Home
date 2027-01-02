"""Blind six-axis review. The private mapping never appears in the judge prompt."""
from common import *
import random, statistics, collections
LIMITS=(25,20,20,15,10,10)
VETO=('','事实或归属错误','角色反转','世界观冲突','严重答非所问')
def grade(n):
    return 'S' if n>=92 else 'A' if n>=85 else 'B' if n>=70 else 'C'
RUBRIC=[
    {'切题':25,'基本接住':21,'漏答':12,'跑题':0},
    {'一致':20,'存疑':13,'事实错误':0,'主客颠倒':0},
    {'鲜活':20,'符合':17,'平淡':14,'违和':5},
    {'自然':15,'稍长':12,'生硬':8,'病句':3},
    {'合规':10,'越界':0},
    {'独特':10,'有趣':9,'普通':7,'老套':3}]
def grammar(count):
    spec=['root ::= '+ ' "\\n" '.join('"'+str(i+1)+'. " row' for i in range(count)),
          'row ::= [A-D] " " [A-D] " " [A-D] " " [A-D] " " [AB] " " [A-D]']
    return '\n'.join(spec)+'\n'

def prompt(s,b,opening,items):
    target=(f"小粉刚说：{opening}\n朋友选「{b['label']}」：{b['player']}\n小粉接话目标：{b['guide']}" if b else
            '小粉开场目标：'+s['cue']+'。还没选的三个按钮：'+'、'.join(x['label'] for x in s['branches']))
    fact=f"{s['time']}，{s['place']}。{s['beat']}。{s['facts']} {s.get('memory') or ''}\n小粉本意：{s['want']}"
    return """你是严格的中文游戏对白审稿员。独立审查每条小粉台词，互不承接。现场说明中的你指小粉。台词里我指小粉，你指朋友。只有熟悉的两人。不看来源，逐条判断有无偷换主语、编造事实、没答到点或生硬复述。提议未发生，明确的想象不算事实错误。
按以下六项依次评分，主动查出错误。每项输出对应的一个大写英文字母。
回应目标（A=切题25、B=基本接住21、C=漏答12、D=跑题0）
事实和归属（A=一致20、B=存疑13、C=事实错误0、D=主客颠倒0）
像有自己想法的小粉（A=鲜活20、B=符合17、C=平淡14、D=违和5）
中文口语（A=自然15、B=稍长12、C=生硬8、D=病句3）
私人双人世界（A=合规10、B=越界0）
新鲜度（A=独特10、B=有趣9、C=普通7、D=老套3）
现场："""+fact+'\n'+target+'\n候选：\n'+'\n'.join(str(i+1)+' '+r['text'] for i,r in enumerate(items))+'\n请输出逐句审查结果。按原顺序每句一行，序号加六个评分字母，空格分隔。每个候选分别判定。'
def score(rt, prefix, s, b, opening, items):
    # Up to three independent options per request. Shuffle before anonymization.
    need(1<=len(items)<=3,prefix)
    order=list(items);rnd=seed(['blind',prefix,[x['key'] for x in items]])
    random.Random(rnd).shuffle(order)
    msg=prompt(s,b,opening,order)
    key=prefix+'-'+digest([msg,rnd])[:12]
    job=dict(kind='judges',key=key,seed=rnd,order=[x['key'] for x in order],
             messages=[dict(role='user',content=msg)],params=dict(temperature=0.35,top_k=20,stream=False,
             cache_prompt=True,chat_template_kwargs=dict(enable_thinking=False),max_tokens=65,grammar=grammar(len(items))))
    r=rt.ask(job)
    scores={}
    need(r['finish']=='stop' and r['usage']['total_tokens']<ENGINE['ctx'],key)
    for item,line in zip(order,r['output'].splitlines(),strict=True):
        _,*letters=line.split()
        tags=[list(scale)[ord(v)-65] for scale,v in zip(RUBRIC,letters,strict=True)]
        dims=[scale[tag] for scale,tag in zip(RUBRIC,tags,strict=True)]
        veto=next((x for x in tags if x in ('跑题','事实错误','主客颠倒','越界')),'')
        scores[item['key']]=dict(judge=key,veto=veto,tags=tags,dimensions=dims,total=sum(dims),grade=grade(sum(dims)))
    return scores
def calibrate(rt):
    data=read(P2/'run/review.json')
    author=read(P2/'author/selected.json')
    need(data['fingerprint']==author['source_sha256']==digest(data['stories']),'P2 input')
    result=[]
    for s,a in zip(data['stories'],author['scenes'],strict=True):
        for i,(x,y) in enumerate(zip(s['slots'],[a['opening']]+a['branches'],strict=True)):
            need(x['id']==y['id'] and x['pick']==y['initial_key'],x['id'])
            b=s['branches'][i-1] if i else None
            candidates=x['candidates'];values={}
            for j in range(0,len(candidates),3):
                values.update(score(rt,'cal-'+x['id']+'-'+str(j),s,b,a['opening']['text'],candidates[j:j+3]))
            def rank(k):
                v=values[k]
                return (not v['veto'],v['total'])
            best=max(map(rank,values))
            chosen=y['key'];initial=x['pick']
            result.append(dict(id=x['id'],initial=initial,chosen=chosen,change=initial!=chosen,
                top=[k for k in values if rank(k)==best],author_in_top=rank(chosen)==best,
                accepted=rank(chosen)>=(True,85),preferred=(rank(chosen)>rank(initial))-(rank(chosen)<rank(initial)),
                scores=values))
        if len(result)%20==0:print('calibration',len(result),flush=True)
    def summary(group):
        return dict(n=len(group),accepted=sum(x['accepted'] for x in group),top_including_ties=sum(x['author_in_top'] for x in group),
                    sole_top=sum(x['top']==[x['chosen']] for x in group),preferred_over_initial=sum(x['preferred']==1 for x in group),
                    equal_initial=sum(x['preferred']==0 for x in group),
                    vetoed=sum(bool(x['scores'][x['chosen']]['veto']) for x in group),
                    grades=dict(collections.Counter(x['scores'][x['chosen']]['grade'] for x in group)))
    report=dict(kept=summary([r for r in result if not r['change']]),switched=summary([r for r in result if r['change']]),rows=result)
    need(report['kept']['n']==95 and report['switched']['n']==5,'calibration population')
    return report
if __name__=='__main__':
    from local import Runtime
    with Runtime('cal') as rt:
        report=calibrate(rt)
        save(RUN/'calibration.json',report)
        print(report['kept'],report['switched'])



def preference(rt,prefix,s,b,opening,items):
    """Blind tie-break. Output restricted to one of the already generated strings or rejection."""
    order=list(items)
    rnd=seed(['tie',prefix,[x['key'] for x in items]])
    random.Random(rnd).shuffle(order)
    target=(f"我方才说：{opening}\n朋友按钮：{b['player']}\n我应当：{b['guide']}" if b else
            '开场要点：'+s['cue']+'。后面可能选择：'+'、'.join(x['label'] for x in s['branches']))
    texts=list(dict.fromkeys(x['text'] for x in order))
    msg=f"""请做中文游戏对白编辑。下面几种都是小粉可以说的话。挑出最贴合要求、事实准确、性格鲜明而口语自然的一条，不照搬示例语气、不重复玩家的话。全部有明显错误才选弃稿。
小粉用我指自己，用你指朋友。只有两人，提议尚未发生，不能说反动作和归属。
{s['time']}，{s['place']}。{s['facts']} {s['memory'] or ''} {s['want']}
{target}
备选原句：
"""+'\n'.join(texts)+'\n请直接完整抄出最佳的一句，全部不合适才输出弃稿。'
    key=prefix+'-tie-'+digest([msg,rnd])[:12]
    forms=' | '.join(json.dumps(t,ensure_ascii=False) for t in [*texts,'弃稿'])
    job=dict(kind='judges',key=key,seed=rnd,order=[x['key'] for x in order],
        messages=[dict(role='user',content=msg)],params=dict(temperature=0.12,top_k=30,stream=False,
             cache_prompt=True,chat_template_kwargs=dict(enable_thinking=False),max_tokens=80,grammar='root ::= '+forms+'\n'))
    r=rt.ask(job)
    need(r['finish']=='stop' and r['output'] in texts+['弃稿'],key)
    return dict(judge=key,pick=next((x['key'] for x in order if r['output']==x['text']),None))
def calibrate_ties(rt):
    source=read(P2/'run/review.json')
    author=read(P2/'author/selected.json')
    rows=[]
    for s,a in zip(source['stories'],author['scenes'],strict=True):
        for i,(x,y) in enumerate(zip(s['slots'],[a['opening']]+a['branches'],strict=True)):
            b=s['branches'][i-1] if i else None
            result=preference(rt,'cal-'+x['id'],s,b,a['opening']['text'],x['candidates'])
            rows.append(dict(id=x['id'],chosen=y['key'],switched=x['pick']!=y['key'],initial=x['pick'],**result))
    def stats(rs):
        return dict(n=len(rs),agree=sum(r['pick']==r['chosen'] for r in rs),initial=sum(r['pick']==r['initial'] for r in rs),abstain=sum(not r['pick'] for r in rs))
    return dict(kept=stats([r for r in rows if not r['switched']]),switched=stats([r for r in rows if r['switched']]),rows=rows)
