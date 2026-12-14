using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Xalkora
{
    // Visual-only sight-line cutout, scoped to regional dressing. Never moves a camera or a collider.
    [DefaultExecutionOrder(945)]public sealed class XalkoraSightLineReadability:MonoBehaviour
    {
        XalkoraFrontier owner;readonly Dictionary<Material,Material> copies=new Dictionary<Material,Material>();
        public int ConvertedMaterials=>copies.Count;
        public void Initialize(XalkoraFrontier frontier)
        {
            owner=frontier;var shader=Resources.Load<Shader>("Phase11/ReadableDressingLit");if(shader==null)throw new System.InvalidOperationException("Regional dressing visibility shader missing");
            foreach(var renderer in GetComponentsInChildren<Renderer>(true)){var materials=renderer.sharedMaterials;bool changed=false;for(int i=0;i<materials.Length;i++){var original=materials[i];if(original==null||original.shader.name!="Universal Render Pipeline/Lit")continue;if(!copies.TryGetValue(original,out var copy)){copy=new Material(shader);copy.CopyPropertiesFromMaterial(original);copy.name=original.name+" [regional visibility]";copies.Add(original,copy);}materials[i]=copy;changed=true;}if(changed)renderer.sharedMaterials=materials;}
        }
        void LateUpdate(){bool active=owner!=null&&owner.Inside&&owner.LiveState.dungeon>=0;Shader.SetGlobalFloat("_XalkoraVisibility",active?1:0);if(active)Shader.SetGlobalVector("_XalkoraPlayer",owner.transform.position);}
        void OnDisable(){Shader.SetGlobalFloat("_XalkoraVisibility",0);}
        void OnDestroy(){Shader.SetGlobalFloat("_XalkoraVisibility",0);foreach(var material in copies.Values)if(material!=null)Destroy(material);}
    }
}
