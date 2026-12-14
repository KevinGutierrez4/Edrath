import bpy,json,sys,math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3]
DOC=ROOT/'Docs/Phase11/ExteriorIdentity/Batch'
SOURCE=ROOT/'ArtDirection/raw/3d/XalkoraEntrances_v001/Entrances.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(SOURCE))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
rows=[]
for ob in objects:
    ob.data.calc_loop_triangles();parent=list(range(len(ob.data.vertices)))
    def find(i):
        while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
        return i
    for edge in ob.data.edges:
        a,b=map(find,edge.vertices);parent[b]=a
    groups={}
    for vertex in ob.data.vertices:groups.setdefault(find(vertex.index),[]).append(ob.matrix_world@vertex.co)
    parts=[]
    for key,points in groups.items():
        if len(points)<30:continue
        lo=[min(p[i] for p in points) for i in range(3)];hi=[max(p[i] for p in points) for i in range(3)]
        parts.append({'key':key,'vertices':len(points),'min':lo,'max':hi,'center':[(lo[i]+hi[i])/2 for i in range(3)]})
    rows.append({'name':ob.name,'triangles':len(ob.data.loop_triangles),'parts':sorted(parts,key=lambda x:-x['vertices'])[:100]})
DOC.mkdir(parents=True,exist_ok=True)
(DOC/'Inspection.json').write_text(json.dumps({'objects':rows},indent=2))
points=[o.matrix_world@Vector(p) for o in objects for p in o.bound_box];lo=Vector([min(p[i] for p in points) for i in range(3)]);hi=Vector([max(p[i] for p in points) for i in range(3)]);center=(lo+hi)/2;size=hi-lo
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.world=bpy.data.worlds.new('ReviewWorld');scene.world.color=(.35,.35,.35)
for p in [(3,-5,8),(-5,-2,3)]:
    data=bpy.data.lights.new('ReviewArea','AREA');obj=bpy.data.objects.new('ReviewArea',data);scene.collection.objects.link(obj);obj.location=center+Vector(p)*max(size)/5;data.energy=30;data.shape='DISK';data.size=max(size);obj.rotation_euler=(center-obj.location).to_track_quat('-Z','Y').to_euler()
camera=bpy.data.cameras.new('Review');obj=bpy.data.objects.new('Review',camera);scene.collection.objects.link(obj);scene.camera=obj;camera.type='ORTHO';camera.ortho_scale=max(size)*1.25
for label,direction in [('Front',(0,-1,.25)),('Side',(1,-1,.4)),('Top',(0,-.05,1)),('AlongX',(1,0,.05)),('AlongNegX',(-1,0,.05))]:
    obj.location=center+Vector(direction).normalized()*max(size)*2;obj.rotation_euler=(center-obj.location).to_track_quat('-Z','Y').to_euler();scene.render.resolution_x=1200;scene.render.resolution_y=900;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=str(DOC/('Model'+label+'.png'));bpy.ops.render.render(write_still=True)
print('[BATCH-INSPECT] '+json.dumps({'objects':len(objects),'triangles':sum(x['triangles'] for x in rows),'size':list(size)}))
