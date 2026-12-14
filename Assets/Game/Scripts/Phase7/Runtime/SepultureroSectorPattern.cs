using Edrath.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Edrath.Veldrath
{
    // The infection attack has no extra melee damage; these status volumes own its exposure.
    public sealed class SepultureroSectorPattern:MonoBehaviour
    {
        public const string AttackLabel="Infección de sectores";
        EnemyActor actor;CanonicalVeldrathDirector director;PollenHazardProfile profile;
        readonly PollenExposureVolume[] sectors=new PollenExposureVolume[2];
        readonly LineRenderer[] warnings=new LineRenderer[2];
        float expires;ulong warned;int safePair;
        public int CompletedPatterns{get;private set;}
        public int ActiveSectors{get{int count=0;foreach(var zone in sectors)if(zone!=null)count++;return count;}}
        public void Bind(EnemyActor owner,CanonicalVeldrathDirector world,PollenHazardProfile rules)
        {
            if(actor!=null)throw new System.InvalidOperationException("Sector pattern binds once.");
            actor=owner;actor.Attack.OpeningPattern=AttackLabel;director=world;profile=rules;rules.Validate();actor.Attack.Executed+=Executed;actor.Vitals.Died+=Clear;
        }
        Bounds Area(int index)
        {
            int side=(index+safePair*2)%4;var offset=new Vector3(side%2==0?-5:5,0,side<2?-5:5);
            return new Bounds(BlackPollenLayout.ArenaCenter+offset+Vector3.up*1.5f,new Vector3(9,4,9));
        }
        void Update()
        {
            if(actor==null||!actor.Vitals.Alive){Clear();return;}
            if(Time.timeScale<=0)return;if(Time.time>=expires)ClearSectors();
            bool windup=actor.Attack.Stage==EnemyAttackStage.Windup&&actor.Attack.Current?.Label==AttackLabel;
            if(!windup){HideWarnings();return;}
            if(warned!=actor.Attack.AttackId){warned=actor.Attack.AttackId;safePair=CompletedPatterns%2;}
            for(int i=0;i<2;i++)
            {
                if(warnings[i]==null)
                {
                    var go=new GameObject("PollenSectorWarning"+i);SceneManager.MoveGameObjectToScene(go,gameObject.scene);
                    warnings[i]=go.AddComponent<LineRenderer>();warnings[i].sharedMaterial=actor.Arena.TelegraphMaterial;warnings[i].loop=true;warnings[i].positionCount=4;warnings[i].widthMultiplier=.08f;
                    warnings[i].startColor=warnings[i].endColor=new Color32(183,144,87,230);
                }
                var area=Area(i);var a=area.min;var b=area.max;
                warnings[i].SetPositions(new[]{new Vector3(a.x,.05f,a.z),new Vector3(b.x,.05f,a.z),new Vector3(b.x,.05f,b.z),new Vector3(a.x,.05f,b.z)});warnings[i].enabled=true;
            }
        }
        void Executed(EnemyAttackController attack)
        {
            if(actor==null||!actor.Vitals.Alive||attack.Current?.Label!=AttackLabel||attack.Stage!=EnemyAttackStage.Active)return;
            ClearSectors();HideWarnings();
            for(int i=0;i<2;i++)
            {
                var go=new GameObject("InfectedArenaSector"+i);SceneManager.MoveGameObjectToScene(go,gameObject.scene);
                sectors[i]=go.AddComponent<PollenExposureVolume>();sectors[i].Bind(director,profile,Area(i),-1);
            }
            expires=Time.time+profile.SectorActiveSeconds;CompletedPatterns++;
        }
        void HideWarnings(){foreach(var warning in warnings)if(warning!=null)warning.enabled=false;}
        void ClearSectors(){for(int i=0;i<2;i++)if(sectors[i]!=null){sectors[i].HazardEnabled=false;sectors[i].enabled=false;Destroy(sectors[i].gameObject);sectors[i]=null;}}
        void Clear(){HideWarnings();ClearSectors();}
        void OnDisable()=>Clear();
        void OnDestroy(){if(actor!=null){actor.Attack.Executed-=Executed;actor.Vitals.Died-=Clear;}Clear();foreach(var warning in warnings)if(warning!=null)Destroy(warning.gameObject);}
    }
}
