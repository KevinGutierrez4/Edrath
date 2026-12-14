import bpy,bmesh,json,math,hashlib
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[3];RAW=ROOT/'ArtDirection/raw/3d/XalkoraEntrances_v001';OUT=ROOT/'ArtDirection/derived/3d/XalkoraEntrances_v001';DOC=ROOT/'Docs/Phase11/ExteriorIdentity/Batch'
if OUT.exists():raise RuntimeError('Preserve previous derived parts')
OUT.mkdir(parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(RAW/'Entrances.fbx'))
source=next(o for o in bpy.context.scene.objects if o.type=='MESH');mesh=source.data;mesh.calc_loop_triangles();before=len(mesh.loop_triangles);rows=[]
for index,name in enumerate(['Root','Rock','Fungi','Temple']):
    upper=index<2;right=index%2==1
    ob=source.copy();ob.data=mesh.copy();bpy.context.collection.objects.link(ob);ob.name=name
    bm=bmesh.new();bm.from_mesh(ob.data);bm.faces.ensure_lookup_table();remove=[]
    for face in bm.faces:
        center=sum((source.matrix_world@v.co for v in face.verts),Vector())/len(face.verts)
        if (center.z>.34)!=upper or (center.y>0)!=right:remove.append(face)
    bmesh.ops.delete(bm,geom=remove,context='FACES');bm.to_mesh(ob.data);bm.free();ob.data.transform(source.matrix_world);ob.matrix_world=Matrix.Identity(4);ob.data.update()
    points=[v.co for v in ob.data.vertices];lo=Vector([min(p[i] for p in points) for i in range(3)]);hi=Vector([max(p[i] for p in points) for i in range(3)]);size=hi-lo;target=[14,15,10,16][index];scale=target/size.z
    # Find the largest useful lower central opening by ray-testing the real delivered mesh.
    vertices=[v.co.copy() for v in ob.data.vertices];polys=[list(p.vertices) for p in ob.data.polygons];tree=BVHTree.FromPolygons(vertices,polys,all_triangles=False)
    best=None
    for ystep in range(17):
        y=(lo.y+hi.y)/2+(ystep-8)*size.y*.018
        for zstep in range(9):
            floor=lo.z+size.z*(.018+zstep*.012);hits=0
            for u in range(5):
                for v in range(7):
                    origin=Vector((hi.x+.02,y+(u-2)*(.55/scale),floor+.25/scale+v*(2.4/scale)/6));hit=tree.ray_cast(origin,Vector((-1,0,0)),size.x+.04)
                    hits+=hit[0] is not None
            score=hits+abs(y-(lo.y+hi.y)/2)/size.y*.15+(floor-lo.z)/size.z*.1
            if best is None or score<best[0]:best=(score,y,floor,hits)
    _,door_y,floor,hits=best;removed=0
    # Locally clear only geometry hit by the human-sized central passage, preserving the raw.
    if hits:
        bm=bmesh.new();bm.from_mesh(ob.data);bm.faces.ensure_lookup_table();cut=[]
        for face in bm.faces:
            c=face.calc_center_median()
            if abs(c.y-door_y)<1.25/scale and floor+.12/scale<c.z<floor+2.85/scale:cut.append(face)
        removed=len(cut);bmesh.ops.delete(bm,geom=cut,context='FACES');bm.to_mesh(ob.data);bm.free()
    rotation=Matrix.Rotation(math.pi*.5,4,'Z');anchor=Vector((-door_y,hi.x,floor));ob.data.transform(Matrix.Translation(-anchor)@rotation);ob.data.update()
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},use_mesh_modifiers=False,mesh_smooth_type='OFF',use_tspace=True,bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',embed_textures=False)
    ob.data.calc_loop_triangles();rows.append({'id':name,'targetHeight':target,'triangles':len(ob.data.loop_triangles),'uvLayers':len(ob.data.uv_layers),'originalBounds':{'min':list(lo),'max':list(hi)},'openingAnchorSource':list(anchor),'initialPassageRaysBlocked':hits,'localPassageFacesRemoved':removed,'file':str((OUT/(name+'.fbx')).relative_to(ROOT)).replace('\\','/')})
    bpy.data.objects.remove(ob,do_unlink=True)
(DOC/'PartSeparation.json').write_text(json.dumps({'sourceTriangles':before,'parts':rows,'outputTriangles':sum(r['triangles'] for r in rows),'sourcePreserved':True,'decimation':False,'note':'Four spatially separated assemblies from one generation; opening anchor and limited local passage cleanup. Original GLB/FBX unchanged.'},indent=2))
print('[ENTRANCE-PARTS] '+json.dumps(rows))
