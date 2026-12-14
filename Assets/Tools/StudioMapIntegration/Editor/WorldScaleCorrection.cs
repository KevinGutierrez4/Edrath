using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        public const string ScaleDoc="Docs/Phase9/ScaleReview_20261126_01";
        static void CorrectKeeperClearance(string id)
        {
            var c=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");foreach(var n in c.Entries)n.PresentationOffset=new Vector3(1.3f,0,-1.35f);EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();File.WriteAllText(ScaleDoc+"/"+id+".json",JsonUtility.ToJson(c,true));
        }
        static void PreservePorches(GameObject house,float factor)
        {
            if(factor<=1.001f)return;
            var porches=house.GetComponentsInChildren<Transform>(true).Where(t=>t.name.Contains("Porch")&&!t.name.Contains("LOD")&&t.GetComponentsInChildren<MeshRenderer>(true).Length>0).Where(t=>{for(var p=t.parent;p!=null&&p!=house.transform;p=p.parent)if(p.name.Contains("Porch"))return false;return true;}).ToList();
            porches.AddRange(house.GetComponentsInChildren<MeshCollider>(true).Where(c=>c.name.StartsWith("PublicPorchMesh_")).Select(c=>c.transform));
            var anchor=house.transform.position;var undo=Matrix4x4.Translate(anchor)*Matrix4x4.Scale(new Vector3(1,1/factor,1))*Matrix4x4.Translate(-anchor);
            foreach(var t in porches.Distinct())
            {
                var wanted=undo*t.localToWorldMatrix;var local=t.parent.worldToLocalMatrix*wanted;t.localPosition=local.GetColumn(3);t.localRotation=local.rotation;t.localScale=local.lossyScale;
                for(int i=0;i<16;i++)if(Mathf.Abs(t.localToWorldMatrix[i]-wanted[i])>.002f)throw new InvalidDataException("Porch transform cannot preserve existing support without shear: "+t.name);
            }
        }
        static void CorrectScaledPorches(string id)
        {
            var scene=Open();var r=All<WorldScaleRevision>(scene).Single();if(r.PorchesPreserved)throw new InvalidOperationException("Porches already preserved");
            foreach(var h in r.Houses)PreservePorches(GameObject.Find(h.id),h.factor);r.PorchesPreserved=true;
            string folder="Assets/Game/Data/Phase9Veldrath/WorldScale/"+id;if(Directory.Exists(folder))throw new IOException("Preserve navigation revision");Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var nav=All<NavMeshSurface>(scene).Single();Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,folder+"/Navigation.asset");EditorUtility.SetDirty(r);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        static float OpaqueHeight(Sprite s){var rect=s.rect;var px=s.texture.GetPixels32();int lo=(int)rect.height,hi=-1;for(int y=0;y<(int)rect.height;y++)for(int x=0;x<(int)rect.width;x++)if(px[((int)rect.y+y)*s.texture.width+(int)rect.x+x].a>=128){lo=Mathf.Min(lo,y);hi=Mathf.Max(hi,y);}if(hi<lo)throw new InvalidDataException("Empty humanoid");return (hi-lo+1)/s.pixelsPerUnit;}
        static void ApplyWorldScale(string id)
        {
            var scene=Open();if(All<WorldScaleRevision>(scene).Any())throw new InvalidOperationException("Proportion correction already present; do not apply twice");
            AssetsFolder="Assets/Game/Data/Phase9Veldrath/WorldScale/"+id;if(Directory.Exists(AssetsFolder))throw new IOException("Fresh scale revision required");Directory.CreateDirectory(AssetsFolder+"/Meshes");AssetDatabase.Refresh();
            ground=All<VeldrathGround>(scene).Single();state=All<StudioEnvironmentIntegration>(scene).Single();var revision=state.gameObject.AddComponent<WorldScaleRevision>();
            var oldGrid=ground.RegionalSurface;var grid=Object.Instantiate(oldGrid);grid.name="WorldScaleGround";var net=Object.Instantiate(oldGrid.RiverTerrain);net.name="WorldScaleSharedRiver";grid.RiverTerrain=net;net.Invalidate();ground.RegionalSurface=grid;
            var profiles=new List<VeldrathRiverNetwork.Bridge>();var crossings=new List<WorldScaleRevision.Crossing>();
            var road=Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(m=>m.name=="PackedRoadEarth");
            if(road==null){var mesh=All<MeshRenderer>(scene).FirstOrDefault(r=>r.name.Contains("Road")&&r.sharedMaterial!=null&&!r.name.Contains("Bridge"));if(mesh==null)throw new InvalidDataException("Existing road material required");road=mesh.sharedMaterial;}
            for(int index=0;index<net.Bridges.Length;index++)
            {
                var b=net.Bridges[index];int first=-1,last=-1;
                for(int i=0;i<b.Left.Length;i++){var at=(b.Left[i]+b.Right[i])*.5f;if(net.Nearest(XZ(at),out _,out float distance)&&distance<net.WaterHalfWidth+1.6f){if(first<0)first=i;last=i;}}
                if(first<0||last-first<4)throw new InvalidDataException("Bridge must cover its real water crossing");first=Mathf.Max(0,first-1);last=Mathf.Min(b.Left.Length-1,last+1);
                // Keep the proven longitudinal support and height. Narrow only the passage;
                // its approaches flare back to the existing road footprint at both banks.
                for(int i=0;i<b.Left.Length;i++)
                {
                    var centre=(b.Left[i]+b.Right[i])*.5f;var half=(b.Left[i]-b.Right[i])*.5f;
                    float blend=i<first?Mathf.Clamp01(i/(float)Mathf.Max(1,first)):i>last?Mathf.Clamp01((b.Left.Length-1-i)/(float)Mathf.Max(1,b.Left.Length-1-last)):1;
                    float width=Mathf.Lerp(6,3.2f,blend);b.Left[i]=centre+half*(width/6);b.Right[i]=centre-half*(width/6);
                }
                var profile=new VeldrathRiverNetwork.Bridge{Id=b.Id,RoadId=b.RoadId,CentreXZ=b.CentreXZ,Width=3.2f,Left=b.Left.Skip(first).Take(last-first+1).ToArray(),Right=b.Right.Skip(first).Take(last-first+1).ToArray()};
                profile.Length=Enumerable.Range(1,profile.Left.Length-1).Sum(i=>Vector3.Distance((profile.Left[i]+profile.Right[i])*.5f,(profile.Left[i-1]+profile.Right[i-1])*.5f));profiles.Add(profile);
                crossings.Add(new WorldScaleRevision.Crossing{id=b.Id,previousLength=b.Length,visibleLength=profile.Length,previousWidth=6,walkWidth=3.2f,firstSection=first,lastSection=last});
                var old=GameObject.Find("VeldrathBridge_"+(index+1));var oldWood=old.GetComponent<MeshRenderer>().sharedMaterial;
                foreach(var c in old.GetComponentsInChildren<Collider>(true))if(c.gameObject!=old)c.enabled=false;
                var v=new List<Vector3>();var uv=new List<Vector2>();var middleTriangles=new List<int>();var bankTriangles=new List<int>();
                void Face(Vector3 a,Vector3 c,Vector3 d,Vector3 e,List<int> list){int n=v.Count;v.AddRange(new[]{a,c,d,e});uv.AddRange(new[]{XZ(a)/2.4f,XZ(c)/2.4f,XZ(d)/2.4f,XZ(e)/2.4f});list.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
                for(int i=1;i<b.Left.Length;i++)
                {
                    bool water=i>first&&i<=last;Face(b.Left[i-1],b.Left[i],b.Right[i],b.Right[i-1],water?middleTriangles:bankTriangles);
                    if(!water)foreach(var edge in new[]{b.Left,b.Right})
                    {var a=edge[i-1];var c=edge[i];grid.TrySample(XZ(a),out float ha);grid.TrySample(XZ(c),out float hc);Face(a,c,new Vector3(c.x,hc-.05f,c.z),new Vector3(a.x,ha-.05f,a.z),bankTriangles);}
                }
                var support=new Mesh{name=old.name+"_NarrowSupportAndBanks"};support.SetVertices(v);support.SetUVs(0,uv);support.subMeshCount=2;support.SetTriangles(middleTriangles,0);support.SetTriangles(bankTriangles,1);support.RecalculateNormals();support.RecalculateBounds();AssetDatabase.CreateAsset(support,AssetsFolder+"/Meshes/"+support.name+".asset");
                old.GetComponent<MeshFilter>().sharedMesh=support;old.GetComponent<MeshCollider>().sharedMesh=support;old.GetComponent<MeshRenderer>().sharedMaterials=new[]{oldWood,road};
                for(int i=1;i<profile.Left.Length;i+=4)foreach(var edge in new[]{profile.Left,profile.Right})
                {int k=Mathf.Min(i+3,edge.Length-1);var a=edge[i-1]+Vector3.up*.75f;var c=edge[k]+Vector3.up*.75f;var rail=new GameObject("ReviewedBridgeRailCollision");rail.transform.SetParent(old.transform,false);rail.transform.position=(a+c)*.5f;rail.transform.rotation=Quaternion.LookRotation(c-a);var box=rail.AddComponent<BoxCollider>();box.size=new Vector3(.12f,.8f,Vector3.Distance(a,c));rail.isStatic=true;}
            }
            // Existing original network assets remain untouched; all users of the ground
            // continue to read this one cloned shared profile, including collision tests.
            net.Invalidate();net.Validate();AssetDatabase.CreateAsset(net,AssetsFolder+"/RiverNetwork.asset");AssetDatabase.CreateAsset(grid,AssetsFolder+"/Ground.asset");EditorUtility.SetDirty(ground);
            var previousPlacements=state.Placements.Where(p=>p.Role!="Bridge").ToArray();foreach(var p in state.Placements.Where(p=>p.Role=="Bridge")){p.Root.name="PreviousScale_"+p.Root.name;p.Root.SetActive(false);}
            visuals=state.Presentation.transform;placed.Clear();oldRenderers.Clear();oldRendererStates.Clear();oldLods.Clear();oldLodStates.Clear();
            oldRenderers.AddRange(state.PreviousRenderers);oldRendererStates.AddRange(state.PreviousRendererEnabled);oldLods.AddRange(state.PreviousLods);oldLodStates.AddRange(state.PreviousLodEnabled);
            BuildFittedBridges(scene,profiles,.95f);state.Placements=placed.Concat(previousPlacements).ToArray();revision.Crossings=crossings.ToArray();
            var settlement=Resources.Load<VeldrathSettlementContent>("F9Settlements");var houses=new List<WorldScaleRevision.House>();
            foreach(var spec in settlement.Buildings)
            {
                var go=GameObject.Find(spec.Id);var b=BoundsOf(go);float factor=Mathf.Max(1,5.8f/b.size.y);if(factor>1.001f)foreach(Transform child in go.transform){var p=child.localPosition;p.y*=factor;child.localPosition=p;var s=child.localScale;s.y*=factor;child.localScale=s;}
                PreservePorches(go,factor);houses.Add(new WorldScaleRevision.House{id=spec.Id,beforeHeight=b.size.y,afterHeight=BoundsOf(go).size.y,factor=factor});
            }
            revision.Houses=houses.ToArray();revision.PorchesPreserved=true;
            var catalogue=Resources.Load<RegionalUrbanNpcCatalogue>("F9UrbanNpcCatalogue");foreach(var entry in catalogue.Entries){entry.TargetHeight*=1.2f;entry.Scale=entry.TargetHeight/OpaqueHeight(entry.Art.Frame(0,0));entry.PresentationOffset=new Vector3(1.3f,0,-1.35f);}catalogue.Validate();EditorUtility.SetDirty(catalogue);
            var life=Resources.Load<UrbanLifeDefinition>("F9CitySliceLife");foreach(var resident in life.Residents)resident.Scale*=1.23f;life.Validate();EditorUtility.SetDirty(life);
            var canonical=Resources.Load<CanonicalVeldrathContent>("F7CanonicalContent");canonical.ExplorerVisualScale=2.05f/OpaqueHeight(canonical.Explorer.Frame(0,0));EditorUtility.SetDirty(canonical);
            var apothecary=Resources.Load<VeldrathApothecaryDefinition>("F9Apothecary");apothecary.VisualScale=2.0f/OpaqueHeight(apothecary.Art.Frame(0,0));EditorUtility.SetDirty(apothecary);
            var nav=All<NavMeshSurface>(scene).Single();Physics.SyncTransforms();nav.RemoveData();nav.navMeshData=null;nav.BuildNavMesh();AssetDatabase.CreateAsset(nav.navMeshData,AssetsFolder+"/Navigation.asset");
            EditorUtility.SetDirty(state);EditorUtility.SetDirty(revision);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
            Directory.CreateDirectory(ScaleDoc);File.WriteAllText(ScaleDoc+"/"+id+".json",JsonUtility.ToJson(revision,true));WritePlacementReceipt(id,state);
        }
    }
}
