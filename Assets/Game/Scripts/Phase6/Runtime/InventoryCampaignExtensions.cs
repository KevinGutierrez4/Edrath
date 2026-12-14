using System.Collections;
using Edrath.Core;
using Edrath.Inventory;
using Edrath.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Edrath.Phase6
{
    public sealed class InventoryCampaignExtensions:MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {if(scene.path!=PhaseOneScenes.PrototypeRoom)return;var go=new GameObject("InventoryCampaignExtensions");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<InventoryCampaignExtensions>();}
        IEnumerator Start()
        {
            InventoryRuntimeBinding actor=null;RestPoint rest=null;float until=Time.realtimeSinceStartup+5;
            while(actor==null&&Time.realtimeSinceStartup<until)
            {foreach(var root in gameObject.scene.GetRootGameObjects()){if(actor==null)actor=root.GetComponentInChildren<InventoryRuntimeBinding>();if(rest==null)rest=root.GetComponentInChildren<RestPoint>();}if(actor==null)yield return null;}
            if(actor==null)yield break;var spells=actor.gameObject.AddComponent<InventorySpellBinding>();spells.Configure(actor);
            InventoryPanel panel=null;foreach(var root in gameObject.scene.GetRootGameObjects()){panel=root.GetComponent<InventoryPanel>();if(panel!=null)break;}
            if(panel!=null&&rest!=null){var station=rest.GetComponent<InventoryWorldSource>();if(station==null)station=rest.gameObject.AddComponent<InventoryWorldSource>();station.PersistentId="campaign:workbench:prototype-room";station.Label="Mesa de descanso";station.Kind=ResourceSourceKind.Workbench;
                var contextual=InventoryStationPanel.Create(panel,actor);panel.AtStation=id=>id=="workbench"&&station.InReach(actor);panel.ContextRequested=id=>id=="workbench"&&contextual.Open(station);panel.Controls.Interact=()=>panel.OpenStation("workbench");}
        }
    }
}
