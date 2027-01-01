"""Independent local drafting queue. No cloud API, no publishing or training."""
import argparse
import contextlib
import hashlib
import json
import os
from pathlib import Path
import re
import secrets
import socket
import subprocess
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE
import engine

MODELS = {"gemma": "gemma4/e4b-it-q4_K_M", "granite": "granite4.2/8b"}
PREFIX = """写一段中文游戏对白的最后一句。你是小粉，和老朋友闲聊，有自己的小脾气，会接梗。
对方提议的事还没做。直接接他的话，别复述或替他行动。被夸就以被夸的人回应。
只给小粉嘴里说出来的话，约十六个字，最多二十六字。不要解释、旁白、引号、称呼或标签。
下面两段只示范语气：
%s
%s
现在接这段：
"""

def read(path):
    return json.loads(path.read_text("utf-8-sig"))

def make_prefix():
    # Existing reviewed dialogue, independent of letters3. No generated reference answers.
    scenes = read(HERE / "examples.json")
    def example(sid):
        e = scenes[sid]
        return f"小粉：{e['opening']}\n好友：{e['choice']}\n小粉：{e['answer']}"
    return PREFIX % (example("xf02"), example("xf03"))

def prompt(j, prefix):
    return (prefix + f"背景：{j['place']}。{j['facts']}\n小粉：{j['opening']}\n好友：{j['choice']}\n小粉：")

def conversation(j):
    """Pair actual user and assistant turns; the friend speaks last."""
    scenes = read(HERE / "examples.json")
    def example(sid):
        e = scenes[sid]
        return [{"role": "user", "content": f"你刚说：{e['opening']}\n我说：{e['choice']}"},
                {"role": "assistant", "content": e["answer"]}]
    instruction = ("你是小粉，和我相处很自在。说话温柔随意，偶尔有点俏皮，句子短，像朋友面对面说话。"
                   "用第一人称回应我最后一句，别把打算说成做完了。只输出你说的这句中文，十到二十个字，带句末标点。\n")
    turns = example("xf02") + example("xf03")
    turns[0]["content"] = instruction + turns[0]["content"]
    turns.append({"role": "user", "content": f"这次在{j['place']}。{j['facts']}\n你刚说：{j['opening']}\n我说：{j['choice']}"})
    return turns

def digest(obj):
    return hashlib.sha256(json.dumps(obj, ensure_ascii=False, sort_keys=True).encode()).hexdigest()

def jobs_from(path):
    jobs = [json.loads(l) for l in path.read_text("utf-8-sig").splitlines() if l.strip()]
    seen = set()
    if not jobs:
        raise ValueError("空队列")
    for j in jobs:
        key = j["job_id"]
        if not re.fullmatch("[a-zA-Z0-9_-]{1,90}", key) or key.lower() in seen:
            raise ValueError("编号重复或非法 " + key)
        seen.add(key.lower())
        for k in ("place","facts","opening","choice"):
            if not j[k].strip() or "<|" in j[k] or "<turn|" in j[k]:
                raise ValueError(f"{key} 的 {k} 无效")
        if type(j["seed"]) is not int or not 0 <= j["seed"] < 2**31:
            raise ValueError("seed 应为非负整数，且小于 2^31")
    return jobs

def resolve_model(name):
    tag = MODELS[name]
    manifest = read(engine.STORE / "manifests/registry.ollama.ai/library" / tag)
    layer = next(layer for layer in manifest["layers"] if layer["mediaType"].endswith(".model"))
    dg = layer["digest"]
    if not re.fullmatch(r"sha256:[0-9a-f]{64}", dg):
        raise ValueError("本地模型标识无效")
    path = engine.STORE / "blobs" / dg.replace(":", "-")
    if path.stat().st_size != layer["size"]:
        raise ValueError(f"本地模型不完整 {path}")
    return path, dg

