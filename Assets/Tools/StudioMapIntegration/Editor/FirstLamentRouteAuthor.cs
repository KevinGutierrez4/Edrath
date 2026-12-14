using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor{public static void BuildFirstLamentRoute(string id)=>BuildIntegratedCampaign(id,FirstLamentRouteAuthor.Doc,BuildOptions.CompressWithLz4HC);}
    public static class FirstLamentRouteAuthor
    {
        public const string Doc="Docs/Phase9/FirstLamentRoute_20261130_01",Art="Assets/Game/Art/Phase9FirstLamentRoute_v001";
        static VeldrathGround ground;static Vector3[] line;static Transform root;static FirstLamentRoute state;static Mesh arrow;static Material wood;
        [Serializable]sealed class Receipt{public bool success;public float roadLength,pathLength,firstCombatDistance,secondCombatDistance,formationSeparation;public int signs,rootDetails;public string originalContent,newContent,error;}
        static Vector2 XZ(Vector3 p)=>new Vector2(p.x,p.z);
        static float Segment(Vector3 p,Vector3 a,Vector3 b){var v=XZ(b-a);return Mathf.Clamp01(Vector2.Dot(XZ(p-a),v)/Mathf.Max(.001f,v.sqrMagnitude));}
        static float Progress(Vector3 p){float best=float.MaxValue,walked=0,result=0;for(int i=1;i<line.Length;i++){float t=Segment(p,line[i-1],line[i]);var q=Vector3.Lerp(line[i-1],line[i],t);float gap=Vector2.Distance(XZ(q),XZ(p));if(gap<best){best=gap;result=walked+Vector2.Distance(XZ(line[i-1]),XZ(line[i]))*t;}walked+=Vector2.Distance(XZ(line[i-1]),XZ(line[i]));}return result;}
        static Vector3 At(float distance){float walked=0;for(int i=1;i<line.Length;i++){float length=Vector2.Distance(XZ(line[i-1]),XZ(line[i]));if(walked+length>=distance)return ground.At(XZ(Vector3.Lerp(line[i-1],line[i],(distance-walked)/Mathf.Max(.001f,length))));walked+=length;}return ground.At(XZ(line.Last()));}
        static Vector3 Forward(float d)=>Vector3.ProjectOnPlane(At(d+1)-At(Mathf.Max(0,d-1)),Vector3.up).normalized;
        static Vector3 Walkable(Vector3 requested,Vector3 from)
        {
            for(int n=0;n<12;n++)
            {var p=Vector3.Lerp(requested,from,n*.035f);if(!NavMesh.SamplePosition(p,out var sample,1,NavMesh.AllAreas))continue;var path=new NavMeshPath();if(!NavMesh.CalculatePath(from,sample.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)continue;var supported=ground.At(XZ(sample.position));if(Mathf.Abs(sample.position.y-supported.y)>.3f)continue;if(Physics.OverlapCapsule(supported+Vector3.up*.65f,supported+Vector3.up*1.45f,.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>c is BoxCollider||c is CapsuleCollider))continue;return supported;}
            throw new IOException("No supported navigable placement at "+requested);
        }
        public static void Batch()
        {
            var args=Environment.GetCommandLineArgs();string Read(string k){int i=Array.IndexOf(args,k);if(i<0||i+1>=args.Length)throw new ArgumentException(k);return args[i+1];}string id=Read("-sector-id");Directory.CreateDirectory(Doc+"/Runs");
            try{if(Application.unityVersion!="6000.5.5f1")throw new IOException("Pinned Unity required");if(Read("-sector-action")=="apply")Apply(id);else if(Read("-sector-action")=="build")StudioMapIntegrationAuthor.BuildFirstLamentRoute(id);else throw new ArgumentException("Scoped action");EditorApplication.Exit(0);}
            catch(Exception e){File.WriteAllText(Doc+"/Runs/"+id+"-error.json",JsonUtility.ToJson(new Receipt{error=e.ToString()},true));Debug.LogException(e);EditorApplication.Exit(2);}
        }
        static Mesh Arrow()
        {
            var polygon=new[]{new Vector2(-.5f,-.5f),new Vector2(.13f,-.5f),new Vector2(.5f,0),new Vector2(.13f,.5f),new Vector2(-.5f,.5f)};var vs=new List<Vector3>();foreach(float z in new[]{-.5f,.5f})foreach(var p in polygon)vs.Add(new Vector3(p.x,p.y,z));var ix=new List<int>();for(int i=1;i<4;i++){ix.AddRange(new[]{0,i+1,i,5,5+i,6+i});}for(int i=0;i<5;i++){int j=(i+1)%5;ix.AddRange(new[]{i,j,i+5,j,j+5,i+5});}var mesh=new Mesh{name="SharedDirectionArrow"};mesh.SetVertices(vs);mesh.SetTriangles(ix,0);mesh.uv=vs.Select(v=>new Vector2(v.x+.5f,v.y+.5f)).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/DirectionArrow.asset");return mesh;
        }
        static void Guide(Transform sign,float progress)
        {
            sign.rotation=Quaternion.LookRotation(Vector3.Cross(Forward(progress),Vector3.up));var label=sign.GetComponentInChildren<TextMesh>();var board=sign.GetComponentsInChildren<MeshFilter>().Where(m=>m.GetComponent<TextMesh>()==null).OrderByDescending(m=>m.transform.localPosition.y).First();board.sharedMesh=arrow;label.text="Raíces del\nPrimer Lamento\n"+Mathf.RoundToInt(state.Length-progress)+" m";label.characterSize=.105f;var view=label.GetComponent<CanonicalWorldLabel>();view.KeepInGameplayFrame=true;view.MaximumCameraDistance=24;
        }
        static TextMesh NewGuide(float distance)
        {
            var forward=Forward(distance);var p=Walkable(At(distance)+Vector3.Cross(Vector3.up,forward)*5.3f,At(distance));var sign=new GameObject("FirstLamentRouteGuide").transform;sign.SetParent(root,false);sign.position=p;
            foreach(bool post in new[]{true,false}){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=post?"WoodPost":"WoodArrow";go.transform.SetParent(sign,false);go.transform.localPosition=Vector3.up*(post?1.2f:2.05f);go.transform.localScale=post?new Vector3(.16f,2.4f,.18f):new Vector3(3.4f,.85f,.18f);go.GetComponent<Renderer>().sharedMaterial=wood;Object.DestroyImmediate(go.GetComponent<Collider>());}
            var text=new GameObject("Destination").AddComponent<TextMesh>();text.transform.SetParent(sign,false);text.transform.localPosition=new Vector3(0,2.05f,-.13f);text.fontSize=48;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=new Color32(223,219,186,255);text.gameObject.AddComponent<CanonicalWorldLabel>();Guide(sign,distance);return text;
        }
        static void Apply(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);if(Object.FindAnyObjectByType<FirstLamentRoute>()!=null||Directory.Exists(Art))throw new IOException("Preserve previous route revision");ground=Object.FindAnyObjectByType<VeldrathGround>();line=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads").Routes.Single(r=>r.Destination=="veldrath.dungeon.1").Points;float roadLength=Enumerable.Range(1,line.Length-1).Sum(i=>Vector2.Distance(XZ(line[i-1]),XZ(line[i])));var exterior=Resources.Load<VeldrathExteriorContent>("F9ExteriorEncounters");string before=JsonUtility.ToJson(exterior);float first=Progress(exterior.Zones[0].Centre),second=Progress(exterior.Zones[1].Centre);if(first<60||second-first<80)throw new IOException("Preserve measured encounter spacing");
            Directory.CreateDirectory(Art);AssetDatabase.Refresh();root=new GameObject("FirstLamentRoute_v001").transform;state=root.gameObject.AddComponent<FirstLamentRoute>();var approach=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==0);float join=Progress(approach.WalkPoints[0]);var path=new List<Vector3>();for(float d=0;d<join-.5f;d+=1.5f)path.Add(At(d));path.AddRange(approach.WalkPoints);state.Path=path.ToArray();state.Length=Enumerable.Range(1,state.Path.Length-1).Sum(i=>Vector2.Distance(XZ(state.Path[i-1]),XZ(state.Path[i])));
            // Same IDs, levels, counts and rewards: only readable formation and timing of gathering.
            for(int z=0;z<2;z++){float d=z==0?first:second;var f=Forward(d);var side=Vector3.Cross(Vector3.up,f);for(int e=0;e<exterior.Zones[z].Enemies.Length;e++){var spawn=exterior.Zones[z].Enemies[e];var desired=exterior.Zones[z].Centre+f*(e==0?9:17)+side*(z==0?.8f:e==0?-3:3);spawn.Position=Walkable(desired,exterior.Zones[z].Centre);spawn.Yaw=Quaternion.LookRotation(-f).eulerAngles.y;}exterior.Resources[z].Position=Walkable(At(d+20)+side*5.8f,At(d+20));}
            exterior.Zones[0].Label="Sendero al Primer Lamento · lobo";exterior.Zones[1].Label="Sendero al Primer Lamento · lobo y espora";exterior.Validate();EditorUtility.SetDirty(exterior);
            arrow=Arrow();wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Phase9LandscapeFinish_v001/AgedSignWood.mat");var finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();var signs=finish.GetComponentsInChildren<TextMesh>().Where(t=>t.transform.parent!=null&&t.transform.parent.name.StartsWith("Wayfinding_")).Select(t=>new{t,d=Progress(t.transform.parent.position)}).Where(v=>Vector2.Distance(XZ(At(v.d)),XZ(v.t.transform.parent.position))<7&&v.d>20&&v.d<roadLength-30).OrderBy(v=>v.d).ToArray();
            // Two original signs are selected by their authored route distances, not by translated names.
            var selected=new List<TextMesh>();foreach(float target in new[]{roadLength*.12f,roadLength*.70f}){var sign=signs.OrderBy(v=>Mathf.Abs(v.d-target)).First();if(selected.Contains(sign.t))throw new IOException("Distinct original route signs required");Guide(sign.t.transform.parent,sign.d);selected.Add(sign.t);}selected.Add(NewGuide(first+52));state.Signs=selected.ToArray();
            var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");for(int n=0;n<8;n++){float d=Mathf.Lerp(second+38,join-5,n/7f);var p=At(d)+Vector3.Cross(Vector3.up,Forward(d))*(n%2==0?4.8f:-5.1f);if(!ground.RegionalSurface.TrySample(XZ(p),out _))continue;var plant=(GameObject)PrefabUtility.InstantiatePrefab(library.Find("ExposedRoots").Prefab);plant.name="FirstLamentApproachRoots_"+n;plant.transform.SetParent(root,false);plant.transform.position=ground.At(XZ(p));plant.transform.localScale=Vector3.one*Mathf.Lerp(.55f,.95f,n/7f);foreach(var collider in plant.GetComponentsInChildren<Collider>())Object.DestroyImmediate(collider);state.RootDetails++;}
            state.EncounterCentres=new[]{exterior.Zones[0].Centre,exterior.Zones[1].Centre};state.GatheringPositions=new[]{exterior.Resources[0].Position,exterior.Resources[1].Position};state.Beats=new[]{new FirstLamentRoute.Beat{Kind="Departure",Distance=0,Position=At(0)},new FirstLamentRoute.Beat{Kind="FirstEncounter",Distance=first,Position=At(first)},new FirstLamentRoute.Beat{Kind="FirstGathering",Distance=Progress(exterior.Resources[0].Position),Position=exterior.Resources[0].Position},new FirstLamentRoute.Beat{Kind="SecondEncounter",Distance=second,Position=At(second)},new FirstLamentRoute.Beat{Kind="SecondGathering",Distance=Progress(exterior.Resources[1].Position),Position=exterior.Resources[1].Position},new FirstLamentRoute.Beat{Kind="DungeonApproach",Distance=join,Position=approach.WalkPoints[0]}};
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new Receipt{success=true,roadLength=roadLength,pathLength=state.Length,firstCombatDistance=first,secondCombatDistance=second,formationSeparation=Vector3.Distance(exterior.Zones[1].Enemies[0].Position,exterior.Zones[1].Enemies[1].Position),signs=state.Signs.Length,rootDetails=state.RootDetails,originalContent=before,newContent=JsonUtility.ToJson(exterior)},true));
        }
    }
}
