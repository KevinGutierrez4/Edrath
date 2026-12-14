"""Author explicit local pieces in native Unity; preserve source importer bytes and scene/settings."""
from pathlib import Path
import datetime,hashlib,json,subprocess,sys

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
UNITY=Path(r'C:\Program Files\Unity\Hub\Editor\6000.5.5f1\Editor\Unity.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    ids=sys.argv[1:]
    manifest=json.loads((DOC/'ProductionManifest.json').read_text())
    allowed={i['id']:i for i in manifest['items'] if i.get('derivedFrom')}
    assert ids and len(set(ids))==len(ids) and all(n in allowed for n in ids)
    run='studio-derived-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')
    folder=DOC/'Unity'/run;folder.mkdir(parents=True)
    job={'runId':run,'outputDirectory':str(folder/'Result'),'ids':ids}
    path=folder/'job.json';path.write_text(json.dumps(job,indent=2),encoding='utf-8')
    names=['ProjectSettings/TimeManager.asset','ProjectSettings/ProjectSettings.asset','ProjectSettings/UnityConnectSettings.asset']
    parents={allowed[n]['derivedFrom'] for n in ids}
    names += [f'Assets/Game/Art/Phase9TripoStudioCandidates_v001/{p}/{p}.fbx.meta' for p in parents]
    before={n:(ROOT/n).read_bytes() for n in names}
    for n,b in before.items():
        target=folder/'Before'/n;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(b)
    scene=ROOT/'Assets/Scenes/VeldrathReference.unity';scenehash=sha(scene)
    args=[str(UNITY),'-batchmode','-projectPath',str(ROOT),'-executeMethod',
      'Edrath.TripoStudio.Editor.DerivedCandidateAuthor.RunBatch','-tripoStudioDerivedJob',str(path),
      '-force-d3d11','-logFile',str(folder/'Editor.log')]
    started=datetime.datetime.now(datetime.timezone.utc).isoformat()
    process=subprocess.Popen(args,cwd=ROOT,creationflags=subprocess.CREATE_NO_WINDOW,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    (folder/'launch.json').write_text(json.dumps({'runId':run,'pid':process.pid,'args':args,'startedUtc':started},indent=2),encoding='utf-8')
    print(json.dumps({'runId':run,'pid':process.pid,'evidence':str(folder)}),flush=True)
    code=process.wait();restored=[]
    for n,old in before.items():
        p=ROOT/n;changed=p.read_bytes()!=old
        if changed:
            target=folder/'IncidentalAfter'/n;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(p.read_bytes());p.write_bytes(old)
        restored.append({'file':n,'changed':changed,'restoredExact':p.read_bytes()==old})
    rp=folder/'Result/receipt.json';receipt=json.loads(rp.read_text()) if rp.exists() else None
    result={'runId':run,'startedUtc':started,'finishedUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),
     'nativeExitCode':code,'restoration':restored,'campaignSceneUnchanged':scenehash==sha(scene),
     'receiptRunMatches':receipt is not None and receipt.get('runId')==run,'receipt':receipt}
    (folder/'native-result.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    print(json.dumps({'runId':run,'exit':code,'success':bool(receipt and receipt.get('success')),
     'items':[{k:r.get(k) for k in ['id','triangles','cutLoops','cutGraphWarnings','exactMetric']} for r in (receipt or {}).get('items',[])],
     'error':(receipt or {}).get('error')},ensure_ascii=False),flush=True)
    raise SystemExit(0 if code==0 and receipt and receipt.get('success') and result['campaignSceneUnchanged'] else 2)
if __name__=='__main__':main()
