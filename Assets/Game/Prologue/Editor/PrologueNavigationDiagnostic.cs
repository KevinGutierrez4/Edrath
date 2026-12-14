using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Prologue.Editor
{
    public static class PrologueNavigationDiagnostic
    {
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        [Serializable]sealed class QueryRef{public string assetPath;}
        [Serializable]sealed class Route{public int index;public Vector3 from,goal;public string status;public Vector3[] corners;}
        [Serializable]sealed class Receipt{public Route[] routes;public bool sceneSaved;}
        public static void Inspect()
        {
            NavMeshDataInstance instance=default;
            try
            {
                EditorSceneManager.OpenScene("Assets/Scenes/Prologue_ForbiddenRuins.unity");Physics.SyncTransforms();
                var reference=JsonUtility.FromJson<QueryRef>(File.ReadAllText(Evidence+"/RuinsNavigationQuery.json"));instance=NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(reference.assetPath));
                var points=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).Select(t=>t.position).ToArray();
                var routes=new List<Route>();
                for(int i=1;i<points.Length;i++)
                {
                    if(!NavMesh.SamplePosition(points[i-1],out var from,2,NavMesh.AllAreas)||!NavMesh.SamplePosition(points[i],out var goal,2,NavMesh.AllAreas))continue;
                    var path=new NavMeshPath();NavMesh.CalculatePath(from.position,goal.position,NavMesh.AllAreas,path);routes.Add(new Route{index=i,from=from.position,goal=goal.position,status=path.status.ToString(),corners=path.corners});
                }
                var triangulation=NavMesh.CalculateTriangulation();var indices=new List<int>();
                for(int i=0;i<triangulation.indices.Length;i+=3)
                {bool floor=true;for(int j=0;j<3;j++){float y=triangulation.vertices[triangulation.indices[i+j]].y;floor&=y>-5&&y<2;}if(floor)indices.AddRange(new[]{triangulation.indices[i],triangulation.indices[i+1],triangulation.indices[i+2]});}
                foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>())renderer.enabled=false;
                var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=triangulation.vertices;mesh.triangles=indices.ToArray();mesh.RecalculateNormals();
                var go=new GameObject("Diagnostic query surface");go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=Material(new Color(.08f,.28f,.36f));
                for(int i=0;i<points.Length;i++)
                {
                    var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.transform.position=points[i]+Vector3.up*.5f;sphere.transform.localScale=Vector3.one*.75f;sphere.GetComponent<MeshRenderer>().sharedMaterial=Material(i==13?Color.red:Color.yellow);
                }
                foreach(var route in routes)
                {
                    var line=new GameObject("Route "+route.index).AddComponent<LineRenderer>();line.positionCount=route.corners.Length;line.SetPositions(route.corners.Select(p=>p+Vector3.up*.2f).ToArray());line.startWidth=line.endWidth=.15f;line.sharedMaterial=Material(route.status=="PathComplete"?Color.green:Color.red);
                }
                RenderSettings.fog=false;var camera=UnityEngine.Object.FindAnyObjectByType<Camera>();camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled=false;
                camera.transform.SetPositionAndRotation(new Vector3(-8,65,-97),Quaternion.Euler(90,0,0));camera.orthographic=true;camera.orthographicSize=27;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                var target=new RenderTexture(1280,1280,24);camera.targetTexture=target;camera.Render();var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1280,1280,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,1280),0,0);image.Apply();File.WriteAllBytes(Evidence+"/NavigationDiagnostic.png",image.EncodeToPNG());RenderTexture.active=prior;camera.targetTexture=null;target.Release();
                File.WriteAllText(Evidence+"/NavigationDiagnostic.json",JsonUtility.ToJson(new Receipt{routes=routes.ToArray(),sceneSaved=false},true));instance.Remove();EditorApplication.Exit(0);
            }
            catch(Exception error){if(instance.valid)instance.Remove();Debug.LogException(error);File.WriteAllText(Evidence+"/NavigationDiagnosticFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static Material Material(Color color){var result=new Material(Shader.Find("Universal Render Pipeline/Unlit"));result.SetColor("_BaseColor",color);result.SetFloat("_Cull",0);return result;}
    }
}
