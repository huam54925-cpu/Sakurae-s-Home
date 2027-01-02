"""Rebuild totals using persisted timings, distinct inference requests and validation results."""
from batch3 import *
import csv,statistics
def stats():
    stories=read(RUN/'selected.json')
    raw,picks,repairs,decisions=collect(stories)
    judges=[verify(read(p)) for p in (PRIVATE/'judges').glob('*.json')]
    slots_all=[x for s in stories for x in s['slots']]
    sample_info=read(RUN/'sample.json')
    initial=[read(checkpoint_file(s)) for s in plan()]
    perf=PRIVATE/'perf'
    sessions=sorted((read(p) for p in perf.glob('*.json')),key=lambda s:s['started'])
    names=collections.Counter(r['session'] for r in raw+judges)
    need(all(names[s['id']]==s['done'] for s in sessions) and set(names)<={s['id'] for s in sessions},'request ledger')
    gpu=[];cpus=[];rss=[];free=[]
    for s in sessions:
        localgpu=[]
        for row in csv.reader((perf/(s['id']+'-gpu.csv')).read_text('utf8',errors='replace').splitlines()):
            if len(row)==4 and row[1].strip().isdigit():localgpu.append(int(row[1]))
        s['vram_mib']=max(localgpu,default=None);gpu.extend(localgpu)
        for row in csv.reader((perf/(s['id']+'-cpu.csv')).read_text('utf8').splitlines()):
            if len(row)==4:cpus.append(float(row[1]));rss.append(int(row[2]));free.append(int(row[3]))
    def counts(rows):
        return dict(requests=len(rows),seconds=round(sum(x['elapsed_s'] for x in rows),3),
          prompt_tokens=sum(x['usage']['prompt_tokens'] for x in rows),generated_tokens=sum(x['usage']['completion_tokens'] for x in rows))
    # Includes failed format trial in calibration cost. Never double count cached requests.
    train_ids={q['judge'] for v in read(RUN/'calibration.json')['rows'] for q in v['scores'].values()}
    train_ids.update(x['judge'] for x in read(RUN/'tiecal.json')['rows'])
    cal=[r for r in judges if r['key'].startswith('cal-')]
    production=[r for r in judges if not r['key'].startswith('cal-')]
    other=[r for r in cal if r['key'] not in train_ids]
    batches=[]
    for i in range(1,6):
        subset=[s for s in stories if s['theme']==i]
        slots=[x for s in subset for x in s['slots']]
        batchpicks=[selected(x) for x in slots]
        group=[r for r in raw if (int(r['job']['scene'][-3:])-1)//25+1==i]
        batches.append(dict(id=i,theme=THEMES[i-1],scenes=len(subset),lines=len(slots),raw=len(group),
            first=sum(z['n']==1 for z in batchpicks),retry=sum(z['round']>0 for z in batchpicks),
            pending=sum(x['state']=='pending' for x in slots),removed=sum(not x['complete'] for x in initial[(i-1)*25:i*25])))
    starts=collections.Counter(compact(x['text'])[:3] for x in picks)
    ends=collections.Counter(compact(x['text'])[-3:] for x in picks)
    cards=collections.Counter(r['job']['retrieval']['environment'] for r in raw)
    discarded=[s for s in initial if not s['complete']]
    missing=[x['id'] for s in discarded for x in s['slots'] if not x['pick']]
    retries={r['slot'] for r in repairs}
    whole={s['id'] for s in stories if any(x['state']=='pending' for x in s['slots'])}
    all_scores=old.lines(RUN/'scores.jsonl')
    problems=collections.Counter(reason.split(' ')[0] for z in all_scores for reason in z['hard'])
    from rules import MOODS
    result=dict(batches=batches,raw=counts(raw),selected=len(picks),
        generation_openings=sum(not r['job']['parent'] for r in raw),generation_replies=sum(bool(r['job']['parent']) for r in raw),
        first=sum(z['n']==1 for z in picks),other_initial=sum(z['round']==0 and z['n']>1 for z in picks),
        retried_slots=len(retries),retried_final_slots=sum(x['id'] in retries for x in slots_all),
        retry_draws=len(repairs),retry_picks=sum(z['round']>0 for z in picks),
        retry_rounds=dict(collections.Counter(z['round'] for z in picks)),
        replaced=[s['id'] for s in discarded],rejected_slots=missing,discarded_raw=sum(len(x['candidates']) for s in discarded for x in s['slots']),
        automatic=sample_info['auto_selected'],pending=len(sample_info['pending']),pending_stories=len(whole),
        sample=sample_info['sample'],review_lines=sample_info['study_count'],review_stories=len(whole|set(sample_info['sample'])),
        review_if_full=4*len(whole|set(sample_info['sample'])),
        changed_openings=sum(x['id'].endswith('_o') and x['initial_pick']!=x['pick'] for x in slots_all),
        parent_rechecked=sum(bool(x.get('parent_changed')) for x in slots_all),
        grades=dict(collections.Counter(z['score']['grade'] for z in picks)),scores_100=sum(z['score']['total']==100 for z in picks),
        all_drafts_unselected=len(raw)-len(picks),identical_normalized_raw_excess=len(raw)-len({compact(r['output']) for r in raw}),
        unselected_veto=sum(bool(z['score']['veto']) for z in all_scores),
        calls_with_environment=len(raw)-cards[None],environment_usage={k:v for k,v in cards.items() if k},
        calls_with_story_memory=sum(bool(r['job']['retrieval']['memory']) for r in raw),
        distinct_examples=len({k for r in raw for k,_ in r['job']['retrieval']['dialogue']}),
        common_beginnings=starts.most_common(12),common_endings=ends.most_common(12),
        expressions={v:sum(v in z['text'] for z in picks) for v in MOODS},max_length=max(len(z['text']) for z in picks),
        candidate_filter_counts=problems,
        production_judges=counts(production),calibration=counts(cal),calibration_accepted_protocol=counts([r for r in cal if r['key'] in train_ids]),
        calibration_exploration=counts(other),all_judges=counts(judges),all_requests=counts(raw+judges),
        sessions=sessions,session_wall_s=round(sum(s['elapsed_s'] for s in sessions),3),vram_peak_mib=max(gpu),
        free_system_memory_min_mib=min(free),server_peak_rss_mib=max(rss),cpu_mean_pct=round(statistics.mean(cpus),1),
        total_observed_s=round(max(s['started']+s['elapsed_s'] for s in sessions)-min(s['started'] for s in sessions),2),
        diagnostic_flags=len(findings()),revised_picks=sum(x['pick']!=x['initial_pick'] for x in slots_all),
        pending_reasons=collections.Counter(t for x in slots_all for t in x['risks']),author_reviewed=0,
        direct_cloud_dialogue=0,train_allowed=False,rag_allowed=False)
    return result
if __name__=='__main__':
    m=stats()
    save(RUN/'metrics.json',m)
    print({k:m[k] for k in ('raw','selected','first','retry_picks','automatic','pending','production_judges','vram_peak_mib')})
