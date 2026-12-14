from pathlib import Path
import json,hashlib,shutil,sys,copy,datetime
R=Path.cwd();B=R/'.phase-backups/NivoriaGlacialDressing_20261208_01/BeforeMaterial02'
B.mkdir(exist_ok=False)
paths=['Assets/Game/Resources/Nivoria/DungeonExpansion/GlacialArchitecture.shader','Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.GlacialDressing.cs']
rows=[]
for rel in paths:
    p=R/rel;q=B/rel;q.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(p,q);rows.append(dict(path=rel,sha256=hashlib.sha256(q.read_bytes()).hexdigest()))
(B/'Manifest.json').write_text(json.dumps(dict(files=rows),indent=2))
p=R/paths[0];s=p.read_text();s=s.replace('float veins=Fracture(plane*_VeinScale+Noise(p*.4)*.3);','float2 warped=plane*_VeinScale*.42+float2(Noise(p*.37+11),Noise(p*.37+37))*.9;\n                float veins=Fracture(warped)*smoothstep(.48,.72,Noise(p*.53+float3(13,7,29)));')
s=s.replace('sin(plane.x*7)*sin(plane.y*6)','Noise(p*2.7)*2-1').replace('rime*.7+veins*.36','rime*.7+veins*.18');p.write_text(s)
p=R/paths[1];s=p.read_text().replace('role == 3 ? .58f : role == 0 ? .62f : .84f','role == 3 ? .42f : role == 0 ? (id == 0 ? .28f : id == 1 ? .32f : .5f) : .84f');p.write_text(s)
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as l
lp=R/'ArtDirection/assets.jsonl';v=copy.deepcopy(l.last_by_id(l.load(lp))['nivoria/glacial-dungeon-materials-20261208']);rev=v['rev'];v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),note='Material-only visual correction: irregular partial fractures and more exposed icy timber/slate; awaiting repeated verification')
for f in v['files']:f.update(sha256=hashlib.sha256((R/f['path']).read_bytes()).hexdigest(),bytes=(R/f['path']).stat().st_size)
assert not l.validate(v),l.validate(v);l.append(lp,v,assign_rev=True,expect_rev=rev)
print(json.dumps(dict(materialRevision=2,backup=str(B))))
