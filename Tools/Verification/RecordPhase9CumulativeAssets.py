"""Append candidate revisions to the existing ledger; never grants human art approval."""
import json,pathlib,subprocess,sys,hashlib
root=pathlib.Path(__file__).resolve().parents[2]
sys.stdout.reconfigure(encoding='utf-8')
e=root/'Docs/Phase9/Evidence/FreeImplementation_20261121_01'
registry=pathlib.Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
latest={}
for line in (root/'ArtDirection/assets.jsonl').read_text(encoding='utf-8-sig').splitlines():
    if line.strip():
        r=json.loads(line);latest[r['id']]=r
def append(record):
    record.setdefault('status','candidate')
    if record['id'] in latest:
        old=latest[record['id']]
        if all((root/f['path']).is_file() and hashlib.sha256((root/f['path']).read_bytes()).hexdigest()==f.get('sha256') for f in old['files']) and old.get('note')==record.get('note'):
            return
    partial=e/(record['id'].replace('/','_')+'.registry-input.json');partial.write_text(json.dumps(record,ensure_ascii=False,indent=2),encoding='utf-8')
    result=subprocess.run([sys.executable,str(registry),'record','--root',str(root),'--json',str(partial)],capture_output=True,text=True,encoding='utf-8')
    print(result.stdout.strip());print(result.stderr.strip() if result.stderr else '')
    if result.returncode:raise SystemExit(result.returncode)
for key,note in [('phase9/place/exterior-surface-v002','Same scene GUID; regional channels, six physical bridges, two reserved settlements integrated. Original terrain/roads retained. Candidate technical integration; no human art approval.'),('phase9/place/exterior-forest-v001','Same 3500 trees/11821 plants, families and X/Z retained. Five Y positions reanchored to cut banks; no new vegetation generation or human art approval.')]:
    r=dict(latest[key]);r.pop('rev',None);r.pop('ts',None);r['note']=note;append(r)
groups=[('phase9/place/water-and-six-bridges-v001',['Assets/Game/Data/Phase9Veldrath/WaterAndBridges_v001','Assets/Game/Data/Phase9Veldrath/BridgeLandings_v002'],[],'Four descending arms and own URP water; versioned bank meshes, six bridges. Initial bridge candidate files retained as source after landing repair. USD0, no package import; human review pending.'),('phase9/place/settlements-v001',['Assets/Game/Data/Phase9Veldrath/Settlements_v001'],['Assets/Game/Resources/F9Settlements.asset'],'Own modular architecture at two existing anchors; six shared inventory services, two boundary ruins; uses existing 2D service-keeper bank, no new 3D NPC. Human art approval pending.'),('phase9/gameplay/exterior-balance-v001',['Assets/Game/Data/Phase9Veldrath/ExteriorBalance_v001'],['Assets/Game/Resources/F9ExteriorEncounters.asset'],'Six derived canonical profiles, eight exterior zones and eight one-time resources; no original profile/art identity changes. P0 balance, not human playtest approval.'),('phase9/art/apothecary-ingredient-icons',[],['Assets/Game/Resources/InventoryIconsR2/'+s+'.png' for s in ['quest.veldrath_roots_ingredient','quest.veldrath_grove_ingredient','quest.veldrath_pollen_ingredient']],'Three original 32px transparent ingredient icons repair the missing regional catalogue icons. Existing icon files untouched; human art approval pending.')]
for id,folders,extra,note in groups:
    paths=[]
    for folder in folders:paths.extend(p.relative_to(root).as_posix() for p in (root/folder).rglob('*') if p.is_file())
    for path in extra:
        paths.append(path)
        if (root/(path+'.meta')).is_file():paths.append(path+'.meta')
    append(dict(id=id,kind='other',source='authored',files=[dict(path=p,role='shipped') for p in sorted(paths)],inputs=['Docs/Phase9/FreeAssetIntegrationPreparation.md'],links=[dict(rel='made-by',to='job:phase9-free-cumulative-20261121')],tool=dict(skill='unity-3d-level',script='Unity regional authors in existing project'),note=note))
if (root/'Docs/Phase9/ImplementationReview/images-v003/panorama-after.png').is_file():
    captures=[p.relative_to(root).as_posix() for folder in ['images','images-v002','images-v003'] for p in (root/'Docs/Phase9/ImplementationReview'/folder).glob('*.png')]
    append(dict(id='phase9/qa/free-cumulative-implementation',kind='qa-sheet',status='diagnostic',source='authored',files=[dict(path=p,role='preview') for p in sorted(captures)],parent=['phase9/place/water-and-six-bridges-v001','phase9/place/settlements-v001'],tool=dict(skill='unity-debug',script='RegionalImplementationReviewAuthor'),note='Geometry evidence only: v001 fog-obscured retained, v002 fog disabled, v003 schematic flat panorama. Temporary cameras/material overrides in memory; no human art approval or window screenshot claim. Actual gameplay-camera frames remain in executed Play/native evidence.'))
result=subprocess.run([sys.executable,str(registry),'check','--root',str(root),'--json'],capture_output=True,text=True,encoding='utf-8')
(e/'AssetRegistryCheck.json').write_text(result.stdout,encoding='utf-8');(e/'AssetRegistryCheck.stderr.txt').write_text(result.stderr,encoding='utf-8');print('Registry check exit:',result.returncode)
raise SystemExit(result.returncode)
