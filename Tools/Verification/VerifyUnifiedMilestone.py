"""Run the already-built canonical executable in-place; never copy a project/build.
Uses the project's existing Blender Python (stdlib only). Every evidence ID is fresh.
"""
import argparse,datetime,json,pathlib,subprocess,time

ROOT=pathlib.Path(__file__).resolve().parents[2]
EVIDENCE=ROOT/'Docs/Architecture/Evidence/Consolidation_20261117_01'
p=argparse.ArgumentParser()
p.add_argument('build',help='Existing folder name in Builds/Windows')
p.add_argument('run_id')
p.add_argument('--mode',choices=('integrated','resume','reference'),default='integrated')
p.add_argument('--campaign-root',type=pathlib.Path)
args=p.parse_args()
if pathlib.Path(args.build).name!=args.build or pathlib.Path(args.run_id).name!=args.run_id:
    raise ValueError('Use folder IDs, not paths')
exe=ROOT/'Builds/Windows'/args.build/'Edrath.exe'
if not exe.is_file():raise FileNotFoundError(exe)
folder=EVIDENCE/args.run_id
if folder.exists():raise FileExistsError('Preserve previous evidence; choose a new run ID')
if args.mode=='resume' and (args.campaign_root is None or not (args.campaign_root/'Campaign/campaign.json').is_file()):
    raise ValueError('Resume requires an existing isolated campaign root')
folder.mkdir(parents=True)
flag={'integrated':'-edrath-unified-verify','resume':'-edrath-unified-resume','reference':'-edrath-phase7-verify'}[args.mode]
cmd=[str(exe),'-force-d3d11','-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-logFile',str(folder/'Player.log'),flag,str(folder)]
if args.campaign_root:cmd+=['-edrath-campaign-root',str(args.campaign_root.resolve())]
started=datetime.datetime.now(datetime.timezone.utc).isoformat();begin=time.monotonic()
proc=subprocess.Popen(cmd,cwd=exe.parent)
print(json.dumps({'pid':proc.pid,'mode':args.mode,'evidence':str(folder),'started':started}),flush=True)
try:code=proc.wait(timeout=1200)
except subprocess.TimeoutExpired:
    # Do not silently kill another process or declare a pass on timeout.
    (folder/'timeout.json').write_text(json.dumps({'pid':proc.pid,'seconds':time.monotonic()-begin}),encoding='utf-8')
    raise
receipt={'pid':proc.pid,'nativeExitCode':code,'seconds':time.monotonic()-begin,'started':started,'ended':datetime.datetime.now(datetime.timezone.utc).isoformat(),'exe':str(exe),'mode':args.mode}
(folder/'exit.json').write_text(json.dumps(receipt,indent=2),encoding='utf-8')
result=json.loads((folder/'result.json').read_text(encoding='utf-8-sig'))
print(json.dumps({'exit':receipt,'result':{k:v for k,v in result.items() if k!='checks'}}),flush=True)
if code!=0 or not result['completed'] or result['failed'] or result['runtimeErrors']:
    raise RuntimeError('Native verification failed; preserve evidence')
