import bpy,json,sys,hashlib
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2]
code=sys.argv[sys.argv.index('--')+1]
source=root/f'ArtDirection/raw/3d/DungeonExteriorSectors_v001/{code}.fbx'
out=root/'Docs/Phase9/DungeonExteriorSectors_20261129_01'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(source),use_anim=False)
rows=[];total=0
for ob in [o for o in bpy.context.scene.objects if o.type=='MESH']:
    mesh=ob.data;mesh.calc_loop_triangles();total+=len(mesh.loop_triangles)
    parents=list(range(len(mesh.vertices)))
    def find(a):
        while parents[a]!=a:parents[a]=parents[parents[a]];a=parents[a]
        return a
    for edge in mesh.edges:
        a,b=map(find,edge.vertices)
        if a!=b:parents[b]=a
    groups={}
    for vertex in mesh.vertices:
        key=find(vertex.index);p=ob.matrix_world@vertex.co
        r=groups.setdefault(key,dict(vertices=0,triangles=0,min=[float('inf')]*3,max=[-float('inf')]*3))
        r['vertices']+=1
        for axis in range(3):r['min'][axis]=min(r['min'][axis],p[axis]);r['max'][axis]=max(r['max'][axis],p[axis])
    for triangle in mesh.loop_triangles:groups[find(triangle.vertices[0])]['triangles']+=1
    for g in groups.values():g['center']=[(a+b)*.5 for a,b in zip(g['min'],g['max'])];g['size']=[b-a for a,b in zip(g['min'],g['max'])]
    rows.append(dict(object=ob.name,vertices=len(mesh.vertices),triangles=len(mesh.loop_triangles),materials=[m.name for m in mesh.materials],uv=len(mesh.uv_layers),components=sorted(groups.values(),key=lambda g:-g['triangles'])))
result=dict(code=code,triangles=total,objects=rows,images=[dict(name=i.name,width=i.size[0],height=i.size[1],packed=bool(i.packed_file),path=i.filepath) for i in bpy.data.images],sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest())
(out/f'{code}-Inspection.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
print('[COLLECTION] '+json.dumps(dict(code=code,triangles=total,components=[dict(triangles=g['triangles'],center=g['center'],size=g['size']) for row in rows for g in row['components'][:18]],images=result['images'])))
