using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Edrath.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Prologue.Editor
{
    public static class PrologueInteractionAuthoring
    {
        const string Root="Assets/Game/Prologue";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        static Transform Find(GameObject model,string name)=>model.GetComponentsInChildren<Transform>().Single(t=>t.name==name);
        public static void Install()
        {
            try
            {
                const string path="Assets/Scenes/Prologue_ForbiddenRuins.unity";
                File.Copy(path,Evidence+"/Interactions/Before/Ruins-before-interactions.unity",false);
                var scene=EditorSceneManager.OpenScene(path);var model=GameObject.Find("Ruinas prohibidas · Siete zonas");
                var leaf=Find(model,"PrologueGateLeaf");var weight=Find(model,"PrologueCounterweight");var crank=Find(model,"PrologueMechanismHandle");var relic=Find(model,"PrologueFragmentAnchor");
                var material=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/ForbiddenRuins/Materials/Origin_RuinBronze.mat");
                File.Copy(AssetDatabase.GetAssetPath(material),Evidence+"/Interactions/Before/Bronze-before-interaction-highlight.mat",false);material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.008f,.012f,.009f));EditorUtility.SetDirty(material);
                foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)if(slots[i]!=null){var own=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/ForbiddenRuins/Materials/"+slots[i].name+".mat");if(own==null)throw new Exception("Unmapped detail material "+slots[i].name);slots[i]=own;}
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    bool dynamic=renderer.transform.IsChildOf(leaf)||renderer.transform.IsChildOf(weight)||renderer.transform.IsChildOf(crank)||renderer.transform.IsChildOf(relic);
                    var collision=renderer.GetComponent<MeshCollider>();
                    if(dynamic){if(collision!=null)UnityEngine.Object.DestroyImmediate(collision);continue;}
                    if(collision==null)collision=renderer.gameObject.AddComponent<MeshCollider>();collision.sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;PrefabUtility.RecordPrefabInstancePropertyModifications(collision);
                }
                var binding=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();
                if(binding.GetComponent<PrologueInteractionDirector>()!=null)throw new Exception("Keep the existing interaction composition");
                var blocker=new GameObject("Contrapeso · Colisión de la puerta").AddComponent<BoxCollider>();
                var gateAnchor=Find(model,"PrologueGateFrame");var direction=(Find(model,"GateDirection").position-gateAnchor.position).normalized;
                blocker.transform.SetPositionAndRotation(gateAnchor.position+Vector3.up*1.6f,Quaternion.LookRotation(Vector3.ProjectOnPlane(direction,Vector3.up)));blocker.size=new Vector3(7.3f,3.2f,.7f);
                var gate=new GameObject("Puerta antigua · Control mecánico").AddComponent<PrologueMechanicalGate>();gate.Configure(leaf,weight,crank,blocker);
                var director=binding.gameObject.AddComponent<PrologueInteractionDirector>();var nodes=new List<PrologueInteractable>();
                for(int i=0;i<7;i++)
                {
                    var plate=Find(model,"PrologueInscription_"+i);var accent=plate.GetComponentsInChildren<MeshRenderer>().Single(r=>r.sharedMaterials.Any(m=>m.name=="Origin_RuinBronze"));
                    var target=plate.gameObject.AddComponent<PrologueInteractable>();target.Configure(director,Find(model,"UseInscription_"+i),Find(model,"ApproachInscription_"+i),accent,PrologueInteractionKind.Inscription,i);nodes.Add(target);
                }
                var mechanism=crank.gameObject.AddComponent<PrologueInteractable>();mechanism.Configure(director,Find(model,"UseMechanism"),Find(model,"ApproachMechanism"),crank.GetComponentInChildren<MeshRenderer>(),PrologueInteractionKind.Mechanism,0);nodes.Add(mechanism);
                director.Configure(binding,gate,nodes.ToArray());binding.gameObject.AddComponent<ProloguePromptView>().Configure(director);
                var spots=UnityEngine.Object.FindObjectsByType<Light>().Where(l=>l.type==LightType.Spot).ToArray();binding.gameObject.AddComponent<PrologueRoomLighting>().Configure(binding.View,spots);
                var relicLight=GameObject.Find("Resonancia visual del Fragmento").GetComponent<Light>();relicLight.transform.position=relic.position+Vector3.up*.65f;
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                // The query represents the traversable architecture with its dynamic gate open.
                var actor=binding.Player;var bounds=new Bounds(model.transform.position,Vector3.one);foreach(var renderer in model.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);bounds.Expand(4);Physics.SyncTransforms();
                var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=actor.Settings.Radius+.08f;settings.agentHeight=actor.Settings.Height;settings.agentClimb=actor.Settings.StepHeight;settings.agentSlope=actor.Settings.SlopeLimit;settings.overrideVoxelSize=true;settings.voxelSize=actor.Settings.Radius/3;settings.overrideTileSize=true;settings.tileSize=128;
                var sources=new List<NavMeshBuildSource>();var markup=new List<NavMeshBuildMarkup>{new NavMeshBuildMarkup{root=blocker.transform,ignoreFromBuild=true}};
                NavMeshBuilder.CollectSources(bounds,actor.Settings.GroundLayers,NavMeshCollectGeometry.PhysicsColliders,0,markup,sources);
                var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new Exception("Interaction geometry query failed");
                const string query=Root+"/Editor/Generated/RuinsAcceptanceQuery_v005.asset";AssetDatabase.CreateAsset(data,query);AssetDatabase.SaveAssets();
                string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Root+"/Models/ForbiddenRuins/ForbiddenRuins.fbx"))).Replace("-","").ToLowerInvariant();
                File.Copy(Evidence+"/RuinsNavigationQuery.json",Evidence+"/Interactions/Before/RuinsNavigationQuery-before-interactions.json",false);
                File.WriteAllText(Evidence+"/RuinsNavigationQuery.json",JsonUtility.ToJson(new Query{modelSha256=hash,assetPath=query,editorQueryOnly=true,dynamicGateExcluded=true},true));
                var nav=NavMesh.AddNavMeshData(data);
                try
                {
                    var anchors=model.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).Select(t=>t.position).ToList();anchors.Add(Find(model,"ApproachFragment").position);
                    for(int i=1;i<anchors.Count;i++)AssertPath(anchors[i-1],anchors[i],i);
                    AssertPath(Find(model,"WalkPoint_14").position,Find(model,"ApproachMechanism").position,100);
                }
                finally{nav.Remove();}
                // Integrate the previously authored well without changing village control.
                const string village="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(village,Evidence+"/Interactions/Before/Village-before-well.unity",false);
                scene=EditorSceneManager.OpenScene(village);var floor=GameObject.Find("Relieve continuo de la aldea").GetComponent<MeshCollider>();
                if(!floor.Raycast(new Ray(new Vector3(0,60,1),Vector3.down),out var support,100))throw new Exception("Well support missing");
                var well=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Models/VillageWell/VillageWell.fbx"));well.name="Pozo comunitario · Piedra y roble";well.transform.position=support.point-Vector3.up*.025f;PrefabUtility.RecordPrefabInstancePropertyModifications(well.transform);
                Directory.CreateDirectory(Root+"/Models/VillageWell/Materials");AssetDatabase.Refresh();var cache=new Dictionary<string,Material>();
                foreach(var renderer in well.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)
                    {
                        var source=slots[i];if(!cache.TryGetValue(source.name,out var own))
                        {
                            own=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=source.name};own.SetColor("_BaseColor",source.GetColor("_Color").linear);own.SetFloat("_Smoothness",.18f);
                            if(source.name.Contains("Stone")){own.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Environment/Textures/OriginLimestone_v001.png"));own.SetColor("_BaseColor",new Color(.65f,.64f,.57f));}
                            if(source.name.Contains("Oak")){own.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Environment/Textures/OriginOak_v001.png"));own.SetColor("_BaseColor",new Color(.7f,.6f,.49f));}
                            if(source.name.Contains("Water")){own.SetFloat("_Smoothness",.85f);own.SetFloat("_Metallic",.3f);}
                            AssetDatabase.CreateAsset(own,Root+"/Models/VillageWell/Materials/"+source.name+".mat");cache.Add(source.name,own);
                        }
                        slots[i]=own;
                    }
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/InteractionsInstallation.json","{\"inscriptions\":7,\"mechanisms\":1,\"dynamicGates\":1,\"altarStepsReachable\":true,\"wellIntegrated\":true,\"fullPrologueComplete\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/InteractionsInstallationFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static void AssertPath(Vector3 a,Vector3 b,int index)
        {
            if(!NavMesh.SamplePosition(a,out var from,2,NavMesh.AllAreas)||!NavMesh.SamplePosition(b,out var goal,2,NavMesh.AllAreas))throw new Exception("Unmapped interaction approach "+index);
            var route=new NavMeshPath();NavMesh.CalculatePath(from.position,goal.position,NavMesh.AllAreas,route);if(route.status!=NavMeshPathStatus.PathComplete)throw new Exception("Interaction geometry disconnected at "+index);
        }
        [Serializable]sealed class Query{public string modelSha256,assetPath;public bool editorQueryOnly,dynamicGateExcluded;}
    }
}
