using System;
using System.Collections.Generic;
using Edrath.Character;
using UnityEngine;

namespace Edrath.Enemies
{
    // Applied to a private life profile. Saved assets and the canonical pattern labels remain intact.
    public static class EnemyAbilityCatalogue
    {
        public static readonly string[] Ids={"veldrath:lobo-corrupto","veldrath:guardian-corteza","veldrath:espora-saltarina","veldrath:acechador-raices","veldrath:druida-marchito","veldrath:bestia-savia","veldrath:vigia-corteza","veldrath:viuda-musgosa","veldrath:sepulturero-micelar","veldrath:ciervo-mil-raices","nivoria:lobo-escarcha","nivoria:caballero-sepultado","nivoria:espectro-glacial","nivoria:gusano-hielo","nivoria:coloso-permafrost","nivoria:sacerdote-nieve","nivoria:capitan-escarchado","nivoria:astronoma-ciega","nivoria:gusano-abismo-blanco","nivoria:reina-invierno-hueco"};
        public static bool Supported(string id)=>Array.IndexOf(Ids,id)>=0;
        public static int Style(string id)=>HuntBestiary.Seal(id) switch {5=>2,6=>0,7=>0,8=>3,9=>1,_=>RegionalStyle(id)};
        static int RegionalStyle(string id)=>id.StartsWith("nivoria:")?3:id.Contains("viuda")?2:id.Contains("espora")||id.Contains("sepulturero")?1:0;
        public static Color ColorFor(string id)=>new[]{new Color(.48f,.85f,.23f),new Color(.72f,.46f,.9f),new Color(.83f,.35f,.7f),new Color(.35f,.82f,1)}[Style(id)];
        public static EnemyAttackDefinition Signature(string id)
        {
            EnemyAttackDefinition a;
            switch(id)
            {
                case "veldrath:lobo-corrupto":a=Cleave("Desgarro de savia",12,2.15f,115,.85f);break;
                case "veldrath:guardian-corteza":a=Area("Raíz quebrantahuesos",17,6,1.55f,1.4f);a.DefenseDamage=14;break;
                case "veldrath:espora-saltarina":a=Area("Floración tóxica",9,6,1.4f,1.25f);a.Affliction=EnemyAffliction.Poison;a.StatusDuration=3;a.StatusDamage=1;break;
                case "veldrath:acechador-raices":a=Area("Púas rastreras",13,7,1.15f,1.15f);a.GroundZones=2;break;
                case "veldrath:druida-marchito":a=Fan("Semillas del lamento",10,10,3,1.35f);break;
                case "veldrath:bestia-savia":a=Area("Estallido de resina",21,5,2.1f,1.65f);a.DefenseDamage=20;break;
                case "veldrath:vigia-corteza":a=Ultimate("Corona del Primer Lamento",24,10,2,2.6f);break;
                case "veldrath:viuda-musgosa":a=Ultimate("Floración de los reflejos",21,10,1.65f,2.45f);a.Affliction=EnemyAffliction.Poison;a.StatusDamage=1;break;
                case "veldrath:sepulturero-micelar":a=Ultimate("Réquiem del polen negro",23,11,1.9f,2.7f);a.Affliction=EnemyAffliction.Poison;a.StatusDamage=1;break;
                case "veldrath:ciervo-mil-raices":a=Ultimate("Mandala de las mil raíces",27,12,2.25f,2.8f);break;
                case "nivoria:lobo-escarcha":a=Cleave("Zarpazo de ventisca",13,2.25f,110,.9f);break;
                case "nivoria:caballero-sepultado":a=Cleave("Media luna sepultada",19,3,155,1.35f);a.DefenseDamage=20;break;
                case "nivoria:espectro-glacial":a=Fan("Agujas del silencio",11,10,3,1.4f);break;
                case "nivoria:gusano-hielo":a=Area("Dientes bajo la nieve",16,7,1.5f,1.45f);break;
                case "nivoria:coloso-permafrost":a=Area("Fisura del coloso",24,8,2.35f,1.9f);a.DefenseDamage=24;break;
                case "nivoria:sacerdote-nieve":a=Fan("Cáliz de la nevada",10,11,5,1.6f);break;
                case "nivoria:capitan-escarchado":a=Ultimate("Naufragio de la marea inmóvil",25,12,2.15f,2.7f);break;
                case "nivoria:astronoma-ciega":a=Ultimate("Conjunción del cielo quieto",24,13,1.85f,2.7f);break;
                case "nivoria:gusano-abismo-blanco":a=Ultimate("Ruptura del abismo blanco",28,12,2.3f,2.8f);a.DefenseDamage=20;break;
                case "nivoria:reina-invierno-hueco":a=Ultimate("Coronación del invierno hueco",29,13,2.35f,3);break;
                default:return null;
            }
            if(a.Ultimate)a.GroundFormation=id.Contains("sepulturero")||id.Contains("abismo")?1:id.Contains("viuda")||id.Contains("ciervo")||id.Contains("astronoma")||id.Contains("reina")?2:0;
            a.Telegraph=ColorFor(id);if(id.StartsWith("nivoria:"))a.Kind=DamageKind.Magic|DamageKind.Cold;
            EnemyStatusCatalogue.Bind(a,id);a.Validate();return a;
        }
        static EnemyAttackDefinition Cleave(string label,float damage,float range,float arc,float windup)=>new EnemyAttackDefinition{Label=label,Damage=damage,Range=range,ArcDegrees=arc,Windup=windup,ActiveSeconds=.24f,Recovery=1.25f,Cooldown=5,SelectionWeight=.22f};
        static EnemyAttackDefinition Area(string label,float damage,float range,float radius,float windup)=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.GroundBurst,Damage=damage,Range=range,BurstRadius=radius,Windup=windup,ActiveSeconds=.28f,Recovery=1.65f,Cooldown=7,SelectionWeight=.28f,Kind=DamageKind.Magic};
        static EnemyAttackDefinition Ultimate(string label,float damage,float range,float radius,float windup){var a=Area(label,damage,range,radius,windup);a.Ultimate=true;a.GroundZones=3;a.MinimumPhase=2;a.Cooldown=18;a.Recovery=2.6f;a.SelectionWeight=.65f;return a;}
        static EnemyAttackDefinition Fan(string label,float damage,float range,int count,float windup)=>new EnemyAttackDefinition{Label=label,Delivery=EnemyDelivery.Projectile,Damage=damage,Range=range,MinimumRange=2,ProjectileCount=count,ProjectileSpeed=5.5f,ProjectileRadius=.19f,ProjectileRange=range,Windup=windup,ActiveSeconds=.28f,Recovery=1.55f,Cooldown=6,SelectionWeight=.25f,Kind=DamageKind.Magic};
        // Second-phase alternatives share the existing ground projection and collision checks.
        public static EnemyAttackDefinition Eclipse(string id)
        {
            EnemyAttackDefinition move;
            switch(id)
            {
                case "veldrath:vigia-corteza": move=Ultimate("Quiebra del tronco",22,10,1.85f,2.35f);break;
                case "veldrath:viuda-musgosa": move=Ultimate("Costura de seda",19,10,1.55f,2.2f);break;
                case "veldrath:sepulturero-micelar": move=Ultimate("Tumbas gemelas",21,11,1.75f,2.55f);break;
                case "veldrath:ciervo-mil-raices": move=Ultimate("Cornamenta del eclipse",25,12,2.05f,2.65f);break;
                default:return null;
            }
            move.Telegraph=ColorFor(id);move.Validate();return move;
        }
        public static EnemyDefinition ForLife(EnemyDefinition source)
        {
            if(source==null||source.PrototypeOnly||!Supported(source.Id)||source.name.EndsWith(" [abilities]"))return source;
            var p=UnityEngine.Object.Instantiate(source);p.name=source.name+" [abilities]";
            bool heavy=p.Height>=2||p.Role==EnemyRole.Boss||p.Role==EnemyRole.Armored;
            foreach(var a in p.Attacks)
            {
                if(a.Delivery==EnemyDelivery.Melee&&a.ArcDegrees<180){a.Range*=heavy?1.18f:1.08f;a.Windup+=heavy?.18f:.06f;a.Recovery+=heavy?.15f:0;}
                a.Telegraph=ColorFor(p.Id);
            }
            var list=new List<EnemyAttackDefinition>(p.Attacks);list.AddRange(EnemyRepertoireCatalogue.Create(p));var alternate=Eclipse(p.Id);if(alternate!=null)list.Add(alternate);list.Add(Signature(p.Id));p.Attacks=list.ToArray();p.Validate();return p;
        }
    }
    public static class EnemyAbilityGeometry
    {
        public static bool SupportedGround(Vector3 center)
        {
            foreach(var hit in Physics.RaycastAll(center+Vector3.up*2,Vector3.down,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(hit.normal.y>.55f&&Mathf.Abs(hit.point.y-center.y)<1.5f&&Edrath.Weapons.WeaponCollisionQueries.Receiver(hit.collider)==null)return true;
            return false;
        }
        public static Vector3 Center(EnemyAttackDefinition a,Vector3 locked,Vector3 direction,int zone)
        {
            var forward=Vector3.ProjectOnPlane(direction,Vector3.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=Vector3.forward;
            var side=Vector3.Cross(Vector3.up,forward);
            // The first circle is the committed aim point; flanks leave a visible escape channel.
            if(zone==0)return locked;
            float sign=zone==1?-1:1;
            switch(a.Label)
            {
                case "Quiebra del tronco":return locked+(side*sign*2.15f-forward*1.55f)*a.BurstRadius;
                case "Costura de seda":return locked+(side*sign*2.4f-forward*sign*1.35f)*a.BurstRadius;
                case "Tumbas gemelas":return locked+(side*sign*1.55f+forward*(zone==1?-2.1f:2.75f))*a.BurstRadius;
                case "Cornamenta del eclipse":return locked+(side*sign*2.55f+forward*1.15f)*a.BurstRadius;
            }
            if(a.GroundFormation==1)return locked+forward*zone*a.BurstRadius*2.65f;
            if(a.Ultimate&&a.Label=="Mandala de las mil raíces")return locked+(forward*(zone==1?1.8f:-1.8f)+side*(zone==1?2.05f:-2.05f))*a.BurstRadius;
            if(a.GroundFormation==2)return locked+forward*a.BurstRadius*2.3f+side*(zone==1?-1:1)*a.BurstRadius*1.6f;
            return locked+side*(zone==1?-1:1)*a.BurstRadius*2.65f;
        }
    }
}
