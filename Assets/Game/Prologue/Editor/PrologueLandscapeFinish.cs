using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Edrath.Prologue.Editor
{
    public static class PrologueLandscapeFinish
    {
        const string AssetsRoot="Assets/Game/Prologue";
        const string Evidence=".phase-evidence/PrologueProduction_20261208";
        static float Height(float x,float z)
        {
            float distance=Mathf.Sqrt(x*x+z*z);
            float hill=Mathf.SmoothStep(0,1,Mathf.InverseLerp(45,100,distance));
            return Mathf.Sin(x*.055f)*.8f+Mathf.Sin(z*.047f)*.55f+Mathf.Pow(Mathf.Max(0,Mathf.Abs(x)-29)*.08f,2)*Mathf.Clamp01((65-distance)/20)+hill*(13+Mathf.Sin(x*.033f+z*.022f)*6+Mathf.Sin(z*.07f)*3);
        }
        public static void FinishLandscape()
        {
            try
            {
                const string scenePath="Assets/Scenes/Prologue_OriginVillage.unity";File.Copy(scenePath,Evidence+"/Before/Village-before-landscape-02.unity",false);
                var scene=EditorSceneManager.OpenScene(scenePath);
                var canopyShader=AssetDatabase.LoadAssetAtPath<Shader>(AssetsRoot+"/Environment/OriginCanopy.shader");
                foreach(var message in ShaderUtil.GetShaderMessages(canopyShader))if(message.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)throw new Exception(message.message);
                var landscape=GameObject.Find("Paisaje y vegetación");
                foreach(Transform child in landscape.transform)if(child.name.Contains("Tree"))child.gameObject.SetActive(false);
                var forest=new GameObject("Bosque de origen · Copas y raíces propias").transform;
                var materialCache=new Dictionary<string,Material>();Directory.CreateDirectory(AssetsRoot+"/Models/OriginTrees/Materials");AssetDatabase.Refresh();
                int treeCount=0;
                for(int i=0;i<72;i++)
                {
                    float angle=i*2.399963f;float radius=36+(i%6)*4.5f;float x=Mathf.Cos(angle)*radius,z=Mathf.Sin(angle)*radius;
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(AssetsRoot+"/Models/OriginTrees/OriginTree"+(i%3)+".fbx");if(prefab==null)throw new Exception("Tree model missing");
                    var tree=(GameObject)PrefabUtility.InstantiatePrefab(prefab,forest);tree.transform.position=new Vector3(x,Height(x,z),z);tree.transform.rotation=Quaternion.Euler(0,i*137,0);tree.transform.localScale=Vector3.one*(.82f+(i%5)*.08f);
                    foreach(var renderer in tree.GetComponentsInChildren<Renderer>())
                    {
                        var slots=renderer.sharedMaterials;
                        for(int j=0;j<slots.Length;j++)
                        {
                            var source=slots[j];if(source==null)continue;
                            if(!materialCache.TryGetValue(source.name,out var material))
                            {
                                bool foliage=source.name.Contains("Leaf");material=new Material(foliage?canopyShader:Shader.Find("Universal Render Pipeline/Lit")){name=source.name};
                                material.SetColor("_BaseColor",source.HasProperty("_Color")?source.GetColor("_Color"):new Color(.25f,.35f,.12f));
                                if(!foliage)material.SetFloat("_Smoothness",.14f);
                                AssetDatabase.CreateAsset(material,AssetsRoot+"/Models/OriginTrees/Materials/"+source.name+".mat");materialCache.Add(source.name,material);
                            }
                            slots[j]=material;
                        }
                        renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tree.transform);treeCount++;
                }
                const int count=200;const float half=160;var positions=new Vector3[(count+1)*(count+1)];var uv=new Vector2[positions.Length];var indices=new int[count*count*6];
                for(int z=0;z<=count;z++)for(int x=0;x<=count;x++)
                {
                    int index=z*(count+1)+x;float px=-half+x*half*2/count,pz=-half+z*half*2/count;positions[index]=new Vector3(px,Height(px,pz),pz);uv[index]=new Vector2(px*.08f,pz*.08f);
                    if(x==count||z==count)continue;int t=(z*count+x)*6;indices[t]=index;indices[t+1]=index+count+1;indices[t+2]=index+1;indices[t+3]=index+1;indices[t+4]=index+count+1;indices[t+5]=index+count+2;
                }
                var terrain=new Mesh{name="Origin landscape with enclosing hills",indexFormat=IndexFormat.UInt32};terrain.vertices=positions;terrain.uv=uv;terrain.triangles=indices;terrain.RecalculateNormals();terrain.RecalculateBounds();AssetDatabase.CreateAsset(terrain,AssetsRoot+"/Environment/OriginLandscape_v002.asset");
                var floor=GameObject.Find("Relieve continuo de la aldea");floor.GetComponent<MeshFilter>().sharedMesh=terrain;floor.GetComponent<MeshCollider>().sharedMesh=terrain;
                // Added gable meshes inherit the same owned materials as the rest of the house.
                var home=GameObject.Find("Hogar del explorador · Interior y exterior");
                foreach(var renderer in home.GetComponentsInChildren<Renderer>())
                {
                    var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)if(slots[i]!=null){var owned=AssetDatabase.LoadAssetAtPath<Material>(AssetsRoot+"/Models/HeroHome/Materials/"+slots[i].name+".mat");if(owned!=null)slots[i]=owned;}
                    renderer.sharedMaterials=slots;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }
                RenderSettings.fogDensity=.012f;RenderSettings.fogColor=new Color(.57f,.66f,.61f);
                EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Evidence+"/Landscape02.json",JsonUtility.ToJson(new Receipt{trees=treeCount,groundVertices=positions.Length,fullPrologueComplete=false},true));EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);File.WriteAllText(Evidence+"/Landscape02Failure.txt",error.ToString());EditorApplication.Exit(1);}
        }
        [Serializable]sealed class Receipt{public int trees,groundVertices;public bool fullPrologueComplete;}
    }
}
