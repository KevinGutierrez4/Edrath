using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using System.Text.RegularExpressions;

namespace Edrath.Editor
{
    internal static class VisualLightingAudit
    {
        [Serializable]private sealed class AmbientChange{public string utc,backup;public Color before,after;public bool onlyAmbientChanged;}
        internal static void ApplyReadableAmbient(string folder)
        {
            const string path="Assets/Scenes/PrototypeRoom.unity",backup=".phase-backups/VisualAuditAmbientBefore_20261106_01/Assets/Scenes/PrototypeRoom.unity";
            var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlayingOrWillChangePlaymode||scene.path!=path||scene.isDirty)throw new InvalidOperationException("Readable ambient requires the stopped, clean PrototypeRoom.");
            if(!File.Exists(backup)||!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(backup)))throw new InvalidOperationException("Scene changed since the verified ambient backup.");
            var original=RenderSettings.ambientLight;if(RenderSettings.ambientMode!=AmbientMode.Flat||Vector3.Distance(new Vector3(original.r,original.g,original.b),new Vector3(.28f,.30f,.38f))>.0001f)throw new InvalidOperationException("Unexpected baseline ambient; preserve current scene settings.");
            string before=File.ReadAllText(path);Directory.CreateDirectory(folder+"/before");Write(folder+"/before");
            RenderSettings.ambientLight=new Color(.60f,.62f,.67f);
            // Reuse the existing narrowly scoped authoring cleanup. It prevents Unity's
            // known mask/version reserialization from becoming an accidental camera or
            // combat change when the scene is saved. It keeps the new environment value.
            PhaseThreeWeaponsTasks.RestoreMotionScene();
            string after=File.ReadAllText(path);bool only=Regex.Replace(before,@"m_AmbientSkyColor:\s*\{[^}]+\}","m_AmbientSkyColor: AUTHORIZED")==Regex.Replace(after,@"m_AmbientSkyColor:\s*\{[^}]+\}","m_AmbientSkyColor: AUTHORIZED");
            File.WriteAllText(folder+"/ambient-change.json",JsonUtility.ToJson(new AmbientChange{utc=DateTime.UtcNow.ToString("O"),backup=backup,before=original,after=RenderSettings.ambientLight,onlyAmbientChanged=only},true));Directory.CreateDirectory(folder+"/after");Write(folder+"/after");
            if(!only)throw new InvalidOperationException("Unexpected scene serialization changes; inspect backup and exact diff before proceeding.");
        }
        [Serializable]private sealed class LightRow{public string name,type,mode,bakedAs,shadows;public float intensity,bounceIntensity;public Color color;public Vector3 direction;public int cullingMask,renderingLayerMask;}
        [Serializable]private sealed class RendererRow{public string name,probeUsage,probeAnchor,shader;public int lightmapIndex;public bool receiveShadows;public uint renderingLayerMask;}
        [Serializable]private sealed class Report{public string utc,scene,pipeline,quality,ambientMode,skybox;public float ambientIntensity,reflectionIntensity;public Color ambientLight,sky,equator,ground;public float[] ambientSH;public Color[] evaluatedAmbient;public int lightmaps,bakedProbes;public bool dirtyBefore,dirtyAfter;public LightRow[] lights;public RendererRow[] renderers;}
        internal static void Write(string folder)
        {
            var scene=SceneManager.GetActiveScene();bool dirty=scene.isDirty;
            var probe=RenderSettings.ambientProbe;var coefficients=new float[27];for(int c=0;c<3;c++)for(int n=0;n<9;n++)coefficients[c*9+n]=probe[c,n];
            var colors=new Color[6];probe.Evaluate(new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right,Vector3.up,Vector3.down},colors);
            var report=new Report{
                utc=DateTime.UtcNow.ToString("O"),scene=scene.path,pipeline=GraphicsSettings.currentRenderPipeline!=null?GraphicsSettings.currentRenderPipeline.name:"none",quality=QualitySettings.names[QualitySettings.GetQualityLevel()],
                ambientMode=RenderSettings.ambientMode.ToString(),ambientIntensity=RenderSettings.ambientIntensity,reflectionIntensity=RenderSettings.reflectionIntensity,ambientLight=RenderSettings.ambientLight,sky=RenderSettings.ambientSkyColor,equator=RenderSettings.ambientEquatorColor,ground=RenderSettings.ambientGroundColor,skybox=RenderSettings.skybox!=null?RenderSettings.skybox.name:"none",ambientSH=coefficients,evaluatedAmbient=colors,
                lightmaps=LightmapSettings.lightmaps.Length,bakedProbes=LightmapSettings.lightProbes!=null?LightmapSettings.lightProbes.count:0,dirtyBefore=dirty,
                lights=UnityEngine.Object.FindObjectsByType<Light>().Where(l=>l.isActiveAndEnabled).Select(l=>new LightRow{name=l.name,type=l.type.ToString(),mode=l.lightmapBakeType.ToString(),bakedAs=l.bakingOutput.lightmapBakeType.ToString(),shadows=l.shadows.ToString(),intensity=l.intensity,bounceIntensity=l.bounceIntensity,color=l.color,direction=l.transform.forward,cullingMask=l.cullingMask,renderingLayerMask=l.renderingLayerMask}).ToArray(),
                renderers=UnityEngine.Object.FindObjectsByType<Renderer>().Select(r=>new RendererRow{name=r.name,probeUsage=r.lightProbeUsage.ToString(),probeAnchor=r.probeAnchor!=null?r.probeAnchor.name:"default",shader=r.sharedMaterial!=null?r.sharedMaterial.shader.name:"none",lightmapIndex=r.lightmapIndex,receiveShadows=r.receiveShadows,renderingLayerMask=r.renderingLayerMask}).ToArray(),dirtyAfter=scene.isDirty
            };
            File.WriteAllText(folder+"/lighting.json",JsonUtility.ToJson(report,true));if(scene.isDirty!=dirty)throw new InvalidOperationException("Read-only lighting audit changed scene state.");
        }
    }
}
