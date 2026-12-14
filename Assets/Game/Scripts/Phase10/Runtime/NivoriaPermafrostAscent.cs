using System;
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        static readonly Vector3[] ascentRoute={new Vector3(0,0,0),new Vector3(0,0,12),new Vector3(-18,4,34),new Vector3(18,8,54),new Vector3(-18,12,74),new Vector3(18,16,94),new Vector3(0,20,116)};
        public static Vector3 AscentOrigin=>RegionalOrigin(2)+Vector3.back*160;
        public static int AscentWaypointCount=>ascentRoute.Length;
        public static Vector3 AscentWaypoint(int index)=>AscentOrigin+ascentRoute[index];
        public static Vector3 AscentEntry=>AscentOrigin+Vector3.up*.05f;
        public static Vector3 AscentRest=>AscentOrigin+new Vector3(2,.05f,2);
        public static Vector3 AscentSummit=>AscentWaypoint(6)+Vector3.up*.05f;
        public static Vector3 AscentSpecterPoint(int index)=>AscentWaypoint(index+2)+new Vector3(index%2==0?2:-2,.05f,0);
        public bool InPermafrostAscent=>state.dungeon==2&&state.permafrostAscent;
        public EnemyActor AscentSpecter(int index)=>ascentSpecters[index];
        GameObject ascentRoot;readonly EnemyActor[] ascentSpecters=new EnemyActor[3];
        string AscentPrompt=>Near(AscentEntry,2.2f)?"Volver al exterior de Nivoria":Near(AscentSummit,3)?"Descender a la Fosa del Permafrost":Near(AscentRest,2)?"Descansar y guardar antes del ascenso":null;
        void BuildPermafrostAscent()
        {
            ascentRoot=new GameObject("PermafrostMountainAscent");ascentRoot.transform.SetParent(sector.transform,false);int first=sector.transform.childCount;
            landscape.PermafrostMountain(AscentOrigin-Origin);
            Sign("Puente del Permafrost · entrada y retorno",AscentEntry-Origin+Vector3.up*2.6f);Sign("Grieta de la cima · descender a la Fosa",AscentSummit-Origin+Vector3.up*3);
            for(int i=sector.transform.childCount-1;i>=first;i--)sector.transform.GetChild(i).SetParent(ascentRoot.transform,true);
        }
        bool InteractAscent()
        {
            if(Near(AscentEntry,2.2f)){Travel(s=>{s.permafrostAscent=false;s.dungeon=0;},RouteMarker(2)+Vector3.right*3);return true;}
            if(Near(AscentSummit,3)){state.permafrostAscent=false;SynchronizeExpansion();actor.Teleport(RegionalEntry(2),Quaternion.identity);ClearRegionalTransients();World.SetNotice("La cima conduce a las grietas del Permafrost. Estabiliza los anclajes.");return true;}
            if(Near(AscentRest,2)){SaveShelter();return true;}return false;
        }
        void SynchronizeAscent()
        {
            if(ascentRoot==null)return;bool here=InPermafrostAscent;ascentRoot.SetActive(here);PresentAscentExterior(here);
            for(int i=0;i<3;i++)
            {
                bool alive=(state.ascentDefeatedMask&(1<<i))==0;
                if(here&&alive&&ascentSpecters[i]==null)
                {
                    var profile=NivoriaFamilies.Profile(1);profile.Vitals.MaximumHealth=50;profile.HoverHeight=.8f;profile.SightRange=9;profile.KeepSightRange=12;profile.LeashRadius=10;profile.PreferredDistance=3.5f;profile.ReactionSeconds=.85f;profile.PatrolOffsets=new[]{new Vector3(-1,0,-1),new Vector3(1,0,1)};profile.PatrolWaits=new[]{1.4f,1.8f};profile.Validate();additionalProfiles.Add(profile);
                    ascentSpecters[i]=NivoriaRegionalActors.Spawn(profile,ascentRoot.transform,AscentSpecterPoint(i),World.Host.Arena,(ulong)(130100+i));
                }
                if(ascentSpecters[i]!=null)ascentSpecters[i].gameObject.SetActive(here&&alive);
            }
        }
        void TickAscent(bool active)
        {
            for(int i=0;i<3;i++)
            {
                var enemy=ascentSpecters[i];if(enemy==null)continue;if(!enemy.Vitals.Alive){state.ascentDefeatedMask|=1<<i;if(Time.time-enemy.DeathAt>.85f)enemy.gameObject.SetActive(false);}
                enemy.Brain.enabled=InPermafrostAscent&&(active||(Time.timeScale<=0&&vitals.Alive));if(!active){enemy.Mover.Suspend(true);if(!vitals.Alive||Time.timeScale>0)enemy.Attack.Cancel();}
            }
            if(!active||!InPermafrostAscent)return;var p=transform.position-AscentOrigin;
            if(p.y< -3||p.y>32||Mathf.Abs(p.x)>34||p.z< -7||p.z>126){actor.Teleport(AscentEntry+Vector3.forward*3,Quaternion.identity);vitals.ApplyInternalDamage(8,Time.time);ClearRegionalTransients();}
        }
        void ResetAscentActors(){for(int i=0;i<3;i++){if(ascentSpecters[i]!=null){ascentSpecters[i].gameObject.SetActive(false);Destroy(ascentSpecters[i].gameObject);}ascentSpecters[i]=null;}}
    }
    public sealed partial class NivoriaLandscape
    {
        public void PermafrostMountain(Vector3 offset)
        {
            EnsureEntranceMaterials();
            int firstPiece=transform.childCount;
            PermafrostAscentBridgeApproach(offset);
            var rockVertices=new System.Collections.Generic.List<Vector3>();var rockTriangles=new System.Collections.Generic.List<int>();const int nx=36,nz=66;
            for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++)
            {
                float px=-36+x*2,pz=-8+z*2,nearest=float.MaxValue,routeY=0;
                for(int k=0;k<NivoriaFrontier.AscentWaypointCount-1;k++){var a=NivoriaFrontier.AscentWaypoint(k)-NivoriaFrontier.AscentOrigin;var b=NivoriaFrontier.AscentWaypoint(k+1)-NivoriaFrontier.AscentOrigin;var av=new Vector2(a.x,a.z);var d=new Vector2(b.x-a.x,b.z-a.z);float u=Mathf.Clamp01(Vector2.Dot(new Vector2(px,pz)-av,d)/d.sqrMagnitude),distance=Vector2.Distance(new Vector2(px,pz),av+d*u);if(distance<nearest){nearest=distance;routeY=Mathf.Lerp(a.y,b.y,u);}}
                float h=routeY-.8f-nearest*.24f+.22f*Mathf.Sin(px*.48f+pz*.3f);/* BridgeRavine: scenery only; deck collision remains level. */ if(pz>1&&pz<10&&Mathf.Abs(px)<11)h-=9*Mathf.Sin((pz-1)*Mathf.PI/9)*Mathf.SmoothStep(1,0,Mathf.Abs(px)/11);rockVertices.Add(offset+new Vector3(px,h,pz));if(z<nz&&x<nx){int n=z*(nx+1)+x;rockTriangles.AddRange(new[]{n,n+nx+1,n+1,n+1,n+nx+1,n+nx+2});}
            }
            Geometry("PermafrostMountainRockMass",Vector3.zero,rockVertices.ToArray(),rockTriangles.ToArray(),Rock,false);
            for(int i=0;i<NivoriaFrontier.AscentWaypointCount-1;i++)
            {
                var a=offset+NivoriaFrontier.AscentWaypoint(i)-NivoriaFrontier.AscentOrigin;var b=offset+NivoriaFrontier.AscentWaypoint(i+1)-NivoriaFrontier.AscentOrigin;var dir=Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;var side=Vector3.Cross(Vector3.up,dir);
                const float landingReach=7.2f;float distance=Vector3.ProjectOnPlane(b-a,Vector3.up).magnitude,startFlat=i==0?0:landingReach,endFlat=landingReach;
                Vector3 FloorAt(float u){var p=Vector3.Lerp(a,b,u);p.y=Mathf.Lerp(a.y,b.y,Mathf.Clamp01((u*distance-startFlat)/(distance-startFlat-endFlat)));return p;}
                var ra=a+dir*startFlat;var rb=b-dir*endFlat;ra.y=a.y;rb.y=b.y;
                if(startFlat>0)EWalkSurface("AscentLevelLandingDeparture",a,ra,6,Wood);EWalkSurface(i==0?"AscentEntryBridge":"MountainSwitchbackRamp",ra,rb,6,Wood);EWalkSurface("AscentLevelLandingArrival",rb,b,6,Wood);
                int boards=Mathf.CeilToInt(Vector3.Distance(a,b)/.65f);for(int j=0;j<boards;j++){float u=(j+.5f)/boards;var p=FloorAt(u);var tangent=FloorAt(Mathf.Min(1,u+.005f))-p;var plank=Box("AscentWeatheredDeckPlank",p+Vector3.up*.025f,new Vector3(6,.05f,.58f),Wood,false);plank.transform.localRotation=Quaternion.LookRotation(tangent.sqrMagnitude>.00001f?tangent:dir);if(j%9==0)foreach(int sign in new[]{-1,1}){var drift=Bevel("MountainWindblownEdgeSnow",p+side*sign*2.65f+Vector3.up*.035f,new Vector3(.45f,.04f,1.2f),Snow,false);drift.transform.localRotation=plank.transform.localRotation;}}
                foreach(int s in new[]{-1,1})
                {
                    var q=(ra+rb)*.5f+side*s*3.25f+Vector3.up*.55f;var barrier=Box("AscentSafetyRailCollision",q,new Vector3(.18f,1.1f,Vector3.Distance(rb,ra)),Wood);barrier.transform.localRotation=Quaternion.LookRotation(rb-ra);barrier.GetComponent<MeshRenderer>().enabled=false;
                    int posts=Mathf.CeilToInt(Vector3.Distance(ra,rb)/3);for(int j=0;j<=posts;j++){var p=Vector3.Lerp(ra,rb,j/(float)posts)+side*s*3.2f;Box("MountainRopePost",p+Vector3.up*.6f,new Vector3(.16f,1.2f,.16f),Wood,false);if(j<posts)Strut("MountainSafetyRope",p+Vector3.up*1.1f,Vector3.Lerp(ra,rb,(j+1)/(float)posts)+side*s*3.2f+Vector3.up*1.1f,.055f,Metal);}
                }
            }
            for(int i=1;i<NivoriaFrontier.AscentWaypointCount;i++)
            {
                var p=offset+NivoriaFrontier.AscentWaypoint(i)-NivoriaFrontier.AscentOrigin;Box("AscentWideCombatLanding",p+Vector3.down*.2f,new Vector3(10,.4f,10),Rock);ECrag("SnowUnderMountainLanding",p+new Vector3(0,-.55f,0),new Vector3(12,1,12),Snow,i);
                ELamp(p+new Vector3(3.8f,0,-3.8f));if(i<6){Bevel("AscentWindbreakCover",p+new Vector3(-3.8f,0,2.7f),new Vector3(1.3f,1.25f,2),Masonry,true);ECrag("WindbreakSnow",p+new Vector3(-3.8f,1.3f,2.7f),new Vector3(1.5f,.3f,2.2f),Snow,i+17);}
            }
            for(int i=0;i<10;i++)foreach(int side in new[]{-1,1}){float z=12+i*11,h=z*.15f;ECrag("MountainIceCliff",offset+new Vector3(side*(29+i%3),h-1,z),new Vector3(13,10+i%4*2,18),i%3==0?Ice:Rock,i+side*12);ECrag("MountainCliffSnow",offset+new Vector3(side*(29+i%3),h+4,z),new Vector3(14,1.6f,19),Snow,i);}
            var summit=offset+NivoriaFrontier.AscentSummit-NivoriaFrontier.AscentOrigin;foreach(int side in new[]{-1,1}){ECrag("SummitGlacierRiftWall",summit+new Vector3(side*5,4,5),new Vector3(5,10,11),Ice,side+35);Strut("SummitAnchorChain",summit+new Vector3(side*3,1.3f,1),summit+new Vector3(side*5,3.5f,5),.13f,Metal);Bevel("SummitRockAnchor",summit+new Vector3(side*3,0,1),new Vector3(.9f,1.7f,.9f),Masonry,true);}
            ECrag("SummitRiftCanopy",summit+new Vector3(0,8,6),new Vector3(12,4,12),Ice,17);Box("SummitRiftDepth",summit+new Vector3(0,3,10),new Vector3(10,8,.4f),Dark,false);
            Bevel("AscentRestApron",offset+new Vector3(3.5f,-.4f,3),new Vector3(4,.4f,6),Masonry,true);
            foreach(float z in new[]{.7f,5.3f})Bevel("AscentRestFoundation",offset+new Vector3(4.8f,-8,z),new Vector3(1.1f,7.8f,1.1f),Rock,false);
            Box("AscentRestOuterRail",offset+new Vector3(5.35f,.55f,3),new Vector3(.15f,1.1f,5.6f),Wood,true);
            Brazier(offset+new Vector3(4,0,3));var fire=new GameObject("AscentRestFire3D");fire.transform.SetParent(transform,false);fire.transform.localPosition=offset+new Vector3(4,1.5f,3);fire.AddComponent<NivoriaSettlementFire>();
            for(int i=firstPiece;i<transform.childCount;i++)EApplyTexture(transform.GetChild(i));
            MountainBackdrop(offset);EHeroBridge(offset);DressPermafrostMountain(offset);
        }
    }
}
