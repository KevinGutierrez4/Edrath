import bpy,bmesh,json,math,struct
from pathlib import Path
from mathutils import Vector,Matrix
ROOT=Path(__file__).resolve().parents[3];RAW=ROOT/'ArtDirection/raw/3d/XalkoraTempleKit_v001';OUT=ROOT/'ArtDirection/derived/3d/XalkoraTempleKit_v001';DOC=ROOT/'.phase-evidence/XalkoraTempleTripoBatch_20261207'
if (OUT/'Temple.fbx').exists():raise RuntimeError('Preserve previous split')
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(RAW/'TempleCollection.fbx'))
source=next(o for o in bpy.context.scene.objects if o.type=='MESH');mesh=source.data;mesh.calc_loop_triangles();total=len(mesh.loop_triangles);parent=list(range(len(mesh.vertices)))
def find(i):
 while parent[i]!=i:parent[i]=parent[parent[i]];i=parent[i]
 return i
for edge in mesh.edges:
 a,b=map(find,edge.vertices);parent[b]=a
groups={}
for v in mesh.vertices:groups.setdefault(find(v.index),[]).append(source.matrix_world@v.co)
largest=sorted(groups,key=lambda k:-len(groups[k]))[:6]
centers={k:sum(groups[k],Vector())/len(groups[k]) for k in largest}
upper=sorted([k for k in largest if centers[k].z>.27],key=lambda k:centers[k].y);lower=sorted([k for k in largest if centers[k].z<.27],key=lambda k:centers[k].y)
if len(upper)!=3 or len(lower)!=3:raise RuntimeError('Six spatial source components required')
names=dict(zip(upper+lower,['Temple','Gallery','Stair','Column','Wall','Buttress']))
membership={k:min(largest,key=lambda seed:(sum(points,Vector())/len(points)-centers[seed]).length_squared) for k,points in groups.items()}
rows=[];pieces=[]
for idx,key in enumerate(upper+lower):
 name=names[key];ob=source.copy();ob.data=mesh.copy();bpy.context.collection.objects.link(ob);ob.name=name
 bm=bmesh.new();bm.from_mesh(ob.data);bm.verts.ensure_lookup_table();bm.faces.ensure_lookup_table()
 remove=[f for f in bm.faces if membership[find(f.verts[0].index)]!=key];bmesh.ops.delete(bm,geom=remove,context='FACES');bmesh.ops.delete(bm,geom=[v for v in bm.verts if not v.link_faces],context='VERTS');bm.to_mesh(ob.data);bm.free()
 ob.data.transform(Matrix.Rotation(math.pi*.5,4,'Z')@source.matrix_world);ob.matrix_world=Matrix.Identity(4);ob.data.update()
 lo=Vector([min(v.co[i] for v in ob.data.vertices) for i in range(3)]);hi=Vector([max(v.co[i] for v in ob.data.vertices) for i in range(3)]);anchor=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z));ob.data.transform(Matrix.Translation(-anchor));ob.data.update()
 bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
 bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',embed_textures=False)
 ob.data.calc_loop_triangles();rows.append({'id':name,'triangles':len(ob.data.loop_triangles),'vertices':len(ob.data.vertices),'uvLayers':len(ob.data.uv_layers),'sourceSeed':key,'sourceCenter':list(centers[key]),'normalizedBounds':{'min':list(lo-anchor),'max':list(hi-anchor)}});pieces.append(ob);ob.location=(idx%3,0,idx//3)
bpy.data.objects.remove(source,do_unlink=True);bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'SeparatedCollection.blend'))
# FBX preserves only base color here. Extract all original PBR bytes losslessly from GLB.
b=(RAW/'TempleCollection.glb').read_bytes();jlen=struct.unpack_from('<I',b,12)[0];doc=json.loads(b[20:20+jlen]);offset=20+jlen+8
textures=[]
for idx,image in enumerate(doc['images']):
 view=doc['bufferViews'][image['bufferView']];data=b[offset+view.get('byteOffset',0):offset+view.get('byteOffset',0)+view['byteLength']];ext='.png' if image['mimeType']=='image/png' else '.jpg';file=OUT/('Texture'+str(idx)+ext);file.write_bytes(data);textures.append({'file':file.name,'bytes':len(data),'mime':image['mimeType']})
result={'sourceTriangles':total,'outputTriangles':sum(r['triangles'] for r in rows),'parts':rows,'textures':textures,'decimation':False,'sourcePreserved':True}
if result['outputTriangles']!=total:raise RuntimeError('Every original face must belong to exactly one piece')
(DOC/'PartSeparation.json').write_text(json.dumps(result,indent=2));print('[TEMPLE-PARTS] '+json.dumps(result))
