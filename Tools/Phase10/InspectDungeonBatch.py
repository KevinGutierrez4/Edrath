import bpy,json
from pathlib import Path
from mathutils import Vector
ROOT=Path('C:/Users/Kevin/EDRARH')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ROOT/'ArtDirection/raw/3d/NivoriaDungeonExpansion_20261208/CombinedKit.fbx'))
rows=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 o.data.calc_loop_triangles();pts=[o.matrix_world@v.co for v in o.data.vertices]
 rows.append({'name':o.name,'triangles':len(o.data.loop_triangles),'vertices':len(pts),'min':[min(p[k] for p in pts) for k in range(3)],'max':[max(p[k] for p in pts) for k in range(3)],'uv':len(o.data.uv_layers)})
report={'meshes':rows,'images':[{'name':i.name,'size':list(i.size),'filepath':i.filepath} for i in bpy.data.images if i.size[0]>0]}
(ROOT/'.phase-evidence/NivoriaDungeonExpansion_20261208/Tripo/Inspection.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'ArtDirection/raw/3d/NivoriaDungeonExpansion_20261208/Inspection.blend'))
