using System;
using System.Text;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Learning;
using Edrath.SceneFlow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Read-only adapter. Existing quest, encounter and discovery authorities remain unchanged.
    public sealed class CampaignLearningObserver:MonoBehaviour
    {
        void OnEnable()=>PlayerGuideView.ResolvePortrait+=Portrait;
        void OnDisable()=>PlayerGuideView.ResolvePortrait-=Portrait;
        static Sprite Portrait(string id)
        {
            foreach(var a in FindObjectsByType<ArenaDirector>()){
                if(a.Profiles==null)continue;
                foreach(var p in a.Profiles)if(p && (id=="enemy:"+p.Id || id.StartsWith("attack:"+p.Id+":",StringComparison.Ordinal))){
                    if(p.DirectionalArt && p.DirectionalArt.Complete)return p.DirectionalArt.Frame(0,1);
                    if(p.Views!=null)foreach(var s in p.Views)if(s)return s;
                }
            }
            return null;
        }
        float next;VeldrathQuestWorld quests;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {if(Bootstrap.Instance?.IsWorldCampaign!=true||!PhaseSevenScenes.IsCampaignPath(scene.path))return;var go=new GameObject("CampaignLearningObservations");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<CampaignLearningObserver>();}
        void Update()
        {
            var director=PlayerLearningDirector.Current;var binding=director?.Binding;
            if(binding==null||Time.unscaledTime<next)return;next=Time.unscaledTime+.5f;
            binding.ProtectedEncounter=false;foreach(var enemy in FindObjectsByType<EnemyActor>())if(enemy.Definition!=null&&enemy.Definition.Role==EnemyRole.Boss&&enemy.Vitals!=null&&enemy.Vitals.Alive&&enemy.EncounterActive&&Vector3.Distance(binding.transform.position,enemy.transform.position)<65){binding.ProtectedEncounter=true;break;}
            quests=binding.GetComponent<VeldrathQuestWorld>();
            if(quests!=null&&quests.Ready)
            {
                director.OpenMissions=()=>quests.OpenJournal();director.MissionSummary=MissionSummary;
                if(quests.QuestContextOpen&&!quests.JournalOpen)director.Progress.Learn("interact");
                if(quests.JournalOpen)director.Progress.Learn("missions");
                var catalogue=quests.Catalogue;var session=quests.Session;
                if(session.QuestAccepted(CanonicalVeldrathDirector.ApothecaryQuest))director.Progress.Discover("npc:apothecary","Personajes","El boticario","Has hablado con el boticario de Veldrath. Su encargo de ingredientes y su tratamiento se registran en el diario de campaña.");
                foreach(var node in catalogue.nodes)if(node.npc>=0&&session.VeldrathFact(node.eventId))
                {var npc=catalogue.npcs[node.npc];director.Progress.Discover("npc:"+npc.id,"Personajes",npc.name,npc.personality+"\n\n"+npc.history+"\n\n"+npc.motivation);}
                if(session.VeldrathFact("r.tablet"))director.Progress.Discover("lore.rootseal","Mandato y sellos","El testimonio del primer sello","La tablilla encontrada tras el Vigía describe pérdida de voluntad y sacrificio. Sólo confirma lo observado allí; el origen de la primera orden sigue sin demostrarse.");
                switch(quests.SceneCode){case "d0":binding.Offer("roots");break;case "d1":binding.Offer("grove");break;case "d2":binding.Offer("pollen");break;case "d3":binding.Offer("sanctuary");break;}
                if(quests.SceneCode!="outside")director.Progress.Discover("place:"+quests.SceneCode,"Exploración",VeldrathRegionalLocations.DungeonName(quests.SceneCode=="d0"?0:quests.SceneCode=="d1"?1:quests.SceneCode=="d2"?2:3),"Has entrado en esta mazmorra. Sus pistas, conversaciones y decisiones se registran en el diario de misiones al encontrarlas.");
                if(session.VeldrathFact("g.voiceRead"))director.Progress.Discover("glossary.echo","Glosario","Eco conservado","Las voces de la Arboleda pueden conservar fragmentos. Contrasta una llamada con las pruebas físicas antes de seguirla.");
                if(session.VeldrathFact("r.tablet"))director.Progress.Discover("glossary.seal","Glosario","Sello de raíces","El sello examinado vincula un mecanismo de raíces con la pérdida de voluntad descrita en su testimonio. No demuestra todavía quién originó el ritual.");
            }
            if(Time.timeScale<=0||!binding.Player.isActiveAndEnabled||binding.Player.InputSuspended)return;
            var camera=binding.View;
            foreach(var enemy in FindObjectsByType<EnemyActor>())
            {
                if(enemy.Definition==null||enemy.Vitals==null||!enemy.Vitals.Alive||Vector3.Distance(binding.transform.position,enemy.transform.position)>18)continue;
                var at=enemy.transform.position+Vector3.up*enemy.Definition.Height*.5f;
                if(camera!=null){var view=camera.WorldToViewportPoint(at);if(view.z<0||view.x<0||view.x>1||view.y<0||view.y>1)continue;}
                int mask=binding.Player.Settings.GroundLayers;
                if(!Edrath.Weapons.WeaponCollisionQueries.ClearOfSolids(binding.transform.position+Vector3.up,at,binding.gameObject,mask))continue;
                director.Progress.Discover("enemy:"+enemy.Definition.Id,"Bestiario",enemy.Definition.DisplayName,"Has avistado esta criatura en el mundo.\n\nObserva su preparación, el momento del impacto y su recuperación. El registro no anticipa ataques ni fases que aún no has visto."+Edrath.Inventory.ForestSmith.Bestiary(enemy.Definition.Id,(int)enemy.Category));
                if(enemy.Attack?.Current!=null&&(enemy.Attack.Stage==EnemyAttackStage.Active||enemy.Attack.Stage==EnemyAttackStage.Recovery))director.Progress.Discover("attack:"+enemy.Definition.Id+":"+enemy.Attack.Current.Label,"Bestiario",enemy.Definition.DisplayName+" · "+enemy.Attack.Current.Label,"Has observado este ataque durante su ejecución.\n\n"+enemy.Attack.Current.Label+"\nObserva su señal de preparación y su recuperación antes de responder. Este registro no anticipa movimientos de fases futuras.");
                binding.Offer("enemy-levels");binding.Offer("difficulty");binding.Offer("patterns");
            }
        }
        string MissionSummary()
        {
            if(quests==null||!quests.Ready)return "El diario todavía se está preparando.";
            var text=new StringBuilder();var regional=PlayerLearningDirector.Current?.RegionalObjective;if(!string.IsNullOrWhiteSpace(regional))text.AppendLine("OBJETIVO REGIONAL ACTUAL\n\n"+regional+"\n\n");text.AppendLine("MISIONES CONOCIDAS\n");
            foreach(var q in quests.Catalogue.quests)
            {
                var state=quests.Session.VeldrathQuestStatus(q);if(state==CampaignQuestStatus.Locked||state==CampaignQuestStatus.Available)continue;
                if(q.type=="Secreto"&&!Array.Exists(q.objectives,o=>Array.Exists(o.events,id=>quests.Session.VeldrathFact(id))))continue;
                text.AppendLine((state==CampaignQuestStatus.Completed?"✓ ":"· ")+q.name);
            }
            return text.AppendLine("\nAbre el diario para ver objetivos, requisitos, testimonios y decisiones. Se usa el mismo registro de la campaña.").ToString();
        }
        void OnDestroy(){var d=PlayerLearningDirector.Current;if(d!=null){d.MissionSummary=null;d.OpenMissions=null;}}
    }
}
