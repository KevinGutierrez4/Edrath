import bpy,json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[3];RAW=ROOT/'ArtDirection/raw/3d/XalkoraTempleKit_v001';DOC=ROOT/'.phase-evidence/XalkoraTempleTripoBatch_20261207';OUT=ROOT/'ArtDirection/derived/3d/XalkoraTempleKit_v001'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(RAW/'TempleCollection.fbx'))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];rows=[]
for ob in objects:
 ob.data.calc_loop_triangles();parent=list(range(len(ob.data.vertices)))
 def find(i):
  while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
  return i
 for e in ob.data.edges:
  a,b=map(find,e.vertices);parent[b]=a
 groups={}
 for v in ob.data.vertices:groups.setdefault(find(v.index),[]).append(ob.matrix_world@v.co)
 parts=[]
 for key,points in groups.items():
  if len(points)<20:continue
  lo=[min(p[i] for p in points) for i in range(3)];hi=[max(p[i] for p in points) for i in range(3)]
  parts.append({'key':key,'vertices':len(points),'min':lo,'max':hi,'center':[(lo[i]+hi[i])/2 for i in range(3)]})
 rows.append({'name':ob.name,'triangles':len(ob.data.loop_triangles),'uvLayers':len(ob.data.uv_layers),'parts':sorted(parts,key=lambda x:-x['vertices'])[:80]})
(DOC/'Inspection.json').write_text(json.dumps({'objects':rows},indent=2))
for i,image in enumerate(bpy.data.images):
 if image.source=='FILE' and image.has_data:
  ext='.png' if image.file_format=='PNG' else '.jpg';image.filepath_raw=str(OUT/('Texture'+str(i)+ext));image.save()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'CollectionInspection.blend'))
points=[o.matrix_world@Vector(p) for o in objects for p in o.bound_box];lo=Vector([min(p[i] for p in points) for i in range(3)]);hi=Vector([max(p[i] for p in points) for i in range(3)]);center=(lo+hi)/2;size=hi-lo
scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.world=bpy.data.worlds.new('ReviewWorld');scene.world.color=(.45,.45,.45)
for p in [(3,-5,8),(-5,-2,3)]:
 data=bpy.data.lights.new('ReviewArea','AREA');obj=bpy.data.objects.new('ReviewArea',data);scene.collection.objects.link(obj);obj.location=center+Vector(p)*max(size)/5;data.energy=50;data.size=max(size);obj.rotation_euler=(center-obj.location).to_track_quat('-Z','Y').to_euler()
camera=bpy.data.cameras.new('Review');obj=bpy.data.objects.new('Review',camera);scene.collection.objects.link(obj);scene.camera=obj;camera.type='ORTHO';camera.ortho_scale=max(size)*1.15
for label,direction in [('AlongX',(1,0,.05)),('Front',(0,-1,.15))]:
 obj.location=center+Vector(direction).normalized()*max(size)*2;obj.rotation_euler=(center-obj.location).to_track_quat('-Z','Y').to_euler();scene.render.resolution_x=1600;scene.render.resolution_y=1100;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=str(DOC/('Batch'+label+'.png'));bpy.ops.render.render(write_still=True)
print('[TEMPLE-BATCH] '+json.dumps({'objects':len(objects),'triangles':sum(r['triangles'] for r in rows),'boundsMin':list(lo),'boundsMax':list(hi)}))
