"""Two concurrent Studio jobs at most; explicit names, no paid automatic re-rolls."""
from pathlib import Path
import argparse,datetime,json,os,subprocess,sys,threading
from concurrent.futures import ThreadPoolExecutor,as_completed

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'

def main():
    p=argparse.ArgumentParser();p.add_argument('--codex',required=True);p.add_argument('ids',nargs='+');a=p.parse_args()
    gate=json.loads((DOC/'RepresentativeQualityGate.json').read_text())
    if not gate.get('technicalCandidateGatePassed'):raise SystemExit('Representative technical gate not passed')
    if (DOC/'ProductionBlocker.json').exists():raise SystemExit('Unresolved production blocker: no new writes allowed')
    m=json.loads((DOC/'ProductionManifest.json').read_text());known={i['id']:i for i in m['items']}
    assert len(set(a.ids))==len(a.ids)
    assert all(n in known and not known[n].get('productionMethod') for n in a.ids)
    run='batch-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')
    folder=DOC/'Batches'/run;folder.mkdir(parents=True)
    (folder/'plan.json').write_text(json.dumps({'ids':a.ids,'maxConcurrent':2,'extraRerolls':0,
                 'referenceCredits':sum(known[n]['referenceGenerationCredits'] for n in a.ids)},indent=2),encoding='utf-8')
    stop=threading.Event();lock=threading.Lock()
    def worker(name):
        row={'id':name,'stages':[]}
        for action in ['generate','export']:
            if stop.is_set() or (DOC/'ProductionBlocker.json').exists():
                row['stoppedBefore']=action;break
            cmd=[sys.executable,str(ROOT/'Tools/TripoStudio/Production.py'),action,name,'--codex',a.codex]
            env=os.environ.copy();env['PYTHONIOENCODING']='utf-8'
            with (folder/(name+'-'+action+'.log')).open('w',encoding='utf-8') as f:
                result=subprocess.run(cmd,cwd=ROOT,env=env,stdout=f,stderr=subprocess.STDOUT,creationflags=subprocess.CREATE_NO_WINDOW)
            row['stages'].append({'action':action,'nativeExitCode':result.returncode})
            with lock:print(json.dumps({'asset':name,'stage':action,'exit':result.returncode}),flush=True)
            if result.returncode:
                stop.set();break
        (folder/(name+'-result.json')).write_text(json.dumps(row,indent=2),encoding='utf-8')
        return row
    results=[]
    with ThreadPoolExecutor(max_workers=2) as pool:
        active={};pending=iter(a.ids)
        for _ in range(2):
            name=next(pending,None)
            if name:active[pool.submit(worker,name)]=name
        while active:
            done=next(as_completed(active));active.pop(done)
            try:results.append(done.result())
            except Exception as e:
                stop.set();results.append({'exceptionType':type(e).__name__})
            if not stop.is_set():
                name=next(pending,None)
                if name:active[pool.submit(worker,name)]=name
    report={'run':run,'requested':a.ids,'results':results,'stopped':stop.is_set(),
            'modelsRerolled':0,'closedPhase':False}
    (folder/'result.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print(json.dumps({'evidence':str(folder),'stopped':stop.is_set(),'completedJobs':len(results)}),flush=True)
    raise SystemExit(2 if stop.is_set() else 0)

if __name__=='__main__':main()
