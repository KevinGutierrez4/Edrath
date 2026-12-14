using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.Phase6;
using UnityEngine;
using UnityEngine.AI;
namespace Edrath.Xalkora
{
    public sealed partial class XalkoraFrontier
    {
        readonly List<EnemyDefinition> profiles=new List<EnemyDefinition>();readonly List<EnemyActor> roster=new List<EnemyActor>();readonly Dictionary<EnemyActor,int> encounterIds=new Dictionary<EnemyActor,int>();
        readonly int[] acidOutlets=new int[3];readonly EnemyActor[] bosses=new EnemyActor[4];readonly GameObject[] proofMarkers=new GameObject[12];
        int activeContent=int.MinValue;float nextAttack,nextSpore;
        public EnemyActor GuardianActor(int id)=>bosses[id];
        public static Vector3 VillageGuide=>XalkoraRoutes.Refuge+Vector3.right*6;
        public static Vector3 DepositValve(int index)=>XalkoraRoutes.Mechanism(1,index)+Vector3.right*3;
        public static Vector3 DreamChoice(int index,int choice)=>XalkoraRoutes.Mechanism(2,index)+new Vector3((choice-1)*2,0,3);
        string ContentPrompt
        {
            get
            {
                if(!Inside)return null;
                if(state.dungeon<0){if(Near(VillageGuide))return state.villageQuestCompleted?"Hablar con el habitante":state.villageQuestAccepted?"La aldea sin sombras · mostrar las huellas":"Hablar · La aldea sin sombras";return null;}
                int d=state.dungeon;
                for(int i=0;i<3;i++)
                {
                    if(d==1&&Near(DepositValve(i)))return "Orientar conducto de ácido · salida "+(acidOutlets[i]+1);
                    if(d==2){for(int choice=0;choice<3;choice++)if(Near(DreamChoice(i,choice)))return "Comparar símbolo "+(choice+1)+" con la huella física";}
                    else if(Near(XalkoraRoutes.Mechanism(d,i)))return d==0?"Ofrecer cebo a la planta (consume una planta)":d==1?"Liberar depósito hacia el conducto elegido":"Vincular sello de crecimiento";
                }
                if(Near(XalkoraRoutes.Guardian(d))&&(state.bossMask&(1<<d))!=0)return d==3?"Recoger Núcleo de Germinación":"Recoger recompensa del guardián";
                return null;
            }
        }
        void AddAcceptanceContent()
        {
            foreach(var entry in new[]{(id:"plant",label:"Frutos de cebo",kind:ResourceSourceKind.Plant,offset:new Vector3(-4,0,0)),(id:"merchant",label:"Comerciante",kind:ResourceSourceKind.Merchant,offset:new Vector3(0,0,5)),(id:"bench",label:"Preparar antídotos",kind:ResourceSourceKind.Workbench,offset:new Vector3(-4,0,5))})
                World.Host.AddWorldSource("campaign:f11:"+entry.id,entry.label,entry.kind,XalkoraRoutes.Refuge+entry.offset);
        }
        bool TryContentInteract()
        {
            var bag=World.Host.Actor.Session;
            if(state.dungeon<0)
            {
                if(!Near(VillageGuide))return false;
                if(!state.villageQuestAccepted){state.villageQuestAccepted=true;World.SetNotice("La aldea sin sombras: compara las tres huellas físicas de los Jardines con sus visiones. No toda imagen es un recuerdo verdadero.");}
                else if(!state.villageQuestCompleted&&state.dreamMask==7)
                {
                    if(bag.HasClaimed("campaign:f11:quest:village")||bag.Claim("campaign:f11:quest:village",1200,new[]{new ItemStack("potion.antidote",3),new ItemStack("material.region.3",3)})){state.villageQuestCompleted=true;World.SetNotice("Las tres huellas quedaron contrastadas. Has recibido antídotos y materiales.");}else World.SetNotice("Libera espacio para la recompensa.");
                }
                else World.SetNotice(state.villageQuestCompleted?"Las huellas contrastadas quedan en tu registro.":"Todavía falta comparar las tres huellas en los Jardines del Sueño Podrido.");return true;
            }
            int d=state.dungeon;
            for(int i=0;i<3;i++)
            {
                if(d==1&&Near(DepositValve(i))){acidOutlets[i]=(acidOutlets[i]+1)%3;World.SetNotice("Conducto orientado a salida "+(acidOutlets[i]+1)+". Compara el canal con la cuba de resina.");RefreshProofs();return true;}
                if(d==2)for(int c=0;c<3;c++)if(Near(DreamChoice(i,c))){bool matched=XalkoraRules.CompareDream(state,i,c,(i+2)%3);World.SetNotice(matched?"La visión coincide con la marca física.":"La visión no coincide. La huella física permanece estable.");RefreshProofs();return true;}
                if(!Near(XalkoraRoutes.Mechanism(d,i)))continue;
                bool accepted=false;
                if(d==0)
                {
                    bool open=Mathf.Repeat(Time.time+i*1.1f,5)<3;bool unused=(state.baitMask&(1<<i))==0;
                    if(open&&unused&&bag.Count("material.plant")>0&&bag.Consume("material.plant"))accepted=XalkoraRules.OfferBait(state,i,true,true);
                    World.SetNotice(accepted?"La planta sigue el cebo y libera el paso.":!unused?"Este paso ya fue liberado.":!open?"Las mandíbulas están cerradas. Espera su apertura.":"Recoge frutos de cebo en el exterior.");
                }
                if(d==1){accepted=XalkoraRules.RedirectAcid(state,i,acidOutlets[i]);World.SetNotice(accepted?"El ácido fluye hacia la cuba y libera el canal.":"El conducto no alcanza la cuba. Reorienta la válvula.");}
                if(d==3){bool clear=Vector3.Distance(transform.position,XalkoraRoutes.Mechanism(d,i)+Vector3.forward*4)>2;accepted=XalkoraRules.BindTemple(state,i,clear);World.SetNotice(accepted?"La ramificación se repliega sin cerrar el paso sobre ti.":"Apartate del umbral antes de vincular el crecimiento.");}
                RefreshProofs();return true;
            }
            if(Near(XalkoraRoutes.Guardian(d))&&(state.bossMask&(1<<d))!=0)
            {
                if(d==3){if(!XalkoraRules.CanClaimCore(state)){World.SetNotice("El Núcleo de Germinación ya fue reclamado.");return true;}if(bag.HasClaimed("campaign:f11:germination-core")||bag.Claim("campaign:f11:germination-core",3600,new[]{new ItemStack("quest.nucleus_germination",1),new ItemStack("material.region.3",6)})){state.coreClaimed=true;World.SetNotice("Núcleo de Germinación recuperado. La partida conserva tu progreso de los tres continentes.");}else World.SetNotice("Libera un espacio para el Núcleo.");}
                else World.SetNotice(bag.Claim("campaign:f11:guardian:"+d,1800+d*600,new[]{new ItemStack("material.region.3",4),new ItemStack("material.coins",90)})?"Hallazgo del guardián recuperado.":"Hallazgo recogido o inventario sin espacio.");return true;
            }
            return false;
        }
        void RefreshProofs(){for(int d=0;d<4;d++){if(bosses[d]!=null&&bosses[d].Vitals.Alive)bosses[d].gameObject.SetActive(Inside&&state.dungeon==d&&(state.solvedMask&(1<<d))!=0);}}
        void TickContent()
        {
            if(!Inside)return;
            if(activeContent!=state.dungeon){activeContent=state.dungeon;foreach(var enemy in roster)if(enemy!=null&&enemy.Vitals.Alive)enemy.gameObject.SetActive(false);SpawnContentSector(activeContent);RefreshProofs();}
            if(Time.timeScale<=0||!vitals.Alive||World.Host.Panel.IsOpen)return;
            foreach(var enemy in roster)
            {
                if(enemy==null||!enemy.gameObject.activeSelf||enemy.Vitals.Alive)continue;
                int id=encounterIds[enemy];if(id>=100){int dungeon=id-100;if(XalkoraRules.DefeatGuardian(state,dungeon))World.SetNotice(XalkoraRules.Guardians[dungeon]+" derrotado. Recoge su hallazgo.");}
                else World.Host.Actor.Session.Claim("campaign:f11:encounter:"+id,400,new[]{new ItemStack("material.region.3",1),new ItemStack("material.coins",12)});
            }
            bool exposed=false;for(int i=0;i<3;i++)if(state.dungeon>=0&&(XalkoraRules.MechanismMask(state,state.dungeon)&(1<<i))==0&&Vector3.Distance(transform.position,XalkoraRoutes.Mechanism(state.dungeon,i)+Vector3.forward*5)<3)exposed=true;
            state.spores=XalkoraRules.Exposure(state.spores,Time.deltaTime,exposed,true,false);
            if(exposed&&Time.time>=nextSpore){nextSpore=Time.time+1;GetComponent<CombatStatusReceiver>().ApplyPoison(region,2,1.5f,3);}
        }
        void SpawnContentSector(int sector)
        {
            for(int i=0;i<6;i++)
            {
                int id=sector<0?i:6+sector*4+i;if(sector>=0&&i>=4)break;if(World.Host.Actor.Session.HasClaimed("campaign:f11:encounter:"+id))continue;
                EnemyActor found=roster.Find(e=>e!=null&&encounterIds[e]==id);if(found!=null){if(found.Vitals.Alive)found.gameObject.SetActive(true);continue;}
                var position=sector<0?XalkoraRoutes.Origin+new Vector3(i%2==0?-19:19,.06f,32+i*28):XalkoraRoutes.RoomOrigin(sector)+XalkoraRoutes.Paths[sector][Mathf.Min(i+1,4)]+Vector3.right*(i%2==0?-2:2)+Vector3.up*.06f;
                Register(XalkoraCast.Create(i%6,false),position,id);
            }
            if(sector>=0&&bosses[sector]==null&&(state.bossMask&(1<<sector))==0){bosses[sector]=Register(XalkoraCast.Create(sector,true),XalkoraRoutes.Guardian(sector),100+sector);bosses[sector].gameObject.SetActive(false);}
        }
        EnemyActor Register(EnemyDefinition profile,Vector3 position,int id)
        {
            profiles.Add(profile);var enemy=XalkoraCast.Spawn(profile,region.transform,position,World.Host.Arena,(ulong)(210000+id));roster.Add(enemy);encounterIds.Add(enemy,id);enemy.Attack.Permission=attack=>Time.time>=nextAttack;enemy.Attack.Executed+=attack=>nextAttack=Time.time+.45f;return enemy;
        }
        void DisposeContent(){foreach(var p in profiles)if(p!=null){if(p.Vitals!=null)Destroy(p.Vitals);Destroy(p);}profiles.Clear();}
    }
}
