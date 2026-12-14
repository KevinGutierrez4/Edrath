using System;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed class XalkoraVisualLibrary:ScriptableObject
    {
        [Serializable]public sealed class Entry{public string id;public GameObject prefab;}
        public Entry[] entries=Array.Empty<Entry>();
        public GameObject Find(string id)=>Array.Find(entries,e=>e.id==id)?.prefab;
    }
}
