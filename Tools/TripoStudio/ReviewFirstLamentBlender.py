"""Native FBX audit and isolated renders. Does not save a scene or alter the mesh."""
import bpy,json,math,hashlib,datetime,traceback,sys
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/FirstLamentCollection_20261127_01'
RAW=ROOT/'ArtDirection/raw/3d/FirstLamentCollection_20261127_01'
NEUTRAL='--neutral' in sys.argv
OUT=DOC/('BlenderReviewNeutral' if NEUTRAL else 'BlenderReview')
METRICS=DOC/('BlenderGeometryNeutral.json' if NEUTRAL else 'BlenderGeometry.json')

def components(mesh,matrix):
    parents=list(range(len(mesh.vertices)))
    def find(v):
        while parents[v]!=v:parents[v]=parents[parents[v]];v=parents[v]
        return v
    for edge in mesh.edges:
        a,b=edge.vertices;ra,rb=find(a),find(b)
        if ra!=rb:parents[rb]=ra
    groups={}
    for v in mesh.vertices:
        k=find(v.index);p=matrix@v.co
        r=groups.setdefault(k,{'vertices':0,'triangles':0,'min':[float('inf')]*3,'max':[-float('inf')]*3})
        r['vertices']+=1
        for i in range(3):r['min'][i]=min(r['min'][i],p[i]);r['max'][i]=max(r['max'][i],p[i])
    for f in mesh.polygons:groups[find(f.vertices[0])]['triangles']+=max(0,len(f.vertices)-2)
    rows=sorted(groups.values(),key=lambda r:r['triangles'],reverse=True)
    for r in rows:r['size']=[r['max'][i]-r['min'][i] for i in range(3)]
    return {'count':len(rows),'componentsOver100Triangles':sum(r['triangles']>=100 for r in rows),'largest':rows[:120],'note':'Topological index-connected components; UV/normal splits can over-separate physical objects. These are not named modular prefabs.'}

def material():
    mat=bpy.data.materials.new('Delivered_PBR_for_inspection');mat.use_nodes=True
    nodes=mat.node_tree.nodes;links=mat.node_tree.links;bsdf=nodes.get('Principled BSDF')
    def image(name,filename,space):
        n=nodes.new('ShaderNodeTexImage');n.name=name;n.image=bpy.data.images.load(str(RAW/filename),check_existing=True);n.image.colorspace_settings.name=space;return n
    base=image('Delivered base color','texture-0.jpeg','sRGB');links.new(base.outputs['Color'],bsdf.inputs['Base Color'])
    orm=image('Delivered packed ORM','texture-1.jpeg','Non-Color');split=nodes.new('ShaderNodeSeparateColor');links.new(orm.outputs['Color'],split.inputs['Color']);links.new(split.outputs['Green'],bsdf.inputs['Roughness']);links.new(split.outputs['Blue'],bsdf.inputs['Metallic'])
    normal=image('Delivered OpenGL normal','texture-2.png','Non-Color');nm=nodes.new('ShaderNodeNormalMap');links.new(normal.outputs['Color'],nm.inputs['Color']);links.new(nm.outputs['Normal'],bsdf.inputs['Normal'])
    return mat

