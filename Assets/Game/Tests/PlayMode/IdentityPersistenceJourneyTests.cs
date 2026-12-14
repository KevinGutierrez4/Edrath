#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Edrath.Character;
using Edrath.Core;
using Edrath.Persistence;
using Edrath.SceneFlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Edrath.Tests
{
    public sealed class IdentityPersistenceJourneyTests
    {
        private string previousOverride,previousTestRoot,previousAppearanceRoot;
        private float previousTimeScale;
        private InputFocusTestScope inputScope;

        [UnitySetUp] public IEnumerator SetUp()
        {
            previousOverride=Bootstrap.PersistenceRootOverride;previousTestRoot=Bootstrap.TestPersistenceRoot;
            previousAppearanceRoot=AppearanceProfileStore.TestRoot;
            previousTimeScale=Time.timeScale;Time.timeScale=1;inputScope=new InputFocusTestScope();
            // The input helper normally isolates profiles too. This journey explicitly exercises
            // Bootstrap's two overrides, so disable only the helper's higher-priority profile root.
            AppearanceProfileStore.TestRoot=null;
            yield return null;
        }

        [UnityTest] public IEnumerator NativeVerificationOverrideStillOwnsProgressAndAppearance()
        {yield return RoundTrip(false);}
        [UnityTest] public IEnumerator EditorOverrideStillTakesPriorityOverNativeOverride()
        {yield return RoundTrip(true);}

        private static IEnumerator RoundTrip(bool editorOverride)
        {
            string root=Path.GetFullPath(Path.Combine("Temp","IdentityJourney",Guid.NewGuid().ToString("N")));
            Bootstrap.PersistenceRootOverride=editorOverride?root+"-unused":root;
            Bootstrap.TestPersistenceRoot=editorOverride?root:null;
            yield return SceneManager.LoadSceneAsync(PhaseOneScenes.Boot,LoadSceneMode.Single);
            yield return Ready(()=>Bootstrap.Instance!=null&&Bootstrap.Instance.State.Phase==GamePhase.MainMenu);
            var boot=Bootstrap.Instance;
            string progress=Path.Combine(root,"Phase1","rest-point.json"),profile=Path.Combine(root,"Appearance","profile.json");
            Assert.That(Application.productName,Is.EqualTo(GameIdentity.Title));
            Assert.That(boot.Saves.FilePath,Is.EqualTo(progress));Assert.That(AppearanceProfileStore.Open().FilePath,Is.EqualTo(profile));
            var identity=new CharacterIdentity{Name="Compatibilidad",HairStyle=4,Upper=2,Cape=1};
            AppearanceProfileStore.Save(identity);
            var data=SaveData.AtRestPoint(PhaseOneScenes.PrototypeId,PhaseOneScenes.RestPointId);data.character=identity.Copy();
            boot.Saves.Save(data);
            byte[] progressBytes=File.ReadAllBytes(progress),profileBytes=File.ReadAllBytes(profile);
            Assert.That(boot.TryContinue(),Is.True);
            yield return Ready(()=>boot.State.Phase==GamePhase.PrototypeRoom);
            var actor=UnityEngine.Object.FindAnyObjectByType<CharacterAppearance>();
            Assert.That(actor,Is.Not.Null);Assert.That(JsonUtility.ToJson(actor.Identity),Is.EqualTo(JsonUtility.ToJson(identity)));
            Assert.That(File.ReadAllBytes(progress),Is.EqualTo(progressBytes));Assert.That(File.ReadAllBytes(profile),Is.EqualTo(profileBytes));
            Assert.That(Directory.Exists(root+"-unused"),Is.False);
        }

        private static IEnumerator Ready(Func<bool> predicate)
        {
            float deadline=Time.realtimeSinceStartup+45;
            while(!predicate()){Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline),"Scene/persistence readiness");yield return null;}
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            var cleanup=SceneManager.CreateScene("IdentityJourneyCleanup");SceneManager.SetActiveScene(cleanup);
            foreach(string path in new[]{PhaseOneScenes.MainMenu,PhaseOneScenes.PrototypeRoom,PhaseOneScenes.Boot})
            {var scene=SceneManager.GetSceneByPath(path);if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);}
            Bootstrap.PersistenceRootOverride=previousOverride;Bootstrap.TestPersistenceRoot=previousTestRoot;
            inputScope?.Dispose();inputScope=null;
            AppearanceProfileStore.TestRoot=previousAppearanceRoot;Time.timeScale=previousTimeScale;
        }
    }
}
#endif
