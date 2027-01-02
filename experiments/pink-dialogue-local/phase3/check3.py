"""Offline deterministic reconstruction. Starts no model or network process."""
from batch3 import *
from local import Runtime
from feedback3 import validate_feedback
from secondary import verify_late
from rules import ASSETS, BUILTIN,LAB
import time
def equivalent(a,b,key):
    need(digest(a)==digest(b),'replay mismatch '+key)
def replay(rt,n=125):
    scenes=plan()
    need(read(RUN/'plan.json')==scenes and read(RUN/'scope.json')==SCOPE,'frozen plan and retrieval')
    need(read(RUN/'history.json')==history()[2],'history/fonts changed')
    need(read(PRIVATE/'engine.json')['verified_sha256']==ENGINE['digest'],'GGUF not hashed')
    need(read(RUN/'calibration.json')==calibrate(rt),'calibration drift')
    need(read(RUN/'tiecal.json')==calibrate_ties(rt),'tie drift')
    idx=Index();initial=[]
    for i,s in enumerate(scenes[:n],1):
        v=simulate(rt,s,idx)
        equivalent(read(checkpoint_file(s)),v,s['id'])
        initial.append(v)
        if i%25==0:
            ck=read(PRIVATE/f'checkpoint-{i//25:02}.json')
            equivalent(ck['stories'],initial,'checkpoint '+str(i))
            need(digest(initial)==ck['hash'],'checkpoint hash')
            print('restored',i,flush=True)
    return initial
