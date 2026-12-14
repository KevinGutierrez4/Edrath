import bpy,json
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'ArtDirection/derived/3d/DungeonLiving_v001/17_18_MissingPair/17_18_MissingPair.fbx'),use_anim=False)
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=objects[0]
bpy.ops.object.join();bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
rows=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 o.data.calc_loop_triangles();pts=[o.matrix_world@Vector(v) for v in o.bound_box]
 lo=[min(p[i] for p in pts) for i in range(3)];hi=[max(p[i] for p in pts) for i in range(3)]
 rows.append({'triangles':len(o.data.loop_triangles),'min':lo,'max':hi,'center':[(lo[i]+hi[i])/2 for i in range(3)]})
rows.sort(key=lambda r:r['triangles'],reverse=True)
(root/'Docs/Phase9/DungeonLivingInteriors_20261204_01/PairInitialComponents.json').write_text(json.dumps(rows,indent=2))
print('[PAIR-COMPONENTS] '+json.dumps(rows[:5]))
