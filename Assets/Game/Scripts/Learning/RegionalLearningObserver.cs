using Edrath.Atlas;
using Edrath.Core;
using Edrath.Ignaroth;
using Edrath.Nivoria;
using Edrath.SceneFlow;
using Edrath.Xalkora;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Learning
{
    // Composition adapter above the regional assemblies; no region depends on this guide.
    public sealed class RegionalLearningObserver:MonoBehaviour
    {
        float next;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
        static void Loaded(Scene scene,LoadSceneMode mode)
        {if(Bootstrap.Instance?.IsWorldCampaign!=true||!PhaseSevenScenes.IsCampaignPath(scene.path))return;var go=new GameObject("RegionalLearningObservations");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<RegionalLearningObserver>();}
        void Update()
        {
            var director=PlayerLearningDirector.Current;var player=director?.Binding;if(player==null||Time.unscaledTime<next)return;next=Time.unscaledTime+.5f;
            var atlas=FindAnyObjectByType<AtlasPanel>();if(atlas!=null&&atlas.Opened)director.Progress.Learn("map");
            var north=player.GetComponent<NivoriaFrontier>();if(north!=null&&north.Ready&&north.Inside)
            {
                player.Offer("cold");director.Progress.Discover("region:nivoria","Exploración","Nivoria","Has llegado a Nivoria. Busca calor y refugio y consulta la exposición al frío antes de seguir explorando.");
                var state=north.CaptureState();player.SetContext("nivoria:"+(state.galleryInside?"gallery":state.dungeon.ToString()));if(state.galleryInside)player.Offer("shipwreck");else if(state.dungeon>0)player.Offer(state.dungeon==1?"observatory":state.dungeon==2?"permafrost":"crypt");
            }
            var jungle=player.GetComponent<XalkoraFrontier>();if(jungle!=null&&jungle.Ready&&jungle.Inside)
            {var state=jungle.CaptureState();player.SetContext("xalkora:"+state.dungeon);player.Offer("spores");if(state.dungeon>=0)player.Offer(new[]{"jaws","acid","dreams","growth"}[state.dungeon]);director.Progress.Discover("region:xalkora","Exploración","Xal’Kora","Has llegado a Xal’Kora. Observa la contaminación y consulta los mecanismos del sector antes de comprometer una ruta.");}
            var ash=player.GetComponent<IgnarothFrontier>();if(ash!=null&&ash.Ready&&ash.Inside)
            {player.SetContext("ignaroth:"+ash.ActiveDungeon);player.Offer("heat");if(ash.ActiveDungeon>=0)player.Offer(new[]{"ventilation","bastions","forge","conduits"}[ash.ActiveDungeon]);director.Progress.Discover("region:ignaroth","Exploración","Ignaroth","Has llegado a Ignaroth. El refugio reduce la exposición al calor; la lava sigue siendo un peligro de contacto.");}
            director.RegionalObjective=ash!=null&&ash.Ready&&ash.Inside?ash.RegionHeading:jungle!=null&&jungle.Ready&&jungle.Inside?jungle.RegionHeading:north!=null&&north.Ready&&north.Inside?north.RegionHeading:null;
            if((north==null||!north.Inside)&&(jungle==null||!jungle.Inside)&&(ash==null||!ash.Inside))player.SetContext("veldrath:"+(player.GetComponent<Edrath.Veldrath.VeldrathQuestWorld>()?.SceneCode??"outside"));
        }
    }
}
