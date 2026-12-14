using System;
using System.Collections.Generic;
using Edrath.Audio;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Exploration;
using Edrath.Inventory;
using Edrath.UI;
using UnityEngine;
namespace Edrath.Nivoria
{
    public sealed partial class NivoriaFrontier
    {
        readonly GameObject[] regionalRooms=new GameObject[3],regionalGates=new GameObject[3],iceBridges=new GameObject[3],noteObjects=new GameObject[3];
        readonly EnemyActor[] regionalBosses=new EnemyActor[3],cryptGuards=new EnemyActor[3];
        readonly List<EnemyDefinition> additionalProfiles=new List<EnemyDefinition>();readonly List<LineRenderer> mirrorBeams=new List<LineRenderer>();
        readonly GameObject[] regionalNpcs=new GameObject[2];RectTransform conversation;bool contextSubscribed;NpcConversationAudio speaking;
        public int CurrentRegionalDungeon=>state.dungeon;
        public EnemyActor RegionalBoss(int id)=>regionalBosses[id-1];
        public EnemyActor CryptGuard(int index)=>cryptGuards[index];
        public static Vector3 RegionalOrigin(int id)=>Origin+new Vector3(600+400*id,0,0);
        public static Vector3 RegionalRewardPoint(int id)=>RegionalOrigin(id)+NivoriaSpatialPlans.Reward(id);
        public static Vector3 RegionalBossPoint(int id)=>RegionalOrigin(id)+NivoriaSpatialPlans.Boss(id);
        public static Vector3 RegionalGatePoint(int id)=>RegionalOrigin(id)+NivoriaSpatialPlans.Gate(id);
        public static Vector3 FreezeSwitch=>RegionalOrigin(2)+NivoriaSpatialPlans.Entry(2)+new Vector3(7,0,6);
        public static Vector3 RegionalEntry(int id)=>RegionalOrigin(id)+NivoriaSpatialPlans.Entry(id);
        public static Vector3 RegionalHearth(int id)=>RegionalOrigin(id)+NivoriaSpatialPlans.Hearth(id);
        public static Vector3 Mechanism(int id,int index)=>RegionalOrigin(id)+NivoriaSpatialPlans.Mechanism(id,index);
        public static Vector3 NpcPoint(int index)=>Origin+(index==0?Edrath.Exploration.NivoriaAtlasLayout.Town+new Vector3(-4,.05f,-5):Edrath.Exploration.NivoriaAtlasLayout.Dungeon(1)+new Vector3(8,0,-18));
        public static Vector3 NotesPoint(int index){var p=Edrath.Exploration.NivoriaAtlasLayout.FromUV(new[]{new Vector2(.38f,.25f),new Vector2(.28f,.72f),new Vector2(.80f,.71f)}[index]);p.y=NivoriaLandscape.Height(p.x,p.z)+.05f;return Origin+p;}
        bool NearRegionalGate(int id)=>Near(RouteMarker(id))||id==0&&Near(RouteMarker(0)+Vector3.left*5);
        string RegionalHeading {
            get {
                if(InPermafrostAscent)return "PERMAFROST - ASCENSO DE LA MONTANA\nCruza el puente y alcanza la grieta de la cima\nEspectros abatidos: "+CountBits(state.ascentDefeatedMask)+"/3";
                int id=state.dungeon;var enemy=NearestRegionalThreat(id>0?regionalBosses[id-1]:null);
                string detail=id==1?"Espejos alineados: "+AlignedMirrors()+"/3":id==2?(state.anchorsMask==7?"Cruce estabilizado · 3/3 anclajes":"Anclajes "+CountBits(state.anchorsMask)+"/3 · hielo "+state.freezeRemaining.ToString("0")+" s"):"Sellos funerarios "+CountBits(state.cryptSealMask)+"/3";
                if(enemy!=null&&enemy.Vitals.Alive)detail=enemy.Definition.DisplayName+" · Nv. "+enemy.Level+" · "+EnemyProgression.CategoryName(enemy.Category)+" · "+enemy.Vitals.Health.Value.ToString("0")+" PV";
                if((state.regionalBossMask&(1<<(id-1)))!=0)detail=id==3?(state.frostCoreClaimed?"Núcleo de Escarcha recuperado":"Recoge el Núcleo junto al sepulcro") :"Sala liberada · recoge el hallazgo";
                return DungeonSites()[id].name.ToUpperInvariant()+"\nFrío "+Exposure.ToString("0")+"/100\n"+detail;
            }
        }
        static int CountBits(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);
        int AlignedMirrors(){int count=0;for(int i=0;i<3;i++)if(NivoriaRegionalRules.MirrorOrientation(state.mirrors,i)==(i==1?2:1))count++;return count;}
        string ExteriorActivityPrompt {
            get {
                for(int i=0;i<2;i++)if(Near(NpcPoint(i),1.9f))return i==0?"Hablar con el vigía del refugio":"Hablar con la estudiosa de las ruinas";
                for(int i=0;i<3;i++)if((state.notesMask&(1<<i))==0&&Near(NotesPoint(i),2))return "Recoger notas de exploración";
                return null;
            }
        }
        bool InteractExteriorActivity()
        {
            for(int i=0;i<2;i++)if(Near(NpcPoint(i),1.9f)){TalkRegionalNpc(i);return true;}
            for(int i=0;i<3;i++)if((state.notesMask&(1<<i))==0&&Near(NotesPoint(i),2)){
                var bag=World.Host.Actor.Session;if(!bag.HasClaimed("campaign:f10:notes:"+i)&&!bag.Claim("campaign:f10:notes:"+i,200,new[]{new ItemStack("material.region.2",1)})){World.SetNotice("Libera espacio en el inventario.");return true;}
                state.notesMask|=1<<i;noteObjects[i].SetActive(false);World.SetNotice("Notas recuperadas · "+CountBits(state.notesMask)+"/3. Regresa al vigía.");return true;}
            return false;
        }
        string RegionalPrompt {
            get {
                if(InPermafrostAscent)return AscentPrompt;
                int id=state.dungeon;if(Near(RegionalEntry(id)))return "Volver al exterior de Nivoria";
                if(AtShelter)return "Descansar y guardar";
                if(id==2&&Near(FreezeSwitch))return "Activar congelación · 40 s";
                for(int i=0;i<3;i++)if(Near(Mechanism(id,i),2.5f))return id==1?"Orientar espejo "+(i+1):id==2?"Fijar anclaje "+(i+1):"Activar sello funerario "+(i+1);
                if(Near(RegionalRewardPoint(id)))return id==3?"Recoger Núcleo de Escarcha":"Recoger hallazgo de la mazmorra";
                return null;
            }
        }
        void EnterRegional(int id)
        {
            if(id==3&&!NivoriaRegionalRules.CanEnterCrypt(state)){World.SetNotice("La Cripta exige liberar la Galería, el Observatorio y Permafrost.");return;}
            Travel(s=>{s.galleryInside=false;s.dungeon=id;s.permafrostAscent=id==2;},id==2?AscentEntry:RegionalEntry(id));
        }
        bool InteractRegional()
        {
            if(InPermafrostAscent)return InteractAscent();
            int id=state.dungeon,bit=1<<(id-1);
            if(id==2&&Near(RegionalEntry(id))){state.permafrostAscent=true;SynchronizeExpansion();actor.Teleport(AscentSummit+Vector3.back*2,Quaternion.identity);ClearRegionalTransients();return true;}
            if(Near(RegionalEntry(id))){Travel(s=>s.dungeon=0,RouteMarker(id)+Vector3.back*3);return true;}
            if(AtShelter){SaveShelter();return true;}
            if(id==2&&Near(FreezeSwitch)){state.freezeRemaining=40;World.SetNotice("Plataformas congeladas. Fija los anclajes antes del deshielo.");return true;}
            for(int i=0;i<3;i++)if(Near(Mechanism(id,i),2.5f)){
                if((state.regionalSolvedMask&bit)!=0){World.SetNotice("Mecanismo estabilizado.");return true;}
                if(id==1){state.mirrors=NivoriaRegionalRules.RotateMirror(state.mirrors,i);if(NivoriaRegionalRules.MirrorsAligned(state.mirrors))state.regionalSolvedMask|=bit;World.SetNotice("Espejo "+(i+1)+" · orientación "+(NivoriaRegionalRules.MirrorOrientation(state.mirrors,i)+1)+"/3. Sigue el haz luminoso.");}
                if(id==2){if(state.freezeRemaining<=0){World.SetNotice("Primero activa la congelación junto a la entrada.");return true;}state.anchorsMask|=1<<i;state.freezeRemaining=Mathf.Min(40,state.freezeRemaining+12);if(state.anchorsMask==7)state.regionalSolvedMask|=bit;World.SetNotice("Anclaje fijado · "+CountBits(state.anchorsMask)+"/3.");}
                if(id==3){if(cryptGuards[i]!=null&&cryptGuards[i].Vitals.Alive){World.SetNotice("El Caballero Sepultado protege este sello.");return true;}state.cryptSealMask|=1<<i;if(state.cryptSealMask==7)state.regionalSolvedMask|=bit;World.SetNotice("Memoria del portador liberada · "+CountBits(state.cryptSealMask)+"/3.");}
                SynchronizeRegionalContent();SynchronizeFinish();return true;
            }
            if(Near(RegionalRewardPoint(id))){
                if((state.regionalBossMask&bit)==0){World.SetNotice("El guardián aún protege el hallazgo.");return true;}
                var bag=World.Host.Actor.Session;
                if(id==3){if(!NivoriaRegionalRules.CanClaimCore(state)){World.SetNotice(state.frostCoreClaimed?"Núcleo ya recuperado.":"Libera primero las otras mazmorras.");return true;}if(bag.HasClaimed("campaign:f10:frost-core")||bag.Claim("campaign:f10:frost-core",NivoriaFinishRules.EarnedExperience(state,9),new[]{new ItemStack("quest.nucleus_frost",1),new ItemStack("material.region.2",6)})){state.frostCoreClaimed=true;World.SetNotice("Núcleo de Escarcha recuperado. Nivoria conserva la memoria de sus portadores.");}else World.SetNotice("Libera espacio para el Núcleo.");}
                else{bool ok=bag.Claim("campaign:f10:dungeon:"+id,NivoriaFinishRules.EarnedExperience(state,6+id),new[]{new ItemStack("material.region.2",4),new ItemStack("material.coins",70)});World.SetNotice(ok?"Hallazgo recuperado. La ruta a la Cripta se debilita.":"Hallazgo ya recogido o inventario lleno.");}return true;
            }
            return false;
        }
        void BuildRegionalContent()
        {
            for(int id=1;id<=3;id++){
                if(!IncludeZone(id))continue;var room=new GameObject("NivoriaInterior_"+id);room.transform.SetParent(sector.transform,false);regionalRooms[id-1]=room;int first=sector.transform.childCount;var off=RegionalOrigin(id)-Origin;
                landscape.SpatialMain(off,id,out var graphGates,out var graphBridges);regionalGates[id-1]=graphGates[0];if(id==2)for(int b=0;b<3;b++)iceBridges[b]=graphBridges[b];
                for(int i=0;i<3;i++){
                    var p=Mechanism(id,i)-Origin;
                    if(id==1){landscape.Box("MirrorStonePedestal",p+Vector3.up*.6f,new Vector3(1,1.2f,1),landscape.Rock);var mirror=landscape.Box("RotatingIceMirror",p+Vector3.up*1.7f,new Vector3(.12f,1.7f,1.2f),landscape.Ice,false);landscape.Crystal("AstralWallReceiver_"+i,NivoriaSpatialPlans.MirrorReceiver(i)+off,.45f,landscape.Ice);var line=mirror.AddComponent<LineRenderer>();line.sharedMaterial=World.Host.Arena.TelegraphMaterial;line.useWorldSpace=true;line.widthMultiplier=.07f;line.positionCount=3;line.startColor=line.endColor=new Color(.55f,.85f,1);mirrorBeams.Add(line);}
                    else if(id==2){landscape.Box("AnchorTimberFrame",p+Vector3.up,new Vector3(.35f,2,.35f),landscape.Wood);landscape.Ring("PermafrostAnchorRing",p+Vector3.up*1.4f,.55f,landscape.Rock);}
                    else{landscape.Sarcophagus(p);landscape.Boulder("FunerarySeal",p+Vector3.up*1.3f,new Vector3(.8f,1.3f,.35f),landscape.Ice,i+12);}
                    Sign(id==1?"Espejo "+(i+1):id==2?"Anclaje "+(i+1):"Sello "+(i+1),p+Vector3.up*2.7f);
                }
                if(id==1){landscape.Box("AstralRelayMirror",RegionalBossPoint(1)-Origin+new Vector3(-6,1.6f,-3),new Vector3(.15f,2,1.5f),landscape.Ice,false);}
                if(id==2){landscape.Brazier(FreezeSwitch-Origin);Sign("Congelar plataformas",FreezeSwitch-Origin+Vector3.up*2.7f);}
                if(id==3)landscape.Sarcophagus(RegionalRewardPoint(id)-Origin,1.4f);
                Sign(DungeonSites()[id].name,off+new Vector3(0,3,3));
                for(int i=sector.transform.childCount-1;i>=first;i--){var child=sector.transform.GetChild(i);if(child!=room.transform)child.SetParent(room.transform,true);}
            }
            if(!IncludeZone(-1))return;
            for(int i=0;i<3;i++){var p=NotesPoint(i)-Origin;noteObjects[i]=landscape.Journal(p);}
            for(int i=0;i<2;i++){var go=new GameObject(i==0?"VigiaDelRefugio":"EstudiosaDeLasRuinas");go.transform.SetParent(sector.transform,false);go.transform.position=NpcPoint(i);var capsule=go.AddComponent<CapsuleCollider>();capsule.height=1.7f;capsule.radius=.3f;capsule.center=Vector3.up*.85f;var view=go.AddComponent<NivoriaNpcView>();view.Row=3+i;view.View=World.Host.Arena.Binding.CameraRig.Output;view.Material=World.Host.Arena.SpriteMaterial;regionalNpcs[i]=go;}
            World.Host.Panel.ContextClosed+=CloseRegionalConversation;contextSubscribed=true;
        }
        void SynchronizeRegionalContent()
        {
            SynchronizeAscent();
            for(int id=1;id<=3;id++){
                if(regionalRooms[id-1]==null)continue;bool here=state.dungeon==id&&!InPermafrostAscent;regionalRooms[id-1].SetActive(here);regionalGates[id-1].SetActive((state.regionalSolvedMask&(1<<(id-1)))==0);
                if(here&&(state.regionalSolvedMask&(1<<(id-1)))!=0&&(state.regionalBossMask&(1<<(id-1)))==0&&regionalBosses[id-1]==null){var profile=NivoriaCast.Boss(id);additionalProfiles.Add(profile);var enemy=NivoriaRegionalActors.Spawn(profile,regionalRooms[id-1].transform,RegionalBossPoint(id),World.Host.Arena,(ulong)(110000+id));enemy.gameObject.AddComponent<NivoriaBossPresentation>().Configure(enemy,World.Host.Arena.SpriteMaterial,World.Host.Arena.TelegraphMaterial);regionalBosses[id-1]=enemy;}
                if(regionalBosses[id-1]!=null)regionalBosses[id-1].gameObject.SetActive(here);
            }
            if(state.dungeon==3)for(int i=0;i<3;i++)if((state.cryptSealMask&(1<<i))==0&&cryptGuards[i]==null){var profile=NivoriaFamilies.Profile(0);profile.Vitals.MaximumHealth=85;profile.PatrolOffsets=Array.Empty<Vector3>();profile.PatrolWaits=Array.Empty<float>();profile.SightRange=5;profile.KeepSightRange=7;profile.LeashRadius=7;profile.Validate();additionalProfiles.Add(profile);cryptGuards[i]=NivoriaRegionalActors.Spawn(profile,regionalRooms[2].transform,Mechanism(3,i)+Vector3.forward*3,World.Host.Arena,(ulong)(111000+i));}
            for(int i=0;i<3;i++)if(noteObjects[i]!=null)noteObjects[i].SetActive((state.notesMask&(1<<i))==0&&!state.galleryInside&&state.dungeon==0);
            for(int i=0;i<2;i++)if(regionalNpcs[i]!=null)regionalNpcs[i].SetActive(!state.galleryInside&&state.dungeon==0);
        }
        void TickRegionalContent(bool active)
        {
            TickAscent(active);
            landscape.TickRegionalIdentity(active,Inside&&!InPermafrostAscent?state.dungeon:0,Time.deltaTime);
            for(int i=0;i<3;i++){
                var enemy=regionalBosses[i];if(enemy!=null){if(!enemy.Vitals.Alive&&(state.regionalBossMask&(1<<i))==0){RecordDefeatLevel(7+i,enemy);state.regionalBossMask|=1<<i;}enemy.Brain.enabled=active||(Time.timeScale<=0&&vitals.Alive);if(!active){enemy.Mover.Suspend(true);if(!vitals.Alive||Time.timeScale>0)enemy.Attack.Cancel();}}
                var guard=cryptGuards[i];if(guard!=null){guard.Brain.enabled=active||(Time.timeScale<=0&&vitals.Alive);if(!active){guard.Mover.Suspend(true);if(!vitals.Alive||Time.timeScale>0)guard.Attack.Cancel();}}
                if(iceBridges[i]!=null)iceBridges[i].SetActive(state.freezeRemaining>0||state.anchorsMask==7);
            }
            if(state.dungeon==1)for(int i=0;i<mirrorBeams.Count;i++){var line=mirrorBeams[i];var p=Mechanism(1,i)+Vector3.up*1.7f;int orientation=NivoriaRegionalRules.MirrorOrientation(state.mirrors,i),target=i==1?2:1;bool aligned=orientation==target;line.startColor=line.endColor=aligned?new Color(.55f,.9f,1):new Color(.8f,.35f,.25f);line.transform.localRotation=Quaternion.Euler(0,orientation*60,0);var endpoint=aligned?RegionalOrigin(1)+NivoriaSpatialPlans.MirrorReceiver(i):p+Quaternion.Euler(0,orientation*60,0)*Vector3.forward*8;line.SetPosition(0,p);line.SetPosition(1,Vector3.Lerp(p,endpoint,.5f));line.SetPosition(2,endpoint);}
            if(!active||InPermafrostAscent)return;
            if(state.dungeon==2&&state.anchorsMask!=7)state.freezeRemaining=Mathf.Max(0,state.freezeRemaining-Time.deltaTime);
            if(state.dungeon>0){var local=transform.position-RegionalOrigin(state.dungeon);if(!NivoriaSpatialPlans.Get(state.dungeon).InBounds(local)){actor.Teleport(RegionalEntry(state.dungeon),Quaternion.identity);vitals.ApplyInternalDamage(8,Time.time);}}
        }
        void ResetAdditionalActors()
        {
            ResetAscentActors();
            for(int i=0;i<3;i++){if(regionalBosses[i]!=null){regionalBosses[i].gameObject.SetActive(false);Destroy(regionalBosses[i].gameObject);}if(cryptGuards[i]!=null){cryptGuards[i].gameObject.SetActive(false);Destroy(cryptGuards[i].gameObject);}regionalBosses[i]=cryptGuards[i]=null;}
        }
        void DisposeRegionalContent()
        {
            if(contextSubscribed&&World?.Host?.Panel!=null)World.Host.Panel.ContextClosed-=CloseRegionalConversation;
            CloseRegionalConversation();ReleaseAdditionalProfiles();
        }
        void ReleaseAdditionalProfiles(){foreach(var profile in additionalProfiles)if(profile!=null){if(profile.DirectionalArt!=null&&profile.DirectionalArt.SourceId.StartsWith("Nivoria",StringComparison.Ordinal))Destroy(profile.DirectionalArt);if(profile.Vitals!=null)Destroy(profile.Vitals);Destroy(profile);}additionalProfiles.Clear();
        }
        void TalkRegionalNpc(int index)
        {
            if(!World.Host.Panel.BeginContext("Conversación de Nivoria"))return;
            string title=index==0?"Vigía del refugio":"Estudiosa de las ruinas",message;
            var bag=World.Host.Actor.Session;
            if(index==0){if(!state.explorerAccepted){state.explorerAccepted=true;message="Hay tres cuadernos perdidos en la costa, la subida al glaciar y el paso norte. Recupera sus notas y vuelve al refugio. Las estacas señalan caminos seguros.";}
                else if(state.notesMask==7&&!state.explorerCompleted){if(bag.HasClaimed("campaign:f10:quest:notes")||bag.Claim("campaign:f10:quest:notes",800,new[]{new ItemStack("potion.thermal",2),new ItemStack("material.coins",40)})){state.explorerCompleted=true;message="Has recuperado los tres cuadernos. Aquí tienes tónicos y monedas para continuar.";}else message="Trajiste los cuadernos. Libera espacio para recoger tu recompensa.";}
                else message=state.explorerCompleted?"Gracias por recuperar los cuadernos. Conserva abrigo y tónicos antes de internarte en el glaciar.":"Cuadernos recuperados: "+CountBits(state.notesMask)+"/3. Busca los pequeños desvíos junto a los caminos.";}
            else{if(!state.scholarAccepted){state.scholarAccepted=true;message="En el Observatorio, tres espejos deben conducir el mismo haz. Gira el primero una vez, el segundo dos veces y el tercero una vez desde su posición inicial. Vuelve cuando la cámara esté abierta.";}
                else if((state.regionalSolvedMask&1)!=0&&!state.scholarCompleted){if(bag.HasClaimed("campaign:f10:quest:mirrors")||bag.Claim("campaign:f10:quest:mirrors",800,new[]{new ItemStack("material.region.2",2)})){state.scholarCompleted=true;message="Los espejos vuelven a responder. Su reflejo también revela la trayectoria de la Astrónoma. Observa la preparación y esquiva el segundo tramo del rayo.";}else message="Libera espacio para los materiales de tu recompensa.";}
                else message=state.scholarCompleted?"La Cripta permanece sellada hasta que los otros guardianes caigan. Sus sepulcros guardan los sellos de antiguos portadores.":"Sigue la luz entre los espejos. Un haz azul indica orientación correcta; el rojo termina fuera del receptor.";}
            if(conversation!=null)Destroy(conversation.gameObject);
            var parent=World.Host.Panel.Canvas.transform;conversation=PrototypeUiFactory.Rect("NivoriaConversation",parent,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(-290,90),new Vector2(290,330));conversation.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(.025f,.045f,.065f,.98f);
            var label=PrototypeUiFactory.Label(conversation,"Speaker",title,19);label.rectTransform.offsetMin=new Vector2(18,185);label.rectTransform.offsetMax=new Vector2(-18,-15);label.alignment=TextAnchor.UpperLeft;
            var text=PrototypeUiFactory.Label(conversation,"Dialogue",message,16);text.rectTransform.offsetMin=new Vector2(18,65);text.rectTransform.offsetMax=new Vector2(-18,-58);text.alignment=TextAnchor.UpperLeft;
            var button=PrototypeUiFactory.Rect("CloseRow",conversation,Vector2.zero,Vector2.one,new Vector2(160,15),new Vector2(-160,-185));PrototypeUiFactory.Button(button,"CloseConversation","Cerrar",()=>World.Host.Panel.Close());
            speaking=NpcConversationAudio.For(regionalNpcs[index]);speaking.Speak(index,message,NpcPoint(index),()=>conversation!=null&&World.Host.Panel.IsOpen&&vitals.Alive);
        }
        void CloseRegionalConversation(){if(speaking!=null)speaking.Stop();if(conversation!=null)Destroy(conversation.gameObject);conversation=null;}
    }
}
