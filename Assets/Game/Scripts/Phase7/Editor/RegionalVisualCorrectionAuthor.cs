using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    // Fixed opt-in author/probe for the November 25 review. Never loaded in the player.
    public static partial class RegionalVisualCorrectionAuthor
    {
        public const string Evidence="Docs/Phase9/Evidence/VisualGameplayCorrections_20261125_01";
        public const string Folder="Assets/Game/Data/Phase9Veldrath/VisualCorrections_v001";
        public static readonly Vector2[] Centres={new Vector2(249.6f,21.6f),new Vector2(297.6f,357.6f)};
        [Serializable]sealed class Audit
        {
            public string utc,unity,scope;public int buildings,bridges,roads,roadTrianglesOverBridges;
            public List<LodRow> lods=new List<LodRow>();public List<HouseRow> houses=new List<HouseRow>();
            public List<string> surfaces=new List<string>();
            public List<string> frameChecks=new List<string>();
        }
        [Serializable]sealed class LodRow{public string path;public float size;public float[] thresholds;public int[] renderers;}
        [Serializable]sealed class HouseRow{public string id;public Vector3 position;public Bounds bounds;public float lowestGround,highestGround,foundationGap;}
        public static void Saved()
        {for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Preserve unsaved scene before review.");}
        static IEnumerable<T> All<T>(Scene scene)where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true));
        static string PathOf(Transform t)=>t.parent==null?t.name:PathOf(t.parent)+"/"+t.name;
        public static bool OverBridge(VeldrathRiverNetwork rivers,Vector2 p)=>rivers.Bridges.Any(b=>b.TryHeight(p,out _));
        static Bounds BoundsOf(GameObject go)
        {var renderers=go.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).ToArray();var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);return b;}
        public static void Capture(string stage)
        {
            Saved();string output=Evidence+"/"+stage;if(Directory.Exists(output))throw new IOException("Preserve prior visual evidence.");Directory.CreateDirectory(output);
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(Edrath.Core.PhaseSevenScenes.Reference);var ground=All<VeldrathGround>(scene).Single();var rivers=ground.RegionalSurface.RiverTerrain;
                var audit=new Audit{utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,scope="Read-only saved-scene diagnostic. Temporary camera, fog disabled for geometry inspection; no gameplay or human acceptance inferred.",bridges=rivers.Bridges.Length};
                Physics.SyncTransforms();
                foreach(var f in All<MeshFilter>(scene).Where(f=>f.gameObject.activeInHierarchy&&f.name.StartsWith("RegionalRoad_")))
                {
                    audit.roads++;var v=f.sharedMesh.vertices;var ix=f.sharedMesh.triangles;
                    for(int i=0;i<ix.Length;i+=3){var p=f.transform.TransformPoint((v[ix[i]]+v[ix[i+1]]+v[ix[i+2]])/3);if(OverBridge(rivers,new Vector2(p.x,p.z)))audit.roadTrianglesOverBridges++;}
                }
                foreach(var group in All<LODGroup>(scene).Where(g=>g.gameObject.activeInHierarchy))
                {var lod=group.GetLODs();audit.lods.Add(new LodRow{path=PathOf(group.transform),size=group.size*group.transform.lossyScale.MaxComponent(),thresholds=lod.Select(l=>l.screenRelativeTransitionHeight).ToArray(),renderers=lod.Select(l=>l.renderers.Length).ToArray()});}
                var settlements=Resources.Load<VeldrathSettlementContent>("F9Settlements");audit.buildings=settlements.Buildings.Length;
                foreach(var spec in settlements.Buildings)
                {
                    var go=GameObject.Find(spec.Id);var b=BoundsOf(go);float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
                    foreach(float x in new[]{b.min.x,b.center.x,b.max.x})foreach(float z in new[]{b.min.z,b.center.z,b.max.z})if(ground.RegionalSurface.TrySample(new Vector2(x,z),out var h)){lo=Mathf.Min(lo,h);hi=Mathf.Max(hi,h);}
                    audit.houses.Add(new HouseRow{id=spec.Id,position=go.transform.position,bounds=b,lowestGround=lo,highestGround=hi,foundationGap=b.min.y-lo});
                }
                foreach(var r in All<MeshRenderer>(scene).Where(r=>r.gameObject.activeInHierarchy&&r.name.StartsWith("River_")))audit.surfaces.Add(r.name+" shader="+r.sharedMaterial.shader.name+" material="+AssetDatabase.GetAssetPath(r.sharedMaterial)+" mesh="+AssetDatabase.GetAssetPath(r.GetComponent<MeshFilter>().sharedMesh));
                var camGo=new GameObject("Transient F9 geometry review camera");SceneManager.MoveGameObjectToScene(camGo,scene);var camera=camGo.AddComponent<Camera>();camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.11f,.15f,.16f);camera.fieldOfView=52;camera.nearClipPlane=.05f;camera.farClipPlane=500;camera.aspect=16f/9;
                RenderSettings.fog=false;
                void Shot(string name,Vector3 target,Vector3 offset,int w=1600,int h=900)
                {camera.transform.position=target+offset;camera.transform.LookAt(target);camera.aspect=(float)w/h;foreach(var batch in All<VeldrathGrassBatch>(scene).Where(b=>b.isActiveAndEnabled))batch.Submit(camera);VeldrathCapture.Render(camera,output+"/"+name+".png",w,h);}
                void FitTown(string name,int town,int w,int h)
                {
                    var c=ground.At(Centres[town]);float radius=settlements.BoundaryRadius(town)+7;var cityBounds=new Bounds(c,new Vector3(radius*2,1,radius*2));foreach(var house in audit.houses.Where(row=>settlements.Buildings.Single(b=>b.Id==row.id).Settlement==town))cityBounds.Encapsulate(house.bounds);var target=cityBounds.center;var rotation=Quaternion.LookRotation(-new Vector3(62,80,-76).normalized,Vector3.up);var right=rotation*Vector3.right;var up=rotation*Vector3.up;var forward=rotation*Vector3.forward;float vertical=Mathf.Tan(camera.fieldOfView*.5f*Mathf.Deg2Rad),horizontal=vertical*w/h,distance=10;
                    for(int i=0;i<8;i++){var p=new Vector3((i&1)==0?cityBounds.min.x:cityBounds.max.x,(i&2)==0?cityBounds.min.y:cityBounds.max.y,(i&4)==0?cityBounds.min.z:cityBounds.max.z)-target;distance=Mathf.Max(distance,Mathf.Max(Mathf.Abs(Vector3.Dot(right,p))/horizontal,Mathf.Abs(Vector3.Dot(up,p))/vertical)-Vector3.Dot(forward,p));}Shot(name,target,-forward*distance*1.08f,w,h);bool complete=true;for(int i=0;i<8;i++){var b=cityBounds;var p=camera.WorldToViewportPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));complete&=p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;}audit.frameChecks.Add(name+" completeBounds="+complete);if(!complete)throw new InvalidDataException("Incomplete town frame "+name);
                }
                for(int i=0;i<rivers.Bridges.Length;i++)
                {var b=rivers.Bridges[i];int middle=b.Left.Length/2;var target=(b.Left[middle]+b.Right[middle])*.5f;Shot("Bridge"+(i+1)+"-deck",target,new Vector3(14,11,-16));Shot("Bridge"+(i+1)+"-side",target,new Vector3(20,1.2f,-3));Shot("Bridge"+(i+1)+"-landing",(b.Left[0]+b.Right[0])*.5f,new Vector3(6,3,-8));}
                for(int t=0;t<2;t++)
                {var c=ground.At(Centres[t]);if(stage=="After")FitTown("Town"+(t+1)+"-overview",t,1600,900);else Shot("Town"+(t+1)+"-overview",c,new Vector3(62,80,-76));Shot("Town"+(t+1)+"-street",c+Vector3.up*1.5f,new Vector3(4,2,-16));if(stage=="After")FitTown("Town"+(t+1)+"-atlas",t,1600,1200);else Shot("Town"+(t+1)+"-atlas",c,new Vector3(0,130,-75),1600,1200);}
                foreach(var house in audit.houses.Where((h,i)=>i%5==0))Shot(house.id+"-foundation",house.position+Vector3.up*1.5f,new Vector3(7,2,-9));
                var barrel=All<Transform>(scene).FirstOrDefault(t=>t.gameObject.activeInHierarchy&&t.name=="StoreCourtyardBarrel");if(barrel!=null)foreach(int d in new[]{4,8,16,32,64})Shot("Barrel-distance"+d,barrel.position+Vector3.up*.5f,new Vector3(0,1,-d));
                File.WriteAllText(output+"/Audit.json",JsonUtility.ToJson(audit,true));
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        static float MaxComponent(this Vector3 v)=>Mathf.Max(v.x,Mathf.Max(v.y,v.z));
    }
}
