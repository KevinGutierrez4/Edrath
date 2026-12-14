using System;
using System.Collections;
using Edrath.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.SceneFlow
{
    [DisallowMultipleComponent]
    public sealed class SceneLoader : MonoBehaviour
    {
        private GameState state;
        private Scene content;
        public bool IsLoading { get; private set; }
        public string Destination { get; private set; } = string.Empty;
        public float Progress { get; private set; }
        public string CurrentContentPath => content.IsValid() ? content.path : string.Empty;
        public string LastError { get; private set; }
        public event Action ContentChanged;
        public void Initialize(GameState value) => state = value ?? throw new ArgumentNullException(nameof(value));
        public bool TryLoadMenu() => TryLoad(PhaseOneScenes.MainMenu);
        public bool TryLoadPrototype() => TryLoad(PhaseOneScenes.PrototypeRoom);

        // Direct authoring preview can start without Boot. Adopt only a known prologue scene;
        // the same additive loader still owns the transition and unloads the source.
        public bool TryAdoptPrologue(Scene scene)
        {
            if (state == null || IsLoading || !scene.IsValid() || !scene.isLoaded ||
                !Edrath.Prologue.PrologueScenes.Contains(scene.path) ||
                (content.IsValid() && content.isLoaded && content != scene)) return false;
            content = scene;
            state.Set(GamePhase.PrototypeRoom);
            return true;
        }

        public bool TryLoad(string path)
        {
            if (IsLoading || state == null) return false;
            bool prologue = Edrath.Prologue.PrologueScenes.Contains(path);
            bool available = SceneUtility.GetBuildIndexByScenePath(path) >= 0;
#if UNITY_EDITOR
            // Preview only. Player builds still require explicit build registration.
            available |= prologue && UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path) != null;
#endif
            if ((path != PhaseOneScenes.MainMenu && path != PhaseOneScenes.PrototypeRoom && path != PhaseFourScenes.CombatDemo && path != Edrath.Mandate.PhaseFiveScenes.Demo && path != Edrath.Inventory.PhaseSixScenes.Demo && !PhaseSevenScenes.IsCampaignPath(path) && !prologue) || !available)
            { LastError = "Unregistered content scene: " + path; return false; }
            if (CurrentContentPath == path) return true;
            Destination = path;
            IsLoading = true;
            LastError = null;
            StartCoroutine(Load(path));
            return true;
        }

        private IEnumerator Load(string path)
        {
            GamePhase previous = state.Phase;
            Scene old = content;
            GameObject[] oldRoots = old.IsValid() && old.isLoaded ? old.GetRootGameObjects() : Array.Empty<GameObject>();
            var active = new bool[oldRoots.Length];
            for (int i = 0; i < oldRoots.Length; i++) { active[i] = oldRoots[i].activeSelf; oldRoots[i].SetActive(false); }
            state.Set(GamePhase.Loading);
            Progress = 0;
            // Present the overlay before the first heavy scene operation.
            yield return null;
            AsyncOperation operation = null;
            try
            {
#if UNITY_EDITOR
                if (Edrath.Prologue.PrologueScenes.Contains(path) && SceneUtility.GetBuildIndexByScenePath(path) < 0)
                    operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Additive));
                else
#endif
                    operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
            }
            catch (Exception error) { LastError = error.Message; }
            if (operation == null)
            {
                Restore(oldRoots, active, previous);
                yield break;
            }
            while (!operation.isDone) { Progress = operation.progress * .85f; yield return null; }
            Scene arrived = SceneManager.GetSceneByPath(path);
            if (!arrived.IsValid() || !arrived.isLoaded)
            {
                LastError = "Scene did not become ready: " + path;
                Restore(oldRoots, active, previous);
                yield break;
            }
            Progress = .85f;
            content = arrived;
            SceneManager.SetActiveScene(content);
            if (old.IsValid() && old.isLoaded)
            {
                var unload = SceneManager.UnloadSceneAsync(old);
                if (unload != null) while (!unload.isDone) { Progress = .85f + .09f * unload.progress; yield return null; }
            }
            // Release assets belonging only to the unloaded content. Live services and
            // the new scene retain their references; loading remains one operation.
            Progress = .94f;
            var release = Resources.UnloadUnusedAssets();
            while (!release.isDone) { Progress = .94f + .05f * release.progress; yield return null; }
            Progress = 1;
            IsLoading = false;
            state.Set(path == PhaseOneScenes.MainMenu ? GamePhase.MainMenu : GamePhase.PrototypeRoom);
            ContentChanged?.Invoke();
        }

        private void Restore(GameObject[] roots, bool[] active, GamePhase previous)
        {
            for (int i = 0; i < roots.Length; i++) if (roots[i] != null) roots[i].SetActive(active[i]);
            IsLoading = false;
            state.Set(previous);
        }
    }
}
