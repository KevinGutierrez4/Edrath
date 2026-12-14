using Edrath.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Phase5
{
    // Scene ownership only. Particle creation, simulation and budgets stay in the existing pool.
    [DisallowMultipleComponent]
    public sealed class MandateCueContext : MonoBehaviour
    {
        public CombatFxPool Pool { get; private set; }
        public static MandateCueContext ForScene(Scene scene)
        {
            foreach(var root in scene.GetRootGameObjects())
            {
                var found=root.GetComponent<MandateCueContext>();if(found!=null)return found;
            }
            var container=new GameObject("MandateCueContext");SceneManager.MoveGameObjectToScene(container,scene);
            var context=container.AddComponent<MandateCueContext>();
            var authored=Resources.Load<CurseParticleLibrary>("Phase5CurseParticles");
            if(authored==null)throw new System.InvalidOperationException("Authored C1/C2 collection required.");
            authored.Validate();
            foreach(var root in scene.GetRootGameObjects())
            {
                var director=root.GetComponentInChildren<CombatFxDirector>();
                if(director!=null&&director.Pool!=null){context.Pool=director.Pool;context.Pool.RegisterPresentationEntries(authored.Entries);return context;}
            }
            var library=Resources.Load<CombatFxLibrary>("CombatFxApproved");
            if(library==null)throw new System.InvalidOperationException("Approved combat effects required for C1/C2.");
            library.Validate();context.Pool=container.AddComponent<CombatFxPool>();context.Pool.ConfigurePresentation(library,authored.Entries);
            return context;
        }
    }
}
