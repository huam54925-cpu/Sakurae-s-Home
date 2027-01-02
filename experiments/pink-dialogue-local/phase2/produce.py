"""One offline llama-server slot. CLI stages are resumable. No model downloads."""
from design import *
import time,sys,os,types,subprocess,threading,contextlib
import psutil
sys.path.insert(0,str(ROOT.parent))
import draft
@contextlib.contextmanager
def cpu(path):
    event=threading.Event()
    def watch():
        psutil.cpu_percent()
        with path.open('w',encoding='utf8') as f:
            f.write('elapsed_s,system_cpu_pct,server_rss_mib\n')
            start=time.monotonic()
            while not event.wait(.50):
                rss=0
                for p in psutil.Process().children():
                    try:
                        if 'llama-server' in p.name():rss+=p.memory_info().rss
                    except psutil.Error:pass
                print(round(time.monotonic()-start,2),psutil.cpu_percent(),round(rss/2**20),sep=',',file=f,flush=True)
    t=threading.Thread(target=watch,daemon=True)
    t.start()
    try:yield
    finally:event.set();t.join()
def run(stage):
    work=jobs(stage)
    rawdir=RUN/'raw';rawdir.mkdir(exist_ok=True,parents=True)
    freeze(RUN/'scenes.json',SCENES);freeze(RUN/'scope.json',SCOPE)
    model,dg=draft.resolve_model('gemma')
    need(dg==ENGINE['digest'] and ENGINE['adapter'] is None and draft.engine.BIN.is_file(),'local model / server')
    freeze(RUN/'engine.json',dict(**ENGINE,threads=6,layers=99,slots=1))
    rest=[]
    for j in work:
        if (rawdir/(j['key']+'.json')).exists():
            a=record(j['key'])
            need(a['input_hash']==digest(j) and a['output_hash']==digest(a['output']),j['key'])
        else:rest.append(j)
    if not rest:print(stage,'nothing pending');return
    need(len(list(rawdir.glob('*.json')))+len(rest)<=327,'batch bound')
    free=int(subprocess.check_output(['nvidia-smi','--query-gpu=memory.free','--format=csv,noheader,nounits'],text=True).strip())
    need(free>=4000,'GPU memory busy')
    h=hashlib.sha256()
    with model.open('rb') as f:
        for block in iter(lambda:f.read(8388608),b''):h.update(block)
    need('sha256:'+h.hexdigest()==dg,'GGUF changed')
    perf=RUN/'perf';perf.mkdir(exist_ok=True)
    name=stage+'-'+str(time.time_ns())
    t0=time.monotonic()
    summary=dict(name=name,queued=len(rest),done=0,free_start_mib=free)
    try:
        with cpu(perf/(name+'-cpu.csv')),draft.monitor(perf/(name+'-gpu.csv')),draft.serve(model,types.SimpleNamespace(layers=99,threads=6),perf/(name+'.log')) as c:
            summary['load_s']=round(time.monotonic()-t0,3)
            for i,j in enumerate(rest,1):
                t=time.monotonic()
                resp=c.request('v1/chat/completions',dict(ENGINE['params'],seed=j['seed'],messages=j['messages']))
                ans=resp['choices'][0]
                out=ans['message'].get('content') or ''
                elapsed=round(time.monotonic()-t,4)
                row=dict(**j,source='local_gemma',model=ENGINE['model'],digest=dg,session=name,
                    elapsed_s=elapsed,output=out,text=out.strip().strip('“”"'),finish=ans['finish_reason'],
                    timings=resp.get('timings',{}),usage=resp.get('usage',{}),
                    input_hash=digest(j),output_hash=digest(out),train_allowed=False,rag_allowed=False)
                freeze(rawdir/(j['key']+'.json'),row)
                summary['done']=i
                if i in (1,len(rest)) or i%25==0:print(i,len(rest),j['key'],elapsed,flush=True)
    finally:
        summary['total_s']=round(time.monotonic()-t0,3)
        print(summary,flush=True);save(perf/(name+'.json'),summary)
if __name__=='__main__':run(sys.argv[1])
