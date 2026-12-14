using System;
using System.Collections;
using System.IO;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Character;
using Edrath.Core;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Edrath.Verification
{
    public sealed partial class StandaloneVerificationRunner
    {
        private bool reopenProfile;
        private IEnumerator ReopenAppearanceJourney()
        {
            string root=Bootstrap.PersistenceRootOverride;
            string expected=File.ReadAllText(Path.Combine(root,"appearance-expected.json"));
            string profilePath=Path.Combine(root,"Appearance","profile.json"),progressPath=Path.Combine(root,"Phase1","rest-point.json");
            string profile=File.ReadAllText(profilePath),progress=File.ReadAllText(progressPath);
            float deadline=Time.realtimeSinceStartup+45;
            while(Bootstrap.Instance==null||Bootstrap.Instance.State.Phase!=GamePhase.MainMenu){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Reopen boot");yield return null;}
            yield return new WaitForEndOfFrame();
            Add("Fresh process loads the previous confirmed profile",JsonUtility.ToJson(Bootstrap.Instance.Character)==expected,"Independent executable process; no character identity retained in memory from the first run.");
            originalSettings=UnityEngine.InputSystem.InputSystem.settings;isolatedSettings=Instantiate(originalSettings);isolatedSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;UnityEngine.InputSystem.InputSystem.settings=isolatedSettings;mouse=UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            var menu=FindAnyObjectByType<MainMenuView>();
            yield return ClickAppearanceButton(menu.BeginButton);var creator=FindAnyObjectByType<CharacterCreatorView>();
            Add("Fresh process creator preloads the saved appearance",creator!=null&&JsonUtility.ToJson(creator.Draft)==expected,"Real mouse Begin; draft retains hair, color, clothing and accessory fields.");
            CaptureScreen("70-reopened-creator");
            // Cancel is located by its explicit contract, independent of the category page.
            var cancel=Array.Find(creator.GetComponentsInChildren<UnityEngine.UI.Button>(),b=>b.name=="Cancel");
            yield return ClickAppearanceButton(cancel);yield return ClickAppearanceButton(menu.ContinueButton);
            deadline=Time.realtimeSinceStartup+30;while(Bootstrap.Instance.State.Phase!=GamePhase.PrototypeRoom){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Reopen continue");yield return null;}yield return null;yield return new WaitForEndOfFrame();
            SelectPreviousCameraRegression();var actor=FindAnyObjectByType<ProtagonistController>();var appearance=actor.GetComponent<CharacterAppearance>();
            Add("Fresh process continue restores the selected modular parts",JsonUtility.ToJson(appearance.Identity)==expected&&appearance.LayerRenderer(AppearanceLayer.Hair).enabled&&appearance.LayerRenderer(AppearanceLayer.Cape).enabled,"Actual Boot/MainMenu/Continue/PrototypeRoom in the second native process.");
            Add("Reopening does not overwrite profile or rest checkpoint",File.ReadAllText(profilePath)==profile&&File.ReadAllText(progressPath)==progress,"Only reads and a cancelled editor; the later cosmetic choice remains separate from the older rest snapshot.");
            CaptureScreen("71-reopened-modular-world");
            var rig=FindAnyObjectByType<ThirdPersonCameraRig>();var avatar=actor.GetComponent<PixelMotionAvatar>();
            foreach(var size in new[]{new Vector2Int(1280,960),new Vector2Int(1920,1080),new Vector2Int(2560,1080),new Vector2Int(900,1600)}){CaptureWorld(rig,avatar,size,"reopened-world");yield return null;}
        }
    }
}
