using System;
using System.IO;
using System.Linq;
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
        [Serializable]sealed class RestHeight{public Vector3 position;public float aboveGround;public string surface;}
        [Serializable]sealed class RestReceipt{public bool success;public RestHeight[] before,after;public int movedTrees;}
        static void ClearRest(string id)
        {
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.Reference,OpenSceneMode.Single);var entry=Object.FindObjectsByType<FirstLamentEntrancePresentation>().Single(p=>p.Exterior);var ground=Object.FindAnyObjectByType<VeldrathGround>();
            if(entry.transform.Find("RoadFacingRestClearance_v001")!=null)throw new IOException("Rest clearance already applied");var center=entry.transform.position+new Vector3(-6,0,-5);
            RestHeight[] Heights()
            {
                Physics.SyncTransforms();return new[]{new Vector2(-6,-5),new Vector2(-6,-6),new Vector2(-8.4f,-6.7f)}.Select(offset=>{var p=ground.At(XZ(entry.transform.position)+offset);var hits=Physics.RaycastAll(p+Vector3.up*18,Vector3.down,20,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>h.collider.transform.IsChildOf(entry.transform)).OrderByDescending(h=>h.point.y).ToArray();return new RestHeight{position=p,aboveGround=hits.Length==0?0:hits[0].point.y-p.y,surface=hits.Length==0?"none":hits[0].collider.name};}).ToArray();
            }
            var before=Heights();var mound=entry.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="GroundJoinedWoodedMound");
            foreach(var mesh in new[]{mound.sharedMesh}.Concat(entry.GetComponentsInChildren<MeshCollider>().Where(c=>c.name=="MoundSurfaceProxy").Select(c=>c.sharedMesh)).Distinct())
            {
                var verts=mesh.vertices;for(int i=0;i<verts.Length;i++){var p=mound.transform.TransformPoint(verts[i]);float d=Vector2.Distance(XZ(p),XZ(center));float blend=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.8f,6.2f,d));p.y=Mathf.Lerp(p.y,ground.At(XZ(p)).y-.035f,blend);verts[i]=mound.transform.InverseTransformPoint(p);}mesh.vertices=verts;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            }
            var filters=entry.GetComponentsInChildren<MeshFilter>();var rockPairs=entry.GetComponentsInChildren<MeshCollider>().Where(c=>!c.sharedMesh.isReadable).Select(c=>new{Collider=c,Filter=filters.FirstOrDefault(f=>f.sharedMesh==c.sharedMesh&&Vector3.Distance(f.transform.position,c.transform.position)<.02f)}).ToArray();
            var bank=entry.Architecture.transform.Find("RockAndRootBankRight");if(bank!=null)bank.position=ground.At(XZ(entry.transform.position+new Vector3(-7,0,9)))-Vector3.up*.25f;
            foreach(var pair in rockPairs){if(pair.Filter==null)throw new IOException("Preserve rock visual/proxy alignment");pair.Collider.transform.SetPositionAndRotation(pair.Filter.transform.position,pair.Filter.transform.rotation);pair.Collider.transform.localScale=pair.Filter.transform.lossyScale;}
            int moved=0;foreach(var c in entry.GetComponentsInChildren<CapsuleCollider>().Where(c=>Vector2.Distance(XZ(c.transform.position),XZ(center))<3.4f))
            {
                var tree=entry.Architecture.GetComponentsInChildren<VeldrathPlantView>().OrderBy(t=>Vector2.Distance(XZ(t.transform.position),XZ(c.transform.position))).FirstOrDefault();if(tree==null||Vector2.Distance(XZ(tree.transform.position),XZ(c.transform.position))>.1f)throw new IOException("Tree proxy must retain its sprite");var d=XZ(c.transform.position)-XZ(center);if(d.sqrMagnitude<.01f)d=Vector2.left;var at=ground.At(XZ(center)+d.normalized*4.3f);tree.transform.position=at;c.transform.position=at;moved++;
            }
            foreach(var c in entry.GetComponentsInChildren<MeshCollider>()){var mesh=c.sharedMesh;c.sharedMesh=null;c.sharedMesh=mesh;}
            var after=Heights();if(after.Any(h=>h.aboveGround>.2f))throw new IOException("Rest terrain remains covered: "+JsonUtility.ToJson(new RestReceipt{before=before,after=after}));
            new GameObject("RoadFacingRestClearance_v001").transform.SetParent(entry.transform,false);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Runs/"+id+".json",JsonUtility.ToJson(new RestReceipt{success=true,before=before,after=after,movedTrees=moved},true));
        }
    }
}
