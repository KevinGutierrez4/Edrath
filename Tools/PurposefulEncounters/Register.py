import json,sys,subprocess
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/PurposefulEncounters_20261201_01';(doc/'Registry').mkdir(exist_ok=True)
art=root/'Assets/Game/Art/Phase9PurposefulEncounters_v001'
data=dict(id='phase9/purposeful-encounters/cover-prefab-v001',kind='other',status='candidate',source='authored',parent=['phase9/natural-finish/environment-v002'],files=[dict(path=p.relative_to(root).as_posix(),role='shipped') for p in sorted(art.rglob('*')) if p.is_file()],tool=dict(skill='unity-3d-level',script='Assets/Tools/StudioMapIntegration/Editor/PurposefulEncountersAuthor.cs',version='1'),note='One shared static cover prefab reusing existing 42-vertex/14-triangle stone mesh and existing material, with separate simple box collision and carved navigation. Seven instances, eight retained encounters. First apply stopped at a non-navigable flank before saving the scene; successful second apply reused the prefab. No new textures, models, shaders, Tripo or credits. Candidate pending human review.')
textured=sys.argv[1:]==['textured']
if textured:
    receipt=json.loads((doc/'Processes/encounters-cover-visual-02/NativeResult.json').read_text(encoding='utf-8'))
    if not receipt['success']:raise ValueError('Actual successful textured refinement required')
    data['parent']=['phase9/first-lament-collection/20261127/kit'];data['note']='Textured cover revision reuses FLP_27_StoneRubble (5570 triangles), original shared mesh/material/atlas and nested prefab. Seven instances; unchanged proxy and stationary navigation carve. First attempted boulder exceeded the 8000-triangle budget and was not saved. Existing models, textures and physics preserved; no Tripo/credits. Candidate pending human review.'
file=doc/('Registry/CoverTextured.json' if textured else 'Registry/Cover.json');file.write_text(json.dumps(data,indent=2),encoding='utf-8');subprocess.run([sys.executable,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',str(root),'--json',str(file)],check=True)
