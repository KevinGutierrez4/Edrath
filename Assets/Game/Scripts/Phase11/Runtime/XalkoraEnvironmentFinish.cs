using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraMapArt
    {
        public int FinishedEntrances{get;private set;}public int DailyLifeGroups{get;private set;}public int Lookouts{get;private set;}
        static bool EntranceGroundCut(int island,Vector3 point)
        {
            if(island==0)return false;var d=point-XalkoraArchipelagoLayout.Mouth(island-1);return Mathf.Abs(d.x)<4.6f*EntranceMultiplier(island-1)&&d.z> -3&&d.z<20;
        }
        void FinishedExterior(int dungeon)
        {
            var kit=Resources.Load<XalkoraVisualLibrary>("Phase11/Entrances/Library");if(kit==null)throw new InvalidOperationException("Verified entrance kit must be imported before region dressing");string[] names={"Root","Rock","Fungi","Temple"};var p=XalkoraArchipelagoLayout.Mouth(dungeon);var facade=Instantiate(kit.Find(names[dungeon]),transform);facade.name="DecoratedEntrance_"+names[dungeon];facade.transform.localPosition=p;facade.transform.localScale*=EntranceMultiplier(dungeon);Models++;FinishedEntrances++;var facadeRenderers=facade.GetComponentsInChildren<Renderer>();var footprint=facadeRenderers[0].bounds;foreach(var r in facadeRenderers)footprint.Encapsulate(r.bounds);float recessScale=EntranceMultiplier(dungeon),clearHalf=1.25f*recessScale;float proxyWidth=Mathf.Max(1,footprint.extents.x-clearHalf);foreach(int side in new[]{-1,1}){var proxy=Block("EntranceFacadeCollision",p+new Vector3(side*(clearHalf+proxyWidth*.5f),3*recessScale,4),new Vector3(proxyWidth,6*recessScale,8),roof,true);proxy.GetComponent<Renderer>().enabled=false;}
            var tunnel=Surface("DampEntryInterior_"+dungeon,new Color(.025f,.039f,.027f),new Color(.085f,.12f,.075f),6);tunnel.SetTexture("_SurfaceMap",Resources.Load<Texture2D>("Phase11/TempleStone"));
            Block("EntranceWalkableRecess",p+new Vector3(0,-.16f,8.5f),new Vector3(11.4f*recessScale,.32f,23),dungeon==3?MatchedTempleStone():caveFloor,true);
            for(int side=-1;side<=1;side+=2){var wall=Block("EntranceSideCollision",p+new Vector3(side*5.8f*recessScale,4*recessScale,9),new Vector3(.3f,8*recessScale,22),tunnel,true);wall.GetComponent<Renderer>().enabled=false;}
            var shade=Surface("DeepRecessShadow_"+dungeon,new Color(.002f,.004f,.003f),new Color(.006f,.009f,.007f),6);
            Block("RecessDepthShadow_"+dungeon,p+new Vector3(0,3.5f*recessScale-.5f,19),new Vector3(10*recessScale,7*recessScale,.12f),shade);
            for(int side=-1;side<=1;side+=2)for(int j=0;j<5;j++){var q=p+new Vector3(side*4.8f,.03f,3+j*3);if(dungeon==0){RootStrand("InteriorButtressRoot",new[]{q+Vector3.up*3,q+new Vector3(-side*.7f,.8f,1),q+new Vector3(-side*.9f,.02f,2)},.35f,bark);Canopy(q,10,.8f,.25f,leaf);}else if(dungeon==1){Fit("MossRock",q,Range(.5f,1.4f),j*37);Crystal(q+Vector3.up*.2f,Range(.35f,.85f),j);}else if(dungeon==2)Mushroom(q,Range(.35f,1.1f),j%2==0?cap:capBlue);else Fit("BrokenPillar",q,2.3f,j*21);}
            LightAt(p+new Vector3(-3,3,-3),dungeon==2?new Color(.31f,.35f,.48f):new Color(.85f,.60f,.32f),2.3f,15);LightAt(p+new Vector3(3,2,7),dungeon==1?new Color(.14f,.34f,.25f):new Color(.25f,.22f,.32f),.8f,12);MistVeil(p+new Vector3(0,.45f,10),4.5f,7);
            // A landscape composition frames each complete facade without repeating a generic oval.
            for(int side=-1;side<=1;side+=2)for(int j=0;j<6;j++){
                var at=Ground(dungeon+1,p+new Vector3(side*(13+j%3*4),0,-26+j*8));if(XalkoraArchipelagoLayout.PathDistance(dungeon+1,at)<7)continue;
                if(dungeon==0){LivingTrunk(at,Range(17,27),j+17*side);Canopy(at+Vector3.up*18,190,3.2f,4.5f,leaf);Fit("StumpCluster",at,1.6f,j*43);}
                else if(dungeon==1){var rock=Fit("RockCluster",at,Range(5,9),j*37);KeepCanyonOpen(rock,p,side,dungeon+1);for(int crystal=0;crystal<3;crystal++)Crystal(Ground(dungeon+1,at+new Vector3(side*crystal*.7f,0,2)),Range(.4f,1.8f),j+crystal);}
                else if(dungeon==2){Mushroom(at,Range(3,6),j%2==0?cap:capBlue);for(int m=0;m<5;m++)Mushroom(Ground(dungeon+1,at+new Vector3(Range(-3,3),0,Range(-3,3))),Range(.2f,.8f),cap);if(j%3==0)Pool(at,3);}
                else{Fit(j%2==0?"RuinedPillars":"RitualRuins",at,Range(4,7),j*31);RootStrand("TempleWallRoot",new[]{at+Vector3.up*5,at+new Vector3(-side*2,1,1),at+new Vector3(-side*3,0,3)},.4f,bark);}
            }
            MonumentalBackdrop(dungeon,p,kit);if(dungeon==3){CeremonialPrecinct(p);for(int side=-1;side<=1;side+=2){var at=Ground(4,p+new Vector3(side*20,0,8));Fit("AltarRuins",at,5.5f,side*90);Fit("RuinedPillars",Ground(4,at+new Vector3(side*8,0,10)),9,side*27);}}
            FinishEntranceLandscape(dungeon);
        }
        void FinishIslandEnvironments()
        {
            var weathered=new System.Collections.Generic.Dictionary<Material,Material>();foreach(var building in GetComponentsInChildren<Transform>())if(building.name.StartsWith("XalkoraSettlement_",StringComparison.Ordinal))foreach(var renderer in building.GetComponentsInChildren<Renderer>()){var mats=renderer.sharedMaterials;for(int m=0;m<mats.Length;m++){if(!weathered.TryGetValue(mats[m],out var copy)){copy=new Material(mats[m]){name="WeatheredJungleSettlement"};if(copy.HasProperty("_BaseColor"))copy.SetColor("_BaseColor",copy.GetColor("_BaseColor")*new Color(.78f,.88f,.82f));weathered.Add(mats[m],copy);materials.Add(copy);}mats[m]=copy;}renderer.sharedMaterials=mats;}
            for(int island=0;island<5;island++){
                var c=XalkoraArchipelagoLayout.Centers[island];AmbientVolume(c+Vector3.up*5,island);
                for(int side=0;side<2;side++){var p=XalkoraArchipelagoLayout.SpurEnd(island,side);Lookouts++;var at=Ground(island,p+new Vector3(side==0?-6:6,0,2));Fit(island==2?"RockCluster":"RitualRuins",at,island==2?3.5f:2.5f,island*57+side*77);Fit("MossRock",Ground(island,at+Vector3.back*3),1.2f,side*32);if(island==3)Mushroom(at,2.7f,capBlue);else Canopy(at+Vector3.up*.15f,35,1.4f,.5f,leafLight);}
                if(island<4){DailyLifeGroups++;var dock=XalkoraArchipelagoLayout.Dock(island);FishingRack(dock+new Vector3(-6,0,5),island);for(int pile=0;pile<4;pile++){var at=dock+new Vector3(6,0,13+pile*2);Fit(pile%2==0?"WoodCrate":"Barrels",at,.9f,pile*19);}
                    foreach(var home in GetComponentsInChildren<Transform>())if(home.name.StartsWith("XalkoraSettlement_"+island+"_House",StringComparison.Ordinal)){var p=Ground(island,transform.InverseTransformPoint(home.position)+new Vector3(6,0,6));if(XalkoraArchipelagoLayout.PathDistance(island,p)<6)continue;Worksite(p,island);}}
            }
        }
        void DressGatheringNode(GameObject visual,Vector3 p,int island,bool ore)
        {
            int first=transform.childCount;if(ore){for(int j=0;j<4;j++)Crystal(p+new Vector3((j-1.5f)*.23f,.32f,j%2*.2f),.25f+j*.06f,j+island);}else{for(int j=0;j<3;j++)Canopy(p+new Vector3(Mathf.Sin(j*2.1f)*.4f,.18f,Mathf.Cos(j*2.1f)*.4f),18,.65f+j*.1f,.1f,j%2==0?leafLight:leaf);}
            for(int child=transform.childCount-1;child>=first;child--)transform.GetChild(child).SetParent(visual.transform,true);
            if(island==3)for(int j=0;j<3;j++)Mushroom(Ground(island,p+new Vector3(j-1,.02f,1.6f)),.35f,cap);
        }
        void Worksite(Vector3 p,int island)
        {
            Block("WorktableTop",p+Vector3.up*.85f,new Vector3(2.4f,.12f,1.1f),timber);foreach(int side in new[]{-1,1})Block("WorktableLeg",p+new Vector3(side*.9f,.4f,0),new Vector3(.13f,.8f,.75f),timber);Fit("WoodCrate",p+new Vector3(1.8f,0,1),.65f,17);
            if(island==2){for(int j=0;j<4;j++)Crystal(p+new Vector3((j-1.5f)*.45f,.9f,0),.24f+j*.06f,j);}else if(island==3){for(int j=0;j<4;j++)Mushroom(p+new Vector3((j-1.5f)*.4f,.93f,0),.22f,cap);}else for(int j=0;j<3;j++)Canopy(p+new Vector3((j-1)*.6f,.93f,0),6,.4f,.04f,leafLight);
            for(int j=0;j<3;j++)Beam("BundledFirewood",p+new Vector3(-1.2f,j*.15f,-1),p+new Vector3(.3f,j*.15f,-1),.13f,bark);
        }
        void FishingRack(Vector3 p,int island)
        {
            foreach(int side in new[]{-1,1})Block("DryingRackPost",p+new Vector3(side*1.8f,1.4f,0),new Vector3(.13f,2.8f,.13f),timber);Beam("DryingRackCrossbar",p+new Vector3(-1.9f,2.7f,0),p+new Vector3(1.9f,2.7f,0),.12f,timber);
            for(int x=0;x<9;x++)RootStrand("HangingFishingNet",new[]{p+new Vector3(-1.7f+x*.42f,2.65f,0),p+new Vector3(-1.7f+x*.42f,1.6f,.18f),p+new Vector3(-1.7f+x*.42f,.55f,0)},.014f,timber);for(int y=0;y<7;y++)RootStrand("NetCrossKnot",new[]{p+new Vector3(-1.7f,.55f+y*.34f,0),p+new Vector3(0,.45f+y*.34f,.16f),p+new Vector3(1.7f,.55f+y*.34f,0)},.014f,timber);
        }
        void AmbientVolume(Vector3 p,int island)
        {
            var root=new GameObject("IslandCanopyDust_"+island);root.transform.SetParent(transform,false);root.transform.localPosition=p;var particles=root.AddComponent<ParticleSystem>();particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=particles.main;main.loop=true;main.startLifetime=14;main.startSpeed=.045f;main.startSize=new ParticleSystem.MinMaxCurve(.025f,.07f);main.maxParticles=180;main.simulationSpace=ParticleSystemSimulationSpace.Local;var emission=particles.emission;emission.rateOverTime=9;var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(100,9,110);var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=Resources.Load<Mesh>("EnemyAbilities/Debris3D");renderer.sharedMaterial=island==3?cap:capBlue;renderer.shadowCastingMode=ShadowCastingMode.Off;particles.Play();
        }
    }
}
