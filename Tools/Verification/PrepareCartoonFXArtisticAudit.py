"""Preserve the current review library and prepare visual contact sheets from real PNGs."""
from pathlib import Path
import json,hashlib,shutil,html

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Docs/Phase4/Evidence/CartoonFXArtisticAudit'
BACKUP=ROOT/'.phase-backups/CartoonFXArtisticAudit_Before_20261112_01'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    if BACKUP.exists():raise RuntimeError('Backup already exists')
    OUT.mkdir(parents=True,exist_ok=True)
    snapshot=[{'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)} for folder in ('Assets','Packages','ProjectSettings') for p in sorted((ROOT/folder).rglob('*')) if p.is_file()]
    (OUT/'ProtectedSnapshot.json').write_text(json.dumps(snapshot,indent=2),encoding='utf8')
    files=[p for p in (ROOT/'Assets/CartoonFXGallery').rglob('*') if p.is_file()]
    files += list((ROOT/'Tools/Verification').glob('*CartoonFX*'))
    files += [ROOT/p for p in ('Docs/Phase4/CartoonFXRemasterSelectionReport.md','Docs/Phase4/ImplementationReport.md','Docs/Phase4/CartoonFXGallery/index.html','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl','Docs/Phase4/Evidence/CartoonFXSelection/Selection.json','Docs/Phase4/Evidence/CartoonFXSelection/Inventory.csv','Docs/Phase4/Evidence/CartoonFXSelection/PrefabAudit.json')]
    manifest=[]
    for p in files:
        if p.resolve()==Path(__file__).resolve():continue
        target=BACKUP/p.relative_to(ROOT);target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,target)
        if sha(p)!=sha(target):raise RuntimeError('Backup mismatch')
        manifest.append({'path':p.relative_to(ROOT).as_posix(),'sha256':sha(p)})
    (BACKUP/'Manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    data=json.loads((ROOT/'Docs/Phase4/Evidence/CartoonFXSelection/Selection.json').read_text(encoding='utf8'));entries=[e for e in data['entries'] if e['selected']]
    (OUT/'BeforeSelection.json').write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf8')
    folder=OUT/'Before';folder.mkdir(exist_ok=True)
    for group in range(6):
        body='<html><meta charset="utf-8"><style>body{margin:20px;background:#0e141a;color:#eee;font:18px Arial}.row{height:345px}h2{font-size:23px;margin:0 0 8px}.frames{display:flex;gap:10px}.frame{width:620px}.frame img{width:620px;height:233px}p{margin:4px 0;color:#bac5c5}</style><h1>EDRATH · Auditoría visual previa · Original izquierda / adaptación derecha</h1>'
        for index,e in enumerate(entries[group*4:group*4+4],group*4+1):
            body+=f'<section class="row"><h2>{index:02d}. {html.escape(e["title"])}</h2><p>{html.escape(e["category"])} · escala {e["scale"]:.2f} · emisión {e["duration"]:.2f}s</p><div class="frames">'
            for t in (80,200,850):body+=f'<div class="frame"><p>{t} ms</p><img src="../../CartoonFXSelection/cfx-capture-20261112-02/{e["id"]}-{t}.png"></div>'
            body+='</div></section>'
        (folder/f'Sheet-{group+1:02d}.html').write_text(body+'</html>',encoding='utf8')
    print(json.dumps({'backupFiles':len(manifest),'protected':len(snapshot),'candidates':len(entries),'sheets':6}))
if __name__=='__main__':main()
