using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        public NivoriaDungeonPresentation DungeonExpedition(Vector3 off,int id,Transform parent)
        {
            LoadConstructionKit();var root=new GameObject("NivoriaExpedition_"+id);root.transform.SetParent(parent,false);var view=root.AddComponent<NivoriaDungeonPresentation>();int first=transform.childCount;
            var wall=DungeonSurfaceMaterial(id==0?entranceWoodTex:id==2?Ice:Masonry,id);var floor=DungeonSurfaceMaterial(id==0?entranceWoodTex:id==2?Ice:Rock,id);if(id==0)floor.color=new Color(.52f,.43f,.34f);
            // Entrance is before every original main-route gate. Wings never bypass the original bosses or seals.
            Box("ExpeditionEntryFloor",off+new Vector3(-28,-.3f,3),new Vector3(30,.6f,8),floor);
            foreach(int s in new[]{-1,1}){Box("ExpeditionEntrySide",off+new Vector3(-21.5f,3,3+s*4.8f),new Vector3(17,6,1.2f),wall);Strut("ExpeditionEntryCornice",off+new Vector3(-13,5.8f,3+s*4.1f),off+new Vector3(-30,5.8f,3+s*4.1f),.35f,Metal);}
            Box("ExpeditionEntryRoof",off+new Vector3(-21.5f,7,3),new Vector3(18,1,11),wall);
            // Three generous rooms connected by a ramped gallery, not a repeated straight corridor.
            for(int room=0;room<3;room++){
                var centre=NivoriaDungeonLayouts.WingRoom(id,room);var p=off+centre;int width=NivoriaDungeonLayouts.WingWidth(id,room);
                var marker=new GameObject("ExpeditionRoom_"+id+"_"+room);marker.transform.SetParent(transform,false);marker.transform.localPosition=p;
                Box("ExpeditionChamberFloor",p+Vector3.down*.35f,new Vector3(width,.7f,26),floor);
                foreach(int side in new[]{-1,1}){
                    if(room==0&&side>0)Box("ExpeditionChamberSide",p+new Vector3(side*(width*.5f+.5f),4,4),new Vector3(1,8,18),wall);
                    else Box("ExpeditionChamberSide",p+new Vector3(side*(width*.5f+.5f),4,0),new Vector3(1,8,27),wall);
                    for(int j=0;j<4;j++){
                        var b=p+new Vector3(side*(width*.5f-1),0,-9+j*6);
                        Bevel("ExpeditionCarvedButtress",b,new Vector3(1,6.5f,1.3f),wall,false);
                        if(id==0)Strut("FrozenHullDiagonal",b+Vector3.up*2,b+new Vector3(-side*2,7,2),.3f,entranceWoodTex);
                        else for(int k=0;k<3;k++)Crystal("ExpeditionVaultIcicle",b+new Vector3(-side*(1+k*.6f),7.5f,.8f*k),.65f+k*.3f,Ice);
                    }
                }
                // Portals are 8 m wide and 6 m high. No solid decorative mesh crosses a walking lane.
                foreach(int end in new[]{-1,1})DungeonPortal(p+Vector3.forward*(end*13),width,wall);
                DungeonVault(p,width*.5f,13,wall,id,room);
                if(room<2){var path=NivoriaDungeonLayouts.WingConnection(id,room);for(int k=0;k<path.Length-1;k++){
                    var a=off+path[k];var b=off+path[k+1];if(Vector3.Distance(a,b)<.05f)continue;
                    LayoutWalkSurface("ExpeditionAccessibleRamp",a,b,8,floor,off+path[0],off+path[path.Length-1]);
                    var delta=b-a;var roof=Box("WingConnectingCoveredPassage",(a+b)*.5f+Vector3.up*8,new Vector3(9,.6f,delta.magnitude+2),wall,false);roof.transform.localRotation=Quaternion.LookRotation(delta);
                    foreach(int side in new[]{-1,1}){var edge=Vector3.Cross(delta.normalized,Vector3.up)*side*4.2f;Strut("ExpeditionRampRail",a+edge+Vector3.up,b+edge+Vector3.up,.14f,Metal);}
                }}
                var lamp=new GameObject("ExpeditionMechanismLight");lamp.transform.SetParent(transform,false);lamp.transform.localPosition=p+new Vector3(0,5,0);var l=lamp.AddComponent<Light>();l.type=LightType.Point;l.range=22;l.intensity=4;l.shadows=LightShadows.Soft;l.shadowBias=.03f;l.shadowNormalBias=.15f;view.Lamp(l);
                if(id==0)DungeonClimateDeck(p,width-1,24,floor);DungeonStationArt(p,id,room,view);DungeonRitual(p,id,room,view);
                DungeonParticles(p+new Vector3(0,5,0),new Vector3(width*.45f,3,11),id,room,view);
            }
            // Back closure and threshold connecting the entry gallery to the first chamber.
            var last=off+NivoriaDungeonLayouts.WingRoom(id,2);var firstRoom=off+NivoriaDungeonLayouts.WingRoom(id,0);
            Box("ExpeditionRearClosure",last+new Vector3(0,8,14),new Vector3(NivoriaDungeonLayouts.WingWidth(id,2)+2,16,1.5f),wall);
            Box("ExpeditionFirstClosure",firstRoom+new Vector3(0,7,-14),new Vector3(28,16,1),wall);
            view.Reward=Cache(last+Vector3.forward*8);DungeonBatchProp(id*4+3,last+new Vector3(8,0,5));
            Brazier(off+NivoriaDungeonLayouts.WingRoom(id,1)+new Vector3(-8,0,-4));

            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(root.transform,true);
            return view;
        }
        void DungeonVault(Vector3 p,float radius,float depth,Material mat,int id,int room)
        {
            if(id>0){RegionalWingRoof(p,radius,depth,id);return;}
            var v=new List<Vector3>();var t=new List<int>();const int sides=32;
            for(int z=0;z<2;z++)for(int i=0;i<=sides;i++){float a=i*Mathf.PI/sides;v.Add(p+new Vector3(Mathf.Cos(a)*radius,6+Mathf.Sin(a)*(id==2?7:5),z==0?-depth:depth));if(z==0&&i<sides){int n=i;t.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});}}
            Geometry("ExpeditionSculptedVault",Vector3.zero,v.ToArray(),t.ToArray(),mat,false);
            for(int rib=0;rib<4;rib++)for(int i=0;i<16;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Strut("ExpeditionVaultRib",p+new Vector3(Mathf.Cos(a)*(radius-.2f),6+Mathf.Sin(a)*4.8f,-10+rib*7),p+new Vector3(Mathf.Cos(b)*(radius-.2f),6+Mathf.Sin(b)*4.8f,-10+rib*7),.24f,id==0?entranceWoodTex:Metal);}
        }
        void DungeonStationArt(Vector3 p,int id,int room,NivoriaDungeonPresentation view)
        {
            // Sculptural reconstruction props stand behind the interaction point, outside the 4 m approach aisle.
            int propIndex=id==0?(room==0?1:room==1?2:0):id==2?(room==0?9:room==1?10:8):id*4+room;DungeonBatchProp(propIndex,p+new Vector3(-8,0,7));if(propIndex==0)Boulder("FrozenWreckCradle",p+new Vector3(-8,.7f,7),new Vector3(8,1.5f,5),Ice,37);
            Box("ExpeditionStationPlinth",p+new Vector3(0,.15f,0),new Vector3(2.2f,.3f,1.7f),Masonry,false);
            if(id==0){Drain(p+new Vector3(0,0,1));foreach(int side in new[]{-1,1}){Bevel("ExpeditionCargoStack",p+new Vector3(side*9,0,5),new Vector3(2.8f,2.5f,3),entranceWoodTex,false);Strut("ExpeditionChainSuspension",p+new Vector3(side*8,2,5),p+new Vector3(side*8,8,5),.08f,Metal);}if(room==1)Box("BilgeCatchBasin",p+new Vector3(8,.05f,-4),new Vector3(5,.1f,6),Water,false);}
            else if(id==1){var ring=Ring("AstralCalibrationGimbal",p+Vector3.up*2.2f,1.5f,Metal,40);ring.AddComponent<NivoriaDynamicGeometry>();view.Instrument(ring.transform);for(int n=0;n<3;n++){var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.name="AstralInstrumentPlanet";sphere.transform.SetParent(ring.transform,false);sphere.transform.localPosition=new Vector3(0,n-.7f,n*.7f-.6f);sphere.transform.localScale=Vector3.one*.3f;sphere.GetComponent<Renderer>().sharedMaterial=Ice;var c=sphere.GetComponent<Collider>();c.enabled=false;Destroy(c);}for(int side=-1;side<=1;side+=2)for(int k=0;k<3;k++){Box("AstronomicalArchiveDesk",p+new Vector3(side*9,.8f,-6+k*4),new Vector3(2,1.6f,2.4f),entranceWoodTex,false);Ring("ArchiveAstrolabe",p+new Vector3(side*9,2,-6+k*4),.65f,Metal);}}
            else if(id==2){Ring("ExpeditionChainAnchor",p+Vector3.up*1.5f,.9f,Metal);for(int s=-1;s<=1;s+=2){for(int n=0;n<7;n++)Crystal("DeepPermafrostCrystal",p+new Vector3(s*(8+n%2),.2f,-9+n*3),1.3f+n%3,Ice);Strut("LoadBearingAnchorChain",p+new Vector3(0,1.5f,0),p+new Vector3(s*10,6,4),.18f,Metal);}}
            else{Sarcophagus(p+new Vector3(0,0,2));for(int s=-1;s<=1;s+=2)for(int n=0;n<3;n++){Sarcophagus(p+new Vector3(s*9,0,-7+n*6),.75f);Bevel("MemorialStoneTablet",p+new Vector3(s*11,.6f,-7+n*6),new Vector3(.4f,2.8f,1.2f),Masonry,false);}}
        }
        void DungeonBatchProp(int index,Vector3 p,float maximumExtent=0)
        {
            var prefab=Resources.Load<GameObject>("Nivoria/DungeonExpansion/Models/Prop"+index.ToString("00"));
            if(prefab==null)return;var go=Instantiate(prefab,transform);go.name="DungeonStudioProp_"+index;go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,index==0?180:0,0);
            var bounds=new Bounds();bool found=false;foreach(var r in go.GetComponentsInChildren<Renderer>()){if(!found){bounds=r.bounds;found=true;}else bounds.Encapsulate(r.bounds);}if(!found)throw new InvalidOperationException("Empty Tripo dungeon prop "+index);
            float factor=(maximumExtent>0?maximumExtent:NivoriaDungeonProportions.Extent(index))/Mathf.Max(bounds.size.x,bounds.size.z,bounds.size.y);go.transform.localScale*=factor;bounds=new Bounds();found=false;foreach(var r in go.GetComponentsInChildren<Renderer>()){if(!found){bounds=r.bounds;found=true;}else bounds.Encapsulate(r.bounds);}go.transform.position+=transform.TransformPoint(p)-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            ApplyDungeonPropClimate(go,index,transform.TransformPoint(p).y);
            foreach(var c in go.GetComponentsInChildren<Collider>()){c.enabled=false;Destroy(c);}
        }
        void DungeonParticles(Vector3 p,Vector3 extent,int id,int room,NivoriaDungeonPresentation view)
        {
            var shader=Resources.Load<Shader>("Nivoria/EntranceExpansion/ArcticMeshVolume");var mat=new Material(shader){name="Expedition3DDriftingCrystal"};mat.SetColor("_Tint",id==3?new Color(.6f,.4f,1,.5f):id==1?new Color(.3f,.9f,1,.5f):new Color(.6f,.85f,1,.4f));mat.SetFloat("_Power",2);mat.SetFloat("_Rise",id==2?3:-2);mat.SetFloat("_Speed",.15f);mat.SetFloat("_Spread",.5f);materials.Add(mat);
            var v=new List<Vector3>();var uv=new List<Vector4>();var t=new List<int>();var shape=new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};var faces=new[]{0,4,3,0,2,4,0,5,2,0,3,5,1,3,4,1,4,2,1,2,5,1,5,3};
            if(id==0||id==3){var sphere=new List<Vector3>();var triangles=new List<int>();const int rings=4,sides=8;for(int r=0;r<=rings;r++)for(int j=0;j<=sides;j++){float lat=r*Mathf.PI/rings,a=j*Mathf.PI*2/sides;sphere.Add(new Vector3(Mathf.Sin(lat)*Mathf.Cos(a),Mathf.Cos(lat),Mathf.Sin(lat)*Mathf.Sin(a)));if(r<rings&&j<sides){int n=r*(sides+1)+j;triangles.AddRange(new[]{n,n+sides+1,n+1,n+1,n+sides+1,n+sides+2});}}shape=sphere.ToArray();faces=triangles.ToArray();}
            float Noise(int n)=>Mathf.Repeat(Mathf.Sin(n*127.1f+id*7+room*19)*43758.5453f,1);
            for(int i=0;i<180;i++){var center=Vector3.Scale(new Vector3(Noise(i*3)*2-1,Noise(i*3+1)*2-1,Noise(i*3+2)*2-1),extent);int first=v.Count;foreach(var q in shape){v.Add(center+Vector3.Scale(q,id==0?new Vector3(.03f,.1f,.03f):id==3?new Vector3(.035f,.04f,.035f):new Vector3(.04f,.1f,.04f)));uv.Add(new Vector4(center.x,center.y,center.z,Noise(i+719)));}foreach(int f in faces)t.Add(first+f);}
            var mesh=new Mesh{name="DungeonThreeDimensionalCrystalParticles"};mesh.SetVertices(v);mesh.SetUVs(1,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var b=mesh.bounds;b.Expand(10);mesh.bounds=b;meshes.Add(mesh);
            var go=new GameObject("Expedition3DParticles");go.transform.SetParent(transform,false);go.transform.localPosition=p;go.AddComponent<NivoriaDynamicGeometry>();go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;view.Volume(renderer);
        }
    }
}
