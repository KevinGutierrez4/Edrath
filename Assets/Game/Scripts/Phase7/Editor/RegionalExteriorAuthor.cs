using System;
using System.IO;
using System.Linq;
using Edrath.Core;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.Phase6;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace Edrath.Veldrath.Editor
{
    public static class RegionalExteriorAuthor
    {
        const string Folder="Assets/Game/Data/Phase9Veldrath/ExteriorBalance_v001";
        static Vector3 Along(VeldrathRegionalRoadNetwork.Route route,float f)
        {
            float length=route.Points.Zip(route.Points.Skip(1),(a,b)=>Vector3.Distance(a,b)).Sum(),walk=length*f;
            for(int i=1;i<route.Points.Length;i++){float d=Vector3.Distance(route.Points[i-1],route.Points[i]);if(walk<=d)return Vector3.Lerp(route.Points[i-1],route.Points[i],walk/d);walk-=d;}return route.Points.Last();
        }
        public static void Build()
        {
            try
            {
                if(AssetDatabase.IsValidFolder(Folder))throw new InvalidOperationException("Exterior version already exists.");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();EditorSceneManager.OpenScene(PhaseSevenScenes.Reference);
                var ground=Object.FindAnyObjectByType<VeldrathGround>();var roads=Resources.Load<VeldrathRegionalRoadNetwork>("F9RegionalRoads");var catalogue=Resources.Load<VeldrathEnemyCatalogue>("F9EnemyFamilies");catalogue.Validate();
                var data=ScriptableObject.CreateInstance<VeldrathExteriorContent>();data.Profiles=new EnemyDefinition[6];
                float[] health={55,115,38,65,85,180},damageScale={.9f,.9f,1,.95f,.9f,.9f};
                string[] stats=new string[6];
                for(int i=0;i<6;i++)
                {
                    var source=catalogue.Profiles[i];var profile=Object.Instantiate(source);var vitals=Object.Instantiate(source.Vitals);vitals.MaximumHealth=health[i];profile.Vitals=vitals;
                    foreach(var attack in profile.Attacks){attack.Damage=Mathf.Round(attack.Damage*damageScale[i]*10)/10;attack.Windup=Mathf.Max(.6f,attack.Windup);attack.Recovery=Mathf.Max(.65f,attack.Recovery);}
                    profile.Coins=source.Coins+2;profile.Validate();AssetDatabase.CreateAsset(vitals,Folder+"/Family"+i+"Vitals.asset");AssetDatabase.CreateAsset(profile,Folder+"/Family"+i+".asset");data.Profiles[i]=profile;
                    stats[i]=source.Id+": HP "+source.Vitals.MaximumHealth+" -> "+health[i]+"; damage multiplier "+damageScale[i]+"; minimum windup .60, recovery .65; coins "+source.Coins+" -> "+profile.Coins;
                }
                // Two encounters per dungeon approach; escalation is by composition, never a new species.
                int[][] groups={new[]{0},new[]{0,2},new[]{3,0},new[]{2,4},new[]{1,2},new[]{3,4,0},new[]{5},new[]{1,4,5}};
                int[] xp={16,24,32,40,48,56,64,72};int[] levels={1,2,3,4,5,6,8,10};
                data.Zones=new VeldrathExteriorContent.Zone[8];data.Resources=new VeldrathExteriorContent.Resource[8];
                for(int i=0;i<8;i++)
                {
                    var road=roads.Routes[i/2];float fraction=i%2==0?.30f:.64f;var centre=Along(road,fraction);centre=ground.At(new Vector2(centre.x,centre.z));
                    if(!NavMesh.SamplePosition(centre,out var centreHit,4,NavMesh.AllAreas))throw new InvalidOperationException("Unreachable exterior trigger "+i);centre=centreHit.position;
                    var direction=(Along(road,Mathf.Min(.95f,fraction+.035f))-centre);direction.y=0;direction.Normalize();var side=Vector3.Cross(Vector3.up,direction);
                    var enemies=new EnemySpawn[groups[i].Length];for(int j=0;j<enemies.Length;j++)
                    {
                        var pos=centre+direction*(10+j*2)+side*(j%2==0?1.3f:-1.3f);
                        if(!NavMesh.SamplePosition(pos,out var hit,5,NavMesh.AllAreas))throw new InvalidOperationException("Unreachable exterior spawn "+i+":"+j);
                        var profile=data.Profiles[groups[i][j]];enemies[j]=new EnemySpawn{DefinitionId=profile.Id,Role=profile.Role,Position=hit.position,Yaw=Mathf.Atan2(-direction.x,-direction.z)*Mathf.Rad2Deg};
                    }
                    data.Zones[i]=new VeldrathExteriorContent.Zone{Id="campaign:f9:exterior:"+i,Label="Veldrath · senda "+(i/2+1)+" / "+(i%2+1),SuggestedLevel=levels[i],CompletionExperience=xp[i],Centre=centre,Enemies=enemies};
                    var resource=centre-direction*5+side*2.4f;resource=ground.At(new Vector2(resource.x,resource.z));
                    data.Resources[i]=new VeldrathExteriorContent.Resource{Id="campaign:f9:resource:"+i,Label=i%2==0?"Hierbas del bosque":"Veta expuesta",Position=resource,Kind=i%2==0?ResourceSourceKind.Plant:ResourceSourceKind.Mineral,Experience=70,Grants=i%2==0?new[]{new ItemStack("material.plant",3),new ItemStack("material.region.1",2)}:new[]{new ItemStack("material.ore",3),new ItemStack("material.basic",2)}};
                }
                data.Validate();AssetDatabase.CreateAsset(data,"Assets/Game/Resources/F9ExteriorEncounters.asset");AssetDatabase.SaveAssets();
                File.WriteAllText("Docs/Phase9/Evidence/FreeImplementation_20261121_01/ExteriorBalance01.json",JsonUtility.ToJson(data,true));File.WriteAllLines("Docs/Phase9/Evidence/FreeImplementation_20261121_01/BalanceChanges01.txt",stats);EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText("Docs/Phase9/Evidence/FreeImplementation_20261121_01/ExteriorAuthor01-error.txt",e.ToString());EditorApplication.Exit(1);}
        }
    }
}
