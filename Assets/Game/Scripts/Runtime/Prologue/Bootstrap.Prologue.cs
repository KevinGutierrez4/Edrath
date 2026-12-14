using System;
using System.IO;
using Edrath.Persistence;
using Edrath.Prologue;
using UnityEngine;

namespace Edrath.SceneFlow
{
    public sealed partial class Bootstrap
    {
        public PrologueSaveState PrologueState {get;private set;}
        public bool IsPrologue {get;private set;}
        bool previousCampaignArchived,completingPrologueHandoff;
        public static bool IsPrologueSnapshot(SaveData save)=>save!=null&&save.sceneId=="prologue-ruins"&&save.restPointId=="prologue-exploration"&&save.prologue!=null&&save.prologue.version==1&&save.prologue.stage<2;
        public bool BeginPrologue()
        {
            if(Scenes==null||Scenes.IsLoading||IsWorldCampaign||InCombatDemo)return false;
            var old=PrologueState;PrologueState=new PrologueSaveState();IsPrologue=true;previousCampaignArchived=false;
            var oldMandate=Mandate.Capture();Mandate.Restore(new Edrath.Mandate.MandateSaveState());
            if(Scenes.TryLoad(PrologueScenes.Village)){LastCampaignError=null;return true;}
            PrologueState=old;Mandate.Restore(oldMandate);IsPrologue=false;LastCampaignError=Scenes.LastError;return false;
        }
        bool ResumePrologue(SaveData save)
        {
            if(Scenes==null||Scenes.IsLoading||IsWorldCampaign||InCombatDemo)return false;
            var oldDifficulty=Difficulty;Difficulty=save.difficulty;var old=PrologueState;var character=Character.Copy();var weapon=WeaponState;
            PrologueState=save.prologue.Copy();SetCharacter(save.character??Character);WeaponState=(save.weapons??WeaponState).Copy();IsPrologue=true;
            if(Scenes.TryLoad(PrologueScenes.Ruins)){LastCampaignError=null;return true;}
            Difficulty=oldDifficulty;PrologueState=old;Character=character;WeaponState=weapon;IsPrologue=false;LastCampaignError=Scenes.LastError;return false;
        }
        public bool SavePrologue(PrologueSaveState value)
        {
            if(!IsPrologue||value==null||value.stage>1)return false;
            try
            {
                var snapshot=SaveData.AtRestPoint("prologue-ruins","prologue-exploration");snapshot.difficulty=Difficulty;snapshot.prologue=value.Copy();snapshot.character=Character.Copy();snapshot.weapons=WeaponState.Copy();
                // New-game progress must not erase the previous campaign's recovery copy.
                var existing=CampaignSaves.Load();
                if(!previousCampaignArchived&&existing.Success&&!IsPrologueSnapshot(existing.Data))
                {
                    string archive=CampaignSaves.FilePath+".before-prologue-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")+".json";
                    File.Copy(CampaignSaves.FilePath,archive,false);previousCampaignArchived=true;
                }
                CampaignSaves.Save(snapshot);PrologueState=value.Copy();LastCampaignError=null;return true;
            }
            catch(Exception error) when(error is IOException||error is ArgumentException||error is UnauthorizedAccessException)
            {LastCampaignError=error.Message;return false;}
        }
        public bool CompletePrologue(PrologueSaveState explored)
        {
            if(Scenes==null||Scenes.IsLoading||IsWorldCampaign)return false;
            var completed=explored.Copy();completed.stage=2;PrologueState=completed;
            Mandate.SetAvailable(true);if(!Mandate.FragmentReceived)Mandate.ReceiveFragment("prologue:first-contact","La marca permanece. El Mandato ha despertado.");
            IsPrologue=false;
            completingPrologueHandoff=true;bool entered=BeginCampaign();completingPrologueHandoff=false;if(entered)return true;
            IsPrologue=true;LastCampaignError=Scenes.LastError;return false;
        }
        public static Bootstrap PreviewFromPrologue(UnityEngine.SceneManagement.Scene source)
        {
            if(Instance!=null)return Instance;
            var root=new GameObject("Boot · Previsualización de prólogo");DontDestroyOnLoad(root);
            root.AddComponent<ProloguePreviewContext>();var boot=root.AddComponent<Bootstrap>();boot.Scenes.TryAdoptPrologue(source);boot.IsPrologue=true;boot.PrologueState=new PrologueSaveState();return boot;
        }
    }
}
