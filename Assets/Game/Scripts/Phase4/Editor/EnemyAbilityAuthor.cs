using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class EnemyAbilityAuthor
    {
        public static void Prepare()
        {
            var solidShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Resources/EnemyAbilities/AbilitySurface3D.shader");var volumeShader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Resources/EnemyAbilities/ArcaneVolume3D.shader");
            if(solidShader==null||volumeShader==null||!solidShader.isSupported||!volumeShader.isSupported)throw new System.InvalidOperationException("3D ability shaders unsupported");
            const string debrisPath="Assets/Game/Resources/EnemyAbilities/Debris3D.asset";
            var debris=AssetDatabase.LoadAssetAtPath<Mesh>(debrisPath);var authored=EnemyAbilityGeometry3D.Debris();
            if(debris==null)AssetDatabase.CreateAsset(authored,debrisPath);else{EditorUtility.CopySerialized(authored,debris);EditorUtility.SetDirty(debris);Object.DestroyImmediate(authored);}
            var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Resources/EnemyAbilities/LivingAbility.shader");
            if(shader==null||!shader.isSupported)throw new System.InvalidOperationException("Enemy ability shader unsupported");
            for(int i=0;i<4;i++)
            {
                string path="Assets/Game/Resources/EnemyAbilities/Element"+i+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_Tint",EnemyAbilityCatalogue.ColorFor(i==3?"nivoria:coloso-permafrost":i==2?"veldrath:viuda-musgosa":i==1?"veldrath:sepulturero-micelar":"veldrath:vigia-corteza"));mat.SetFloat("_Style",i);mat.renderQueue=3012;EditorUtility.SetDirty(mat);
                var tint=mat.GetColor("_Tint");
                foreach(bool solid in new[]{true,false})
                {
                    string p="Assets/Game/Resources/EnemyAbilities/"+(solid?"Solid":"Volume")+i+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);
                    if(m==null){m=new Material(solid?solidShader:volumeShader);AssetDatabase.CreateAsset(m,p);}
                    m.SetColor("_GlowColor",tint);m.SetFloat("_Style",i);m.SetFloat("_Fade",1);
                    if(solid)m.SetColor("_BaseColor",i==0?new Color(.24f,.125f,.048f):i==1?new Color(.3f,.16f,.35f):i==2?new Color(.24f,.12f,.25f):new Color(.22f,.49f,.64f));
                    m.renderQueue=solid?2005:3015;EditorUtility.SetDirty(m);
                }
            }
            AssetDatabase.SaveAssets();
            var rows=EnemyAbilityCatalogue.Ids.Select(id=>{var a=EnemyAbilityCatalogue.Signature(id);return id+" | "+a.Label+" | "+a.Delivery+" | radius="+a.BurstRadius+" | windup="+a.Windup+" | recovery="+a.Recovery+" | cooldown="+a.Cooldown+" | phase="+a.MinimumPhase+" | ultimate="+a.Ultimate;});
            Directory.CreateDirectory("Docs/EnemyAbilities_20261206");File.WriteAllLines("Docs/EnemyAbilities_20261206/AbilityManifest.txt",rows);
            File.WriteAllText("Docs/EnemyAbilities_20261206/Prepared.json","{\"success\":true,\"species\":20,\"materials\":12,\"principalGeometry\":\"real3D\",\"shaders\":3,\"debrisMesh\":true,\"billboardAtlas\":false}");
            EditorApplication.Exit(0);
        }
    }
}
