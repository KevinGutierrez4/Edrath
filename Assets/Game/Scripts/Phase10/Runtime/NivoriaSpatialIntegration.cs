using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        void BuildSpatialGallery(){
            gallery=new GameObject("GaleriaDeLosNaufragos");gallery.transform.SetParent(sector.transform,false);int first=sector.transform.childCount;var off=GalleryOrigin-Origin;
            landscape.SpatialMain(off,0,out var gates,out var bridges);for(int i=0;i<3;i++){seals[i]=gates[i];seals[i].name="MeltableIceSeal_"+i;landscape.Brazier(IceSeal(i)-Origin);landscape.Drain(DrainValve(i)-Origin);Sign("E - fundir hielo",IceSeal(i)-Origin+Vector3.up*2.5f);Sign("E - abrir drenaje",DrainValve(i)-Origin+Vector3.up*2.5f);}
            landscape.Brazier(GalleryHearth-Origin);Sign("Brasero - descansar y guardar",GalleryHearth-Origin+Vector3.up*2.5f);galleryPresentation=gallery.AddComponent<NivoriaGalleryPresentation>();flood=landscape.SpatialGalleryArt(off,galleryPresentation);
            Sign("E - volver a la costa",GalleryEntry-Origin+Vector3.up*2.5f);Sign("Botin del Capitan",GalleryRewardPoint-Origin+Vector3.up*2.5f);
            for(int i=sector.transform.childCount-1;i>=first;i--){var child=sector.transform.GetChild(i);if(child!=gallery.transform)child.SetParent(gallery.transform,true);}
        }
    }
    public sealed partial class NivoriaLandscape
    {
        public GameObject SpatialReturnSeal(Vector3 off,int id){var p=NivoriaSpatialPlans.Get(id);if(p.shortcuts.Length!=1)throw new InvalidOperationException("Authored return passage required");var edge=p.shortcuts[0];SpatialPassage(off,p.Room(edge.a),p.Room(edge.b),8,SpatialFloorMaterial(id),SpatialWallMaterial(id));return SpatialGate(off,p.Room(edge.a),p.Room(edge.b),8);}
        public void SpatialDressing(Vector3 off,int kind){
            RegionalIdentity(off,kind);var root=transform.Find("NivoriaMainIdentity_"+kind);if(root==null)throw new InvalidOperationException("Regional presentation root missing");var plan=NivoriaSpatialPlans.Get(kind);
            foreach(Transform child in root){var renderers=child.GetComponentsInChildren<Renderer>();var bounds=new Bounds();bool any=false;foreach(var renderer in renderers){if(!any){bounds=renderer.bounds;any=true;}else bounds.Encapsulate(renderer.bounds);}var old=any?transform.InverseTransformPoint(bounds.center)-off:transform.InverseTransformPoint(child.position)-off;
                Vector3 delta;
                if(child.name=="RegionalStudioFeature_"+kind){var target=kind==1?plan.Room("hub").position+Vector3.up*2.4f:plan.Room(plan.boss).position+(kind==2?new Vector3(7.5f,0,5):new Vector3(0,0,10));var foot=transform.InverseTransformPoint(new Vector3(bounds.center.x,bounds.min.y,bounds.center.z))-off;delta=target-foot;}
                else{int index=Mathf.Abs(old.z-12)<Mathf.Abs(old.z-40)?0:1;if(Mathf.Abs(old.z-76)<Mathf.Abs(old.z-(index==0?12:40)))index=2;var target=plan.Room(kind==1&&index==2?plan.boss:plan.mechanisms[index]).position;delta=target-Vector3.forward*(index==0?12:index==1?40:76);}
                child.position+=transform.TransformVector(delta);foreach(var renderer in renderers)foreach(var material in renderer.sharedMaterials)if(material.HasProperty("_GroundY"))material.SetFloat("_GroundY",material.GetFloat("_GroundY")+delta.y);
            }
            foreach(var key in plan.mechanisms){var p=off+plan.Room(key).position;if(kind==1)Instrument(p+new Vector3(-8,0,3));else if(kind==3)Sarcophagus(p+new Vector3(8,0,3),.7f);}
        }
        public GameObject SpatialGalleryArt(Vector3 off,NivoriaGalleryPresentation view){
            var plan=NivoriaSpatialPlans.Get(0);var shader=Resources.Load<Shader>("Nivoria/NaufragosSurface");if(shader==null)throw new InvalidOperationException("Naufragos material required");var wet=new Material(shader){name="SpatialNaufragosFlowingWater"};wet.SetColor("_BaseColor",new Color(.16f,.45f,.58f));wet.SetTexture("_Atlas",Resources.Load<Texture2D>("Nivoria/EntranceExpansion/ArcticSurfaceAtlas"));wet.SetFloat("_Surface",1);materials.Add(wet);
            var water=new GameObject("GalleryMeltwater");water.transform.SetParent(transform,false);water.transform.localPosition=off+Vector3.down*.12f;water.AddComponent<NivoriaDynamicGeometry>();int first=transform.childCount;
            foreach(var n in plan.rooms){var poly=NivoriaSpatialPlans.Polygon(n);var v=new List<Vector3>{off+n.position+Vector3.down*.12f};var t=new List<int>();foreach(var q in poly)v.Add(off+n.position+q+Vector3.down*.12f);for(int i=0;i<poly.Length;i++)t.AddRange(new[]{0,1+(i+1)%poly.Length,1+i});var go=Geometry("SpatialGalleryWaterSurface",Vector3.zero,v.ToArray(),t.ToArray(),wet,false);view.Surface(go.GetComponent<MeshRenderer>());}
            foreach(var edge in plan.links){var a=off+plan.Room(edge.a).position+Vector3.down*.12f;var b=off+plan.Room(edge.b).position+Vector3.down*.12f;var side=Vector3.Cross(Vector3.up,(b-a).normalized)*edge.width*.5f;var go=Geometry("SpatialConnectingMeltwater",Vector3.zero,new[]{a-side,a+side,b-side,b+side},new[]{0,2,1,1,2,3},wet,false);view.Surface(go.GetComponent<MeshRenderer>());}
            for(int i=transform.childCount-1;i>=first;i--){var child=transform.GetChild(i);child.SetParent(water.transform,true);} // initial world vertices stay put; height owner moves this root once per frame.
            int shipDetailStart=transform.childCount;
            for(int i=0;i<3;i++){var centre=off+plan.Room(plan.mechanisms[i]).position;GalleryDeck(centre,22,22);GalleryRaisedDeck(centre+new Vector3(-9,.65f,-2));GalleryVolume(view,centre+new Vector3(-6,1.5f,0),new Vector3(.7f,.8f,.7f),new Color(.4f,.8f,1,.15f),64,new Vector3(.35f,.5f,.35f),4,.35f,.3f,i);GalleryVolume(view,centre+new Vector3(6,.6f,0),new Vector3(.7f,.15f,1),new Color(.2f,.7f,1,.4f),40,new Vector3(.12f,.3f,.12f),-1,.65f,.25f,i+3);}
            int detailStart=transform.childCount;NaufragosRoomDetails(off);
            for(int i=detailStart;i<transform.childCount;i++){var child=transform.GetChild(i);var renderers=child.GetComponentsInChildren<Renderer>();if(renderers.Length==0)continue;var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);var local=transform.InverseTransformPoint(bounds.center)-off;int slot=local.z<23?0:local.z<46?1:local.z<68?2:3;float sourceZ=slot==0?9:slot==1?34:slot==2?56:79;var target=plan.Room(slot==3?plan.boss:plan.mechanisms[slot]).position;child.position+=transform.TransformVector(target-Vector3.forward*sourceZ);}
            FrostNewShipDetails(shipDetailStart);
            var wood=SpatialWallMaterial(0);var from=plan.Room(plan.entry);var boss=plan.Room(plan.boss);var eastA=new NivoriaSpatialPlans.Node{key="returnLower",label="Return",shape="round",position=new Vector3(60,1.1f,from.position.z),radiusX=4,radiusZ=4};var eastB=new NivoriaSpatialPlans.Node{key="returnUpper",label="Return",shape="round",position=new Vector3(60,1.1f,boss.position.z),radiusX=4,radiusZ=4};
            var roofs=new GameObject("NaufragosReturnRoofs");roofs.transform.SetParent(transform,false);SpatialRoom(off,eastA,0,new List<Vector3>{from.position-eastA.position,eastB.position-eastA.position},wood,wood,roofs.transform);SpatialRoom(off,eastB,0,new List<Vector3>{eastA.position-eastB.position,boss.position-eastB.position},wood,wood,roofs.transform);SpatialPassage(off,from,eastA,8,wood,wood);SpatialPassage(off,eastA,eastB,8,wood,wood);SpatialPassage(off,eastB,boss,8,wood,wood);view.ShortcutGate=SpatialGate(off,from,eastA,8);view.ShortcutLocks.Add(SpatialGate(off,boss,eastB,8));return water;
        }
    }
}
