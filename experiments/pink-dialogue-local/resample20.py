"""Reuse 36 original first draws. Only change seeds for 72 additional draws.
No release output is opened for writing. Intended solely for this small comparison.
"""
from concurrent.futures import ThreadPoolExecutor, as_completed
import argparse
import ctypes
import hashlib
import os
import subprocess
import time
from draft import HERE, read, monitor, vram, engine, digest

SNAPSHOT = HERE / "results/oss36"
OUT = HERE / "reruns/oss36"
import generate_local as legacy

def check_room():
    class Status(ctypes.Structure):
        _fields_=[("length",ctypes.c_ulong), ("load",ctypes.c_ulong),
                 ("total",ctypes.c_ulonglong), ("avail",ctypes.c_ulonglong),
                 ("extra",ctypes.c_ulonglong*5)]
    status=Status()
    status.length=ctypes.sizeof(status)
    if not ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(status)):
        raise OSError("无法获取可用内存")
    card = subprocess.check_output(["nvidia-smi", "--query-gpu=memory.free,utilization.gpu", "--format=csv,noheader,nounits"], text=True).strip().split(",")
    print("Before run", int(status.avail / 2**20), "MiB RAM free; GPU free MiB and utilization",card,flush=True)
    if status.avail < 14 * 2**30 or int(card[0]) < 6400 or int(card[1]) >= 50:
        raise RuntimeError("系统忙，稍后再测")

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--check",action="store_true",help="Verify prompts, sampling and adapter without inference.")
    args = p.parse_args()
    if not __debug__:
        raise RuntimeError("Run without -O for integrity checks")
    snapshot = read(SNAPSHOT / "config.json")
    selected = snapshot["jobs"]
    assert len(selected)==len({j["job_id"] for j in selected})==36
    adapter=legacy.choose_adapter()
    sha=hashlib.sha256(adapter.read_bytes()).hexdigest()
    cfg=snapshot["base"]
    assert (cfg["layers"],cfg["slots"],cfg["scale"],cfg["adapter_sha256"],cfg["base_sha256"]) == (6,2,.12,sha,engine.MODEL_ID)
    assert snapshot["prompt_hash"]==digest([legacy.ROLE_PROMPT,legacy.BRANCH_TEMPLATE])
    records=engine.read_rows(SNAPSHOT / "draw1.jsonl")
    for rec,j in zip(records,selected,strict=True):
        assert rec["job_id"]==j["job_id"] and rec["parameters"]==legacy.make_params(j["seed"],.12)
    if args.check:
        print("36 historical jobs, sampler, prompts and adapter verified")
        return
    if os.name != "nt":
        p.error("This historical hardware profile requires Windows and NVIDIA. Use --check for offline checks.")
    OUT.mkdir(parents=True,exist_ok=True)
    config=snapshot
    if (OUT/"config.json").exists():
        assert read(OUT/"config.json")==config
    else:
        engine.dump(OUT/"config.json",config)
    todo=[]
    for k in (2,3):
        folder=OUT/f"draw{k}"
        folder.mkdir(exist_ok=True)
        for j in selected:
            job={**j,"seed":j["seed"]+(k-1)*1000003}
            path=folder/(j["job_id"]+".json")
            if path.is_file():
                assert read(path)["parameters"]==legacy.make_params(job["seed"],.12)
            else:
                todo.append((job,folder))
    if not todo:
        return
    check_room()
    engine.CACHE=OUT
    os.environ["PINK_LAYERS"]="6"
    os.environ["PINK_SLOTS"]="2"
    log=OUT/time.strftime("%Y%m%d-%H%M%S")
    report=dict(tasks=len(todo),finished=0)
    start=time.monotonic()
    try:
        with monitor(log.with_suffix(".csv")), engine.engine(adapter=adapter) as model:
            report["load_s"]=round(time.monotonic()-start,3)
            with ThreadPoolExecutor(max_workers=2) as pool:
                futures=[pool.submit(legacy.run_job,model,j,folder,sha,.12) for j,folder in todo]
                for idx,f in enumerate(as_completed(futures),1):
                    result=f.result()
                    assert result=="new"
                    report["finished"]=idx
                    if idx%6==0:
                        print(idx,"/",len(todo),round(time.monotonic()-start,2),flush=True)
    finally:
        report.update(total_s=round(time.monotonic()-start,3),gpu=vram(log.with_suffix(".csv")))
        engine.dump(log.with_suffix(".json"),report)
        print(report,flush=True)

if __name__=="__main__":
    main()
