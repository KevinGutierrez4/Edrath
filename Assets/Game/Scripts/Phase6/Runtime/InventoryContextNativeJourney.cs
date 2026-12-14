using System;
using System.Collections;
using System.Linq;
using Edrath.Inventory;
using UnityEngine;
using Edrath.SceneFlow;
using Edrath.Core;
namespace Edrath.Phase6
{
    public sealed partial class InventoryNativeVerification
    {
        IEnumerator ContextJourney()
        {
            CheckThat(host.SaveTrial(),"Context acceptance checkpoint uses isolated real SaveStore");
            CheckThat(host.Panel.Open(),"Independent inventory opens without station");yield return null;Capture("Context","Inventory");yield return CaptureActualContextWindow("Inventory");host.Panel.Close();
            foreach(var kind in new[]{ResourceSourceKind.Chest,ResourceSourceKind.Workbench,ResourceSourceKind.Blacksmith,ResourceSourceKind.Merchant,ResourceSourceKind.Quest})
            {
                var source=host.Sources.Find(s=>s.Kind==kind);host.Arena.Player.Teleport(source.transform.position+Vector3.back*1.2f,Quaternion.identity);yield return new WaitForSeconds(.2f);
                CheckThat(host.Stations.Open(source),"Context opens "+kind);yield return null;
                CheckThat(!host.Panel.transform.Find("InventoryPanel").gameObject.activeInHierarchy,"No general inventory under "+kind);
                CheckThat(host.Stations.transform.Cast<Transform>().Count(t=>t.gameObject.activeSelf)==1,"Exactly one contextual window "+kind);
                CheckThat(host.Arena.Player.InputSuspended&&host.Panel.IsOpen,"Existing movement/input lease held "+kind);
                CheckThat(!host.Stations.Open(source),"Duplicate interaction refused "+kind);
                if(kind==ResourceSourceKind.Chest)
                {
                    int before=host.Actor.Session.Count("material.coins");CheckThat(host.Actor.Session.Transfer(source.PersistentId,"material.coins",7,false),"Chest withdraw seven");CheckThat(host.Actor.Session.Count("material.coins")==before+7,"Withdrawal updates shared wallet");
                    CheckThat(host.Actor.Session.Transfer(source.PersistentId,"material.coins",3,true),"Chest deposit three");CheckThat(host.Actor.Session.Count("material.coins")==before+4,"Deposit subtracts exact quantity");
                    string saved=JsonUtility.ToJson(host.Actor.Session.Capture());CheckThat(!host.Actor.Session.Transfer(source.PersistentId,"material.coins",-1,true)&&!host.Actor.Session.Transfer(source.PersistentId,"material.coins",1000,false)&&JsonUtility.ToJson(host.Actor.Session.Capture())==saved,"Invalid transfer is atomic and never duplicates");
                    yield return new WaitForSeconds(.8f);CheckThat(!source.GetComponent<InventoryPropView>().IsOpening,"Context lid finishes opening");
                }
                Capture("Context",kind.ToString());yield return CaptureActualContextWindow(kind.ToString());host.Panel.Close();yield return null;CheckThat(!host.Panel.IsOpen&&!host.Arena.Player.InputSuspended&&!host.Stations.ActiveKind.HasValue,"Context close restores control "+kind);
            }
            foreach(var kind in new[]{ResourceSourceKind.Mineral,ResourceSourceKind.Plant})
            {
                var source=host.Sources.Find(s=>s.Kind==kind);host.Arena.Player.Teleport(source.transform.position+Vector3.back*1.2f,Quaternion.identity);yield return null;
                CheckThat(source.TryCollect(host.Actor)&&source.Exhausted(host.Actor),"Gather exhausts "+kind);CheckThat(!source.TryCollect(host.Actor),"Depleted node refuses repeat "+kind);yield return new WaitForSeconds(.3f);CheckThat(!source.GetComponent<InventoryPropView>().Gatherable.activeSelf,"Harvest animation removes depleted model "+kind);Capture("Context",kind+"-depleted");
                int xp=host.Actor.Session.Experience;host.Actor.Session.Tick(31);CheckThat(!source.Exhausted(host.Actor)&&source.GetComponent<InventoryPropView>().Gatherable.activeSelf,"Regenerated model visible "+kind);Capture("Context",kind+"-regenerated");CheckThat(source.TryCollect(host.Actor)&&host.Actor.Session.Experience==xp,"Configured regeneration yields material without farming discovery XP "+kind);
            }
            CheckThat(host.LoadTrial(),"Restore acceptance checkpoint without touching campaign save");
        }
        IEnumerator CaptureActualContextWindow(string name)
        {
            if(Application.isEditor||Application.isBatchMode)yield break;
            string folder=System.IO.Path.Combine(output,"WindowsUI");System.IO.Directory.CreateDirectory(folder);string path=System.IO.Path.Combine(folder,name+".png");
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            yield return Wait(()=>System.IO.File.Exists(path),"Actual Windows UI capture "+name);
            CheckThat(System.IO.File.ReadAllBytes(path).Length>1000,"Native window PNG recorded "+name);
        }
        IEnumerator CampaignContextJourney()
        {
            var boot=Bootstrap.Instance;CheckThat(boot.Scenes.TryLoadPrototype(),"Original PrototypeRoom loads for contextual rest regression");
            InventoryRuntimeBinding actor=null;InventoryPanel panel=null;InventoryStationPanel context=null;InventoryWorldSource source=null;
            yield return Wait(()=>{actor=UnityEngine.Object.FindAnyObjectByType<InventoryRuntimeBinding>();panel=UnityEngine.Object.FindAnyObjectByType<InventoryPanel>();context=UnityEngine.Object.FindAnyObjectByType<InventoryStationPanel>();source=UnityEngine.Object.FindObjectsByType<InventoryWorldSource>().FirstOrDefault(s=>s.Kind==ResourceSourceKind.Workbench);return !boot.Scenes.IsLoading&&actor!=null&&actor.Session!=null&&panel!=null&&context!=null&&source!=null;},"Original rest workbench adapter");
            var player=actor.GetComponent<Edrath.Player.ProtagonistController>();var binding=UnityEngine.Object.FindAnyObjectByType<Edrath.Player.ProtagonistSceneBinding>();if(binding!=null&&binding.OrbitControl!=null)binding.OrbitControl.enabled=false;
            player.Teleport(source.transform.position+Vector3.back*1.2f,Quaternion.identity);Physics.SyncTransforms();
            CheckThat(panel.OpenStation("workbench"),"Original rest opens exclusive crafting view");yield return null;
            CheckThat(context.ActiveKind==ResourceSourceKind.Workbench&&!panel.transform.Find("InventoryPanel").gameObject.activeInHierarchy,"Campaign also avoids generic inventory at station");
            yield return CaptureActualContextWindow("CampaignWorkbench");panel.Close();CheckThat(!player.InputSuspended&&!panel.IsOpen,"Campaign context returns original controls");
            CheckThat(boot.Scenes.TryLoadMenu(),"Campaign regression returns to menu without writing a save");yield return Wait(()=>!boot.Scenes.IsLoading&&boot.Scenes.CurrentContentPath==PhaseOneScenes.MainMenu,"Campaign regression cleanup");
        }
    }
}
