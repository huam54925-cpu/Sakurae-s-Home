"""Verify this offline delivery without downloading weights or starting inference."""
import re,subprocess,sys
from design import *
from render import html
from author_review import verify as verify_author
def main():
    verify_author()
    need(html()==(RUN/'reader.html').read_bytes(),'reader changed')
    if not (RUN/'raw').exists() and not (ROOT/'private/pending.jsonl').exists():
        print('PASS: repository review, votes and preflight. Private data and raw prompts are not part of this checkout.')
        return
    subprocess.run([sys.executable,'-B','-X','utf8',str(ROOT/'batch.py'),'--check'],check=True)
    summary=read(RUN/'screen.json')
    seen=lines(ROOT/'private/decisions.jsonl');pending=lines(ROOT/'private/pending.jsonl')
    need(digest(seen)==summary['processed_input_hash'] and digest(pending)==summary['snapshot_hash'],'screening changed')
    need(len(seen)==514 and len(pending)==149 and len({r['id'] for r in seen})==514,'count')
    need({r['id'] for r in seen if r['decision']=='pending'}=={r['id'] for r in pending},'pending rows')
    need(not any(r['train_allowed'] or r['rag_allowed'] for r in pending+seen),'approval drift')
    need(not {r['group_id'] for r in pending}&{'pilot/'+v for v in summary['held_regression_groups']},'held scene in snapshot')
    need(not {r['id'] for r in pending}&{r['slot'] for r in lines(RUN/'selected.jsonl')},'new batch in snapshot')
    dashboard=read(RUN/'preflight.json')
    gem=read(ROOT/'configs/gemma.json');oss=read(ROOT/'configs/gpt-oss.json')
    for config in [gem,oss]:
        t=config['training']
        need(t['enabled'] is False and t['train_allowed'] is False and t['executed_steps']==0,'invalid config')
    need('sha256:'+gem['inference']['sha256']==ENGINE['digest'],'wrong gemma')
    need(gem['training']['revision']==dashboard['revision'],'revision')
    need(dashboard['lengths']['pending.jsonl']['rows']==149 and dashboard['lengths']['pending.jsonl']['above_384']==0,'length check')
    paths=[n for names in dashboard['attention'].values() for n in names]
    need(len(paths)==66 and all(re.fullmatch(gem['training']['target_modules_regex'],p) for p in paths),'target modules')
    need(not dashboard['trained'] and not dashboard['training_allowed'],'not a training run')
    for path in [ROOT/'README.md',ROOT/'PREFLIGHT.md']:
        for link in re.findall(r'\]\(([^)]+)\)',path.read_text('utf8')):
            if not link.startswith('https://'):need((ROOT/link).is_file(),link)
    print('PASS: review page, 514 screenings, 149 pending candidates, 66 shape-only projections, 0 training steps.')
if __name__=='__main__':main()
