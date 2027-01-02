"""Read-only shape and assistant-span checks. No weight reads, no training."""
from pathlib import Path
import os,sys,json,importlib.metadata as md,hashlib,collections,statistics
os.environ.update(HF_HUB_OFFLINE="1", HF_HUB_DISABLE_TELEMETRY="1")
ROOT=Path(__file__).resolve().parent
def require(ok,label):
    if not ok:raise ValueError(label)
def version(pkg):
    try:return md.version(pkg)
    except md.PackageNotFoundError:return None
def main(folder):
    import torch
    from transformers import AutoTokenizer,AutoConfig,Gemma4ForCausalLM
    d=dict(python=sys.version.split()[0],versions={k:version(k) for k in
      'torch transformers tokenizers accelerate peft bitsandbytes trl safetensors'.split()},
      torch_build=torch.__version__,cuda=torch.cuda.is_available(),base='google/gemma-4-E4B-it',
      revision='4ecc2ba63bcac23ba4a767fc87025b1450f84c9c',trained=False,training_allowed=False)
    d['assets']={k:hashlib.sha256((folder/k).read_bytes()).hexdigest() for k in
        ['config.json','tokenizer_config.json','tokenizer.json','chat_template.jinja']}
    require(d['assets']['config.json']=='33b10c02df3c2e8536cf323d29d53262aaa2f4d11dbe19bc729373fbe90295d4','unknown config')
    tok=AutoTokenizer.from_pretrained(folder,local_files_only=True,trust_remote_code=False)
    d['tokenizer']=type(tok).__name__
    def validate(file):
        lens=[];spans=[]
        for line in file.read_text('utf8').splitlines():
            r=json.loads(line)
            user,answer=r['messages']
            require(user['role']=='user' and answer['role']=='assistant' and not r['train_allowed'],r['id'])
            prefix=tok.apply_chat_template([user],add_generation_prompt=True,tokenize=False,enable_thinking=False)
            full=tok.apply_chat_template([user,answer],add_generation_prompt=False,tokenize=False,enable_thinking=False)
            text=answer['content']
            require(full.startswith(prefix) and full.endswith(text+'<turn|>\n'),'template '+r['id'])
            start=full.rindex(text);end=start+len(text)
            enc=tok(full,add_special_tokens=False,return_offsets_mapping=True)
            mask=[t if a>=start and b<=end and b>a else -100 for t,(a,b) in zip(enc.input_ids,enc.offset_mapping)]
            active=[t for t in mask if t!=-100]
            require(tok.decode(active,clean_up_tokenization_spaces=False)==text,'assistant mask '+r['id'])
            lens.append(len(mask));spans.append(len(active))
        return dict(rows=len(lens),min=min(lens),median=statistics.median(lens),max=max(lens),
            assistant_min=min(spans),assistant_max=max(spans),above_384=sum(n>384 for n in lens),above_512=sum(n>512 for n in lens))
    d['lengths']={}
    for path in [ROOT.parent/'gemma-pilot/data/sft_candidates.jsonl',ROOT/'private/pending.jsonl']:
        if path.is_file():d['lengths'][path.name]=validate(path)
    print(d['lengths'],flush=True)
    cfg=AutoConfig.from_pretrained(folder,local_files_only=True,trust_remote_code=False).text_config
    with torch.device('meta'):
        model=Gemma4ForCausalLM(cfg)
    require(all(p.device.type=='meta' for p in model.parameters()),'unexpected tensors')
    modules=dict(model.named_modules())
    d['attention']={suffix:[n for n in modules if n.endswith('.self_attn.'+suffix) and type(modules[n]) is torch.nn.Linear] for suffix in ['q_proj','v_proj']}
    d['lora_params_rank8']=sum(8*(modules[k].in_features+modules[k].out_features) for names in d['attention'].values() for k in names)
    counts=collections.Counter()
    for name,t in model.named_parameters():
        layer=modules[name.rsplit('.',1)[0]]
        label='embedding' if isinstance(layer,torch.nn.Embedding) else 'linear' if type(layer) is torch.nn.Linear and name!='lm_head.weight' and name.endswith('.weight') else 'rest'
        counts[label]+=t.numel()
    d['params']=dict(counts)
    d['embedding_bf16_gib']=round(counts['embedding']*2/2**30,3)
    d['idealized_text_gib']=round((counts['embedding']*2+counts['rest']*2+counts['linear']*.5)/2**30,3)
    d['optimizer_steps']=0
    print(d['params'],d['embedding_bf16_gib'],d['idealized_text_gib'],{k:len(v) for k,v in d['attention'].items()},d['lora_params_rank8'])
    (ROOT/'run/preflight.json').write_bytes((json.dumps(d,indent=2)+'\n').encode())
if __name__=='__main__':main(Path(sys.argv[1]).resolve())