def check():
    with Runtime(offline=True) as rt:
        initial=replay(rt)
        from closeout import finish
        mid=refine(rt,plan(True),initial,findings())
        equivalent(mid,read(RUN/'refined.json'),'diagnostics')
        before=finish(rt,mid)
        equivalent(before,read(RUN/'first-review.json'),'review')
        prior=finish(rt,before,'last.tsv')
        equivalent(prior,read(PRIVATE/'pre-sample.json'),'last review')
        need(sample(prior,read(PRIVATE/'draw-seed.json'))==read(PRIVATE/'pre-sample-draw.json')['sample'],'original draw')
        final=finish(rt,prior,'spot.tsv')
        equivalent(final,read(RUN/'after-sample.json'),'sample corrections')
        from settle import settle
        final=settle(rt,final)
        equivalent(final,read(RUN/'selected.json'),'refined results')
        need(rt.count==0,'offline inference')
    raw,chosen,repairs,decisions=collect(final)
    need(len(raw)==len({r['key'] for r in raw})==len(list((PRIVATE/'raw').glob('*.json'))),'all raw jobs')
    need(len(final)==125 and len(chosen)==500 and len({compact(z['text']) for z in chosen})==500,'coverage')
    for r in raw:
        j=r['job'];g=j['retrieval']
        need({k:v for k,v in j['params'].items() if k!='grammar'}==ENGINE['params'] and j['seed']==seed(j['key']),'parameters')
        need(g['scope']==SCOPE['batch'] and g['source']=='kept' and
             (g['memory'] is None or g['memory']==j['scene']+'_local') and
             (not g['environment'] or g['environment'] in {c['id'] for c in old.ATM}) and
             len({old.REV[k]['group_id'] for k,v in g['dialogue']})==len(g['dialogue'])<=2 and
             all(k in old.EXAMPLES for k,v in g['dialogue']),j['key'])
    frequency_index=Index()
    for s in final:
        need(len(s['slots'])==4 and len(s['branches'])==3 and s['complete'],s['id'])
        for i,x in enumerate(s['slots']):
            z=selected(x);r=record('raw',z['key'])
            b=s['branches'][i-1] if i else None
            issues=frequency_index.check(s,b,x['text'],s['slots'][0]['text'] if i else '')['hard']
            issues+=constraints(s,b,x['text'])+verify_late(s,b,x['text'])
            need(not issues,(x['id'],issues))
            frequency_index.add(x['id'],x['text'])
            need(eligible(z) and r['output']==x['text']==z['text'] and r['finish']=='stop',x['id'])
            need(r['usage']['total_tokens']<1024 and r['job']['slot']==x['id'],x['id'])
            if i:
                op=s['slots'][0]['pick']
                need(x['parent']==op and (z['parent']==op or z.get('checked_parent')==op),x['id']+' parent')
            need(x['state']==('pending' if x['risks'] else 'auto_selected'),x['id'])
            if x['state']=='auto_selected':
                need(z['score']['grade'] in ('A','S') and not z['risk'] and not z.get('exclude'),x['id'])
            base=2 if i else 3
            need([c['n'] for c in x['candidates']]==list(range(1,len(x['candidates'])+1)) and
                base<=len(x['candidates'])<=base+6 and all(c['round']<=3 for c in x['candidates']),x['id']+' attempts')
            for c in x['candidates']:
                q=c['score']
                need(sum(q['dimensions'])==q['total'] and len(q['dimensions'])==6,'score')
                need(c['key'] in record('judges',q['judge'])['job']['order'],'judge order')
    scores=old.lines(RUN/'scores.jsonl')
    need(len(scores)==len(raw) and {z['key'] for z in scores}=={r['key'] for r in raw},'score coverage')
    rejected=[s for s in initial if not s['complete']]
    equivalent(scores,[z for s in final+rejected for x in s['slots'] for z in x['candidates']],'all scores')
    equivalent(old.lines(RUN/'retrieval.jsonl'),[dict(key=r['key'],**r['job']['retrieval']) for r in raw],'retrieval')
    equivalent(old.lines(RUN/'repairs.jsonl'),repairs,'repairs')
    equivalent(old.lines(RUN/'choices.jsonl'),decisions,'choices')
    pack=read(PACKS/'phase3.json')
    need(pack==package(final),'merged pack')
    hits=validate(pack,Index())
    need(hits==read(RUN/'similar.json') and all(h['type']=='相似待核' for h in hits),'near duplicates')
    if hits:
        decisions=read(RUN/'similar-review.json')
        need(all(any(z['match']==h and z['decision']=='different' and z['reason'] for z in decisions) for h in hits),'unreviewed near matches')
    parts=[read(PACKS/f'batch-{i:02}.json') for i in range(1,6)]
    for i,part in enumerate(parts,1):need(package(final,i)==part and len(part['scenes'])==25,'batch '+str(i))
    need([s for p in parts for s in p['scenes']]==pack['scenes'],'shard agreement')
    d=dataset(final,read(PRIVATE/'draw-seed.json'))
    equivalent(d,read(RUN/'reader.json'),'reader')
    html=(ROOT/'reader.html').read_text('utf8')
    equivalent(d,json.loads(html.split('id="data">',1)[1].split('</script>',1)[0]),'embedded data')
    need(len(set(d['sample']))==10 and collections.Counter(s['theme'] for s in final if s['id'] in d['sample'])=={i:2 for i in range(1,6)},'sample')
    from audit3 import audit
    info=read(RUN/'sample.json')
    equivalent(info,review_list(d),'review list')
    audit(final,info)
    game=read(RUN/'game-tests.json')
    need(game['passed'] and all(filehash(f)==game['hashes'][f.name] for f in [*PACKS.glob('*.json'),BASE/'gemma-pilot/pink-gemma-1.0.1.json',ROOT/'PackTest.cs',BUILTIN,*(ASSETS/'Scripts'/name for name in ('WordPackCodec.cs','WordPacks.cs','WordPackChecks.cs','DialogueData.cs'))]),'game test stale')
    return dict(stories=125,selected=500,openings=125,branches=375,local=500,unique_ids=125,
        missing_glyphs=0,broken_links=0,exact=0,close_reviewed=len(hits),hard_failures=0,
        author_reviewed=0,raw=len(raw),offline_calls=0,package_sha256=filehash(PACKS/'phase3.json'),html_sha256=filehash(ROOT/'reader.html'))
if __name__=='__main__':
    if '--partial' in sys.argv:
        with Runtime(offline=True) as rt: replay(rt,int(sys.argv[sys.argv.index('--partial')+1]))
    else:
        result=check()
        if '--record' in sys.argv:save(RUN/'checks.json',result)
        else:need(result==read(RUN/'checks.json'),'report stale')
        print(json.dumps(result,ensure_ascii=False))
