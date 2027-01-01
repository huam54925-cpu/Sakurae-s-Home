"""Local-only helper for the exact Ollama GGUF. Does not change Ollama configuration."""
from pathlib import Path
import os, json, subprocess, time, secrets, socket, contextlib, shutil
import requests
ROOT=Path(__file__).resolve().parent
TAG='gpt-oss-20b-abliterated:Q4_K_M'
STORE=Path(os.environ.get('PINK_OLLAMA_MODELS',os.environ.get('OLLAMA_MODELS', Path.home()/'.ollama'/'models')))
MANIFEST=STORE/'manifests/registry.ollama.ai/library/gpt-oss-20b-abliterated/Q4_K_M'
MODEL_ID='67cbe975b6d742aa022cde70e571ee1e6dd24966d8171a4c5599492d43ee16f3'
MODEL=STORE/'blobs'/('sha256-'+MODEL_ID)
BIN=Path(os.environ.get('PINK_LLAMA',shutil.which('llama-server') or 'llama-server'))
CACHE=ROOT/'reruns'
END='<|return|>'
def frame(prompt):
    return '<|start|>user<|message|>'+prompt+'<|end|><|start|>assistant<|channel|>final<|message|>'
def read_rows(file):
    return [json.loads(l) for l in Path(file).read_text('utf8').splitlines() if l.strip()]
def dump(file,obj):
    file=Path(file)
    tmp=file.with_name(file.name+'.part')
    tmp.write_text(json.dumps(obj,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
    tmp.replace(file)
class Client:
    def __init__(self,port,key):
        self.s=requests.Session()
        self.s.trust_env=False
        self.s.headers.update({'Authorization':'Bearer '+key})
        self.url='http://127.0.0.1:'+str(port)
    def request(self,path,body=None):
        resp=self.s.request('GET' if body is None else 'POST',self.url+'/'+path,json=body,timeout=240,allow_redirects=False)
        if not resp.ok:raise ValueError((resp.status_code,resp.text[:400]))
        return resp.json()
    def tokenize(self,s):
        return self.request('tokenize',dict(content=s,add_special=False,parse_special=True))['tokens']
    def hidden(self,ids):
        return self.request('embedding',dict(content=ids,embd_normalize=-1))[0]['embedding']
@contextlib.contextmanager
def engine(emb=False,adapter=None):
    layer=next(l for l in json.loads(MANIFEST.read_text())['layers'] if l['mediaType'].endswith('.model'))
    assert layer['digest']=='sha256:'+MODEL_ID and layer['size']==MODEL.stat().st_size, 'Local GGUF mismatch'
    with socket.socket() as sock:
        sock.bind(('127.0.0.1',0))
        port=sock.getsockname()[1]
    key=secrets.token_hex(24)
    slots=1 if emb else int(os.environ.get('PINK_SLOTS','1'))
    args=[BIN,'-m',MODEL,'--host','127.0.0.1','--port',str(port),'--api-key',key,
          '-ngl',os.environ.get('PINK_LAYERS','9'),'-np',str(slots),'-t','8','-tb','12',
          '-c',str(2048*slots),'-b','512','-ub','512','--no-webui','--no-warmup','--cache-ram','0']
    if emb:args+=['--pooling','none','--embedding','--embd-normalize','-1']
    if adapter:args+=['--lora',Path(adapter).resolve()]
    env=os.environ.copy()
    cuda=BIN.parent/'cuda_v13'
    if (cuda/'ggml-cuda.dll').exists():
        env['PATH']=os.pathsep.join([str(cuda),str(BIN.parent),env['PATH']])
        env['GGML_BACKEND_PATH']=str(cuda/'ggml-cuda.dll')
    log=CACHE/('hidden.log' if emb else 'generate.log')
    client=Client(port,key)
    with log.open('w') as out:
        proc=subprocess.Popen([str(a) for a in args],env=env,cwd=ROOT,stdout=out,stderr=subprocess.STDOUT,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
        try:
            for _ in range(360):
                if proc.poll() is not None: raise RuntimeError('Server stopped. See '+str(log))
                try:
                    if client.s.get(client.url+'/health',timeout=2).ok: break
                except requests.RequestException:pass
                time.sleep(.35)
            else: raise TimeoutError(log)
            yield client
        finally:
            client.s.close()
            if proc.poll() is None:
                proc.terminate()
                try:proc.wait(10)
                except subprocess.TimeoutExpired:proc.kill();proc.wait()
