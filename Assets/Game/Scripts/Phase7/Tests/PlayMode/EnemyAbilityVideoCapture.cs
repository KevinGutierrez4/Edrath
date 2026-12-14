#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Enemies;
using UnityEngine;
using Process=System.Diagnostics.Process;
using ProcessStartInfo=System.Diagnostics.ProcessStartInfo;
namespace Edrath.Veldrath.Tests
{
    // Camera-rendered simulation frames streamed to an encoder, never interpolated stills.
    public static class EnemyAbilityVideoCapture
    {
        [Serializable]sealed class Receipt{public string enemy,scope;public int frames,fps,peakVertices,peakOrbParticles;public bool executed,sawWindup,sawActive,sawRecovery;public float simulatedSeconds;}
        public static IEnumerator Record(EnemyActor enemy,Camera camera,string path)
        {
            const int width=1280,height=720,fps=30;
            if(File.Exists(path))throw new IOException("Preserve existing video");
            var exe=Environment.GetEnvironmentVariable("EDRATH_VIDEO_FFMPEG");if(string.IsNullOrEmpty(exe)||!File.Exists(exe))throw new IOException("Explicit local encoder required");
            var info=new ProcessStartInfo(exe,"-hide_banner -loglevel error -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 30 -i pipe:0 -vf vflip -an -c:v libx264 -preset veryfast -crf 22 -pix_fmt yuv420p -movflags +faststart -n \""+Path.GetFullPath(path)+"\""){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true};
            var previous=camera.targetTexture;var active=RenderTexture.active;float priorDelta=Time.captureDeltaTime,aspect=camera.aspect;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
            var receipt=new Receipt{enemy=enemy.Definition.Id,fps=fps,scope="Real Unity simulation, fixed 30fps, offscreen review camera, silent; AI disabled and phase2 selected by fixture"};
            Action<EnemyAttackController> executed=a=>receipt.executed=true;enemy.Attack.Executed+=executed;
            var process=Process.Start(info);var errors=process.StandardError.ReadToEndAsync();
            try
            {
                Time.captureDeltaTime=1f/fps;Time.timeScale=1;camera.targetTexture=target;camera.aspect=width/(float)height;
                int frames=Mathf.CeilToInt((enemy.Attack.Current.Windup+1.35f)*fps);
                for(int i=0;i<frames;i++)
                {
                    enemy.Attack.Tick();yield return null;
                    var stage=enemy.Attack.Stage;receipt.sawWindup|=stage==EnemyAttackStage.Windup;receipt.sawActive|=stage==EnemyAttackStage.Active;receipt.sawRecovery|=stage==EnemyAttackStage.Recovery;
                    var visual=enemy.GetComponent<EnemyAbilityVfx>();if(visual.GeometryOverflowed)throw new InvalidOperationException("Video geometry overflow");receipt.peakVertices=Math.Max(receipt.peakVertices,visual.VertexCount);
                    receipt.peakOrbParticles=Math.Max(receipt.peakOrbParticles,EnemyOrbParticles.TotalLive);if(EnemyOrbParticles.TotalLive>EnemyOrbParticles.GlobalLimit)throw new InvalidOperationException("Orb particle budget exceeded");
                    foreach(var grass in UnityEngine.Object.FindObjectsByType<VeldrathGrassBatch>())if(grass.isActiveAndEnabled)grass.Submit(camera);
                    camera.Render();RenderTexture.active=target;frame.ReadPixels(new Rect(0,0,width,height),0,0);frame.Apply();var bytes=frame.GetRawTextureData<byte>().ToArray();process.StandardInput.BaseStream.Write(bytes,0,bytes.Length);receipt.frames++;
                }
                process.StandardInput.Close();if(!process.WaitForExit(15000))throw new IOException("Encoder timeout");
                if(process.ExitCode!=0)throw new IOException("Encoder failed: "+errors.Result);
                if(!receipt.executed||!receipt.sawWindup||!receipt.sawActive||!receipt.sawRecovery)throw new InvalidOperationException("Incomplete real attack sequence");
                receipt.simulatedSeconds=receipt.frames/(float)fps;File.WriteAllText(path+".json",JsonUtility.ToJson(receipt,true));
            }
            finally
            {
                enemy.Attack.Executed-=executed;Time.captureDeltaTime=priorDelta;camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);UnityEngine.Object.Destroy(frame);
                if(!process.HasExited){try{process.StandardInput.Close();process.Kill();}catch{}}process.Dispose();
            }
        }
    }
}
#endif