def main():
    if OUT.exists():raise RuntimeError('Preserve previous review; use a distinct run')
    OUT.mkdir()
    source=RAW/'FirstLamentCollection.fbx'
    if not source.read_bytes()[:21].startswith(b'Kaydara FBX Binary'):raise ValueError('Not a binary FBX')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source),use_anim=False)
    objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
    if not objects:raise ValueError('No imported mesh')
    rows=[];points=[];total=0
    for ob in objects:
        mesh=ob.data;mesh.calc_loop_triangles();tris=len(mesh.loop_triangles);total+=tris
        points.extend(ob.matrix_world@Vector(c) for c in ob.bound_box)
        finite=all(math.isfinite(x) for v in mesh.vertices for x in v.co)
        zero=sum(t.area==0 for t in mesh.loop_triangles)
        rows.append({'name':ob.name,'vertices':len(mesh.vertices),'triangles':tris,'polygons':len(mesh.polygons),'finiteVertices':finite,'degenerateZeroAreaTriangles':zero,'uvLayers':len(mesh.uv_layers),'materials':len(mesh.materials),'components':components(mesh,ob.matrix_world),'matrixWorld':[list(r) for r in ob.matrix_world]})
    low=Vector([min(p[i] for p in points) for i in range(3)]);high=Vector([max(p[i] for p in points) for i in range(3)]);center=(low+high)/2;size=high-low
    report={'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'blenderVersion':bpy.app.version_string,'sourceSha256':hashlib.sha256(source.read_bytes()).hexdigest(),'sourceBytes':source.stat().st_size,'nativeFbxImport':True,'meshObjects':len(objects),'triangles':total,'bounds':{'min':list(low),'max':list(high),'size':list(size),'units':'Blender scene units; not calibrated real-world meters'},'objects':rows,'glbDeclaredTriangles':json.loads((DOC/'GlbInspection.json').read_text())['triangles'],'renders':[],'sourceModified':False,'geometrySimplified':False,'note':'Isolated neutral-light renders, not campaign gameplay screenshots. Material uses exactly the delivered baseColor/ORM/normal maps. No emissive map exists in GLB.'}
    METRICS.write_text(json.dumps(report,indent=2),encoding='utf-8')
    mat=material()
    for ob in objects:
        for i in range(len(ob.data.materials)):ob.data.materials[i]=mat
        if not ob.data.materials:ob.data.materials.append(mat)
    scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=12;scene.cycles.use_denoising=True
    scene.render.resolution_x=1280;scene.render.resolution_y=960;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.world=bpy.data.worlds.new('Neutral review world');scene.world.use_nodes=True;scene.world.node_tree.nodes['Background'].inputs['Color'].default_value=(.19,.20,.21,1);scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value=.7
    scene.view_settings.view_transform='Standard'
    for name,vec,power in [('Key',(1,-2,3),90 if NEUTRAL else 900),('Fill',(-2,1,2),50 if NEUTRAL else 600)]:
        data=bpy.data.lights.new(name,'AREA');light=bpy.data.objects.new(name,data);scene.collection.objects.link(light);light.location=center+Vector(vec).normalized()*size.length*1.8;data.energy=power*size.length**2;data.shape='DISK';data.size=size.length*2;light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
    data=bpy.data.cameras.new('AuditCamera');cam=bpy.data.objects.new('AuditCamera',data);scene.collection.objects.link(cam);scene.camera=cam;data.type='ORTHO';data.clip_start=.0001;data.clip_end=10000
    views=[('front',(1,0,.03)),('rear',(-1,0,.03)),('left',(0,-1,.03)),('right',(0,1,.03)),('top',(0,.001,1)),('three-quarter',(1,-1,.6))] if NEUTRAL else [('front',(0,-1,.03)),('rear',(0,1,.03)),('left',(-1,0,.03)),('right',(1,0,.03)),('top',(0,.001,1)),('three-quarter',(1,-1,.6))]
    for label,vec in views:
        cam.location=center+Vector(vec).normalized()*(size.length*2+1);cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();bpy.context.view_layer.update()
        inv=cam.matrix_world.inverted();projected=[inv@p for p in points];height=max(abs(p.y) for p in projected)*2;width=max(abs(p.x) for p in projected)*2;data.ortho_scale=max(width,height*scene.render.resolution_x/scene.render.resolution_y)*1.1
        target=OUT/(label+'.png');scene.render.filepath=str(target);bpy.ops.render.render(write_still=True)
        report['renders'].append({'label':label,'file':target.relative_to(ROOT).as_posix(),'cameraVector':list(vec)})
        METRICS.write_text(json.dumps(report,indent=2),encoding='utf-8')
    report['finishedUtc']=datetime.datetime.now(datetime.timezone.utc).isoformat();report['success']=all(r['finiteVertices'] for r in rows)
    METRICS.write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('[FIRST-LAMENT-REVIEW] '+json.dumps({'triangles':total,'meshObjects':len(objects),'size':list(size),'componentCounts':[r['components']['count'] for r in rows],'renders':len(report['renders']),'success':report['success']}),flush=True)

try:main()
except Exception as e:
    (DOC/'BlenderReviewError.json').write_text(json.dumps({'error':str(e),'trace':traceback.format_exc()},indent=2),encoding='utf-8');raise
