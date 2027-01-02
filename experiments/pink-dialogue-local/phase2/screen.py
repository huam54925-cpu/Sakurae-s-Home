"""Phase two. Manual story review + automatic integrity checks. No learning or permission changes."""
from design import *
import sys,csv,re,collections
from difflib import SequenceMatcher
# Original story group suffixes in a frozen legacy snapshot. Withhold whole topics at risk of overlap.
REVIEW={
'control':'hm025 hm080 mcl005 xl056 cloud days_kettle days_pocket photo rose_pockets rose_steam lake_photo house_film house_paint house_sofaside',
'world':'mt_wish_01 trip who days_soapdish rose_washday lake_card house_post',
'state':'xl035 faces days_duck days_towel rose_comb rose_echo lake_almanac_5 lake_picnic rose_fringe',
'voice':'praise tiny tired quiz',
'context':'names style sunlight mirror moon 伸个懒腰 比个耶吧 给我加加油'
}
REASONS={'control':'主题与试题、已知纠偏题或检索示范接近，全组留出复核',
 'world':'另有社会、空间或其他对象，待查世界范围','state':'多步动作跳转、题面缺依据或往事来源待核',
 'voice':'说教、泛化、长度或重复应答待核','context':'可能依赖界面状态、缺完整前文或动作语境'}
FLAGS={'leaf_c':'可示范逗趣，直接训练夸张分寸待核','ribbon_c':'受夸后反应泛化，暂缓训练','bear_c':'未直接接住夸奖','fold_a':'多个不确定词连用','fold_c':'不完美的模样偏书面',
'kite_c':'加翅膀偏离纸筒功能','cloud_b':'耳朵和整只物件混淆','echo_b':'陪伴性套话','echo_c':'顶嘴和偷看跳接',
'warm_a':'未确认碰过对方手，先核冷热','pulloff_b':'把保暖理由转成喜好','bridge_a':'等待回应与绕圈关系待核',
'sheet_b':'口语重复','film_a':'比喻有两层','film_c':'没接住暂停归属'}
def compact(s):return re.sub(r'\W+','',s)
def main(oldfile):
    need(hashlib.sha256(oldfile.read_bytes()).hexdigest()=='03aece17183558eecdae9a131d29a993d54e9b5fe3f88455c9256ddfa8a12095','legacy source mismatch')
    allrows=read(oldfile)['examples']
    ids={r['id'] for r in csv.DictReader((BASE/'legacy/screening.tsv').open(encoding='utf-8'),delimiter='\t') if r['分类']=='初筛候选'}
    old=[r for r in allrows if r['id'] in ids]
    need(len(old)==len(ids)==465 and len(SFT)==49 and set(FLAGS)<=SFT.keys(),'inputs')
    need(all(r['split']=='train' for r in old),'legacy split')
    reserved={r['group'] for r in allrows if r['split']!='train'}
    reg=lines(BASE/'data/regression.jsonl')
    hold={r['group_id'] for r in reg}
    need(len(reg)==30 and len(hold)==10 and len(lines(BASE/'data/edit_pairs_holdout.jsonl'))==4,'regression')
    blocked={g:code for code,groups in REVIEW.items() for g in groups.split()}
    official_groups={r['group'] for r in old}
    need(not (set(blocked)-{g.split('/')[-1] for g in official_groups}),'review list')
    ref=[r['selected_text'] for r in REV.values() if r['group_id'] in hold]+[r['correction'] for r in reg if r['correction']]
    ref.extend(r['output'] for r in lines(BASE/'comparison/drafts.jsonl') if r['output'])
    ref.extend(r['text'] for r in (read(f) for f in (RUN/'raw').glob('*.json')) if r['text'])
    ref=[compact(x) for x in ref]
    def close(a):
        a=compact(a)
        if a in ref:return True
        return any(abs(len(a)-len(v))<=3 and len(a)>=9 and len(set(a)&set(v))>=6 and
            SequenceMatcher(None,a,v,autojunk=False).ratio()>=.90 for v in ref)
    blocked_groups={r['group'] for r in old if close(r['answer'])}
    counts=collections.Counter(compact(r['prompt']) for r in old)
    pending=[];decisions=[];targets=set()
    def note(source,k,group,reason,messages):
        if not reason and close(messages[1]['content']):reason='近似留出集答案'
        if not reason and compact(messages[1]['content']) in targets:reason='目标文本重复'
        action='hold' if reason else 'pending'
        row=dict(id=k,source=source,group_id=group,decision=action,reason=reason or '待作者逐条授权',
            train_allowed=False,rag_allowed=False,author_approved_for_training=False)
        decisions.append(row)
        if not reason:
            targets.add(compact(messages[1]['content']))
            pending.append(dict(**row,split='pending_author_review',messages=messages))
    for k,r in SFT.items():
        need(r['group_id'] not in hold and not r['train_allowed'] and REV[k]['review']=='keep',k)
        note('pilot',k,'pilot/'+r['group_id'],FLAGS.get(k),r['messages'])
    for r in old:
        g=r['group'];name=g.split('/')[-1]
        reason=None
        if g in reserved or g in blocked_groups:reason='旧留出集或答案重复，整组暂缓'
        elif g.startswith('builtin/'):reason='内置初集已有示范用途，全组隔离'
        elif name in blocked:reason=REASONS[blocked[name]]
        elif '小粉：' not in r['prompt'] or '玩家选择「' not in r['prompt']:reason='独立开场或只有按钮，非续句'
        elif counts[compact(r['prompt'])]>1:reason='同一输入多个答案，暂不选优'
        elif not (5<=len(r['answer'])<=28) or re.search(r'物业|送餐|邻居|外卖|快递|群聊|窗外的人|闹钟|我帮你|[（）\n]',r['answer']):reason='长度、语境或动作需复查'
        user=r['prompt'].replace('玩家选择「','玩家选择的按钮（仅表意图）「')
        note('legacy',r['id'],'legacy/'+g,reason,[dict(role='user',content=user),dict(role='assistant',content=r['answer'])])
    need(len(decisions)==514 and all(not x['train_allowed'] for x in pending),'decision count')
    need(len({x['id'] for x in decisions})==514,'duplicate id')
    private=ROOT/'private';private.mkdir(exist_ok=True)
    for label,data in [('pending',pending),('decisions',decisions)]:
        (private/(label+'.jsonl')).write_bytes(''.join(json.dumps(r,ensure_ascii=False)+'\n' for r in data).encode())
    summary=dict(reviewed=len(decisions),legacy_groups=len(official_groups),held_regression_groups=sorted(hold),
      pending_by_origin=dict(collections.Counter(r['source'] for r in pending)),pending_groups=len(set(r['group_id'] for r in pending)),
      counts_by_reason=dict(collections.Counter(r['reason'] for r in decisions)),active_train=0,active_dpo=0,
      excluded_phase2=100,processed_input_hash=digest(decisions),snapshot_hash=digest(pending))
    save(RUN/'screen.json',summary);print(json.dumps(summary,ensure_ascii=False))
if __name__=='__main__':main(Path(sys.argv[1]))
