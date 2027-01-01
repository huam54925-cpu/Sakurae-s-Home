"""Run inside this folder with Python 3.10+. Reads only this snapshot."""
from prepare import BASE,read,lines,require,digest,main as prepare,REWRITES
from pilot_verify import verify as verify_pilot
from collections import Counter
import hashlib,re
def check():
    pilot=read('pilot.json')
    verify_pilot(pilot)
    prepare(check=True)
    keys={x['key']:x['output'] for x in pilot['drafts']}
    selected={s['scene']:s for s in pilot['selected']}
    review={r['id']:r for r in lines('reviews.jsonl')}
    require(len(review)==102 and sum(r['has_alternative'] for r in review.values())==66,'review size')
    for k,v in review.items():
        s=selected[v['group_id']]
        require(keys[s['opening']]==v['opening'] and s[k[-1]]==v['generation_key'] and
                keys[v['generation_key']]==v['selected_text'],'source mismatch '+k)
        require(s['diagnostic']==(v['split']=='test'),'wrong historical split')
    score=lines('data/sft_candidates.jsonl')
    reg=lines('data/regression.jsonl')
    pair=lines('data/edit_pairs_holdout.jsonl')
    require({v['group_id'] for v in score}.isdisjoint(v['group_id'] for v in reg+pair),'shared scene')
    require({v['id'] for v in pair}==REWRITES,'edit pairs')
    require(all(v['chosen'] and v['rejected'] and v['chosen']!=v['rejected'] and not v['use_for_dpo'] for v in pair),'invalid contrast')
    require(all(v['messages'][-1]['role']=='assistant' and not re.search(r'她应该|不打扰你了|我就在这里陪着你|你好好休息',v['messages'][-1]['content']) for v in score),'target hygiene')
    require(all(not v['train_allowed'] and not v['rag_allowed'] for v in reg+pair+score),'incorrect flags')
    trials=[lines(n+'.jsonl') for n in ('polish','guided')]
    settings=[read(n+'_settings.json') for n in ('polish','guided')]
    require(settings[0]['sampling']==settings[1]['sampling'] and settings[0]['digest']==settings[1]['digest']==pilot['engine']['digest'],'decoder drift')
    for a,b in zip(*trials,strict=True):
        require((a['id'],a['style'],a['seed'])==(b['id'],b['style'],b['seed']),'unpaired trial')
    path=BASE/'pink-gemma-1.0.1.json'
    require(hashlib.sha256(path.read_bytes()).hexdigest()=='d5edcefcdd1d952c4dab14812e338b331ef92cb9a9a6bc37c6a724e54ced6ccb','game JSON changed')
    pack=read(path)
    require((pack['packId'],pack['version'],pack['format'])==('pink_gemma_show_01','1.0.1','pink.scene-choices.v1'),'pack version')
    revised=set();ids=set()
    for scene in pack['scenes']:
        k=scene['id'].removeprefix('gs01_')
        require(scene['lines']==[review[k+'_a']['opening']] and len(scene['choices'])==3,'scene '+k)
        require(k not in ids and len({b['label'] for b in scene['choices']})==3,'duplicate scene or label')
        ids.add(k)
        for i,b in enumerate(scene['choices']):
            bid=k+'_'+'abc'[i];r=review[bid]
            require(b['id']=='gs01_'+bid and len(b['label'])<=8 and b['lines']==[r['rewrite'] or r['selected_text']],'answer '+bid)
            if r['rewrite']:revised.add(bid)
    require(len(ids)==27 and revised==REWRITES,'incorrect game patch')
    print('PASS: 250 initial drafts; 102 selections; 48 revisions; no train/holdout scene overlap; game v1.0.1 (27 + 81).')
if __name__=='__main__':check()
