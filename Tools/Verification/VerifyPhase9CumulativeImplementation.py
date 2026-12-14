"""Real artifact aggregation and preservation checks for the authorized cumulative F9 task."""
import pathlib,json,hashlib,re,sys,xml.etree.ElementTree as ET,datetime
root=pathlib.Path(__file__).resolve().parents[2]
e=root/'Docs/Phase9/Evidence/FreeImplementation_20261121_01'
sys.stdout.reconfigure(encoding='utf-8')
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def write(name,data):
    (e/name).write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
def tests():
    runs=[];latest={}
    for p in e.glob('*.xml'):
        r=ET.parse(p).getroot();runs.append(dict(path=p.relative_to(root).as_posix(),end=r.get('end-time'),total=int(r.get('total',0)),passed=int(r.get('passed',0)),failed=int(r.get('failed',0)),skipped=int(r.get('skipped',0)),result=r.get('result'),failures=[dict(name=t.get('fullname'),message=t.findtext('failure/message')) for t in r.findall('.//test-case') if t.get('result')=='Failed']))
        mode='PlayMode' if 'play' in p.name else 'EditMode'
        for t in r.findall('.//test-case'):
            key=mode+':'+t.get('fullname');previous=latest.get(key)
            if previous is None or previous['end']<r.get('end-time'):latest[key]=dict(mode=mode,name=t.get('fullname'),end=r.get('end-time'),result=t.get('result'),path=p.relative_to(root).as_posix())
    summary=dict(runs=sorted(runs,key=lambda r:r['end']),latestCases=list(latest.values()),latestCounts={mode:{state:sum(t['mode']==mode and t['result']==state for t in latest.values()) for state in ['Passed','Failed','Skipped','Inconclusive']} for mode in ['EditMode','PlayMode']},notice='Historical repeated runs are not independent suites. Latest-case index deduplicates the same mode/full name; failed initial XML and logs remain intact.')
    write('VerificationSummary.json',summary);return summary
def protection():
    before=json.loads((e/'ProtectedBefore.json').read_text());after={p.relative_to(root).as_posix():dict(bytes=p.stat().st_size,sha256=sha(p)) for folder in ['Assets','Packages','ProjectSettings'] for p in (root/folder).rglob('*') if p.is_file()}
    modified=[p for p in before if p in after and before[p]!=after[p]];missing=[p for p in before if p not in after];new=[p for p in after if p not in before]
    backup=root/'.phase-backups/Phase9FreeImplementation_20261121_01';old=(backup/'Assets/Scenes/VeldrathReference.unity').read_text();current=(root/'Assets/Scenes/VeldrathReference.unity').read_text()
    def blocks(text):return {ident:(kind,body) for kind,ident,body in re.findall(r'^--- !u!(\d+) &(-?\d+)\s*\n(.*?)(?=^--- !u!|\Z)',text,re.M|re.S)}
    a,b=blocks(old),blocks(current);deleted=[id for id in a if id not in b];camera_same=all(b.get(id)==block for id,block in a.items() if block[0] in ['20','1001'])
    forest='Assets/Game/Resources/F9RegionalForest.asset';fa=(backup/forest).read_text();fb=(root/forest).read_text();pat=r', y: [^,}\r\n]+'
    forestYOnly=re.sub(pat,', y: <height>',fa)==re.sub(pat,', y: <height>',fb);changedY=sum(x!=y for x,y in zip(re.findall(pat,fa),re.findall(pat,fb)))
    backups=[]
    backupNames=['Phase9FreeImplementation_20261121_01','Phase9BridgeLandingRepair_20261121_01','Phase9SettlementIntegration_20261121_01','Phase9ForestContractCorrection_20261121_01','Phase9OffscreenRegressionHarness_20261121_01','Phase9AdditionalRegressionHarness_20261121_01','Phase9TimeManagerSerializationDrift_20261121_01','Phase9DeliveryDocs_20261122_01']
    for backupName in backupNames:
        p=root/'.phase-backups'/backupName/'Manifest.json'
        if not p.is_file():continue
        d=json.loads(p.read_text(encoding='utf-8-sig'));rows=d.get('entries',[])
        if not rows:continue
        okay=all((root/r['backup'] if 'backup' in r else p.parent/r['path']).is_file() and sha(root/r['backup'] if 'backup' in r else p.parent/r['path'])==r['sha256'] for r in rows)
        backups.append(dict(manifest=p.relative_to(root).as_posix(),entries=len(rows),verified=okay))
    result=dict(beforeFiles=len(before),afterFiles=len(after),modified=modified,new=new,missing=missing,oldSceneObjectsDeleted=deleted,protectedCameraAndPrefabBlocksUnchanged=camera_same,sceneGuidUnchanged='Assets/Scenes/VeldrathReference.unity.meta' not in modified,forestOnlyYChanged=forestYOnly,forestYChanges=changedY,packagesChanged=[p for p in modified if p.startswith('Packages/')],projectSettingsChanged=[p for p in modified if p.startswith('ProjectSettings/')],backupManifests=backups,freeBytes=__import__('shutil').disk_usage(root).free)
    prior=json.loads((root/'Docs/Phase9/Evidence/FreeAssetAudit_20261121_01/ProtectedBefore.json').read_text())
    result['canonicalTextReferences']=[dict(path=name,unchanged=sha(root/name)==prior[name]['sha256']) for name in ['Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt','Docs/Checklists/Sources/Checklist_Maestro_Definitivo_20261108.original.txt']]
    write('ProtectionCheck.json',result);write('ProtectedAfter.json',after);return result
