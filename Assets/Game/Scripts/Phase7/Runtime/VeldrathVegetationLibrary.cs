using System;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed class VeldrathVegetationLibrary:ScriptableObject
    {
        [Serializable]public sealed class Entry{public string Id;public Sprite Sprite;public GameObject Prefab;public bool Ground;public float Height;}
        public Entry[] Entries;
        public Entry Find(string id)=>Array.Find(Entries,e=>e.Id==id);
    }
}
