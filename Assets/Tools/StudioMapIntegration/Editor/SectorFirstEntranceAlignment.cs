using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Edrath.Core;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.StudioMap.Editor
{
    public static partial class SectorGroundAuthor
    {
        [Serializable]sealed class FirstAlignmentReceipt
        {public bool success,outsidePhysicsPreserved;public float beforeYaw,afterYaw;public int colliderCount,derivedMeshes,removedNewUnderstory;public Vector3[] walk;}
        static void AlignFirst(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);
            var entry=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);if(entry.transform.Find("RoadFacingAlignment_v001")!=null)throw new IOException("Alignment already applied");
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var sector=Object.FindObjectsByType<DungeonExteriorSector>().Single(s=>s.DungeonIndex==0);var finish=Object.FindAnyObjectByType<VeldrathLandscapeFinish>();
            var outside=Object.FindObjectsByType<Collider>().Where(c=>!c.transform.IsChildOf(entry.transform)).ToDictionary(c=>c,c=>EditorJsonUtility.ToJson(c));
            var oldPositions=entry.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>t.position);
            var oldMatrices=entry.GetComponentsInChildren<Transform>(true).ToDictionary(t=>t,t=>t.localToWorldMatrix);
            float before=entry.transform.eulerAngles.y;entry.transform.rotation=Quaternion.LookRotation(Vector3.right);
            float Delta(Transform t){var beforeAt=oldPositions[t];var afterAt=t.position;return ground.At(XZ(afterAt)).y-ground.At(XZ(beforeAt)).y;}
            // Shared source meshes stay intact. Derive terrain-fitted instance meshes for this orientation.
            var derived=new Dictionary<(Mesh,Matrix4x4),Mesh>();int serial=0;
            Mesh Fit(Mesh source,Transform t)
            {
                var key=(source,oldMatrices[t]);if(derived.TryGetValue(key,out var found))return found;
                var mesh=Object.Instantiate(source);var vertices=source.vertices;
                for(int i=0;i<vertices.Length;i++){var old=oldMatrices[t].MultiplyPoint3x4(vertices[i]);var now=t.TransformPoint(vertices[i]);now.y+=ground.At(XZ(now)).y-ground.At(XZ(old)).y;vertices[i]=t.InverseTransformPoint(now);}
                mesh.name="D1RoadFacing_"+source.name;mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Art+"/D1Facing_"+(serial++)+".asset");derived.Add(key,mesh);return mesh;
            }
            foreach(var filter in entry.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh.isReadable&&AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith("Assets/Game/Art/Phase9FirstLament"))filter.sharedMesh=Fit(filter.sharedMesh,filter.transform);
            foreach(var collider in entry.GetComponentsInChildren<MeshCollider>())if(collider.sharedMesh.isReadable&&AssetDatabase.GetAssetPath(collider.sharedMesh).StartsWith("Assets/Game/Art/Phase9FirstLament"))collider.sharedMesh=Fit(collider.sharedMesh,collider.transform);
            foreach(string name in new[]{"ThresholdWoodland","NaturalGroundCover"}){var parent=entry.Architecture.transform.Find(name);if(parent!=null)foreach(Transform child in parent)child.position+=Vector3.up*Delta(child);}
            foreach(var c in entry.GetComponentsInChildren<Collider>().Where(c=>!(c is MeshCollider)))c.transform.position+=Vector3.up*Delta(c.transform);
            foreach(string name in new[]{"RockAndRootBankLeft","RockAndRootBankRight"}){var bank=entry.Architecture.transform.Find(name);if(bank!=null)bank.position+=Vector3.up*Delta(bank);}
            // Imported rock meshes have non-readable source buffers; move their existing proxy with the visual.
            foreach(var c in entry.GetComponentsInChildren<MeshCollider>().Where(c=>!c.sharedMesh.isReadable))
            {var match=entry.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.sharedMesh==c.sharedMesh&&Vector3.Distance(oldPositions[f.transform],oldPositions[c.transform])<.02f);if(match==null)throw new IOException("Rock proxy lost its visual owner");c.transform.SetPositionAndRotation(match.transform.position,match.transform.rotation);c.transform.localScale=match.transform.lossyScale;}
            var loops=finish.Loops.Where(l=>l.Dungeon==0).ToArray();int keep=loops.SelectMany(l=>new[]{l.Points[0],l.Points.Last()}).Max(p=>Array.FindIndex(sector.WalkPoints,v=>Vector3.Distance(v,p)<.02f));if(keep<0)throw new IOException("Keep existing scenic path joins");
            var walk=sector.WalkPoints.Take(keep+1).ToList();var portal=sector.transform.position;
            foreach(var goal in new[]{portal+Vector3.right*10,portal+Vector3.right*7,portal+Vector3.right*2.5f})
            {var from=walk.Last();int count=Mathf.CeilToInt(Vector2.Distance(XZ(from),XZ(goal))/1.25f);for(int n=1;n<=count;n++)walk.Add(ground.At(XZ(Vector3.Lerp(from,goal,n/(float)count))));}
            sector.WalkPoints=walk.ToArray();var track=sector.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="CurvedApproachToSouthThreshold");int oldTriangles=track.sharedMesh.triangles.Length/3;
            var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();float distance=0;
            for(int i=0;i<walk.Count;i++){if(i>0)distance+=Vector3.Distance(walk[i],walk[i-1]);var d=Vector3.ProjectOnPlane(walk[Mathf.Min(walk.Count-1,i+1)]-walk[Mathf.Max(0,i-1)],Vector3.up).normalized;var side=Vector3.Cross(Vector3.up,d);for(int j=0;j<2;j++){var p=ground.At(XZ(walk[i]+side*(j==0?-2.15f:2.15f)))+Vector3.up*.045f;verts.Add(track.transform.InverseTransformPoint(p));uv.Add(new Vector2(j,distance/6));}if(i>0){int a=(i-1)*2,b=i*2;tris.AddRange(new[]{a,b,a+1,a+1,b,b+1});}}
            var meshTrack=new Mesh{name="D1_RoadFacingApproach"};meshTrack.SetVertices(verts);meshTrack.SetUVs(0,uv);meshTrack.SetTriangles(tris,0);meshTrack.RecalculateNormals();meshTrack.RecalculateBounds();AssetDatabase.CreateAsset(meshTrack,Art+"/D1_RoadFacingApproach.asset");track.sharedMesh=meshTrack;sector.SourceTriangles+=tris.Count/3-oldTriangles;
            // Refit only D1's new floor rectangle and its mask to the new approach; D2-4 are untouched.
            float width=sector.Width*.9f,length=sector.ApproachLength*1.38f;var outward=Outward(sector);var right=Vector3.Cross(Vector3.up,outward);var center=portal+outward*sector.ApproachLength*.38f;
            var floor=GameObject.Find(RootName).GetComponentsInChildren<MeshFilter>().Single(f=>f.name.StartsWith("D1_"));var floorMesh=floor.sharedMesh;var floorUV=floorMesh.uv;var floorVertices=floorMesh.vertices;for(int i=0;i<floorVertices.Length;i++){var p=center+right*((floorUV[i].x-.5f)*width)+outward*((floorUV[i].y-.5f)*length);floorVertices[i]=ground.At(XZ(p))+Vector3.up*.055f;}floorMesh.vertices=floorVertices;floorMesh.RecalculateNormals();floorMesh.RecalculateBounds();EditorUtility.SetDirty(floorMesh);Paint(0,center,right,outward,width,length,ground,Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads"));
            int removed=0;foreach(var draw in finish.GetComponentsInChildren<VeldrathGrassBatch>().Where(d=>d.name!="BillboardCanopy"))foreach(var batch in draw.Batches){var prior=batch.Matrices;batch.Matrices=prior.Where(m=>!Enumerable.Range(1,walk.Count-1).Any(i=>SegmentDistance(XZ((Vector3)m.GetColumn(3)),XZ(walk[i-1]),XZ(walk[i]))<2.9f)).ToArray();removed+=prior.Length-batch.Matrices.Length;}finish.GroundcoverInstances-=removed;
            Physics.SyncTransforms();bool preserved=outside.All(p=>p.Key!=null&&EditorJsonUtility.ToJson(p.Key)==p.Value);if(!preserved||entry.GetComponentsInChildren<Collider>().Length!=19)throw new IOException("Unrelated physics changed");
            new GameObject("RoadFacingAlignment_v001").transform.SetParent(entry.transform,false);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new FirstAlignmentReceipt{success=true,outsidePhysicsPreserved=preserved,beforeYaw=before,afterYaw=entry.transform.eulerAngles.y,colliderCount=19,derivedMeshes=derived.Count,removedNewUnderstory=removed,walk=walk.ToArray()},true));
        }
    }
}
