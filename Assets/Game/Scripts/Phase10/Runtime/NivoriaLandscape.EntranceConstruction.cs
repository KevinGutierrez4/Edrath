using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaLandscape
    {
        Material dressingIceMaterial,dressingDeepIceMaterial,dressingSnowMaterial,dressingStoneMaterial;
        void LoadConstructionKit()
        {
            if(dressingIceMaterial!=null)return;var atlas=Resources.Load<Texture2D>("Nivoria/EntranceExpansion/ArcticSurfaceAtlas");var shader=Resources.Load<Shader>("Nivoria/Entrances/EntranceSurface");if(atlas==null||shader==null)throw new InvalidOperationException("Arctic construction surfaces missing");
            dressingIceMaterial=ETexture(shader,atlas,0,new Color(.82f,.95f,1),.18f);dressingDeepIceMaterial=ETexture(shader,atlas,3,new Color(.75f,.9f,1),.2f);dressingSnowMaterial=ETexture(shader,atlas,1,Color.white,.32f);dressingStoneMaterial=ETexture(shader,atlas,2,new Color(.78f,.86f,.92f),.3f);
        }
        void DressEntrance(Transform entrance)
        {
            LoadConstructionKit();var holder=new GameObject("Construction_"+entrance.name);holder.transform.SetParent(entrance,false);int first=transform.childCount;
            switch(entrance.name)
            {
                case "NaufragosFrozenShipEntrance":ConstructHarbour();break;
                case "QuietSkyObservatoryEntrance":ConstructObservatory();break;
                case "PermafrostExpeditionThreshold":ConstructExpeditionGate();break;
                case "AncientBearerCryptEntrance":ConstructNecropolis();break;
            }
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(holder.transform,false);DConstructionTexture(holder.transform);
        }
        void DCliff(Vector3 p,Vector3 size,float yaw,int variation)
        {
            const int levels=12,sides=28;var v=new List<Vector3>();var t=new List<int>();
            for(int r=0;r<=levels;r++)for(int i=0;i<sides;i++)
            {
                float u=r/(float)levels,a=i*Mathf.PI*2/sides,c=Mathf.Cos(a),s=Mathf.Sin(a),taper=1-u*.23f+.04f*Mathf.Sin(r*1.4f+variation),flute=1+.045f*Mathf.Sin(i*2.3f+variation);
                v.Add(new Vector3(Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.7f)*size.x*.5f*taper*flute+Mathf.Sin(r*.6f+variation)*size.x*.035f*u,u*size.y+u*u*size.y*.045f*Mathf.Sin(i*1.7f+variation),Mathf.Sign(s)*Mathf.Pow(Mathf.Abs(s),.7f)*size.z*.5f*taper*flute));
                if(r<levels){int n=r*sides+i,k=r*sides+(i+1)%sides;t.AddRange(new[]{n,n+sides,k,k,n+sides,k+sides});}
            }
            int bottom=v.Count;v.Add(Vector3.zero);int top=v.Count;v.Add(new Vector3(size.x*.03f,size.y*1.08f,size.z*.025f));
            for(int i=0;i<sides;i++){int next=(i+1)%sides;t.AddRange(new[]{bottom,i,next,top,levels*sides+next,levels*sides+i});}
            var go=Geometry("SolidLayeredGlacier",p,v.ToArray(),t.ToArray(),variation%2==0?dressingIceMaterial:dressingDeepIceMaterial,false);go.transform.localRotation=Quaternion.Euler(0,yaw,0);var mesh=go.GetComponent<MeshFilter>().sharedMesh;
            var proxy=new GameObject("GlacierCollisionProxy");proxy.transform.SetParent(go.transform,false);var collider=proxy.AddComponent<BoxCollider>();collider.center=mesh.bounds.center;collider.size=Vector3.Scale(mesh.bounds.size,new Vector3(.7f,.8f,.7f));
            var snow=new List<Vector3>();for(int i=0;i<sides;i++)snow.Add(v[levels*sides+i]+Vector3.up*.035f);snow.Add(v[top]+Vector3.up*.035f);var cap=new List<int>();for(int i=0;i<sides;i++)cap.AddRange(new[]{sides,(i+1)%sides,i});var roof=Geometry("ContourFollowingGlacierSnow",p,snow.ToArray(),cap.ToArray(),dressingSnowMaterial,false);roof.transform.localRotation=go.transform.localRotation;
        }
        void DConstructionTexture(Transform root){EApplyTexture(root);foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){if(r.sharedMaterial==entranceStoneTex)r.sharedMaterial=dressingStoneMaterial;else if(r.sharedMaterial==Snow)r.sharedMaterial=dressingSnowMaterial;}}
        void DPier(Vector3 p,float height,bool solid=true)
        {
            Bevel("BuriedConstructionFoundation",p+Vector3.down*6,new Vector3(2.35f,6.2f,2.35f),Rock,false);
            Bevel("CarvedConstructionPlinth",p,new Vector3(2.4f,.5f,2.4f),Masonry,solid);Bevel("WeatheredOctagonalPier",p+Vector3.up*.5f,new Vector3(1.5f,height,1.5f),Masonry,solid);Bevel("SnowboundPierCapital",p+Vector3.up*(height+.5f),new Vector3(2.5f,.5f,2.5f),Rock,false);ECrag("PierSnowCornice",p+Vector3.up*(height+1),new Vector3(2.65f,.35f,2.65f),Snow,(int)height*13);
        }
        void DFlag(Vector3 p,Color color,float yaw)
        {
            Strut("ExpeditionBannerPole",p,p+Vector3.up*4.5f,.09f,Metal);var cloth=new Material(entranceClothTex){name="ConstructionBanner"};cloth.SetColor("_BaseColor",color);materials.Add(cloth);
            var banner=Geometry("TatteredExpeditionBanner",p+new Vector3(.05f,2,0),new[]{new Vector3(0,0,0),new Vector3(1.2f,-.2f,0),new Vector3(1,1,0),new Vector3(1.3f,2.1f,0),new Vector3(0,2.3f,0)},new[]{0,1,2,0,2,4,2,3,4},cloth,false);banner.transform.localRotation=Quaternion.Euler(0,yaw,0);
        }
        void DPaving(Vector3 p,int count,float width,float step)
        {
            for(int i=0;i<count;i++){var slab=Bevel("WornApproachPaving",p+new Vector3(Mathf.Sin(i*2.4f)*.12f,.012f,i*step),new Vector3(width,.035f,step*.93f),Masonry,false);slab.transform.localRotation=Quaternion.Euler(0,Mathf.Sin(i*1.9f)*1.3f,0);}
        }
        void ConstructHarbour()
        {
            foreach(int s in new[]{-1,1})
            {
                DCliff(new Vector3(s*13,-1,7),new Vector3(9,17,15),s*12,s+2);DPier(new Vector3(s*8,0,1),4);for(int j=0;j<3;j++)
                {var p=new Vector3(s*(8+j*.7f),0,4+j*4);Strut("FrozenHarbourRib",p,p+new Vector3(-s*1.7f,4+j*.8f,.6f),.3f,Wood);Strut("WreckHaulingCable",p+Vector3.up*3,p+new Vector3(0,4,7),.055f,Metal);}
                Bevel("HarbourWinchFoundation",new Vector3(s*5.8f,0,-3),new Vector3(2,.4f,2),Rock,false);var wheel=Ring("WreckSalvageWinch",new Vector3(s*5.8f,1.1f,-3),.65f,Metal,20);wheel.transform.localRotation=Quaternion.Euler(0,90,0);ELamp(new Vector3(s*7,0,-4));
            }
            DPaving(new Vector3(0,0,-10),8,5,1.25f);DFlag(new Vector3(-8,0,-4),new Color(.35f,.13f,.13f),0);
            DVolume("NaufragosGlacierBreath",new Vector3(0,4,2),new Vector3(8,2,6),new Color(.16f,.65f,1,.24f),100,.075f,7,.08f,1.2f);
        }
        void ConstructObservatory()
        {
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<3;i++){var p=new Vector3(s*(10+i*.4f),0,1+i*5);DPier(p,4.5f+i*.7f);if(i<2){Box("ObservatoryArcadeSpandrel",p+new Vector3(0,5.7f+i*.7f,2.5f),new Vector3(2.2f,1,5.7f),Masonry,false);Strut("AstralButtressRakingSupport",p+Vector3.up*4,p+new Vector3(-s*2,7,3),.4f,Rock);for(int k=0;k<10;k++){float u=k/10f,w=(k+1)/10f;var a=p+new Vector3(s*.4f*u,3.2f+i*.7f+u*.7f+Mathf.Sin(u*Mathf.PI)*1.8f,u*5);var b=p+new Vector3(s*.4f*w,3.2f+i*.7f+w*.7f+Mathf.Sin(w*Mathf.PI)*1.8f,w*5);Strut("CarvedArcadeVoussoir",a,b,.6f,Masonry);}}}
                DCliff(new Vector3(s*13,-1,14),new Vector3(7,12,14),s*18,s+5);DFlag(new Vector3(s*8.8f,0,-3),new Color(.22f,.35f,.6f),s*35);ELamp(new Vector3(s*7,0,-4));
                var instrument=new Vector3(s*9,0,-1);Instrument(instrument);for(int j=0;j<4;j++)Bevel("AstronomicalTerraceBalustrade",new Vector3(s*11.7f,0,j*2),new Vector3(.6f,1.2f,1.25f),Masonry,false);
            }
            DPaving(new Vector3(0,0,-8),5,8,1.1f);
            DVolume("AstralSnowConstellation",new Vector3(0,12,-2),new Vector3(8,4,6),new Color(.35f,.6f,1,.45f),80,.075f,4,.035f,.5f);
        }
        void ConstructNecropolis()
        {
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<3;i++){var p=new Vector3(s*(12+i*.6f),0,2+i*4);DPier(p,4+i*.8f);Box("FuneraryProcessionWall",p+new Vector3(s*1.3f,2,1.8f),new Vector3(2.4f,4,4),Masonry,true);for(int j=0;j<2;j++){Box("RecessedBearerNiche",p+new Vector3(s*-.79f,1.8f+j*1.3f,0),new Vector3(.06f,.85f,.6f),Dark,false);Crystal("FuneraryIceVotive",p+new Vector3(s*-.85f,1.5f+j*1.3f,0),.19f,entranceGlow);}}
                DCliff(new Vector3(s*16,-.8f,11),new Vector3(9,13,15),s*15,s+8);DFlag(new Vector3(s*9.5f,0,0),new Color(.21f,.27f,.42f),s*20);ELamp(new Vector3(s*7.2f,0,-1));
            }
            DPaving(new Vector3(0,0,-2.7f),5,7,1);
            DVolume("BearerSealMotes",new Vector3(0,5,1),new Vector3(9,3,4),new Color(.24f,.56f,1,.45f),100,.075f,5,.05f,.7f);
        }
        void ConstructExpeditionGate()
        {
            foreach(int s in new[]{-1,1}){DPier(new Vector3(s*5.5f,0,1),5.5f);DCliff(new Vector3(s*10,-1,8),new Vector3(8,13,15),s*20,s+9);DFlag(new Vector3(s*4.3f,0,-1),new Color(.4f,.15f,.16f),s*25);Strut("BridgeAnchorStay",new Vector3(s*5.5f,5.6f,1),new Vector3(s*3,1,10),.12f,Metal);ELamp(new Vector3(s*6.8f,0,-2));}
            Box("ExpeditionGatewayLintel",new Vector3(0,6.4f,1),new Vector3(13,1,2.5f),Wood,false);ECrag("SnowOnExpeditionGate",new Vector3(0,7,1),new Vector3(13,.8f,3),Snow,32);
            DVolume("PermafrostGatewaySpindrift",new Vector3(0,4,4),new Vector3(8,2,7),new Color(.25f,.7f,1,.32f),100,.08f,6,.14f,2);
        }
        void DressPermafrostMountain(Vector3 offset)
        {
            LoadConstructionKit();var holder=new GameObject("PermafrostMountainConstruction");holder.transform.SetParent(transform,false);int first=transform.childCount;
            var gateway=new GameObject("MountainExpeditionGatehouse");gateway.transform.SetParent(transform,false);gateway.transform.localPosition=offset;int firstGatePiece=transform.childCount;ConstructExpeditionGate();for(int i=transform.childCount-1;i>=firstGatePiece;i--)transform.GetChild(i).SetParent(gateway.transform,false);
            // Individual textured ice faces are backed by solid-looking rock/snow masses; routes retain their original proxies.
            for(int i=0;i<8;i++)foreach(int s in new[]{-1,1})
            {
                float z=12+i*14,h=z*.15f;var p=offset+new Vector3(s*(29+i%2*3),h-5,z);DCliff(p,new Vector3(10+i%3*2,17+i%3*3,19),s*(15+i%3*9),i+s+5);
                ECrag("AlpineCliffRockBacking",p+new Vector3(s*4,5,2),new Vector3(13,15,23),entranceStoneTex,i*4+s);for(int k=0;k<3;k++)Crystal("OverhangingGlacierFang",p+new Vector3(-s*2+k*.8f,13,1+k*2),1.6f+i%3*.4f,Ice);
            }
            foreach(int index in new[]{1,3,5})
            {
                var node=offset+NivoriaFrontier.AscentWaypoint(index)-NivoriaFrontier.AscentOrigin;float s=index==1?1:Mathf.Sign(node.x-offset.x);var p=node+new Vector3(s*8,0,0);
                Bevel("RuinedMountainStationFoundation",p+Vector3.down*2,new Vector3(8,2,9),Rock,true);DPier(p+Vector3.back*3,3.3f);DPier(p+Vector3.forward*3,4.2f);Box("BrokenStationArchitrave",p+new Vector3(0,4.6f,0),new Vector3(2.2f,.75f,8),Masonry,false);DFlag(p+new Vector3(-s*2,0,2),new Color(.42f,.15f,.17f),s*25);ELamp(p+new Vector3(-s*2,0,-2));
                for(int k=0;k<4;k++){var rubble=Bevel("AbandonedExpeditionMasonry",p+new Vector3(s*(k%2),0,-1+k),new Vector3(1.2f,.5f+k%2*.4f,1.6f),Masonry,false);rubble.transform.localRotation=Quaternion.Euler(0,k*37,0);}
                DVolume("GlacialStationVapour",p+Vector3.up*3,new Vector3(4,1,6),new Color(.2f,.65f,1,.28f),80,.08f,6,.12f,1.7f);
            }
            foreach(int index in new[]{2,4}){var node=offset+NivoriaFrontier.AscentWaypoint(index)-NivoriaFrontier.AscentOrigin;DVolume("MountainCrosswindIce",node+Vector3.up*4,new Vector3(12,2,10),new Color(.3f,.7f,1,.35f),128,.095f,7,.17f,2.4f);}
            var summit=offset+NivoriaFrontier.AscentSummit-NivoriaFrontier.AscentOrigin;
            foreach(int s in new[]{-1,1}){DCliff(summit+new Vector3(s*8,-2,9),new Vector3(9,18,16),s*25,s+13);DPier(summit+new Vector3(s*7,0,1),5,false);for(int i=0;i<4;i++)Strut("SummitAncientAnchorCables",summit+new Vector3(s*7,4.8f,1),summit+new Vector3(s*(3+i*.6f),1,6+i),.08f,Metal);DVolume("VolumetricSummitFrost",summit+new Vector3(s*3,5,-1.7f),new Vector3(.8f,2,1.2f),new Color(.15f,.7f,1,.3f),18,new Vector3(.6f,4,.6f),0,.055f,0,6);}
            DVolume("RiftIceFilaments3D",summit+new Vector3(0,5,-1),new Vector3(6,3,3),new Color(.2f,.8f,1,.7f),140,.1f,9,.09f,1.1f,4.5f);
            for(int i=transform.childCount-1;i>=first;i--)transform.GetChild(i).SetParent(holder.transform,true);DConstructionTexture(holder.transform);
        }
        void DVolume(string name,Vector3 p,Vector3 extent,Color tint,int count,float size,float rise,float speed,float wind,float radiance=3)=>DVolume(name,p,extent,tint,count,Vector3.one*size,rise,speed,wind,radiance);
        void DVolume(string name,Vector3 p,Vector3 extent,Color tint,int count,Vector3 size,float rise,float speed,float wind,float radiance=3)
        {
            var shader=Resources.Load<Shader>("Nivoria/EntranceExpansion/ArcticMeshVolume");if(shader==null)throw new InvalidOperationException("Arctic mesh VFX shader missing");var material=new Material(shader){name=name+"_Volume"};material.SetColor("_Tint",tint);material.SetFloat("_Power",radiance);material.SetFloat("_Rise",rise);material.SetFloat("_Speed",speed);material.SetFloat("_Spread",wind);materials.Add(material);
            var v=new List<Vector3>();var n=new List<Vector3>();var centers=new List<Vector4>();var triangles=new List<int>();var shape=new[]{Vector3.up*1.5f,Vector3.down*.5f,Vector3.left*.6f,Vector3.forward*.6f,Vector3.right*.6f,Vector3.back*.6f};var faces=new[]{0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5};
            float Noise(int i)=>Mathf.Repeat(Mathf.Sin(i*127.1f+name.Length*31.7f)*43758.5453f,1);
            for(int i=0;i<count;i++){var center=Vector3.Scale(new Vector3(Noise(i*3+1)*2-1,Noise(i*3+2)*2-1,Noise(i*3+3)*2-1),extent);int first=v.Count;foreach(var q in shape){v.Add(center+Vector3.Scale(q,size)*Mathf.Lerp(.6f,1.5f,Noise(i+81)));n.Add(q.normalized);centers.Add(new Vector4(center.x,center.y,center.z,Noise(i+313)));}foreach(int f in faces)triangles.Add(first+f);}
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(1,centers);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(new Vector3(8,rise+size.y*2,8));mesh.bounds=bounds;meshes.Add(mesh);
            var go=new GameObject(name);go.transform.SetParent(transform,false);go.transform.localPosition=p;go.AddComponent<NivoriaDynamicGeometry>();go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;go.AddComponent<NivoriaEntranceVolume>().Configure(renderer);
        }
    }
}
