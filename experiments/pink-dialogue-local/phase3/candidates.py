from common import *
def inspect(keys,final=False):
    for key in keys:
        path=PRIVATE/('rechecked' if final else 'stories')/('ph3_'+key[:3]+'.json')
        s=read(path)
        for x in s['slots']:
            if x['id'][-1] not in key[3:]:continue
            print(x['id'][4:], ' '.join(('*' if z['key']==x['pick'] else '')+str(z['n'])+' '+z['text']+('/'+','.join(z['hard']+z['risk']+[z['score']['veto']]).strip(',') if z['hard'] or z['risk'] or z['score']['veto'] else '') for z in x['candidates']))
if __name__=='__main__':inspect([v for v in sys.argv[1:] if v!='-f'],'-f' in sys.argv)
