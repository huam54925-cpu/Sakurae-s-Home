"""Compact local view for diagnosis only. No automatic author decisions."""
from design3 import *
def files():
    return sorted((PRIVATE/'stories').glob('*.json'))
def show(low,high,details=False):
    for s in plan()[low-1:high]:
        p=PRIVATE/'stories'/(s['id']+'.json')
        if not p.exists():continue
        slots=read(p)['slots']
        print(s['id'][-3:],s['title'], ' / '.join((['']+[b['label'] for b in s['branches']])[i]+'→'+str(x['text'])+(' ⚑' if x['risks'] else '') for i,x in enumerate(slots)))
        if details:
            for x in slots:
                print(x['id'][-1],x['risks'], ' '.join(('*' if z['key']==x['pick'] else '')+str(z['n'])+' '+z['text']+('/'+','.join(z['hard']+z['risk']+[z['score']['veto']]).strip(',') if z['hard'] or z['risk'] or z['score']['veto'] else '') for z in x['candidates']))
if __name__=='__main__':
    low,high=map(int,sys.argv[1:3])
    show(low,high,'-d' in sys.argv)
