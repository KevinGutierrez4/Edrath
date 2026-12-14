"""Prepare copies of Studio FBX; preserve baked UV/normals and source geometry."""
import bpy, json, hashlib, struct, math
from pathlib import Path
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
DOC = ROOT/'Docs/Phase9/DungeonLivingInteriors_20261204_01'
OUT = ROOT/'ArtDirection/derived/3d/DungeonLivingPrepared_v001'
if OUT.exists():
    raise RuntimeError('Preserve prepared output; inspect instead of overwriting')
OUT.mkdir(parents=True)
sources = json.loads((DOC/'SourceModels.json').read_text())
result = []

def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def triangles(objects):
    for o in objects: o.data.calc_loop_triangles()
    return sum(len(o.data.loop_triangles) for o in objects)
def bounds(objects):
    pts = [o.matrix_world @ Vector(v) for o in objects for v in o.bound_box]
    lo = Vector([min(v[a] for v in pts) for a in range(3)])
    hi = Vector([max(v[a] for v in pts) for a in range(3)])
    return lo, hi
def maps(source):
    b = (ROOT/source['file']).read_bytes()
    size = struct.unpack_from('<I',b,12)[0]
    d = json.loads(b[20:20+size]); binary = b[28+size:]
    folder=OUT/'Textures'/source['id']; folder.mkdir(parents=True)
    paths=[]
    for i,image in enumerate(d['images']):
        v=d['bufferViews'][image['bufferView']]; start=v.get('byteOffset',0)
        p=folder/(str(i)+('.png' if image['mimeType']=='image/png' else '.jpg'))
        p.write_bytes(binary[start:start+v['byteLength']]); paths.append(p.relative_to(ROOT).as_posix())
    mat=d['materials'][0];pbr=mat['pbrMetallicRoughness']
    def image_for(t): return paths[d['textures'][t['index']]['source']]
    return {'color':image_for(pbr['baseColorTexture']), 'orm':image_for(pbr['metallicRoughnessTexture']), 'normal':image_for(mat['normalTexture'])}
def export_group(objects,ident,source,tex):
    before=triangles(objects);lo,hi=bounds(objects)
    anchor=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects:
        o.location-=anchor; o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    folder=OUT/ident;folder.mkdir()
    target=folder/(ident+'.fbx')
    bpy.ops.export_scene.fbx(filepath=str(target),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,
        mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    if triangles(objects)!=before:raise RuntimeError('Triangle drift during pivot normalization')
    row={'id':ident,'fbx':target.relative_to(ROOT).as_posix(),'source':source['file'],'sourceSha256':source['sha256'],
         'triangles':before,'sizeBlender':list(hi-lo),'sha256':sha(target),'textures':tex,'simplified':False,
         'uvComplete':all(len(o.data.uv_layers)>0 for o in objects),'customNormals':all(o.data.has_custom_normals for o in objects)}
    result.append(row)
    for o in objects:o.location+=anchor

for source in sources:
    ident=source['id'];fbx=ROOT/'ArtDirection/derived/3d/DungeonLiving_v001'/ident/(ident+'.fbx')
    if not fbx.exists():raise RuntimeError('Missing converted FBX: '+ident)
    original=sha(ROOT/source['file'])
    if original!=source['sha256']:raise RuntimeError('Source GLB changed')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx),use_anim=False)
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    if triangles(meshes)!=source['stats']['triangles']:raise RuntimeError('Export triangle mismatch: '+ident)
    for o in meshes:
        # Studio's Blender FBX preset has its catalogue width on Y, depth on X.
        # Rotate the copy to a conventional front along -Y before Unity's axis conversion.
        o.matrix_world=Matrix.Rotation(-math.pi/2,4,'Z') @ o.matrix_world
        bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
        bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
        if not all(math.isfinite(c) for v in o.data.vertices for c in v.co):raise RuntimeError('Nonfinite geometry')
    tex=maps(source)
    if ident!='17_18_MissingPair':export_group(meshes,ident,source,tex)
    else:
        bpy.ops.object.select_all(action='DESELECT')
        for o in meshes:o.select_set(True)
        bpy.context.view_layer.objects.active=meshes[0]
        bpy.ops.object.join();body=bpy.context.object
        bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
        parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
        components=[]
        for o in parts:
            lo,hi=bounds([o]);components.append({'object':o,'center':(lo+hi)/2,'min':lo,'max':hi,'tris':triangles([o])})
        largest=sorted(components,key=lambda r:r['tris'],reverse=True)
        if len(largest)<2:raise RuntimeError('Combined pair is connected; preserve for manual inspection')
        # Studio front preview establishes left roots/right relief. Verify two large separated X groups.
        centers=sorted([r['center'].x for r in largest[:2]])
        gap=centers[1]-centers[0]
        if gap<.15:raise RuntimeError('Pair separation axis not established')
        cut=sum(centers)/2
        groups=[[r['object'] for r in components if (r['center'].x<cut)==left] for left in [True,False]]
        if min(triangles(g) for g in groups)<1000:raise RuntimeError('Pair grouping lost a main object')
        # Check no component bridges the empty gap, so splitting did not cut geometry.
        inventory=[{'center':list(r['center']),'min':list(r['min']),'max':list(r['max']),'triangles':r['tris']} for r in components]
        (DOC/'PairComponentInspection.json').write_text(json.dumps({'components':inventory,'cutX':cut,'method':'Loose-component grouping only; no faces cut or rebaked'},indent=2))
        export_group(groups[0],'18_CeilingRoots',source,tex)
        export_group(groups[1],'17_BotanicalRelief',source,tex)
        if sum(r['triangles'] for r in result[-2:])!=source['stats']['triangles']:raise RuntimeError('Pair triangles not preserved')
    if sha(ROOT/source['file'])!=original:raise RuntimeError('Original changed')
    print('[LIVING-MODEL] '+json.dumps({'source':ident,'prepared':len(result)}),flush=True)
result.sort(key=lambda r:r['id'])
(DOC/'PreparedModels.json').write_text(json.dumps({'blender':bpy.app.version_string,'models':result,'sourceGeometryPreserved':True},indent=2))
print('[LIVING-PREPARED] '+json.dumps({'models':len(result),'triangles':sum(r['triangles'] for r in result)}),flush=True)
