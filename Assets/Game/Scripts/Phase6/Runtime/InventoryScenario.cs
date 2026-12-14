using System;
using System.Linq;
using Edrath.Inventory;
using UnityEngine;
namespace Edrath.Phase6
{
    // Optional scene composition. A null profile retains all existing F6 demo behaviour.
    public sealed class InventoryScenario:ScriptableObject
    {
        [Serializable]public sealed class Source{public string Id,Label;public ResourceSourceKind Kind;public Vector3 Position;public GameObject Prefab;public ItemStack[] Grants=Array.Empty<ItemStack>();}
        public string Id,PersistenceFolder,IntroMessage;
        public bool ShowTrialControls;
        public ItemStack[] Starter=Array.Empty<ItemStack>();
        public Source[] Sources=Array.Empty<Source>();
        public void Validate()
        {
            if(string.IsNullOrWhiteSpace(Id)||string.IsNullOrWhiteSpace(PersistenceFolder)||PersistenceFolder.Any(c=>!char.IsLetterOrDigit(c)&&c!='-'&&c!='_'))throw new ArgumentException("Scenario identity and safe local folder required");
            if(Sources==null||Sources.Any(s=>s==null||string.IsNullOrWhiteSpace(s.Id)||string.IsNullOrWhiteSpace(s.Label))||Sources.Select(s=>s.Id).Distinct().Count()!=Sources.Length)throw new ArgumentException("Unique scenario sources required");
        }
    }
}
