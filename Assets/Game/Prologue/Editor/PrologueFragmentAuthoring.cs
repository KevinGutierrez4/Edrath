using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Edrath.Prologue.Editor
{
    public static class PrologueFragmentAuthoring
    {
        const string Root="Assets/Game/Prologue/Fragment";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        public static void FaceExplorer()
        {
            try
            {
                File.Copy("Assets/Scenes/Prologue_ForbiddenRuins.unity",Evidence+"/Fragment/Before/Ruins-before-facing-refinement.unity",false);
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prologue_ForbiddenRuins.unity");
                var presentation=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();
                presentation.Body.localRotation=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Fragment_FirstWill_v001.fbx").transform.localRotation;
                PrefabUtility.RecordPrefabInstancePropertyModifications(presentation.Body);
                var approach=UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name=="ApproachFragment");
                float alignment=Vector3.Dot(Vector3.ProjectOnPlane(presentation.Body.TransformDirection(Vector3.down),Vector3.up).normalized,Vector3.ProjectOnPlane(approach.position-presentation.Body.position,Vector3.up).normalized);
                if(alignment<.95f)throw new Exception("Worked face must point toward the explorer: "+alignment);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/FragmentFacing.json","{\"frontFacesApproach\":true,\"alignment\":"+alignment.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/Fragment/FacingFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        public static void RefineOrientationAndLight()
        {
            try
            {
                File.Copy("Assets/Scenes/Prologue_ForbiddenRuins.unity",Evidence+"/Fragment/Before/Ruins-before-orientation-refinement.unity",false);
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/Prologue_ForbiddenRuins.unity");
                var presentation=UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>();
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Fragment_FirstWill_v001.fbx");
                var authored=source.transform.localRotation;presentation.Body.localRotation=Quaternion.Euler(0,180,0)*authored;PrefabUtility.RecordPrefabInstancePropertyModifications(presentation.Body);
                var old=GameObject.Find("Resonancia visual del Fragmento");if(old!=null)old.GetComponent<Light>().enabled=false;
                foreach(var pair in new[]{new[]{"FirstWill_Basalt","basalt"},new[]{"FirstWill_Veins","energy"},new[]{"FirstWill_Motes","motes"}})
                {
                    string path=Root+"/Materials/"+pair[0]+".mat";File.Copy(path,Evidence+"/Fragment/Before/BeforeRefine-"+pair[0]+".mat",false);var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    material.SetColor("_BaseColor",pair[1]=="basalt"?new Color(.22f,.18f,.27f):pair[1]=="energy"?new Color(.6f,.08f,1.3f,1):new Color(.48f,.1f,.85f,1));EditorUtility.SetDirty(material);
                }
                var main=presentation.Motes.main;main.startSize=new ParticleSystem.MinMaxCurve(.012f,.025f);
                var key=new GameObject("Relieve del sello · Luz propia").AddComponent<Light>();key.transform.SetParent(presentation.transform,false);key.transform.localPosition=new Vector3(-1.5f,2.7f,2);key.transform.LookAt(presentation.transform.position+Vector3.up*.75f);key.type=LightType.Spot;key.spotAngle=48;key.innerSpotAngle=30;key.range=7;key.color=new Color(1,.82f,.68f);key.intensity=3.3f;key.shadows=LightShadows.None;
                var renders=presentation.Body.GetComponentsInChildren<MeshRenderer>();var bounds=renders[0].bounds;foreach(var r in renders)bounds.Encapsulate(r.bounds);
                if(bounds.size.y<1.2f)throw new Exception("The Fragment is not upright after restoring the importer basis: "+bounds.size);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Evidence+"/FragmentRefinement.json","{\"orientationRepaired\":true,\"legacyCyanLightDisabled\":true,\"importBasis\":\""+authored.eulerAngles+"\",\"worldBounds\":\""+bounds.size+"\"}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/Fragment/RefinementFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        public static void Install()
        {
            try
            {
                string scenePath="Assets/Scenes/Prologue_ForbiddenRuins.unity";
                File.Copy(scenePath,Evidence+"/Fragment/Before/Ruins-before-Fragment.unity",false);
                var scene=EditorSceneManager.OpenScene(scenePath);AssetDatabase.Refresh();
                if(UnityEngine.Object.FindAnyObjectByType<PrologueFragmentPresentation>()!=null)throw new Exception("Preserve existing Fragment presentation");
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Fragment_FirstWill_v001.fbx");
                if(source==null)throw new Exception("Fragment import missing");
                var anchor=UnityEngine.Object.FindObjectsByType<Transform>().Single(t=>t.name=="PrologueFragmentAnchor");
                foreach(var r in anchor.GetComponentsInChildren<Renderer>()){r.enabled=false;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                var root=new GameObject("Fragmento de la Primera Voluntad · Sello fracturado");root.transform.position=anchor.position;
                var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.Euler(0,180,0);PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                var lit=Shader.Find("Universal Render Pipeline/Lit");var flow=Shader.Find("Edrath/Prologue/FirstWillFlow");if(lit==null||flow==null||!flow.isSupported)throw new Exception("Required Fragment shader missing or unsupported");
                var basalt=new Material(lit){name="FirstWill_Basalt"};basalt.SetColor("_BaseColor",new Color(.095f,.07f,.12f));basalt.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Prologue/Environment/Textures/OriginLimestone_v001.png"));basalt.SetFloat("_Smoothness",.28f);basalt.SetFloat("_Metallic",.18f);
                var bronze=new Material(lit){name="FirstWill_WornBronze"};bronze.SetColor("_BaseColor",new Color(.38f,.265f,.12f));bronze.SetFloat("_Metallic",.8f);bronze.SetFloat("_Smoothness",.34f);
                var energy=new Material(flow){name="FirstWill_Veins"};energy.SetColor("_BaseColor",new Color(2.1f,.16f,3.6f,1));
                var motesMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="FirstWill_Motes"};motesMaterial.SetColor("_BaseColor",new Color(.8f,.13f,1.5f,1));
                foreach(var m in new[]{basalt,bronze,energy,motesMaterial})AssetDatabase.CreateAsset(m,Root+"/Materials/"+m.name+".mat");
                foreach(var r in model.GetComponentsInChildren<MeshRenderer>())
                {r.sharedMaterials=r.sharedMaterials.Select(m=>m.name.Contains("Basalt")?basalt:m.name.Contains("Bronze")?bronze:energy).ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
                var lines=new LineRenderer[3];
                for(int k=0;k<lines.Length;k++)
                {
                    var line=new GameObject("Corriente localizada "+k).AddComponent<LineRenderer>();line.transform.SetParent(root.transform,false);line.sharedMaterial=energy;line.useWorldSpace=false;line.positionCount=48;line.widthMultiplier=.012f;line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.25f,.8f),new Keyframe(.65f,1),new Keyframe(1,0));line.textureMode=LineTextureMode.Stretch;line.numCornerVertices=2;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;lines[k]=line;
                }
                var mesh=new Mesh{name="Fragmento · Motas tetraédricas"};mesh.vertices=new[]{new Vector3(0,1,0),new Vector3(-.75f,-.5f,-.5f),new Vector3(.75f,-.5f,-.5f),new Vector3(0,-.5f,.85f)};mesh.triangles=new[]{0,2,1,0,3,2,0,1,3,1,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Root+"/MoteTetrahedron.asset");
                var particles=new GameObject("Ascensión de motas tridimensionales").AddComponent<ParticleSystem>();particles.transform.SetParent(root.transform,false);particles.transform.localPosition=new Vector3(0,.7f,0);particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=particles.main;main.loop=true;main.duration=3;main.startLifetime=new ParticleSystem.MinMaxCurve(1.2f,2.2f);main.startSpeed=new ParticleSystem.MinMaxCurve(.035f,.12f);main.startSize=new ParticleSystem.MinMaxCurve(.018f,.046f);main.maxParticles=80;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startRotation3D=true;main.startRotationX=new ParticleSystem.MinMaxCurve(0,6.28f);main.startRotationZ=new ParticleSystem.MinMaxCurve(0,6.28f);
                var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.58f;shape.radiusThickness=.2f;var emission=particles.emission;emission.rateOverTime=8;var velocity=particles.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;velocity.y=.09f;velocity.orbitalY=.45f;
                var size=particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.2f,1),new Keyframe(.8f,.6f),new Keyframe(1,0)));
                var pr=particles.GetComponent<ParticleSystemRenderer>();pr.renderMode=ParticleSystemRenderMode.Mesh;pr.mesh=mesh;pr.sharedMaterial=motesMaterial;pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;pr.receiveShadows=false;pr.alignment=ParticleSystemRenderSpace.Local;particles.Play();
                var light=new GameObject("Resonancia violeta localizada").AddComponent<Light>();light.transform.SetParent(root.transform,false);light.transform.localPosition=new Vector3(0,.65f,-.2f);light.type=LightType.Point;light.range=4;light.intensity=.6f;light.color=new Color(.65f,.25f,1);light.shadows=LightShadows.None;
                var explorer=UnityEngine.Object.FindAnyObjectByType<PrologueExplorationBinding>();var slivers=model.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Suspended sliver")).ToArray();var seams=model.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterials.Contains(energy)).ToArray();
                root.AddComponent<PrologueFragmentPresentation>().Configure(model.transform,slivers,seams,lines,particles,light,explorer);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
                if(ShaderUtil.GetShaderMessages(flow).Any(m=>m.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error))throw new Exception("Fragment shader compilation failed");
                File.WriteAllText(Evidence+"/FragmentInstallation.json","{\"sceneSaved\":true,\"slivers\":"+slivers.Length+",\"threeDimensionalMotes\":true,\"contactSequenceImplemented\":false,\"humanArtApproved\":false}");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/Fragment/InstallationFailure.txt",error.ToString());EditorApplication.Exit(1);}
        }
    }
}
