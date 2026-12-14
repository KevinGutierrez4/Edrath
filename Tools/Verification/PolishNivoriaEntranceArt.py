from pathlib import Path
import shutil
r=Path('C:/Users/Kevin/EDRARH');runtime=r/'Assets/Game/Scripts/Phase10/Runtime';p=runtime/'NivoriaLandscape.EntranceArt.cs';s=p.read_text(encoding='utf-8');assert 'entranceStoneTex' not in s
s=s.replace('Material entranceBrass,entranceGlow;','Material entranceBrass,entranceGlow,entranceStoneTex,entranceWoodTex,entranceMetalTex,entranceClothTex;')
s=s.replace('            entranceBrass=Mat(','''            var shader=Resources.Load<Shader>("Nivoria/Entrances/EntranceSurface");var atlas=Resources.Load<Texture2D>("Nivoria/Entrances/SurfaceAtlas");if(shader==null||atlas==null)throw new InvalidOperationException("Own entrance atlas/shader missing");
            entranceStoneTex=ETexture(shader,atlas,0,new Color(.83f,.86f,.9f),.24f);entranceWoodTex=ETexture(shader,atlas,1,Color.white,.33f);entranceMetalTex=ETexture(shader,atlas,2,new Color(.8f,.77f,.68f),.45f);entranceClothTex=ETexture(shader,atlas,3,Color.white,.4f);
            entranceBrass=Mat(''',1)
s=s.replace('root.transform.localRotation=Quaternion.Euler(0,yaw,0);','root.transform.localRotation=Quaternion.Euler(0,yaw,0);EApplyTexture(root.transform);',1)
insert='''        Material ETexture(Shader shader,Texture2D atlas,int cell,Color tint,float scale)
        {
            var material=new Material(shader){name="OwnEntranceAtlasCell_"+cell};material.SetTexture("_Atlas",atlas);material.SetColor("_BaseColor",tint);material.SetFloat("_Cell",cell);material.SetFloat("_Scale",scale);material.SetFloat("_Cull",0);materials.Add(material);return material;
        }
        void EApplyTexture(Transform root)
        {
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){var material=renderer.sharedMaterial;if(material==null)continue;if(material==Wood||material.name.StartsWith("Nivoria_WreckTimber",StringComparison.Ordinal))renderer.sharedMaterial=entranceWoodTex;else if(material==Rock||material==Masonry)renderer.sharedMaterial=entranceStoneTex;else if(material==Metal||material==entranceBrass)renderer.sharedMaterial=entranceMetalTex;else if(material==Cloth)renderer.sharedMaterial=entranceClothTex;}
        }
        void EGlacierWall(Vector3 p,Vector3 size,int seed)
        {
            const int levels=8,sides=24;var v=new List<Vector3>();var t=new List<int>();for(int row=0;row<=levels;row++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,u=row/(float)levels,c=Mathf.Cos(a),z=Mathf.Sin(a),taper=1-u*.18f;v.Add(new Vector3(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.45f)*size.x*.5f*taper+Mathf.Sin(row+i+seed)*.16f,(u-.5f)*size.y,Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),.45f)*size.z*.5f*taper));if(row<levels){int n=row*sides+i,k=row*sides+(i+1)%sides;t.AddRange(new[]{n,n+sides,k,k,n+sides,k+sides});}}
            for(int end=0;end<2;end++){int center=v.Count;v.Add(Vector3.up*(end==0?-.5f:.5f)*size.y);for(int i=0;i<sides;i++){int a=end*levels*sides+i,b=end*levels*sides+(i+1)%sides;t.AddRange(end==0?new[]{center,a,b}:new[]{center,b,a});}}
            Geometry("FacetedGlacierWall",p,v.ToArray(),t.ToArray(),Ice,false);
        }
        void EFuneraryWing(Vector3 p)
        {
            var v=new[]{new Vector3(-3,0,-4),new Vector3(3,0,-4),new Vector3(-3,0,4),new Vector3(3,0,4),new Vector3(-2.4f,8,-3.5f),new Vector3(2.4f,8,-3.5f),new Vector3(-2.4f,8,3.5f),new Vector3(2.4f,8,3.5f)};
            Geometry("TaperedFuneraryMonolith",p,v,new[]{0,4,1,1,4,5,2,3,6,3,7,6,0,2,4,2,6,4,1,5,3,3,5,7,4,6,5,5,6,7,0,1,2,1,3,2},Masonry,true);
        }
'''
s=s.replace('        void ECrag(',insert+'        void ECrag(',1)
s=s.replace('ECrag("NaufragosGlacierShoulder",p+new Vector3(side*7,6,5),new Vector3(8,15,17),Ice,side+24);','EGlacierWall(p+new Vector3(side*7,6,5),new Vector3(8,15,17),side+24);')
s=s.replace('p+new Vector3(0,12,7),new Vector3(15,8,18)','p+new Vector3(0,12,12),new Vector3(15,6,10)')
s=s.replace('z=-7+u*20','z=-11+u*20').replace('6.2f+h,z','9.2f+h,z').replace('side*w,6,z','side*w,9,z').replace('side*(w-.6f),9.6f,z','side*(w-.6f),12.6f,z').replace('side*(w-.6f),9.7f,z','side*(w-.6f),12.7f,z')
s=s.replace('p+new Vector3(-2,8,5),p+new Vector3(-4,17,9)','p+new Vector3(-2,10,0),p+new Vector3(-4,19,4)').replace('p+new Vector3(-7,13,7),p+new Vector3(3,15,8)','p+new Vector3(-7,15,1),p+new Vector3(3,16,2)')
s=s.replace('            foreach(int side in new[]{-1,1}){Strut("FrozenShipRigging"','''            Strut("FrozenShipBowsprit",p+new Vector3(0,11,-10),p+new Vector3(0,13,-17),.25f,Wood);
            var sail=new Material(Cloth);sail.SetFloat("_Cull",0);materials.Add(sail);var sailObject=Geometry("TornFrozenShipSail",p,new[]{new Vector3(-6,15,0),new Vector3(2,16,1),new Vector3(1,10.5f,.5f),new Vector3(-1,12,0),new Vector3(-3,10,0),new Vector3(-5,11,0)},new[]{0,1,3,1,2,3,0,3,5,3,4,5},sail,false);sailObject.GetComponent<MeshRenderer>().sharedMaterial=entranceClothTex;
            foreach(int side in new[]{-1,1}){Strut("FrozenShipRigging"''',1)
