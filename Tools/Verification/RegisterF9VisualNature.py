"""Append generated data provenance; never grant artistic approval."""
from pathlib import Path
import subprocess,json,sys
R=Path(__file__).resolve().parents[2]
E=R/'Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01'
registry=Path('C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py')
groups=[('forest-contact-01','ForestContact',['Assets/Game/Scripts/Phase7/Runtime/VeldrathRootContact.shader'],'Normal-plane candidate rejected after isolated visual controls. Original foliage textures unchanged.'),('forest-contact-02','ForestContact_v002',['Assets/Game/Scripts/Phase7/Runtime/VeldrathRootContactV2.shader'],'Terrain sampled exactly, but unsmoothed contour rejected for sawtooth roots.'),('forest-contact-03','ForestContact_v003',[],'Smoothed contour limited to12cm; exact physical terrain samples. Candidate, visual and performance gates separate.'),('natural-relief','NaturalRelief',[],'Existing neutral free-kit rocks reused on current G2 hills/coast; no Nivoria.')]
for asset,folder,extra,note in groups:
    path=R/'Assets/Game/Data/Phase9Veldrath/VisualCorrections_v001'/folder
    if not path.is_dir():continue
    files=[{'path':p.relative_to(R).as_posix(),'role':'shipped'} for p in sorted(path.rglob('*')) if p.is_file() and 'Navigation' not in p.name]
    files += [{'path':p,'role':'shipped'} for p in extra]
    if not files:continue
    request=E/(asset+'.record.json')
    data={'id':'phase9/visual-corrections/'+asset,'kind':'other','source':'authored','status':'candidate','files':files,'inputs':[{'path':'Assets/Game/Resources/F9RegionalForest.asset'},{'path':'Assets/Game/Scripts/Phase7/Editor/RegionalForestCorrectionAuthor.cs'}],'tool':{'skill':'unity-3d-level','script':'RegionalRootContactAmendment.cs'},'note':note,'links':[{'rel':'made-under','to':'art:direction','rev':2}]}
    request.write_text(json.dumps(data,indent=2),encoding='utf8')
    result=subprocess.run([sys.executable,str(registry),'record','--root',str(R),'--json',str(request)],capture_output=True,text=True,encoding='utf8')
    (E/(asset+'.registry.txt')).write_text(result.stdout+result.stderr,encoding='utf8')
    print(asset,result.returncode,result.stdout[:130])
    if result.returncode:raise SystemExit(result.returncode)
