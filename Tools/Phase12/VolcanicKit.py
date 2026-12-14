"""Build the shared mesh kit and its single illustrated inventory from identical triangles."""
from pathlib import Path
import json, math as m, random, struct, zlib
base=Path(__file__).resolve().parents[2]
out=base/'Assets/Game/Resources/Ignaroth'
docs=base/'Docs/Phase12/VolcanicMap'
docs.mkdir(parents=True,exist_ok=True)
kit=[]
def model(name):
    global mesh
    mesh=dict(name=name,v=[],faces=[[],[],[],[]]);kit.append(mesh)
def norm(a):
    length=sum(x*x for x in a)**.5
    return [x/length for x in a]
def cross(a,b):
    return [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]]
def rod(a,b,r,R,mat=0,n=8):
    axis=norm([y-x for x,y in zip(a,b)])
    u=norm(cross(axis,[1,0,0] if abs(axis[0])<.85 else [0,0,1]));v=cross(axis,u)
    start=len(mesh['v']); faces=mesh['faces'][mat]
    for pos,rad in [(a,r),(b,R)]:
        for j in range(n):
            t=2*m.pi*j/n
            mesh['v'].append(dict(zip('xyz',[round(pos[k]+rad*(u[k]*m.cos(t)+v[k]*m.sin(t)),4) for k in range(3)])))
    for j in range(n):
        k=(j+1)%n
        faces.extend(start+i for i in [j,k,j+n,k,k+n,j+n])
        if 0<j<n-1: faces.extend(start+i for i in [0,k,j,n,n+j,n+k])
model('Organos de basalto')
rng=random.Random(718)
for j in range(23):
    x,z=rng.uniform(-4,4),rng.uniform(-3,3);h=max(1,8-abs(x)-abs(z)+rng.uniform(-1,1));rod((x,-1,z),(x+.28,h,z),1.1,.88,0,6)
model('Polea de extraccion')
for x in [-2,2]:
    for z in [-2,2]:rod((x,0,z),(x*.65,6,0),.38,.26,1)
rod((-2,6,0),(2,6,0),.32,.32,1)
for j in range(16):
    t=j*m.pi/8;s=t+m.pi/8
    a=(0,5+1.5*m.cos(t),1.5*m.sin(t));b=(0,5+1.5*m.cos(s),1.5*m.sin(s))
    rod(a,b,.19,.19,1); 
    if j%2==0:rod((0,5,0),a,.12,.10,1)
model('Centinela petrificado')
for x in [-.55,.55]:rod((x,0,0),(x*.7,2.7,0),.53,.43)
rod((0,2,0),(0,4.5,0),.8,1.2);rod((0,4.6,0),(0,5.8,0),.65,.49)
rod((-1,3.7,-.3),(-1,3.7,-.65),1.5,1.1,2,6);rod((1.35,0,-.2),(1.35,6,-.2),.13,.06,1)
model('Horno de tiro')
for y,h,r,R,mat in [(0,1,2.6,2.6,0),(1,3,2.3,1.9,1),(3,3.35,2,2,3),(3.35,6,1.9,1.15,0),(6,6.5,1.4,1.4,1)]:rod((0,y,0),(0,h,0),r,R,mat)
model('Conductor del sello')
for y,h,r,R,mat in [(0,1,2,1.5,0),(1,4,1.1,.85,2),(4,4.35,1.2,1.2,1),(4.35,6,.8,.15,3)]:rod((0,y,0),(0,h,0),r,R,mat,5)
for x in [-1,1]:rod((x,1,0),(x*1.5,5.7,0),.48,.09,2,5)
model('Cristal de escoria')
for j in range(9):
    t=j*2.4;x,z=m.sin(t)*1.2,m.cos(t)*1.2;h=2+j%4
    rod((x,-.3,z),(1.5*x,h,1.5*z),.6,.46,2,5);rod((1.5*x,h,1.5*z),(1.7*x,h+.9,1.7*z),.46,.015,2,5)
palette=[(100,90,91),(174,119,82),(111,88,142),(255,126,38)]
svg=['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1080 560"><rect width="1080" height="560" fill="#19181a"/>']
for i,item in enumerate(kit):
    points=[tuple(v.values()) for v in item['v']]; draw=[]
    for mat,indices in enumerate(item.pop('faces')):
        item['m'+str(mat)]=indices
        for j in range(0,len(indices),3):
            tri=[points[k] for k in indices[j:j+3]]
            xy=[(180+i%3*360+21*(x+.55*z),218+i//3*280-21*(y+.24*z-.14*x)) for x,y,z in tri]
            tint=.75+.22*m.sin(j//6+mat)
            color='rgb('+','.join(str(int(c*tint)) for c in palette[mat])+')'
            draw.append((sum(x*.55-z+y*.3 for x,y,z in tri),'<polygon points="'+' '.join('%.1f,%.1f'%p for p in xy)+'" fill="'+color+'"/>'))
    svg.extend(v for k,v in sorted(draw));svg.append(f'<text x="{180+i%3*360}" y="{251+i//3*280}" text-anchor="middle" fill="#efe5d4" font-family="Georgia" font-size="18">{item["name"]}</text>')
(docs/'Modelos.svg').write_text(''.join(svg)+'</svg>',encoding='utf-8')
(out/'VolcanicKit.json').write_text(json.dumps(dict(models=kit),separators=(',',':')))
# Periodic mineral layers and fine scoria pores, single shared tile.
size=512;raw=bytearray()
for y in range(size):
    raw.append(0)
    for x in range(size):
        a,b=x*2*m.pi/size,y*2*m.pi/size
        strata=m.sin(8*b+2*m.sin(3*a)+.8*m.sin(7*a+4*b))
        g=int(142+36*strata+18*m.sin(19*a+11*b)+rng.uniform(-23,23)-(38 if rng.random()<.065 else 0))
        raw.extend([g,g,g])
def chunk(t,d):return struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
(out/'Scoria.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',size,size,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b''))
