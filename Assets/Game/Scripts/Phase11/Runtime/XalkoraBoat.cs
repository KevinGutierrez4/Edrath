using System;
using System.Collections.Generic;
using Edrath.Player;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed class XalkoraBoat:MonoBehaviour
    {
        public bool Sailing{get;private set;}public int DockIndex{get;private set;}public int Destination{get;private set;}
        public float DistanceSailed{get;private set;}public Vector3 Position=>transform.position;
        ProtagonistController player;XalkoraFrontier frontier;Vector3[] route;int waypoint;bool controllerEnabled,capsuleEnabled,oldInputSuspended;float speed;GameObject hull;Material wood,trim;Mesh mesh;Behaviour actions,combat;bool actionsEnabled,combatEnabled;
        public void Initialize(XalkoraFrontier owner,int dock)
        {
            frontier=owner;player=owner.GetComponent<ProtagonistController>();DockIndex=dock;wood=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="BoatWeatheredPlanks",color=new Color(.25f,.13f,.065f)};wood.SetFloat("_Cull",0);wood.SetTexture("_BaseMap",Resources.Load<Texture2D>("Phase11/BarkDetail"));trim=new Material(wood){name="BoatTrim",color=new Color(.11f,.07f,.035f)};
            hull=new GameObject("ClinkerBuiltWoodenBoat");hull.transform.SetParent(transform,false);var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();const int rings=18,sides=12;
            for(int z=0;z<=rings;z++)for(int a=0;a<=sides;a++){float p=z/(float)rings,angle=a*Mathf.PI/sides;float width=Mathf.Pow(Mathf.Max(.025f,Mathf.Sin(p*Mathf.PI)),.55f)*1.5f;v.Add(new Vector3(Mathf.Cos(angle)*width,-Mathf.Sin(angle)*.85f,z/(float)rings*6-3));uv.Add(new Vector2(a/(float)sides,p*3));if(z<rings&&a<sides){int n=z*(sides+1)+a,m=n+sides+1;t.AddRange(new[]{n,m,n+1,n+1,m,m+1});}}
            mesh=new Mesh{name="ClinkerBoatHull"};mesh.vertices=v.ToArray();mesh.triangles=t.ToArray();mesh.uv=uv.ToArray();mesh.RecalculateNormals();hull.AddComponent<MeshFilter>().sharedMesh=mesh;hull.AddComponent<MeshRenderer>().sharedMaterial=wood;
            for(int bench=0;bench<3;bench++)Piece("CrossBench",new Vector3(0,.02f,(bench-1)*1.4f),new Vector3(2.4f,.16f,.42f),wood);for(int side=-1;side<=1;side+=2){Piece("Gunwale",new Vector3(side*1.35f,.1f,0),new Vector3(.14f,.15f,4.8f),trim);var oar=Piece("WoodenOar",new Vector3(side*1.95f,.13f,.1f),new Vector3(2.6f,.09f,.12f),wood);oar.transform.localRotation=Quaternion.Euler(0,side*16,side*8);Piece("OarBlade",new Vector3(side*3.1f,.05f,-.15f),new Vector3(.65f,.1f,.35f),wood);}
            PlaceAtDock(dock);
        }
        GameObject Piece(string label,Vector3 at,Vector3 size,Material material){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=label;go.transform.SetParent(hull.transform,false);go.transform.localPosition=at;go.transform.localScale=size;go.GetComponent<Collider>().enabled=false;go.GetComponent<Renderer>().sharedMaterial=material;return go;}
        public void PlaceAtDock(int dock){if(Sailing)ReleasePlayer();DockIndex=dock;transform.position=XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Launch(dock);transform.rotation=Quaternion.identity;}
        public bool TravelTo(int destination)
        {
            if(Sailing||destination<0||destination>4||destination==DockIndex||!frontier.Inside||frontier.CaptureState().dungeon>=0||Time.timeScale<=0||player.InputSuspended||frontier.World.Host.Panel.IsOpen)return false;
            if(Vector3.ProjectOnPlane(player.transform.position-(XalkoraRoutes.Origin+XalkoraArchipelagoLayout.Dock(DockIndex)),Vector3.up).magnitude>4)return false;
            route=XalkoraArchipelagoLayout.SeaRoute(DockIndex,destination);Destination=destination;waypoint=0;speed=0;controllerEnabled=player.enabled;capsuleEnabled=player.Motor.Capsule.enabled;oldInputSuspended=player.InputSuspended;player.InputSuspended=true;(player.InputSource as Edrath.InputSystem.GameplayInputReader)?.DiscardPendingGameplay();player.ResetIntent();player.enabled=false;player.Motor.Capsule.enabled=false;
            actions=player.GetComponent<Edrath.Character.CharacterActions>();combat=player.GetComponent<Edrath.Weapons.WeaponCombat>();actionsEnabled=actions!=null&&actions.enabled;combatEnabled=combat!=null&&combat.enabled;if(actions!=null)actions.enabled=false;if(combat!=null)combat.enabled=false;Sailing=true;return true;
        }
        void Update(){if(!Sailing)return;if(!frontier.Inside||!player.GetComponent<Edrath.Character.CharacterVitals>().Alive){Recover();return;}if(Time.timeScale<=0||frontier.World.Host.Panel.IsOpen)return;Advance(Time.deltaTime);}
        public void Advance(float dt)
        {
            if(!Sailing||dt<=0||Time.timeScale<=0)return;speed=Mathf.MoveTowards(speed,11,dt*3);float remaining=speed*dt;while(remaining>0&&Sailing){var target=XalkoraRoutes.Origin+route[waypoint];float distance=Vector3.Distance(transform.position,target);if(distance<=remaining+.001f){DistanceSailed+=distance;remaining-=distance;transform.position=target;waypoint++;if(waypoint==route.Length){DockIndex=Destination;ReleasePlayer();frontier.BoatArrived(DockIndex);break;}}else{var direction=(target-transform.position).normalized;transform.position+=direction*remaining;DistanceSailed+=remaining;remaining=0;transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),100*dt);}}
            if(Sailing){player.Teleport(transform.position+Vector3.up*.12f,transform.rotation);player.GetComponent<Edrath.ArtTests.PixelMotionAvatar>()?.Present(0);hull.transform.localRotation=Quaternion.Euler(Mathf.Sin(Time.time*1.5f)*1.2f,0,Mathf.Sin(Time.time*1.3f)*1.7f);}
        }
        void ReleasePlayer(){if(!Sailing)return;Sailing=false;if(player==null)return;player.InputSuspended=oldInputSuspended;player.enabled=controllerEnabled;player.Motor.Capsule.enabled=capsuleEnabled;if(actions!=null)actions.enabled=actionsEnabled;if(combat!=null)combat.enabled=combatEnabled;player.ResetIntent();if(hull!=null)hull.transform.localRotation=Quaternion.identity;}
        public void Recover(){if(Sailing)ReleasePlayer();if(frontier!=null&&frontier.Inside)frontier.BoatArrived(DockIndex);PlaceAtDock(DockIndex);}
        void OnDisable(){ReleasePlayer();}void OnDestroy(){ReleasePlayer();if(mesh!=null)Destroy(mesh);if(wood!=null)Destroy(wood);if(trim!=null)Destroy(trim);}
    }
}
