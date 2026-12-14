using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Xalkora
{
    // Bind regional bosses to the existing campaign HUD; never add a competing Canvas or input owner.
    [DefaultExecutionOrder(950)]public sealed class XalkoraCombatHud:MonoBehaviour
    {
        XalkoraFrontier frontier;RectTransform panel,fill,encounter;UnityEngine.UI.Text label;bool owned;
        public bool Bound=>panel!=null&&fill!=null&&label!=null;
        public void Initialize(XalkoraFrontier owner){frontier=owner;}
        void LateUpdate()
        {
            if(frontier==null)return;
            if(!Bound){var canvas=frontier.World.Host.Arena.GetComponent<ArenaHud>()?.Canvas;if(canvas==null)return;panel=canvas.transform.Find("Boss") as RectTransform;fill=canvas.transform.Find("Boss/BossLife/Fill") as RectTransform;label=canvas.transform.Find("Boss/BossLabel")?.GetComponent<UnityEngine.UI.Text>();encounter=canvas.transform.Find("Encounter") as RectTransform;if(!Bound)return;}
            if(!frontier.Inside){if(owned){panel.gameObject.SetActive(false);owned=false;}return;}
            owned=true;var boss=frontier.Content?.Guardian;bool visible=boss!=null&&boss.isActiveAndEnabled&&boss.Vitals.Alive&&Vector3.Distance(frontier.transform.position,boss.transform.position)<30;panel.gameObject.SetActive(visible);if(!visible)return;
            label.text=boss.Definition.DisplayName+" · Nv. "+boss.Level+" · "+boss.Brain.Phase+" / 2";var life=boss.GetComponent<XalkoraEnemyLife>();
            if(boss.Definition.Id.EndsWith("matriarca-prismatica"))label.text+="\n"+(boss.Attack.Stage==EnemyAttackStage.Recovery?"Coraza abierta":life.Shell==0?"Jade · vulnerable a magia":life.Shell==1?"Violeta · vulnerable a golpes":"Ámbar · defensas equilibradas");
            fill.anchorMax=new Vector2(Mathf.Clamp01(boss.Vitals.Health.Fraction),1);if(encounter!=null){encounter.offsetMin=new Vector2(-205,-188);encounter.offsetMax=new Vector2(205,-112);}
        }
        void OnDisable(){if(owned&&panel!=null)panel.gameObject.SetActive(false);owned=false;}
    }
}
