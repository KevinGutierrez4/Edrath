using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.InputSystem;
using Edrath.Player;
using Edrath.SceneFlow;
using Edrath.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Edrath.Verification
{
    // Opt-in executable acceptance journey. No object or override exists without the CLI flag.
    public sealed partial class StandaloneVerificationRunner : MonoBehaviour
    {
        [Serializable] private sealed class Check { public string name, detail; public bool passed; }
        [Serializable] private sealed class Verdict
        {
            public string utc, unityVersion, graphics, scene, outputDirectory, error;
            public bool success,completeScope; public int frames, gameErrors, externalTelemetryWarnings;
            public string scope="Full",deferredReason;public string[] deferredChecks=Array.Empty<string>();
            public List<Check> checks = new List<Check>();
        }
        private string directory;
        private readonly Verdict verdict = new Verdict();
        private int startFrame;
        private bool finished;
        private Keyboard keyboard;
        private Gamepad pad;
        private Mouse mouse;
        private string capturePrefix="";
        private InputSettings originalSettings, isolatedSettings;
        private bool deferNativeFocus;
        private bool defaultIdentitySmoke;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs(); int smoke=Array.IndexOf(args,"-edrath-default-identity-smoke");int flag = smoke>=0?smoke:Array.IndexOf(args, "-edrath-verify");
            if (flag < 0 || flag + 1 >= args.Length) return;
            string output = Path.GetFullPath(args[flag + 1]);
            if (File.Exists(Path.Combine(output, "result.json"))) { Application.Quit(13); return; }
            Directory.CreateDirectory(output);
            int reopen=Array.IndexOf(args,"-edrath-reopen-profile");
            Bootstrap.PersistenceRootOverride = smoke>=0?null:reopen>=0&&reopen+1<args.Length?Path.GetFullPath(args[reopen+1]):Path.Combine(output, "persistent");
            Application.runInBackground = true;
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            var root = new GameObject("StandaloneVerification_ExplicitCommandLineOnly");
            DontDestroyOnLoad(root);
            var runner = root.AddComponent<StandaloneVerificationRunner>(); runner.directory = output;
            runner.defaultIdentitySmoke=smoke>=0;if(runner.defaultIdentitySmoke)runner.verdict.scope="IdentityDefaultReadOnly";
            runner.deferNativeFocus=Array.IndexOf(args,"-edrath-defer-focus")>=0;
            if(runner.deferNativeFocus){runner.verdict.scope="CoreWithFocusDeferred";runner.verdict.deferredChecks=new[]{"NativeWindowFocusJourney"};runner.verdict.deferredReason="User explicitly deferred Alt+Tab on2026-11-07 to prioritize head/torso posture and finish remaining work. OS focus is not executed or approved in this scope.";}
            runner.reopenProfile=reopen>=0;
            runner.startFrame = Time.frameCount;
            Application.logMessageReceived += runner.OnLog;
        }
        private void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (message.Contains("Failed to connect") && (message.Contains("engine-data.unity3d.com") ||
                message.Contains("config.uca.cloud.unity3d.com") || message.Contains("cdp.cloud.unity3d.com")))
                verdict.externalTelemetryWarnings++;
            else { verdict.gameErrors++; File.AppendAllText(Path.Combine(directory, "game-errors.txt"), message + "\n" + stack + "\n"); }
        }
        private IEnumerator Start()
        {
            var journeys = new Stack<IEnumerator>();journeys.Push(defaultIdentitySmoke?DefaultIdentitySmokeJourney():reopenProfile?ReopenAppearanceJourney():Journey());journeys.Push(IdentityJourney());
            while (journeys.Count>0)
            {
                object wait;
                try { var journey=journeys.Peek();if(!journey.MoveNext()){journeys.Pop();continue;}wait=journey.Current;if(wait is IEnumerator nested){journeys.Push(nested);continue;} }
                catch (Exception error) { Finish(error.ToString()); yield break; }
                yield return wait;
            }
            Finish(null);
        }
        private IEnumerator IdentityJourney()
        {
            float deadline=Time.realtimeSinceStartup+45;
            while(Bootstrap.Instance==null||Bootstrap.Instance.Saves==null)
            {if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Identity bootstrap readiness.");yield return null;}
            string applicationPath=Application.persistentDataPath,stable=Edrath.Core.GameIdentity.PersistentRoot;
            string root=Bootstrap.PersistenceRootOverride??stable;
            string progress=Bootstrap.Instance.Saves.FilePath,appearance=Edrath.Character.AppearanceProfileStore.Open().FilePath;
            Add("Official product identity in native executable",Application.productName==Edrath.Core.GameIdentity.Title,Application.productName);
            Add("Stable Windows storage survives product title",Path.IsPathRooted(stable)&&Path.GetFileName(stable)=="EDRARH"&&Path.GetFileName(Path.GetDirectoryName(stable))==Application.companyName,stable+"; Unity path="+applicationPath);
            Add(defaultIdentitySmoke?"Default Bootstrap and appearance use the legacy Windows root":"Native verification isolates both persistence consumers",progress==Path.Combine(root,"Phase1","rest-point.json")&&appearance==Path.Combine(root,"Appearance","profile.json"),defaultIdentitySmoke?"Real default startup; read-only check, no verification override.":"No real user saves touched; actual Bootstrap and AppearanceProfileStore paths.");
            File.WriteAllText(Path.Combine(directory,"identity.json"),JsonUtility.ToJson(new IdentityEvidence{product=Application.productName,company=Application.companyName,platform=Application.platform.ToString(),applicationPath=applicationPath,stablePath=stable,effectiveRoot=root,progressPath=progress,appearancePath=appearance},true));
        }
        [Serializable] private sealed class IdentityEvidence { public string product,company,platform,applicationPath,stablePath,effectiveRoot,progressPath,appearancePath; }
        private IEnumerator DefaultIdentitySmokeJourney()
        {
            string progress=Bootstrap.Instance.Saves.FilePath,profile=Edrath.Character.AppearanceProfileStore.Open().FilePath;
            byte[] beforeProgress=File.Exists(progress)?File.ReadAllBytes(progress):null,beforeProfile=File.Exists(profile)?File.ReadAllBytes(profile):null;
            float deadline=Time.realtimeSinceStartup+45;
            while(Bootstrap.Instance.State.Phase!=GamePhase.MainMenu){if(Time.realtimeSinceStartup>deadline)throw new TimeoutException("Default startup did not reach MainMenu.");yield return null;}
            yield return new WaitForEndOfFrame();
            Add("Default Windows startup reaches the actual menu",FindAnyObjectByType<MainMenuView>()!=null&&Bootstrap.PersistenceRootOverride==null,"No special storage override, no buttons invoked.");
            Add("Default startup does not write progress or appearance",SameBytes(progress,beforeProgress)&&SameBytes(profile,beforeProfile),"Read-only menu inspection; existing files remain byte-identical, absent files remain absent.");
            CaptureScreen("00-default-main-menu");
        }
        private static bool SameBytes(string path,byte[] before)
        {
            if(before==null)return !File.Exists(path);if(!File.Exists(path))return false;
            byte[] after=File.ReadAllBytes(path);if(before.Length!=after.Length)return false;
            for(int i=0;i<before.Length;i++)if(before[i]!=after[i])return false;return true;
        }
        private IEnumerator Journey()
        {
            float deadline = Time.realtimeSinceStartup + 45;
            while (Bootstrap.Instance == null || Bootstrap.Instance.State.Phase != GamePhase.MainMenu)
            { if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Boot did not reach MainMenu."); yield return null; }
            yield return new WaitForEndOfFrame();
            Add("Boot -> MainMenu", true, "Actual built scenes and player loop."); CaptureScreen("00-main-menu");
            var menu = FindAnyObjectByType<MainMenuView>(); if (menu == null) throw new InvalidOperationException("Main menu view missing.");
            menu.BeginButton.onClick.Invoke();
            yield return null;
            var creator = FindAnyObjectByType<CharacterCreatorView>();
            Add("Character creator before adventure", creator != null, "Real menu command opens cosmetic creation.");
            if (creator == null) throw new InvalidOperationException("Character creator missing.");
            yield return new WaitForEndOfFrame(); CaptureScreen("01-character-creator"); creator.ConfirmButton.onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 30;
            while (Bootstrap.Instance.State.Phase != GamePhase.PrototypeRoom)
            { if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Begin did not reach PrototypeRoom."); yield return null; }
            yield return null; yield return new WaitForEndOfFrame();
            SelectPreviousCameraRegression();
            var actor = FindAnyObjectByType<ProtagonistController>();
            var avatar = actor.GetComponent<PixelMotionAvatar>(); var rig = FindAnyObjectByType<ThirdPersonCameraRig>();
            var reader = FindAnyObjectByType<GameplayInputReader>();
            Add("Prototype composition", avatar != null && rig != null && actor.GetComponent<CharacterController>() != null,
                "Native CharacterController, PixelMotionAvatar and Cinemachine rig in the Windows player.");
            Add("v002 frames", avatar.Motion.Frames.Length == 192, "192 frames referenced by the built motion set.");
            Add("Lit billboard material", avatar.Portrait.sharedMaterial.shader.isSupported && avatar.Portrait.sharedMaterial.GetFloat("_AlphaClip") == 1,
                avatar.Portrait.sharedMaterial.shader.name);
            // Preserve the original Phase 2 action journey as a regression lane;
            // the armed journey below re-enables and verifies the integrated module.
            var weapons = actor.GetComponent<Edrath.Weapons.WeaponCombat>(); if (weapons != null) weapons.enabled = false;
            CaptureScreen("01-prototype-room");
            originalSettings = UnityEngine.InputSystem.InputSystem.settings;
            isolatedSettings = Instantiate(originalSettings); isolatedSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            UnityEngine.InputSystem.InputSystem.settings = isolatedSettings;
            keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<Keyboard>(); pad = UnityEngine.InputSystem.InputSystem.AddDevice<Gamepad>(); mouse = UnityEngine.InputSystem.InputSystem.AddDevice<Mouse>();
            var actions = Instantiate(reader.RuntimeActions);
            reader.Initialize(actions, actor.transform.Find("WeaponAimOrigin") ?? actor.transform, rig.Output, new InputDevice[] { keyboard, pad, mouse }); Destroy(actions);
            var spawn = actor.transform.position;
            actor.Teleport(spawn, Quaternion.identity); rig.SnapToTarget();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D));
            float until = Time.time + .5f;
            while (Time.time < until) yield return new WaitForEndOfFrame();
            Add("Keyboard diagonal drives run", avatar.Gait == PixelGait.Run && Vector3.Distance(spawn, actor.transform.position) > .25f,
                "Actual virtual Keyboard -> InputAction -> reader -> controller Update, in the executable.");
            CaptureScreen("02-diagonal-running");
            var heading = actor.transform.rotation; var releasePosition = actor.transform.position;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            float largestTurn = 0; until = Time.time + 1;
            while (Time.time < until)
            { yield return new WaitForEndOfFrame(); largestTurn = Mathf.Max(largestTurn, Quaternion.Angle(heading, actor.transform.rotation)); }
            Add("Diagonal release stops without a turn", largestTurn < .1f && avatar.Gait == PixelGait.Idle &&
                Vector3.Distance(releasePosition, actor.transform.position) < .6f, "yawDrift=" + largestTurn + " gait=" + avatar.Gait);
            CaptureScreen("03-diagonal-stopped");
            actor.Teleport(spawn, Quaternion.identity); rig.SnapToTarget();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0, .5f) });
            until = Time.time + .45f; while (Time.time < until) yield return new WaitForEndOfFrame();
            Add("Analog gamepad walks", avatar.Gait == PixelGait.Walk, "Virtual device only; physical DualShock 4 remains deferred.");
            CaptureScreen("04-analog-walking");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState());
            until = Time.time + .4f; while (Time.time < until) yield return new WaitForEndOfFrame();
            actor.Teleport(spawn, Quaternion.identity); rig.SnapToTarget();
            var vitals = actor.GetComponent<Edrath.Character.CharacterVitals>();
            var state = actor.GetComponent<Edrath.Character.CharacterActions>();
            Add("Character resource/action composition", vitals != null && state != null && avatar.Actions != null, "Independent health, stamina, mana and 32 additional directional clips.");
            vitals.RestoreAtRest();
            int dodges = state.DodgeCount; bool sawDodge = false, sawIframe = false;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            until = Time.time + .22f;
            while (Time.time < until) { yield return new WaitForEndOfFrame(); sawDodge |= state.Action == Edrath.Character.CharacterAction.Dodge; sawIframe |= state.Invulnerable; }
            CaptureScreen("05-dodge");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Add("Dodge input and stamina", sawDodge && sawIframe && state.DodgeCount == dodges + 1 && vitals.Stamina.Value == 80, "Space -> timed dodge, invulnerability and one stamina payment.");
            until = Time.time + .3f; while (Time.time < until) yield return new WaitForEndOfFrame();
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1 });
            yield return null; yield return new WaitForEndOfFrame();
            Add("Attack animation from input", state.Action == Edrath.Character.CharacterAction.Attack && avatar.Portrait.sprite.name.StartsWith("Attack_"), "Virtual gamepad right trigger, actual player loop.");
            CaptureScreen("06-attack"); UnityEngine.InputSystem.InputSystem.QueueStateEvent(pad, new GamepadState());
            until = Time.time + .6f; while (Time.time < until) yield return new WaitForEndOfFrame();
            bool hit = vitals.Receive(new Edrath.Character.DamageHit(25)); yield return new WaitForEndOfFrame();
            Add("Damage and hurt presentation", hit && vitals.Health.Value == 75 && state.Action == Edrath.Character.CharacterAction.Hurt, "25 damage applies once and selects directional Hurt."); CaptureScreen("07-hurt");
            until = Time.time + .5f; while (Time.time < until) yield return new WaitForEndOfFrame();
            vitals.Receive(new Edrath.Character.DamageHit(100));
            until = Time.time + .85f; while (Time.time < until) yield return new WaitForEndOfFrame();
            Add("Death holds and blocks control", !vitals.Alive && state.Action == Edrath.Character.CharacterAction.Death && state.NormalizedTime == 1, "Final death pose is retained."); CaptureScreen("08-death");
            vitals.RestoreAtRest(); actor.Teleport(spawn, Quaternion.identity); rig.SnapToTarget();
            Add("Rest restores resources and control", vitals.Health.Value == 100 && vitals.Stamina.Value == 100 && vitals.Mana.Value == 80 && !state.Busy, "Explicit restore, no automatic respawn.");
            var appearance = actor.GetComponent<Edrath.Character.CharacterAppearance>();
            var identity = new Edrath.Character.CharacterIdentity { Name = "Verificacion", HairStyle = 1, HairColor = 2, Outfit = 1, Accessory = 1 };
            appearance.Apply(identity); Bootstrap.Instance.SetCharacter(identity); yield return new WaitForEndOfFrame(); CaptureScreen("09-cosmetic-variant");
            var cosmetic = appearance.CompositeSprite;
            var appearanceLibrary = Resources.Load<Edrath.Character.ModularAppearanceLibrary>("ModularAppearanceLibrary");
            bool registeredCosmetic = cosmetic != null && appearanceLibrary.TrySource(cosmetic, out _);
            int visibleCosmeticChanges = 0; bool binaryCosmetic = true;
            if (registeredCosmetic && appearanceLibrary.TrySource(cosmetic, out var cosmeticSource)) {
                var actual = cosmetic.texture.GetPixels32(); var original = cosmeticSource.Sprite.texture.GetPixels32();
                for (int i = 0; i < actual.Length; i++) {
                    binaryCosmetic &= actual[i].a == 0 || actual[i].a == 255;
                    if (actual[i].a != original[i].a || actual[i].a != 0 && !actual[i].Equals(original[i])) visibleCosmeticChanges++;
                }
            }
            Add("Cosmetic variant in executable", JsonUtility.ToJson(appearance.Identity) == JsonUtility.ToJson(identity) &&
                registeredCosmetic && binaryCosmetic && visibleCosmeticChanges >= 24 && cosmetic.texture.filterMode == FilterMode.Point &&
                appearance.LayerRenderer(Edrath.Character.AppearanceLayer.Head).enabled,
                "Actual confirmed identity and visible composite differ from registered original: changed=" + visibleCosmeticChanges + "; binary alpha and Point filtering. No dependency on an internal texture-name suffix.");
            appearance.Apply(new Edrath.Character.CharacterIdentity()); Bootstrap.Instance.SetCharacter(new Edrath.Character.CharacterIdentity());
            yield return new WaitForEndOfFrame();
            var customize = System.Array.Find(FindObjectsByType<UnityEngine.UI.Button>(), b => b.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "Personalizar");
            if (customize == null) throw new InvalidOperationException("Customization button missing.");
            var cursor = RectTransformUtility.WorldToScreenPoint(null, customize.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor, buttons = 1 }); yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null; yield return new WaitForEndOfFrame();
            var cosmeticEditor = FindAnyObjectByType<CharacterCreatorView>();
            Add("Mouse opens cosmetics without attacking", cosmeticEditor != null && actor.InputSuspended && !state.Busy, "Actual Mouse state -> InputSystemUIInputModule -> button; gameplay click is suppressed.");
            if (cosmeticEditor == null) throw new InvalidOperationException("Mouse click did not open cosmetics.");
            CaptureScreen("10-mouse-cosmetic-editor");
            cursor = RectTransformUtility.WorldToScreenPoint(null, cosmeticEditor.ConfirmButton.transform.position);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor, buttons = 1 }); yield return null; yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null; yield return new WaitForEndOfFrame();
            Add("Mouse applies cosmetics and resumes", FindAnyObjectByType<CharacterCreatorView>() == null && !actor.InputSuspended && !state.Busy, "Actual Confirm click restores gameplay without leaking AttackBasic.");
            cursor = new Vector2(Screen.width * .5f, Screen.height * .5f);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor }); yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor, buttons = 1 }); yield return null; yield return new WaitForEndOfFrame();
            Add("World mouse click still attacks", state.Action == Edrath.Character.CharacterAction.Attack, "Negative control: UI filtering does not suppress a click on the world.");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, new MouseState { position = cursor });
            until = Time.time + .6f; while (Time.time < until) yield return new WaitForEndOfFrame();
            var saved = Edrath.Persistence.SaveData.AtRestPoint(Edrath.Core.PhaseOneScenes.PrototypeId, Edrath.Core.PhaseOneScenes.RestPointId);
            Bootstrap.Instance.Saves.Save(saved);
            Add("Isolated player save round trip", Bootstrap.Instance.Saves.Load().Success,
                "Verification persistence root under the output directory; normal user save not touched.");
            foreach (var size in new[] { new Vector2Int(1280, 960), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080), new Vector2Int(900, 1600) })
            {
                CaptureWorld(rig, avatar, size);
                yield return null;
            }
            if (weapons != null) { weapons.enabled = true; var armed = WeaponJourney(actor, rig, reader, weapons); while (armed.MoveNext()) yield return armed.Current; var held = GripJourney(actor, rig, reader, weapons); while (held.MoveNext()) yield return held.Current; }
            else Add("Phase 3 weapon composition", false, "Missing WeaponCombat on built prefab.");
            if (weapons != null) { var motion = MotionArtifactJourney(actor, rig, reader, weapons); while (motion.MoveNext()) yield return motion.Current; }
            if (weapons != null) yield return ModularAppearanceJourney(actor,rig,reader,weapons);
            yield return OrbitJourney();
            Add("Player loop advances", Time.frameCount - startFrame > 20, "frames=" + (Time.frameCount - startFrame));
        }
        private static void SelectPreviousCameraRegression()
        {
            var control=FindAnyObjectByType<ThirdPersonOrbitControl>();if(control==null)return;
            control.UsePreviousMode();control.enabled=false;
            Debug.Log("[NATIVE-CAMERA] Original regression lane selects the recoverable previous mode; OrbitJourney separately tests free orbit.");
        }
        private void Add(string name, bool passed, string detail)
        {
            name=capturePrefix+name;
            verdict.checks.Add(new Check { name = name, passed = passed, detail = detail });
            Debug.Log("[STANDALONE-CHECK] " + name + " passed=" + passed + " " + detail);
        }
        private void CaptureScreen(string name)
        {
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, capturePrefix+name + ".png"), image.EncodeToPNG()); Destroy(image);
        }
        private void CaptureWorld(ThirdPersonCameraRig rig, PixelMotionAvatar avatar, Vector2Int size, string prefix = "world")
        {
            var camera = rig.Output; var oldTarget = camera.targetTexture; var active = RenderTexture.active; float aspect = camera.aspect;
            var target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1, filterMode = FilterMode.Point };
            Texture2D image = null;
            try
            {
                target.Create(); camera.targetTexture = target; camera.aspect = (float)size.x / size.y;
                rig.SnapToTarget(); avatar.Present(0); avatar.GetComponent<Edrath.Character.CharacterAppearance>()?.Present(); avatar.GetComponent<Edrath.Weapons.WeaponHandSockets>()?.Present(); camera.Render(); RenderTexture.active = target;
                image = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); image.Apply(false, false);
                File.WriteAllBytes(Path.Combine(directory, capturePrefix+prefix + "-" + size.x + "x" + size.y + ".png"), image.EncodeToPNG());
                Add("Player render " + prefix + " " + size.x + "x" + size.y, image.width == size.x && image.height == size.y,
                    "Offscreen camera image rendered in the standalone player; overlay UI is in the separate screen captures.");
            }
            finally
            {
                camera.targetTexture = oldTarget; camera.aspect = aspect; RenderTexture.active = active;
                target.Release(); Destroy(target); if (image != null) Destroy(image); rig.SnapToTarget(); avatar.Present(0);avatar.GetComponent<Edrath.Character.CharacterAppearance>()?.Present();avatar.GetComponent<Edrath.Weapons.WeaponHandSockets>()?.Present();
            }
        }
        private void Finish(string error)
        {
            if (finished) return; finished = true;
            verdict.utc = DateTime.UtcNow.ToString("O"); verdict.unityVersion = Application.unityVersion;
            verdict.graphics = SystemInfo.graphicsDeviceType.ToString(); verdict.outputDirectory = directory;
            verdict.scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            verdict.frames = Time.frameCount - startFrame; verdict.error = error;
            verdict.success = error == null && verdict.gameErrors == 0 && verdict.checks.Count > 0 && verdict.checks.TrueForAll(check => check.passed);
            verdict.completeScope=verdict.success&&verdict.deferredChecks.Length==0;
            File.WriteAllText(Path.Combine(directory, "result.json"), JsonUtility.ToJson(verdict, true));
            if (keyboard != null && keyboard.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
            if (pad != null && pad.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(pad);
            if (mouse != null && mouse.added) UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
            if (originalSettings != null) UnityEngine.InputSystem.InputSystem.settings = originalSettings;
            Application.logMessageReceived -= OnLog;
            Application.Quit(verdict.success ? 0 : 2);
        }
    }
}
