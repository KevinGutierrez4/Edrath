import bpy,json,sys,math,hashlib
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2];code=sys.argv[sys.argv.index('--')+1]
raw=root/f'ArtDirection/raw/3d/DungeonExteriorSectors_v001/{code}.fbx';out=root/f'ArtDirection/derived/3d/DungeonExteriorSectors_v001/{code}'
if out.exists():raise RuntimeError('Preserve prior derived kit')
out.mkdir(parents=True);source_hash=hashlib.sha256(raw.read_bytes()).hexdigest()
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(raw),use_anim=False)
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];before=sum(len(o.data.loop_triangles) for o in meshes)
for o in meshes:o.data.calc_loop_triangles()
before=sum(len(o.data.loop_triangles) for o in meshes)
bpy.ops.object.select_all(action='DESELECT')
for o in meshes:o.select_set(True)
bpy.context.view_layer.objects.active=meshes[0];bpy.ops.object.join();joined=bpy.context.object
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
def bounds(o):
    points=[o.matrix_world@Vector(v) for v in o.bound_box]
    low=Vector([min(p[i] for p in points) for i in range(3)]);high=Vector([max(p[i] for p in points) for i in range(3)])
    return low,high,(low+high)*.5
for o in parts:o.data.calc_loop_triangles()
main=sorted(parts,key=lambda o:-len(o.data.loop_triangles))[:6]
if len(main)<6:raise RuntimeError('Fewer than six disconnected pieces; inspect before any substitution')
# Tripo collection is laid out along Y (columns) and Z (rows); +X is its front.
rows=sorted(main,key=lambda o:-bounds(o)[2].z);ordered=sorted(rows[:3],key=lambda o:-bounds(o)[2].y)+sorted(rows[3:],key=lambda o:-bounds(o)[2].y)
centers=[bounds(o)[2].copy() for o in ordered];clusters=[[o] for o in ordered]
for o in parts:
    if o not in main:
        center=bounds(o)[2];nearest=min(range(6),key=lambda n:(center-centers[n]).length_squared);clusters[nearest].append(o)
records=[]
for index,cluster in enumerate(clusters):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in cluster:ob.select_set(True)
    bpy.context.view_layer.objects.active=cluster[0]
    if len(cluster)>1:bpy.ops.object.join()
    ob=bpy.context.object;low,high,_=bounds(ob);anchor=Vector(((low.x+high.x)*.5,(low.y+high.y)*.5,low.z))
    bpy.context.scene.cursor.location=anchor;bpy.ops.object.origin_set(type='ORIGIN_CURSOR');ob.location=Vector((0,0,0));ob.rotation_euler.rotate_axis('Z',-math.pi/2)
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True);ob.name=f'{code}_Part{index}';ob.data.name=ob.name+'_Mesh';ob.data.calc_loop_triangles()
    low,high,_=bounds(ob);records.append(dict(id=ob.name,index=index,triangles=len(ob.data.loop_triangles),vertices=len(ob.data.vertices),size=list(high-low),uvLayers=len(ob.data.uv_layers),customNormals=ob.data.has_custom_normals))
textures=[]
for i in bpy.data.images:
    if i.packed_file:
        filename=i.name+'.jpg';dest=out/filename;dest.write_bytes(bytes(i.packed_file.data));textures.append(dict(name=i.name,path=dest.relative_to(root).as_posix(),bytes=dest.stat().st_size))
after=sum(r['triangles'] for r in records)
if before!=after or hashlib.sha256(raw.read_bytes()).hexdigest()!=source_hash:raise RuntimeError('Source or topology changed')
bpy.ops.object.select_all(action='SELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(out/f'{code}.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/f'{code}-Parts.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',embed_textures=False)
report=dict(code=code,source=raw.relative_to(root).as_posix(),sourceSha256=source_hash,before=before,after=after,parts=records,textures=textures,rawPreserved=True,geometrySimplified=False,uvPreserved=True,axes='Source +X front rotated to Blender -Y, FBX -Z forward /Y up',note='Six largest islands seed the six image cells; minor islands join nearest seed without altering geometry. Verify semantics and orientation in Unity.')
(root/f'Docs/Phase9/DungeonExteriorSectors_20261129_01/{code}-Separation.json').write_text(json.dumps(report,indent=2),encoding='utf-8');print('[SEPARATION] '+json.dumps(report))
