"""Bounded correction after a diagnostic review. Preserve all original picks and raw output."""
from produce import *
from copy import deepcopy
from secondary import verify_late
def findings():
    data={}
    for line in (ROOT/'issues.txt').read_text('utf8').splitlines():
        if not line or line.startswith('#'):continue
        k,ids,reason=line.split('|')
        slot='ph3_'+k[:3]+'_'+k[3:]
        need(re.fullmatch(r'\d{3}[oabc]',k) and slot not in data and reason,line)
        data[slot]=(set(int(i) for i in ids.split(',') if i),reason)
    return data
def audit(rt,s,b,base,op,idx,flags):
    """The original selected value is stable until excluded. New work is capped at round three."""
    slot=base['id'];x=deepcopy(base);x['initial_pick']=x['pick']
    veto,why=flags.get(slot,(set(),''))
    items=x['candidates'];oldparent=items[0]['parent']
    newparent=op['key'] if op else None
    changed=oldparent!=newparent
    opener=op['text'] if op else ''
    need(not op or newparent,slot)
    def recheck(z):
        checks=idx.check(s,b,z['text'],opener)
        checks['hard']+=constraints(s,b,z['text'])+verify_late(s,b,z['text'])
        z['final_check']=checks
        if z['n'] in veto or re.search(r'(?:好不好|行不行|对不对|可以吗|要不要|是不是|吗|可不可以|怎么样)[。]$',z['text']):
            if why.startswith('!') or (z['n'] not in veto):
                z['hard'].append('复核拦截 '+(why if z['n'] in veto else '疑问句标点'))
            z['exclude']=why or '句末疑问词配句号'
        if checks['hard']:z['hard']=list(dict.fromkeys(z['hard']+checks['hard']))
        if checks['matches'] and not checks['hard'] and '相似待核' not in z['risk']:z['risk'].append('相似待核')
    for z in items:recheck(z)
    def new_score(z,q):
        z['score']=q
        z['risk']=sorted(set(q['tags'])&{'漏答','存疑','病句','违和','生硬','老套'})
        z['risk']+=[w for w in z['warnings'] if w not in ('偏长','相同开头','相同结尾')]
        if q['grade']=='B':z['risk'].append('B级')
        z['blind_pick']=False
    if changed:
        # Original vetoes remain binding. Every surviving child is checked against the actual new opening.
        viable=[z for z in items if eligible(z) and 'exclude' not in z]
        for j in range(0,len(viable),3):
            group=viable[j:j+3]
            scores=score(rt,slot+'-parent-'+str(j),s,b,opener,group)
            for z in group:
                z['before_recheck']=z['score'];new_score(z,scores[z['key']])
                z['checked_parent']=newparent
    def valid(z):return eligible(z) and 'exclude' not in z
    def safe(z):return valid(z) and not z['risk']
    original=next((z for z in items if z['key']==x['pick']),None)
    fix=not original or not valid(original) or changed
    if not fix:
        choice=original
    else:
        last=max(z['round'] for z in items)
        for turn in range(last+1,4):
            if any(safe(z) for z in items):break
            hint=correction(s,b,items,turn)+'\n专门纠正：'+(why.lstrip('!?') or '严格按开场事实接话，不默认对方已经行动，问句须用问号。')
            hint+=' 禁用好像、仿佛。禁止用那、好吧、嗯、是吗、你看开头。简短自然，疑问句必须用问号。'
            group=[]
            for _ in range(2):
                n=len(items)+len(group)+1
                job=make(s,b,n,op,repair=hint);r=rt.ask(job)
                text=r['output']
                checks=idx.check(s,b,text,opener)
                if r['finish']!='stop' or r['usage']['total_tokens']>=ENGINE['ctx']:checks['hard'].append('截断')
                if any(compact(y['text'])==compact(text) for y in items+group):checks['hard'].append('同题重复')
                group.append(dict(key=r['key'],text=text,parent=newparent,round=turn,repair=hint,n=n,**checks))
            values=score(rt,slot+'-fix'+str(turn),s,b,opener,group)
            for z in group:
                new_score(z,values[z['key']]);recheck(z)
            items.extend(group)
        choice=max((z for z in items if valid(z)),key=priority,default=None)
        if not choice and original and eligible(original) and not why.startswith('!'):
            choice=original
        x['pick']=choice['key'] if choice else None
        x['text']=choice['text'] if choice else ''
        x['reason']='复查后按硬性规则、风险、六项总分重选。'+(why.lstrip('!?') or '按最终开场或格式复查')
        x['risks']=list(choice['risk']) if choice else ['缺少合格候选']
        if choice and choice['round']>=2:x['risks'].append('多轮补抽')
        if choice and 'exclude' in choice:x['risks'].append('补抽到限，仍有疑问')
    if why.startswith('?'):x['risks'].append(why[1:])
    if choice:
        need(eligible(choice),slot)
        idx.add(slot,choice['text'])
    x.update(state='pending' if x['risks'] else 'auto_selected',review_note=why.lstrip('!?'),
        parent=newparent,parent_changed=changed)
    return x

def refine(rt,scenes,source,flags):
    idx=Index();result=[]
    for s,base in zip(scenes,source,strict=True):
        if base['id']!=s['id']:
            need(not base['complete'] and s['id'].startswith('ph3_r'),'invalid substitution')
            # Reuse requests if available. The replacement must start from an independent opening.
            other=Index()
            for story in result:
                for x in story['slots']:
                    if x['pick']:other.add(x['id'],x['text'])
            failed=base['id']
            base=simulate(rt,s,other)
            if not rt.offline:
                save(PRIVATE/'reserve'/(s['id']+'.json'),base)
                event('replacement',failed=failed,used=s['id'],complete=base['complete'])
        op=None;slots=[]
        for i,b in enumerate([None]+s['branches']):
            if i>=len(base['slots']):
                # A previously blocked opening must first be resolved.
                row=decide(rt,idx,s,b,op)
                row.update(initial_pick=None,review_note='原开场未通过，选定后首次生成分支',parent=op['key'],parent_changed=False)
            else:
                row=audit(rt,s,b,base['slots'][i],op,idx,flags)
            slots.append(row)
            if i==0:
                if not row['pick']:break
                op=dict(key=row['pick'],slot=row['id'],text=row['text'])
        story=dict(**s,slots=slots,complete=len(slots)==4 and all(x['pick'] for x in slots))
        result.append(story)
        if not rt.offline:
            save(PRIVATE/'rechecked'/(s['id']+'.json'),story)
            if not story['complete']:event('blocked',id=s['id'])
    return result

def inputs():
    scenes=plan()
    replacement=plan(True)
    inspect_plan(replacement)
    return replacement,[read(checkpoint_file(s)) for s in scenes],findings()
if __name__=='__main__':
    with Runtime('fix') as rt:
        result=refine(rt,*inputs())
        event('refined',stories=len(result),complete=sum(s['complete'] for s in result),pending=sum(x['state']=='pending' for s in result for x in s['slots']))
        save(RUN/'refined.json',result)
