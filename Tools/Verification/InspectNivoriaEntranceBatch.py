"""Read-only inspection of the single authorized Tripo batch. No remesh or paid operation."""
import bpy,json,hashlib
from pathlib import Path
from mathutils import Vector
ROOT=Path('C:/Users/Kevin/EDRARH')
DOC=ROOT/'Docs/Phase10/EntrancesImplementation_20261207'
SOURCE=ROOT/'ArtDirection/raw/3d/NivoriaEntrances_20261207/Entrances.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(SOURCE),use_anim=False)
rows=[]
for ob in [o for o in bpy.context.scene.objects if o.type=='MESH']:
    m=ob.data;m.calc_loop_triangles();vertices=[ob.matrix_world@v.co for v in m.vertices]
    parents=list(range(len(vertices)))
    def find(a):
        while parents[a]!=a:parents[a]=parents[parents[a]];a=parents[a]
        return a
    def union(a,b):
        a,b=find(a),find(b)
        if a!=b:parents[b]=a
    for e in m.edges:union(e.vertices[0],e.vertices[1])
    groups={}
    for i in range(len(vertices)):groups.setdefault(find(i),[]).append(i)
    parts=[]
    for ids in groups.values():
        lo=[min(vertices[i][k] for i in ids) for k in range(3)]
        hi=[max(vertices[i][k] for i in ids) for k in range(3)]
        parts.append({'vertices':len(ids),'min':lo,'max':hi,'center':[(a+b)/2 for a,b in zip(lo,hi)]})
    rows.append({'name':ob.name,'vertices':len(m.vertices),'triangles':len(m.loop_triangles),'uvLayers':len(m.uv_layers),'materials':[x.name for x in m.materials],'min':[min(v[k] for v in vertices) for k in range(3)],'max':[max(v[k] for v in vertices) for k in range(3)],'components':sorted(parts,key=lambda x:-x['vertices'])})
materials=[]
for mat in bpy.data.materials:
    materials.append({'name':mat.name,'nodes':[{'name':n.name,'type':n.type,'image':n.image.name if n.type=='TEX_IMAGE' and n.image else None} for n in mat.node_tree.nodes] if mat.use_nodes else []})
report={'source':str(SOURCE.relative_to(ROOT)),'sha256':hashlib.sha256(SOURCE.read_bytes()).hexdigest(),'meshes':rows,'materials':materials,'images':[{'name':i.name,'size':list(i.size),'channels':i.channels} for i in bpy.data.images if i.size[0]>0]}
(DOC/'Tripo/Inspection-01.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print(json.dumps({'meshes':[{k:v for k,v in r.items() if k!='components'} for r in rows],'largestComponents':[r['components'][:12] for r in rows],'images':report['images']}))
