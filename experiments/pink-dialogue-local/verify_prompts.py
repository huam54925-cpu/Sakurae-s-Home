"""Rebuild the 234 Gemma API requests from fixtures. No inference or network access."""
from draft import HERE, read, jobs_from, make_prefix, conversation, prompt, digest
from engine import read_rows

def verify(name, filename):
    folder = HERE / "results" / name
    settings = read(folder / "settings.json")
    jobs = jobs_from(HERE / filename)
    assert settings["jobs_digest"] == digest(jobs)
    if settings.get("style") == "chat":
        messages = {j["job_id"]: conversation(j) for j in jobs}
        assert settings["prompt_digest"] == digest(messages)
    else:
        prefix = make_prefix()
        assert prefix == settings["prefix"]
        bodies = [prompt(j, prefix) for j in jobs]
        assert settings["prompt_digest"] == digest(bodies)
        messages = {j["job_id"]: [{"role":"user","content":s}] for j,s in zip(jobs,bodies,strict=True)}
    data = read_rows(folder / "raw.jsonl")
    for job, row in zip([j for j in jobs for _ in range(3)], data, strict=True):
        assert job["job_id"] == row["job_id"]
        seed = job["seed"] + 1000003 * (row["candidate"] - 1)
        body = dict(**settings["sampling"], seed=seed, messages=messages[job["job_id"]])
        assert seed == row["seed"] and digest([settings, body]) == row["fingerprint"]
        assert digest(row["output"]) == row["output_digest"]
    print(f"{name}: {len(data)} original requests verified")

if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Run without -O for integrity checks")
    for name, file in (("cpu37","cases.jsonl"), ("chat37","cases.jsonl"),
                       ("intent3","clarify.jsonl"), ("subject1","subject.jsonl")):
        verify(name, file)
