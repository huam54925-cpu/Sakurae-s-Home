"""Assemble immutable offline dialogue review data and audit metrics. No runtime model."""
from design import *
import csv,statistics,re,sys
def write_jsonl(path,rows):
    path.write_bytes(''.join(json.dumps(r,ensure_ascii=False,separators=(',',':'))+'\n' for r in rows).encode())
def collect():
    todo=[j for stage in ('open','reopen','reply','retry','hard') for j in jobs(stage)]
    need(len(todo)==len({r['key'] for r in todo})==len(list((RUN/'raw').glob('*.json')))==327,'raw count')
    need(read(RUN/'scenes.json')==SCENES and read(RUN/'scope.json')==SCOPE,'scope')
    need(read(RUN/'engine.json')==dict(**ENGINE,threads=6,layers=99,slots=1),'engine')
    selected_keys=read(ROOT/'openings.json')|read(ROOT/'selections.json')
    raw={};chosen={};lookup=collections.defaultdict(list)
    all_examples=set()
    for j in todo:
        k=j['key'];r=record(k)
        need(r['input_hash']==digest(j) and all(r[a]==b for a,b in j.items()),'prompt '+k)
        need(r['output_hash']==digest(r['output']) and r['text']==r['output'].strip().strip('“”"'),k)
        need(r['finish']=='stop' and r['text'] and r['usage']['total_tokens']<ENGINE['ctx'],k)
        need(r['digest']==ENGINE['digest'] and r['model']==ENGINE['model'] and r['source']=='local_gemma',k)
        need(r['train_allowed'] is False and r['rag_allowed'] is False,k)
        g=r['retrieval']
        need(not g['environment'] or g['environment'] in {c['id'] for c in ATM},k)
        need(not g['memory'] or g['memory']==r['scene']+'_local',k)
        need(len(g['dialogue'])==2,k)
        if r['arm']=='A':need(not g['environment'] and g['source']=='fixed',k)
        else:
            need(all(i in EXAMPLES for i,v in g['dialogue']),k)
            all_examples.update(i for i,v in g['dialogue'])
            lookup[r['slot']].append(dict(key=k,text=r['text']))
            if selected_keys[r['slot']]==r['n']:
                need(r['output']==r['text'],k+' changed')
                chosen[r['slot']]=r
        raw[k]=r
    need(len(lookup)==len(chosen)==len({r['text'] for r in chosen.values()})==100,'coverage/duplicate')
    blocked=re.compile(r'居委|单元楼|邻居|网购|物业|快递|外卖|群聊|客服|旁白|她应该|[（）\n]|<\||小粉：')
    need(not any(blocked.search(r['text']) for r in chosen.values()),'world/format')
    need(not {r['text'] for r in chosen.values()}&{v['selected_text'] for v in REV.values()},'repeated baseline')
    for k,r in chosen.items():
        if r['parent']:need(r['parent']==chosen[r['scene']+'_o']['key'],'repaired opening '+k)
        need(len(lookup[k])>=(3 if not r['parent'] else 2),k)
    for k in ['peach_c_B1','flash_c_B1']:
        need(not raw[k]['retrieval']['environment'],'environment veto')
    pairs=read(RUN/'blind.json')
    marks=[l.split(maxsplit=2) for l in (ROOT/'blind_marks.txt').read_text('utf8').splitlines() if not l.startswith('#') and l.strip()]
    blind=[];grades={'A':[],'B':[]};wins=collections.Counter()
    need(len(pairs)==len(marks)==25,'pair count')
    for p,(k,score,note) in zip(pairs,marks,strict=True):
        left=raw[p['left']];right=raw[p['right']]
        need(k==p['id']==left['slot']==right['slot'] and left['n']==right['n']==1,k)
        need(left['seed']==right['seed'] and left['parent']==right['parent'] and {left['arm'],right['arm']}=={'A','B'},k)
        for row,n in zip([left,right],score,strict=True):grades[row['arm']].append(int(n))
        a,b=[grades[arm][-1] for arm in 'AB']
        wins['tie' if a==b else 'A' if a>b else 'B']+=1
        blind.append(dict(**p,A=a,B=b,note=note,seed=left['seed'],fixed=raw[k+'_A1']['text'],retrieved=raw[k+'_B1']['text']))
    stories=[]
    for s in SCENES:
        slots=[]
        for bid in [s['id']+'_o',*[b['id'] for b in s['branches']]]:
            rec=chosen[bid]
            slots.append(dict(id=bid,pick=rec['key'],candidates=lookup[bid],text=rec['text']))
        pair=next(p for p in pairs if p['id']==next(b['id'] for b in s['branches'] if b['control']))
        stories.append(dict(**s,slots=slots,pair=dict(id=pair['id'],options=[dict(key=pair[t],text=raw[pair[t]]['text']) for t in ['left','right']])))
    def summarize(v):
        return dict(samples=len(v),average=round(statistics.mean(v),2),peak=max(v))
    steps=[];cpus=[];gpu=[];vram=[];ram=[]
    for p in sorted((RUN/'perf').glob('*.json'),key=lambda p:p.stem.split('-')[-1]):
        a=read(p);name=a['name']
        rs=[r for r in raw.values() if r['session']==name]
        need(len(rs)==a['done']==a['queued'],name)
        cg=list(csv.reader((p.parent/(name+'-gpu.csv')).read_text().splitlines()))
        cc=list(csv.reader((p.parent/(name+'-cpu.csv')).read_text().splitlines()))[1:]
        samples=[tuple(map(int,row[1:])) for row in cg if len(row)==4 and all(v.strip().isdigit() for v in row[1:])]
        cpus.extend(float(row[1]) for row in cc);ram.extend(int(row[2]) for row in cc)
        gpu.extend(q[2] for q in samples);vram.extend(q[0] for q in samples)
        steps.append(dict(**a,request_s=round(sum(r['elapsed_s'] for r in rs),4),peak_mib=max(q[0] for q in samples)))
    need(sum(x['done'] for x in steps)==len(raw),'sessions')
    def timing(arm):
        group=[raw[p['id']+'_'+arm+'1'] for p in pairs]
        return dict(request_median_s=round(statistics.median(x['elapsed_s'] for x in group),4),
            prompt_tokens_mean=statistics.mean(x['usage']['prompt_tokens'] for x in group),
            cached_tokens_mean=statistics.mean(x['timings']['cache_n'] for x in group))
    env=collections.Counter(r['retrieval']['environment'] for r in raw.values() if r['arm']=='B')
    stats=dict(scenes=len(SCENES),selected=len(chosen),generated=len(raw),control=25,batch=302,
        extra_selected_openings=sum(r['n']>3 for r in chosen.values() if not r['parent']),
        extra_selected_replies=sum(r['n']>2 for r in chosen.values() if r['parent']),
        selected_length=collections.Counter('<=24' if len(r['text'])<=24 else '25-28' if len(r['text'])<=28 else '29+' for r in chosen.values()),
        soft_endings=sum(x['text'][-2] in '呀呢啦' for x in chosen.values()),
        active_examples=len(all_examples),card_requests=sum(v for k,v in env.items() if k),
        no_card=env[None],card_usage={k:v for k,v in env.items() if k},local_memory=sum(bool(r['retrieval']['memory']) and r['arm']=='B' for r in raw.values()),
        control_grades={m:{str(k):v for k,v in collections.Counter(grades[m]).items()} for m in 'AB'},score_wins=dict(wins),
        control_timing={m:timing(m) for m in 'AB'},sessions=steps,total_s=round(sum(x['total_s'] for x in steps),3),
        load_s=round(sum(x['load_s'] for x in steps),3),request_s=round(sum(r['elapsed_s'] for r in raw.values()),3),
        cpu_pct=summarize(cpus),gpu_pct=summarize(gpu),gpu_mib=summarize(vram),server_rss_mib=summarize(ram),
        result_hash=digest(raw),selection_hash=digest(chosen))
    return raw,chosen,blind,stories,stats

if __name__=='__main__':
    raw,chosen,blind,stories,stats=collect()
    output=RUN/'review.json'
    payload=dict(fingerprint=digest(stories),stories=stories)
    artifacts={'metrics.json':stats,'review.json':payload,'graded.json':blind}
    if '--check' in sys.argv:
        for k,v in artifacts.items():need(read(RUN/k)==v,k)
        need(lines(RUN/'all.jsonl')==list(raw.values()),'raw export')
        need(lines(RUN/'selected.jsonl')==list(chosen.values()),'selection export')
        need(lines(RUN/'retrieval.jsonl')==[dict(key=k,**r['retrieval']) for k,r in raw.items()],'retrieval export')
        print('Verified all jobs, outputs, paired inputs, permissions, chosen parents and metrics.')
    else:
        for k,v in artifacts.items():save(RUN/k,v)
        write_jsonl(RUN/'all.jsonl',raw.values())
        write_jsonl(RUN/'selected.jsonl',chosen.values())
        write_jsonl(RUN/'retrieval.jsonl',[dict(key=k,**r['retrieval']) for k,r in raw.items()])
        print(json.dumps(stats,ensure_ascii=False,indent=1))
