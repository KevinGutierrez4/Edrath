using System;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using UnityEngine;
namespace Edrath.Xalkora
{
    [DefaultExecutionOrder(880)]public sealed class XalkoraDungeonDirector:MonoBehaviour
    {
        public enum Interaction{Rest,Guide,Bait,Valve,PhysicalClue,DreamClue,Choice,Mechanism,GuardianLoot,Secret}
        public sealed class Node{public Interaction Kind;public int Dungeon,Index,Value;public Vector3 Point;public GameObject Visual;}
        sealed class Encounter{public int Group;public readonly List<EnemyActor> Actors=new List<EnemyActor>();public bool Committed,AwaitingSpace;}
        XalkoraFrontier owner;XalkoraState loaded;int sector=int.MinValue;readonly List<Node> nodes=new List<Node>();readonly List<EnemyActor> enemies=new List<EnemyActor>();readonly List<Encounter> groups=new List<Encounter>();EnemyActor guardian;bool bossCommitted;XalkoraMechanismArt art;ulong sequence=211000;Light actorFill;XalkoraSporeTrap[] sporeTraps;
        public IReadOnlyList<EnemyActor> Enemies=>enemies;public IReadOnlyList<Node> Nodes=>nodes;public EnemyActor Guardian=>guardian;
        public IReadOnlyList<EnemyActor> EncounterActors(int group){foreach(var g in groups)if(g.Group==group)return g.Actors;return Array.Empty<EnemyActor>();}
        XalkoraState State=>owner.LiveState;InventorySession Bag=>owner.World.Host.Actor.Session;
        static readonly int[,] Families={{0,3,3,4,0,4},{1,0,1,5,1,2},{2,3,5,2,3,5},{4,5,0,2,4,5}};
        public static Vector3 GuidePoint{get{var p=XalkoraArchipelagoLayout.Centers[0]+new Vector3(-9,0,-3);p.y=XalkoraArchipelagoLayout.Height(0,p)+.06f;return XalkoraRoutes.Origin+p;}}
        public static Vector3 RestPoint(int dungeon)=>XalkoraRoutes.RoomEntry(dungeon)+new Vector3(-4,0,4);
        public static Vector3 ValvePoint(int index)=>XalkoraRoutes.Mechanism(1,index)+Vector3.forward*4;
        public static Vector3 PhysicalPoint(int index)=>XalkoraRoutes.Mechanism(2,index)+Vector3.left*5;
        public static Vector3 DreamPoint(int index)=>XalkoraRoutes.Mechanism(2,index)+Vector3.right*5;
        public static Vector3 ChoicePoint(int index,int choice)=>XalkoraRoutes.Mechanism(2,index)+new Vector3((choice-1)*5.2f,0,6);
        public static Vector3 LootPoint(int dungeon)=>XalkoraRoutes.Guardian(dungeon)+Vector3.forward*5;
        public static Vector3 SecretPoint(int dungeon)=>XalkoraRoutes.RoomOrigin(dungeon)+XalkoraRoutes.Paths[dungeon][4]+Vector3.right*(dungeon==0?2:3)+Vector3.up*.06f;
        public void Initialize(XalkoraFrontier frontier){owner=frontier;art=gameObject.AddComponent<XalkoraMechanismArt>();art.Initialize(this);gameObject.AddComponent<XalkoraCombatHud>().Initialize(frontier);gameObject.AddComponent<XalkoraSightLineReadability>().Initialize(frontier);loaded=State;var lamp=new GameObject("SoftReflectedJungleLight");lamp.transform.SetParent(transform,false);actorFill=lamp.AddComponent<Light>();actorFill.type=LightType.Point;actorFill.color=new Color(.7f,.82f,.66f);actorFill.intensity=3;actorFill.range=11;actorFill.shadows=LightShadows.None;sporeTraps=GetComponentsInChildren<XalkoraSporeTrap>(true);}
        Node Selected()
        {
            if(owner==null||!owner.Inside)return null;Node best=null;float distance=5.3f;
            foreach(var n in nodes){if(n.Dungeon!=State.dungeon||Mathf.Abs(owner.transform.position.y-n.Point.y)>3)continue;if(n.Kind==Interaction.GuardianLoot&&(State.bossMask&(1<<n.Dungeon))==0)continue;float d=Vector3.ProjectOnPlane(owner.transform.position-n.Point,Vector3.up).sqrMagnitude;if(d<distance){distance=d;best=n;}}return best;
        }
        public string Prompt
        {
            get{var n=Selected();if(n==null)return null;switch(n.Kind){
                case Interaction.Rest:return "Descansar y guardar · refugio de la mazmorra";
                case Interaction.Guide:return State.villageQuestCompleted?"Hablar con el habitante":State.villageQuestAccepted?"La aldea sin sombras · entregar investigación":"Hablar · La aldea sin sombras";
                case Interaction.Bait:return "Recoger frutos de cebo";
                case Interaction.Valve:return "Girar conducto · salida "+(XalkoraProgression.Outlet(State,n.Index)+1);
                case Interaction.PhysicalClue:return "Examinar huella física · símbolo "+(((n.Index+2)%3)+1);
                case Interaction.DreamClue:return "Examinar visión · contrastar con la huella";
                case Interaction.Choice:return "Contrastar símbolo "+(n.Value+1);
                case Interaction.GuardianLoot:return n.Dungeon==3?(State.coreClaimed?"Núcleo recuperado":"Recoger Núcleo de Germinación"):"Recoger hallazgo del guardián";
                case Interaction.Secret:return "Examinar relicario entre las raíces";
                default:if((XalkoraRules.MechanismMask(State,n.Dungeon)&(1<<n.Index))!=0)return "Paso liberado";if(!XalkoraProgression.EncounterCleared(State,n.Dungeon,n.Index))return "Elimina a los defensores de este mecanismo";return n.Dungeon==0?(XalkoraMechanismArt.JawsOpen(n.Index)?"Mandíbulas abiertas · ofrecer cebo":"Mandíbulas cerradas · espera la apertura"):n.Dungeon==1?"Liberar ácido hacia el conducto":"Vincular sello de crecimiento";
            }}
        }
        public bool TryInteract()
        {
            var n=Selected();if(n==null)return false;
            switch(n.Kind){
                case Interaction.Rest:Rest();break;
                case Interaction.Guide:VillageQuest();break;
                case Interaction.Bait:Notice(Bag.Claim("campaign:f11:bait:"+n.Dungeon,0,new[]{new ItemStack("material.plant",6)})?"Seis frutos de cebo recogidos. También puedes preparar cebo con plantas del exterior.":Bag.HasClaimed("campaign:f11:bait:"+n.Dungeon)?"Ya recogiste estos frutos. Las plantas del archipiélago permiten reponer cebo.":"Necesitas espacio en el inventario.");break;
                case Interaction.Valve:if((State.acidMask&(1<<n.Index))!=0)Notice("El conducto está estabilizado.");else Notice("Salida "+(XalkoraProgression.RotateOutlet(State,n.Index)+1)+". Sigue el canal de resina hasta su cuba marcada.");break;
                case Interaction.PhysicalClue:State.physicalClues|=1<<n.Index;Notice("Huella física: "+Symbol((n.Index+2)%3)+". Sus marcas permanecen aunque cambie la visión.");break;
                case Interaction.DreamClue:State.dreamClues|=1<<n.Index;Notice("La visión muestra "+Symbol(n.Index)+". Busca la huella física antes de escoger.");break;
                case Interaction.Choice:Compare(n);break;
                case Interaction.Mechanism:Mechanism(n);break;
                case Interaction.GuardianLoot:Loot(n.Dungeon);break;
                case Interaction.Secret:if((State.secretMask&(1<<n.Dungeon))!=0)Notice("El relicario ya fue examinado.");else if(Bag.Claim(XalkoraProgression.RewardId("secret",n.Dungeon),200,new[]{new ItemStack("potion.antidote",1),new ItemStack("material.region.3",2)})){State.secretMask|=1<<n.Dungeon;Notice("Hallazgo: antídoto y materiales de Xal’Kora.");Checkpoint();}else Notice("Libera espacio para el hallazgo.");break;
            }return true;
        }
        static string Symbol(int id)=>new[]{"una espiral","dos hojas","tres raíces"}[id];
        void Notice(string text)=>owner.World.SetNotice(text);
        void Compare(Node n)
        {
            if(!XalkoraProgression.CluesRead(State,n.Index)){Notice("Examina la huella y la visión de este claro antes de compararlas.");return;}
            if(!XalkoraProgression.EncounterCleared(State,2,n.Index)){Notice("Despeja el claro para contrastar la pista sin interrupciones.");return;}
            if((State.dreamMask&(1<<n.Index))!=0){Notice("Esta huella ya quedó contrastada.");return;}
            if(XalkoraRules.CompareDream(State,n.Index,n.Value,(n.Index+2)%3)){MechanismReward(2,n.Index);Notice("La imagen coincide con la huella física. El claro deja de ocultar su paso.");Checkpoint();}else Notice("La imagen contradice la huella física. Puedes volver a examinar ambas pistas.");
        }
        void Mechanism(Node n)
        {
            int d=n.Dungeon,i=n.Index,bit=1<<i;if((XalkoraRules.MechanismMask(State,d)&bit)!=0){Notice("Este mecanismo ya está resuelto.");return;}
            if(!XalkoraProgression.EncounterCleared(State,d,i)){Notice("Aún quedan defensores junto a este mecanismo.");return;}
            bool accepted=false;
            if(d==0){if(!XalkoraMechanismArt.JawsOpen(i)){Notice("Las mandíbulas están cerradas. Observa su apertura.");return;}if(Bag.Count("material.plant")==0){Notice("Necesitas un fruto de cebo: recógelo al principio del Sendero o busca plantas en el archipiélago.");return;}if(Bag.Consume("material.plant"))accepted=XalkoraRules.OfferBait(State,i,true,true);}
            if(d==1)accepted=XalkoraRules.RedirectAcid(State,i,XalkoraProgression.Outlet(State,i));
            if(d==3)accepted=XalkoraRules.BindTemple(State,i,true);
            if(accepted){MechanismReward(d,i);Notice(d==0?"La planta sigue el cebo. El paso se abre.":d==1?"El ácido alcanza la cuba correcta. El canal se estabiliza.":"El sello enlaza sus raíces. El crecimiento abre un paso seguro.");Checkpoint();}else Notice("La salida no corresponde a la cuba marcada. Gira el conducto y sigue las marcas.");
        }
        void MechanismReward(int d,int i)=>Bag.Claim(XalkoraProgression.RewardId("mechanism",d,i),XalkoraProgression.MechanismExperience(d),Array.Empty<ItemStack>());
        public bool RuptureDeposit(int index)
        {
            if(!owner.CombatActive||State.dungeon!=1||!XalkoraProgression.EncounterCleared(State,1,index)||(State.acidMask&(1<<index))!=0)return false;
            if(!XalkoraRules.RedirectAcid(State,index,XalkoraProgression.Outlet(State,index))){Notice("El depósito se rompe hacia una salida incorrecta. Aléjate del ácido y espera a que la resina vuelva a cerrarlo.");return false;}
            MechanismReward(1,index);Notice("El depósito roto drena hacia su cuba. El paso queda liberado.");Checkpoint();return true;
        }
        public string Objective
        {
            get{if(State.dungeon<0)return State.coreClaimed?"Núcleo recuperado · explora los hallazgos del archipiélago":(State.bossMask&7)==7?"Los tres guardianes han caído · viaja al Templo":"Explora las islas y vence a sus tres guardianes";int d=State.dungeon;if((State.bossMask&(1<<d))!=0)return d==3&&!State.coreClaimed?"Recoge el Núcleo de Germinación en el pedestal":"Guardián vencido · hallazgos y regreso";if((State.solvedMask&(1<<d))!=0)return "Enfréntate a "+XalkoraRules.Guardians[d];int mask=XalkoraRules.MechanismMask(State,d),count=(mask&1)+((mask>>1)&1)+((mask>>2)&1);return new[]{"Alimenta las plantas","Drena los depósitos","Contrasta huellas y visiones","Vincula los sellos"}[d]+" · "+count+" / 3";}
        }
        void Loot(int d)
        {
            if(d==3){if(State.coreClaimed){Notice("El Núcleo de Germinación ya está en tu progreso.");return;}if(!XalkoraRules.CanClaimCore(State)){Notice("Todavía falta derrotar a los guardianes.");return;}if(Bag.Claim("campaign:f11:germination-core",XalkoraProgression.CoreExperience,new[]{new ItemStack("quest.nucleus_germination",1)})){State.coreClaimed=true;Notice("Núcleo de Germinación recuperado. Las cuatro mazmorras de Xal’Kora quedan registradas.");Checkpoint();}else Notice("Libera un espacio para el Núcleo. El pedestal seguirá disponible.");}
            else{string id=XalkoraProgression.RewardId("guardian-loot",d);Notice(Bag.Claim(id,0,new[]{new ItemStack("material.region.3",4),new ItemStack("potion.health",2)})?"Hallazgo del guardián: materiales y pociones.":Bag.HasClaimed(id)?"Hallazgo ya recogido.":"Libera espacio para el hallazgo.");Checkpoint();}
        }
        void VillageQuest()
        {
            if(!State.villageQuestAccepted){if(!Bag.AcceptQuest("campaign:f11:quest:village")&&!Bag.QuestAccepted("campaign:f11:quest:village")){Notice("No se pudo registrar el encargo.");return;}State.villageQuestAccepted=true;Notice("La aldea sin sombras: contrasta las tres huellas físicas de los Jardines con sus visiones. No tomes una imagen por un recuerdo verdadero.");Checkpoint();}
            else if(!State.villageQuestCompleted&&State.dreamMask==7){if(Bag.HasClaimed("campaign:f11:quest:village")||Bag.Claim("campaign:f11:quest:village",400,new[]{new ItemStack("potion.antidote",3),new ItemStack("material.region.3",3)})){Bag.CompleteObjectiveQuest("campaign:f11:quest:village","campaign:f11:quest:village");State.villageQuestCompleted=true;Notice("Las tres huellas quedaron documentadas. Recibes antídotos y materiales.");Checkpoint();}else Notice("Libera espacio para la recompensa.");}
            else Notice(State.villageQuestCompleted?"Las huellas contrastadas permanecen en tu registro.":"Falta contrastar las tres huellas de los Jardines. Examina siempre visión y huella física.");
        }
        bool Safe(){foreach(var e in enemies)if(e!=null&&e.Vitals.Alive&&Vector3.Distance(e.transform.position,owner.transform.position)<12)return false;return true;}
        void Rest(){if(!Safe()){Notice("Hay enemigos demasiado cerca para descansar.");return;}if(Checkpoint(true))Notice("Descanso de mazmorra guardado. Los pasos liberados y guardianes vencidos se conservan.");}
        public bool Checkpoint(bool restore=false)
        {
            if(!owner.CombatActive)return false;
            try{var saved=owner.World.Host.CaptureSnapshot();var stats=owner.GetComponent<CharacterVitals>();bool recover=restore&&stats.PrepareRest(saved.mandateResources);owner.World.Host.Saves.Save(saved);if(recover)stats.RestoreResources(saved.mandateResources,Time.time);return true;}
            catch(Exception error)when(error is System.IO.IOException||error is UnauthorizedAccessException||error is ArgumentException){Notice("No se pudo guardar: "+error.Message);return false;}
        }
        void Add(Interaction kind,int d,int i,Vector3 at,int value=0){var n=new Node{Kind=kind,Dungeon=d,Index=i,Point=at,Value=value};nodes.Add(n);art.Create(n);}
        void Rebuild()
        {
            foreach(var e in enemies)if(e!=null)Destroy(e.gameObject);enemies.Clear();groups.Clear();guardian=null;bossCommitted=false;nodes.Clear();art.Clear();sector=State.dungeon;loaded=State;
            if(sector<0){Add(Interaction.Guide,-1,0,GuidePoint);return;}
            int d=sector;Add(Interaction.Rest,d,0,RestPoint(d));if(d==0)Add(Interaction.Bait,d,0,XalkoraRoutes.RoomEntry(d)+new Vector3(4,0,5));
            Add(Interaction.Secret,d,0,SecretPoint(d));
            for(int i=0;i<3;i++){
                Add(Interaction.Mechanism,d,i,XalkoraRoutes.Mechanism(d,i));
                if(d==1)Add(Interaction.Valve,d,i,ValvePoint(i));
                if(d==2){Add(Interaction.PhysicalClue,d,i,PhysicalPoint(i));Add(Interaction.DreamClue,d,i,DreamPoint(i));for(int c=0;c<3;c++)Add(Interaction.Choice,d,i,ChoicePoint(i,c),c);}
                if(XalkoraProgression.EncounterCleared(State,d,i))continue;
                var group=new Encounter{Group=i};groups.Add(group);
                for(int j=0;j<2;j++){var point=XalkoraRoutes.Mechanism(d,i)+new Vector3(j==0?-1.4f:1.4f,0,-4);var e=Spawn(Families[d,i*2+j],false,point);group.Actors.Add(e);}
            }
            Add(Interaction.GuardianLoot,d,0,LootPoint(d));
            if((State.bossMask&(1<<d))==0){guardian=Spawn(d,true,XalkoraRoutes.Guardian(d));guardian.gameObject.SetActive(false);}
        }
        EnemyActor Spawn(int family,bool boss,Vector3 at)
        {
            var e=XalkoraCast.Spawn(XalkoraCast.Create(family,boss),transform,at,owner.World.Host.Arena,++sequence);enemies.Add(e);
            e.Attack.Permission=a=>owner.CombatActive&&AttackSlots(e)<2;return e;
        }
        int AttackSlots(EnemyActor caller){int count=0;foreach(var e in enemies)if(e!=null&&e!=caller&&e.isActiveAndEnabled&&e.Vitals.Alive&&(e.Attack.Stage==EnemyAttackStage.Windup||e.Attack.Stage==EnemyAttackStage.Active))count++;return count;}
        void Update()
        {
            if(owner==null||!owner.Inside)return;
            if(sector!=State.dungeon||!ReferenceEquals(loaded,State))Rebuild();
            if(!owner.CombatActive||sector<0)return;
            bool exposed=false;if(sector==2)foreach(var trap in sporeTraps)if(trap!=null&&trap.Stage==XalkoraSporeTrap.Phase.Release&&Vector3.ProjectOnPlane(owner.transform.position-trap.transform.position,Vector3.up).sqrMagnitude<7.84f)exposed=true;
            State.spores=XalkoraRules.Exposure(State.spores,Time.deltaTime,exposed,true,false);
            foreach(var group in groups){if(group.Committed)continue;bool dead=group.Actors.Count==2;foreach(var e in group.Actors)if(e==null||e.Vitals.Alive)dead=false;if(!dead)continue;
                // Destroying/disabling actors is deliberately not evidence of victory.
                string key=XalkoraProgression.RewardId("encounter",sector,group.Group);
                int xp=EnemyProgression.PairExperience(XalkoraProgression.EncounterExperience(sector),
                    group.Actors[0].Definition,group.Actors[1].Definition);
                if(!Bag.HasClaimed(key) && !Bag.Claim(key,xp,new[]{new ItemStack("material.coins",35)}))
                {
                    if(!group.AwaitingSpace)Notice("Libera espacio para recoger la recompensa de los defensores.");
                    group.AwaitingSpace=true;
                    continue;
                }
                group.Committed=true;
                State.encounterMask|=XalkoraProgression.EncounterBit(sector,group.Group);
                Notice("Defensores vencidos. El mecanismo puede activarse.");
                Checkpoint();
            }
            if(guardian!=null){bool earned=(State.solvedMask&(1<<sector))!=0&&XalkoraProgression.AllEncountersCleared(State,sector);if(guardian.Vitals.Alive&&guardian.gameObject.activeSelf!=earned)guardian.gameObject.SetActive(earned);
                if(!guardian.Vitals.Alive&&!bossCommitted&&earned){bossCommitted=true;if(XalkoraRules.DefeatGuardian(State,sector)){Bag.Claim(XalkoraProgression.RewardId("guardian-xp",sector),guardian.Definition.Experience,Array.Empty<ItemStack>());Notice(XalkoraRules.Guardians[sector]+" derrotado. Recoge su hallazgo.");Checkpoint();}}}
        }
        void LateUpdate(){if(actorFill==null||owner==null)return;actorFill.enabled=owner.Inside&&State.dungeon>=0;if(actorFill.enabled)actorFill.transform.position=owner.transform.position+new Vector3(-2.5f,3,-2.5f);}
        void OnDisable(){foreach(var e in enemies)if(e!=null){e.Attack.Cancel();e.Mover.Stop();}}
    }
}
