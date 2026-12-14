using System;
using System.IO;
using System.Linq;
using Edrath.Veldrath;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Edrath.StudioMap.Editor
{
    public static partial class StudioMapIntegrationAuthor
    {
        static void MaskPolishTownPaving(string id)
        {
            var scene=Open();var state=All<WorldPolishPresentation>(scene).Single();string output="Assets/Game/Data/Phase9Veldrath/WorldPolish/"+id;if(Directory.Exists(output))throw new IOException("Preserve town mask revision");Directory.CreateDirectory(output);AssetDatabase.Refresh();int changed=0,cleared=0;
            foreach(var f in state.DetailRoot.GetComponentsInChildren<MeshFilter>())
            {
                var original=f.sharedMesh;var mesh=UnityEngine.Object.Instantiate(original);mesh.name=original.name+"_TownPavingProtected";var colors=mesh.colors;var v=mesh.vertices;if(colors.Length!=v.Length)throw new InvalidDataException("Contour vertex alpha required");
                for(int i=0;i<v.Length;i++){var world=f.transform.TransformPoint(v[i]);float opacity=PolishTownOpacity(new Vector2(world.x,world.z));if(colors[i].a>0&&opacity<1)cleared++;colors[i].a*=opacity;}
                mesh.colors=colors;AssetDatabase.CreateAsset(mesh,output+"/"+original.name+".asset");f.sharedMesh=mesh;EditorUtility.SetDirty(f);changed++;
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Town mask scene save failed");File.WriteAllText(PolishDoc+"/"+id+".json","{\"meshes\":"+changed+",\"verticesFaded\":"+cleared+",\"scope\":\"Existing city paving owns its interior; regional visual ribbons fade outside town boundary+2..8. Physics/navigation/vertices/indices unchanged.\"}");
        }
    }
}
