"""Four connected components from one batch, unchanged topology/UVs; native FBX import route."""
import bpy,json,math,hashlib
from pathlib import Path
from mathutils import Vector,Matrix
ROOT=Path('C:/Users/Kevin/EDRARH');DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
SOURCE=ROOT/'ArtDirection/raw/3d/NivoriaEntrances_20261207/Entrances.fbx'
OUT=ROOT/'ArtDirection/derived/3d/NivoriaEntranceKit_v001'
if OUT.exists():raise RuntimeError('Preserve previous derived kit')
OUT.mkdir(parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(SOURCE),use_anim=False)
ob=next(o for o in bpy.context.scene.objects if o.type=='MESH')
bpy.context.view_layer.objects.active=ob;ob.select_set(True)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
if len(parts)!=4:raise RuntimeError('Expected four actual connected objects, got '+str(len(parts)))
rows=[]
for ob in parts:
    points=[ob.matrix_world@v.co for v in ob.data.vertices];lo=Vector([min(v[i] for v in points) for i in range(3)]);hi=Vector([max(v[i] for v in points) for i in range(3)]);c=(lo+hi)*.5
    key=('Ship' if c.y<0 else 'Observatory') if c.z>.25 else ('Bridge' if c.y<0 else 'Crypt')
    width={'Ship':24,'Observatory':14,'Bridge':6,'Crypt':18}[key];scale=width/(hi.y-lo.y)
    for v in ob.data.vertices:
        p=v.co;v.co=Vector(((p.y-c.y)*scale,-(p.x-c.x)*scale,(p.z-lo.z)*scale))
    ob.name=key;ob.data.name=key+'_Mesh';ob.location=(0,0,0);ob.rotation_euler=(0,0,0);ob.scale=(1,1,1)
    if key=='Crypt':
        for v in ob.data.vertices:v.co.y*=.65
    if key=='Bridge':
        for v in ob.data.vertices:v.co.z-=1.1
    ob.data.update();ob.data.calc_loop_triangles()
    rows.append({'name':key,'triangles':len(ob.data.loop_triangles),'vertices':len(ob.data.vertices),'dimensions':list(ob.dimensions),'uvLayers':len(ob.data.uv_layers),'decimated':False})
# Save delivered PBR maps without resampling; Unity material is authored separately.
for image in bpy.data.images:
    if image.size[0]>0 and image.name.startswith('NivoriaEntrancesBatch_'):
        name=image.name.split('_')[-1];image.filepath_raw=str(OUT/(name+'.png'));image.file_format='PNG';image.save()
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.export_scene.fbx(filepath=str(OUT/'EntranceKit.fbx'),use_selection=True,object_types={'MESH'},global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
(DOC/'Tripo/DerivedKit-01.json').write_text(json.dumps({'source':str(SOURCE.relative_to(ROOT)),'sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'parts':rows,'triangles':sum(r['triangles'] for r in rows),'topologyPreserved':True,'uvsPreserved':True,'texturesResampled':False},indent=2),encoding='utf8')
# Render each model from its intended entrance side. This diagnoses orientation, not game acceptance.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=16;scene.render.resolution_x=700;scene.render.resolution_y=700;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('InspectionWorld');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.15,.17,.2,1);scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.65
scene.view_settings.view_transform='AgX'
for ob in parts:
    for other in parts:other.hide_render=other!=ob
    points=[ob.matrix_world@Vector(v) for v in ob.bound_box];lo=Vector([min(v[k] for v in points) for k in range(3)]);hi=Vector([max(v[k] for v in points) for k in range(3)]);center=(lo+hi)*.5;size=hi-lo
    data=bpy.data.cameras.new('Review');cam=bpy.data.objects.new('Review',data);scene.collection.objects.link(cam);scene.camera=cam;data.type='ORTHO';data.ortho_scale=max(size.x,size.z)*1.25
    cam.location=center+Vector((.1,-1,.22)).normalized()*size.length*2;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    lampdata=bpy.data.lights.new('ReviewLight','AREA');lamp=bpy.data.objects.new('ReviewLight',lampdata);scene.collection.objects.link(lamp);lamp.location=center+Vector((-1,-2,3)).normalized()*size.length*1.5;lampdata.energy=600*size.length**2;lampdata.size=size.length;lamp.rotation_euler=(center-lamp.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(OUT/(ob.name+'-front.png'));bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(cam,do_unlink=True);bpy.data.objects.remove(lamp,do_unlink=True)
print(json.dumps(rows))
