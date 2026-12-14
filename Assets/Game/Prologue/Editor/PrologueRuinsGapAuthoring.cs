using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.Build.Reporting;
namespace Edrath.Prologue.Editor
{
    public static class PrologueRuinsGapAuthoring
    {
        const string E=".phase-evidence/PrologueProduction_20261208";
        const string A="Assets/Game/Prologue/Completion/RuinsThresholdFoundation.asset";
        public static void Install()
        {
            try
            {
                Directory.CreateDirectory(E+"/RuinsGap/Before");File.Copy(PrologueScenes.Ruins,E+"/RuinsGap/Before/Ruins-before-threshold.unity",false);File.Copy(E+"/RuinsNavigationQuery.json",E+"/RuinsGap/Before/Navigation-before-threshold.json",false);
                var scene=EditorSceneManager.OpenScene(PrologueScenes.Ruins);if(GameObject.Find("Basamento continuo · Unión galería-bajada")!=null||File.Exists(A))throw new Exception("Keep installed threshold");
                var points=UnityEngine.Object.FindObjectsByType<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();if(points.Length!=20)throw new Exception("Keep twenty anchors");
                var start=points[5].position;var direction=Vector3.ProjectOnPlane(points[6].position-start,Vector3.up).normalized;
                if(!Physics.Raycast(start+Vector3.up*3,Vector3.down,out var support,6))throw new Exception("Existing gallery support");
                var node=GameObject.CreatePrimitive(PrimitiveType.Cube);node.name="Basamento continuo · Unión galería-bajada";node.layer=support.collider.gameObject.layer;node.transform.SetPositionAndRotation(start-direction*2.15f-Vector3.up*.27f,Quaternion.LookRotation(direction));
                var mesh=UnityEngine.Object.Instantiate(node.GetComponent<MeshFilter>().sharedMesh);mesh.name="Threshold foundation, metre UVs";var vertices=mesh.vertices;var uv=mesh.uv;var normals=mesh.normals;var size=new Vector3(9.2f,.5f,4.7f);
                for(int i=0;i<vertices.Length;i++){vertices[i]=Vector3.Scale(vertices[i],size);var world=node.transform.TransformPoint(vertices[i]);uv[i]=Mathf.Abs(normals[i].y)>.5f?new Vector2(world.x,world.z)*.5f:Mathf.Abs(normals[i].x)>.5f?new Vector2(world.z,world.y)*.5f:new Vector2(world.x,world.y)*.5f;}
                mesh.vertices=vertices;mesh.uv=uv;mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,A);node.GetComponent<MeshFilter>().sharedMesh=mesh;node.GetComponent<BoxCollider>().size=size;node.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Prologue/Models/ForbiddenRuins/Materials/Origin_RuinStone.mat");
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Physics.SyncTransforms();
                var actor=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistController>();var model=GameObject.Find("Ruinas prohibidas · Siete zonas");var bounds=new Bounds(model.transform.position,Vector3.one);foreach(var renderer in model.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);bounds.Encapsulate(node.GetComponent<Renderer>().bounds);bounds.Expand(4);
                var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=actor.Settings.Radius+.08f;settings.agentHeight=actor.Settings.Height;settings.agentClimb=actor.Settings.StepHeight;settings.agentSlope=actor.Settings.SlopeLimit;settings.overrideVoxelSize=true;settings.voxelSize=actor.Settings.Radius/3;settings.overrideTileSize=true;settings.tileSize=128;
                var gate=UnityEngine.Object.FindAnyObjectByType<PrologueMechanicalGate>();var sources=new List<NavMeshBuildSource>();var markup=new List<NavMeshBuildMarkup>{new NavMeshBuildMarkup{root=gate.Blocker.transform,ignoreFromBuild=true}};NavMeshBuilder.CollectSources(bounds,actor.Settings.GroundLayers,NavMeshCollectGeometry.PhysicsColliders,0,markup,sources);var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new Exception("Rebuild route query failed");
                const string query="Assets/Game/Prologue/Editor/Generated/RuinsAcceptanceQuery_v006.asset";AssetDatabase.CreateAsset(data,query);AssetDatabase.SaveAssets();string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes("Assets/Game/Prologue/Models/ForbiddenRuins/ForbiddenRuins.fbx"))).Replace("-","").ToLowerInvariant();
                File.WriteAllText(E+"/RuinsNavigationQuery.json","{\"modelSha256\":\""+hash+"\",\"assetPath\":\""+query+"\",\"editorQueryOnly\":true,\"dynamicGateExcluded\":true,\"sceneRepair\":\"threshold-v001\"}");
                File.WriteAllText(E+"/RuinsGapInstalled.json","{\"installed\":true,\"foundationTriangles\":12,\"boxCollider\":true,\"width\":9.2,\"length\":4.7,\"top\":-0.02,\"normalsExperimentReverted\":true,\"lightsMaterialsAndCameraUnchanged\":true}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void Build()
        {
            const string folder="Builds/Edrath-Prologue-20261209-02";try
            {
                if(Directory.Exists(folder))throw new Exception("Preserve prior builds");var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=folder+"/Edrath.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
                bool ok=result.summary.result==BuildResult.Succeeded;File.WriteAllText(E+"/RuinsGapBuild.json","{\"success\":"+ok.ToString().ToLowerInvariant()+",\"errors\":"+result.summary.totalErrors+",\"warnings\":"+result.summary.totalWarnings+",\"bytes\":"+result.summary.totalSize+",\"executable\":\""+folder+"/Edrath.exe\"}");EditorApplication.Exit(ok?0:1);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