FLAGS = getattr(subprocess, "CREATE_NO_WINDOW", 0)
def stop(proc):
    if proc.poll() is None:
        proc.terminate()
        try:
            proc.wait(timeout=10)
        except subprocess.TimeoutExpired:
            proc.kill()
            proc.wait()

@contextlib.contextmanager
def monitor(path):
    with path.open("wb") as out:
        try:
            proc = subprocess.Popen(["nvidia-smi", "--query-gpu=timestamp,memory.used,memory.free,utilization.gpu",
                                     "--format=csv,noheader,nounits", "-lms", "500"],
                                    stdout=out, stderr=subprocess.DEVNULL, creationflags=FLAGS)
        except OSError:
            proc = None
        try:
            yield
        finally:
            if proc is not None:
                stop(proc)

def vram(path):
    values = []
    for line in path.read_text("utf8", errors="replace").splitlines():
        parts = line.split(",")
        if len(parts) == 4 and parts[1].strip().isdigit():
            values.append(int(parts[1]))
    return dict(samples=len(values), first_mib=values[0] if values else None,
                max_mib=max(values, default=None), last_mib=values[-1] if values else None)

@contextlib.contextmanager
def serve(model, args, log):
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    key = secrets.token_hex(24)
    client = engine.Client(port, key)
    cmd = [engine.BIN, "-m", model, "--host", "127.0.0.1", "--port", port, "--api-key", key,
           "-np", 1, "-ngl", args.layers, "-t", args.threads, "-tb", args.threads,
           "-c", 1024, "-b", 128, "-ub", 128, "--fit", "off", "--no-webui", "--no-warmup",
           "--offline", "--cache-ram", 0, "--reasoning", "off", "--swa-full", "--no-repack"]
    env = os.environ.copy()
    if args.layers == 0:
        env.pop("GGML_BACKEND_PATH", None)
        env["CUDA_VISIBLE_DEVICES"] = "-1"
        cmd += ["-dev", "none", "--no-kv-offload", "--no-op-offload"]
    else:
        cuda = engine.BIN.parent / "cuda_v13"
        env["GGML_BACKEND_PATH"] = str(cuda / "ggml-cuda.dll")
        env["PATH"] = os.pathsep.join([str(cuda), str(engine.BIN.parent), env["PATH"]])
        cmd += ["-dev", "CUDA0"]
    with log.open("wb") as out:
        proc = subprocess.Popen(list(map(str, cmd)), env=env, cwd=ROOT, stdout=out,
                                stderr=subprocess.STDOUT,
                                creationflags=FLAGS | getattr(subprocess, "BELOW_NORMAL_PRIORITY_CLASS", 0))
        try:
            for _ in range(480):
                if proc.poll() is not None:
                    raise RuntimeError(f"本地推理进程已退出，见 {log}")
                try:
                    if client.s.get(client.url + "/health", timeout=2).ok:
                        break
                except engine.requests.RequestException:
                    pass
                time.sleep(.25)
            else:
                raise TimeoutError(log)
            yield client
        finally:
            client.s.close()
            stop(proc)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--jobs", type=Path, default=HERE / "cases.jsonl")
    parser.add_argument("--run", required=True, help="新建或继续实验，名称仅用英文、数字、下划线和短横线")
    parser.add_argument("--model", choices=MODELS, default="gemma")
    parser.add_argument("--style", choices=["script", "chat"], default="chat")
    parser.add_argument("--threads", type=int, default=6, choices=range(1, 13))
    parser.add_argument("--layers", type=int, default=0, help="0 强制 CPU，正数为 GPU 层数")
    parser.add_argument("--n", type=int, default=1, choices=[1, 2, 3], help="每题目标总数，含缓存")
    parser.add_argument("--only", nargs="+", help="只对指定的任务编号补抽")
    parser.add_argument("--limit", type=int, help="只跑前几题")
    args = parser.parse_args()
    if not re.fullmatch("[a-zA-Z0-9_-]{1,60}", args.run) or not 0 <= args.layers <= 100:
        parser.error("检查 --run 和 --layers")
    jobs = jobs_from(args.jobs)
    prefix = make_prefix() if args.style == "script" else ""
    messages = {j["job_id"]: (conversation(j) if args.style=="chat" else
                [dict(role="user", content=prompt(j, prefix))]) for j in jobs}
    model, dg = resolve_model(args.model)
    sample = dict(max_tokens=54, temperature=0.72, top_p=0.91, top_k=45, min_p=0.04,
                  repeat_penalty=1.03, stream=False, cache_prompt=True,
                  chat_template_kwargs=dict(enable_thinking=False), stop=["\n"])
    settings = dict(model=MODELS[args.model], digest=dg, layers=args.layers, threads=args.threads,
                    sampling=sample, jobs_digest=digest(jobs), prefix=prefix, api="v1/chat/completions",
                    version=1, prompt_digest=digest([prompt(j, prefix) for j in jobs]))
    if args.style == "chat":
        settings.update(style="chat", version=2, prompt_digest=digest(messages), examples=next(iter(messages.values()))[:-1])
    dest = HERE / "reruns" / args.run
    raw = dest / "raw"
    raw.mkdir(parents=True, exist_ok=True)
    cfg = dest / "settings.json"
    if cfg.exists():
        if read(cfg) != settings or read(dest / "jobs.json") != jobs:
            parser.error("题目或设置有变，请另取 --run 名称以免混用结果")
    else:
        engine.dump(dest / "jobs.json", jobs)
        engine.dump(cfg, settings)
    if args.only:
        unknown = set(args.only) - {j["job_id"] for j in jobs}
        if unknown:
            parser.error(f"未找到 {unknown}")
        jobs = [j for j in jobs if j["job_id"] in args.only]
    if args.limit is not None:
        jobs = jobs[:args.limit]
    todo = []
    for job in jobs:
        for i in range(args.n):
            path = raw / f"{job['job_id']}.{i+1}.json"
            seed = job["seed"] + i * 1000003
            body = dict(**sample, seed=seed, messages=messages[job["job_id"]])
            fingerprint = digest([settings, body])
            if path.exists():
                rec = read(path)
                if rec["fingerprint"] != fingerprint or rec["output_digest"] != digest(rec["output"]):
                    raise ValueError(f"记录不匹配 {path}")
            else:
                todo.append((job["job_id"], i+1, path, fingerprint, body))
    print(f"{len(jobs)} 题，需新增 {len(todo)} 条", flush=True)
    if not todo:
        return
    log = dest / (time.strftime("%Y%m%d-%H%M%S") + "-" + secrets.token_hex(2))
    start = time.monotonic()
    report = dict(tasks=len(todo), finished=0)
    try:
        with monitor(log.with_suffix(".csv")), serve(model, args, log.with_suffix(".log")) as client:
            report["load_s"] = round(time.monotonic()-start, 3)
            for k, (jid, idx, path, fp, body) in enumerate(todo, 1):
                t = time.monotonic()
                res = client.request("v1/chat/completions", body)
                choice = res["choices"][0]
                answer = choice["message"].get("content") or ""
                rec = dict(job_id=jid, candidate=idx, fingerprint=fp, seed=body["seed"],
                           output=answer, output_digest=digest(answer), finish=choice["finish_reason"],
                           seconds=round(time.monotonic()-t, 3), timings=res.get("timings", {}))
                engine.dump(path, rec)
                report["finished"] = k
                print(f"{k}/{len(todo)} {jid}.{idx} {rec['seconds']}s {answer}", flush=True)
    finally:
        report.update(total_s=round(time.monotonic()-start, 3), gpu=vram(log.with_suffix(".csv")))
        engine.dump(log.with_suffix(".json"), report)
        print(report, flush=True)

if __name__ == "__main__":
    main()
