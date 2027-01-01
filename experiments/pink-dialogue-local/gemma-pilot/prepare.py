"""Build draft-only review tables, with story-level separation. No training, no networking."""
import collections, hashlib, json, re, sys
from pathlib import Path
from style import chat,style_for,PLANS
from second_pass import guided
BASE=Path(__file__).resolve().parent
OUT=BASE/'data'
def read(path):return json.loads((BASE/path).read_text(encoding='utf-8-sig'))
def lines(path):return [json.loads(l) for l in (BASE/path).read_text('utf-8-sig').splitlines() if l.strip()]
def digest(obj):return hashlib.sha256(json.dumps(obj,ensure_ascii=False,sort_keys=True).encode()).hexdigest()
def require(ok,reason):
    if not ok:raise ValueError(reason)
def store(name,records,check):
    path=OUT/name
    if check:
        require(records==(lines(path) if name.endswith('jsonl') else read(path)),name+' mismatch')
        return
    txt=''.join(json.dumps(r,ensure_ascii=False)+'\n' for r in records) if name.endswith('jsonl') else json.dumps(records,ensure_ascii=False,indent=2)+'\n'
    path.write_text(txt,encoding='utf8')
TEST=set('sketch mug socks clock biscuit heart piece wind seed'.split())
REG=TEST|{'sky'}
REWRITES={'sky_a','biscuit_a','biscuit_b','heart_c'}
SOFT={
 'leaf_a':'热不等于着急，后半句偏通用','bookmark_c':'过长且重复求确认','photo_a':'甜度与距离待定',
 'curtain_c':'通用陪伴尾句','steps_c':'重复坐着歇着陪着','mug_c':'通用收尾','pulloff_c':'关心没有落到玩家身上',
 'film_b':'休息套话可简化','biscuit_c':'厚道偏客气','yarn_b':'搭配生硬','curtain_a':'两个着连用',
 'sheet_a':'已提出帮助，反问多余','sheet_c':'让手酸的人整天不动反应过度','steps_b':'夸奖回应过于郑重',
 'path_c':'刚答应休息又劝慢走','stones_b':'还没有扔第一颗','petal_a':'玩家已经猜过',
 'petal_b':'拿掉会看到答案，猜不出的表述含混','rail_a':'自然一点的意思略含混','ribbon_b':'泛泛接梗',
 'map_b':'双方都想绕湖，语气却像在迁就','socks_b':'夸奖回应生硬','sketch_c':'比喻难懂',
 'piece_a':'输家说反。角色心中本该赢，棋局实际输了一分。','clock_c':'摆件已停，留意时态',
 'wind_a':'外套没有场景依据','seed_a':'数到三与从三倒数混用','seed_b':'只看蒲公英，没有人吹',
 'mug_b':'想闻味道并未回应是否暖手'}
def row_base(r):
    return dict(id=r['id'],group_id=r['group_id'],train_allowed=False,rag_allowed=False,review_status='candidate')
def candidate(r):
    if r['review']=='keep':return r['selected_text']
    if r['review']=='revise':return r.get('rewrite','')
    return ''
def verify_rendered(index):
    for name in ['polish','guided']:
        log=lines(name+'.jsonl')
        cfg=read(name+'_settings.json')
        require(len(log)==24 and cfg['adapter'] is None and cfg['model'].startswith('gemma4/'),'wrong run')
        expected={(k,93071+i+j*100003) for i,k in enumerate(PLANS) for j in range(2)}
        require({(x['id'],x['seed']) for x in log}==expected,'seed mismatch')
        for p in log:
            r=index[p['id']]
            msg=chat(r,True) if name=='polish' else guided(r)
            require(p['finish']=='stop' and p['text'].strip() and not p['train_allowed'],'invalid draft')
            require(digest(dict(cfg['sampling'],messages=msg,seed=p['seed']))==p['input_hash'],'different prompt '+r['id'])
def main(check=False):
    if not check:OUT.mkdir(exist_ok=True)
    records=lines('reviews.jsonl')
    idx={r['id']:r for r in records}
    require(len(records)==len(idx)==102 and collections.Counter(x['group_id'] for x in records)=={k:3 for k in set(x['group_id'] for x in records)} and len({x['group_id'] for x in records})==34,'branch count')
    require({r['group_id'] for r in records if r['split']=='test'}==TEST,'test boundary')
    require({k for k,r in idx.items() if r['rewrite']}==REWRITES,'rewrite list')
    require({k for k,r in idx.items() if r['review']=='revise'}==REWRITES|{'piece_b'},'revision list')
    verify_rendered(idx)
    sft=[];pairs=[];reg=[];defer=[];tags=[]
    for r in records:
        k=r['id'];g=r['group_id'];row=row_base(r)
        require(k.startswith(g+'_') and r['selected_text'].strip() and not r['saw_alternative'] and not r['train_allowed'],'unexpected review')
        goal=candidate(r)
        require(not re.search('她应该|旁白|[()（）]',goal),'director text: '+k)
        signals=[]
        if k in SOFT:signals.append(SOFT[k])
        if not r['opening_matches']:signals.append('选中句从同情境的早版开场重配，先分开复核')
        if len(goal)>28:signals.append('超过本次润色软上限')
        if k=='piece_b':signals.append('改稿是导演说明。备注中的第一人称台词待单独确认。')
        messages=chat(r)
        held=g in REG
        if held:
            reg.append(dict(**row,split='regression',messages=messages,rule=r['rule'] or SOFT.get(k) or ('不改变当前角色和物件归属，回应玩家的'+r['emotion']+'分支。'),
                correction=goal if k in REWRITES else None,notes=signals))
        elif goal and not signals:
            sft.append(dict(**row,split='sft_candidate',messages=messages+[dict(role='assistant',content=goal)],origin='author_rewrite' if r['rewrite'] else 'kept_local_line'))
        else:
            defer.append(dict(**row,reasons=signals or ['无可用目标'],source='reviews.jsonl'))
        if k in REWRITES:
            require(goal.strip() and goal!=r['selected_text'],'empty/identical pair')
            pairs.append(dict(**row,split='regression',prompt=messages,chosen=goal,rejected=r['selected_text'],
                evidence='explicit_author_edit',use_for_dpo=False))
        tags.append(dict(**row,technique=style_for(r),emotion=r['emotion'],source='editor_annotation',flag=signals,original_note_present=r['has_user_note']))
    require(len(reg)==30 and len(pairs)==4 and len(sft)+len(reg)+len(defer)==102,'split count')
    require({r['group_id'] for r in sft}.isdisjoint(REG),'scene leakage')
    require(not candidate(idx['piece_b']) and idx['piece_b']['note_candidate'].startswith('才'),'director separation')
    stats=dict(scenes=34,branches=102,keep=97,revise=5,empty_alternative=sum(not r['has_alternative'] for r in records),
        viewed_alternatives=sum(r['saw_alternative'] for r in records),sft_candidates=len(sft),deferred=len(defer),regression=len(reg),rewritten_pairs=len(pairs),active_dpo=0,
        automatic_training=False,trained=False,edited_text_in_game=sorted(REWRITES))
    for name,data in [('sft_candidates.jsonl',sft),('edit_pairs_holdout.jsonl',pairs),('regression.jsonl',reg),('deferred.jsonl',defer),('editor_tags.jsonl',tags),('counts.json',stats)]:
        store(name,data,check)
    print(json.dumps(stats,ensure_ascii=False))
if __name__=='__main__':main('--check' in sys.argv)
