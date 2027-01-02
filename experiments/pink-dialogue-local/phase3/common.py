"""Shared read-only Phase 2 inputs, and atomic writes confined to Phase 3."""
import sys, json, hashlib, time, os
from pathlib import Path
ROOT = Path(__file__).resolve().parent
BASE = ROOT.parent
P2 = BASE/'phase2'
sys.path.insert(0, str(BASE))
sys.path.insert(0, str(ROOT))
from phase2 import design as old
read, save, need, digest, freeze = old.read, old.save, old.need, old.digest, old.freeze
PRIVATE = ROOT/'private'
RUN = ROOT/'run'
ENGINE = read(P2/'run/engine.json')
need(ENGINE['digest']=='sha256:370c2879f17648d337b0ab4e208fdce348e24d1060064e93d7645daafd56d39c' and ENGINE['adapter'] is None,'unexpected model')
def seed(key):
    return int(digest(['sakurae3', key])[:8],16) & 0x7fffffff
def write_text(path, text):
    path.parent.mkdir(parents=True,exist_ok=True)
    tmp=path.with_suffix(path.suffix+'.part')
    tmp.write_bytes(text.encode('utf8'))
    tmp.replace(path)
def jsonl(path, data):
    write_text(path, ''.join(json.dumps(x,ensure_ascii=False,separators=(',',':'))+'\n' for x in data))
def event(kind, **info):
    PRIVATE.mkdir(exist_ok=True)
    with (PRIVATE/'events.jsonl').open('a',encoding='utf8') as f:
        f.write(json.dumps(dict(time=time.time(),kind=kind,**info),ensure_ascii=False)+'\n')
    print(kind, info, flush=True)
def verify(r, job=None):
    if job is not None:need(job==r['job'],r['key']+' input changed')
    need(r['input_hash']==digest(r['job']) and r['output_hash']==digest(r['output']) and
         r['key']==r['job']['key'] and r['model']==ENGINE['model'] and r['digest']==ENGINE['digest'] and
         r['source']=='local_gemma' and r['train_allowed'] is False and r['rag_allowed'] is False, r['key'])
    return r
def record(kind,key):
    return verify(read(PRIVATE/kind/(key+'.json')))
