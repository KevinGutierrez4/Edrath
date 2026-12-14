using System;
using System.Collections.Generic;
using UnityEngine;
namespace Edrath.Character {
    public sealed class GarmentPoseLibrary:ScriptableObject
    {
        public string garmentId,method="Compiled existing artwork per pose; no runtime garment warping";
        public GarmentPoseFrame[] frames=Array.Empty<GarmentPoseFrame>();
        private Dictionary<string,GarmentPoseFrame> lookup;
        public bool TryFrame(string key,out GarmentPoseFrame frame){if(lookup==null){lookup=new Dictionary<string,GarmentPoseFrame>(StringComparer.Ordinal);foreach(var row in frames)lookup.Add(row.key,row);}return lookup.TryGetValue(key,out frame);}
    }
}
