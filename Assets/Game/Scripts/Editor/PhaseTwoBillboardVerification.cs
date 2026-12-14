using System;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Editor
{
    // Local, fixed task list for the open Editor. No network listener or arbitrary code evaluation.
    [InitializeOnLoad]
    public static class PhaseTwoBillboardVerification
    {
        private const string Inbox = "Temp/EdrathBillboardRequest.json";
        private const string Evidence = "Docs/Verification/Phase2Billboard/runs";
        private const string RunKey = "Edrath.Billboard.Run";
        private static readonly TestRunnerApi Api;
        private static double nextPoll;
        private static double r1FocusPoll;
        private static string r1FocusState;
        [Serializable] private sealed class Request { public string command, runId; }
        [Serializable] private sealed class SettingsFile { public string path,backup,sha256,afterSha256;public bool changed; }
        [Serializable] private sealed class SettingsSnapshot { public string runId,utc,scope;public bool success;public SettingsFile[] files; }
        private static string FileHash(string path)
        {using(var hash=System.Security.Cryptography.SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}
        private static void PreserveTestSettings(Request request)
        {
            if(!request.command.StartsWith("phase9-"))return;string folder=".phase-backups/Phase9TestSettings/"+request.runId;if(Directory.Exists(folder))throw new IOException("Preserve test settings snapshot");Directory.CreateDirectory(folder);var paths=new[]{"ProjectSettings/TimeManager.asset","ProjectSettings/ProjectSettings.asset","ProjectSettings/UnityConnectSettings.asset"};var snapshot=new SettingsSnapshot{runId=request.runId,utc=DateTime.UtcNow.ToString("O"),scope="Exact settings bytes before opt-in tests; restore only after Editor leaves play and test teardown. No gameplay timing change.",files=paths.Select(path=>{string backup=folder+"/"+Path.GetFileName(path);File.Copy(path,backup);if(FileHash(path)!=FileHash(backup))throw new IOException("Settings backup mismatch");return new SettingsFile{path=path,backup=backup,sha256=FileHash(path)};}).ToArray()};string manifest=folder+"/Manifest.json";File.WriteAllText(manifest,JsonUtility.ToJson(snapshot,true));SessionState.SetString(RunKey+".SettingsManifest",manifest);
        }
        private static bool RestoreTestSettings()
        {
            string manifest=SessionState.GetString(RunKey+".PendingSettingsRestore","");if(manifest.Length==0)return false;if(EditorApplication.isPlayingOrWillChangePlaymode||SessionState.GetString(RunKey,"").Length>0)return true;var snapshot=JsonUtility.FromJson<SettingsSnapshot>(File.ReadAllText(manifest));foreach(var file in snapshot.files){if(FileHash(file.backup)!=file.sha256)throw new IOException("Protected settings backup changed");file.changed=FileHash(file.path)!=file.sha256;if(file.changed)File.WriteAllBytes(file.path,File.ReadAllBytes(file.backup));file.afterSha256=FileHash(file.path);if(file.afterSha256!=file.sha256)throw new IOException("Settings restoration mismatch");}snapshot.success=true;snapshot.utc=DateTime.UtcNow.ToString("O");File.WriteAllText(Evidence+"/"+snapshot.runId+"-settings-restored.json",JsonUtility.ToJson(snapshot,true));SessionState.EraseString(RunKey+".PendingSettingsRestore");return false;
        }
        [Serializable] private sealed class Verdict
        {
            public string runId, command, utc, unityVersion, projectPath, scene, message;
            public int processId, frame, passed, failed, skipped, inconclusive;
            public bool success, playing, compiling;
        }
        static PhaseTwoBillboardVerification()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess()) return;
            Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            Api.hideFlags = HideFlags.HideAndDontSave;
            Api.RegisterCallbacks(new Callbacks());
            EditorApplication.update += Poll;
        }
        private static void Poll()
        {
            RecordR1Focus();
            if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextPoll = EditorApplication.timeSinceStartup + .5;
            if(RestoreTestSettings())return;
            if (!File.Exists(Inbox)) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if (request == null || string.IsNullOrEmpty(request.runId) || request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            string activeRun = SessionState.GetString(RunKey, "");
            if (activeRun.Length > 0 && request.command != "status" && request.command != "cancel-tests") return;
            Directory.CreateDirectory(Evidence);
            if (File.Exists(Evidence + "/" + request.runId + ".json")) throw new IOException("Use a new verification id.");
            File.Move(Inbox, "Temp/EdrathBillboardRequest_" + request.runId + ".json");
            try
            {
                switch (request.command)
                {
                    case "r1-regression-tests": StartTests(request, true, "^Edrath.Tests.(CameraOrbitJourneyTests.(FreeOrbitCombatKeepsRealActionsDamageAndAllEightPresentationViews|WorldOrbitDoesNotSubmitTheSelectedPrototypeHudButPauseStillReceivesGamepadSubmit)|PhaseOneJourneyTests.BootMenuRestSaveContinueAndTransitionsUseRealUiInput)$"); return;
                    case "r1-edit-tests": StartTests(request, false, "^Edrath.Tests.R1AnatomyTests"); return;
                    case "r1-play-tests": StartTests(request, true, "^Edrath.Tests.R1AnatomyJourneyTests"); return;
                    case "identity-edit-tests": StartTests(request, false, "^Edrath.Tests.GameIdentityTests"); return;
                    case "identity-play-tests": StartTests(request, true, "^Edrath.Tests.IdentityPersistenceJourneyTests"); return;
                    case "axe-q-rear-edit-tests": StartTests(request, false, "^Edrath.Tests.AxeQRearPoseConfigurationTests"); return;
                    case "axe-q-rear-play-tests": StartTests(request, true, "^Edrath.Tests.AxeQRearPoseJourneyTests"); return;
                    case "bow-axe-orientation-tests": StartTests(request, true, "^Edrath.Tests.BowAxeOrientationJourneyTests"); return;
                    case "charged-special-edit-tests": StartTests(request, false, "^Edrath.Tests.ChargedSpecialPoseRegistrationTests"); return;
                    case "charged-special-visual-tests": StartTests(request, true, "^Edrath.Tests.ChargedSpecialJourneyTests"); return;
                    case "charged-special-input-tests": StartTests(request, true, "^Edrath.Tests.(WeaponInputJourneyTests|WeaponAcceptanceJourneyTests|WeaponCollisionJourneyTests)"); return;
                    case "phase9-atlas-campaign-play-tests": StartTests(request,true,"^Edrath.Atlas.Tests.AtlasCampaignJourney",new[]{"Edrath.Atlas.PlayTests"});return;
                    case "phase9-urban-city-slice-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(CitySliceJourney|RegionalImplementationJourney|RegionalApothecaryJourney)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-city-slice-edit-tests": StartTests(request,false,null,new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-urban-visual-correction-edit-tests": StartTests(request,false,"^Edrath.Veldrath.Tests.RegionalVisualCorrectionContracts",new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-urban-infrastructure-edit-tests": StartTests(request,false,"^Edrath.Veldrath.Tests.(RegionalVisualCorrectionContracts|RegionalRiverContracts)",new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-urban-contact-measure-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalGroundContactJourney.MeasureContactBeforeCorrection",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-contact-verify-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalGroundContactJourney.VerifyContactAfterCorrection",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-access-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalAccessJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-current-city-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalUrbanJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-final-corrections-edit-tests": StartTests(request,false,null,new[]{"Edrath.EditModeTests","Edrath.Enemies.EditTests","Edrath.Mandate.EditTests","Edrath.Inventory.EditTests","Edrath.Atlas.EditTests","Edrath.Veldrath.EditTests"});return;
                    case "phase9-urban-environment-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalEnvironmentJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-final-corrections-play-tests": StartTests(request,true,"^Edrath.(Veldrath.Tests.(CitySliceJourney|RegionalUrbanJourney|RegionalImplementationJourney|RegionalApothecaryJourney|RegionalEnvironmentJourney|RegionalGroundContactJourney.Verify|RegionalFamilyPresentationJourney|RegionalFamilyBehaviorJourney|CanonicalContentJourneys)|Enemies.Tests.)",new[]{"Edrath.Veldrath.PlayTests","Edrath.Enemies.PlayTests"});return;
                    case "phase9-urban-cost-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalForestCostJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-edit-tests": StartTests(request,false,null,new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-urban-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalUrbanJourney|RegionalImplementationJourney|RegionalApothecaryJourney)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-urban-npc-edit-tests": StartTests(request,false,"^Edrath.Veldrath.Tests.RegionalUrbanNpcContracts",new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-regional-save-tests": StartTests(request,false,"^Edrath.Veldrath.Tests.(Regional|CanonicalSaveContracts)",new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-first-lament-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalFirstLamentJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-first-lament-nav-probe": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalFirstLamentJourney.InspectNavigation",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-cross-scene-load-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalFirstLamentJourney.LastRestLoads",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-legacy-dungeon-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalLegacyCampaignJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-whisper-audio-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalWhisperPlaybackJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-grove-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalGroveJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-grove-feedback-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalGroveIllusionJourney|RegionalWhisperPlaybackJourney)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-pollen-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalBlackPollenJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-pollen-sector-visual-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalGroveIllusionJourney.NaturalSepulturero",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-family-presentation-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalFamilyPresentationJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-family-behavior-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalFamilyBehaviorJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-regional-entrance-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalEntranceJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-regional-road-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalRoadJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-regional-forest-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalRoadJourney|RegionalForestJourney)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-forest-visual-cost-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalForestJourney|RegionalForestCostJourney)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-road-join-edit-tests": StartTests(request,false,"^Edrath.Veldrath.Tests.RegionalRoadJoinContracts",new[]{"Edrath.Veldrath.EditTests"});return;
                    case "phase9-apothecary-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalApothecaryJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-inventory-canonical-regression-play-tests": StartTests(request,true,"^Edrath.(Phase6.Tests.|Veldrath.Tests.(CanonicalContentJourneys|RegionalApothecaryJourney))",new[]{"Edrath.Inventory.PlayTests","Edrath.Veldrath.PlayTests"});return;
                    case "phase9-regional-continuity-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalEntranceJourney|CanonicalContentJourneys)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-dungeon-families-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalFirstLamentJourney|RegionalGroveJourney|RegionalBlackPollenJourney)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-sanctuary-memory-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalSanctuaryMemoryJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-regional-surface-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.RegionalSurfaceJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "phase9-progress-regression-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.(RegionalFirstLamentJourney|RegionalGroveJourney|RegionalBlackPollenJourney|RegionalFamilyBehaviorJourney|RegionalFamilyPresentationJourney|RegionalSanctuaryMemoryJourney|CanonicalContentJourneys)",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "canonical-save-tests": StartTests(request, false, "^Edrath.Veldrath.Tests.CanonicalSaveContracts", new[]{"Edrath.Veldrath.EditTests"}); return;
                    case "canonical-content-edit-tests": StartTests(request,false,"^Edrath.Veldrath.Tests.Canonical",new[]{"Edrath.Veldrath.EditTests"});return;
                    case "canonical-final-edit-tests": StartTests(request,false,"^Edrath.(Veldrath.Tests.Canonical|Phase6.Tests.InventoryPersistenceTests)",new[]{"Edrath.Veldrath.EditTests","Edrath.Inventory.EditTests"});return;
                    case "canonical-content-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.Canonical",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "canonical-smoke-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.CanonicalContentJourneys.Smoke",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "canonical-seal-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.CanonicalContentJourneys.SealsUseRealKeyboard",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "canonical-reward-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.CanonicalContentJourneys.CoreCapacity",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "canonical-wind-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.VeldrathWindJourney",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "canonical-completion-build":
                        RequireStopped();var completionBuilder=Type.GetType("Edrath.Veldrath.Editor.VeldrathWindowsBuilder, Edrath.Veldrath.Editor",true);
                        completionBuilder.GetMethod("BuildCanonicalCompletion").Invoke(null,new object[]{request.runId});Write(request,true,"Canonical completion build generated in main Editor");return;
                    case "status": Write(request, true, activeRun.Length == 0 ? "Idle" : "Test run active: " + activeRun); return;
                    case "cancel-tests":
                        string guid = SessionState.GetString(RunKey + ".Guid", "");
                        if (activeRun.Length == 0 || guid.Length == 0)
                            throw new InvalidOperationException("No tracked test GUID is available; no run state was cleared.");
                        if (!TestRunnerApi.CancelTestRun(guid))
                            throw new InvalidOperationException("Test Framework did not accept cancellation; no run state was cleared.");
                        Write(request, true, "Cancellation requested for " + activeRun + "; await its real final result."); return;
                    case "repair-composition": RequireStopped(); RepairComposition(); break;
                    case "open-prototype":
                        RequireStopped();
                        if (SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("The open scene has unsaved edits.");
                        EditorSceneManager.OpenScene("Assets/Scenes/PrototypeRoom.unity"); break;
                    case "play": RequireStopped(); EditorApplication.isPlaying = true; break;
                    case "stop": EditorApplication.isPlaying = false; break;
                    case "consolidation-build":
                        RequireStopped();
                        var builder=Type.GetType("Edrath.Veldrath.Editor.VeldrathWindowsBuilder, Edrath.Veldrath.Editor",true);
                        builder.GetMethod("BuildCanonical").Invoke(null,new object[]{request.runId});
                        Write(request,true,"Canonical build completed in main Editor");return;
                    case "consolidation-edit-tests": StartTests(request, false, null, new[]{"Edrath.Veldrath.EditTests"}); return;
                    case "consolidation-legacy-save-tests": StartTests(request,true,"^Edrath.Tests.WeaponSelectionSaveJourneyTests");return;
                    case "consolidation-enemy-play-tests": StartTests(request,true,"^Edrath.Veldrath.Tests.UnifiedCampaignJourneys.EightExistingRoles",new[]{"Edrath.Veldrath.PlayTests"});return;
                    case "consolidation-all-edit-tests": StartTests(request,false,null,new[]{"Edrath.EditModeTests","Edrath.Enemies.EditTests","Edrath.Mandate.EditTests","Edrath.Inventory.EditTests","Edrath.Veldrath.EditTests","Edrath.Atlas.EditTests"});return;
                    case "consolidation-system-play-tests": StartTests(request,true,null,new[]{"Edrath.Inventory.PlayTests","Edrath.Mandate.PlayTests","Edrath.Atlas.PlayTests"});return;
                    case "consolidation-play-tests": StartTests(request, true, "^Edrath.Veldrath.Tests.UnifiedCampaign", new[]{"Edrath.Veldrath.PlayTests"}); return;
                    case "consolidation-regression-play-tests": StartTests(request, true, null, new[]{"Edrath.Veldrath.PlayTests"}); return;
                    case "edit-tests": StartTests(request, false, null); return;
                    case "anatomy-cervical-edit-tests": StartTests(request, false, "^Edrath.Tests.AnatomyCervicalTests"); return;
                    case "anatomy-foreground-edit-tests": StartTests(request, false, "^Edrath.Tests.AnatomyForegroundTests"); return;
                    case "anatomy-weapon-jaw-edit-tests": StartTests(request, false, "^Edrath.Tests.AnatomyWeaponJawTests"); return;
                    case "animation-redesign-edit-tests": StartTests(request, false, "^Edrath.Tests.AnimationRedesignConfigurationTests"); return;
                    case "animation-redesign-play-tests": StartTests(request, true, "^Edrath.Tests.AnimationRedesignJourneyTests"); return;
                    case "play-tests": StartTests(request, true, null); return;
                    case "billboard-tests": StartTests(request, true, "^Edrath.Tests.PixelBillboard"); return;
                    case "release-tests": StartTests(request, true, "^Edrath.Tests.PixelBillboardRelease"); return;
                    case "character-ui-tests": StartTests(request, true, "^Edrath.Tests.CharacterUiJourney"); return;
                    case "weapon-tests": StartTests(request, true, "^Edrath.Tests.Weapon"); return;
                    case "weapon-upgrade-tests": StartTests(request, true, "^Edrath.Tests.WeaponUpgradeJourney"); return;
                    case "weapon-grip-tests": StartTests(request, true, "^Edrath.Tests.WeaponGripJourney"); return;
                    case "motion-artifact-tests": StartTests(request, true, "^Edrath.Tests.MotionArtifactJourney"); return;
                    case "motion-pointer-tests": StartTests(request, true, "^Edrath.Tests.MotionArtifactPointerJourney"); return;
                    case "modular-edit-tests": StartTests(request, false, "^Edrath.Tests.ModularAppearanceConfiguration"); return;
                    case "modular-play-tests": StartTests(request, true, "^Edrath.Tests.ModularAppearance"); return;
                    case "modular-ui-tests": StartTests(request, true, "^Edrath.Tests.ModularAppearanceUiJourneyTests"); return;
                    case "creator-attachment-tests": StartTests(request, true, "^Edrath.Tests.ModularAppearanceUiJourneyTests.CreatorAttachment"); return;
                    case "creator-palm-edit-tests": StartTests(request, false, "^Edrath.Tests.VisualRefinementConfigurationTests.ActionInspectionPalms"); return;
                    case "visual-audit-foot-edit-tests": StartTests(request, false, "^Edrath.Tests.VisualAuditCorrectionTests.LateralWalk"); return;
                    case "neck-edit-tests": StartTests(request, false, "^Edrath.Tests.WeaponNeckIntegrityTests"); return;
                    case "neck-play-tests": StartTests(request, true, "^Edrath.Tests.NeckIntegrityJourneyTests"); return;
                    case "orbit-edit-tests": StartTests(request, false, "^Edrath.Tests.CameraOrbitModelTests"); return;
                    case "run-posture-edit-tests": StartTests(request, false, "^Edrath.Tests.RunningPostureRegistrationTests"); return;
                    case "accessory-edit-tests": StartTests(request, false, "^Edrath.Tests.AccessoryPresentationTests"); return;
                    case "accessory-play-tests": StartTests(request, true, "^Edrath.Tests.AccessoryPresentationJourneyTests"); return;
                    case "run-posture-play-tests": StartTests(request, true, "^Edrath.Tests.RunningPostureJourneyTests"); return;
                    case "orbit-play-tests": StartTests(request, true, "^Edrath.Tests.CameraOrbitJourneyTests"); return;
                    case "orbit-probe-tests": StartTests(request, true, "^Edrath.Tests.CameraOrbitJourneyTests.(PitchLimits|WorldOrbit)"); return;
                    case "orbit-ui-regression-tests": StartTests(request, true, "^Edrath.Tests.(CameraOrbitJourneyTests|CharacterUiJourneyTests|PhaseOneJourneyTests|ModularAppearanceUiJourneyTests|WeaponSelectionSaveJourneyTests)"); return;
                    case "orbit-aim-tests": StartTests(request, true, "^Edrath.Tests.CameraOrbitJourneyTests.FreeOrbitBasicInput"); return;
                    case "orbit-combat-tests": StartTests(request, true, "^Edrath.Tests.CameraOrbitJourneyTests.FreeOrbitCombat"); return;
                    case "camera-previous-tests": StartTests(request, true, "^Edrath.Tests.ThirdPersonCameraTests"); return;
                    case "modular-combat-tests": StartTests(request, true, "^Edrath.Tests.ModularAppearanceJourneyTests.ModularPartsRemain"); return;
                    case "visual-audit-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests"); return;
                    case "visual-audit-render-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.DistantSceneRenderers"); return;
                    case "visual-audit-hair-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.HairStylesRender"); return;
                    case "visual-audit-lighting-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.AmbientReadability"); return;
                    case "visual-audit-refinement-edit-tests": StartTests(request, false, "^Edrath.Tests.VisualRefinementConfiguration"); return;
                    case "visual-audit-tailoring-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.(UpperGarmentsRender|FourWeaponCarryFrames)"); return;
                    case "visual-audit-garment-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.LowerBootsAndCapesRender"); return;
                    case "visual-audit-bow-calibration-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.BowProfilePalmCalibration"); return;
                    case "visual-audit-embedded-pose-tests": StartTests(request, true, "^Edrath.Tests.VisualAuditJourneyTests.EveryEmbeddedWeaponPose"); return;
                    case "visual-audit-edit-tests": StartTests(request, false, "^Edrath.Tests.(ActionHeadRegistration|VisualAuditCorrection|VisualRefinementConfiguration)"); return;
                    default: throw new InvalidOperationException("Unknown billboard verification command.");
                }
                Write(request, true, "Completed");
            }
            catch (Exception error) { Write(request, false, error.ToString()); Debug.LogException(error); }
        }
        private static void RequireStopped()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
        }
        private static void RecordR1Focus()
        {
            string run=SessionState.GetString(RunKey, "");
            if((!run.StartsWith("r1-")&&!run.StartsWith("anatomy-"))||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<r1FocusPoll)return;
            r1FocusPoll=EditorApplication.timeSinceStartup+.25;
            var control=UnityEngine.Object.FindAnyObjectByType<ThirdPersonOrbitControl>();
            var events=UnityEngine.EventSystems.EventSystem.current;
            string selected=events!=null&&events.currentSelectedGameObject!=null?events.currentSelectedGameObject.name:"null";
            string state="focused="+Application.isFocused+" timeScale="+Time.timeScale+" paused="+(control!=null?control.IsPaused.ToString():"no-control")+" selected="+selected;
            if(state==r1FocusState)return;r1FocusState=state;
            File.AppendAllText(Evidence+"/"+run+"-focus-observation.txt",DateTime.UtcNow.ToString("O")+" "+state+"\n");
        }
        private static void StartTests(Request request, bool play, string group, string[] assemblies=null)
        {
            RequireStopped();
            if (EditorUtility.scriptCompilationFailed)
                throw new InvalidOperationException("Compilation failed. Refusing to verify a previous assembly.");
            PreserveTestSettings(request);
            SessionState.SetString(RunKey, request.runId);
            SessionState.SetString(RunKey + ".Command", request.command);
            SessionState.SetBool(RunKey + ".Background", PlayerSettings.runInBackground);
            SessionState.SetString(RunKey + ".StartScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = null;
            if (play && !request.command.StartsWith("phase9-urban")) EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            File.WriteAllText(Evidence + "/" + request.runId + "-started.json", JsonUtility.ToJson(Snapshot(request, true, "Started"), true));
            string guid = Api.Execute(new ExecutionSettings(new Filter {
                testMode = play ? TestMode.PlayMode : TestMode.EditMode,
                assemblyNames = assemblies??new[] { play ? "Edrath.PlayModeTests" : "Edrath.EditModeTests" },
                groupNames = group == null ? null : new[] { group }
            }));
            SessionState.SetString(RunKey + ".Guid", guid);
        }
        private static void RepairComposition()
        {
            const string prefab = "Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                if (root.GetComponent<PixelMotionAvatar>() == null) throw new InvalidOperationException("Prefab presentation missing.");
                PrefabUtility.SaveAsPrefabAsset(root, prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            foreach (string path in new[] { "Assets/Scenes/ArtTests/Phase2PixelArtProbe.unity", "Assets/Scenes/ArtTests/Phase2PixelMotionProbe.unity" })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var probe = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PixelArtProbeAvatar>(true)).Single();
                    var inherited = probe.Actor.GetComponent<PixelMotionAvatar>();
                    if (inherited != null) UnityEngine.Object.DestroyImmediate(inherited);
                    var sprite = probe.Actor.transform.Find("Model_ReplaceWithApprovedArt/PixelSprite_v002");
                    if (sprite != null) { sprite.gameObject.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(sprite.gameObject); }
                    var shadow = probe.Actor.transform.Find("PixelContactShadow_PresentationOnly");
                    if (shadow != null)
                    {
                        var component = shadow.GetComponent<PixelContactShadow>();
                        if (component != null) UnityEngine.Object.DestroyImmediate(component);
                        shadow.gameObject.SetActive(false); PrefabUtility.RecordPrefabInstancePropertyModifications(shadow.gameObject);
                    }
                    EditorSceneManager.SaveScene(scene);
                }
                finally { EditorSceneManager.CloseScene(scene, true); }
            }
            var prototype = EditorSceneManager.OpenScene("Assets/Scenes/PrototypeRoom.unity", OpenSceneMode.Additive);
            try
            {
                var rig = prototype.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ThirdPersonCameraRig>(true)).Single();
                if (rig.Output.GetComponent<IntegerPixelPresentation>() == null) rig.Output.gameObject.AddComponent<IntegerPixelPresentation>();
                EditorSceneManager.SaveScene(prototype);
            }
            finally { EditorSceneManager.CloseScene(prototype, true); }
            AssetDatabase.SaveAssets();
        }
        private static Verdict Snapshot(Request request, bool success, string message) => new Verdict {
            runId = request.runId, command = request.command, success = success, message = message,
            utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
            projectPath = Path.GetFullPath("."), processId = System.Diagnostics.Process.GetCurrentProcess().Id,
            scene = SceneManager.GetActiveScene().path, playing = EditorApplication.isPlaying,
            compiling = EditorApplication.isCompiling, frame = Time.frameCount
        };
        private static void Write(Request request, bool success, string message) =>
            File.WriteAllText(Evidence + "/" + request.runId + ".json", JsonUtility.ToJson(Snapshot(request, success, message), true));
        private sealed class Callbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor tests) { }
            public void TestStarted(ITestAdaptor test)
            {
                string id = SessionState.GetString(RunKey, "");
                if (id.Length > 0) File.WriteAllText(Evidence + "/" + id + "-progress.txt", DateTime.UtcNow.ToString("O") + " " + test.FullName);
            }
            public void TestFinished(ITestResultAdaptor result) { }
            public void RunFinished(ITestResultAdaptor result)
            {
                string id = SessionState.GetString(RunKey, ""); if (id.Length == 0) return;
                TestRunnerApi.SaveResultToFile(result, Path.GetFullPath(Evidence + "/" + id + ".xml"));
                PlayerSettings.runInBackground = SessionState.GetBool(RunKey + ".Background", false);
                string scene = SessionState.GetString(RunKey + ".StartScene", "");
                EditorSceneManager.playModeStartScene = scene.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(scene);
                var verdict = Snapshot(new Request {runId = id, command = SessionState.GetString(RunKey + ".Command", "")},
                    result.PassCount > 0 && result.FailCount == 0 && result.SkipCount == 0 && result.InconclusiveCount == 0, "Executed in the open Editor");
                verdict.passed = result.PassCount; verdict.failed = result.FailCount; verdict.skipped = result.SkipCount; verdict.inconclusive = result.InconclusiveCount;
                File.WriteAllText(Evidence + "/" + id + ".json", JsonUtility.ToJson(verdict, true));
                string settings=SessionState.GetString(RunKey+".SettingsManifest","");if(settings.Length>0){SessionState.SetString(RunKey+".PendingSettingsRestore",settings);SessionState.EraseString(RunKey+".SettingsManifest");}
                SessionState.EraseString(RunKey);
                SessionState.EraseString(RunKey + ".Guid");
            }
        }
    }
}
