using System;
using UnityEngine;
namespace Edrath.Enemies
{
    public static class RepertoireSurface
    {
        public static Material Create(string id)
        {
            var shader=Resources.Load<Shader>("RepertoireFinish_v001/Surface");
            var texture=Resources.Load<Texture3D>("RepertoireFinish_v002/Density")??Resources.Load<Texture3D>("RepertoireFinish_v001/Density");
            if(shader==null||texture==null)return new Material(Resources.Load<Shader>("AttackIdentity_v001/SpatialStatus"));
            var result=new Material(shader);result.SetTexture("_DensityVolume",texture);result.SetFloat("_Pattern",Mathf.Max(0,Array.IndexOf(EnemyAbilityCatalogue.Ids,id)));return result;
        }
    }
}
