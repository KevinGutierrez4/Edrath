using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.InputSystem;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath
{
    public sealed class RegionalAccessAcceptance
    {
        sealed class Driver:IGameplayInputSource{public Vector2 Move;public GameplayInputFrame Frame=>new GameplayInputFrame(Move,Vector3.forward,InputCommand.None);public InputCommand ConsumePressed()=>InputCommand.None;}
        [Serializable]sealed class AccessRow{public string id;public bool startFound,landingFound,connected;public Vector3 start,landing;public float landingHeightError;}
        [Serializable]sealed class AccessReport{public string scope;public List<AccessRow> entries=new List<AccessRow>();public int motorJourneys;}
        readonly string folder;readonly Action<bool,string> assert;readonly Driver input=new Driver();readonly AccessReport report=new AccessReport{scope="Normal cumulative Boot/campaign, actual baked paths to every public porch, then production motor journeys. Setup teleports explicit; closed houses remain closed. Not human art approval."};VeldrathWorldDirector world;
        public RegionalAccessAcceptance(string path,Action<bool,string> assertion){folder=path;assert=assertion;Directory.CreateDirectory(path);}
        IEnumerator Wait(Func<bool> ready,string label,float seconds=65){float end=Time.realtimeSinceStartup+seconds;while(!ready()){if(Time.realtimeSinceStartup>end)throw new TimeoutException(label);yield return null;}}
        void Check(bool ok,string label){assert(ok,label);if(!ok)throw new InvalidOperationException(label);}
        public IEnumerator Run()
        {
            Time.timeScale=1;Application.runInBackground=true;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;world=Object.FindAnyObjectByType<VeldrathWorldDirector>();
            if(world==null||!world.Ready)
            {
                yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Menu");Check(Bootstrap.Instance.BeginCampaign(),"Normal cumulative entry for access audit");yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();return world!=null&&world.Ready&&world.Canonical!=null&&!Bootstrap.Instance.Scenes.IsLoading;},"World");
            }
            world.Canonical.AutomaticEncounters=false;var access=Object.FindAnyObjectByType<VeldrathHouseAccess>();Check(access!=null&&access.Landings.Length>=52,"Authored public access metadata in principal scenario");var player=world.Host.Arena.Player;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;player.BindInput(input,null);
            foreach(var entry in access.Landings)
            {
                var row=new AccessRow{id=entry.Id};row.startFound=NavMesh.SamplePosition(entry.Approach,out var a,.7f,NavMesh.AllAreas);row.landingFound=NavMesh.SamplePosition(entry.Platform,out var b,.7f,NavMesh.AllAreas);row.start=a.position;row.landing=b.position;row.landingHeightError=b.position.y-entry.Platform.y;var path=new NavMeshPath();row.connected=row.startFound&&row.landingFound&&NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;report.entries.Add(row);
            }
            File.WriteAllText(folder+"/AccessPaths.json",JsonUtility.ToJson(report,true));
            // The existing 0.1667m voxel bake overestimates surface Y by up to two cells. Reject ground below the porch; physical mesh contact is independently checked in EditMode and by the motor below.
            foreach(var row in report.entries)Check(row.startFound&&row.landingFound&&row.connected&&row.landingHeightError>-.08f&&row.landingHeightError<.34f,"Reachable elevated porch, not ground underneath: "+row.id+" heightError="+row.landingHeightError);
            foreach(string id in new[]{"F9Town1Building1","F9Town1Building21","F9Town2Building1"})
            {
                var entry=access.Landings.First(l=>l.BuildingId==id);var row=report.entries.Single(r=>r.id==entry.Id);input.Move=Vector2.zero;player.Teleport(entry.Approach+Vector3.up*.04f,Quaternion.identity);yield return null;var path=new NavMeshPath();Check(NavMesh.CalculatePath(row.start,row.landing,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Porch motor route "+id);float end=Time.realtimeSinceStartup+25;
                foreach(var corner in path.corners.Skip(1))while(Vector3.ProjectOnPlane(corner-player.transform.position,Vector3.up).sqrMagnitude>.0064f)
                {if(Time.realtimeSinceStartup>end)throw new TimeoutException("Actual motor blocked at "+player.transform.position+" -> "+corner+" / "+id);var d=corner-player.transform.position;input.Move=Vector2.ClampMagnitude(new Vector2(d.x,d.z)*3,1);yield return null;}
                input.Move=Vector2.zero;yield return null;Check(Mathf.Abs(player.transform.position.y-entry.Platform.y)<.2f,"Protagonist actually reaches elevated porch: "+id);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;VeldrathCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/PorchMotor-"+id+".png",1280,720);report.motorJourneys++;
            }
            File.WriteAllText(folder+"/AccessPaths.json",JsonUtility.ToJson(report,true));Check(world.Canonical.Completed==0&&!world.Canonical.Facts.BossDefeated,"Access work preserves campaign/story facts");
        }
    }
}
