using System;
using System.IO;
using Edrath.Weapons;
using UnityEditor;
using UnityEngine;

namespace Edrath.Editor
{
    [InitializeOnLoad]
    public static partial class PhaseThreeWeaponsTasks
    {
        private const string Inbox = "Temp/EdrathWeaponsRequest.json", Evidence = "Docs/Verification/Phase3/runs";
        public const string CataloguePath = "Assets/Game/Resources/WeaponCatalogueP0.asset";
        [Serializable] private sealed class Request { public string command, runId; }
        [Serializable] private sealed class Result { public string command, runId, utc, message, unityVersion; public bool success; }
        static PhaseThreeWeaponsTasks() { if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += Poll; }
        private static void Poll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Inbox) ||
                !string.IsNullOrEmpty(SessionState.GetString("Edrath.Billboard.Run", ""))) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(Inbox));
            if (request == null || string.IsNullOrEmpty(request.runId) || request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            Directory.CreateDirectory(Evidence); string output = Evidence + "/" + request.runId + ".json"; if (File.Exists(output)) return;
            File.Move(Inbox, "Temp/EdrathWeaponsRequest_" + request.runId + ".json");
            var result = new Result { command = request.command, runId = request.runId, utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion };
            try
            {
                switch (request.command)
                {
                    case "capture-modular-appearance": CaptureModularAppearance(); break;
                    case "setup-modular-appearance": SetupModularAppearance(); break;
                    case "setup-data": SetupData(); break;
                    case "setup-art": SetupArt(); break;
                    case "setup-prototype": SetupPrototype(); break;
                    case "setup-grips": SetupGrips(); break;
                    case "restore-grips-build-preload": RestoreGripBuildPreload(); break;
                    case "restore-motion-scene": RestoreMotionScene(); break;
                    case "status": break;
                    default: throw new ArgumentException("Unknown weapon task.");
                }
                result.success = true; result.message = "Completed and read back in the open Editor.";
            }
            catch (Exception e) { result.message = e.ToString(); Debug.LogException(e); }
            File.WriteAllText(output, JsonUtility.ToJson(result, true));
        }
        private static WeaponAttackRules Attack(float damage, float defense, float seconds, float stamina, float mana, int arrows,
            float range, float arc, float speed = 20, float cooldown = 0, float burst = 0, float stagger = 0, float move = 0)
            => new WeaponAttackRules { Damage = damage, DefenseDamage = defense, Duration = seconds, Stamina = stamina, Mana = mana,
                Arrows = arrows, Range = range, ArcDegrees = arc, ProjectileSpeed = speed, Cooldown = cooldown, BurstRadius = burst, StaggerSeconds = stagger, MoveMultiplier = move };
        private static void SetupData()
        {
            const string folder = "Assets/Game/Data/Weapons/P0"; Directory.CreateDirectory(folder); Directory.CreateDirectory("Assets/Game/Resources"); AssetDatabase.Refresh();
            var catalogue = AssetDatabase.LoadAssetAtPath<WeaponCatalogue>(CataloguePath);
            if (catalogue == null) { catalogue = ScriptableObject.CreateInstance<WeaponCatalogue>(); AssetDatabase.CreateAsset(catalogue, CataloguePath); }
            for (int i = 0; i < 4; i++)
            {
                var kind = (WeaponKind)i; string file = folder + "/" + kind + ".asset";
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(file);
                if (weapon == null)
                {
                    weapon = ScriptableObject.CreateInstance<WeaponDefinition>(); weapon.Kind = kind;
                    switch (kind)
                    {
                        case WeaponKind.Staff:
                            weapon.DisplayName = "Bastón de mago";
                            weapon.Basic = Attack(18, 4, .6f, 0, 5, 0, 14, 0, 20);
                            weapon.Strong = Attack(50, 12, .9f, 0, 18, 0, 14, 0, 26, burst: 1.2f);
                            weapon.Special = Attack(40, 20, 1.1f, 0, 35, 0, 10, 0, 6, 7, 2, .5f);
                            weapon.Special.Radius = .25f;
                            weapon.OffensiveBranch = "Proyectiles elementales"; weapon.TechnicalBranch = "Control mágico"; weapon.SpecialBranch = "Magia prohibida"; break;
                        case WeaponKind.Axe:
                            weapon.DisplayName = "Hacha"; weapon.BasicComboMultipliers = new[] { 1f, 31f / 28, 35f / 28 };
                            weapon.Basic = Attack(28, 25, .8f, 8, 0, 0, 1.65f, 110, stagger: .22f);
                            weapon.Strong = Attack(60, 45, 1.25f, 25, 0, 0, 1.8f, 90, stagger: .6f);
                            weapon.Special = Attack(45, 100, 1.4f, 35, 0, 0, 1.9f, 140, cooldown: 6, stagger: .9f);
                            weapon.OffensiveBranch = "Daño físico"; weapon.TechnicalBranch = "Ruptura y aturdimiento"; weapon.SpecialBranch = "Furia berserker"; break;
                        case WeaponKind.Rapier:
                            weapon.DisplayName = "Estoque";
                            weapon.Basic = Attack(10, 3, .3f, 3, 0, 0, 2, 25, move: .65f);
                            weapon.Strong = Attack(28, 6, .65f, 12, 0, 0, 2.2f, 15, move: .4f);
                            weapon.Special = Attack(55, 10, .5f, 25, 0, 0, 2.2f, 25, cooldown: 4, move: .8f);
                            weapon.OffensiveBranch = "Daño crítico"; weapon.TechnicalBranch = "Esquivas y contraataques"; weapon.SpecialBranch = "Danza de espadas"; break;
                        case WeaponKind.Bow:
                            weapon.DisplayName = "Arco";
                            weapon.Basic = Attack(18, 4, .6f, 0, 0, 1, 20, 0, 28);
                            weapon.Strong = Attack(48, 10, .8f, 12, 0, 1, 24, 0, 32);
                            weapon.Special = Attack(12, 4, 1, 35, 0, catalogue.RainArrows, 20, 0, 20, 7);
                            weapon.Trap = Attack(8, 0, .65f, 15, 0, 2, 1.2f, 0, cooldown: 4, stagger: 2); weapon.Trap.Radius = .65f;
                            weapon.OffensiveBranch = "Disparos precisos"; weapon.TechnicalBranch = "Trampas y movilidad"; weapon.SpecialBranch = "Flechas arcanas"; break;
                    }
                    weapon.Validate(); AssetDatabase.CreateAsset(weapon, file);
                }
                catalogue.Weapons[i] = weapon;
            }
            catalogue.Validate(); EditorUtility.SetDirty(catalogue); AssetDatabase.SaveAssets();
            var loaded = AssetDatabase.LoadAssetAtPath<WeaponCatalogue>(CataloguePath); loaded.Validate();
        }
    }
}
