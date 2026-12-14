using System;
using System.Collections;
using System.IO;
using Edrath.CameraSystem;
using Edrath.Persistence;
using Edrath.Prologue;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Learning
{
    [DefaultExecutionOrder(990)]public sealed class PlayerLearningDirector:MonoBehaviour
    {
        public static PlayerLearningDirector Current=>Bootstrap.Instance!=null?Bootstrap.Instance.GetComponent<PlayerLearningDirector>():null;
        public LearningProgress Progress{get;}=new LearningProgress();
        public PlayerLearningBinding Binding{get;private set;}
        public Action OpenMissions;
        public Func<string> MissionSummary;
        public string RegionalObjective;
        Bootstrap boot;float scanAt,knowledgeDue;bool wasVillage,hasCheckpoint,pendingKnowledge,writingKnowledge;
        public string LastPersistenceError{get;private set;}
        public void Initialize(Bootstrap owner)
        {boot=owner;SceneManager.sceneLoaded+=SceneLoaded;SaveStore.PreparingSave+=BeforeSave;SaveStore.Saved+=AfterSave;Progress.Changed+=KnowledgeChanged;}
        public void BeginCampaign(SaveData snapshot,bool fromPrologue,bool restoring)
        {if(!fromPrologue)Progress.Restore(snapshot.learning);hasCheckpoint=restoring||fromPrologue;pendingKnowledge=false;}
        void SceneLoaded(Scene scene,LoadSceneMode mode)
        {
            if(scene.path==PrologueScenes.Village){Progress.Restore(null);wasVillage=true;hasCheckpoint=false;}
            else if(scene.path==PrologueScenes.Ruins)
            {if(!wasVillage){var saved=boot.CampaignSaves.Load();hasCheckpoint=saved.Success&&Bootstrap.IsPrologueSnapshot(saved.Data);Progress.Restore(hasCheckpoint?saved.Data.learning:null);}wasVillage=false;}
            PlayerGuideView.FindOpen()?.Close();Binding=null;scanAt=0;OpenMissions=null;MissionSummary=null;RegionalObjective=null;
        }
        void BeforeSave(SaveStore store,SaveData data)
        {
            if(writingKnowledge||boot==null||store.FilePath!=boot.CampaignSaves.FilePath||data==null||!boot.IsWorldCampaign&&!boot.IsPrologue)return;
            if(boot.IsWorldCampaign){var committed=new LearningProgress();committed.Restore(Progress.Capture());if(Progress.Shown("save"))committed.Learn("save");committed.Discover("system.save","Exploración","Descansos y guardado","Has guardado un descanso de campaña. La carga recupera ese punto y el progreso registrado allí.");data.learning=committed.Capture();}
            else data.learning=Progress.Capture();
        }
        void AfterSave(SaveStore store,SaveData data)
        {
            if(writingKnowledge||boot==null||store.FilePath!=boot.CampaignSaves.FilePath)return;
            hasCheckpoint=true;
            if(boot!=null&&boot.IsWorldCampaign&&store.FilePath==boot.CampaignSaves.FilePath)
            {if(Progress.Shown("save"))Progress.Learn("save");Progress.Discover("system.save","Exploración","Descansos y guardado","Has guardado un descanso de campaña. La carga recupera ese punto y el progreso registrado allí.");}
        }
        void Update()
        {
            if(boot!=null&&!boot.Scenes.IsLoading&&pendingKnowledge&&hasCheckpoint&&Time.unscaledTime>=knowledgeDue&&(boot.IsWorldCampaign||boot.IsPrologue))FlushKnowledge();
            if(boot==null||boot.Scenes.IsLoading||Time.unscaledTime<scanAt)return;scanAt=Time.unscaledTime+.3f;
            if(!boot.IsWorldCampaign&&!boot.IsPrologue)return;
            if(Binding==null)foreach(var player in FindObjectsByType<Edrath.Player.ProtagonistController>())
            {
                if(!player.isActiveAndEnabled||(player.InputSource as Edrath.InputSystem.GameplayInputReader)?.RuntimeActions==null)continue;
                var exploration=player.GetComponentInParent<PrologueExplorationBinding>()??FindAnyObjectByType<PrologueExplorationBinding>();
                if(boot.IsPrologue&&(exploration==null||!exploration.Ready))continue;
                Binding=player.GetComponent<PlayerLearningBinding>()??player.gameObject.AddComponent<PlayerLearningBinding>();Binding.Bind(this);break;
            }
        }
        void KnowledgeChanged(){pendingKnowledge=true;knowledgeDue=Time.unscaledTime+1.5f;}
        void FlushKnowledge()
        {
            // Only the learning envelope changes. Position, encounters, inventory and resources
            // remain those of the last real checkpoint; this never advances world progress.
            try
            {
                var checkpoint=boot.CampaignSaves.Load();if(!checkpoint.Success){LastPersistenceError="No se pudo actualizar el aprendizaje. Usa un descanso válido.";knowledgeDue=Time.unscaledTime+5;return;}
                checkpoint.Data.learning=Progress.Capture();writingKnowledge=true;boot.CampaignSaves.Save(checkpoint.Data);pendingKnowledge=false;LastPersistenceError=null;
            }
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){LastPersistenceError="No se pudo guardar el aprendizaje: "+e.Message;knowledgeDue=Time.unscaledTime+5;}
            finally{writingKnowledge=false;}
        }
        public void ReviewMissions()
        {
            PlayerGuideView.FindOpen()?.Close();Binding?.Orbit?.ResumeWorld();
            StartCoroutine(OpenMissionWhenReady());
        }
        IEnumerator OpenMissionWhenReady()
        {float end=Time.unscaledTime+3;while(Time.unscaledTime<end){if(Binding==null)yield break;if(!Binding.Player.InputSuspended&&Time.timeScale>0){OpenMissions?.Invoke();yield break;}yield return null;}}
        void OnApplicationQuit(){if(pendingKnowledge&&hasCheckpoint&&boot!=null&&(boot.IsWorldCampaign||boot.IsPrologue))FlushKnowledge();}
        void OnDestroy(){Progress.Changed-=KnowledgeChanged;SceneManager.sceneLoaded-=SceneLoaded;SaveStore.PreparingSave-=BeforeSave;SaveStore.Saved-=AfterSave;}
    }
}
