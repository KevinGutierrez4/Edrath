from pathlib import Path
import shutil
root=Path('C:/Users/Kevin/EDRARH')
shutil.copyfile(root/'Tools/Phase10/NivoriaLandscape.DungeonPortals.cs.txt',root/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.DungeonPortals.cs')
p=root/'Assets/Game/Scripts/Phase10/Runtime/NivoriaLandscape.DungeonExpeditions.cs';s=p.read_text(encoding='utf8')
old='foreach(int end in new[]{-1,1}){foreach(int side in new[]{-1,1})Box("ExpeditionPortalCheek",p+new Vector3(side*(width*.25f+2),3,end*13),new Vector3(width*.5f-4,6,1),wall);Box("ExpeditionPortalCrown",p+new Vector3(0,10,end*13),new Vector3(width,8,1),wall);}'
assert old in s
s=s.replace(old,'foreach(int end in new[]{-1,1})DungeonPortal(p+Vector3.forward*(end*13),width,wall);')
s=s.replace('DungeonStationArt(p,id,room,view);DungeonRitual(p,id,room,view);','if(id==0)GalleryDeck(p,width-1,24);DungeonStationArt(p,id,room,view);DungeonRitual(p,id,room,view);')
# Vary the three-dimensional particle shapes by physical material: droplets, star crystals, glacial shards, memory motes.
old='float Noise(int n)=>'
insert='''if(id==0||id==3){var sphere=new List<Vector3>();var triangles=new List<int>();const int rings=4,sides=8;for(int r=0;r<=rings;r++)for(int j=0;j<=sides;j++){float lat=r*Mathf.PI/rings,a=j*Mathf.PI*2/sides;sphere.Add(new Vector3(Mathf.Sin(lat)*Mathf.Cos(a),Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a)));if(r<rings&&j<sides){int n=r*(sides+1)+j;triangles.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});}}shape=sphere.ToArray();faces=triangles.ToArray();}
            float Noise(int n)=>'''
s=s.replace(old,insert).replace('new Vector3(.05f,.14f,.05f)','id==0?new Vector3(.03f,.1f,.03f):id==3?new Vector3(.035f,.04f,.035f):new Vector3(.04f,.1f,.04f)')
p.write_text(s,encoding='utf8')
print('Curved portal spandrels and material-specific 3D particles integrated.')
