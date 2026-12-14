using System;
using UnityEngine;
namespace Edrath.Nivoria
{
    public static class NivoriaDungeonProportions
    {
        // Original room/reward sizes, restored by user correction; weathering never resizes geometry.
        static readonly float[] extents={9,9,8,7,9,8,9,7,9,9,8,7,9,8,9,7};
        public static float Extent(int index){if(index<0||index>=extents.Length)throw new ArgumentOutOfRangeException(nameof(index));return extents[index];}
        public static float Frost(int zone)=>zone==2?.95f:zone==3?.62f:zone==1?.5f:.38f;
        public static float Warmth(int zone)=>zone==0?.48f:zone==1?.28f:zone==3?.12f:0;
        public static Color FrostColor(int zone)=>zone==2?new Color(.56f,.8f,.91f):zone==3?new Color(.69f,.73f,.83f):zone==1?new Color(.71f,.84f,.89f):new Color(.72f,.81f,.82f);
    }
    public sealed partial class NivoriaLandscape
    {
        void DungeonClimateDeck(Vector3 p,float width,float depth,Material material)
        {
            int boards=Mathf.CeilToInt(depth/.7f);for(int i=0;i<boards;i++)Box("FrozenNauticalFloorboard",p+new Vector3(0,.015f,-depth*.5f+(i+.5f)*depth/boards),new Vector3(width,.025f,depth/boards*.94f),material,false);
        }
        Material DungeonSurfaceMaterial(Material source,int zone)
        {
            var material=new Material(source){name=source.name+"_DungeonClimate_"+zone};
            var tint=zone==0?new Color(1.08f,.98f,.88f):zone==1?new Color(1.05f,1.04f,.99f):zone==2?new Color(.85f,1.06f,1.13f):new Color(1.03f,.97f,1.06f);
            material.color=source.color*tint;materials.Add(material);return material;
        }
        void ApplyDungeonPropClimate(GameObject prop,int index,float groundY)
        {
            int zone=index/4;var shader=Resources.Load<Shader>("Nivoria/DungeonExpansion/WeatheredProp");
            if(shader==null)throw new InvalidOperationException("Dungeon weathering shader missing");
            foreach(var renderer in prop.GetComponentsInChildren<Renderer>())
            {
                var originals=renderer.sharedMaterials;var local=new Material[originals.Length];
                for(int slot=0;slot<local.Length;slot++)
                {
                    var source=originals[slot];var material=new Material(shader){name="DungeonProp_"+index+"_Climate"};
                    foreach(var property in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})if(source.HasProperty(property))material.SetTexture(property,source.GetTexture(property));
                    if(source.HasProperty("_BaseMap")){material.SetTextureScale("_BaseMap",source.GetTextureScale("_BaseMap"));material.SetTextureOffset("_BaseMap",source.GetTextureOffset("_BaseMap"));}
                    material.SetColor("_BaseColor",Color.white);material.SetColor("_FrostColor",NivoriaDungeonProportions.FrostColor(zone));
                    material.SetFloat("_Frost",NivoriaDungeonProportions.Frost(zone));material.SetFloat("_MaterialWarmth",NivoriaDungeonProportions.Warmth(zone));material.SetFloat("_GroundY",groundY);material.SetFloat("_FrostHeight",zone==2?1.8f:.9f);
                    materials.Add(material);local[slot]=material;
                }
                renderer.sharedMaterials=local;
            }
        }
    }
}
