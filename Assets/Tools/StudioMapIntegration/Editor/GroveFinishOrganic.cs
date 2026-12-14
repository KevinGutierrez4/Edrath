using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Edrath.Core;
using Edrath.Veldrath;

namespace Edrath.StudioMap.Editor
{
    public static partial class GroveFinishAuthor
    {
        sealed partial class Shape
        {
            void ColoredTri(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc)
            {int aa=V(a,ca),bb=V(b,cb),ccc=V(c,cc);t.AddRange(new[]{aa,bb,ccc});}
            public void Shore(Vector3 p,float radius,float phase)
            {
                const int count=40;p.y=Earth(p)+.014f;
                Vector3 At(float angle,float fraction)
                {
                    float r=radius*(1+.16f*Mathf.Sin(angle*3+phase)+.10f*Mathf.Cos(angle*5-phase));
                    return p+new Vector3(Mathf.Cos(angle)*r*fraction,0,Mathf.Sin(angle)*r*fraction*.72f);
                }
                var clear=Color.white;clear.a=0;
                for(int k=0;k<count;k++)
                {
                    float a=k*Mathf.PI*2/count,b=(k+1)*Mathf.PI*2/count;var innerA=At(a,.67f);var innerB=At(b,.67f);var outerA=At(a,1);var outerB=At(b,1);
                    ColoredTri(p,innerB,innerA,Color.white,Color.white,Color.white);
                    ColoredTri(innerA,innerB,outerB,Color.white,Color.white,clear);ColoredTri(innerA,outerB,outerA,Color.white,clear,clear);
                }
            }
        }
        static void Organic()
        {
            if(File.Exists(Art+"/Meshes/OrganicLeafDrifts0.asset"))throw new IOException("Preserve organic candidate");
            var scene=EditorSceneManager.OpenScene(PhaseSevenScenes.WhisperGrove,OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
            try
            {
                var finish=All<GroveFinishPresentation>(scene).Single();var water=new Material(AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/ShallowRainPools.mat")){name="RainShoreMud"};water.SetColor("_BaseColor",new Color(.26f,.24f,.17f));AssetDatabase.CreateAsset(water,Art+"/Materials/RainShoreMud.mat");
                var leaves=new Material(AssetDatabase.LoadAssetAtPath<Material>(Art+"/Materials/DampLeaves.mat")){name="ClusteredLeafLitter"};leaves.SetColor("_BaseColor",new Color(.48f,.43f,.25f));leaves.SetFloat("_Wind",0);AssetDatabase.CreateAsset(leaves,Art+"/Materials/ClusteredLeafLitter.mat");
                int count=0;for(int zone=0;zone<4;zone++)
                {
                    foreach(var r in finish.ZoneRoots[zone].GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("LeafDrifts")||r.name.StartsWith("RainPools")))r.enabled=false;
                    var center=GroveGroundLayout.Rooms[zone];var drift=new Shape();
                    for(int cluster=0;cluster<10;cluster++)
                    {
                        float a=cluster*2.39996f+zone;var anchor=center+new Vector3(Mathf.Cos(a)*(7.4f+N(cluster,zone)*2.3f),0,Mathf.Sin(a)*(6.5f+N(cluster+8,zone)*1.4f));
                        for(int n=0;n<48;n++)
                        {
                            float angle=n*2.39996f,r=Mathf.Sqrt(N(n+cluster*19,zone))*1.4f;var p=anchor+new Vector3(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r*.7f);if(!GroveGroundLayout.Land(p.x,p.z))continue;p.y=Earth(p)+.008f;
                            float len=.08f+N(n+12,cluster)*.13f;drift.Leaf(p,new Vector3(Mathf.Cos(angle+cluster),.02f,Mathf.Sin(angle+cluster)),len,len*.32f,Color.Lerp(new Color(.69f,.73f,.48f),Color.white,N(n+4,cluster)));count++;
                        }
                    }
                    drift.Save("OrganicLeafDrifts"+zone,finish.ZoneRoots[zone],leaves);
                    if(zone>0)
                    {
                        var pools=new Shape();var sites=zone==1?new[]{new Vector3(-3,0,-1),new Vector3(2.6f,0,1.3f),new Vector3(.5f,0,-3),new Vector3(-1.8f,0,2.4f)}:new[]{new Vector3(-2.6f,0,1.2f),new Vector3(1.5f,0,-2.5f)};
                        foreach(var site in sites)pools.Shore(center+site,.42f+N(site.x,site.z)*.36f,zone+site.x);pools.Save("OrganicRainShore"+zone,finish.ZoneRoots[zone],water);
                    }
                }
                finish.Leaves=count;
                foreach(var l in finish.CanopyLights){l.spotAngle=56;l.innerSpotAngle=32;l.intensity=l.intensity>2?2.6f:1.9f;}
                foreach(var l in All<Light>(scene).Where(l=>l.name=="FilteredForestLight")){l.intensity=1.5f;l.range=12;}
                finish.AddedTriangles=finish.GetComponentsInChildren<MeshFilter>().Where(f=>f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).Sum(f=>f.sharedMesh.triangles.Length/3);
                AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText(Doc+"/Organic.json",JsonUtility.ToJson(Inspect(scene),true));
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
    }
}
