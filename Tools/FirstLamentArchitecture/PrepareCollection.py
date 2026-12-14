import bpy,json,math,hashlib,traceback
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
RAW=ROOT/'ArtDirection/raw/3d/FirstLamentArchitecture_20261128_01'
OUT=ROOT/'ArtDirection/derived/3d/FirstLamentArchitecture_20261128_01'
DOC=ROOT/'Docs/Phase9/FirstLamentArchitecture_20261128_01'
def bounds(ob):
    pts=[ob.matrix_world@Vector(v) for v in ob.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]),Vector([max(p[i] for p in pts) for i in range(3)])
def tris(ob):ob.data.calc_loop_triangles();return len(ob.data.loop_triangles)
def main():
    OUT.mkdir(parents=True,exist_ok=True)
    if (OUT/'Parts.fbx').exists():raise RuntimeError('Preserve existing derivative')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(RAW/'Collection.fbx'))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    before=sum(tris(o) for o in meshes)
    bpy.ops.object.select_all(action='DESELECT')
    for ob in meshes:ob.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0];bpy.ops.object.join();joined=bpy.context.object
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.separate(type='LOOSE');bpy.ops.object.mode_set(mode='OBJECT')
    parts=sorted([o for o in bpy.context.scene.objects if o.type=='MESH'],key=tris,reverse=True)
    topology=[{'triangles':tris(o),'bounds':[list(v) for v in bounds(o)]} for o in parts]
    if len(parts)<6:raise RuntimeError('Fewer than six disconnected subjects; inspect before placement')
    anchors=parts[:6]
    for fragment in parts[6:]:
        lo,hi=bounds(fragment);center=(lo+hi)*.5
        target=min(anchors,key=lambda o:((sum(bounds(o),Vector())*.5)-center).length)
        bpy.ops.object.select_all(action='DESELECT');target.select_set(True);fragment.select_set(True);bpy.context.view_layer.objects.active=target;bpy.ops.object.join()
    anchors.sort(key=lambda o:(round(((bounds(o)[0]+bounds(o)[1])*.5).y,1),((bounds(o)[0]+bounds(o)[1])*.5).x))
    rows=[]
    for i,ob in enumerate(anchors):
        ob.name='CAP_'+str(i).zfill(2)
        lo,hi=bounds(ob);anchor=Vector(((lo.x+hi.x)*.5,(lo.y+hi.y)*.5,lo.z))
        bpy.context.scene.cursor.location=anchor;bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
        rows.append({'id':ob.name,'triangles':tris(ob),'vertices':len(ob.data.vertices),'sourceBounds':{'min':list(lo),'max':list(hi),'size':list(hi-lo)},'uvLayers':len(ob.data.uv_layers),'customNormals':ob.data.has_custom_normals})
    if sum(tris(o) for o in anchors)!=before:raise RuntimeError('Triangle preservation failed')
    bpy.ops.object.select_all(action='DESELECT')
    for ob in anchors:ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/'Parts.fbx'),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
    scene=bpy.context.scene;scene.render.engine='BLENDER_EEVEE_NEXT';scene.render.resolution_x=900;scene.render.resolution_y=750;scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new('Neutral review');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.18,.18,1);scene.world.node_tree.nodes['Background'].inputs[1].default_value=.5
    bpy.ops.object.light_add(type='SUN',location=(3,-4,7));sun=bpy.context.object;sun.rotation_euler=(math.radians(25),math.radians(-20),math.radians(-30));sun.data.energy=2
    bpy.ops.object.camera_add();camera=bpy.context.object;scene.camera=camera;camera.data.type='ORTHO'
    for ob,row in zip(anchors,rows):
        for other in anchors:other.hide_render=other!=ob
        lo,hi=bounds(ob);center=(lo+hi)*.5;size=max(hi-lo);camera.location=center+Vector((1.2,-2,1.2))*size;camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=size*1.65
        scene.render.filepath=str(DOC/(row['id']+'-review.png'));bpy.ops.render.render(write_still=True)
        row['preview']=(DOC/(row['id']+'-review.png')).relative_to(ROOT).as_posix()
    report={'success':True,'blender':bpy.app.version_string,'triangles':before,'topologicalComponents':len(parts),'parts':rows,'decimated':False,'sourcePreserved':True,'note':'Fragments grouped to nearest of six largest topological bodies; review each silhouette before use. Exact kit openings are authored independently.'}
    (DOC/'CollectionInspection.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('[ARCHITECTURE COLLECTION] '+json.dumps({'triangles':before,'topologicalComponents':len(parts),'parts':[{'id':r['id'],'triangles':r['triangles']} for r in rows]}),flush=True)
try:main()
except Exception as e:(DOC/'CollectionInspectionError.json').write_text(json.dumps({'error':str(e),'trace':traceback.format_exc()},indent=2),encoding='utf-8');raise
