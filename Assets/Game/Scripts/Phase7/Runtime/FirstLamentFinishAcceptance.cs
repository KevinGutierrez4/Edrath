using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Enemies;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Invoked only by the explicit, isolated campaign verification driver.
    public static class FirstLamentFinishAcceptance
    {
        public static bool HasPresentedContent(Texture2D frame)
        {
            if(frame==null)return false;var pixels=frame.GetPixels32();int min=765,max=0,lit=0,samples=0;
            for(int i=0;i<pixels.Length;i+=Mathf.Max(1,pixels.Length/4096))
            {var p=pixels[i];int sum=p.r+p.g+p.b;min=Mathf.Min(min,sum);max=Mathf.Max(max,sum);if(sum>12)lit++;samples++;}
            return max-min>24&&lit>samples/100;
        }
        [Serializable] sealed class AudioWitness { public bool batchMode;public int sources,uniqueClips,listeners;public int[] firstSamples,lastSamples;public bool[] playing; }
        [Serializable]sealed class LabelWitness{public float aspect,fov,size;public Vector3 camera,actor,label;public Bounds bounds;public bool enabled,fits;}
        public static IEnumerator Run(VeldrathWorldDirector world,string folder,Action<bool,string> check)
        {
            var finish=Object.FindAnyObjectByType<FirstLamentFinish>();if(finish==null)yield break;
            float until=Time.realtimeSinceStartup+20;while(!finish.Ready&&Time.realtimeSinceStartup<until)yield return null;
            check(finish.Ready&&finish.gameObject.scene==world.gameObject.scene,"Detailed finish binds only the first dungeon");
            check(finish.DetailRoot.GetComponentsInChildren<Collider>(true).Length==0,"Fine dressing has no duplicate collision ownership");
            check(finish.FineBranches==216&&finish.Ferns==16&&finish.AddedTriangles<100000,"Bounded detail budget: 216 connected branches,16 fern clusters,under100k extra triangles");
            check(finish.Ambience.Length==6&&finish.Ambience.Select(s=>s.clip).Distinct().Count()==4,"Six local ambience sources share four scene-local loops");
            var audio=new AudioWitness{batchMode=Application.isBatchMode,sources=finish.Ambience.Length,uniqueClips=finish.Ambience.Select(s=>s.clip).Distinct().Count(),listeners=Object.FindObjectsByType<AudioListener>().Count(l=>l.enabled),firstSamples=finish.Ambience.Select(s=>s.timeSamples).ToArray()};
            check(audio.listeners==1,"Existing single AudioListener retained");
            foreach(var source in finish.Ambience)check(source.clip!=null&&source.clip.channels==1&&source.loop&&source.priority==220&&source.volume<=.13f,"Quiet mono ambience loaded "+source.name);
            float end=Time.realtimeSinceStartup+.35f;while(Time.realtimeSinceStartup<end)yield return null;
            audio.lastSamples=finish.Ambience.Select(s=>s.timeSamples).ToArray();audio.playing=finish.Ambience.Select(s=>s.isPlaying).ToArray();
            if(!Application.isBatchMode)check(audio.playing.All(p=>p)&&audio.firstSamples.Where((sample,i)=>sample!=audio.lastSamples[i]).Count()==6,"Native audio sources really play and advance sample positions");
            File.WriteAllText(folder+"/Finish-audio.json",JsonUtility.ToJson(audio,true));
            var actor=world.Host.Arena.Player;var rig=world.Host.Arena.Binding.CameraRig;
            foreach(var site in new[]{("Entry",new Vector3(0,.04f,6),0f),("Mural",new Vector3(0,.04f,34),0f),("Sap",new Vector3(0,.04f,59),0f),("Guardian",new Vector3(0,.04f,96),0f)})
            {
                actor.Teleport(site.Item2,Quaternion.identity);rig.SetOrbitAngles(site.Item3,17);yield return null;yield return null;yield return null;
                foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})VeldrathCapture.RenderInteger(rig.Output,folder+"/Finish-"+site.Item1+"-"+size.x+"x"+size.y+".png",size.x,size.y);
            }
            var marks=Object.FindObjectsByType<CanonicalWorldLabel>().Where(l=>l.gameObject.scene==world.gameObject.scene&&l.KeepInGameplayFrame).Select(l=>l.GetComponent<TextMesh>()).ToArray();
            check(marks.Length==3&&marks.Select(m=>m.text).OrderBy(s=>s).SequenceEqual(new[]{"I","II","III"}),"Existing totems carry distinct Roman marks; interaction and sequence remain with canonical owner");
            check(marks.All(m=>Mathf.Abs(m.transform.localPosition.y-FirstLamentFinish.TotemMarkHeight)<.01f&&Mathf.Abs(m.characterSize-FirstLamentFinish.TotemMarkSize)<.001f),"Compact Roman marks retain the proven height and size for the gameplay viewport");
            var roots=world.gameObject.scene.GetRootGameObjects();
            var returnText=roots.Single(r=>r.name=="ReturnToVeldrath").GetComponentInChildren<TextMesh>();
            var muralText=roots.Single(r=>r.name=="FirstLamentMural").GetComponentInChildren<TextMesh>();
            var priorPosition=actor.transform.position;var priorRotation=actor.transform.rotation;
            try
            {
                actor.Teleport(new Vector3(0,.04f,6),Quaternion.identity);rig.SetOrbitAngles(0,17);yield return null;yield return null;yield return null;
                check(!returnText.GetComponent<Renderer>().enabled,"Return label cannot expand across the actor from between camera and entrance");
                VeldrathCapture.Render(rig.Output,folder+"/Finish-return-away.png",1600,900);
                actor.Teleport(new Vector3(0,.04f,2),Quaternion.identity);rig.SetOrbitAngles(180,17);yield return null;yield return null;yield return null;
                var returnRenderer=returnText.GetComponent<Renderer>();
                File.WriteAllText(folder+"/Finish-return-projection.json",JsonUtility.ToJson(new LabelWitness{aspect=rig.Output.aspect,fov=rig.Output.fieldOfView,size=returnText.characterSize,camera=rig.Output.transform.position,actor=actor.transform.position,label=returnText.transform.position,bounds=returnRenderer.bounds,enabled=returnRenderer.enabled,fits=FirstLamentFinish.NearbyLabelFits(rig.Output,returnRenderer.bounds,actor.transform.position,7)},true));
                check(returnText.GetComponent<Renderer>().enabled,"Nearby return label is visible when centred and facing the exit");
                VeldrathCapture.Render(rig.Output,folder+"/Finish-return-readable.png",1600,900);
                var mp=muralText.transform.position;actor.Teleport(new Vector3(mp.x,.04f,mp.z-1.5f),Quaternion.identity);rig.SetOrbitAngles(0,17);yield return null;yield return null;yield return null;
                check(muralText.GetComponent<Renderer>().enabled,"Nearby mural label remains readable with the preserved interaction owner");
                VeldrathCapture.Render(rig.Output,folder+"/Finish-mural-readable.png",1600,900);
                if(!Application.isBatchMode)
                {
                    yield return VeldrathCapture.WaitForCaptureFrame();var frame=VeldrathCapture.CaptureWindowOrCamera();
                    try{check(HasPresentedContent(frame),"Native framebuffer contains presented content; hidden all-black captures are rejected");File.WriteAllBytes(folder+"/Finish-native-window.png",frame.EncodeToPNG());}
                    finally{Object.Destroy(frame);}
                }
            }
            finally{actor.Teleport(priorPosition,priorRotation);rig.SetOrbitAngles(0,17);}
            File.WriteAllText(folder+"/FinishScope.txt","First dungeon only. Four room positions/four offscreen resolutions plus existing four-weapon captures/native windows. Colliders/nav and gameplay owners preserved. Native loop playback/sample advance is technical audio evidence, not human listening approval. Human first-visit timing and puzzle discoverability are pending, not simulated by fast automated runs.");
            if(finish.PolishRevision>0)yield return FirstLamentPolishAcceptance.Run(world,folder,check);
            yield return FirstLamentEntranceAcceptance.Run(world,folder,check);
        }
    }
}
