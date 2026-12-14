using System;
using System.Collections;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using Edrath.Core;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Atlas
{
    // Explicit evidence journey only. Normal play never installs this observer.
    public sealed class RegionalEnvironmentAcceptance
    {
        readonly string folder;readonly Action<bool,string> assert;
        public RegionalEnvironmentAcceptance(string path,Action<bool,string> check){folder=path;assert=check;Directory.CreateDirectory(path);}
        void Check(bool ok,string message){assert(ok,message);if(!ok)throw new InvalidOperationException(message);}
        void CheckAtlasFrame(AtlasPanel panel,Vector2Int size)
        {
            var rig=panel.Rig;var rect=panel.Map.rectTransform.rect;Check(Mathf.Abs(rig.View.aspect-rect.width/rect.height)<.004f,"Atlas preserves actual map rectangle aspect at "+size);
            bool fit=true;foreach(var renderer in rig.GetComponentsInChildren<MeshRenderer>())if(renderer.name!="AtlasOcean")for(int i=0;i<8;i++){var b=renderer.bounds;var p=rig.View.WorldToViewportPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));fit&=p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;}Check(fit,"All active relief and complete buildings fit atlas at "+size);
        }
        public IEnumerator Run()
        {
            var world=Object.FindAnyObjectByType<VeldrathWorldDirector>();Check(world!=null&&world.Ready,"Environment audit uses existing cumulative world");var ground=Object.FindAnyObjectByType<VeldrathGround>();var forest=Resources.Load<VeldrathRegionalForest>("F9RegionalForest");Check(forest.Placements.Count(p=>p.Solid)==3500&&forest.Placements.Count(p=>!p.Solid)==11821,"Original regional flora counts retained");var trees=GameObject.Find("TreeInstances").GetComponent<VeldrathGrassBatch>();Check(trees.TotalInstances==3500&&trees.Batches.All(b=>b.Material.shader.name=="Edrath/VeldrathRootContactV2"&&b.Material.shader.isSupported&&b.Matrices.Length<=400),"Supported root-contact shader and bounded instancing");Check(GameObject.Find("StoreGroundCoverInstances").GetComponent<VeldrathGrassBatch>().TotalInstances==67473,"Imported ground cover count preserved");
            var relief=GameObject.Find("F9NaturalRockRelief");Check(relief!=null&&relief.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("NaturalOutcrop_"))>=50,"Existing hill relief reinforced by neutral rock outcrops");var frontier=GameObject.Find("FutureContinentalTransitionReserved_NoInteraction");Check(frontier!=null&&ground.RegionalSurface.TrySample(new Vector2(frontier.transform.position.x,frontier.transform.position.z),out _),"Future transition reserved on existing G2 land only");Check(!world.Canonical.Facts.NivoriaUnlocked,"No physical or progress unlock of Nivoria");
            var cameraObject=new GameObject("Transient environment review camera");var camera=cameraObject.AddComponent<Camera>();camera.enabled=false;camera.fieldOfView=52;camera.aspect=16f/9;camera.nearClipPlane=.05f;camera.farClipPlane=300;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=RenderSettings.fogColor;var batches=Object.FindObjectsByType<VeldrathGrassBatch>();var enabled=batches.Select(b=>b.enabled).ToArray();bool fog=RenderSettings.fog;
            try
            {
                RenderSettings.fog=false;
                foreach(var family in forest.Placements.Where(p=>p.Solid).Select(p=>p.Family).Distinct())
                {
                    var p=forest.Placements.First(p=>p.Family==family);foreach(var b in batches)b.enabled=b==trees;
                    foreach(int angle in new[]{0,90}){camera.transform.position=p.Position+Quaternion.Euler(0,angle,0)*new Vector3(0,2.1f,-5);camera.transform.LookAt(p.Position+Vector3.up*.6f);trees.Submit(camera);VeldrathCapture.Render(camera,folder+"/Root-"+family+"-"+angle+".png",1280,720);}
                }
                for(int i=0;i<batches.Length;i++)batches[i].enabled=enabled[i];camera.transform.position=frontier.transform.position+new Vector3(-28,22,-30);camera.transform.LookAt(frontier.transform.position+new Vector3(20,2,0));foreach(var b in batches.Where(b=>b.isActiveAndEnabled))b.Submit(camera);VeldrathCapture.Render(camera,folder+"/EasternRockCoast.png",1600,900);
                foreach(var point in new[]{new Vector2(180,80),new Vector2(410,420)}){var at=ground.At(point);camera.transform.position=at+new Vector3(6,8,-12);camera.transform.LookAt(at+Vector3.up*2);foreach(var b in batches.Where(b=>b.isActiveAndEnabled))b.Submit(camera);VeldrathCapture.Render(camera,folder+"/Forest-"+point.x+"-"+point.y+".png",1280,720);}
            }finally{for(int i=0;i<batches.Length;i++)batches[i].enabled=enabled[i];RenderSettings.fog=fog;Object.Destroy(cameraObject);}
            var binding=Object.FindAnyObjectByType<AtlasSceneBinding>();Check(binding!=null&&binding.Ready&&binding.Open(),"Current campaign atlas opens");yield return null;binding.Panel.ShowRegion(0);
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})
            {
                yield return AtlasCapture.Render(binding.Panel,folder+"/Atlas-"+size.x+"x"+size.y+".png",size.x,size.y,()=>CheckAtlasFrame(binding.Panel,size));
            }
            binding.Panel.Close();Check(world.Canonical.Completed==0&&!world.Canonical.Facts.BossDefeated,"Visual audit preserves story facts");File.WriteAllText(folder+"/Scope.txt","Actual cumulative campaign and current shipped assets. Root/forest/coast images use temporary diagnostic camera without fog; atlas images use actual responsive uGUI at requested sizes. Neither is a desktop-resolution assertion or human art approval.");
        }
    }
}
