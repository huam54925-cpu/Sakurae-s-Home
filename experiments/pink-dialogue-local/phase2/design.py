"""Offline, scope-limited retrieval and deterministic job construction for batch 2."""
import json,hashlib,collections
from pathlib import Path

ROOT=Path(__file__).resolve().parent
BASE=ROOT.parent/'gemma-pilot'
RUN=ROOT/'run'
def read(path):return json.loads(path.read_text('utf-8-sig'))
def lines(path):return [json.loads(l) for l in path.read_text('utf-8-sig').splitlines() if l.strip()]
def digest(x):return hashlib.sha256(json.dumps(x,sort_keys=True,ensure_ascii=False).encode()).hexdigest()
def need(ok,why):
    if not ok:raise ValueError(why)
def save(p,x):
    p.parent.mkdir(parents=True,exist_ok=True)
    raw=(json.dumps(x,ensure_ascii=False,indent=2)+'\n').encode()
    tmp=p.with_suffix(p.suffix+'.part')
    tmp.write_bytes(raw)
    tmp.replace(p)
def freeze(p,x):
    if p.exists():need(read(p)==x,str(p)+' already frozen with different input')
    else:save(p,x)
def rows(path):
    return [l.split('|') for l in (ROOT/path).read_text('utf8').splitlines() if l and not l.startswith('#')]
def table():
    choices={k:t for k,*t in rows('choices.txt')}
    result=[]
    for i,parts in enumerate(rows('scenes.txt')):
        theme,sid,title,place,time,loc,tags,beat,facts,want,cue,tone,mem=parts
        b=[]
        for a,v in zip('abc',choices[sid],strict=True):
            label,player,intent,guide=v.split('/')
            need(0<len(label)<=8 and player.strip(),sid)
            b.append(dict(id=sid+'_'+a,label=label,player=player,intent=intent,guide=guide,control='abc'[i%3]==a))
        need(len({m['label'] for m in b})==len({m['player'] for m in b})==3,sid)
        result.append(dict(theme=int(theme),id=sid,title=title,place=place,time=time,location=loc,state=tags.split(),
           beat=beat,facts=facts,want=want,cue=cue,tone=tone,memory=None if mem=='-' else mem,branches=b))
    need(len(choices)==len(set(r['id'] for r in result))==len(result)==25,'25 scenes')
    need(collections.Counter(s['theme'] for s in result)=={1:5,2:4,3:4,4:4,5:4,6:4},'distribution')
    return result
SCENES=table()
ENGINE=read(BASE/'pilot.json')['engine']
REV={r['id']:r for r in lines(BASE/'reviews.jsonl')}
SFT={r['id']:r for r in lines(BASE/'data/sft_candidates.jsonl')}
CARDS=lines(BASE/'rag/cards.jsonl')
# Independent, single-experiment permission. Never rewrite catalog or training flags.
EXAMPLES=set('leaf_b leaf_c bear_a bear_b fold_b bookmark_a map_a map_c kite_a kite_b cloud_a cloud_c ribbon_a puzzle_a puzzle_b puzzle_c echo_a curtain_b path_a path_b warm_b warm_c photo_b photo_c yarn_a yarn_c pulloff_a bridge_b bridge_c stones_a stones_c rail_b rail_c steps_a petal_c'.split())
FIXED=read(BASE.parent/'examples.json')
HOLD={'a_b01_03':'窗景仅核过题录，明暗构图待查','a_b01_10':'馆藏图层次未实看','a_b01_11':'图录不支持具体鸟居与石阶方位'}
def scope():
    need(len(CARDS)==len({c['id'] for c in CARDS})==20,'catalog changed')
    review=[]
    for c in CARDS:
        need(c['status']=='draft' and c['split']=='unassigned' and
             all(c[k] is False for k in ('rag_allowed','author_approved','train_allowed')),c['id'])
        typ=c['type']
        role='context' if typ!='atmosphere' else 'eligible'
        reason={'world':'仅入固定边界，不推断地图和往事','character':'仅选行为约束，夸奖归属按编辑要求处理','atmosphere':'仅用 sensory，必须满足全部场景条件，禁用条件优先'}[typ]
        if c['id'] in HOLD:reason=HOLD[c['id']];role='hold'
        review.append(dict(id=c['id'],role=role,reason=reason,digest=digest(c)))
    need(EXAMPLES<=SFT.keys(),'not a candidate')
    for key in EXAMPLES:
        r=REV[key]
        need(r['review']=='keep' and not r['rewrite'] and r['opening_matches'] and
             r['split']!='test' and not r['train_allowed'] and not r['rag_allowed'] and
             SFT[key]['messages'][-1]['content']==r['selected_text'],key)
    return dict(batch='phase2-offline-only',train_allowed=False,permanent_rag=False,
                cards=review,eligible_examples=sorted(EXAMPLES),skipped_examples=sorted(SFT.keys()-EXAMPLES),
                base_hash=digest([CARDS,REV,SFT,FIXED]),memory_scope='only same scene when explicit')
