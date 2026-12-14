using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        Material paper,ink;
        public GameObject Crystal(string name,Vector3 p,float size,Material material)
        {
            var v=new[]{Vector3.up*1.5f,Vector3.down*.3f,Vector3.left*.5f,Vector3.forward*.5f,Vector3.right*.5f,Vector3.back*.5f};for(int i=0;i<v.Length;i++)v[i]*=size;
            return Geometry(name,p,v,new[]{0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5},material,false);
        }
        GameObject Bevel(string name,Vector3 p,Vector3 size,Material material,bool solid=true)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();var corners=new[]{new Vector2(-.38f,-.5f),new Vector2(.38f,-.5f),new Vector2(.5f,-.38f),new Vector2(.5f,.38f),new Vector2(.38f,.5f),new Vector2(-.38f,.5f),new Vector2(-.5f,.38f),new Vector2(-.5f,-.38f)};
            for(int ring=0;ring<3;ring++)for(int i=0;i<8;i++){float y=ring==0?0:ring==1?size.y*.82f:size.y;float scale=ring==1?1:.91f;vertices.Add(new Vector3(corners[i].x*size.x*scale,y,corners[i].y*size.z*scale));if(ring<2){int n=ring*8+i,next=ring*8+(i+1)%8;triangles.AddRange(new[]{n,n+8,next,next,n+8,next+8});}}
            vertices.Add(Vector3.up*size.y);for(int i=0;i<8;i++)triangles.AddRange(new[]{24,16+(i+1)%8,16+i});return Geometry(name,p,vertices.ToArray(),triangles.ToArray(),material,solid);
        }
        public GameObject Cache(Vector3 p)
        {
            var root=new GameObject("FrostRuneCache");root.transform.SetParent(transform,false);root.transform.localPosition=p;root.AddComponent<NivoriaDynamicGeometry>();int first=transform.childCount;
            Bevel("CacheBody",p,new Vector3(1.6f,.8f,1.2f),Wood);foreach(int side in new[]{-1,1})Box("CacheMetalStrap",p+new Vector3(side*.5f,.4f,-.6f),new Vector3(.12f,.8f,.06f),Metal,false);
            var hinge=new GameObject("CacheLidHinge");hinge.transform.SetParent(root.transform,false);hinge.transform.localPosition=new Vector3(0,.8f,-.6f);
            var lid=Bevel("CacheBeveledLid",p+new Vector3(0,.8f,0),new Vector3(1.7f,.35f,1.3f),Wood,false);lid.transform.SetParent(hinge.transform,true);var gem=Crystal("CacheFrostRune",p+new Vector3(0,1.16f,0),.18f,Ice);gem.transform.SetParent(hinge.transform,true);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);root.AddComponent<NivoriaCacheView>().Lid=hinge.transform;return root;
        }
        public GameObject Journal(Vector3 p)
        {
            if(paper==null){paper=Mat("FrostedParchment",new Color(.68f,.72f,.65f));ink=Mat("JournalInk",new Color(.11f,.16f,.19f));}
            var root=new GameObject("ExplorerFieldNotes");root.transform.SetParent(transform,false);root.transform.localPosition=p;root.AddComponent<NivoriaDynamicGeometry>();int first=transform.childCount;
            Bevel("JournalCairn",p,new Vector3(1.5f,.55f,1.3f),Rock);foreach(int side in new[]{-1,1}){var page=Box("OpenJournalPage",p+new Vector3(side*.23f,.65f,0),new Vector3(.48f,.035f,.7f),paper,false);page.transform.localRotation=Quaternion.Euler(0,0,side*9);for(int line=0;line<4;line++)Box("WrittenJournalLine",p+new Vector3(side*.22f,.71f,-.2f+line*.12f),new Vector3(.3f,.01f,.016f),ink,false);}
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);return root;
        }
        public void Sarcophagus(Vector3 p,float scale=1)
        {
            Bevel("CarvedWinterSarcophagus",p,new Vector3(2,1,3.4f)*scale,Masonry);Bevel("SarcophagusLid",p+Vector3.up*scale,new Vector3(2.1f,.22f,3.5f)*scale,Rock);Crystal("PortadorIceSeal",p+new Vector3(0,1.3f,0)*scale,.3f*scale,Ice);
            for(int i=0;i<3;i++)Box("SarcophagusRelief",p+new Vector3(0,1.24f,-.7f+i*.7f)*scale,new Vector3(.7f,.04f,.06f)*scale,Metal,false);
        }
        void Strut(string name,Vector3 a,Vector3 b,float width,Material material,bool solid=false){var go=Box(name,(a+b)*.5f,new Vector3(width,Vector3.Distance(a,b),width),material,solid);go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);}
        public void Instrument(Vector3 p)
        {
            foreach(int side in new[]{-1,1})Strut("TelescopeTripod",p+new Vector3(side*.8f,0,.5f),p+Vector3.up*1.5f,.12f,Metal);Strut("TelescopeThirdLeg",p+Vector3.back*.8f,p+Vector3.up*1.5f,.12f,Metal);
            var scope=Box("AstronomicalTelescope",p+new Vector3(0,1.7f,0),new Vector3(.45f,.45f,2.1f),Metal,false);scope.transform.localRotation=Quaternion.Euler(-20,0,0);Crystal("TelescopeIceLens",p+new Vector3(0,2.05f,1),.25f,Ice);Ring("ArmillaryInstrument",p+new Vector3(1.6f,1,0),.8f,Metal);
        }
        public void DeepEntrance(Vector3 p)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();const int segments=20;
            for(int depth=0;depth<=4;depth++)for(int i=0;i<=segments;i++){float angle=i*Mathf.PI/segments;vertices.Add(p+new Vector3(-depth*2,4.3f+Mathf.Sin(angle)*(4+.12f*Mathf.Sin(i*2.1f)),Mathf.Cos(angle)*4));if(depth<4&&i<segments){int n=depth*(segments+1)+i;triangles.AddRange(new[]{n,n+1,n+segments+1,n+1,n+segments+2,n+segments+1});}}
            var material=new Material(Ice){name="GlacierTunnelInterior"};material.SetFloat("_Cull",0);materials.Add(material);Geometry("DeepGlacierVault",Vector3.zero,vertices.ToArray(),triangles.ToArray(),material,true);
            foreach(int side in new[]{-1,1}){Box("GlacierTunnelJamb",p+new Vector3(-4,2.15f,side*4.4f),new Vector3(8,4.3f,.8f),Masonry);for(int i=0;i<5;i++)Boulder("ChippedTunnelCollar",p+new Vector3(-1.7f*i,3,side*5),new Vector3(2.5f,7,2.8f),Ice,i+side*41);}
            Box("TunnelWornThreshold",p+new Vector3(-4,-.05f,0),new Vector3(8,.1f,8),Rock);Boulder("RecessedTunnelShadow",p+new Vector3(-8.8f,3.5f,0),new Vector3(2,9,8),Dark,21);
        }
        public void ContinuousDome(Vector3 p)
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();const int sides=32,rings=8;
            for(int r=0;r<=rings;r++)for(int i=0;i<=sides;i++){float a=i*Mathf.PI*2/sides,lat=r*Mathf.PI*.5f/rings,rad=Mathf.Cos(lat)*7.2f;vertices.Add(p+new Vector3(Mathf.Cos(a)*rad,Mathf.Sin(lat)*6.8f,Mathf.Sin(a)*rad));if(r<rings&&i<sides&&!(i>=21&&i<=25&&r<6)){int n=r*(sides+1)+i;triangles.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});}}
            var material=new Material(Roof){name="BrokenDomeTwoSided"};material.SetFloat("_Cull",0);materials.Add(material);Geometry("ContinuousBrokenObservatoryDome",Vector3.zero,vertices.ToArray(),triangles.ToArray(),material,false);
        }
        public void FinishExterior()=>AtlasFinishExterior();
        public void ChamberFloors(Vector3 offset,int kind)
        {
            DistributedChamberFloors(offset,kind);
        }

        public void VaultRib(Vector3 p)
        {
            foreach(int side in new[]{-1,1})Box("VaultRibPier",p+new Vector3(side*14.5f,4,0),new Vector3(1.8f,8,2.5f),Masonry);
            var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<24;i++){float a=i*Mathf.PI/24,b=(i+1)*Mathf.PI/24;int n=v.Count;
                foreach(float z in new[]{-.65f,.65f}){v.Add(p+new Vector3(Mathf.Cos(a)*15,8+Mathf.Sin(a)*9,z));v.Add(p+new Vector3(Mathf.Cos(b)*15,8+Mathf.Sin(b)*9,z));v.Add(p+new Vector3(Mathf.Cos(b)*16,8+Mathf.Sin(b)*10,z));v.Add(p+new Vector3(Mathf.Cos(a)*16,8+Mathf.Sin(a)*10,z));}
                foreach(int index in new[]{0,1,2,0,2,3,4,6,5,4,7,6,0,4,5,0,5,1,3,2,6,3,6,7,0,3,7,0,7,4,1,5,6,1,6,2})t.Add(n+index);
            }
            Geometry("ContinuousMasonryVaultRib",Vector3.zero,v.ToArray(),t.ToArray(),Masonry,false);
        }
        public void FinishInterior(Vector3 offset,int kind)
        {
            RegionalRoofShell(offset,kind);
            if(kind==1){Instrument(offset+new Vector3(-10,0,9));Instrument(offset+new Vector3(9,0,33));Ring("CelestialFloorDial",offset+new Vector3(0,.2f,35),3,Metal).transform.localRotation=Quaternion.Euler(0,0,90);Bevel("AstralCalibrationDais",offset+new Vector3(0,0,35),new Vector3(7,.18f,7),Masonry);Boulder("CollapsedAstralMasonry",offset+new Vector3(-1,1.1f,28),new Vector3(5,2.2f,4),Rock,83);}
            if(kind==2){foreach(int side in new[]{-1,1})for(int i=0;i<6;i++)Crystal("PermafrostPressureSpire",offset+new Vector3(side*13,0,15+i*12),3+i%2,Ice);}
            if(kind==3){for(int i=0;i<6;i++)foreach(int side in new[]{-1,1})Sarcophagus(offset+new Vector3(side*12,0,10+i*12),.65f);Bevel("PortadorMemorialIsland",offset+new Vector3(0,0,29),new Vector3(5,1.5f,4),Masonry);Crystal("AncientPortadorMark",offset+new Vector3(0,1.5f,29),1,Ice);}
        }
        public void FinishGallery(Vector3 offset)
        {
            for(int i=0;i<3;i++){var p=offset+new Vector3(i%2==0?-11:11,0,12+i*23);Bevel("FrozenCargoPlatform",p,new Vector3(5,.18f,6),Wood);for(int j=0;j<3;j++)Bevel("SnowboundExpeditionCrate",p+new Vector3(j-1,.18f,j%2),new Vector3(.8f,.7f,1),Wood);}
            Ring("CaptainBrokenHelm",offset+new Vector3(0,1.4f,83),1,Wood);
        }
    }
}
