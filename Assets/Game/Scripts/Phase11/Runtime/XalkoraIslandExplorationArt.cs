using System.Collections.Generic;
using Edrath.Inventory;
using Edrath.Phase6;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        public readonly List<InventoryWorldSource> ExplorationResources=new List<InventoryWorldSource>();
        Vector3 Ground(int island,Vector3 p){p.y=XalkoraArchipelagoLayout.Height(island,p);return p;}
        void RootStrand(string label,Vector3[] path,float radius,Material material)
        {
            const int sides=10;var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            for(int i=0;i<path.Length;i++){var forward=(path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(0,i-1)]).normalized;var right=Vector3.Cross(forward,Vector3.up).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;var up=Vector3.Cross(right,forward).normalized;
                for(int a=0;a<=sides;a++){float t=a*Mathf.PI*2/sides;float taper=Mathf.Lerp(1,.32f,i/(float)(path.Length-1));v.Add(path[i]+(right*Mathf.Cos(t)+up*Mathf.Sin(t))*radius*taper);uv.Add(new Vector2(a/(float)sides,i*.8f));if(i<path.Length-1&&a<sides){int n=i*(sides+1)+a,m=n+sides+1;tris.AddRange(new[]{n,m,n+1,n+1,m,m+1});}}}
            MeshObject(label,v.ToArray(),tris.ToArray(),uv.ToArray(),null,material);
        }
        // Each threshold has its own outline instead of reusing the same semicircular portal.
        void NaturalMouth(Vector3 p,int kind)
        {
            const int rings=18,sides=32;var v=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();float width=kind==0?9:kind==1?6.5f:12,height=kind==0?12:kind==1?15:6;
            for(int z=0;z<=rings;z++)for(int a=0;a<=sides;a++){float theta=a*Mathf.PI/sides;float noise=Mathf.PerlinNoise(a*.23f+kind*7,z*.18f)*1.1f;float sine=Mathf.Max(0,Mathf.Sin(theta));float profile=kind==1?Mathf.Pow(sine,.6f):sine;var point=p+new Vector3(Mathf.Cos(theta)*(width+noise),profile*(height+noise),z*.9f);v.Add(point);uv.Add(new Vector2(a/(float)sides*5,z*.3f));if(z<rings&&a<sides){int n=z*(sides+1)+a,m=n+sides+1;triangles.AddRange(new[]{n,m,n+1,n+1,m,m+1});}}
            MeshObject(kind==0?"HollowAncientRootTunnel":kind==1?"FracturedResinCleft":"LowScallopedFungalCavern",v.ToArray(),triangles.ToArray(),uv.ToArray(),null,kind==0?bark:roof);
            // The regional interaction loads the covered interior. Its exterior recess must
            // read as a dark opening rather than exposing the heightfield behind the mouth.
            var shadow=new Material(roof){name="DeepCaveRecess"};shadow.SetColor("_BaseColor",new Color(.003f,.006f,.004f));shadow.SetColor("_Accent",new Color(.007f,.012f,.009f));materials.Add(shadow);var back=new List<Vector3>{p+new Vector3(0,height*.3f,3)};var backUv=new List<Vector2>{Vector2.one*.5f};var fan=new List<int>();for(int i=0;i<=sides;i++){float a=Mathf.PI-i*Mathf.PI/sides,sine=Mathf.Max(0,Mathf.Sin(a));back.Add(p+new Vector3(Mathf.Cos(a)*width,(kind==1?Mathf.Pow(sine,.6f):sine)*height,3));backUv.Add(new Vector2(i/(float)sides,1));if(i<sides)fan.AddRange(new[]{0,i+1,i+2});}fan.AddRange(new[]{0,sides+1,1});MeshObject("DeepShadowBehindCaveThreshold",back.ToArray(),fan.ToArray(),backUv.ToArray(),null,shadow);
        }
        void KeepCanyonOpen(GameObject piece,Vector3 center,int side,int island)
        {
            var renderers=piece.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);float middle=transform.TransformPoint(center).x;float shift=side<0?Mathf.Min(0,middle-10-bounds.max.x):Mathf.Max(0,middle+10-bounds.min.x);var old=piece.transform.localPosition;piece.transform.position+=Vector3.right*shift;var moved=piece.transform.localPosition;piece.transform.position+=Vector3.up*(XalkoraArchipelagoLayout.Height(island,moved)-XalkoraArchipelagoLayout.Height(island,old));
        }
        void CanyonBedrock(Vector3 p,int island)
        {
            for(int side=-1;side<=1;side+=2)for(int step=0;step<20;step++){
                var a=p+new Vector3(side*12,0,-35+step*5);var b=a+Vector3.forward*5;var outerA=a+Vector3.right*side*12;var outerB=b+Vector3.right*side*12;if(XalkoraArchipelagoLayout.PathDistance(island,outerA)<8||XalkoraArchipelagoLayout.PathDistance(island,outerB)<8)continue;
                a=Ground(island,a)-Vector3.up*.3f;b=Ground(island,b)-Vector3.up*.3f;outerA=Ground(island,outerA)-Vector3.up*.3f;outerB=Ground(island,outerB)-Vector3.up*.3f;float ha=Mathf.Max(a.y+5,p.y+10+Mathf.PerlinNoise(step*.23f,side+4)*16),hb=Mathf.Max(b.y+5,p.y+10+Mathf.PerlinNoise((step+1)*.23f,side+4)*16);var topA=new Vector3(a.x,ha,a.z);var topB=new Vector3(b.x,hb,b.z);var topOuterA=new Vector3(outerA.x,ha+3,outerA.z);var topOuterB=new Vector3(outerB.x,hb+3,outerB.z);var vertices=new[]{a,b,topA,topB,outerA,outerB,topOuterA,topOuterB};var uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one,Vector2.zero,Vector2.right,Vector2.up,Vector2.one};MeshObject("GroundedFracturedCliffFoundation",vertices,new[]{0,2,1,1,2,3,2,6,3,3,6,7,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5},uv,null,roof);
            }
        }
        void DistinctExterior(int dungeon)
        {
            int island=dungeon+1;var p=XalkoraArchipelagoLayout.Mouth(dungeon);
            if(dungeon==3){TempleFront(p);CeremonialPrecinct(p);return;}
            NaturalMouth(p,dungeon);
            if(dungeon==0){
                for(int side=-1;side<=1;side+=2)for(int j=0;j<9;j++){var foot=Ground(island,p+new Vector3(side*(11+j%3*7),0,-32+j*8));float h=21+j%4*5;LivingTrunk(foot,h,j+side*9);Canopy(foot+Vector3.up*h*.83f,260,4.2f,7,leaf);Vine(foot+new Vector3(-side*3,h*.7f,0),h*.6f,j);var path=new Vector3[12];for(int k=0;k<path.Length;k++){float t=k/(float)(path.Length-1);path[k]=Ground(island,foot+new Vector3(-side*(3+t*8),0,-t*17))+Vector3.up*(.1f+Mathf.Sin(t*Mathf.PI)*1.7f);}RootStrand("BuriedButtressRoot",path,1.2f,bark);}
                for(int root=0;root<7;root++){var path=new Vector3[22];for(int k=0;k<path.Length;k++){float t=k/(float)(path.Length-1),a=t*Mathf.PI;path[k]=p+new Vector3(Mathf.Cos(a)*(10+root*.35f),Mathf.Sin(a)*(11+root*.7f),root*2+Mathf.Sin(t*5)*.7f);}RootStrand("InterlockingRootEntrance",path,1.1f,bark);}
                MistVeil(p+new Vector3(0,.4f,-18),22,12);LightAt(p+new Vector3(0,6,-10),new Color(.65f,.78f,.27f),2,25);
            }
            else if(dungeon==1){
                CanyonBedrock(p,island);
                for(int side=-1;side<=1;side+=2)for(int rock=0;rock<13;rock++){var at=Ground(island,p+new Vector3(side*(11+rock%3*6),0,-44+rock*6));var boulder=Fit("RockCluster",at,18+rock%4*7,side*24+rock*31);boulder.transform.localScale=new Vector3(boulder.transform.localScale.x*.45f,boulder.transform.localScale.y,boulder.transform.localScale.z*.8f);KeepCanyonOpen(boulder,p,side,island);if(rock%2==0)for(int c=0;c<4;c++)Crystal(at+new Vector3(-side*(2+c*.8f),c*.5f,0),2+c*.9f,rock+c);}
                for(int j=0;j<6;j++){var at=p+new Vector3(j%2==0?-6:6,9-j*.7f,j*2);RootStrand("AmberResinFlow",new[]{at,at+new Vector3(.3f,-3,1),at+new Vector3(.8f,-6,2)},.65f,resin);}
                LightAt(p+new Vector3(0,6,5),new Color(.36f,.85f,.22f),3,22);
            }
            else{
                for(int patch=0;patch<24;patch++){float side=patch%2==0?-1:1;var at=Ground(island,p+new Vector3(side*(10+patch%4*5),0,-45+patch*3.5f));Mushroom(at,5+patch%5*2,patch%3==0?capBlue:cap);for(int cluster=0;cluster<6;cluster++)Mushroom(Ground(island,at+new Vector3(Range(-4,4),0,Range(-4,4))),Range(.4f,1.8f),cap);if(patch%5==0)Pool(at+Vector3.back*3,4+patch%3);}
                for(int veil=0;veil<5;veil++)MistVeil(p+new Vector3((veil%2==0?-1:1)*12,.6f,-36+veil*12),14,9);
                LightAt(p+new Vector3(0,3,2),new Color(.41f,.19f,.65f),3,22);
            }
        }
        void Pool(Vector3 p,float radius)
        {
            var v=new List<Vector3>{p+Vector3.up*.07f};var uv=new List<Vector2>{Vector2.one*.5f};var t=new List<int>();const int sides=32;for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides;float r=radius*(1+Mathf.Sin(a*3)*.16f);v.Add(p+new Vector3(Mathf.Sin(a)*r,.07f,Mathf.Cos(a)*r*.66f));uv.Add(new Vector2(Mathf.Sin(a),Mathf.Cos(a))*.5f+Vector2.one*.5f);if(i<sides)t.AddRange(new[]{0,i+2,i+1});}MeshObject("StillMarshWater",v.ToArray(),t.ToArray(),uv.ToArray(),null,water);
        }
        void CeremonialPrecinct(Vector3 p)
        {
            for(int side=-1;side<=1;side+=2)for(int bay=0;bay<7;bay++){var at=Ground(4,p+new Vector3(side*(19+bay%2*5),0,-56+bay*10));Fit(bay%3==0?"BrokenPillar":"Column",at,6+bay%3*2,side*8);Fit("StoneRubble",at+new Vector3(side*3,0,2),1.4f,bay*31);if(bay%2==0)RootStrand("TempleEncroachingRoot",new[]{at+new Vector3(side*3,7,2),at+Vector3.up*3,at+new Vector3(-side*3,.2f,-2)},.55f,bark);}
            foreach(int side in new[]{-1,1}){var at=Ground(4,p+new Vector3(side*35,0,-20));Fit("RitualRuins",at,5,side*90);Fit("AltarRuins",Ground(4,p+new Vector3(side*38,0,10)),4,side*50);}
            for(int j=0;j<20;j++){var at=Ground(4,p+new Vector3(0,0,-62+j*3));Block("CeremonialProcessionalPaving",at+Vector3.up*.04f,new Vector3(11,.08f,2.6f),MatchedTempleStone());}
        }
        void ExplorationDressing(int island)
        {
            foreach(var loop in XalkoraArchipelagoLayout.ExplorationLoops(island))for(int j=1;j<loop.Length-1;j++){
                var p=loop[j];Fit(j%2==0?"RitualRuins":"StumpCluster",Ground(island,p+Vector3.right*7),j%2==0?3.8f:1.6f,j*57+island*31);
                for(int n=0;n<5;n++){var at=Ground(island,p+new Vector3((n%2==0?-1:1)*8,0,n*3-6));if(island==2)Crystal(at,Range(1,4),n);else if(island==3)Mushroom(at,Range(1,4),n%2==0?cap:capBlue);else{Canopy(at,24,2,.25f,leaf);Fit("MossRock",at,Range(.4f,1.7f),n*33);}}
            }
            int index=0;foreach(var loop in XalkoraArchipelagoLayout.ExplorationLoops(island))for(int j=2;j<=4;j++){
                var p=Ground(island,(j==4?XalkoraArchipelagoLayout.SpurEnd(island,index/3):loop[j])+Vector3.right*1.5f);bool ore=(island+index)%3==0;var root=new GameObject("GatheringCache_"+island+"_"+index);root.transform.SetParent(transform,false);root.transform.localPosition=p;
                var source=root.AddComponent<InventoryWorldSource>();source.PersistentId="campaign:f11:exploration:"+island+":"+index++;source.Continent=3;source.Kind=ore?ResourceSourceKind.Mineral:ResourceSourceKind.Plant;source.Label=ore?"Veta entre raíces":"Hierbas del sotobosque";source.Grants=new[]{new ItemStack(ore?"material.ore":"material.plant",ore?3:4)};source.RegenerationSeconds=600;source.Experience=0;
                var art=Fit(ore?"MossRock":"StumpCluster",p,ore?1.1f:.7f,island*27+j*13);art.transform.SetParent(root.transform,true);if(!ore){int before=transform.childCount;Canopy(p+Vector3.up*.4f,45,1.3f,.9f,leafLight);for(int child=transform.childCount-1;child>=before;child--)transform.GetChild(child).SetParent(art.transform,true);}DressGatheringNode(art,p,island,ore);var view=root.AddComponent<InventoryPropView>();view.Gatherable=art;ExplorationResources.Add(source);
            }
        }
    }
    public sealed class XalkoraExplorationResources:MonoBehaviour
    {
        XalkoraFrontier owner;List<InventoryWorldSource> sources;
        public void Initialize(XalkoraFrontier frontier){owner=frontier;sources=GetComponent<XalkoraMapArt>().ExplorationResources;foreach(var source in sources)owner.World.Host.Sources.Add(source);}
        void OnDestroy(){if(owner!=null&&owner.World!=null&&sources!=null)foreach(var source in sources)owner.World.Host.Sources.Remove(source);}
    }
}
