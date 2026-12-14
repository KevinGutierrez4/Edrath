using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    // Pixel-positive/negative controls for the actual imported art, in the running URP scene.
    // A transient diagnostic camera is explicit; this never edits the production camera.
    public sealed class RegionalUrbanRenderProof
    {
        readonly string folder;readonly Action<bool,string> check;
        public RegionalUrbanRenderProof(string path,Action<bool,string> assertion){folder=path;check=assertion;Directory.CreateDirectory(path);}
        void Require(bool ok,string message){check(ok,message);if(!ok)throw new InvalidOperationException(message);}
        static int Difference(string a,string b)
        {
            var first=new Texture2D(2,2);var second=new Texture2D(2,2);
            try
            {
                first.LoadImage(File.ReadAllBytes(a));second.LoadImage(File.ReadAllBytes(b));var x=first.GetPixels32();var y=second.GetPixels32();if(x.Length!=y.Length)throw new InvalidDataException("Comparison frame sizes differ.");int changed=0;
                for(int i=0;i<x.Length;i++)if(Math.Abs(x[i].r-y[i].r)+Math.Abs(x[i].g-y[i].g)+Math.Abs(x[i].b-y[i].b)>12)changed++;return changed;
            }
            finally{Object.Destroy(first);Object.Destroy(second);}
        }
        public IEnumerator Run()
        {
            var ground=Object.FindAnyObjectByType<VeldrathGround>();var net=ground.RegionalSurface.RiverTerrain;var rivers=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name.StartsWith("River_")).ToArray();
            var grass=GameObject.Find("StoreGroundCoverInstances").GetComponent<VeldrathGrassBatch>();bool grassEnabled=grass.enabled;var riverEnabled=rivers.Select(r=>r.enabled).ToArray();float priorScale=Time.timeScale;var go=new GameObject("Transient imported-art render proof");var camera=go.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=55;camera.aspect=16f/9;camera.nearClipPlane=.05f;camera.farClipPlane=80;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.13f,.17f,.16f);
            try
            {
                Time.timeScale=0;yield return null;
                for(int arm=0;arm<net.Arms.Length;arm++)
                {
                    var points=net.Arms[arm].Points;var target=points[points.Length/2];camera.transform.position=target+new Vector3(0,15,-9);camera.transform.LookAt(target);
                    foreach(var r in rivers)r.enabled=true;yield return null;string on=folder+"/Water"+(arm+1)+"-on.png",off=folder+"/Water"+(arm+1)+"-off.png";VeldrathCapture.Render(camera,on,640,360);
                    foreach(var r in rivers)r.enabled=false;yield return null;VeldrathCapture.Render(camera,off,640,360);int changed=Difference(on,off);Require(changed>500,"Visible water at authored arm "+(arm+1)+": "+changed+" changed pixels against disabled-water control");
                }
                for(int i=0;i<rivers.Length;i++)rivers[i].enabled=riverEnabled[i];
                var desired=new Vector3(315,0,65);var batch=grass.Batches.OrderBy(b=>Vector3.ProjectOnPlane(b.Bounds.center-desired,Vector3.up).sqrMagnitude).First();var position=(Vector3)batch.Matrices[0].GetColumn(3);
                camera.transform.position=position+new Vector3(1,2,-3);camera.transform.LookAt(position+Vector3.up*.25f);grass.enabled=true;yield return null;
                string grassOn=folder+"/Grass-on.png",grassOff=folder+"/Grass-off.png";VeldrathCapture.Render(camera,grassOn,640,360);grass.enabled=false;yield return null;VeldrathCapture.Render(camera,grassOff,640,360);
                int grassPixels=Difference(grassOn,grassOff);Require(grassPixels>80,"Actual instanced Store grass contributes "+grassPixels+" pixels against disabled-ground-cover control");
                File.WriteAllText(folder+"/Scope.txt","Real running URP scene and shipped meshes/materials; transient fixed diagnostic camera, frozen scaled time and paired visible/disabled controls on separate frames. All four river-arm locations and actual instanced grass rendered. Production camera/settings unchanged. Pixel contribution is technical visibility, not human art approval.");
            }
            finally{for(int i=0;i<rivers.Length;i++)if(rivers[i]!=null)rivers[i].enabled=riverEnabled[i];if(grass!=null)grass.enabled=grassEnabled;Time.timeScale=priorScale;Object.Destroy(go);}
        }
    }
}
