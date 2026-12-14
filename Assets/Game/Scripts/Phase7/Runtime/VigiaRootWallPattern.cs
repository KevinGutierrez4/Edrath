using Edrath.Enemies;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // Environment pattern listens to the existing executed attack edge; it never offers damage.
    public sealed class VigiaRootWallPattern:MonoBehaviour
    {
        public const string AttackLabel="Muros de raíces";
        public int CompletedPatterns{get;private set;}
        public int SuppressedForOverlap{get;private set;}
        public int ActiveWalls{get{int count=0;foreach(var wall in walls)if(wall!=null)count++;return count;}}
        EnemyActor actor;
        readonly GameObject[] walls=new GameObject[2];
        readonly LineRenderer[] warnings=new LineRenderer[2];
        float expires;
        ulong warningAttack;
        const float Width=3,SideOffset=3.4f;

        public void Bind(EnemyActor owner)
        {
            if(actor!=null)throw new System.InvalidOperationException("Pattern binds once per enemy life.");
            actor=owner;actor.Attack.OpeningPattern=AttackLabel;actor.Attack.Executed+=Executed;actor.Vitals.Died+=Clear;
        }
        Vector3 Anchor=>new Vector3(actor.Attack.LockedPoint.x,transform.position.y,actor.Attack.LockedPoint.z);
        Vector3 Direction=>actor.Attack.LockedDirection.sqrMagnitude>.01f?actor.Attack.LockedDirection:transform.forward;
        Vector3 Side=>Vector3.Cross(Vector3.up,Direction).normalized;

        void Update()
        {
            if(actor==null||!actor.Vitals.Alive){Clear();return;}
            if(Time.timeScale<=0)return;
            if(Time.time>=expires)ClearWalls();
            bool winding=actor.Attack.Stage==EnemyAttackStage.Windup&&actor.Attack.Current?.Label==AttackLabel;
            if(!winding){HideWarnings();return;}
            if(warningAttack!=actor.Attack.AttackId)warningAttack=actor.Attack.AttackId;
            for(int i=0;i<2;i++)
            {
                if(warnings[i]==null)
                {
                    var go=new GameObject("RootWallWarning"+i);SceneManager.MoveGameObjectToScene(go,gameObject.scene);
                    warnings[i]=go.AddComponent<LineRenderer>();warnings[i].sharedMaterial=actor.Arena.TelegraphMaterial;
                    warnings[i].useWorldSpace=true;warnings[i].loop=true;warnings[i].positionCount=4;warnings[i].widthMultiplier=.07f;
                    warnings[i].startColor=warnings[i].endColor=new Color32(180,176,97,230);
                }
                var centre=Anchor+Side*(i==0?-SideOffset:SideOffset)+Vector3.up*.04f;
                var along=Direction*(Width*.5f);var across=Side*.45f;
                warnings[i].SetPositions(new[]{centre-along-across,centre+along-across,centre+along+across,centre-along+across});warnings[i].enabled=true;
            }
        }
        void Executed(EnemyAttackController attack)
        {
            if(actor==null||!actor.Vitals.Alive||attack.Current?.Label!=AttackLabel||attack.Stage!=EnemyAttackStage.Active)return;
            ClearWalls();HideWarnings();
            for(int i=0;i<2;i++)
            {
                var centre=Anchor+Side*(i==0?-SideOffset:SideOffset);
                var delta=actor.Arena.Player.transform.position-centre;
                float radius=actor.Arena.Player.Settings.Radius+.2f;
                if(Mathf.Abs(Vector3.Dot(delta,Direction))<Width*.5f+radius&&Mathf.Abs(Vector3.Dot(delta,Side))<.45f+radius)
                {SuppressedForOverlap++;continue;}
                var root=CanonicalSanctuaryGeometry.RootBarrier("VigiaTemporaryRootWall",centre,Width,null);
                SceneManager.MoveGameObjectToScene(root,gameObject.scene);root.transform.rotation=Quaternion.LookRotation(Side,Vector3.up);
                var obstacle=root.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;
                obstacle.center=Vector3.up*1.1f;obstacle.size=new Vector3(Width,2.2f,.8f);obstacle.carving=true;walls[i]=root;
            }
            expires=Time.time+5.5f;CompletedPatterns++;
        }
        void HideWarnings(){foreach(var warning in warnings)if(warning!=null)warning.enabled=false;}
        void ClearWalls(){for(int i=0;i<2;i++)if(walls[i]!=null){Destroy(walls[i]);walls[i]=null;}}
        void Clear(){ClearWalls();HideWarnings();}
        void OnDestroy()
        {
            if(actor!=null){actor.Attack.Executed-=Executed;if(actor.Vitals!=null)actor.Vitals.Died-=Clear;}
            Clear();foreach(var warning in warnings)if(warning!=null)Destroy(warning.gameObject);
        }
        void OnDisable(){Clear();}
    }
}