s=s.replace('            foreach(int side in new[]{-1,1})Box("ObservatoryWallCollision",p+new Vector3(side*5.5f,5,0),new Vector3(3,10,12),Masonry);','''            for(int i=0;i<sectors;i++){float a=i*Mathf.PI*2/sectors,front=Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,270));float bottom=front<22?5:0,height=12.8f-bottom;var wall=Box("ObservatoryWallCollision",p+new Vector3(Mathf.Cos(a)*7,bottom+height*.5f,Mathf.Sin(a)*7),new Vector3(1.25f,height,.65f),Masonry);wall.transform.localRotation=Quaternion.Euler(0,90-a*Mathf.Rad2Deg,0);wall.GetComponent<MeshRenderer>().enabled=false;var cornice=Bevel("ObservatoryCopperCornice",p+new Vector3(Mathf.Cos(a)*7.1f,12.5f,Mathf.Sin(a)*7.1f),new Vector3(1.2f,.45f,.6f),entranceBrass,false);cornice.transform.localRotation=wall.transform.localRotation;}
            foreach(int side in new[]{-1,1})Bevel("ObservatoryDoorFrame",p+new Vector3(side*3,0,-6.8f),new Vector3(.6f,4.6f,.65f),Masonry,false);''')
s=s.replace('Bevel("CryptMonolithicWing",p+new Vector3(side*6,0,4),new Vector3(6,8,8),Masonry,true);','EFuneraryWing(p+new Vector3(side*6,0,4));')
s=s.replace('            Box("CryptRecessedShadow",','''            var coldLight=new GameObject("FunerarySealRecessLight");coldLight.transform.SetParent(transform,false);coldLight.transform.localPosition=p+new Vector3(0,3,2);var cold=coldLight.AddComponent<Light>();cold.type=LightType.Point;cold.color=new Color(.3f,.6f,1);cold.intensity=6;cold.range=7;cold.shadows=LightShadows.None;
            Box("CryptRecessedShadow",''',1)
p.write_text(s,encoding='utf-8')
p=runtime/'NivoriaPermafrostAscent.cs';s=p.read_text(encoding='utf-8').replace('        public void PermafrostMountain(Vector3 offset)\n        {','        public void PermafrostMountain(Vector3 offset)\n        {\n            int firstPiece=transform.childCount;');s=s.replace('fire.AddComponent<NivoriaSettlementFire>();','fire.AddComponent<NivoriaSettlementFire>();\n            for(int i=firstPiece;i<transform.childCount;i++)EApplyTexture(transform.GetChild(i));');p.write_text(s,encoding='utf-8')
folder=r/'Assets/Game/Resources/Nivoria/Entrances';folder.mkdir(parents=True,exist_ok=True)
for name in ['SurfaceAtlas.png','EntranceSurface.shader']:shutil.copy2(r/'Docs/Phase10/EntrancesImplementation_20261207/Stage'/name,folder/name)
print('Integrated one shared generated atlas and authored refinements; no vendor surface modified')
