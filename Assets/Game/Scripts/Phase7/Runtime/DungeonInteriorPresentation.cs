using UnityEngine;
using System.Collections;
using System.Linq;

namespace Edrath.Veldrath
{
    // Authored presentation inventory; existing campaign owners retain all rules.
    public sealed class DungeonInteriorPresentation : MonoBehaviour
    {
        public int Dungeon,AuthoredTriangles,SourceTriangles,ReusedProps;
        public GameObject VisualRoot;
        public Renderer[] HiddenLegacy;
        public Light[] LocalLights;
        [System.Serializable]public sealed class GateArt{public string RootName;public Mesh Mesh;public Material Material;}
        public GateArt[] Gates;
        public bool GatesReady{get;private set;}
        IEnumerator Start()
        {
            VeldrathWorldDirector world=null;
            while(world==null||!world.Ready){world=FindObjectsByType<VeldrathWorldDirector>().FirstOrDefault(w=>w.gameObject.scene==gameObject.scene);yield return null;}
            foreach(var art in Gates??System.Array.Empty<GateArt>())
            {
                var gate=gameObject.scene.GetRootGameObjects().FirstOrDefault(g=>g.name==art.RootName);
                if(gate==null){Debug.LogError("Dungeon gate presentation target missing: "+art.RootName);continue;}
                foreach(var renderer in gate.GetComponentsInChildren<MeshRenderer>(true))if(renderer.GetComponent<TextMesh>()==null)renderer.enabled=false;
                var visual=new GameObject("CurvedRootPresentation");visual.transform.SetParent(gate.transform,false);
                visual.AddComponent<MeshFilter>().sharedMesh=art.Mesh;visual.AddComponent<MeshRenderer>().sharedMaterial=art.Material;
                // Existing parent activation remains the only owner of open/closed state.
            }
            GatesReady=true;
        }
    }
}
