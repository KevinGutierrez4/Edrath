using System;
using System.IO;
using Edrath.Enemies;
using UnityEditor;
using UnityEngine;
namespace Edrath.Enemies.Editor
{
    public static class AttackIdentityAuthor
    {
        public static void Create()
        {
            const string folder="Assets/Game/Art/AttackIdentity3D_v001";
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var library=ScriptableObject.CreateInstance<AttackIdentityLibrary>();
            var log=new System.Text.StringBuilder("{\"success\":true,\"models\":[");
            for(int i=0;i<20;i++)
            {
                string path=folder+"/Signature"+i+".asset";if(File.Exists(path))throw new InvalidOperationException("Preserve existing model: "+path);
                var builder=new EnemyAbilityGeometry3D();EnemyStatusGeometry3D.Build(builder,i,.45f,AttackStatusIdentityVfx.ColorFor(i));var mesh=new Mesh{name=EnemyAbilityCatalogue.Ids[i]+" spatial effect"};builder.Apply(mesh);
                if(builder.Overflowed||mesh.vertexCount>6000||mesh.bounds.size.x<.05f||mesh.bounds.size.y<.05f||mesh.bounds.size.z<.05f)throw new InvalidOperationException("Invalid 3D effect "+i);
                AssetDatabase.CreateAsset(mesh,path);library.Models[i]=mesh;
                if(i>0)log.Append(',');log.Append("{\"id\":\"").Append(EnemyAbilityCatalogue.Ids[i]).Append("\",\"path\":\"").Append(path).Append("\",\"vertices\":").Append(mesh.vertexCount).Append(",\"triangles\":").Append(mesh.triangles.Length/3).Append('}');
            }
            string libraryPath="Assets/Game/Resources/AttackIdentity_v001/Library.asset";if(File.Exists(libraryPath))throw new InvalidOperationException("Preserve library");AssetDatabase.CreateAsset(library,libraryPath);AssetDatabase.SaveAssets();
            log.Append("]}");File.WriteAllText("Docs/VFX/AttackIdentity_20261206/ModelsCreated.json",log.ToString());
        }
    }
}