SCOPE=scope()
ATM=[c for c,r in zip(CARDS,SCOPE['cards']) if r['role']=='eligible']
SIM=[set(x.split()) for x in ['share accept offer agree near','decline limit decline_guest','ask taste recall','tease play challenge praise','image tease wait','stop care rest leave quiet','quiet wait near','limit accept try','decline ask challenge','care agree','try play','praise share']]
def retrieve(s,b,arm):
    intent=b['intent'] if b else s['tone']
    q=b['player'] if b else s['cue']
    state=set(s['state'])
    if any(t in q for t in ('回屋','回去','回家','先走','不坐')):state.add('离开')
    traces=[]
    if arm=='B':
        for c in ATM:
            g=c['gate']
            if g['place']!=s['location']:continue
            reason='ok'
            if set(g['deny'])&state:reason='conflict'
            elif s['time'] not in g['time']:reason='time'
            elif not set(g['need'])<=state:reason='missing'
            traces.append([c['id'],reason])
    card=next((c for c in ATM if [c['id'],'ok'] in traces),None)
    chosen=[];groups=set()
    if arm=='B':
        ranking=[]
        for k in sorted(EXAMPLES):
            r=REV[k]
            if r['group_id']==s['id']:continue
            a=r['intent']
            pts=10 if a==intent else 4 if any({a,intent}<=f for f in SIM) else 0
            if (intent=='care' and k=='map_a' and '冷' not in q and '凉' not in q):pts=0
            if not pts:continue
            overlap=sum(v in q and v in r['player'] for v in ('冷','帮','先','安静','给','猜','自己','歇','看','一会儿','一起'))
            ranking.append((-pts-min(2,overlap),digest([s['id'],q,k]),k))
        for score,_,k in sorted(ranking):
            g=REV[k]['group_id']
            if g not in groups:
                chosen.append([k,-score]);groups.add(g)
            if len(chosen)==2:break
    if not chosen:chosen=[[key,0] for key in FIXED]
    # A sees the same story facts, including necessary local memory, via direct input.
    return dict(mode=arm,intent=intent,environment=card['id'] if card else None,gate_log=traces,
        dialogue=chosen,source='fixed' if chosen[0][0] in FIXED else 'kept',
        memory=s['id']+'_local' if s['memory'] else None,scope='phase2-offline-only')
CORE="""你是小粉，正和熟悉的朋友单独相处。只写你当面说的一句简体中文，约八到二十四字，带句末标点。不写引号、标签、旁白、括号或解释。用我称自己，用你称对方。
像熟人聊天，可以嘴硬、调皮、害羞或安静答应。你有自己的主意。眼前的小事可以带一点想象，不要讲道理。只用现场的人与物，不加旁人、宠物或社区事务。提议还没发生。不要替朋友行动。
示范只参考语气，别搬用里面的物品、经历和用词。当前事实优先。"""
def make(s,b,n,opening=None,arm='B',repair=''):
    sid=s['id']
    slot=b['id'] if b else sid+'_o'
    log=retrieve(s,b,arm)
    examples=[]
    for k,_ in log['dialogue']:
        if k in FIXED:r=FIXED[k];a,p,v=r['opening'],r['choice'],r['answer']
        else:r=REV[k];a,p,v=r['opening'],r['player'],r['selected_text']
        examples.extend([dict(role='user',content='你刚说：'+a+'\n我说：'+p),dict(role='assistant',content=v)])
    context=f"现在，{s['time']}，{s['place']}。{s['beat']}。{s['facts']}"
    if s['memory']:context+='\n本篇共同回忆：'+s['memory']
    if log['environment']:
        c=next(c for c in ATM if c['id']==log['environment'])
        context+='\n可选观察，不能改变现场：'+c['sensory']
    if b:
        need(opening and opening['slot']==sid+'_o',sid)
        context+=f"\n你自己的心思：{s['want']}\n你刚说：{opening['text']}\n我说：{b['player']}\n接话时记住：{b['guide']}。先回应我的话，不要复述。"
        examples[0]['content']=CORE+'\n'+examples[0]['content']
        messages=examples+[dict(role='user',content=context)]
    else:
        refs='\n'.join(m['content'].splitlines()[0] for m in examples if m['role']=='user')
        messages=[dict(role='user',content=CORE+'\n其他场景的开场语气示范：\n'+refs+'\n'+context+'\n这次由你先开口，'+s['cue']+'。只说这一句。')]
    if repair:messages[-1]['content']+='\n再留意：'+repair
    return dict(key=f'{slot}_{arm}{n}',slot=slot,scene=sid,arm=arm,n=n,
        seed=int(digest([slot,n,'pink2'])[:8],16)&0x7fffffff,
        parent=opening['key'] if opening else None,repair=repair,messages=messages,retrieval=log)
def record(key):return read(RUN/'raw'/(key+'.json'))
def selected(slot,picks):return record(slot+'_B'+str(picks[slot]))
def jobs(stage):
    if stage=='open':
        return [make(s,None,n) for s in SCENES for n in (1,2,3)]
    if stage=='reopen':
        hints=read(ROOT/'reopen.json')
        return [make(s,None,n,repair=hints[s['id']]) for s in SCENES if s['id'] in hints for n in (4,5,6)]
    picks=read(ROOT/'openings.json')
    todo=[]
    for i,s in enumerate(SCENES):
        op=selected(s['id']+'_o',picks)
        for b in s['branches']:
            if stage=='reply':
                arms=['B','A'] if b['control'] else ['B']
                if i%2:arms.reverse()
                todo.extend(make(s,b,1,op,arm) for arm in arms)
                todo.append(make(s,b,2,op))
            else:
                requests=read(ROOT/(stage+'.json'))
                if b['id'] in requests:
                    for n,hint in requests[b['id']].items():
                        need(3<=int(n)<=8 and hint,'repair')
                        todo.append(make(s,b,int(n),op,repair=hint))
    return todo
