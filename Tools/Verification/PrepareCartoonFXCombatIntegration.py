from pathlib import Path
import json,hashlib,shutil
from datetime import datetime,timezone
ROOT=Path(__file__).resolve().parents[2]
BASE=ROOT/'Docs/Phase4/Evidence/CartoonFXCombatIntegration'
BACKUP=ROOT/'.phase-backups/CartoonFXCombatIntegration_Before_20261113_01'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    if BACKUP.exists():raise RuntimeError('Preserve existing backup')
    BASE.mkdir(parents=True,exist_ok=True)
    paths=[]
    for folder in ('Assets/Game/Scripts/Runtime/Weapons','Assets/Game/Scripts/Phase4','Assets/CartoonFXGallery/Data'):
        paths.extend(p for p in (ROOT/folder).rglob('*') if p.is_file())
    paths.extend(ROOT/p for p in ('ArtDirection/assets.jsonl','Docs/Phase4/ImplementationReport.md','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'))
    manifest=[]
    for p in paths:
        dest=BACKUP/p.relative_to(ROOT);dest.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,dest)
        assert sha(p)==sha(dest);manifest.append({'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)})
    (BACKUP/'Manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    snapshot=[{'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)} for folder in ('Assets','Packages','ProjectSettings') for p in sorted((ROOT/folder).rglob('*')) if p.is_file()]
    (BASE/'ProtectedSnapshot.json').write_text(json.dumps(snapshot,indent=2),encoding='utf8')
    selection=json.loads((ROOT/'Docs/Phase4/Evidence/CartoonFXArtisticAudit/AfterSelection.json').read_text(encoding='utf8'))
    approved=[e for e in selection['entries'] if e.get('recommended')];assert len(approved)==20
    proof={'utc':datetime.now(timezone.utc).isoformat(),'dateLocal':'2026-11-13','approver':'Kevin (usuario de esta sesión)','userReply':'si las apruebo','questionScope':'20 candidatos recomendados: 6 conservados y 14 ajustados actuales; cuatro descartados excluidos.','scope':'Aprobación de variantes refinadas para integrar en combate; no aprobación automática del resultado de integración.','effects':[]}
    for e in approved:
        files=[ROOT/'Assets/CartoonFXGallery/Variants'/ (e['id']+'.prefab')]+sorted((ROOT/'Assets/CartoonFXGallery/Materials').glob(e['id']+'_*.mat'))
        proof['effects'].append({'id':e['id'],'title':e['title'],'duration':e['duration'],'previewHeight':e['previewHeight'],'files':[{'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)} for p in files]})
    (BASE/'HumanArtisticApproval.json').write_text(json.dumps(proof,ensure_ascii=False,indent=2),encoding='utf8')
    builds=[{'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)} for p in (ROOT/'Builds/Windows/phase4-coordination-build-20261112-01').rglob('*') if p.is_file()]
    (BASE/'PreviousBuildSnapshot.json').write_text(json.dumps(builds,indent=2),encoding='utf8')
    print(json.dumps({'backup':len(manifest),'protected':len(snapshot),'approved':len(approved),'previousBuildFiles':len(builds)}))
if __name__=='__main__':main()
