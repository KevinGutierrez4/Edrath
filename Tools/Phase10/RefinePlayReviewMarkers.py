from pathlib import Path
import shutil,json,hashlib,sys,copy,datetime
R=Path.cwd();rel='Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.Wayfinding.cs';p=R/rel;B=R/'.phase-backups/NivoriaPlayReview_20261208_01/BeforeMarker02';B.mkdir(exist_ok=False);shutil.copy2(p,B/p.name);(B/'Manifest.json').write_text(json.dumps(dict(files=[dict(path=p.name,sha256=hashlib.sha256(p.read_bytes()).hexdigest())]),indent=2),encoding='utf8')
s=p.read_text(encoding='utf8');s=s.replace('new Color(.37f,.57f,.63f)','new Color(.24f,.36f,.38f)')
a=s.index('                    var v=new[]{');z=s.index('                    var sign=',a)
s=s[:a]+'''                    var vertices=new List<Vector3>();var triangles=new List<int>();
                    // Two narrow metal chevrons: a floor inlay, not a large filled UI arrow.
                    for(int mark=0;mark<2;mark++)foreach(int hand in new[]{-1,1}){
                        var centre=p+direction*(mark*.3f-.15f)+Vector3.up*.055f;
                        var from=centre-direction*.2f+side*(hand*.26f);var to=centre+direction*.2f;
                        var half=Vector3.Cross(Vector3.up,(to-from).normalized)*.028f;int start=vertices.Count;
                        vertices.AddRange(new[]{from-half,from+half,to-half,to+half});
                        triangles.AddRange(new[]{start,start+2,start+1,start+1,start+2,start+3});
                    }
                    Geometry("NivoriaJunctionDirection_"+id,Vector3.zero,vertices.ToArray(),triangles.ToArray(),material,false);
''' +s[z:];p.write_text(s,encoding='utf8')
sys.path.insert(0,'C:/Users/Kevin/.agents/skills/art-asset-registry/scripts');import registry_ledger as l
lp=R/'ArtDirection/assets.jsonl';v=copy.deepcopy(l.last_by_id(l.load(lp))['nivoria/play-review-guidance-20261208']);rev=v['rev'];v.update(ts=datetime.datetime.now(datetime.timezone.utc).isoformat(),note='Oversized filled floor arrows refined to small metal chevron inlays after actual normal-camera review; repeat verification pending')
for f in v['files']:f.update(sha256=hashlib.sha256((R/f['path']).read_bytes()).hexdigest(),bytes=(R/f['path']).stat().st_size)
assert not l.validate(v),l.validate(v);l.append(lp,v,assign_rev=True,expect_rev=rev);print('Small metal inlays applied with backup')
