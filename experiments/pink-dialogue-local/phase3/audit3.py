"""Materialize the final plan, rejected topics and an exact copy of the random draw."""
from common import PRIVATE, RUN, need, read, save, write_text, old
from design3 import plan
from rules import inspect_plan
from collections import Counter

def files(stories, info):
    original, final = plan(), plan(True)
    initial = read(PRIVATE/'checkpoint-05.json')['stories']
    replacements = []
    for src, target, first, s in zip(original, final, initial, stories, strict=True):
        need(first['id']==src['id'] and all(s[k]==v for k,v in target.items()), 'final plan '+src['id'])
        if first['complete']:
            need(target['id']==src['id'], 'unexpected replacement')
            continue
        slots=[]
        for x in first['slots']:
            if x['pick']:
                continue
            causes=Counter(k for z in x['candidates'] for k in z['hard'] + ([z['score']['veto']] if z['score']['veto'] else []))
            slots.append(dict(id=x['id'], attempts=[z['key'] for z in x['candidates']], causes=causes))
        replacements.append(dict(scene=src['id'], title=src['title'], failed=slots,
            raw=sum(len(x['candidates']) for x in first['slots']), new_scene=s['id'], new_title=s['title']))
    slots=[x for s in stories for x in s['slots']]
    pending=[dict(id=x['id'], pick=x['pick'], reasons=x['risks']) for x in slots if x['state']=='pending']
    extra=[dict(id=x['id'], **x['extra_check']) for x in slots if 'extra_check' in x]
    kept={x['pick'] for x in slots}
    hits=[dict(key=z['key'], selected=z['key'] in kept, matches=z['matches'])
          for z in old.lines(RUN/'scores.jsonl') if z['matches']]
    result=dict(replacements=replacements, pending=pending, independent_checks=extra,
                title_matches=inspect_plan(final), draft_matches=hits)
    by_id={s['id']:s for s in stories}
    sample=info['sample']
    need(len(sample)==10 and all(all(x['state']=='auto_selected' for x in by_id[k]['slots']) for k in sample),'sample eligibility')
    sheet=['# 窗前与湖畔 · 随机试读', '',
        '五个主题各抽两篇，共 40 句。每个选项单独接在开场之后，三个回答互不承接。',
        '本页按试读清单原样摘录。抽检的 40 句全部保留，详见[审后全文和逐句状态](../author/READING.md)。','']
    for sid in sorted(sample, key=lambda k:int(k[-3:])):
        s=by_id[sid]
        sheet += ['## '+sid[-3:]+'　'+s['title'], '',
                  s['place']+'　·　'+s['time'], '', '**小粉**　'+s['slots'][0]['text'], '',
                  '| 玩家选择 | 小粉回应 |','|---|---|']
        for b,x in zip(s['branches'],s['slots'][1:],strict=True):
            sheet.append('| '+b['label']+' | '+x['text']+' |')
        sheet.append('')
    return {'final-plan.json':final, 'exceptions.json':result, 'sample-reading.md':'\n'.join(sheet)}

def audit(stories, info, write=False):
    for name, obj in files(stories, info).items():
        path=RUN/name
        is_text=isinstance(obj,str)
        if write:
            (write_text if is_text else save)(path,obj)
        actual=path.read_text('utf8') if is_text else read(path)
        need(actual==obj,'stale review file '+name)

if __name__=='__main__':
    audit(read(RUN/'selected.json'),read(RUN/'sample.json'),write=True)
