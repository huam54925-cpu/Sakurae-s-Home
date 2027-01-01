"""Prompt framing and sampler used for the historical 20B model."""
from pathlib import Path
import json
from engine import frame, dump

D = Path(__file__).resolve().parent / "baseline"
ROLE_PROMPT = (D / 'prompt_role.txt').read_text('utf8').strip()
BRANCH_TEMPLATE = (D / 'prompt_branch.txt').read_text('utf8').strip()


def choose_adapter():
    return D / "pink-head.gguf"


def make_params(seed, scale=0.12):
    return dict(
        lora=[dict(id=0, scale=scale)],
        temperature=0.48,
        top_p=0.90,
        top_k=35,
        min_p=0.04,
        repeat_penalty=1.10,
        repeat_last_n=48,
        n_predict=48,
        cache_prompt=True,
        seed=seed,
        stop=['\n', '<|return|>', '<|end|>', '<|start|>', '玩家：', '小粉：', '选项'],
        grammar='root ::= [一-龥，、…「」？！。～]{3,46} [。！？]\n',
    )


def run_job(model, job, out_dir, adapter_sha, scale):
    dest = out_dir / f"{job['job_id']}.json"
    if dest.exists():
        existing = json.loads(dest.read_text('utf8'))
        if existing.get('adapter_sha256') == adapter_sha and existing.get('output'):
            return 'cached'
    prompt = ROLE_PROMPT + '\n\n' + BRANCH_TEMPLATE.format(
        place=job['place'],
        action=job['action'],
        happened=job['happened'],
        not_happened=job['not_happened'],
        promise=job.get('promise', '无'),
        opening=job['opening'],
        choice=job['choice'],
    )
    body = dict(prompt=model.tokenize(frame(prompt)), **make_params(job['seed'], scale))
    resp = model.request('completion', body)
    text = resp['content'].strip()
    rec = dict(
        job_id=job['job_id'],
        scene_id=job['scene_id'],
        branch=job['branch'],
        choice=job['choice'],
        opening=job['opening'],
        output=text,
        stop=resp.get('stop_type'),
        timings=resp.get('timings'),
        adapter_sha256=adapter_sha,
        parameters=make_params(job['seed'], scale),
    )
    dump(dest, rec)
    return 'new'
