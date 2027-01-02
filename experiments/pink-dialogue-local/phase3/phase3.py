"""Single-machine CLI. No publishing, model downloads, corpus upgrades or training."""
from common import *
import argparse
def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('step',choices=['plan','calibrate','generate','review','pack','test','verify','all'])
    parser.add_argument('--through',type=int,choices=range(1,6),default=5)
    parser.add_argument('--pilot',action='store_true')
    a=parser.parse_args()
    if a.step=='plan':
        from design3 import plan
        from rules import inspect_plan
        for alternate in (False,True):
            scenes=plan(alternate)
            print('替补' if alternate else '原计划',len(scenes),inspect_plan(scenes))
        return
    if a.step in ('all','calibrate'):
        from local import Runtime
        from judge import calibrate, calibrate_ties
        with Runtime('cal') as rt:
            freeze(RUN/'calibration.json',calibrate(rt))
            freeze(RUN/'tiecal.json',calibrate_ties(rt))
    if a.step in ('all','generate'):
        from produce import main as produce
        produce(a.through,a.pilot)
        if a.pilot or a.through<5 or (ROOT/'PAUSE').exists():return
    if a.step in ('all','review'):
        from refine import inputs,refine
        from local import Runtime
        import closeout
        with Runtime('fix') as rt:
            save(RUN/'refined.json',refine(rt,*inputs()))
        closeout.main()
        import settle
        settle.main()
    if a.step in ('all','pack'):
        from batch3 import build
        from metrics3 import stats
        build()
        save(RUN/'metrics.json',stats())
    if a.step in ('all','test'):
        from test_game import run
        run()
    if a.step in ('all','verify'):
        from check3 import check,equivalent
        from metrics3 import stats
        result=check()
        if a.step=='all':save(RUN/'checks.json',result)
        else:equivalent(result,read(RUN/'checks.json'),'validation report')
        equivalent(stats(),read(RUN/'metrics.json'),'metrics')
        print(result)
if __name__=='__main__':main()
