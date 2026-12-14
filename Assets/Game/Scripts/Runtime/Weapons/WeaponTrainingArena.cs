using System.Collections;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Player;
using UnityEngine;

namespace Edrath.Weapons
{
    // Deliberate Phase 3 fixtures. No enemy AI, rewards, quests or production level.
    public sealed class WeaponTrainingArena : MonoBehaviour
    {
        private ProtagonistSceneBinding binding;
        private GameObject fixtures, strikeSource;
        private CharacterGameplayProfile targetProfile;
        private Material floorMaterial, targetMaterial, defendedMaterial;
        private readonly List<WeaponTrainingTarget> targets = new List<WeaponTrainingTarget>();
        private bool strikePending;
        private static ulong strikeSequence;
        public IReadOnlyList<WeaponTrainingTarget> Targets => targets;
        public int StrikesDelivered { get; private set; }
        public void Initialize(ProtagonistSceneBinding scene) { binding = scene; }
        public void Enter(bool ranged)
        {
            if (binding == null || Edrath.SceneFlow.Bootstrap.Instance!=null&&Edrath.SceneFlow.Bootstrap.Instance.IsWorldCampaign || binding.Player.GetComponent<CharacterActions>().Busy) return;
            if (fixtures == null) Build();
            var actor = binding.Player;
            var combat = actor.GetComponent<WeaponCombat>();
            foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind))) combat.UnlockForTraining(kind);
            actor.GetComponent<CharacterVitals>().RestoreAtRest(); ResetTargets();
            actor.Teleport(new Vector3(ranged ? 35 : 31, 0, 0), Quaternion.identity); binding.CameraRig.SnapToTarget();
        }
        public void ResetTargets() { foreach (var target in targets) target.Vitals.RestoreAtRest(); }
        private void Build()
        {
            fixtures = new GameObject("Phase3_WeaponFixtures_NoAI"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fixtures, gameObject.scene);
            floorMaterial = MakeMaterial("FixtureFloor", new Color32(48, 57, 64, 255));
            targetMaterial = MakeMaterial("FixturePlain", new Color32(103, 75, 56, 255));
            defendedMaterial = MakeMaterial("FixtureDefense", new Color32(112, 128, 132, 255));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "TrainingFloor"; floor.transform.SetParent(fixtures.transform);
            floor.transform.position = new Vector3(35, -.5f, 5); floor.transform.localScale = new Vector3(24, 1, 40); floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            targetProfile = ScriptableObject.CreateInstance<CharacterGameplayProfile>(); targetProfile.name = "Phase3_Fixture_P0"; targetProfile.MaximumHealth = 5000; targetProfile.DamageProtection = 0;
            Target("Defense50_Melee", new Vector3(31, 0, 1.3f), 50);
            Target("Rain_Center", new Vector3(35, 0, 8), 0);
            for (int i = 0; i < 4; i++) Target("Rain_Ring_" + i, new Vector3(35, 0, 8) + Quaternion.AngleAxis(i * 90, Vector3.up) * Vector3.right * 1.2f, 0);
            var moving = Target("Moving_Trap", new Vector3(39, 0, 5), 0); moving.MoveInLane = true; moving.LaneExtent = 1.5f;
            strikeSource = new GameObject("TelegraphedStrikeFixture_NoAI"); strikeSource.transform.SetParent(fixtures.transform);
            Physics.SyncTransforms();
        }
        private static Material MakeMaterial(string name, Color colour)
        { var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; material.SetColor("_BaseColor", colour); return material; }
        private WeaponTrainingTarget Target(string name, Vector3 point, float defense)
        {
            var root = GameObject.CreatePrimitive(PrimitiveType.Capsule); root.name = name; root.transform.SetParent(fixtures.transform);
            root.transform.position = point; var collider = root.GetComponent<CapsuleCollider>(); collider.center = Vector3.up * .9f; collider.height = 1.8f; collider.radius = .3f;
            // Move only the visible mesh to match the grounded hurt volume.
            root.GetComponent<MeshRenderer>().enabled = false;
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule); visual.name = "FixtureMesh"; visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.up * .9f; visual.transform.localScale = new Vector3(.6f, .9f, .6f); Destroy(visual.GetComponent<Collider>());
            visual.GetComponent<Renderer>().sharedMaterial = defense > 0 ? defendedMaterial : targetMaterial;
            var vitals = root.AddComponent<CharacterVitals>(); vitals.Configure(targetProfile, 2); vitals.enabled = false;
            var target = root.AddComponent<WeaponTrainingTarget>(); target.SetDefense(defense); targets.Add(target); return target;
        }
        public bool RequestStrike()
        {
            var actor = binding.Player; if (Edrath.SceneFlow.Bootstrap.Instance!=null&&Edrath.SceneFlow.Bootstrap.Instance.IsWorldCampaign || strikePending || !actor.GetComponent<CharacterVitals>().Alive || actor.InputSuspended) return false;
            if (fixtures == null) Build(); StartCoroutine(Strike(actor)); return true;
        }
        private IEnumerator Strike(ProtagonistController actor)
        {
            strikePending = true; Vector3 point = actor.transform.position; strikeSource.transform.position = point + actor.transform.forward * 1.2f;
            var combat = actor.GetComponent<WeaponCombat>(); combat.World.Ring(point + Vector3.up * .05f, 1.5f, WeaponKind.Axe);
            yield return new WaitForSeconds(.65f);
            if (actor != null && Vector3.Distance(actor.transform.position, point) <= 1.5f)
            {
                actor.GetComponent<CharacterVitals>().Receive(new DamageHit(20, strikeSource, 2, ++strikeSequence, -actor.transform.forward, point)); StrikesDelivered++;
            }
            strikePending = false;
        }
        private void OnDestroy()
        {
            if (fixtures != null) Destroy(fixtures); if (targetProfile != null) Destroy(targetProfile);
            if (floorMaterial != null) Destroy(floorMaterial); if (targetMaterial != null) Destroy(targetMaterial); if (defendedMaterial != null) Destroy(defendedMaterial);
        }
    }
}
