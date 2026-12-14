#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEngine;
using Process=System.Diagnostics.Process;
using ProcessStartInfo=System.Diagnostics.ProcessStartInfo;
namespace Edrath.Veldrath.Tests
{
    // Optional, test-only fixed-step recording. No files, cameras or settings are changed in production.
    [DefaultExecutionOrder(32000)]public sealed class MissionMovieCapture:MonoBehaviour
    {
        public bool IncludeUI=true;
        public const int Fps=24,Width=1280,Height=720;
        public string Failure{get;private set;}public int Frames{get;private set;}public long AudioSamples{get;private set;}public float AudioPeak{get;private set;}
        Camera view;RenderTexture target;Texture2D image;byte[] pixels;Process encoder;System.Threading.Tasks.Task<string> errors;FileStream audio;string root,ffmpeg;float priorDelta;bool recording,audioStarted;int channels,sampleRate;
        public void Begin(Camera camera,string folder)
        {
            view=camera;root=folder;ffmpeg=Environment.GetEnvironmentVariable("EDRATH_VIDEO_FFMPEG");if(!File.Exists(ffmpeg))throw new IOException("Existing ffmpeg required");
            if(File.Exists(root+"/Picture.mp4"))throw new IOException("Preserve prior recording");
            var start=new ProcessStartInfo(ffmpeg,"-hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 24 -i pipe:0 -vf vflip -an -c:v libx264 -preset veryfast -crf 19 -pix_fmt yuv420p -movflags +faststart -n \""+Path.GetFullPath(root+"/Picture.mp4")+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
            encoder=Process.Start(start);errors=encoder.StandardError.ReadToEndAsync();target=RenderTexture.GetTemporary(Width,Height,24,RenderTextureFormat.ARGB32);image=new Texture2D(Width,Height,TextureFormat.RGB24,false);pixels=new byte[Width*Height*3];
            var config=AudioSettings.GetConfiguration();sampleRate=config.sampleRate;channels=config.speakerMode==AudioSpeakerMode.Mono?1:config.speakerMode==AudioSpeakerMode.Quad?4:config.speakerMode==AudioSpeakerMode.Surround?5:config.speakerMode==AudioSpeakerMode.Mode5point1?6:config.speakerMode==AudioSpeakerMode.Mode7point1?8:2;
            priorDelta=Time.captureDeltaTime;Time.captureDeltaTime=1f/Fps;audioStarted=AudioRenderer.Start();if(audioStarted)audio=new FileStream(root+"/Audio.f32",FileMode.CreateNew,FileAccess.Write,FileShare.Read);recording=true;
        }
        void LateUpdate()
        {
            if(!recording)return;
            try
            {
                var presenter=view.GetComponent<Edrath.ArtTests.IntegerPixelPresentation>();var panel=presenter!=null?presenter.PresentationCanvas:null;bool active=panel!=null&&panel.gameObject.activeSelf;
                var overlays=UnityEngine.Object.FindObjectsByType<Canvas>().Where(c=>IncludeUI&&c.renderMode==RenderMode.ScreenSpaceOverlay&&c!=panel).ToArray();var cameras=overlays.Select(c=>c.worldCamera).ToArray();var distances=overlays.Select(c=>c.planeDistance).ToArray();var before=view.targetTexture;var old=RenderTexture.active;float aspect=view.aspect;
                try
                {
                    if(active)panel.gameObject.SetActive(false);view.targetTexture=target;view.aspect=Width/(float)Height;
                    foreach(var c in overlays){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=view;c.planeDistance=view.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();foreach(var grass in UnityEngine.Object.FindObjectsByType<VeldrathGrassBatch>())if(grass.isActiveAndEnabled)grass.Submit(view);
                    view.Render();RenderTexture.active=target;image.ReadPixels(new Rect(0,0,Width,Height),0,0);image.Apply();image.GetRawTextureData<byte>().CopyTo(pixels);encoder.StandardInput.BaseStream.Write(pixels,0,pixels.Length);
                }
                finally
                {view.targetTexture=before;view.aspect=aspect;RenderTexture.active=old;for(int i=0;i<overlays.Length;i++)if(overlays[i]!=null){overlays[i].renderMode=RenderMode.ScreenSpaceOverlay;overlays[i].worldCamera=cameras[i];overlays[i].planeDistance=distances[i];}if(active&&panel!=null)panel.gameObject.SetActive(true);}
                if(audioStarted)
                {
                    int samples=AudioRenderer.GetSampleCountForCaptureFrame();if(samples>0)using(var data=new NativeArray<float>(samples*channels,Allocator.Temp))
                    {if(!AudioRenderer.Render(data))throw new IOException("Unity audio capture failed");var floats=data.ToArray();foreach(float value in floats)AudioPeak=Mathf.Max(AudioPeak,Mathf.Abs(value));var bytes=new byte[floats.Length*4];Buffer.BlockCopy(floats,0,bytes,0,bytes.Length);audio.Write(bytes,0,bytes.Length);AudioSamples+=samples;}
                }
                Frames++;if(Frames%48==0)File.WriteAllText(root+"/CaptureProgress.json","{\"frames\":"+Frames+",\"videoSeconds\":"+(Frames/Fps)+"}");
            }
            catch(Exception e){Failure=e.ToString();recording=false;Debug.LogException(e);}
        }
        public void Snapshot(string name){if(image!=null&&Frames>0)File.WriteAllBytes(root+"/"+name+".png",image.EncodeToPNG());}
        public void Finish()
        {
            recording=false;Time.captureDeltaTime=priorDelta;if(audioStarted){AudioRenderer.Stop();audioStarted=false;}audio?.Dispose();audio=null;
            encoder.StandardInput.Close();if(!encoder.WaitForExit(60000))throw new IOException("Video encoder timeout");if(encoder.ExitCode!=0)throw new IOException(errors.Result);if(Failure!=null)throw new IOException(Failure);
            File.WriteAllText(root+"/Capture.json","{\"frames\":"+Frames+",\"fps\":24,\"width\":1280,\"height\":720,\"audioSamples\":"+AudioSamples+",\"sampleRate\":"+sampleRate+",\"channels\":"+channels+",\"audioPeak\":"+AudioPeak.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"scope\":\"Unity PlayMode, fixed-step recording. See test method for setup and simulation limits.\"}");
            string args=AudioSamples>0?"-i \""+Path.GetFullPath(root+"/Picture.mp4")+"\" -f f32le -ar "+sampleRate+" -ac "+channels+" -i \""+Path.GetFullPath(root+"/Audio.f32")+"\" -map 0:v:0 -map 1:a:0 -c:v copy -c:a aac -b:a 192k -shortest":"-i \""+Path.GetFullPath(root+"/Picture.mp4")+"\" -c copy";
            var start=new ProcessStartInfo(ffmpeg,"-hide_banner -loglevel error "+args+" -movflags +faststart -n \""+Path.GetFullPath(root+"/Primera-mision-Veldrath.mp4")+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};using(var p=Process.Start(start)){var e=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(60000)||p.ExitCode!=0)throw new IOException("Mux failed: "+e.Result);}
        }
        void OnDestroy()
        {
            if(recording)Time.captureDeltaTime=priorDelta;if(audioStarted)AudioRenderer.Stop();audio?.Dispose();if(encoder!=null){if(!encoder.HasExited){try{encoder.StandardInput.Close();encoder.Kill();}catch{}}encoder.Dispose();}if(target!=null)RenderTexture.ReleaseTemporary(target);if(image!=null)UnityEngine.Object.Destroy(image);
        }
    }
}
#endif
