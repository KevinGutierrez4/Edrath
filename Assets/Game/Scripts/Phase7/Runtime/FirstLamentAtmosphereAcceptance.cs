using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    public static class FirstLamentAtmosphereAcceptance
    {
        [Serializable]sealed class Result{public int labels,visible,clearColorPixels,pixels,diagnosticClearPixels,analysisPixels;public float clearColorFraction,diagnosticBackgroundOffFraction;public bool backgrounds,labelsSafe;}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var state=Object.FindAnyObjectByType<FirstLamentAtmosphere>();var rig=world.Host.Arena.Binding.CameraRig;var actor=world.Host.Arena.Player;var result=new Result();
            result.backgrounds=state.Background.Length==4&&state.Background.All(r=>r!=null&&r.enabled);
            check(result.backgrounds,"Four opaque enclosure backgrounds cover roof apertures without changing the camera");
            actor.Teleport(new Vector3(0,.04f,32),Quaternion.identity);rig.SetOrbitAngles(0,17);yield return null;yield return null;
            var labels=Object.FindObjectsByType<CanonicalWorldLabel>().Where(l=>l.gameObject.scene==state.gameObject.scene&&l.KeepInGameplayFrame).ToArray();result.labels=labels.Length;check(labels.Length==3,"Only the three first-dungeon totems opt into safe world-label presentation");
            foreach(var label in labels)label.Refresh(rig.Output);
            result.visible=labels.Count(l=>l.GetComponent<Renderer>().enabled);check(result.visible>0,"Nearby centred totem label remains visible, positive control");
            result.labelsSafe=labels.Where(l=>l.GetComponent<Renderer>().enabled).All(l=>CanonicalWorldLabel.FitsGameplayFrame(rig.Output,l.GetComponent<Renderer>().bounds,l.MaximumCameraDistance));check(result.labelsSafe,"Visible totem text remains in the world area away from corner HUDs");
            var hidden=labels.FirstOrDefault(l=>!l.GetComponent<Renderer>().enabled);check(hidden!=null,"Off-frame totem provides the real negative visibility control");
            if(hidden!=null){hidden.enabled=false;check(hidden.GetComponent<Renderer>().enabled,"Actual PlayMode OnDisable restores the original renderer state");hidden.enabled=true;hidden.Refresh(rig.Output);}
            VeldrathCapture.Render(rig.Output,folder+"/Atmosphere-near-totem.png",1600,900);
            actor.Teleport(new Vector3(0,.04f,29),Quaternion.identity);rig.SetOrbitAngles(180,17);yield return null;yield return null;
            string image=folder+"/Atmosphere-door-900x1600.png";VeldrathCapture.RenderInteger(rig.Output,image,900,1600);
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);try{texture.LoadImage(File.ReadAllBytes(image));check(texture.width==900&&texture.height==1600,"Roof-background witness uses the actual vertical framebuffer dimensions");
                Color32[] covered=null;
                var prior=state.Background.Select(r=>r.enabled).ToArray();
                var background=rig.Output.backgroundColor;var clearFlags=rig.Output.clearFlags;
                try{
                    // Near-black belongs to legitimate dark stone now. Use a conspicuous sentinel only
                    // for the paired diagnostic frames; the normal world PNG above stays unmodified.
                    rig.Output.backgroundColor=Color.magenta;rig.Output.clearFlags=CameraClearFlags.SolidColor;
                    string control=folder+"/Atmosphere-background-on-sentinel.png";VeldrathCapture.RenderInteger(rig.Output,control,900,1600);texture.LoadImage(File.ReadAllBytes(control));covered=texture.GetPixels32();
                    foreach(var renderer in state.Background)renderer.enabled=false;
                    string diagnostic=folder+"/Atmosphere-background-off-diagnostic.png";VeldrathCapture.RenderInteger(rig.Output,diagnostic,900,1600);texture.LoadImage(File.ReadAllBytes(diagnostic));var exposed=texture.GetPixels32();
                    bool IsClear(Color32 color)=>color.r>=254&&color.g<=1&&color.b>=254;
                    // Same-pose paired mask, not an old fixed ROI: smooth camera follow can move the aperture.
                    for(int y=80;y<720;y++)for(int x=45;x<855;x++){int pixel=(texture.height-1-y)*texture.width+x;result.analysisPixels++;if(!IsClear(exposed[pixel]))continue;result.diagnosticClearPixels++;if(IsClear(covered[pixel]))result.clearColorPixels++;}
                    result.pixels=result.diagnosticClearPixels;result.diagnosticBackgroundOffFraction=result.diagnosticClearPixels/(float)result.analysisPixels;
                    result.clearColorFraction=result.clearColorPixels/(float)Mathf.Max(1,result.pixels);
                    check(result.diagnosticClearPixels>=200,"Diagnostic background-off control exposes at least200 actual clear-colour pixels in the upper world area; observed="+result.diagnosticClearPixels);
                    check(result.clearColorFraction<.01f,"At least99 percent of the same-pose missing-background mask is covered by opaque environment; remaining fraction="+result.clearColorFraction);
                }finally{for(int i=0;i<state.Background.Length;i++)state.Background[i].enabled=prior[i];rig.Output.backgroundColor=background;rig.Output.clearFlags=clearFlags;}
                check(state.Background.All(r=>r.enabled),"Opaque environment restored after diagnostic screenshot");
                check(rig.Output.backgroundColor==background&&rig.Output.clearFlags==clearFlags,"Production camera clear state restored after sentinel diagnostics");
            }finally{Object.Destroy(texture);File.WriteAllText(folder+"/atmosphere-verification.json",JsonUtility.ToJson(result,true));}
        }
    }
}
