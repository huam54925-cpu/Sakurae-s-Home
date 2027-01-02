"""Phase 3 local queue. python produce.py [--through 1..5] [--pilot]."""
from common import *
from design3 import plan, make, SCOPE
from rules import Index, history, inspect_plan, glyphs, compact
from facts import constraints
from judge import score, preference, calibrate, calibrate_ties
from local import Runtime
import collections, argparse, traceback, re, psutil
def correction(s,b,items,round_no):
    problems=[]
    for x in items:
        q=x['score']
        problems.extend(h.split(' ')[0] for h in x['hard']+x['warnings'])
        problems.extend(t for t in q['tags'] if t in ('漏答','存疑','主客颠倒','跑题','越界','事实错误','生硬','老套','病句','违和'))
    why='、'.join(dict.fromkeys(problems))[:65] or '回应不够具体或生动'
    target=b['guide'] if b else s['cue']
    extra=['先明确说到要点，别绕弯子','分清谁说话、谁做事，换一个自然的说法','只说最直接的意思，简短口语'][round_no-1]
    return f'此前问题：{why}。{extra}。事实：{s["facts"]} 这次务必做到：{target}。避免重复。'
def priority(x):
    q=x['score']
    return (not x['risk'],q['total'],x['blind_pick'],-len(x['warnings']),-abs(len(x['text'])-16),seed(x['key']))
def eligible(x):
    return not x['hard'] and not x['score']['veto'] and x['score']['grade']!='C'
def decide(rt,index,s,b,opening):
    slot=b['id'] if b else s['id']+'_o'
    items=[];ballots=[];initial=2 if b else 3;op=opening['text'] if b else ''
    for turn in range(4):
        hint=correction(s,b,items,turn) if turn else ''
        group=[]
        for _ in range(initial if turn==0 else 2):
            job=make(s,b,len(items)+len(group)+1,opening,repair=hint)
            r=rt.ask(job);text=r['output']
            rules=index.check(s,b,text,op)
            rules['hard']+=constraints(s,b,text)
            if r['finish']!='stop' or r['usage']['total_tokens']>=ENGINE['ctx']:rules['hard'].append('截断')
            if any(compact(z['text'])==compact(text) for z in items+group):rules['hard'].append('同题重复')
            group.append(dict(key=r['key'],text=text,parent=job['parent'],round=turn,repair=hint,n=job['n'],**rules))
        prefix=slot+'-r'+str(turn)
        values=score(rt,prefix,s,b,op,group)
        for x in group:
            q=x['score']=values[x['key']]
            x['risk']=[w for w in x['warnings'] if w not in ('偏长','相同开头','相同结尾')]
            x['risk']+=list(set(q['tags']).intersection({'漏答','存疑','病句','违和','生硬','老套'}))
            x['risk'].sort()
            if q['grade']=='B':x['risk'].append('B级')
            x['blind_pick']=False
        pool=[x for x in group if eligible(x) and not x['risk']]
        if len(pool)>1 and sum(x['score']['total']==max(y['score']['total'] for y in pool) for x in pool)>1:
            tied=[x for x in pool if x['score']['total']==max(y['score']['total'] for y in pool)]
            ballot=preference(rt,prefix,s,b,op,tied);ballots.append(ballot)
            for x in tied:
                x['blind_pick']=x['key']==ballot['pick']
                if not ballot['pick']:x['risk'].append('同分复评弃稿')
        items.extend(group)
        if any(eligible(x) and not x['risk'] for x in items):break
    candidates=[x for x in items if eligible(x)]
    chosen=max(candidates,key=priority,default=None)
    risks=list(chosen['risk']) if chosen else ['无合格原稿']
    if chosen:
        if chosen['round']>=2:risks.append('多轮补抽')
        if any(x['score']['total']>=chosen['score']['total']+8 and x['hard'] and
               any('角色' in err or '物主' in err for err in x['hard']) for x in items):risks.append('判分与事实冲突')
        reason='规则及否决过滤后优先无风险稿，再按六项总分'
        if chosen['blind_pick']:reason+='，同分采用独立盲选'
        if chosen['round']:reason+=f"，第{chosen['round']}轮补抽"
        if risks:reason+='，需作者复核'
    else:reason='连续三轮未过硬门槛，不填补'
    return dict(id=slot,pick=chosen['key'] if chosen else None,text=chosen['text'] if chosen else '',
        reason=reason,risks=risks,state='pending' if risks else 'auto_selected',candidates=items,ballots=ballots)
