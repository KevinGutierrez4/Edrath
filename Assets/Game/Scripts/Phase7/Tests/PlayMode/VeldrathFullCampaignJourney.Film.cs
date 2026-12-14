using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.InputSystem;
using Edrath.Inventory;
using Edrath.Persistence;
using Edrath.Player;
using Edrath.Prologue;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class VeldrathFullCampaignJourney
    {
        [UnityTest,Timeout(2700000)]public IEnumerator Film0()=>Tour(0);
        [UnityTest,Timeout(2700000)]public IEnumerator Film1()=>Tour(1);
        [UnityTest,Timeout(2700000)]public IEnumerator Film2()=>Tour(2);
        [UnityTest,Timeout(2700000)]public IEnumerator Film3()=>Tour(3);
        Action closeMovie;
        IEnumerator Tour(int d){
            yield return BindWorld(PhaseSevenScenes.Reference);
            SeedActualVisitedFacts();
            H.Arena.Player.Teleport(C.RegionalEntrancePosition(d)+Vector3.up*.1f,Quaternion.identity);
            yield return null;
            string trackedId=quests.TrackedQuestId;
            Assert.True(C.TravelRegionalDungeon(d));
            yield return BindWorld(d==3?PhaseSevenScenes.Sanctuary:PhaseSevenScenes.LocalDungeonPath(d));
            yield return Wait(()=>H.Actor.GetComponent<PilgrimWing>()!=null,"Architecture");
            var rig=H.Arena.Binding.CameraRig;
            var view=rig.Output;
            var hud=H.Arena.GetComponent<ArenaHud>().Canvas;
            hud.renderMode=RenderMode.ScreenSpaceCamera;hud.worldCamera=view;
            hud.planeDistance=view.nearClipPlane+.15f;
            var scaler=hud.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor=.75f;
            view.cullingMask|=1<<hud.gameObject.layer;
            var proc=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{
                FileName="ffmpeg.exe",UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                Arguments="-loglevel error -y -f rawvideo -pix_fmt rgb24 -s 960x540 -r 15 -i pipe:0 -vf vflip -an -c:v libx264 -threads 3 -preset veryfast -crf 22 -pix_fmt yuv420p -movflags +faststart \""+Path.GetFullPath(root)+"/D"+(d+1)+".mp4\""});
            var rt=RenderTexture.GetTemporary(960,540,24,RenderTextureFormat.ARGB32);
            var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
            var prev=Time.captureDeltaTime;
            Time.captureDeltaTime=1f/15;
            var capture=H.Arena.Player.StartCoroutine(Frames());
            IEnumerator Frames(){
                byte[] data=new byte[960*540*3];
                while(view!=null){
                    yield return null;
                    if(view==null)yield break;
                    var last=RenderTexture.active;var target=view.targetTexture;var aspect=view.aspect;
                    try{
                        view.targetTexture=rt;view.aspect=16f/9;
                        Canvas.ForceUpdateCanvases();view.Render();RenderTexture.active=rt;
                        tex.ReadPixels(new Rect(0,0,960,540),0,0,false);
                        tex.GetRawTextureData<byte>().CopyTo(data);
                        proc.StandardInput.BaseStream.Write(data,0,data.Length);
                    }finally{view.targetTexture=target;view.aspect=aspect;RenderTexture.active=last;}
                }
            }
            closeMovie=()=>{if(view!=null)H.Arena.Player.StopCoroutine(capture);Time.captureDeltaTime=prev;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);proc.StandardInput.Close();proc.WaitForExit();proc.Dispose();};
            try{
                yield return WalkWing(true);
                yield return VisitNodes(d);yield return Encounter(1);yield return VisitNodes(d);
                if(d==0)foreach(int i in new[]{0,2,1})yield return Mechanism(C.TotemPositions[i],()=>C.InteractSpecial(),"root-totem "+i);
                if(d==1)for(int crossing=0;crossing<3;crossing++){var hint=Resources.Load<GroveWhisperLibrary>("F9GroveWhispers").Hints.First(h=>h.Crossing==crossing&&h.TrueHint);yield return Walk(C.TotemPositions[crossing*2+hint.Route]);Assert.That(C.InteractSpecial(),Is.True);Assert.That(C.FollowCurrentWhisper(),Is.True);yield return null;quests.SyncExistingCampaign();yield return VisitNodes(d);}
                if(d==2)yield return Mechanism(C.TotemPositions[0],()=>C.InteractSpecial(),"pollen-vent0");
                if(d==3){yield return Walk(new Vector3(0,0,23),.1f);input.Move=Vector2.up;yield return new WaitForSeconds(.7f);input.Move=Vector2.zero;Assert.That(H.Arena.State,Is.Not.EqualTo(ArenaState.Fighting),"Closed seal0 door cannot start room2 combat");Log("closed-door-does-not-trigger-next-room distance="+Vector3.ProjectOnPlane(H.Actor.transform.position-world.EncounterTriggers[1],Vector3.up).magnitude);Capture("Sanctuary-first-door-closed");yield return Mechanism(C.TotemPositions[0],()=>C.ActivateTotem(0),"sanctuary-seal0");}
                yield return VisitNodes(d);yield return Rest();yield return Encounter(2);yield return VisitNodes(d);
                if(d==2){yield return Mechanism(C.TotemPositions[1],()=>C.InteractSpecial(),"pollen-vent1-extract");if((C.Facts.Regional.airflowMask&2)!=0)Assert.That(C.InteractSpecial(),Is.True);yield return Mechanism(C.TotemPositions[2],()=>C.InteractSpecial(),"pollen-vent2");}
                if(d==3){yield return Mechanism(C.TotemPositions[1],()=>C.ActivateTotem(1),"sanctuary-seal1");yield return Mechanism(C.TotemPositions[2],()=>C.ActivateTotem(2),"sanctuary-seal2");yield return Mechanism(C.SanctuaryMemoryPosition,()=>C.ExamineSanctuaryMemory(),"sanctuary-memory");}
                else yield return Mechanism(VeldrathDungeonDefinition.Load(d).SecretPosition,()=>C.InteractSpecial(),"legacy-secret");
                yield return VisitNodes(d);yield return Rest();yield return Encounter(3);yield return VisitNodes(d);
                if(d==3){yield return Walk(new Vector3(0,.08f,63));Assert.That(C.ClaimCore(),Is.True);Assert.That(C.ClaimCore(),Is.False);quests.SyncExistingCampaign();yield return VisitNodes(d);}
                
                yield return new WaitForSeconds(1);
                SaveMeasurements();
            }finally{
                closeMovie?.Invoke();closeMovie=null;
            }
            var end=Object.FindAnyObjectByType<DungeonCompositionPresentation>();
            if(end!=null&&C.CompletedDungeonExitAvailable){yield return Walk(end.ExitAnchor);Assert.True(C.TryUseCompletedDungeonExit());}
            else{yield return Walk(C.PortalPosition);Assert.True(C.InteractSpecial());}
            yield return BindWorld(PhaseSevenScenes.Reference);
            Assert.IsEmpty(errors);
            Log("film-complete");
        }
        IEnumerator WalkWing(bool record=false){
            yield return Wait(()=>H.Actor.GetComponent<PilgrimWing>()!=null,"Passage");
            var wing=H.Actor.GetComponent<PilgrimWing>();
            if(!record&&!wing.Inside)yield break;
            Assert.True(wing.Inside,"Start in new wing "+H.Actor.transform.position);
            var rig=H.Arena.Binding.CameraRig;
            var control=H.Arena.Binding.OrbitControl;control.enabled=false;rig.UseFreeOrbit();
            float yaw=0,length=0;
            for(int i=wing.Step;i<4;i++){
                var p=new NavMeshPath();
                Assert.True(NavMesh.SamplePosition(H.Actor.transform.position,out var hit,2,NavMesh.AllAreas),"From "+H.Actor.transform.position);
                Assert.True(NavMesh.CalculatePath(hit.position,wing.Destination,NavMesh.AllAreas,p),"To "+wing.Destination);
                Assert.AreEqual(NavMeshPathStatus.PathComplete,p.status,"From "+hit.position+" to "+wing.Destination);
                Log("path "+i+" "+string.Join(" ",p.corners.Select(c=>c.ToString())));
                foreach(var corner in p.corners.Skip(1)){
                    float until=Time.time+40;
                    var last=H.Actor.transform.position;
                    while(true){
                        var here=H.Actor.transform.position;
                        length+=Vector3.Distance(last,here);last=here;
                        var dir=Vector3.ProjectOnPlane(corner-here,Vector3.up);
                        if(dir.magnitude<.38f)break;
                        Assert.Less(Time.time,until,"Stuck "+here+" -> "+corner);
                        Move(H.Arena.Player,corner);input.Aim=dir.normalized;
                        yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,115*Time.deltaTime);
                        if(!rig.IsFreeOrbit)rig.UseFreeOrbit();rig.SetOrbitAngles(yaw,18);
                        yield return null;
                    }
                }
                input.Move=Vector2.zero;yield return new WaitForSeconds(.45f);
                Log("station "+i+" at "+H.Actor.transform.position+" metres "+length);
                Assert.True(world.Interact(),"Activation "+wing.Prompt);
                yield return null;
                if(i<3)Assert.AreEqual(i+1,wing.Step);
            }
            Assert.False(wing.Inside);
            rig.UseFreeOrbit();rig.SetOrbitAngles(0,21);rig.SnapToTarget();control.enabled=true;
        }
    }
}
