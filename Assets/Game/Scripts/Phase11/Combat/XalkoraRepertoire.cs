using System;
using Edrath.Character;
using Edrath.Enemies;
using UnityEngine;
namespace Edrath.Xalkora
{
    // Xal'Kora owns its vocabulary. No imported Veldrath/Nivoria moves or renamed fan attacks.
    public static class XalkoraRepertoire
    {
        public static bool Owns(string id)=>id!=null&&id.StartsWith("xalkora:",StringComparison.Ordinal);
        public static RepertoireSubject Subject(string id)
        {
            if(!Owns(id))return null;string key=id.Substring(8);int k=Array.IndexOf(Keys,key);if(k<0)return null;
            var names=Names[k];var actions=new RepertoireMove[names.Length];
            for(int i=0;i<names.Length;i++)actions[i]=new RepertoireMove{name=names[i],pattern="new_auto_xk_"+Patterns[k][i],response=Responses[k][i],phase=i==2?2:1,autonomous=true,rule=Responses[k][i]};
            return new RepertoireSubject{id=id,name=key,boss=k>=6,actions=actions};
        }
        public static readonly string[] Keys={"cazador-lianas","insecto-acido","sacerdote-esporas","mimico-vegetal","quimera-jungla","heraldo-micotico","devorarramas","matriarca-prismatica","oraculo-esporal","madre-esporas"};
        static readonly string[][] Patterns={new[]{"hunter_hook","hunter_cross"},new[]{"acid_rill","acid_veil"},new[]{"gill_comb","lantern"},new[]{"petal_trap","root_staple"},new[]{"chimera_tail","chimera_bite"},new[]{"procession","cap_undertow"},new[]{"devo_hammer","devo_shoulder","devo_trample"},new[]{"resin_shuttle","crystal_loom","shell_rose"},new[]{"memory_stitch","false_spiral","dream_gates"},new[]{"rhizome","graft","calyx"}};
        static readonly string[][] Names={new[]{"Garfio de zarza","Tijera del acechador"},new[]{"Reguero serpenteante","Velo de ácido"},new[]{"Branquias alternas","Farol de polen"},new[]{"Corola tramposa","Grapa de rizomas"},new[]{"Barrido de cola astillada","Mordida de doble mandíbula"},new[]{"Procesión de sombreros","Contracorriente micótica"},new[]{"Mazazo de tronco","Costado de corteza","La tierra bajo sus patas"},new[]{"Lanzadera de resina","Telar prismático","Rosa de caparazón"},new[]{"Costura del recuerdo","Espiral apócrifa","Umbrales del sueño"},new[]{"Rizoma desenrollado","Injerto voraz","Cáliz de la Carne Verde"}};
        static readonly string[][] Responses={new[]{"Esquivar hacia el flanco sin garra; castigar el brazo extendido","Retroceder del primer corte y entrar tras el segundo"},new[]{"Cruzar el reguero por el lado de su curva","Rodear el extremo libre del velo"},new[]{"Cambiar de carril entre las branquias alternas","Salir del lazo del farol antes de que descienda"},new[]{"Abandonar la corola por su pétalo abierto","Salir por el extremo abierto de la grapa"},new[]{"Alejarse del arco corto de la cola o entrar al flanco opuesto","Salir de delante de la cabeza antes de que cierre la mandíbula"},new[]{"Cruzar el sombrero que conserva la abertura","Avanzar por el intervalo entre láminas"},new[]{"Salir de debajo de los brazos elevados y castigar el mazazo","Rodear su costado cuando carga el hombro","Retirarse de sus tres pisotones; volver durante el agotamiento"},new[]{"Cruzar detrás de la lanzadera de resina","Usar los huecos entre las hebras del telar","Atravesar el pétalo ausente de la rosa"},new[]{"La costura verde es sólida; la violeta tenue no hace daño","Conservarse en la espiral violeta hueca","Elegir el umbral hueco, sin nervaduras sólidas"},new[]{"Cruzar el espacio que deja la punta del rizoma","Evitar los nudos que se injertan en las ramas","Salir por el pétalo abierto señalado durante la preparación"}};
        public static bool IsBeast(string id)=>id=="xalkora:cazador-lianas"||id=="xalkora:quimera-jungla"||id=="xalkora:devorarramas";
        public static EnemyAttackDefinition[] Create(EnemyDefinition p)
        {
            var subject=Subject(p.Id);if(subject==null)throw new ArgumentException(p.Id);int k=Array.IndexOf(Keys,p.Id.Substring(8));var result=new EnemyAttackDefinition[subject.actions.Length];
            for(int i=0;i<result.Length;i++)
            {
                bool ultimate=i==2,boss=subject.boss;var move=subject.actions[i];
                result[i]=new EnemyAttackDefinition{Label=move.name,RepertoireId=move.pattern,Delivery=EnemyDelivery.Choreography,Range=boss?10:8,Damage=boss?30+i*3:18+k,Kind=k==0||k==3||k==4||k==6?DamageKind.Physical:DamageKind.Magic,
                    Windup=ultimate?2.5f:boss?1.7f:1.2f,ActiveSeconds=ultimate?3.6f:boss?2.8f:2.2f,Recovery=ultimate?2.8f:boss?2:1.35f,Cooldown=ultimate?14:boss?5.5f:3.3f,MinimumPhase=ultimate?2:1,MaximumPhase=2,Ultimate=ultimate,SelectionWeight=ultimate?.85f:.6f,Telegraph=p.Accent};
                if(IsBeast(p.Id))
                {
                    // Root-owned close combat: no ranged fallback, no target-position spawns.
                    var a=result[i];a.Range=k==0?(i==0?2.1f:2.4f):k==4?(i==0?2.8f:2.7f):i==2?3.5f:3.3f;
                    a.Windup=k==0?(i==0?.85f:1.05f):k==4?(i==0?1.15f:1.05f):i==2?2.2f:1.55f;
                    a.ActiveSeconds=k==0?(i==0?.65f:1.25f):k==4?(i==0?.95f:.8f):i==2?2.6f:1.15f;
                    a.Recovery=k==0?1.25f:k==4?1.65f:i==2?3.1f:2.25f;
                    a.Cooldown=k==0?2.2f:k==4?3.1f:i==2?14:4.8f;
                    a.Kind=DamageKind.Physical;a.DefenseDamage=k==6?(i==2?30:22):k==4?12:7;
                }
                if(k==1||k==2||k==5||k==7||k==9){result[i].Affliction=EnemyAffliction.Poison;result[i].StatusDuration=2.5f;result[i].StatusDamage=2;}
                result[i].Validate();
            }
            return result;
        }
    }
}
