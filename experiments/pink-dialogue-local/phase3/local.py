"""Local only. One low priority llama.cpp process using Phase 2's exact server flags."""
from common import *
import draft, psutil, subprocess, types, threading, contextlib

@contextlib.contextmanager
def sample(path):
    done=threading.Event()
    def watch():
        psutil.cpu_percent()
        with path.open('w') as out:
            while not done.wait(.5):
                rss=0
                for p in psutil.Process().children():
                    try:
                        if 'llama-server' in p.name(): rss+=p.memory_info().rss
                    except psutil.Error:pass
                print(time.time(),psutil.cpu_percent(),rss//2**20,psutil.virtual_memory().available//2**20,
                      sep=',',file=out,flush=True)
    t=threading.Thread(target=watch,daemon=True)
    t.start()
    try:yield
    finally:done.set();t.join()

class Runtime:
    def __init__(self, mode='run', offline=False):
        self.mode=mode
        self.offline=offline
        self.client=None
        self.stack=None
        self.count=0
        self.level=0
        self.perf=PRIVATE/'perf'
    def __enter__(self):return self
    def __exit__(self,*exc): self.close()
    def close(self):
        if self.stack:
            self.stack.close()
            self.summary.update(done=self.count,elapsed_s=round(time.monotonic()-self.start,3))
            save(self.perf/(self.sid+'.json'),self.summary)
            self.stack=self.client=None
    def connect(self):
        if self.client:return
        need(not self.offline, 'missing offline job')
        if not hasattr(self,'model'):
            self.model,dg=draft.resolve_model('gemma')
            need(dg==ENGINE['digest'] and draft.engine.BIN.is_file(),'model or llama-server unavailable')
            h=hashlib.sha256()
            with self.model.open('rb') as f:
                for chunk in iter(lambda:f.read(8388608),b''):h.update(chunk)
            need('sha256:'+h.hexdigest()==dg, 'GGUF mismatch')
            freeze(PRIVATE/'engine.json',dict(**ENGINE,verified_sha256=dg,server_sha256=hashlib.sha256(draft.engine.BIN.read_bytes()).hexdigest()))
        try:
            free=int(subprocess.check_output(['nvidia-smi','--query-gpu=memory.free','--format=csv,noheader,nounits'],
                                             text=True,creationflags=draft.FLAGS).splitlines()[0].strip())
        except (OSError,ValueError,subprocess.SubprocessError):free=0
        self.level=max(self.level,0 if free>=4000 else 1 if free>=2800 else 2)
        need(psutil.virtual_memory().available>7*2**30,'RAM busy')
        self.perf.mkdir(parents=True,exist_ok=True)
        while self.level<3:
            layers=[99,20,0][self.level]
            self.start=time.monotonic();self.sid=self.mode+'-'+str(time.time_ns())
            self.stack=contextlib.ExitStack();self.count=0
            self.summary=dict(id=self.sid,layers=layers,free_start_mib=free,started=time.time())
            self.stack.enter_context(sample(self.perf/(self.sid+'-cpu.csv')))
            self.stack.enter_context(draft.monitor(self.perf/(self.sid+'-gpu.csv')))
            try:
                self.client=self.stack.enter_context(draft.serve(self.model,types.SimpleNamespace(layers=layers,threads=6),self.perf/(self.sid+'.log')))
                self.summary.update(load_s=round(time.monotonic()-self.start,3))
                event('ready',**self.summary)
                return
            except (RuntimeError,TimeoutError) as e:
                event('fallback',error=str(e),layers=layers)
                self.close();self.level+=1
                if self.level>=3:raise
        raise RuntimeError('no backend')
    def ask(self, job):
        p=PRIVATE/job['kind']/(job['key']+'.json')
        if p.exists():return verify(read(p),job)
        if self.offline:raise FileNotFoundError(p)
        for attempt in range(3):
            self.connect()
            t=time.monotonic()
            try:
                res=self.client.request('v1/chat/completions',dict(job['params'],seed=job['seed'],messages=job['messages']))
                break
            except (ValueError,draft.engine.requests.RequestException) as e:
                event('request_error',key=job['key'],error=str(e),session=self.sid)
                if attempt>=2 or '400' in str(e)[:8]:raise
                self.close()
                self.level=min(self.level+1,2)
        ans=res['choices'][0];out=ans['message'].get('content') or ''
        r=dict(job=job,key=job['key'],source='local_gemma',model=ENGINE['model'],digest=ENGINE['digest'],
               session=self.sid,elapsed_s=round(time.monotonic()-t,5),output=out,finish=ans['finish_reason'],
               usage=res.get('usage',{}),timings=res.get('timings',{}),input_hash=digest(job),output_hash=digest(out),
               train_allowed=False,rag_allowed=False)
        freeze(p,r)
        self.count+=1
        return r
