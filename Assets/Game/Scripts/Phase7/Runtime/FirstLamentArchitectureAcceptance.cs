using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Edrath.Weapons;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath
{
    // Runs only from the explicitly requested isolated acceptance journey, in Editor and Windows.
    public sealed class FirstLamentArchitectureAcceptance
    {
        readonly VeldrathWorldDirector world;readonly string folder;readonly Action<bool,string> check;
        public FirstLamentArchitectureAcceptance(VeldrathWorldDirector owner,string output,Action<bool,string> assert){world=owner;folder=output;check=assert;}
        [Serializable]sealed class Sample{public string site;public float yaw,pitch,clearance;public Vector3 actor,camera;public bool obstructed;}
        [Serializable]sealed class Trace{public List<Sample> samples=new List<Sample>();}
        public IEnumerator Run()
        {
            var shell=Object.FindAnyObjectByType<FirstLamentArchitecture>();var binding=world.Host.Arena.Binding;var actor=world.Host.Arena.Player;var rig=binding.CameraRig;var trace=new Trace();
            var sites=new[]{("Entry",new Vector3(0,.04f,6)),("GalleryA",new Vector3(1,.04f,16)),("Mural",new Vector3(0,.04f,29)),("GalleryB",new Vector3(2,.04f,46)),("Sap",new Vector3(0,.04f,60)),("GalleryC",new Vector3(-2,.04f,76)),("Guardian",new Vector3(0,.04f,96)),("Secret",new Vector3(-20,.04f,32))};
            rig.UseFreeOrbit();
            try
            {
                foreach(var site in sites)
                {
                    actor.Teleport(site.Item2,Quaternion.identity);Physics.SyncTransforms();yield return null;
                    if(site.Item1=="GalleryB")
                    {
                        bool motorEnabled=actor.enabled;actor.enabled=false;
                        try{foreach(float direction in new[]{-1f,1f}){actor.Teleport(new Vector3(0,.04f,44.7f),Quaternion.identity);bool supported=true;for(int step=0;step<120;step++){actor.Step(Vector2.right*direction,1/60f);supported&=Physics.Raycast(actor.transform.position+Vector3.up*.2f,Vector3.down,.6f,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore);if(step%10==0)yield return null;}File.AppendAllText(folder+"/architecture-side-motor.txt","direction="+direction+" actual="+actor.transform.position+" supportedAtEveryStep="+supported+"\n");check(supported&&actor.transform.position.y>-.1f,"Real motor stays on supported ground while sliding against gallery sides "+direction+" actual="+actor.transform.position);}}
                        finally{actor.enabled=motorEnabled;actor.Teleport(site.Item2,Quaternion.identity);}
                    }
                    check(Physics.Raycast(site.Item2+Vector3.up*.1f,Vector3.down,1,actor.Settings.GroundLayers,QueryTriggerInteraction.Ignore),"Architecture floor supports "+site.Item1);
                    foreach(float pitch in new[]{-8f,17f,40f})for(int view=0;view<8;view++)
                    {
                        rig.SetOrbitAngles(view*45,pitch);yield return null;yield return null;
                        var camera=rig.Output;float halfHeight=camera.nearClipPlane*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f);float envelope=Mathf.Sqrt(camera.nearClipPlane*camera.nearClipPlane+halfHeight*halfHeight*(1+camera.aspect*camera.aspect));float radius=Mathf.Max(rig.Settings.CameraRadius,envelope+.03f);
                        var obstacles=Physics.OverlapSphere(camera.transform.position,Mathf.Max(.02f,radius*.85f),rig.Settings.ObstacleLayers,QueryTriggerInteraction.Ignore).Where(c=>!WeaponCollisionQueries.IsOwner(c,actor.gameObject)).ToArray();
                        bool obstructed=obstacles.Length>0;trace.samples.Add(new Sample{site=site.Item1,yaw=view*45,pitch=pitch,actor=actor.transform.position,camera=camera.transform.position,clearance=radius,obstructed=obstructed});
                        File.WriteAllText(folder+"/architecture-camera.json",JsonUtility.ToJson(trace,true));
                        check(!obstructed,"Near-plane envelope outside solid geometry "+site.Item1+" yaw="+(view*45)+" pitch="+pitch+" hit="+string.Join(",",obstacles.Select(c=>c.name)));
                        check(camera.transform.position.y>.1f&&camera.transform.position.y<FirstLamentArchitecture.SpringHeight+.5f,"Camera remains inside intended vertical volume "+site.Item1);
                        if(pitch==17&&(view==0||site.Item1=="Entry"||site.Item1=="Mural"||site.Item1=="Sap"||site.Item1=="Guardian"))VeldrathCapture.Render(camera,folder+"/Architecture-"+site.Item1+"-view"+view+".png",1600,900);
                    }
                }
                var combat=world.Host.Arena.PlayerCombat;var savedWeapons=combat.CaptureState(Time.time);
                actor.Teleport(new Vector3(0,.04f,29),Quaternion.identity);
                try{
                foreach(WeaponKind weapon in Enum.GetValues(typeof(WeaponKind)))
                {
                    combat.UnlockForTraining(weapon); // Isolated diagnostic inventory, restored before any save.
                    check(combat.TryEquip(weapon),"Equip under vault "+weapon);rig.SetOrbitAngles(180,17);yield return null;yield return null;
                    foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)})VeldrathCapture.RenderInteger(rig.Output,folder+"/Architecture-"+weapon+"-"+size.x+"x"+size.y+".png",size.x,size.y);
                }
                }
                finally{combat.RestoreState(savedWeapons,Time.time);}
                var roof=shell.Presentation.GetComponentsInChildren<Renderer>().Where(r=>r.name.EndsWith("_Vault")).ToArray();
                var viewObject=new GameObject("Architecture cutaway diagnostic camera");var viewCamera=viewObject.AddComponent<Camera>();viewCamera.enabled=false;viewCamera.fieldOfView=60;viewCamera.farClipPlane=250;viewCamera.transform.position=new Vector3(48,85,-18);viewCamera.transform.LookAt(new Vector3(-3,0,47));
                try{foreach(var r in roof)r.enabled=false;VeldrathCapture.Render(viewCamera,folder+"/Architecture-cutaway-diagnostic.png",1600,1200);}finally{foreach(var r in roof)r.enabled=true;Object.Destroy(viewObject);}
                check(shell.SupersededColliders.All(c=>!c.enabled),"Old shell collision stays disabled throughout orbit matrix");
                if(Object.FindAnyObjectByType<FirstLamentAtmosphere>()!=null)yield return FirstLamentAtmosphereAcceptance.Run(world,folder,check);
                if(shell.Presentation.transform.Find("ApprovedConceptPresentation")!=null)yield return FirstLamentConceptTargetAcceptance.Run(world,folder,check);
            }
            finally{File.WriteAllText(folder+"/architecture-camera.json",JsonUtility.ToJson(trace,true));}
        }
    }
}
