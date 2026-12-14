import pathlib,json,hashlib,struct,datetime
root=pathlib.Path(__file__).resolve().parents[2];e=root/'Docs/Phase6/Evidence/ModelIntegration-20261115-01';target=root/'Builds/Windows/phase6-inventory-build-20261116-08'
(target/'Abrir-Fase6-Modelos.cmd').write_bytes(b'@echo off\r\nstart "" "%~dp0Edrath.exe" -force-d3d11\r\n')
rows=[]
for p in sorted((e/'context-native-01/WindowsUI').glob('*.png')):
    data=p.read_bytes();assert data[:8]==b'\x89PNG\r\n\x1a\n';w,h=struct.unpack('>II',data[16:24]);assert (w,h)==(1280,720)
    rows.append(dict(path=p.relative_to(root).as_posix(),width=w,height=h,sha256=hashlib.sha256(data).hexdigest()))
assert len(rows)==7
manifest=json.loads((e/'ChangeManifest.json').read_text());assert not manifest['unexpected'] and not manifest['missing'] and manifest['ledgerPrefixPreserved'] and all(r['stagedMatches'] and r['downloadMatches'] for r in manifest['originalSources'])
assert json.loads((e/'BuildSourceFingerprint.json').read_text())['match']
backup=root/'.phase-backups/Phase6ModelIntegration_20261115_01';supplement=[]
for p in [backup/'.gitignore',*sorted((backup/'BeforeMaterialAliasNormalization').glob('*.mat'))]:supplement.append(dict(path=p.relative_to(root).as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
(e/'VisualAndIntegrityReview.json').write_text(json.dumps(dict(utc=datetime.datetime.now(datetime.timezone.utc).isoformat(),status='Technical review performed; human appearance acceptance pending',windowsFramebuffer=rows,otherViewed=['Six FBX source front views','Seven prop renders in Windows player','Mineral/plant depleted and regenerated renders'],limitations=['Some camera renders are partially occluded by the protagonist; not retouched','Only Windows framebuffer 1280x720 verified in this task','No physical gamepad or Alt+Tab acceptance claimed','Global art registry still reports unrelated historical issues'],baselineFiles=manifest['baselineFiles'],changedExisting=len(manifest['changed']),newAssetFiles=len(manifest['new']),supplementalBackups=supplement,queueStopped=(e/'queue-context-stop.json').exists(),phase6Closed=False,phase7Started=False),indent=2),encoding='utf-8')
print(json.dumps(dict(nativeFrames=len(rows),integrity=True,queueStopped=(e/'queue-context-stop.json').exists(),launcher=(target/'Abrir-Fase6-Modelos.cmd').exists())))
