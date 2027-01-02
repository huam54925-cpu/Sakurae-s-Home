"""Read-only validator. No updates to the book, training permissions or author history."""
from common import *
from rules import glyphs, compact, Index
import collections, argparse
ALLOWED={'auto_selected','pending','author_reviewed','author_modified','rejected'}
def validate_feedback(d,r):
    need(r['schema']=='pink.phase3.feedback.v1' and d['fingerprint']==r['fingerprint'] and d['sample']==r['sample'],'wrong book')
    need(r['train_allowed'] is r['rag_allowed'] is False,'permissions')
    dec=r['decisions'];allslots={x['id']:x for s in d['stories'] for x in s['slots']}
    need(isinstance(dec,dict) and dec.keys()<=allslots.keys() and r['states'].keys()==allslots.keys(),'scope')
    choices=[];warnings=[];idx=Index()
    for s in d['stories']:
        opening=s['slots'][0]
        active=dec.get(opening['id'],opening)
        for i,x in enumerate(s['slots']):
            key=x['id'];v=dec.get(key,dict(state=x['state'],key=x['pick'],text=x['text'],note=''))
            state=v['state'];text=v['text']
            need(state in ALLOWED and state==r['states'][key],key+' state')
            need(isinstance(text,str) and 0<len(text.strip())<=60 and not any(c in text for c in '<>\r\n'),key)
            need(isinstance(v['note'],str) and len(v['note'])<=1200,key+' notes')
            z=next((a for a in x['candidates'] if a['key']==v['key']),None)
            need(z,key+' source')
            if state=='author_reviewed':
                need(text==z['text'] and not z['hard'] and not z['score']['veto'] and z['score']['grade']!='C',key+' blocked')
            elif state=='author_modified':need(text!=z['text'],key+' identical edit')
            elif state=='auto_selected':need(x['state']==state and z['key']==x['pick'] and text==x['text'],key+' altered default')
            if i and active['text']!=opening['text'] and state not in ('pending','rejected'):
                need(v.get('parentText')==active['text'] and state.startswith('author_'),key+' stale opening')
            if i and active['state']=='rejected' and state not in ('pending','rejected'):warnings.append([key,'开场已退回'])
            if state!='rejected':
                if glyphs(text):warnings.append([key,'缺字 '+glyphs(text)])
                if idx.matches(text):warnings.append([key,'可能重复'])
                idx.add(key,text)
            if key in dec:choices.append(dict(id=key,**v))
    return dict(fingerprint=r['fingerprint'],states=dict(collections.Counter(r['states'].values())),warnings=warnings,
                decisions=choices,train_allowed=False,rag_allowed=False)
if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('file',type=Path);ap.add_argument('--save-private',action='store_true')
    a=ap.parse_args()
    result=validate_feedback(read(RUN/'reader.json'),read(a.file))
    if a.save_private:freeze(PRIVATE/'feedback'/(digest(result)+'.json'),result)
    print('状态',result['states'],'复核',result['warnings'],'训练许可',result['train_allowed'])
