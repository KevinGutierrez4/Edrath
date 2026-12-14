import bpy,math,json
from pathlib import Path
from mathutils import Vector
root=Path.cwd();bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(root/'ArtDirection/derived/3d/XalkoraTempleKit_v001/Temple.fbx'))
o=next(o for o in bpy.context.scene.objects if o.type=='MESH');o.data.transform(o.matrix_world);o.matrix_world.identity();o.data.update();hist=[0.0]*90
for f in o.data.polygons:
 if abs(f.normal.z)>.25:continue
 a=math.degrees(math.atan2(f.normal.x,f.normal.y))%90;hist[round(a)%90]+=f.area
best=sorted(range(90),key=lambda a:-sum(hist[(a+d)%90] for d in range(-3,4)))[:5]
print('DOMINANT',best,[(a,round(hist[a],6)) for a in best]);(root/'.phase-evidence/XalkoraInteriorOverhaul_20261208/MonumentAxes.json').write_text(json.dumps({'dominantDegrees':best,'histogram':hist},indent=2))
