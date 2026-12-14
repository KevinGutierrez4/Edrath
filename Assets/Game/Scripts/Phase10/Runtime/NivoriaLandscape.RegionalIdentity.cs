using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        readonly NivoriaDungeonPresentation[] mainIdentityViews=new NivoriaDungeonPresentation[3];
        public void TickRegionalIdentity(bool active,int dungeon,float delta)
        {
            for(int i=0;i<3;i++)if(mainIdentityViews[i]!=null)mainIdentityViews[i].Tick(active&&dungeon==i+1,0,false,delta);
        }
        void RegionalIdentity(Vector3 off,int kind)
        {
            var root=new GameObject("NivoriaMainIdentity_"+kind);root.transform.SetParent(transform,false);
            var view=root.AddComponent<NivoriaDungeonPresentation>();mainIdentityViews[kind-1]=view;int first=transform.childCount;
            var stone=DungeonSurfaceMaterial(Masonry,kind);var frost=DungeonSurfaceMaterial(Ice,kind);
            var bronze=Mat("RegionalPatinatedBronze",new Color(.37f,.28f,.14f));
            var glow=Mat("RegionalIdentityGlow",kind==1?new Color(.4f,.75f,1):kind==2?new Color(.18f,.65f,.85f):new Color(.58f,.32f,.8f));
            glow.EnableKeyword("_EMISSION");glow.SetColor("_EmissionColor",glow.color*(kind==2?1.3f:2));
            if(kind==1)ObservatoryIdentity(off,stone,bronze,glow,view);
            else if(kind==2)PermafrostIdentity(off,frost,stone,glow,view);
            else CryptIdentity(off,stone,bronze,glow,view);
            // Monumental focal pieces; uniform scaling and grounded pivots preserve the original silhouettes.
            DungeonBatchProp(kind==1?4:kind==2?11:14,off+new Vector3(7.5f,0,83),kind==2?10:12);
            transform.GetChild(transform.childCount-1).name="RegionalStudioFeature_"+kind;
            foreach(float z in new[]{12f,40f,76f})foreach(int side in new[]{-1,1}){
                var fixture=new GameObject("RegionalIdentityAlcoveLight");fixture.transform.SetParent(transform,false);fixture.transform.localPosition=off+new Vector3(side*8,4,z);
                var light=fixture.AddComponent<Light>();light.type=LightType.Point;light.range=17;light.intensity=3.5f;light.shadows=LightShadows.None;
                light.color=kind==1?new Color(1,.77f,.5f):kind==2?new Color(.48f,.79f,1):new Color(.76f,.66f,.91f);
            }
            // Dressing shares the existing floor/collision owner; never inserts invisible obstacles.
            for(int i=transform.childCount-1;i>=first;i--){var child=transform.GetChild(i);foreach(var collider in child.GetComponentsInChildren<Collider>()){collider.enabled=false;Destroy(collider);}child.SetParent(root.transform,true);}
        }
        void IdentityArc(string name,Vector3 p,float radius,float rise,float depth,Material mat)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();const int segments=32;
            for(int i=0;i<=segments;i++){
                float a=i*Mathf.PI/segments;
                for(int z=0;z<2;z++)for(int band=0;band<2;band++)vertices.Add(p+new Vector3(Mathf.Cos(a)*(radius+band*.55f),rise+Mathf.Sin(a)*(radius*.65f+band*.55f),(z==0?-.5f:.5f)*depth));
                if(i<segments){int n=i*4;triangles.AddRange(new[]{n,n+4,n+1,n+1,n+4,n+5,n+2,n+3,n+6,n+3,n+7,n+6,n,n+2,n+4,n+2,n+6,n+4,n+1,n+5,n+3,n+3,n+5,n+7});}
            }
            Geometry(name,Vector3.zero,vertices.ToArray(),triangles.ToArray(),mat,false);
            foreach(int side in new[]{-1,1})Bevel(name+"Pier",p+new Vector3(side*(radius+.25f),0,0),new Vector3(1.2f,rise,depth*1.4f),mat,false);
        }
        void IdentityHalo(string name,Vector3 p,float radius,Material mat,NivoriaDungeonPresentation view,bool horizontal=true)
        {
            var ring=Ring(name,p,radius,mat,48);if(horizontal)ring.transform.localRotation=Quaternion.Euler(0,0,90);
            ring.AddComponent<NivoriaDynamicGeometry>();view.Instrument(ring.transform);
        }
        void ObservatoryIdentity(Vector3 off,Material stone,Material bronze,Material glow,NivoriaDungeonPresentation view)
        {
            foreach(float z in new[]{12f,39f,75f}){
                var centre=off+Vector3.forward*z;IdentityArc("AstralGothicArch",centre,12.8f,7,.9f,stone);
                foreach(int side in new[]{-1,1}){
                    var p=centre+new Vector3(side*11.8f,0,0);Bevel("AstralFlutedBase",p,new Vector3(2.3f,.5f,3),stone,false);
                    for(int flute=0;flute<4;flute++)Strut("AstralColumnFlute",p+new Vector3(-.6f+flute*.4f,.5f,0),p+new Vector3(-.6f+flute*.4f,7.2f,0),.14f,bronze);
                    Instrument(p+new Vector3(-side*1.2f,0,3));
                    for(int n=0;n<3;n++){var desk=p+new Vector3(-side*.8f,0,5+n*2);Bevel("AstronomerWritingDesk",desk,new Vector3(1.4f,.85f,1.2f),Wood,false);Box("ChartParchment",desk+Vector3.up*.87f,new Vector3(.95f,.025f,.8f),Snow,false);Ring("BronzeChartCompass",desk+new Vector3(0,1.05f,0),.32f,bronze);}
                }
                IdentityHalo("SuspendedArmillary",centre+Vector3.up*10.5f,3.4f,bronze,view);
                IdentityHalo("AstralInnerMeridian",centre+Vector3.up*10.5f,2.8f,glow,view,false);
                Vector3 previous=centre+new Vector3(-7,8,-2);
                for(int star=0;star<9;star++){
                    var point=centre+new Vector3(-7+star*1.75f,8+Mathf.Sin(star*1.7f)*1.25f,Mathf.Cos(star*.8f)*2);
                    Boulder("ConstellationStar",point,Vector3.one*(star%3==0?.22f:.13f),glow,star+31);if(star>0)Strut("ConstellationFilament",previous,point,.035f,glow);previous=point;
                }
                DungeonParticles(centre+Vector3.up*8,new Vector3(11,3,10),1,Mathf.RoundToInt(z),view);
            }
            foreach(int side in new[]{-1,1})for(int shelf=0;shelf<5;shelf++){
                var p=off+new Vector3(side*13,.4f,48+shelf*2);Bevel("StarCatalogueCabinet",p,new Vector3(1.2f,3.6f,1.7f),Wood,false);
                for(int row=0;row<5;row++){Box("CatalogueBronzeShelf",p+new Vector3(0,.5f+row*.6f,0),new Vector3(1.3f,.08f,1.8f),bronze,false);for(int book=0;book<4;book++)Box("FrozenStarLedger",p+new Vector3(-.42f+book*.27f,.75f+row*.6f,0),new Vector3(.17f,.4f,1.15f),book%2==0?Cloth:Wood,false);}
            }
        }
        void PermafrostIdentity(Vector3 off,Material ice,Material stone,Material glow,NivoriaDungeonPresentation view)
        {
            for(int layer=0;layer<7;layer++)foreach(int side in new[]{-1,1}){
                float z=7+layer*12;var p=off+new Vector3(side*(13.8f+Mathf.Sin(layer)*.8f),-1,z);
                Boulder("StratifiedGlacierFace",p+Vector3.up*5,new Vector3(5.5f,12+layer%3,14),ice,layer+side*73);
                for(int band=0;band<4;band++)Strut("BuriedGlacierStratum",p+new Vector3(-2,1+band*2.3f,-5),p+new Vector3(2,1.5f+band*2.3f,5),.16f,band%2==0?Snow:glow);
                for(int n=0;n<3;n++)Crystal("HangingPressureIce",p+new Vector3(-side*(1+n*.45f),10,-3+n*3),1.5f+n*.3f,ice).transform.localRotation=Quaternion.Euler(180,layer*31,0);
                if(z>17&&z<60){Boulder("DeepAbyssTooth",p+new Vector3(-side*3,-5,0),new Vector3(3,9,4),stone,layer);Strut("LostDescentCable",p+new Vector3(-side*2,5,-3),p+new Vector3(-side*3,-8,3),.08f,Metal);}
            }
            foreach(float z in new[]{7f,72f,84f})foreach(int side in new[]{-1,1}){
                var p=off+new Vector3(side*10.7f,0,z);Bevel("AbandonedExpeditionSled",p,new Vector3(2.5f,.35f,3.4f),Wood,false);
                for(int n=0;n<3;n++)Bevel("FrozenSurveyCargo",p+new Vector3(-.7f+n*.7f,.35f,0),new Vector3(.65f,.75f,1.4f),n%2==0?Wood:Metal,false);
                Strut("SurveyFlagMast",p+Vector3.forward*2,p+new Vector3(.2f,3.5f,2),.1f,Metal);Box("TornExpeditionFlag",p+new Vector3(.75f,3,2),new Vector3(1.2f,.8f,.05f),Cloth,false);
            }
            foreach(float z in new[]{22f,46f,76f})DungeonParticles(off+new Vector3(0,6,z),new Vector3(12,4,9),2,Mathf.RoundToInt(z),view);
            for(int fang=0;fang<9;fang++)Crystal("AncientBuriedRib",off+new Vector3(-11+fang*2.7f,2+Mathf.Sin(fang*.7f)*2,88),1.4f+fang%3*.4f,stone).transform.localRotation=Quaternion.Euler(0,0,fang<4?-28:28);
        }
        void CryptIdentity(Vector3 off,Material stone,Material bronze,Material glow,NivoriaDungeonPresentation view)
        {
            foreach(float z in new[]{12f,40f,76f}){
                var p=off+Vector3.forward*z;IdentityArc("PortadorProcessionalVault",p,12.5f,6.5f,1.8f,stone);
                foreach(int side in new[]{-1,1}){
                    var niche=p+new Vector3(side*12,0,1);Bevel("BearerMemorialPlinth",niche,new Vector3(3,.6f,4.5f),stone,false);
                    for(int n=0;n<3;n++){
                        var tomb=niche+new Vector3(-side*.6f,0,n*3-4);Sarcophagus(tomb,.85f);IdentityArc("BurialNicheCanopy",tomb,1.3f,2.2f,.45f,stone);
                        Box("ErasedBearerName",tomb+new Vector3(0,1.3f,-1.55f),new Vector3(.9f,.3f,.04f),bronze,false);
                        for(int glyph=0;glyph<4;glyph++)Crystal("MemoryGlyph",tomb+new Vector3(-.3f+glyph*.2f,1.3f,-1.6f),.035f,glow);
                    }
                    var censer=niche+new Vector3(-side*1.7f,3.5f,0);Boulder("HangingWinterCenser",censer,new Vector3(.8f,.45f,.8f),bronze,17);Strut("CenserChain",censer,censer+Vector3.up*5,.055f,Metal);
                }
                IdentityHalo("PortadorMemoryCrown",p+new Vector3(0,10,0),2.5f,glow,view);
                DungeonParticles(p+Vector3.up*5,new Vector3(11,4,9),3,Mathf.RoundToInt(z),view);
            }
            for(int slab=0;slab<18;slab++)foreach(int side in new[]{-1,1})Box("FuneraryProcessionInlay",off+new Vector3(side*7.3f,.03f,3+slab*4.6f),new Vector3(.35f,.035f,2.8f),bronze,false);
            IdentityArc("QueenReliquaryBaldachin",off+new Vector3(0,0,87),6,7,2.5f,stone);
            for(int spear=0;spear<9;spear++)Crystal("ReliquaryWinterCrown",off+new Vector3(-5+spear*1.25f,9+Mathf.Sin(spear*Mathf.PI/8)*2,87),.6f,glow);
        }
    }
}
