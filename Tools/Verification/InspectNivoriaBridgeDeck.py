import bpy,json,collections
from pathlib import Path
ROOT=Path('C:/Users/Kevin/EDRARH')
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(ROOT/'ArtDirection/derived/3d/NivoriaEntranceKit_v001/EntranceKit.fbx'),use_anim=False)
ob=next(o for o in bpy.context.scene.objects if o.name=='Bridge');m=ob.data;m.calc_loop_triangles();hist=collections.defaultdict(float)
for t in m.loop_triangles:
    p=sum((ob.matrix_world@m.vertices[i].co for i in t.vertices),start=__import__('mathutils').Vector())/3
    if abs(p.x)<1.1 and abs(p.y)<3 and t.normal.z>.6:hist[round(p.z,1)]+=t.area
print(json.dumps(sorted(hist.items(),key=lambda p:-p[1])[:15]))
import numpy as np
points=[];weights=[]
for t in m.loop_triangles:
    p=sum((ob.matrix_world@m.vertices[i].co for i in t.vertices),start=__import__('mathutils').Vector())/3
    n=ob.matrix_world.to_3x3()@t.normal
    if abs(p.x)<1 and abs(p.y)<3.5 and -.5<p.z<1.3 and n.z>.7:points.append(list(p));weights.append(t.area)
a=np.array(points);w=np.sqrt(np.array(weights));design=np.stack([a[:,0],a[:,1],np.ones(len(a))],axis=1);fit=np.linalg.lstsq(design*w[:,None],a[:,2]*w,rcond=None)[0]
print(json.dumps({'objectRotation':list(ob.rotation_euler),'deckFitZEqualsAXPlusBYPlusC':fit.tolist(),'weightedResidual':float(np.average((design@fit-a[:,2])**2,weights=weights)),'samples':len(points)}))