def simulate(rt,s,index):
    opening=None;slots=[]
    for b in [None]+s['branches']:
        row=decide(rt,index,s,b,opening);slots.append(row)
        if not row['pick']:
            if b is None:break
            continue
        index.add(row['id'],row['text'])
        if not b:opening=dict(key=row['pick'],slot=row['id'],text=row['text'])
    return dict(id=s['id'],scene_hash=digest(s),slots=slots,complete=len(slots)==4 and all(x['pick'] for x in slots))
def checkpoint_file(s):return PRIVATE/'stories'/(s['id']+'.json')
def restore(s,index):
    data=read(checkpoint_file(s));need(data['scene_hash']==digest(s),s['id'])
    for x in data['slots']:
        for z in x['candidates']:
            r=record('raw',z['key'])
            need(r['output']==z['text'] and r['job']['parent']==z['parent'],z['key'])
        if x['pick']:index.add(x['id'],x['text'])
    return data
def preflight(scenes,rt):
    import draft
    with Runtime(offline=True) as cold:
        other=Index()
        data=[simulate(cold,s,other) for s in scenes[:5]]
        need(cold.count==0 and all(d==read(checkpoint_file(s)) for s,d in zip(scenes,data)),'cold replay')
    jobs=[z for d in data for x in d['slots'] for z in x['candidates']]
    traces=[record('raw',z['key'])['job']['retrieval'] for z in jobs]
    perf=PRIVATE/'perf'
    gpu=draft.vram(perf/(rt.sid+'-gpu.csv')) if rt.sid else {}
    available=psutil.virtual_memory().available//2**20
    result=dict(stories=len(data),selected=sum(bool(x['pick']) for d in data for x in d['slots']),raw=len(jobs),
        scores=sum(bool(z['score']) for z in jobs),cards=sum(bool(t['environment']) for t in traces),
        prompts_with_examples=sum(bool(t['dialogue']) for t in traces),replay_equal=True,replay_requests=0,
        gpu=gpu,available_mib=available,provenance=True,session=rt.sid)
    need(result['scores']==len(jobs) and result['cards'] and result['prompts_with_examples']==len(jobs),'sample')
    need(available>2048 and (not rt.sid or rt.summary['layers']==0 or (gpu['samples'] and gpu['max_mib']<rt.summary['free_start_mib']+gpu['first_mib'])),'memory')
    save(RUN/'pilot.json',result);event('pilot',**result)
def main(through,pilot):
    scenes=plan()
    need(len(scenes)==125,'incomplete plan')
    similar=inspect_plan(scenes)
    freeze(RUN/'plan.json',scenes);freeze(RUN/'scope.json',SCOPE);freeze(RUN/'history.json',history()[2])
    freeze(RUN/'topics.json',similar)
    with Runtime(offline=True) as cold:
        need(calibrate(cold)==read(RUN/'calibration.json'),'calibration')
        need(calibrate_ties(cold)==read(RUN/'tiecal.json'),'tie calibration')
    index=Index();done=[];errors=[]
    with Runtime('prod') as rt:
        for i,s in enumerate(scenes[:5 if pilot else 25*through],1):
            if (ROOT/'PAUSE').exists():
                event('pause',before=s['id']);return
            path=checkpoint_file(s)
            if path.exists():story=restore(s,index)
            else:
                try:
                    story=simulate(rt,s,index);freeze(path,story)
                    event('story',id=s['id'],complete=story['complete'],drafts=sum(len(x['candidates']) for x in story['slots']),
                        pending=sum(bool(x['risks']) for x in story['slots']))
                except Exception as e:
                    event('exception',id=s['id'],error=str(e),trace=traceback.format_exc()[-1400:])
                    errors.append(s['id']);story=None
                    index=Index()
                    for t in scenes[:i-1]:
                        if checkpoint_file(t).exists():restore(t,index)
                    if len(errors)>=3 and errors[-3:]==[t['id'] for t in scenes[i-3:i]]:raise
            if story:
                done.append(story)
                if not story['complete']:errors.append(s['id'])
            if i==5 and not (RUN/'pilot.json').exists():
                need(len(done)==5,'pilot service or input failure')
                preflight(scenes,rt)
            if i%25==0:
                save(PRIVATE/f'checkpoint-{i//25:02}.json',dict(through=i,stories=done,errors=errors,hash=digest(done)))
                event('batch',through=i,completed=len(done),errors=errors)
    event('finished',stories=len(done),errors=errors)
if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--through',type=int,choices=range(1,6),default=5)
    parser.add_argument('--pilot',action='store_true')
    args=parser.parse_args()
    main(args.through,args.pilot)
