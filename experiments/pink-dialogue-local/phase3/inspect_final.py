from common import *
def inspect(start,end,all_lines=False):
    for p in sorted((PRIVATE/'rechecked').glob('*.json'),key=lambda p:p.stem[-3:]):
        s=read(p)
        if not start<=int(s['id'][-3:])<=end:continue
        items=[x for x in s['slots'] if all_lines or s['id'].startswith('ph3_r') or x['pick']!=x['initial_pick'] or x['risks']]
        if not items:continue
        print(s['id'][4:],s['title'],' / '.join(x['id'][-1]+('⚑' if x['risks'] else '')+x['text'] for x in items))
if __name__=='__main__':inspect(int(sys.argv[1]),int(sys.argv[2]),'-a' in sys.argv)
