"""Compile independent v1 JSON packs, the offline reader's data, and a reproducible review list."""
from refine import *
from design3 import THEMES
from rules import filehash, grams, compact
import secrets,random,collections
PACKS=ROOT/'packs'
def selected(x):
    return next(z for z in x['candidates'] if z['key']==x['pick'])
def sample(stories,salt):
    rng=random.Random(salt);draw=[]
    for batch in range(1,6):
        pool=[s for s in stories if s['theme']==batch and s['complete'] and all(x['state']=='auto_selected' for x in s['slots'])]
        need(len(pool)>=2,f'batch {batch} cannot supply two auto stories')
        def has_A(s):return any(selected(x)['score']['grade']=='A' for x in s['slots'])
        a=[s for s in pool if has_A(s)]
        first=rng.choice(a or pool)
        pool.remove(first)
        second=rng.choices(pool,weights=[2 if has_A(s) else 1 for s in pool],k=1)[0]
        draw.extend([first['id'],second['id']])
    return draw
def package(stories,batch=0):
    scenes=[]
    for s in stories:
        if batch and s['theme']!=batch:continue
        need(s['complete'] and len(s['slots'])==4,s['id'])
        choices=[dict(id=b['id'],label=b['label'],lines=[x['text']],next='') for b,x in zip(s['branches'],s['slots'][1:],strict=True)]
        scenes.append(dict(id=s['id'],title=s['title'],category=s['category'],place=s['place'],season=s['season'],
            state=s['time'],style='口语',lines=[s['slots'][0]['text']],choices=choices,
            presentation=dict(keepCurrentPose=True,action='None',mood=['Smile','Curious','Wink','Shy','Neutral'][s['theme']-1])))
    return dict(format='pink.scene-choices.v1',packId='pink_gemma_phase3'+(f'_{batch:02}' if batch else ''),
        name='小粉·'+(THEMES[batch-1] if batch else '窗前与湖畔'),version='0.1.0',scenes=scenes)
def validate(p,idx):
    need(p['format']=='pink.scene-choices.v1' and len(p['scenes']) in (25,125),'pack size')
    keys={s['id'] for s in p['scenes']};ids=set();hits=[]
    need(len(keys)==len(p['scenes']) and not glyphs(p['name']),'ids or name')
    for s in p['scenes']:
        need(len(s['choices'])==len({c['label'] for c in s['choices']})==3,s['id'])
        need(s['presentation']['keepCurrentPose'] and s['presentation']['action']=='None','pose')
        for key,limit in {'title':16,'category':8,'place':20,'state':20,'season':4,'style':12}.items():
            need(0<len(s[key])<=limit and not glyphs(s[key]),key)
        for j,x in enumerate([s]+s['choices']):
            k=x['id'];need(k.lower() not in ids and re.fullmatch('[a-zA-Z0-9_-]{1,64}',k),k);ids.add(k.lower())
            if j:
                need(k==s['id']+'_'+'abc'[j-1] and 0<len(x['label'])<=8 and not glyphs(x['label']),k)
                need(x['next']=='' or (x['next'] in keys and x['next']!=s['id']),k)
            need(len(x['lines'])==1 and 1<=len(x['lines'][0])<=60,k)
            t=x['lines'][0];need(not glyphs(t),k)
            for typ,other,value in idx.matches(t):hits.append(dict(key=k,match=other,type=typ,similarity=value))
            idx.add(k,t)
    return hits
def dataset(stories,salt):
    from copy import deepcopy
    data=deepcopy(stories)
    for s in data:
        for x in s['slots']:
            for z in x['candidates']:
                r=record('raw',z['key'])
                z.update(seed=r['job']['seed'],elapsed_s=r['elapsed_s'],source=r['source'],
                    hash=r['output_hash'],input_hash=r['input_hash'],card=r['job']['retrieval']['environment'],
                    examples=[k for k,v in r['job']['retrieval']['dialogue']])
    fp=digest(data)
    return dict(schema='pink.phase3.v1',fingerprint=fp,stories=data,model=ENGINE['model'],digest=ENGINE['digest'],
                themes=THEMES,sample=sample(data,salt),salt=salt,train_allowed=False,rag_allowed=False)
def collect(stories):
    chosen=[];raw=[];repairs=[];decisions=[]
    for s in stories:
        for x in s['slots']:
            if x['pick']:chosen.append(selected(x))
            decisions.append(dict(scene=s['id'],**{k:v for k,v in x.items() if k!='candidates'}))
            for z in x['candidates']:
                r=record('raw',z['key'])
                raw.append(r)
                if z['round']>0:
                    repairs.append(dict(key=z['key'],slot=x['id'],round=z['round'],reason=z['repair'],selected=x['pick']==z['key']))
    # Keep rejected original scenes in the audited denominator.
    used={s['id'] for s in stories}
    for p in sorted((PRIVATE/'stories').glob('*.json')):
        if p.stem in used:continue
        rejected=read(p)
        need(not rejected['complete'],p.stem)
        for x in rejected['slots']:
            for z in x['candidates']:
                raw.append(record('raw',z['key']))
                if z['round']>0:repairs.append(dict(key=z['key'],slot=x['id'],round=z['round'],reason=z['repair'],selected=False))
    return raw,chosen,repairs,decisions
def review_list(data):
    pending=[x['id'] for s in data['stories'] for x in s['slots'] if x['state']=='pending']
    total=sum(len(s['slots']) for s in data['stories'])
    return dict(fingerprint=data['fingerprint'],seed=data['salt'],sample=data['sample'],pending=pending,
        auto_selected=total-len(pending),author_reviewed=0,author_modified=0,study_count=4*len(data['sample'])+len(pending))
def build():
    stories=read(RUN/'selected.json')
    need(len(stories)==125 and all(s['complete'] for s in stories),'unresolved stories, no full package')
    raw,chosen,repairs,decisions=collect(stories)
    need(len(chosen)==500 and len({x['key'] for x in chosen})==500 and len(raw)==len(list((PRIVATE/'raw').glob('*.json'))),'coverage')
    jsonl(RUN/'choices.jsonl',decisions);jsonl(RUN/'repairs.jsonl',repairs)
    rejected=[read(p) for p in sorted((PRIVATE/'stories').glob('*.json')) if p.stem not in {s['id'] for s in stories}]
    jsonl(RUN/'scores.jsonl',(z for s in stories+rejected for x in s['slots'] for z in x['candidates']))
    jsonl(RUN/'retrieval.jsonl',(dict(key=r['key'],**r['job']['retrieval']) for r in raw))
    index=Index();p=package(stories);hits=validate(p,index)
    save(RUN/'similar.json',hits)
    need(not any(x['type']!='相似待核' for x in hits),'repetition')
    save(PACKS/'phase3.json',p)
    for batch in range(1,6):
        part=package(stories,batch)
        need(len(part['scenes'])==25 and len(json.dumps(part,ensure_ascii=False).encode('utf8'))<16777216,'part')
        save(PACKS/f'batch-{batch:02}.json',part)
    salt_path=PRIVATE/'draw-seed.json'
    if not salt_path.exists():freeze(salt_path,secrets.token_hex(16))
    data=dataset(stories,read(salt_path))
    save(RUN/'reader.json',data)
    info=review_list(data)
    save(RUN/'sample.json',info)
    from audit3 import audit
    audit(stories,info,write=True)
    print('reader',data['sample'],'pending',len(info['pending']))
    from render3 import render
    render(data)
if __name__=='__main__':build()
