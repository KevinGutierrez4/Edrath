using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Edrath.Inventory;
namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        sealed class Clue
        {
            public readonly string Prompt, Left, Right, Hint;
            public readonly int Answer;
            public Clue(string prompt,string left,string right,int answer,string hint)
            {Prompt=prompt;Left=left;Right=right;Answer=answer;Hint=hint;}
        }
        static readonly Dictionary<string,Clue[]> traces=new Dictionary<string,Clue[]>{
            {"r.seal",new[]{
                new Clue("La resina gotea hacia la sala. Algo arañó la parte baja del cierre antes de que secara.","Seguir las gotas por el suelo","Apartar la costra del borde",1,"El charco solo refleja la puerta. Las marcas están debajo de la resina."),
                new Clue("Cinco surcos nacen del lado de la sala. Al llegar a la puerta se hunden en la madera.","Comprobar el lado que da al camino","Buscar huellas en el techo",0,"Los surcos terminan a la altura de tus rodillas."),
            }},
            {"r.offering",new[]{
                new Clue("Una figura de madera descansa en la palma de piedra. Al rozarla, cruje algo bajo el altar.","Girar la figura en la palma","Presionar la losa del fondo",0,"La losa está soldada al muro. La figura tiene juego."),
                new Clue("La sombra de la talla se alarga. Una sola raíz se tensa al girarla.","Retirar la talla del altar","Seguir la tensión sin levantarla",1,"Antes de llevártela conviene saber qué sostiene."),
            }},
            {"r.secretTotem",new[]{
                new Clue("El tótem carece de cuenco. Bajo el polvo asoma el primer trazo del mural que acabás de resolver.","Repetir el primer trazo","Buscar una ranura para la ofrenda",0,"La piedra es maciza. El trazo, en cambio, conserva calor."),
                new Clue("El trazo se ilumina. Una segunda línea se enciende cuando levantás la mano.","Dejar libre el centro y completar la secuencia","Mantener la mano sobre el centro",0,"Al cubrir el centro se apagan las líneas."),
            }},
            {"g.silk",new[]{
                new Clue("Dos figuras se mueven al otro lado de la cortina. Una hebra suelta toca el agua.","Seguir a la figura más brillante","Observar cuándo vibra la hebra",1,"Los reflejos intercambian su brillo cada vez que te movés."),
                new Clue("Primero cae una gota bajo la figura inmóvil. Un instante después, la otra imita el salto de la gota sin mojar el suelo.","Marcar la segunda figura","Marcar el hilo sobre el charco",1,"Bajo la segunda figura el polvo sigue seco."),
            }},
            {"g.sisterB",new[]{
                new Clue("Una voz canta la misma estrofa dos veces. En la segunda, la respiración se corta antes del último verso.","Esperar durante el silencio","Seguir el estribillo más fuerte",0,"El estribillo vuelve al principio. Algo resuena entre dos repeticiones."),
                new Clue("Dos golpes secos llegan desde el cauce. Entre las hojas la voz insiste en que te acerques.","Apartar las hojas que cantan","Apoyar la mano en las piedras",1,"Las hojas cantan sin vibrar. Los golpes vienen de más abajo."),
            }},
            {"g.hideoutRemains",new[]{
                new Clue("Llueve sobre la hoguera apagada. Entre los cantos grises del cauce hay uno rojo y poroso.","Revolver el barro del centro","Examinar la piedra roja",1,"La lluvia se llevó las cenizas. Queda una piedra que no pertenece al cauce."),
                new Clue("Hay hollín en todas las caras salvo en una franja plana, del ancho de un papel doblado.","Levantar la piedra por la franja seca","Frotar el hollín con agua",0,"El agua podría borrar lo que quedó protegido bajo la piedra."),
            }},
            {"p.cremation",new[]{
                new Clue("El libro del horno registra doce traslados. El cenicero está vacío y la última página tiene otra cosida encima.","Contar las bandejas del horno","Mirar al trasluz la doble página",1,"Solo quedan los rieles. La orden está en el libro."),
                new Clue("Los números coinciden, pero en la hoja superior cada nombre fue sustituido por la ubicación de una cama de cultivo.","Seguir la numeración hasta el depósito","Buscar un sello de incineración",0,"El horno nunca se encendió. Los números llevan a otra sala."),
            }},
            {"p.pageB",new[]{
                new Clue("El papel se oscurece en el borde húmedo. Aparece una línea nueva junto a la receta.","Comparar ambas caras a la luz","Copiar la línea en la receta",0,"El trazo todavía se mueve. Mezclarlo con la receta borraría la diferencia."),
                new Clue("La tinta original atraviesa la hoja. El añadido flota en la humedad y se desplaza al inclinarla.","Separar la anotación de la receta","Juntar las dos tintas",0,"La tinta de la receta está seca. Conservá ambas muestras por separado."),
            }},
            {"p.margin",new[]{
                new Clue("La última hoja está en blanco. El hilo del lomo abulta justo donde se interrumpe una frase.","Buscar otra página en el suelo","Aflojar el hilo del lomo",1,"No falta una hoja. Hay una esquina doblada bajo la costura."),
                new Clue("Dos manchas, una clara y otra oscura. Al pasar una corriente, solo la clara se abre. Bajo la otra hay una lista de nombres.","Soplar sobre la mancha clara","Desplegar la lista de nombres",1,"La corriente confirma lo que ya viste. Falta leer la otra mitad."),
            }},
            {"s.inscription",new[]{
                new Clue("La placa partida dice «Entregar … obedecer». Por la grieta asoma un renglón más antiguo.","Completar la orden según la placa nueva","Iluminar la ranura de costado",1,"La línea inferior es anterior a esa orden. La grieta deja entrar luz."),
                new Clue("La luz descubre dos letras bajo la unión. La primera tiene una diagonal y la segunda forma un círculo.","Leer «NO» en la piedra original","Leer «SÍ» en la piedra original",0,"La segunda letra está cerrada. No hay acento ni trazo vertical."),
            }},
            {"s.child",new[]{
                new Clue("La cinta desaparece bajo el umbral. Un eco pequeño cuenta pasos, se detiene y empieza otra vez.","Contar los pasos entre dos pausas","Tirar de la cinta",0,"El nudo resiste. El eco sigue contando."),
                new Clue("Cada pausa coincide con un nudo. El último está del lado de la salida y lleva una lazada pequeña.","Deshacer los nudos","Seguir la lazada hacia la salida",1,"Los nudos conservan la distancia. Si se pierden, también se pierde el camino."),
            }},
            {"s.secret",new[]{
                new Clue("Tras vaciar el conducto, la humedad dibuja una línea en la pared. Una placa queda seca por encima de ella.","Revisar el borde seco","Hundir la mano en el canal",0,"El canal termina en una rejilla. Arriba hay una placa sin remaches."),
                new Clue("La placa gira sobre una esquina. Detrás hay un contrapeso y un cuenco sellado con cera intacta.","Romper la cera del cuenco","Soltar el contrapeso",1,"La cera lleva años intacta. El desgaste está en el contrapeso."),
            }},
        };
        int traceStep;
        long traceRevision;
        bool UnreadTrace(VeldrathQuestNode node)=>node!=null&&traces.ContainsKey(node.id)&&!Session.VeldrathFact(node.eventId);
        public bool Investigating=>QuestContextOpen&&!journalMode&&UnreadTrace(currentNode);
        void ShowTrace(string hint=null)
        {
            var clue=traces[currentNode.id][traceStep];
            conversationHint.text=traceStep==0?"Investigar   I / II":"Reconstruir   II / II";
            speakerBio.text="Examiná los indicios.\n\nPodés volver a intentar sin perder objetos.";
            SetBodyText(clue.Prompt+(hint==null?"":"\n\n"+hint));
            revealStart=Time.unscaledTime;TickLine();
            for(int i=0;i<2;i++){
                var button=optionButtons[i];button.gameObject.SetActive(true);
                button.GetComponentInChildren<UnityEngine.UI.Text>().text=i==0?clue.Left:clue.Right;
                button.interactable=true;
            }
            if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(optionButtons[0].gameObject);
        }
        bool InspectTrace(int index)
        {
            if(!CanChoose(index))return false;
            var n=currentNode;var clue=traces[n.id][traceStep];
            if(index!=clue.Answer){ShowTrace(clue.Hint);return true;}
            if(traceStep==0){traceStep=1;ShowTrace();return true;}
            Session.RecordVeldrathFact(n.eventId);
            ResolveQuests();
            if(QuestContextOpen&&currentNode==n){ShowNode(n);PlayInteraction(n);}
            RefreshQuestContent();return true;
        }
    }
}