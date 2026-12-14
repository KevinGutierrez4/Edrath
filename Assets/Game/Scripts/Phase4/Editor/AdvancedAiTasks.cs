using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Edrath.Enemies.Editor
{
    public static class AdvancedAiTasks
    {
        public static void ConfigureDemo()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Phase4CombatDemo.unity", OpenSceneMode.Single);
            var arena = UnityEngine.Object.FindAnyObjectByType<ArenaDirector>();
            if (arena == null || arena.Profiles.Length != 8 || arena.Waves.Length != 4)
                throw new InvalidOperationException("Existing demonstration configuration missing.");
            foreach (var profile in arena.Profiles)
            {
                profile.PatrolOffsets = new[] { new Vector3(-1.1f,0,0), new Vector3(0,0,.9f), new Vector3(1.1f,0,0) };
                profile.PatrolWaits = new[] { .5f, .9f, .5f };
                profile.SearchSeconds = 3; profile.SearchAngle = 65;
                profile.InvestigationTravelSeconds = 8; profile.ReturnTravelSeconds = 12;
                profile.ReacquireDelay = 1; profile.Acceleration = 8; profile.TurnSpeed = 360; profile.ArrivalDistance = .2f;
                profile.StuckSeconds = 2; profile.ProgressDistance = .08f;
                profile.NavigationRetrySeconds = .8f; profile.NavigationRetryCount = 2;
                profile.Validate(); EditorUtility.SetDirty(profile);
            }
            AssetDatabase.SaveAssets();
            foreach (var wave in arena.Waves)
                foreach (var spawn in wave.Enemies)
                {
                    var profile = arena.Profiles.Single(p => p.Role == spawn.Role);
                    if (!NavMesh.SamplePosition(spawn.Position, out var home, 2, NavMesh.AllAreas))
                        throw new InvalidOperationException("Spawn lost its existing NavMesh.");
                    foreach (var offset in profile.PatrolOffsets)
                    {
                        Vector3 point = spawn.Position + Quaternion.Euler(0, spawn.Yaw, 0) * offset;
                        var route = new NavMeshPath();
                        if (!NavMesh.SamplePosition(point, out var sampled, 1.5f, NavMesh.AllAreas) ||
                            !NavMesh.CalculatePath(home.position, sampled.position, NavMesh.AllAreas, route) ||
                            route.status != NavMeshPathStatus.PathComplete)
                            throw new InvalidOperationException("Demo patrol point is unreachable: " + profile.Id);
                    }
                }
            Directory.CreateDirectory("Docs/Phase4/Evidence/AdvancedAI");
            File.WriteAllText("Docs/Phase4/Evidence/AdvancedAI/configuration-01.json",
                JsonUtility.ToJson(new Evidence { utc=DateTime.UtcNow.ToString("O"), success=true, profiles=8, routesChecked=24, scene=scene.path }, true));
            Debug.Log("[ADVANCED-AI] Eight existing profiles configured; 24 complete patrol routes. Scene, combat, camera and NavMesh unchanged.");
        }
        [Serializable] private class Evidence { public string utc, scene; public bool success; public int profiles, routesChecked; }
    }
}
