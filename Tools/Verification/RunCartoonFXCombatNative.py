from pathlib import Path
import sys,subprocess,json,time
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'
def main():
    build,identifier=sys.argv[1:3]
    if not all(s.replace('-','').isalnum() for s in (build,identifier)):raise ValueError('Safe ids required')
    exe=ROOT/'Builds/Windows'/build/'Edrath.exe';destination=BASE/identifier
    if not exe.exists() or destination.exists():raise RuntimeError('Existing build and fresh run required')
    destination.mkdir();args=[str(exe),'-batchmode','-screen-width','1280','-screen-height','720','-edrath-cfx-verify',str(destination),'-logFile',str(destination/'Player.log')]
    (destination/'launch.json').write_text(json.dumps({'utcStart':time.time(),'args':args,'window':'batchmode, no user window activation'},indent=2),encoding='utf8')
    start=time.time();proc=subprocess.Popen(args,cwd=exe.parent,creationflags=subprocess.CREATE_NO_WINDOW);code=proc.wait(timeout=360)
    result=json.loads((destination/'result.json').read_text(encoding='utf8')) if (destination/'result.json').exists() else {'success':False,'error':'Missing fresh native verdict'}
    verdict={'exitCode':code,'seconds':time.time()-start,**result};(destination/'exit.json').write_text(json.dumps(verdict,indent=2),encoding='utf8');print(json.dumps(verdict))
    assert code==0 and result['success'],verdict
if __name__=='__main__':main()
