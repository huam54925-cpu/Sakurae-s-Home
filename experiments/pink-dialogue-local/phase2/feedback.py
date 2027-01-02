"""Read author responses offline. No conversion to training data, no persistent writes."""
import sys
from design import *
def audit(p):
    form=read(p);src=read(RUN/'review.json')
    need(form['schema']=='pink.phase2.preferences.v1' and form['dataset_sha256']==src['fingerprint']==digest(src['stories']),'wrong edition')
    need(all(form[x] is False for x in ('train_allowed','automatic_training','rag_allowed')),'unexpected permissions')
    counts=collections.Counter();votes=collections.Counter()
    viewed=0;first_seen=0;stale=0;unconfirmed=0
    slots=[(s,x,i) for s in src['stories'] for i,x in enumerate(s['slots'])]
    for (s,x,i),r in zip(slots,form['records'],strict=True):
        b=s['branches'][i-1] if i else {}
        need(r['id']==x['id'] and r['initial_key']==x['pick'] and r['scene']==s['id'] and
             r['original_opening']==s['slots'][0]['text'] and r['player']==b.get('player') and
             r['button']==b.get('label') and r['train_allowed'] is False,x['id'])
        texts={t['key']:t['text'] for t in x['candidates']}
        shown=set(r['shown_keys']);need(shown<=texts.keys(),x['id'])
        action=r['action'];need(action in {'unreviewed','edit','reject','keep'},x['id'])
        if action!='unreviewed':
            need(r['source_key'] in shown and r['source_text']==texts[r['source_key']],x['id'])
        if action=='keep':need(r['decision_text']==r['source_text'],x['id'])
        if action=='edit':
            text=r['decision_text']
            need(isinstance(text,str) and text.strip() and text!=r['source_text'],x['id'])
            if text.startswith(('她应该','建议','旁白','（','(')) or '\n' in text:unconfirmed+=1
        if action in ('reject','unreviewed'):need(r['decision_text'] is None,x['id'])
        if i==0:
            anchor=r['decision_text'] or x['text']
            rejected=action=='reject'
        need(anchor==r['review_opening'] and rejected==r['opening_rejected'],x['id'])
        stale+=bool(r['review_required'] or i and rejected and action!='unreviewed')
        counts[action]+=1
        viewed+=len(shown)>1
    for s,d in zip(src['stories'],form['duels'],strict=True):
        p=s['pair'];order=[a['key'] for a in p['options']]
        need(d['order']==order and d['id']==p['id'],d['id'])
        v=d['vote'];need(v in ('unreviewed','left','right','neither','tie'),d['id'])
        expected=order[0 if v=='left' else 1] if v in ('left','right') else None
        need(d['choice_key']==expected,d['id'])
        if expected:
            win,lose=record(expected),record(next(k for k in order if k!=expected))
            need(win['slot']==lose['slot']==d['id'] and win['parent']==lose['parent'] and win['seed']==lose['seed'],d['id'])
            votes[win['arm']]+=1
        else:votes[v]+=1
        first_seen+=int(v!='unreviewed' and d['trial_seen_before_vote'] is True)
    return dict(reviews=dict(counts),multiple_candidates_shown=viewed,branch_recheck=stale,
        suspicious_edits=unconfirmed,blind_votes=dict(votes),trial_shown_before_vote=first_seen,
        active_training=0,active_dpo=0)
if __name__=='__main__':print(json.dumps(audit(Path(sys.argv[1])),ensure_ascii=False,indent=2))
