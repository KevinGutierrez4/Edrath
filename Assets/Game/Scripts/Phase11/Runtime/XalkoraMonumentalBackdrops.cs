using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        public int MonumentalBackdrops{get;private set;}
        public float GrandTempleHeight{get;private set;}
        static float EntranceMultiplier(int dungeon)=>dungeon==2||dungeon==3?2.4f:2.2f;
        void MonumentalBackdrop(int dungeon,Vector3 mouth,XalkoraVisualLibrary entranceKit)
        {
            int first=transform.childCount;int island=dungeon+1;
            if(dungeon==0){
                for(int tree=0;tree<7;tree++){
                    float side=tree%2==0?-1:1;var foot=Ground(island,mouth+new Vector3(side*(21+(tree%3)*12),0,27+tree*6));float h=35+tree%3*9;
                    LivingTrunk(foot,h,211+tree);Canopy(foot+Vector3.up*h*.82f,360,5.8f,8,tree%2==0?leaf:leafLight);Canopy(foot+new Vector3(-side*4,h*.6f,0),180,3.4f,5,leaf);Fit("StumpCluster",foot+new Vector3(side*3,0,-2),6+tree%3,tree*43);
                    for(int root=0;root<3;root++){var end=Ground(island,foot+new Vector3(-side*(6+root*3),0,-10-root*2));RootStrand("ColossalButtressRoot",new[]{foot+Vector3.up*(8+root),Vector3.Lerp(foot,end,.45f)+Vector3.up*3,end},1.1f+root*.2f,bark);}
                }
                var ancient=Ground(island,mouth+new Vector3(3,0,66));LivingTrunk(ancient,63,307);Canopy(ancient+Vector3.up*53,600,9,13,leaf);Canopy(ancient+new Vector3(-11,43,2),350,6,9,leafLight);
            }else if(dungeon==1){
                for(int ridge=0;ridge<9;ridge++){
                    float x=(ridge-4)*11;var at=Ground(island,mouth+new Vector3(x,0,48+Mathf.Sin(ridge*1.7f)*13));float height=22+(ridge%3)*8;
                    var rock=Fit("RockCluster",at-Vector3.up*(height*.18f),height,ridge*39+13);rock.name="RearStratifiedCrag_"+ridge;
                    Fit("MossRock",Ground(island,at+new Vector3(5,0,-5)),8+ridge%3*2,ridge*67);
                    if(ridge%2==0)for(int vein=0;vein<3;vein++)Crystal(at+new Vector3((vein-1)*2,3+vein,0),2.4f+vein*.7f,ridge+vein);
                }
                MistVeil(mouth+new Vector3(0,9,48),26,11);
            }else if(dungeon==2){
                for(int clump=0;clump<12;clump++){
                    float angle=clump/11f*Mathf.PI;var foot=Ground(island,mouth+new Vector3(Mathf.Cos(angle)*39,0,35+Mathf.Sin(angle)*34));float height=12+(clump%4)*4;
                    Mushroom(foot,height,clump%3==0?capBlue:cap);Mushroom(Ground(island,foot+new Vector3(5,0,-3)),height*.43f,clump%2==0?cap:capBlue);Fit("MossRock",foot-Vector3.up*(2+clump%3),5+clump%3*2,clump*37);
                    if(clump%2==0){LivingTrunk(foot+new Vector3(-4,0,5),31+clump,clump+300);Vine(foot+new Vector3(-3,23,6),18,clump);}
                }
                MistVeil(mouth+new Vector3(0,5,43),34,9);
            }else if(Resources.Load<XalkoraVisualLibrary>("Phase11/TempleCollection/Library")!=null){BuildTripoTemple(mouth);
            }else{
                var model=Resources.Load<GameObject>("Phase11/MonumentalTemple_v001/GrandTemple");if(model==null)throw new InvalidOperationException("Authored grand temple must be imported");
                var temple=new GameObject("XalkoraMonumentalTemple");temple.transform.SetParent(transform,false);var geometry=Instantiate(model,temple.transform);geometry.name="AuthoredTempleGeometry";temple.transform.localPosition=Vector3.zero;temple.transform.localRotation=Quaternion.identity;
                var renderers=temple.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                temple.transform.localScale*=80/Mathf.Max(.01f,bounds.size.y);bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                if(bounds.center.z<transform.position.z){temple.transform.localRotation=Quaternion.Euler(0,180,0);bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);}
                temple.transform.position+=transform.TransformPoint(mouth+new Vector3(0,-2,26))-new Vector3(bounds.center.x,bounds.min.y,bounds.min.z);
                foreach(var renderer in renderers){renderer.sharedMaterial=MatchedTempleStone();renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;}foreach(var collider in temple.GetComponentsInChildren<Collider>())collider.enabled=false;
                GrandTempleHeight=bounds.size.y;Models++;
                var shrine=Instantiate(entranceKit.Find("Temple"),transform);shrine.name="CarvedUpperTempleSanctum";shrine.transform.localPosition=mouth+new Vector3(0,30.2f,48);shrine.transform.localScale*=2.05f;Models++;Block("UpperSanctumBalconySlab",mouth+new Vector3(0,29.7f,55),new Vector3(40,1,22),MatchedTempleStone());for(int side=-1;side<=1;side+=2){for(int support=0;support<2;support++)Fit("Column",mouth+new Vector3(side*15,-.6f,48+support*14),30.3f,side*2);Vine(mouth+new Vector3(side*18,30,47),19,side+8);}
                for(int side=-1;side<=1;side+=2){for(int buttress=0;buttress<5;buttress++){var at=mouth+new Vector3(side*(48-buttress*5),3+buttress*5,33+buttress*8);Fit("RuinedPillars",at,12+buttress*2,side*15);RootStrand("AncientTempleClimbingRoot",new[]{at+Vector3.up*10,at+new Vector3(-side*3,2,-2),Ground(island,at+new Vector3(-side*7,0,-7))},.8f,bark);}
                    Fit("RitualRuins",Ground(island,mouth+new Vector3(side*48,0,22)),12,side*27);Fit("MossRock",Ground(island,mouth+new Vector3(side*61,0,37)),10,side*37);
                }
                LightAt(mouth+new Vector3(-22,35,32),new Color(.95f,.63f,.28f),4,43);LightAt(mouth+new Vector3(22,35,32),new Color(.95f,.63f,.28f),4,43);
            }
            int lastChild=transform.childCount;var group=new GameObject("MonumentalBackdrop_"+dungeon);group.transform.SetParent(transform,false);for(int child=lastChild-1;child>=first;child--)transform.GetChild(child).SetParent(group.transform,true);MonumentalBackdrops++;
        }
    }
}