def registry():
    latest={}
    for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8-sig').splitlines():
        if line.strip():
            r=json.loads(line);latest[r['id']]=r
    ids=['phase9/place/exterior-surface-v002','phase9/place/exterior-forest-v001','phase9/place/water-and-six-bridges-v001','phase9/place/settlements-v001','phase9/gameplay/exterior-balance-v001','phase9/art/apothecary-ingredient-icons']
    rows=[]
    for id in ids:
        r=latest[id];bad=[f['path'] for f in r['files'] if not (root/f['path']).is_file() or sha(root/f['path'])!=f['sha256']];rows.append(dict(id=id,rev=r['rev'],status=r['status'],files=len(r['files']),mismatches=bad))
    globalCheck=json.loads((e/'AssetRegistryCheck.json').read_text());result=dict(currentTaskRecords=rows,passed=all(not r['mismatches'] for r in rows),globalLedgerExit=globalCheck['exit'],globalLedgerErrors=globalCheck['errors'],notice='Global ledger retains historical schema/hash issues; this task does not rewrite its history. Six touched current records are checked separately and are candidates, not human-approved assets.')
    write('AssetRegistryCurrentTaskCheck.json',result);return result
def gate():
    summary=tests();required=['all-edit-03.xml']
    regressions=sorted(e.glob('regression-play-*.xml'));required.append(regressions[-1].name if regressions else 'regression-play-01.xml')
    checks=[]
    for name in required:
        p=e/name;r=ET.parse(p).getroot() if p.exists() else None;checks.append(dict(path=p.relative_to(root).as_posix(),passed=r is not None and int(r.get('failed',1))==0 and int(r.get('total',0))>0))
    play=summary['latestCounts']['PlayMode'];checks.append(dict(path='deduplicated latest PlayMode cases across preserved regression runs',passed=play['Passed']>=27 and play['Failed']==0 and play['Skipped']==0 and play['Inconclusive']==0))
    passed=all(c['passed'] for c in checks)
    sources=[]
    if passed:
        for folder in ['Assets','Packages']:
            for p in (root/folder).rglob('*'):
                if p.is_file():sources.append(dict(path=p.relative_to(root).as_posix(),sha256=sha(p)))
    write('BuildGate.json',dict(passed=passed,utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),checks=checks,sources=sources,scope='Current full EditMode + relevant cumulative PlayMode. Historical failed XML retained. Human art/balance approval and native execution are separate.'))
    print(json.dumps(dict(buildGate=passed,checks=checks,sourceFiles=len(sources))))
    return 0 if passed else 2
if __name__=='__main__':
    if len(sys.argv)>1 and sys.argv[1]=='gate':raise SystemExit(gate())
    summary=tests();p=protection();r=registry();print(json.dumps(dict(latest=summary['latestCounts'],modified=len(p['modified']),new=len(p['new']),missing=len(p['missing']),cameraAndPrefabsPreserved=p['protectedCameraAndPrefabBlocksUnchanged'],forestYOnly=p['forestOnlyYChanged'],registryTask=r['passed'],globalLedgerErrors=r['globalLedgerErrors'])))
