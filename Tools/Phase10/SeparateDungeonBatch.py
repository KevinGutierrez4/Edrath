import bpy,json,math,hashlib
from pathlib import Path
from mathutils import Vector,Matrix
ROOT=Path('C:/Users/Kevin/EDRARH');RAW=ROOT/'ArtDirection/raw/3d/NivoriaDungeonExpansion_20261208';OUT=ROOT/'ArtDirection/derived/3d/NivoriaDungeonExpansion_20261208'
OUT.mkdir(parents=True,exist_ok=False)
bpy.ops.wm.open_mainfile(filepath=str(RAW/'Inspection.blend'))
source=next(o for o in bpy.context.scene.objects if o.type=='MESH');mesh=source.data;mesh.calc_loop_triangles()
points=[source.matrix_world@v.co for v in mesh.vertices];groups=[[] for _ in range(16)]
# Camera-facing sheet lies in Y/Z with X providing actual sculptural depth.
# Assign complete connected components rather than slicing triangles through a prop.
parents=list(range(len(points)))
def find(a):
 while parents[a]!=a:parents[a]=parents[parents[a]];a=parents[a]
 return a
for edge in mesh.edges:
 a,b=map(find,edge.vertices)
 if a!=b:parents[b]=a
clusters={}
for i,p in enumerate(points):clusters.setdefault(find(i),[]).append(i)
assignment={};components=[]
for key,ids in clusters.items():
 lo=Vector([min(points[i][k] for i in ids) for k in range(3)]);hi=Vector([max(points[i][k] for i in ids) for k in range(3)]);c=(lo+hi)*.5
 col=max(0,min(3,int((c.y+.5)*4)));row=max(0,min(3,3-int(c.z*4)))
 assignment[key]=row*4+col
 if len(ids)>100:components.append({'vertices':len(ids),'part':row*4+col,'min':list(lo),'max':list(hi)})
for poly in mesh.polygons:groups[assignment[find(poly.vertices[0])]].append(poly.index)
uv=mesh.uv_layers.active.data;rows=[]
for index,faces in enumerate(groups):
 if len(faces)<500:raise RuntimeError('Missing substantial sheet prop '+str(index))
 used={v for f in faces for v in mesh.polygons[f].vertices};ids=sorted(used);mapping={old:new for new,old in enumerate(ids)}
 coords=[points[i].copy() for i in ids];lo=Vector([min(p[k] for p in coords) for k in range(3)]);hi=Vector([max(p[k] for p in coords) for k in range(3)])
 origin=Vector(((lo.x+hi.x)*.5,(lo.y+hi.y)*.5,lo.z));rot=Matrix.Rotation(-math.pi*.5,3,'Z')
 coords=[rot@(p-origin) for p in coords];polys=[[mapping[v] for v in mesh.polygons[f].vertices] for f in faces]
 data=bpy.data.meshes.new('Prop%02d'%index);data.from_pydata(coords,[],polys);data.update();layer=data.uv_layers.new(name='UVMap');j=0
 for f in faces:
  for loop in mesh.polygons[f].loop_indices:layer.data[j].uv=uv[loop].uv;j+=1
 for mat in mesh.materials:data.materials.append(mat)
 ob=bpy.data.objects.new('Prop%02d'%index,data);bpy.context.collection.objects.link(ob)
 bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
 file=OUT/('Prop%02d.fbx'%index)
 bpy.ops.export_scene.fbx(filepath=str(file),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
 data.calc_loop_triangles();rows.append({'index':index,'triangles':len(data.loop_triangles),'vertices':len(data.vertices),'uvLayers':len(data.uv_layers),'sourceBounds':{'min':list(lo),'max':list(hi)},'file':str(file.relative_to(ROOT)).replace('\\','/'),'sha256':hashlib.sha256(file.read_bytes()).hexdigest()});bpy.data.objects.remove(ob,do_unlink=True)
for image in bpy.data.images:
 if image.size[0]<=0:continue
 name=next((n for n in ['basecolor','metallic','normal','roughness'] if n in image.name.lower()),None)
 if name:image.filepath_raw=str(OUT/(name+'.png'));image.file_format='PNG';image.save()
report={'sourceTriangles':len(mesh.loop_triangles),'outputTriangles':sum(r['triangles'] for r in rows),'parts':rows,'components':components,'sourcePreserved':True,'decimated':False}
assert report['sourceTriangles']==report['outputTriangles']
(ROOT/'.phase-evidence/NivoriaDungeonExpansion_20261208/Tripo/Separation.json').write_text(json.dumps(report,indent=2))
print(json.dumps({'parts':[{'index':r['index'],'triangles':r['triangles']} for r in rows],'total':report['outputTriangles']}))
