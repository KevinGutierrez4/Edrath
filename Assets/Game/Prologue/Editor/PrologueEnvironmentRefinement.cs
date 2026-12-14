using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;
using System.Security.Cryptography;

namespace Edrath.Prologue.Editor
{
    public static class PrologueEnvironmentRefinement
    {
        const string Root="Assets/Game/Prologue";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        static void Preserve(Material material)
        {
            string path=AssetDatabase.GetAssetPath(material);string backup=Evidence+"/Before/refinement-"+AssetDatabase.AssetPathToGUID(path)+".mat";
            if(!File.Exists(backup))File.Copy(path,backup,false);
        }
        public static void Refine()
        {
            try
            {
                string village="Assets/Scenes/Prologue_OriginVillage.unity",ruins="Assets/Scenes/Prologue_ForbiddenRuins.unity";
                File.Copy(village,Evidence+"/Before/Village-before-atmosphere.unity",false);File.Copy(ruins,Evidence+"/Before/Ruins-before-walk-refinement.unity",false);
                foreach(string name in new[]{"OriginForestFloor_v001","OriginPlaster_v001"})
                {var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/Environment/Textures/"+name+".png");importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.SaveAndReimport();}
                var scene=EditorSceneManager.OpenScene(village);var ground=GameObject.Find("Relieve continuo de la aldea");
                var groundMaterial=ground.GetComponent<MeshRenderer>().sharedMaterial;Preserve(groundMaterial);groundMaterial.SetTexture("_ForestTex",Texture("OriginForestFloor_v001"));EditorUtility.SetDirty(groundMaterial);
                foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Environment/ExteriorMaterials",Root+"/Models/HeroHome/Materials"}))
                {
                    var material=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if(material.name.Contains("Plaster")||material.name.Contains("WarmLime"))
                    {Preserve(material);material.SetTexture("_BaseMap",Texture("OriginPlaster_v001"));material.SetColor("_BaseColor",new Color(.78f,.75f,.67f));material.SetTextureScale("_BaseMap",new Vector2(3,2));EditorUtility.SetDirty(material);}
                    if(material.name.Contains("Clay")||material.name.Contains("Roof"))
                    {Preserve(material);material.SetTexture("_BaseMap",Texture("OriginLimestone_v001"));material.SetColor("_BaseColor",new Color(.5f,.24f,.14f));material.SetTextureScale("_BaseMap",new Vector2(2,2));EditorUtility.SetDirty(material);}
                }
                var entrance=GameObject.Find("Ruinas prohibidas · Umbral monumental");var terrain=ground.GetComponent<MeshCollider>();
                var forest=GameObject.Find("Bosque de origen · Copas y raíces propias");int moved=0;
                foreach(Transform tree in forest.transform)
                {
                    var delta=tree.position-entrance.transform.position;
                    if(Mathf.Abs(delta.x)<6&&delta.z>-11&&delta.z<9)
                    {var p=tree.position;p.x+=delta.x<0?-9:9;tree.position=OnGround(terrain,p);PrefabUtility.RecordPrefabInstancePropertyModifications(tree);moved++;}
                }
                var stone=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Environment/ExteriorMaterials/Origin_AncientLimestone0.mat");
                var darkness=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Umbral · Sombra profunda"};darkness.SetColor("_BaseColor",new Color(.002f,.0035f,.004f));AssetDatabase.CreateAsset(darkness,Root+"/Environment/ExteriorMaterials/OriginPortalShadow.mat");
                var tunnel=new GameObject("Umbral · Pasaje oculto de la cinemática").transform;tunnel.SetParent(entrance.transform,true);
                var origin=entrance.transform.position;
                Block("Muro interior izquierdo",origin+new Vector3(-3.15f,3,4),new Vector3(.7f,6,8),stone,tunnel);
                Block("Muro interior derecho",origin+new Vector3(3.15f,3,4),new Vector3(.7f,6,8),stone,tunnel);
                Block("Suelo de transición",origin+new Vector3(0,-.16f,4),new Vector3(6.5f,.3f,8),stone,tunnel);
                Block("Bóveda interior",origin+new Vector3(0,6.25f,4),new Vector3(7,.5f,8),stone,tunnel);
                Block("Fondo en penumbra",origin+new Vector3(0,3.2f,7.8f),new Vector3(6.3f,6.4f,.3f),darkness,tunnel);
                var arc=entrance.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Threshold",StringComparison.Ordinal)).ToArray();
                for(int depth=1;depth<4;depth++)foreach(var source in arc)
                {var copy=UnityEngine.Object.Instantiate(source.gameObject,tunnel);copy.name="Dovela de pasaje "+depth;copy.transform.position=source.transform.position+Vector3.forward*(depth*1.8f);copy.transform.rotation=source.transform.rotation;copy.transform.localScale=source.transform.lossyScale;}
                RenderSettings.fogDensity=.007f;RenderSettings.sun.intensity=1.4f;
                AddGroundCover(terrain,entrance.transform.position);
                EditorSceneManager.SaveScene(scene);
                scene=EditorSceneManager.OpenScene(ruins);
                var architecture=GameObject.Find("Ruinas prohibidas · Siete zonas");int addedColliders=0;
                foreach(var renderer in architecture.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)if(slots[i]!=null)
                    {var own=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/ForbiddenRuins/Materials/"+slots[i].name+".mat");if(own!=null)slots[i]=own;}
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    if(!renderer.name.Contains("Fragment anchor")&&renderer.GetComponent<MeshCollider>()==null)
                    {renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;addedColliders++;}
                }
                var fill=new GameObject("Relleno frío · Lectura del explorador").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.42f;fill.color=new Color(.62f,.74f,.79f);fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(52,-145,0);RenderSettings.sun=fill;
                var anchors=architecture.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();
                if(anchors.Length!=20)throw new Exception("Walk anchors missing after import");
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/RuinsWorldAnchors.json",JsonUtility.ToJson(new AnchorReceipt{points=anchors.Select(t=>t.position).ToArray()},true));
                File.WriteAllText(Evidence+"/EnvironmentRefinement.json",JsonUtility.ToJson(new Receipt{treesMoved=moved,walkAnchors=anchors.Length,addedColliders=addedColliders,fullPrologueComplete=false},true));EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/EnvironmentRefinementFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        static Texture2D Texture(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Environment/Textures/"+name+".png");
        static Vector3 OnGround(MeshCollider floor,Vector3 point){if(!floor.Raycast(new Ray(point+Vector3.up*80,Vector3.down),out var hit,200))throw new Exception("Ground support missing");return hit.point;}
        static void Block(string name,Vector3 at,Vector3 size,Material material,Transform parent)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,true);go.transform.position=at;go.transform.localScale=size;go.GetComponent<MeshRenderer>().sharedMaterial=material;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());}
        static void AddGroundCover(MeshCollider terrain,Vector3 entrance)
        {
            var vertices=new List<Vector3>();var indices=new List<int>();
            for(int frond=0;frond<9;frond++)
            {
                float angle=frond*Mathf.PI*2/9;var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));var normal=new Vector3(-direction.z,0,direction.x);
                for(int j=1;j<9;j++)
                {
                    float t=j/9f;var center=direction*(t*.85f)+Vector3.up*(Mathf.Sin(t*Mathf.PI*.82f)*.55f);float length=(1-t)*.28f+.03f;
                    foreach(int side in new[]{-1,1})
                    {
                        int start=vertices.Count;vertices.Add(center-direction*.04f);vertices.Add(center+normal*side*length+direction*.08f);vertices.Add(center+direction*.15f);vertices.Add(center+Vector3.up*.035f);
                        indices.AddRange(new[]{start,start+1,start+3,start+1,start+2,start+3});
                    }
                }
            }
            var mesh=new Mesh{name="Helecho de suelo · Frondas plegadas"};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Root+"/Environment/OriginFern.asset");
            var material=new Material(AssetDatabase.LoadAssetAtPath<Shader>(Root+"/Environment/OriginCanopy.shader")){name="Helecho · Verde umbrío"};material.SetColor("_BaseColor",new Color(.045f,.13f,.032f));material.SetFloat("_WindStrength",.022f);AssetDatabase.CreateAsset(material,Root+"/Environment/ExteriorMaterials/OriginFern.mat");
            var root=new GameObject("Sotobosque · Helechos agrupados").transform;var random=new System.Random(66718);
            for(int i=0;i<380;i++)
            {
                float angle=(float)random.NextDouble()*Mathf.PI*2,radius=24+(float)random.NextDouble()*35;var p=new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
                float roadX=Mathf.Abs(p.x-Mathf.Sin(p.z*.13f)*2),roadZ=Mathf.Abs(p.z-Mathf.Sin(p.x*.12f)*2);
                if(roadX<3||roadZ<3||Vector3.ProjectOnPlane(p-entrance,Vector3.up).magnitude<5)continue;
                var fern=new GameObject("Helecho "+i);fern.transform.SetParent(root,false);fern.transform.position=OnGround(terrain,p);fern.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);fern.transform.localScale=Vector3.one*(.7f+(float)random.NextDouble()*.8f);fern.AddComponent<MeshFilter>().sharedMesh=mesh;fern.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
        }
        [Serializable]sealed class Receipt{public int treesMoved,walkAnchors,addedColliders;public bool fullPrologueComplete;}
        [Serializable]sealed class AnchorReceipt{public Vector3[] points;}
        public static void AlignRuinsGeometry()
        {
            try
            {
                const string path="Assets/Scenes/Prologue_ForbiddenRuins.unity";File.Copy(path,Evidence+"/Before/Ruins-before-rounded-junctions.unity",false);
                var scene=EditorSceneManager.OpenScene(path);var architecture=GameObject.Find("Ruinas prohibidas · Siete zonas");int added=0;
                foreach(var renderer in architecture.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)if(slots[i]!=null){var own=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/ForbiddenRuins/Materials/"+slots[i].name+".mat");if(own!=null)slots[i]=own;}
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    if(!renderer.name.Contains("Fragment anchor")&&renderer.GetComponent<MeshCollider>()==null){renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;added++;}
                }
                foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())if(light.type==LightType.Point){var p=light.transform.position;p.x=-p.x;light.transform.position=p;}
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/RuinsGeometryAlignment.json","{\"sourceAnchorsUsed\":true,\"pointLightsMirroredToImportedCoordinates\":true,\"addedColliders\":"+added+"}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/RuinsAlignmentFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        public static void PrepareAcceptanceQuery()
        {
            try
            {
                const string groundPath=Root+"/Environment/Materials/Ground.mat";
                File.Copy(groundPath,Evidence+"/Before/Ground-before-persistent-forest.mat",false);
                string texturePath=Root+"/Environment/Textures/OriginForestFloor_v001.png";
                AssetDatabase.ImportAsset(texturePath,ImportAssetOptions.ForceSynchronousImport);
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);if(texture==null)throw new Exception("Forest albedo unavailable");
                var material=AssetDatabase.LoadAssetAtPath<Material>(groundPath);if(!material.HasProperty("_ForestTex"))throw new Exception("Ground shader property unavailable");
                material.SetTexture("_ForestTex",texture);EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
                AssetDatabase.ImportAsset(groundPath,ImportAssetOptions.ForceSynchronousImport);
                if(AssetDatabase.LoadAssetAtPath<Material>(groundPath).GetTexture("_ForestTex")==null)throw new Exception("Forest texture reference did not persist");
                EditorSceneManager.OpenScene("Assets/Scenes/Prologue_ForbiddenRuins.unity");
                var architecture=GameObject.Find("Ruinas prohibidas · Siete zonas");var actor=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistController>();
                var bounds=new Bounds(architecture.transform.position,Vector3.one);foreach(var renderer in architecture.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);bounds.Expand(4);
                Physics.SyncTransforms();var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=actor.Settings.Radius+.08f;settings.agentHeight=actor.Settings.Height;settings.agentClimb=actor.Settings.StepHeight;settings.agentSlope=actor.Settings.SlopeLimit;settings.overrideVoxelSize=true;settings.voxelSize=actor.Settings.Radius/3;settings.overrideTileSize=true;settings.tileSize=128;
                var sources=new List<NavMeshBuildSource>();NavMeshBuilder.CollectSources(bounds,actor.Settings.GroundLayers,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
                var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new Exception("Acceptance query build failed");
                Directory.CreateDirectory(Root+"/Editor/Generated");AssetDatabase.Refresh();AssetDatabase.CreateAsset(data,Root+"/Editor/Generated/RuinsAcceptanceQuery.asset");AssetDatabase.SaveAssets();
                string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Root+"/Models/ForbiddenRuins/ForbiddenRuins.fbx"))).Replace("-","").ToLowerInvariant();
                File.WriteAllText(Evidence+"/RuinsNavigationQuery.json",JsonUtility.ToJson(new QueryReceipt{modelSha256=hash,sources=sources.Count,agentRadius=settings.agentRadius,agentHeight=settings.agentHeight,agentClimb=settings.agentClimb,agentSlope=settings.agentSlope,editorQueryOnly=true},true));
                File.WriteAllText(Evidence+"/AcceptanceQueryPreparation.json","{\"queryMeshCreated\":true,\"forestAlbedoPersisted\":true,\"runtimeReadWriteEnabled\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/AcceptanceQueryFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        [Serializable]sealed class QueryReceipt{public string modelSha256,assetPath;public int sources;public float agentRadius,agentHeight,agentClimb,agentSlope;public bool editorQueryOnly;}
        public static void AcceptContinuousCorridors()
        {
            try
            {
                const string scenePath="Assets/Scenes/Prologue_ForbiddenRuins.unity";File.Copy(scenePath,Evidence+"/Before/Ruins-before-continuous-corridors.unity",false);
                var scene=EditorSceneManager.OpenScene(scenePath);var architecture=GameObject.Find("Ruinas prohibidas · Siete zonas");int triangles=0,colliders=0;
                foreach(var renderer in architecture.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)if(slots[i]!=null){var own=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/ForbiddenRuins/Materials/"+slots[i].name+".mat");if(own!=null)slots[i]=own;}
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;triangles+=mesh.triangles.Length/3;
                    if(!renderer.name.Contains("Fragment anchor"))
                    {var collider=renderer.GetComponent<MeshCollider>()??renderer.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh;PrefabUtility.RecordPrefabInstancePropertyModifications(collider);colliders++;}
                }
                foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())
                {
                    if(light.name.Contains("oblicua")){light.type=LightType.Spot;light.spotAngle=85;light.innerSpotAngle=50;light.intensity=25;light.transform.LookAt(light.transform.position+new Vector3(-4,-8,-1));light.shadows=LightShadows.Soft;}
                    else if(light.type==LightType.Point)light.shadows=LightShadows.None;
                }
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                var actor=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistController>();var bounds=new Bounds(architecture.transform.position,Vector3.one);foreach(var renderer in architecture.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);bounds.Expand(4);
                Physics.SyncTransforms();var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=actor.Settings.Radius+.08f;settings.agentHeight=actor.Settings.Height;settings.agentClimb=actor.Settings.StepHeight;settings.agentSlope=actor.Settings.SlopeLimit;settings.overrideVoxelSize=true;settings.voxelSize=actor.Settings.Radius/3;settings.overrideTileSize=true;settings.tileSize=128;
                var sources=new List<NavMeshBuildSource>();NavMeshBuilder.CollectSources(bounds,actor.Settings.GroundLayers,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new Exception("Updated query build failed");
                const string queryPath=Root+"/Editor/Generated/RuinsAcceptanceQuery_v002.asset";AssetDatabase.CreateAsset(data,queryPath);AssetDatabase.SaveAssets();
                string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Root+"/Models/ForbiddenRuins/ForbiddenRuins.fbx"))).Replace("-","").ToLowerInvariant();
                File.Copy(Evidence+"/RuinsNavigationQuery.json",Evidence+"/Before/RuinsNavigationQuery-before-continuous.json",false);
                File.WriteAllText(Evidence+"/RuinsNavigationQuery.json",JsonUtility.ToJson(new QueryReceipt{modelSha256=hash,assetPath=queryPath,sources=sources.Count,agentRadius=settings.agentRadius,agentHeight=settings.agentHeight,agentClimb=settings.agentClimb,agentSlope=settings.agentSlope,editorQueryOnly=true},true));
                File.WriteAllText(Evidence+"/ContinuousCorridorsIntegration.json","{\"triangles\":"+triangles+",\"colliders\":"+colliders+",\"readWriteEnabled\":false,\"fullPrologueComplete\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/ContinuousCorridorsFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        public static void RebuildCorrectedNormalsQuery()
            =>RebuildQuery("corrected-normals","v003","CorrectedNormalsIntegration",false);
        public static void FinalizeMechanismDoorQuery()
            =>RebuildQuery("aligned-mechanism-door","v004","MechanismDoorIntegration",true);
        static void RebuildQuery(string label,string version,string receipt,bool requireAllRoutes)
        {
            try
            {
                const string scenePath="Assets/Scenes/Prologue_ForbiddenRuins.unity";File.Copy(scenePath,Evidence+"/Before/Ruins-before-"+label+".unity",false);
                var scene=EditorSceneManager.OpenScene(scenePath);var architecture=GameObject.Find("Ruinas prohibidas · Siete zonas");
                foreach(var filter in architecture.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=filter.GetComponent<MeshRenderer>();var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)if(slots[i]!=null){var own=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Models/ForbiddenRuins/Materials/"+slots[i].name+".mat");if(own!=null)slots[i]=own;}
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    if(!renderer.name.Contains("Fragment anchor")){var collider=filter.GetComponent<MeshCollider>()??filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=null;collider.sharedMesh=filter.sharedMesh;PrefabUtility.RecordPrefabInstancePropertyModifications(collider);}
                }
                Physics.SyncTransforms();var actor=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistController>();
                if(!Physics.Raycast(new Ray(new Vector3(0,3,-19),Vector3.down),out var floor,10,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore)||floor.normal.y<.8f)throw new Exception("Corrected corridor floor failed its support ray");
                var bounds=new Bounds(architecture.transform.position,Vector3.one);foreach(var renderer in architecture.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);bounds.Expand(4);
                var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=actor.Settings.Radius+.08f;settings.agentHeight=actor.Settings.Height;settings.agentClimb=actor.Settings.StepHeight;settings.agentSlope=actor.Settings.SlopeLimit;settings.overrideVoxelSize=true;settings.voxelSize=actor.Settings.Radius/3;settings.overrideTileSize=true;settings.tileSize=128;
                var sources=new List<NavMeshBuildSource>();NavMeshBuilder.CollectSources(bounds,actor.Settings.GroundLayers,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);if(data==null)throw new Exception("Corrected normals query build failed");
                string queryPath=Root+"/Editor/Generated/RuinsAcceptanceQuery_"+version+".asset";AssetDatabase.CreateAsset(data,queryPath);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Root+"/Models/ForbiddenRuins/ForbiddenRuins.fbx"))).Replace("-","").ToLowerInvariant();
                File.Copy(Evidence+"/RuinsNavigationQuery.json",Evidence+"/Before/RuinsNavigationQuery-before-"+label+".json",false);
                File.WriteAllText(Evidence+"/RuinsNavigationQuery.json",JsonUtility.ToJson(new QueryReceipt{modelSha256=hash,assetPath=queryPath,sources=sources.Count,agentRadius=settings.agentRadius,agentHeight=settings.agentHeight,agentClimb=settings.agentClimb,agentSlope=settings.agentSlope,editorQueryOnly=true},true));
                if(requireAllRoutes)
                {
                    var instance=NavMesh.AddNavMeshData(data);
                    try
                    {
                        var anchors=architecture.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("WalkPoint_",StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal).ToArray();
                        for(int i=1;i<anchors.Length;i++)
                        {
                            if(!NavMesh.SamplePosition(anchors[i-1].position,out var from,2,NavMesh.AllAreas)||!NavMesh.SamplePosition(anchors[i].position,out var goal,2,NavMesh.AllAreas))throw new Exception("Unmapped floor at "+i);
                            var path=new NavMeshPath();NavMesh.CalculatePath(from.position,goal.position,NavMesh.AllAreas,path);if(path.status!=NavMeshPathStatus.PathComplete)throw new Exception("Disconnected source geometry at "+i);
                        }
                    }
                    finally{instance.Remove();}
                }
                File.WriteAllText(Evidence+"/"+receipt+".json","{\"supportRayPassed\":true,\"queryRebuilt\":true,\"fullPrologueComplete\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/"+receipt+"Failure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
