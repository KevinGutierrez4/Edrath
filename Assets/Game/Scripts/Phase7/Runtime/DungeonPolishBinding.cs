using System.Collections;
using System.Linq;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed partial class DungeonCompositionPresentation
    {
        public DungeonPolishContent PolishContent{get;private set;}
        IEnumerator BindPolish()
        {
            var prefab=Resources.Load<GameObject>("VeldrathDungeonPolish/D"+Dungeon);if(prefab==null)yield break;
            var root=Instantiate(prefab,transform,false);root.name="DungeonProductionDressing";
            PolishContent=root.GetComponent<DungeonPolishContent>();if(PolishContent==null)yield break;
            yield return PolishContent.Bind(world);
            Cutaway=Cutaway.Concat(PolishContent.BoundCutaway).Distinct().ToArray();
        }
    }
}
