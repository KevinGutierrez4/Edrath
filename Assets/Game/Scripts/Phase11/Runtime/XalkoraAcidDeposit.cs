using System.Collections.Generic;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using UnityEngine;
namespace Edrath.Xalkora
{
    public sealed class XalkoraAcidDeposit:MonoBehaviour,IDamageReceiver
    {
        XalkoraDungeonDirector director;XalkoraFrontier frontier;int index;float health=45,warning,reform;bool ruptured;readonly HashSet<ulong> hits=new HashSet<ulong>();ParticleSystem burst;
        public bool Broken=>ruptured;public int Ruptures{get;private set;}
        public int Team=>2;public bool Alive=>!ruptured&&frontier!=null&&frontier.Inside&&frontier.LiveState.dungeon==1&&(frontier.LiveState.acidMask&(1<<index))==0;
        public void Initialize(XalkoraDungeonDirector owner,int node){director=owner;frontier=FindAnyObjectByType<XalkoraFrontier>();index=node;burst=GetComponentInChildren<ParticleSystem>();}
        public bool Receive(DamageHit hit)
        {
            if(!Alive||!frontier.CombatActive||hit.SourceTeam!=1||!XalkoraProgression.EncounterCleared(frontier.LiveState,1,index)||!hits.Add(hit.AttackId))return false;
            health-=hit.Amount;if(health>0)return true;ruptured=true;Ruptures++;burst?.Emit(120);if(director.RuptureDeposit(index)){warning=0;return true;}warning=.9f;reform=8;return true;
        }
        void Update()
        {
            if(frontier==null||!frontier.CombatActive||frontier.LiveState.dungeon!=1||!ruptured)return;
            if(warning>0){warning-=Time.deltaTime;if(warning<=0&&Vector3.ProjectOnPlane(frontier.transform.position-transform.position,Vector3.up).sqrMagnitude<8)frontier.GetComponent<CombatStatusReceiver>()?.ApplyPoison(gameObject,3,3,2);}
            if((frontier.LiveState.acidMask&(1<<index))!=0){GetComponent<Collider>().enabled=false;var obstacle=GetComponent<UnityEngine.AI.NavMeshObstacle>();if(obstacle!=null)obstacle.enabled=false;return;}
            reform-=Time.deltaTime;if(reform<=0){ruptured=false;health=45;hits.Clear();}
        }
    }
}
