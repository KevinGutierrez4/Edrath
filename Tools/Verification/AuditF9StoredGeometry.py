"""Read Unity's serialized, readable mesh bytes without importing or changing Assets."""
import json, re, struct
from pathlib import Path
from datetime import datetime, timezone

ROOT = Path(__file__).resolve().parents[2]
E = ROOT / 'Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01'

def mesh(path):
    s = path.read_text(encoding='utf-8')
    count = int(re.search(r'm_VertexCount: (\d+)', s)[1])
    raw = bytes.fromhex(re.search(r'_typelessdata: ([0-9a-fA-F]+)', s)[1])
    # All reviewed authored meshes are interleaved float positions/normals/UV0.
    channels = re.findall(r'- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)', s)
    active = [tuple(map(int,c)) for c in channels if int(c[3])]
    assert active[0] == (0,0,0,3), (path, active)
    assert all(c[0] == 0 and c[2] == 0 for c in active), (path, active)
    stride = max(c[1]+c[3]*4 for c in active)
    assert len(raw) == stride*count, (path, len(raw), stride, count)
    vertices = [struct.unpack_from('<fff',raw,i*stride) for i in range(count)]
    indices = bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-fA-F]+)',s)[1])
    fmt = 'I' if re.search(r'm_IndexFormat: (\d+)',s)[1] == '1' else 'H'
    indices = list(struct.unpack('<'+fmt*(len(indices)//struct.calcsize(fmt)),indices))
    return vertices, [indices[i:i+3] for i in range(0,len(indices),3)]

def cross(a,b,c): return (b[0]-a[0])*(c[2]-a[2])-(b[2]-a[2])*(c[0]-a[0])
def inside(p,a,b,c):
    x,y,z = cross(a,b,p),cross(b,c,p),cross(c,a,p)
    return min(x,y,z) >= -1e-5 or max(x,y,z) <= 1e-5
def height(p,a,b,c):
    denominator = cross(a,b,c)
    if abs(denominator) < 1e-9: return None
    wa,wb,wc = cross(p,b,c)/denominator,cross(a,p,c)/denominator,cross(a,b,p)/denominator
    return a[1]*wa+b[1]*wb+c[1]*wc

def main():
    bridges = []
    for path in sorted((ROOT/'Assets/Game/Data/Phase9Veldrath/BridgeLandings_v002').glob('*_Deck.asset')):
        v,t = mesh(path)
        bounds = [(min(p[k] for p in v),max(p[k] for p in v)) for k in (0,2)]
        bridges.append((path.stem,v,t,bounds))
    rows=[]
    for path in sorted((ROOT/'Assets/Game/Data/Phase9Veldrath/ExteriorRoads_v001').glob('Road_*.asset')):
        v,t=mesh(path); hits=[]
        for tri in t:
            p=tuple(sum(v[i][k] for i in tri)/3 for k in range(3))
            for name,bv,bt,bounds in bridges:
                if not (bounds[0][0]<=p[0]<=bounds[0][1] and bounds[1][0]<=p[2]<=bounds[1][1]): continue
                for it in bt:
                    a,b,c=[bv[i] for i in it]
                    if inside(p,a,b,c):
                        h=height(p,a,b,c)
                        hits.append({'bridge':name,'roadCentre':p,'deckY':h,'roadAboveDeck':p[1]-h})
                        break
        rows.append({'path':str(path.relative_to(ROOT)).replace('\\','/'),'triangles':len(t),'trianglesCentredWithinBridge':len(hits),'samples':hits})
    water=[]
    for path in sorted((ROOT/'Assets/Game/Data/Phase9Veldrath/UrbanRevision_v002').glob('JoinedRiver_*.asset')):
        v,t=mesh(path); signed=[-cross(*[v[i] for i in tri]) for tri in t]
        water.append({'path':str(path.relative_to(ROOT)).replace('\\','/'),'triangles':len(t),'upFacing':sum(x>0 for x in signed),'downFacing':sum(x<0 for x in signed)})
    report={'utc':datetime.now(timezone.utc).isoformat(),'scope':'Serialized source meshes only; no Unity runtime or visual verdict. Point tests use triangle centres, not a full overlap-area union.','roads':rows,'water':water}
    E.mkdir(parents=True,exist_ok=True)
    target=E/'StoredGeometryAudit.json'
    if target.exists(): raise FileExistsError(target)
    target.write_text(json.dumps(report,indent=2),encoding='utf-8')
    print(json.dumps({'roadTrianglesCentredWithinBridges':sum(r['trianglesCentredWithinBridge'] for r in rows),'water':water}))

if __name__=='__main__': main()
