"""Fresh native Editor import/render audit, preserving incidental project settings."""
from pathlib import Path
import datetime,hashlib,json,shutil,struct,subprocess,sys,time

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'
UNITY=Path(r'C:\Program Files\Unity\Hub\Editor\6000.5.5f1\Editor\Unity.exe')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    names=sys.argv[1:]
    if not names:raise SystemExit('Explicit candidate IDs required')
    manifest=json.loads((DOC/'ProductionManifest.json').read_text())
    run='studio-candidate-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%fZ')
    folder=DOC/'Unity'/run;folder.mkdir(parents=True)
    items=[]
    for name in names:
        item=next(i for i in manifest['items'] if i['id']==name)
        source=RAW/name
        exported=json.loads((source/'export-op.json').read_text())
        assert exported['task']['status']=='success'
        fbx=next(source.glob('*.fbx'))
        blob=(source/'source.glb').read_bytes();n,_=struct.unpack_from('<II',blob,12)
        gltf=json.loads(blob[20:20+n]);material=gltf['materials'][0]
        def image_path(binding):
            if not binding:return ''
            idx=gltf['textures'][binding['index']]['source']
            return str(next(source.glob(f'texture-{idx}.*')))
        record={'id':name,'group':item['group'],'fbxSource':str(fbx),
           'baseColorSource':image_path(material.get('pbrMetallicRoughness',{}).get('baseColorTexture')),
           'normalSource':image_path(material.get('normalTexture')),
           'ormSource':image_path(material.get('pbrMetallicRoughness',{}).get('metallicRoughnessTexture')),
           'targetSize':dict(zip(['x','y','z'],item['targetSizeMetersXYZ'])),
           'triangleTarget':item['targetTriangles'],'textureSize':item.get('textureSize',2048)}
        items.append(record)
    job={'runId':run,'outputDirectory':str(folder/'Result'),'entries':items}
    jobpath=folder/'job.json';jobpath.write_text(json.dumps(job,indent=2),encoding='utf-8')
    settings=['ProjectSettings/TimeManager.asset','ProjectSettings/ProjectSettings.asset','ProjectSettings/UnityConnectSettings.asset']
    preserved={}
    for name in settings:
        p=ROOT/name;data=p.read_bytes();preserved[name]=data
        target=folder/'Before'/name;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(data)
    scene=ROOT/'Assets/Scenes/VeldrathReference.unity';scene_before=sha(scene)
    args=[str(UNITY),'-batchmode','-projectPath',str(ROOT),'-executeMethod',
       'Edrath.TripoStudio.Editor.StudioCandidateAudit.RunBatch','-tripoStudioAuditJob',str(jobpath),
       '-force-d3d11','-logFile',str(folder/'Editor.log')]
    started=datetime.datetime.now(datetime.timezone.utc).isoformat()
    process=subprocess.Popen(args,cwd=ROOT,creationflags=subprocess.CREATE_NO_WINDOW,
                             stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    (folder/'launch.json').write_text(json.dumps({'runId':run,'startedUtc':started,'pid':process.pid,'args':args},indent=2),encoding='utf-8')
    print(json.dumps({'runId':run,'pid':process.pid,'evidence':str(folder)}),flush=True)
    code=process.wait()
    restored=[]
    for name,original in preserved.items():
        p=ROOT/name;current=p.read_bytes();changed=current!=original
        if changed:
            target=folder/'IncidentalAfter'/name;target.parent.mkdir(parents=True,exist_ok=True);target.write_bytes(current)
            p.write_bytes(original)
        restored.append({'file':name,'incidentalChanged':changed,'restoredExact':p.read_bytes()==original})
    receiptpath=folder/'Result/receipt.json'
    receipt=json.loads(receiptpath.read_text()) if receiptpath.is_file() else None
    result={'runId':run,'startedUtc':started,'finishedUtc':datetime.datetime.now(datetime.timezone.utc).isoformat(),
       'nativeExitCode':code,'freshReceiptExists':receipt is not None,
       'receiptRunMatches':receipt is not None and receipt.get('runId')==run,
       'settingsRestoration':restored,'campaignSceneUnchanged':sha(scene)==scene_before,
       'receipt':receipt}
    (folder/'native-result.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    print(json.dumps({'runId':run,'nativeExitCode':code,'success':bool(receipt and receipt.get('success')),'items':len((receipt or {}).get('items',[])),'campaignSceneUnchanged':result['campaignSceneUnchanged']},indent=2),flush=True)
    raise SystemExit(0 if code==0 and receipt and receipt.get('success') and result['campaignSceneUnchanged'] else 2)

if __name__=='__main__':main()
