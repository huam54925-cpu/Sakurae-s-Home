"""Independent exception review. Table contains IDs and diagnostic findings only."""
from refine import *
from rules import Index
def corrections(file='review.tsv'):
    result={}
    for line in (ROOT/file).read_text('utf8').splitlines():
        if not line or line.startswith('#'):continue
        k,a,note=line.split('|')
        need(k not in result and (a in ('pending','retry','draw') or a.isdigit()) and note,line)
        result[k]=(a,note)
    return result
def finish(rt,stories,file='review.tsv'):
    flags=corrections(file);idx=Index();used=set()
    result=deepcopy(stories)
    for s in result:
        op=None
        for i,x in enumerate(s['slots']):
            slot=x['id'];k=slot[4:].replace('_','')
            b=s['branches'][i-1] if i else None
            action,note=flags.get(k,('',''))
            if action:used.add(k)
            recalc=op and op['key']!=x['parent']
            if action in ('draw','retry') or recalc:
                original=x['initial_pick']
                rejects=set()
                if action=='draw':rejects={z['n'] for z in x['candidates']}
                if action=='retry':rejects={z['n'] for z in x['candidates'] if z['key']==x['pick']}
                if action.isdigit() and recalc:rejects={z['n'] for z in x['candidates'] if z['n']!=int(action)}
                flag={slot:(rejects,note)} if rejects else {}
                x=audit(rt,s,b,x,op,idx,flag)
                x['initial_pick']=original
                s['slots'][i]=x
                if action=='pending':
                    x['risks'].append('需作者判断')
                    x.update(state='pending',review_note=note)
                if not x['pick']:print('blocked review',slot,flush=True)
            else:
                if action.isdigit():
                    z=next(z for z in x['candidates'] if z['n']==int(action))
                    need(eligible(z) and (not op or op['key'] in (z['parent'],z.get('checked_parent'))),slot+' review block')
                    if note.startswith('!'):
                        for other in x['candidates']:
                            if other['key']==x['pick'] and other['key']!=z['key']:other['hard'].append('复核拦截 '+note[1:])
                    x.update(pick=z['key'],text=z['text'],risks=list(z['risk']),reason='代理复核原稿。'+note.lstrip('!'))
                    if z['round']>=2:x['risks'].append('多轮补抽')
                    if z.get('exclude'):x['risks'].append('备选有分歧')
                if action=='pending':x['risks'].append('需作者判断')
                if action:x.update(review_note=note.lstrip('!'),state='pending' if x['risks'] else 'auto_selected')
                if x['pick']:idx.add(x['id'],x['text'])
            if not rt.offline and action:save(PRIVATE/'audit'/(slot+'.json'),x)
            if i==0 and x['pick']:op=dict(key=x['pick'],text=x['text'],slot=slot)
        s['complete']=len(s['slots'])==4 and all(x['pick'] for x in s['slots'])
    need(used==set(flags),'unused findings '+str(set(flags)-used))
    return result
def main():
    with Runtime('audit') as rt:
        data=finish(rt,read(RUN/'refined.json'))
        save(RUN/'first-review.json',data)
        data=finish(rt,data,'last.tsv')
        save(PRIVATE/'pre-sample.json',data)
        data=finish(rt,data,'spot.tsv')
        save(RUN/'after-sample.json',data)

        print('unresolved',[(s['id'],x['id']) for s in data for x in s['slots'] if not x['pick']])
if __name__=='__main__':main()
