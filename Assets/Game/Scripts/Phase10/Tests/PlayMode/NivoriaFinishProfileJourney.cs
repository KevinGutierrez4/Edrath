using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Veldrath;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace Edrath.Veldrath.Tests
{
    public sealed class NivoriaFinishProfileJourney
    {
        string oldRoot,oldAppearance,folder;VeldrathWorldDirector world;NivoriaFrontier frontier;
        IEnumerator Wait(Func<bool> predicate,string label){float end=Time.realtimeSinceStartup+100;while(!predicate()){Assert.Less(Time.realtimeSinceStartup,end,label);yield return null;}}
        [UnitySetUp]public IEnumerator Setup(){folder="ArtDirection/candidates/NivoriaFinish_v001/Evidence/Campaign-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff");Directory.CreateDirectory(folder);oldRoot=Bootstrap.TestPersistenceRoot;oldAppearance=AppearanceProfileStore.TestRoot;Bootstrap.TestPersistenceRoot=Path.GetFullPath(folder+"/Save");AppearanceProfileStore.TestRoot=Bootstrap.TestPersistenceRoot;Time.timeScale=1;CanonicalVeldrathContent.UseHistoricalReferenceHarness=false;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PhaseOneScenes.Boot,new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));yield return Wait(()=>Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading&&Bootstrap.Instance.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Boot");Assert.True(Bootstrap.Instance.BeginCampaign());yield return Ready();
            var f=world.Canonical.Facts;f.EnableRegionalCampaign();for(int i=0;i<3;i++){f.Regional.clearedEncounters[i]=3;f.Regional.mechanismProgress[i]=3;}f.Regional.airflowMask=5;f.Regional.airflowTouchedMask=7;f.totemMask=7;f.sanctuaryCleared=3;Assert.True(world.Host.Actor.Session.Claim("campaign:f7:ciervo:sap-core",0,new[]{new ItemStack("quest.nucleus_sap",1)}));f.coreClaimed=true;f.Validate();Interact(frontier.GatePosition);Assert.True(frontier.Inside);frontier.ColdPerSecond=.01f;frontier.Wolf.Vitals.ApplyInternalDamage(999,Time.time);yield return null;}
        IEnumerator Ready(){yield return Wait(()=>{world=Object.FindAnyObjectByType<VeldrathWorldDirector>();frontier=Object.FindAnyObjectByType<NivoriaFrontier>();return world!=null&&world.Ready&&frontier!=null&&frontier.Ready&&!Bootstrap.Instance.Scenes.IsLoading;},"Cumulative services");world.Canonical.AutomaticEncounters=false;var orbit=world.Host.Arena.Binding.OrbitControl;orbit.ApplyApplicationFocus(true);orbit.ResumeWorld();orbit.enabled=false;world.Host.Arena.Player.BindInput(null,null);}
        void Interact(Vector3 p){world.Host.Arena.Player.Teleport(p+Vector3.back*1.4f,Quaternion.identity);Physics.SyncTransforms();Assert.True(world.Interact(),"Interaction at "+p);}
        IEnumerator Walk(Vector3 p){int count=0;var actor=world.Host.Arena.Player;while(Vector3.ProjectOnPlane(actor.transform.position-p,Vector3.up).magnitude>.8f){Assert.Less(count++,1600,"Blocked route "+p+" at "+actor.transform.position);var d=p-actor.transform.position;actor.Step(new Vector2(d.x,d.z).normalized,1f/60);if(count%10==0)yield return null;}}
        IEnumerator Capture(string id){world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;NivoriaDiagnosticCapture.Render(world.Host.Arena.Binding.CameraRig.Output,folder+"/"+id+".png");}
        [UnityTest,Timeout(360000)]public IEnumerator MeasureExteriorAndGalleryInThreeWindowsEach(){int fps=Application.targetFrameRate,vsync=QualitySettings.vSyncCount;Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;try{world.Host.Arena.Player.Teleport(NivoriaFrontier.Origin+new Vector3(0,.05f,70),Quaternion.identity);world.Host.Arena.Binding.CameraRig.SnapToTarget();yield return null;yield return NivoriaPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder,"exterior");Interact(NivoriaFrontier.RouteMarker(0));yield return null;yield return NivoriaPerformanceWindow.Sample(world.Host.Arena.Binding.CameraRig.Output,folder,"gallery");}finally{Application.targetFrameRate=fps;QualitySettings.vSyncCount=vsync;}}
        [UnityTest,Timeout(360000)]public IEnumerator MeasureRuntimeControlHintFormattingCost()
        {
            long positiveBefore=GC.GetAllocatedBytesForCurrentThread();var positive=new byte[65536];long positiveDelta=GC.GetAllocatedBytesForCurrentThread()-positiveBefore;GC.KeepAlive(positive);bool supported=positiveDelta>=65536;
            string last=Edrath.InputSystem.EdrathControlPreferences.ControlsSummary;
            long allocated=GC.GetAllocatedBytesForCurrentThread(),ticks=System.Diagnostics.Stopwatch.GetTimestamp();
            for(int i=0;i<10;i++)last=Edrath.InputSystem.EdrathControlPreferences.ControlsSummary;
            double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-ticks)*1000d/System.Diagnostics.Stopwatch.Frequency;allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
            File.WriteAllText(folder+"/ControlHintFormatting.json","{\"calls\":10,\"allocationCounterSupported\":"+(supported?"true":"false")+",\"positiveControlBytes\":"+positiveDelta+",\"bytes\":"+(supported?allocated.ToString():"null")+",\"milliseconds\":"+ms.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"}");
            Assert.IsTrue(last.Contains("CONTROLES"));Debug.Log("[NIVORIA_HINT_COST] gcCounter="+supported+" bytes/call="+(supported?(allocated/10).ToString():"unavailable")+" ms/10="+ms);yield return null;
        }
        [UnityTest,Timeout(360000)]public IEnumerator ControlHintsRefreshImmediatelyAfterBindingSaveWithoutChangingSourceControls()
        {
            string originalKey=Edrath.InputSystem.EdrathControlPreferences.StorageKey,key="Edrath.Test.NivoriaHints."+Guid.NewGuid();var reader=Object.FindAnyObjectByType<Edrath.InputSystem.GameplayInputReader>();Assert.NotNull(reader);string originalAsset=reader.RuntimeActions.ToJson();UnityEngine.InputSystem.InputActionAsset preview=null;
            try{
                Edrath.InputSystem.EdrathControlPreferences.StorageKey=key;preview=Edrath.InputSystem.EdrathControlPreferences.CreatePreview();var action=preview.FindActionMap(Edrath.InputSystem.GameplayInputReader.MapName)["Interact"];int binding=-1;for(int i=0;i<action.bindings.Count;i++)if(Edrath.InputSystem.EdrathControlPreferences.IsDevice(action.bindings[i],false)){binding=i;break;}Assert.GreaterOrEqual(binding,0);
                string before=Edrath.InputSystem.EdrathControlPreferences.ControlsSummary;string changed=Edrath.InputSystem.EdrathControlPreferences.Display("Interact",false,"E")=="F"?"<Keyboard>/g":"<Keyboard>/f";action.ApplyBindingOverride(binding,changed);Edrath.InputSystem.EdrathControlPreferences.Save(preview);
                string after=Edrath.InputSystem.EdrathControlPreferences.ControlsSummary;Assert.AreNotEqual(before,after,"Saved mapping must invalidate display immediately");Assert.AreEqual(changed,reader.RuntimeActions.FindActionMap(Edrath.InputSystem.GameplayInputReader.MapName)["Interact"].bindings[binding].effectivePath);Assert.AreSame(after,Edrath.InputSystem.EdrathControlPreferences.ControlsSummary,"Repeated label reads reuse stable text");
            }finally{PlayerPrefs.DeleteKey(key);PlayerPrefs.Save();Edrath.InputSystem.EdrathControlPreferences.StorageKey=originalKey;reader.ReloadBindingPreferences();if(preview!=null)Object.Destroy(preview);}
            Assert.AreEqual(originalAsset,reader.RuntimeActions.ToJson(),"Original runtime assignments restored");yield return null;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;AudioListener.pause=false;if(Bootstrap.Instance!=null&&!Bootstrap.Instance.Scenes.IsLoading){Bootstrap.Instance.Scenes.TryLoadMenu();yield return Wait(()=>!Bootstrap.Instance.Scenes.IsLoading,"Cleanup");}Bootstrap.TestPersistenceRoot=oldRoot;AppearanceProfileStore.TestRoot=oldAppearance;}
    }
}
