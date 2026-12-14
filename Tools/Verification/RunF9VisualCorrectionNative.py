"""Launch the new cumulative player only, with real OS exit tracking and isolated saves."""
from pathlib import Path
import argparse,datetime,json,subprocess,time
R=Path(__file__).resolve().parents[2]
E=R/'Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01'
EXE=R/'Builds/Windows/edrath-f9-cumulative-20261125-01/Edrath.exe'
def main():
    p=argparse.ArgumentParser();p.add_argument('mode',choices=['visual','regional','resume','atlas']);p.add_argument('--name',required=True);p.add_argument('--save');p.add_argument('--hold',action='store_true');a=p.parse_args();receipt=json.loads((E/'edrath-f9-cumulative-20261125-01.json').read_text(encoding='utf-8-sig'));assert receipt['result']=='Succeeded' and receipt['errors']==0 and EXE.is_file()
    out=E/a.name;assert not out.exists(),'Preserve old native evidence';out.mkdir();flags={'visual':'-edrath-visual-corrections-verify','regional':'-edrath-regional-implementation-verify','resume':'-edrath-regional-implementation-resume','atlas':'-edrath-phase8-verify'}
    args=[str(EXE),'-force-d3d11','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',str(out/'Player.log'),flags[a.mode],str(out)]
    if a.mode=='resume':assert a.save and Path(a.save).is_dir();args+=['-edrath-campaign-root',str(Path(a.save).resolve())]
    if a.hold:assert a.mode=='visual';args+=['-edrath-review-hold']
    startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=subprocess.SW_HIDE
    launched=datetime.datetime.now(datetime.timezone.utc).isoformat();child=subprocess.Popen(args,cwd=R,stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,startupinfo=startup)
    row={'mode':a.mode,'startedUtc':launched,'pid':child.pid,'command':args,'batchGraphics':False,'startupHidden':True,'exitCode':None,'scope':'Actual native window with isolated fixtures. Offscreen camera/atlas captures are labelled separately; no physical gamepad or human-art approval inferred.'};launch=out/'Launch.json';launch.write_text(json.dumps(row,indent=2),encoding='utf8');print('Native',a.mode,'PID',child.pid,flush=True);start=time.monotonic();review_notice=False
    while child.poll() is None:
        if time.monotonic()-start>1800:row['timeout']=True;launch.write_text(json.dumps(row,indent=2),encoding='utf8');raise TimeoutError('Player still running; inspect before interrupting')
        result=out/'result.json'
        if result.exists() and not review_notice:
            try:d=json.loads(result.read_text(encoding='utf-8-sig'))
            except (OSError,json.JSONDecodeError):d={}
            if d.get('awaitingReview'):print('READY_FOR_VISUAL_REVIEW',out,flush=True);review_notice=True
        time.sleep(.5)
    row.update(exitCode=child.returncode,finishedUtc=datetime.datetime.now(datetime.timezone.utc).isoformat());launch.write_text(json.dumps(row,indent=2),encoding='utf8');result=out/'result.json';assert result.is_file(),'No native result';d=json.loads(result.read_text(encoding='utf-8-sig'));print('Native',a.mode,'exit',child.returncode,'passed',d.get('passed'),'failed',d.get('failed'),'errors',d.get('runtimeErrors'),flush=True);assert child.returncode==0 and d.get('completed') and d.get('failed')==0 and d.get('runtimeErrors',0)==0 and not d.get('awaitingReview',False)
if __name__=='__main__':main()
