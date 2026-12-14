"""Separate actual disconnected components of a copy; no decimation, no remote generation."""
import bpy,json,hashlib,datetime,math,traceback
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/FirstLamentMapIntegration_20261127_01'
SOURCE=ROOT/'ArtDirection/raw/3d/FirstLamentCollection_20261127_01/FirstLamentCollection.fbx'
OUT=ROOT/'ArtDirection/derived/3d/FirstLamentKit_v001'
def bounds(ob):
    p=[ob.matrix_world@Vector(v) for v in ob.bound_box]
    lo=Vector([min(v[i] for v in p) for i in range(3)]);hi=Vector([max(v[i] for v in p) for i in range(3)])
    return lo,hi
def stats(objects):
    result={'vertices':0,'triangles':0,'loops':0,'area':0,'uvLayers':True,'customNormals':True}
    for ob in objects:
        m=ob.data;m.calc_loop_triangles();result['vertices']+=len(m.vertices);result['triangles']+=len(m.loop_triangles);result['loops']+=len(m.loops);result['area']+=math.fsum(t.area for t in m.loop_triangles);result['uvLayers']&=len(m.uv_layers)>0;result['customNormals']&=m.has_custom_normals
    return result
def main():
    if OUT.exists():raise RuntimeError('Preserve existing derived kit')
    OUT.mkdir(parents=True)
    original=hashlib.sha256(SOURCE.read_bytes()).hexdigest()
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(SOURCE),use_anim=False)
    ob=next(o for o in bpy.context.scene.objects if o.type=='MESH');before=stats([ob])
    if before['triangles']!=884932:raise ValueError('Unexpected source')
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
    parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
    if len(parts)!=33:raise ValueError('Unexpected number of disconnected parts')
    parts.sort(key=lambda o:(-round(bounds(o)[0].z,5),-round((bounds(o)[0].y+bounds(o)[1].y)*.5,5),-len(o.data.polygons)))
    rows=[]
    for index,part in enumerate(parts):
        part.name='FLP_'+str(index).zfill(2);part.data.name=part.name+'_Mesh'
        lo,hi=bounds(part);anchor=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
        bpy.ops.object.select_all(action='DESELECT');part.select_set(True);bpy.context.view_layer.objects.active=part;bpy.context.scene.cursor.location=anchor;bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
        nlo,nhi=bounds(part)
        if (lo-nlo).length>1e-6 or (hi-nhi).length>1e-6:raise ValueError('Origin relocation changed shape')
        part.data.calc_loop_triangles()
        rows.append({'id':part.name,'sourceBounds':{'min':list(lo),'max':list(hi),'size':list(hi-lo)},'sourceAnchor':list(anchor),'triangles':len(part.data.loop_triangles),'vertices':len(part.data.vertices),'customNormals':part.data.has_custom_normals,'uvLayers':len(part.data.uv_layers)})
    after=stats(parts)
    if any(before[k]!=after[k] for k in ['vertices','triangles','loops','uvLayers','customNormals']) or abs(before['area']-after['area'])>max(1,before['area'])*1e-6:raise ValueError('Separation did not preserve source attributes')
    bpy.ops.object.select_all(action='DESELECT')
    for part in parts:part.select_set(True)
    destination=OUT/'FirstLamentParts.fbx'
    bpy.ops.export_scene.fbx(filepath=str(destination),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',embed_textures=False)
    if hashlib.sha256(SOURCE.read_bytes()).hexdigest()!=original:raise ValueError('Original changed')
    report={'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'blender':bpy.app.version_string,'source':SOURCE.relative_to(ROOT).as_posix(),'sourceSha256':original,'derived':destination.relative_to(ROOT).as_posix(),'derivedSha256':hashlib.sha256(destination.read_bytes()).hexdigest(),'bytes':destination.stat().st_size,'before':before,'after':after,'components':rows,'sourcePreserved':True,'decimation':False,'texturesRebaked':False,'pivot':'Individual base-centre, original world layout preserved inside export. Unity wrappers calibrate size separately.','note':'33 topological parts, not a claim that all 46 reference groups were restored.'}
    (DOC/'PartSeparation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('[FIRST-LAMENT-SPLIT] '+json.dumps({'parts':len(rows),'triangles':after['triangles'],'verticesPreserved':before['vertices']==after['vertices'],'customNormalsPreserved':before['customNormals']==after['customNormals'],'sourcePreserved':True}),flush=True)
try:main()
except Exception as e:
    (DOC/'SplitError.json').write_text(json.dumps({'error':str(e),'trace':traceback.format_exc()},indent=2),encoding='utf-8');raise
