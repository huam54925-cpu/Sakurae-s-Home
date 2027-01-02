"""Build from one local export. With no arguments, check the public archive using Python 3.10+."""
from pathlib import Path
from collections import Counter
from hashlib import sha256
import argparse
import json
import re
import unicodedata

ROOT = Path(__file__).resolve().parent
OUT = ROOT / 'author'
RUN = ROOT / 'run'
LABELS = {'author_modified':'作者改写', 'author_reviewed':'作者保留', 'auto_selected':'自动入选'}


def need(ok, key):
    if not ok:
        raise ValueError(key)


def read(path):
    return json.loads(path.read_text('utf-8-sig'))


def records(path):
    return [json.loads(line) for line in path.read_text('utf-8-sig').splitlines() if line]


def filehash(path):
    return sha256(path.read_bytes()).hexdigest()


def digest(value):
    return sha256(json.dumps(value, ensure_ascii=False, sort_keys=True).encode()).hexdigest()


def reading(pack, manifest):
    """Use only published game text. No browser history, free-text notes or rejected drafts."""
    lines = ['# 窗前与湖畔 · 第三册', '',
             '每一行玩家选择都单独接在开场之后。标有「抽检」的篇目来自本机随机清单。', '',
             '[五批目录与审阅结果](../README.md)　·　[游戏整包](phase3.json)', '']
    for n, s in enumerate(pack['scenes']):
        if n % 25 == 0:
            lines.extend(['## '+manifest['themes'][n//25], ''])
        sid = s['id']
        label = '　·　抽检' if sid in manifest['sample'] else ''
        lines.extend(['### '+sid[-3:]+'　'+s['title']+label, '',
                      s['place']+'　·　'+s['state'], '',
                      '**小粉**　'+s['lines'][0]+'　（'+LABELS[manifest['lines'][sid+'_o']['state']]+'）', '',
                      '| 玩家选择 | 小粉回应 | 审阅状态 |', '|---|---|---|'])
        for c in s['choices']:
            state = manifest['lines'][c['id']]['state']
            lines.append('| '+c['label']+' | '+c['lines'][0]+' | '+LABELS[state]+' |')
        lines.append('')
    return '\n'.join(lines)


def build(path):
    from common import save, write_text, jsonl, record, PRIVATE
    from feedback3 import validate_feedback
    from batch3 import package, validate, Index, constraints
    from secondary import verify_late
    from test_game import run

    book, feedback = read(RUN/'reader.json'), read(path)
    need(digest(book['stories']) == book['fingerprint'], 'original reader fingerprint')
    result = validate_feedback(book, feedback)
    need(not result['warnings'], result['warnings'])
    need(set(result['states']) <= LABELS.keys(), 'unresolved author feedback')
    need(package(book['stories']) == read(ROOT/'packs/phase3.json'), 'pre-review snapshot')
    info = read(RUN/'sample.json')
    need(info['sample'] == book['sample'] and info['fingerprint'] == book['fingerprint'], 'draw')
    manifest = dict(schema='pink.phase3.archive.v1', status='review_archive', model=book['model'],
                    model_sha256=book['digest'], source_sha256=book['fingerprint'],
                    train_allowed=False, rag_allowed=False, automatic_training=False,
                    themes=book['themes'], sample=book['sample'], lines={})
    index = Index()
    for s in book['stories']:
        for i, x in enumerate(s['slots']):
            k = x['id']
            decision = feedback['decisions'].get(k)
            state = feedback['states'][k]
            key = decision['key'] if decision else x['pick']
            text = decision['text'] if decision else x['text']
            src = record('raw', key)
            need(src['job']['slot']==k and src['finish']=='stop', k)
            need((state=='author_modified') == (src['output']!=text), k+' attribution')
            b = s['branches'][i-1] if i else None
            problems = index.check(s,b,text,s['slots'][0]['text'] if b else '')['hard']
            problems += constraints(s,b,text) + verify_late(s,b,text)
            need(not problems, (k,problems))
            index.add(k,text)
            manifest['lines'][k] = dict(state=state, initial_state=x['state'], initial=x['pick'],
                                        source=key, final_hash=digest(text))
            x['text'] = text
    merged = package(book['stories'])
    need(not validate(merged, Index()), 'duplicate or near match')
    need(len(list((PRIVATE/'raw').glob('*.json'))) == 1644, 'production log count')
    scores = []
    for z in records(RUN/'scores.jsonl'):
        q = z['score']
        scores.append(dict(key=z['key'], round=z['round'], source_hash=digest(z['text']),
                           dimensions=q['dimensions'], grade=q['grade'],
                           blocked=bool(z['hard'] or q['veto'] or q['grade']=='C')))
    # Deliberately omit request bodies, unselected text, notes, session IDs, paths and timestamps.
    metrics = read(RUN/'metrics.json')
    fields = ('batches','raw','production_judges','calibration','all_requests','retry_draws',
              'retry_picks','first','other_initial','vram_peak_mib','session_wall_s','total_observed_s',
              'automatic','pending','review_lines','revised_picks','grades','scores_100','diagnostic_flags')
    save(OUT/'production.json', {k:metrics[k] for k in fields})
    jsonl(OUT/'scores.jsonl', scores)
    save(OUT/'decisions.json',manifest)
    save(OUT/'phase3.json',merged)
    for batch in range(1,6):
        save(OUT/f'batch-{batch:02}.json',package(book['stories'],batch))
    write_text(OUT/'READING.md',reading(merged, manifest))
    run(packs=OUT, report=OUT/'game-tests.json')


def verify():
    m = read(OUT/'decisions.json')
    p = read(OUT/'phase3.json')
    tested = read(OUT/'game-tests.json')
    need(m['schema']=='pink.phase3.archive.v1' and m['status']=='review_archive','archive schema')
    need(all(m[k] is False for k in ['train_allowed','rag_allowed','automatic_training']), 'permissions')
    need(tested['passed'] and tested['output'].count('reject-duplicate')==6, 'game tests')
    for f in [OUT/'phase3.json', ROOT/'PackTest.cs', ROOT.parent/'gemma-pilot/pink-gemma-1.0.1.json']:
        need(filehash(f)==tested['hashes'][f.name], f.name)
    need(p['packId']=='pink_gemma_phase3' and p['format']=='pink.scene-choices.v1', 'format')
    need(len(p['scenes'])==len({s['id'] for s in p['scenes']})==125,'125 scenes')
    scores = {q['key']:q for q in records(OUT/'scores.jsonl')}
    retrieval = records(RUN/'retrieval.jsonl')
    need(len(scores)==len(retrieval)==1644 and scores.keys()=={z['key'] for z in retrieval},'raw ids')
    need(sum(q['round']>0 for q in scores.values())==450, 'redraws')
    for z in retrieval:
        need(z['scope']=='phase3-local-only' and len(z['dialogue'])<=2,z['key'])
    for q in scores.values():
        total = sum(q['dimensions'])
        grade = 'S' if total>=92 else 'A' if total>=85 else 'B' if total>=70 else 'C'
        need(grade==q['grade'] and len(q['dimensions'])==6 and 0<=q['round']<=3,q['key'])
    sample = set(m['sample'])
    need(len(sample)==len(m['sample'])==10,'sample size')
    for n in range(5):
        f = OUT/f'batch-{n+1:02}.json'
        sub = read(f)
        need(tested['hashes'][f.name]==filehash(f) and sub['packId']==p['packId']+f'_{n+1:02}',f.name)
        need(sub['scenes']==p['scenes'][n*25:n*25+25] and len(sub['scenes'])==25,f.name)
        need(sum(s['id'] in sample for s in sub['scenes'])==2,'draw '+f.name)
    plan = read(RUN/'final-plan.json')
    unique, seen, changed = set(), set(), set()
    states, groups = Counter(), Counter()
    for s, meta in zip(p['scenes'],plan,strict=True):
        sid = s['id']
        need(sid==meta['id'] and s['title']==meta['title'] and len(s['choices'])==3,sid)
        need(s['presentation']['keepCurrentPose'] and s['presentation']['action']=='None',sid)
        for i, item in enumerate([s]+s['choices']):
            k = sid+'_'+'oabc'[i]
            if i:
                need(item['id']==k and item['label']==meta['branches'][i-1]['label'] and item['next']=='',k)
            need(len(item['lines'])==1 and 0<len(item['lines'][0])<=60,k)
            text = item['lines'][0]
            compact = re.sub(r'[\W_]+','',unicodedata.normalize('NFKC',text)).lower()
            need(compact and compact not in unique,k+' duplicate')
            unique.add(compact)
            item_info = m['lines'][k]
            state, key = item_info['state'], item_info['source']
            need(state in LABELS and key.startswith(k+'_B') and key==item_info['initial'],k)
            need(not scores[key]['blocked'] and digest(text)==item_info['final_hash'],k)
            edited = scores[key]['source_hash']!=digest(text)
            need(edited==(state=='author_modified'), k+' source')
            if edited:
                changed.add(k)
            pending = item_info['initial_state']=='pending'
            need(item_info['initial_state'] in ('pending','auto_selected'),k)
            need(not (pending and sid in sample),k)
            if pending or sid in sample:
                need(state!='auto_selected',k+' mandatory review')
            if state!='auto_selected':
                groups['flagged' if pending else 'sample' if sid in sample else 'extra']+=1
            states[state]+=1
            seen.add(k)
    need(seen==m['lines'].keys() and len(seen)==500,'slots')
    need(states=={'auto_selected':422,'author_reviewed':76,'author_modified':2},states)
    need(groups=={'flagged':36,'sample':40,'extra':2},groups)
    need(changed=={'ph3_059_b','ph3_111_c'},'author edits')
    need(reading(p,m)==(OUT/'READING.md').read_text('utf-8'),'reading copy')
    print('PASS',len(plan),'scenes',len(unique),'lines',dict(states),dict(groups),sorted(changed))
    print('SHA-256',filehash(OUT/'phase3.json'))


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--build',type=Path,help='rebuild locally from the matching author feedback file')
    args=parser.parse_args()
    if args.build:
        build(args.build)
    verify()
