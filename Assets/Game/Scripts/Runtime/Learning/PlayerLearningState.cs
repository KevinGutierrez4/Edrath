using System;
using System.Collections.Generic;
using UnityEngine;

namespace Edrath.Learning
{
    [Serializable] public sealed class GuideDiscovery
    {
        public string id,category,title,text;
    }
    [Serializable] public sealed class PlayerLearningSaveState
    {
        public int version=1;
        public string[] shown=Array.Empty<string>(),learned=Array.Empty<string>();
        public GuideDiscovery[] discoveries=Array.Empty<GuideDiscovery>();
        public void Validate()
        {
            if(version!=1||shown==null||learned==null||discoveries==null||shown.Length>128||learned.Length>128||discoveries.Length>512)throw new ArgumentException("Invalid player learning state");
            var keys=new HashSet<string>(StringComparer.Ordinal);
            foreach(string id in shown)if(LearningCatalogue.Find(id)==null||!keys.Add(id))throw new ArgumentException("Invalid shown tutorial");
            keys.Clear();foreach(string id in learned)if(LearningCatalogue.Find(id)==null||!keys.Add(id))throw new ArgumentException("Invalid learned tutorial");
            keys.Clear();foreach(var d in discoveries)if(d==null||string.IsNullOrWhiteSpace(d.id)||d.id.Length>160||!keys.Add(d.id)||string.IsNullOrWhiteSpace(d.title)||d.title.Length>160||string.IsNullOrWhiteSpace(d.text)||d.text.Length>4000||Array.IndexOf(LearningCatalogue.Categories,d.category)<0)throw new ArgumentException("Invalid discovered guide entry");
        }
        public PlayerLearningSaveState Copy(){Validate();return JsonUtility.FromJson<PlayerLearningSaveState>(JsonUtility.ToJson(this));}
    }
    public sealed class LearningProgress
    {
        readonly HashSet<string> shown=new HashSet<string>(),learned=new HashSet<string>();
        readonly Dictionary<string,GuideDiscovery> discoveries=new Dictionary<string,GuideDiscovery>();
        public event Action Changed;
        public bool Shown(string id)=>shown.Contains(id);
        public bool Learned(string id)=>learned.Contains(id);
        public IEnumerable<GuideDiscovery> Discoveries=>discoveries.Values;
        public bool HasDiscovery(string id)=>discoveries.ContainsKey(id);
        public bool MarkShown(string id){if(LearningCatalogue.Find(id)==null||!shown.Add(id))return false;Changed?.Invoke();return true;}
        public bool Learn(string id){if(LearningCatalogue.Find(id)==null||!learned.Add(id))return false;shown.Add(id);Changed?.Invoke();return true;}
        public bool Discover(string id,string category,string title,string text)
        {
            if(discoveries.ContainsKey(id)||discoveries.Count>=512)return false;
            var entry=new GuideDiscovery{id=id,category=category,title=title,text=text};
            new PlayerLearningSaveState{discoveries=new[]{entry}}.Validate();discoveries.Add(id,entry);Changed?.Invoke();return true;
        }
        public PlayerLearningSaveState Capture()
        {
            var s=new List<string>(shown);s.Sort(StringComparer.Ordinal);var l=new List<string>(learned);l.Sort(StringComparer.Ordinal);
            var d=new List<GuideDiscovery>(discoveries.Values);d.Sort((a,b)=>string.CompareOrdinal(a.id,b.id));
            return new PlayerLearningSaveState{shown=s.ToArray(),learned=l.ToArray(),discoveries=d.ToArray()}.Copy();
        }
        public void Restore(PlayerLearningSaveState value)
        {
            var copy=(value??new PlayerLearningSaveState()).Copy();shown.Clear();learned.Clear();discoveries.Clear();
            foreach(string id in copy.shown)shown.Add(id);foreach(string id in copy.learned){learned.Add(id);shown.Add(id);}foreach(var d in copy.discoveries)discoveries.Add(d.id,d);Changed?.Invoke();
        }
        public void RestoreKeepingLessons(PlayerLearningSaveState value)
        {
            // Reloading world progress does not make the player forget an instruction.
            var known=Capture();Restore(value);foreach(string id in known.shown)MarkShown(id);foreach(string id in known.learned)Learn(id);
        }
    }
    public sealed class LearningLesson
    {
        public readonly string Id,Title,Text,Action;public readonly bool Contextual;
        public LearningLesson(string id,string title,string text,string action=null,bool contextual=false){Id=id;Title=title;Text=text;Action=action;Contextual=contextual;}
    }
    public static class LearningCatalogue
    {
        public static readonly string[] Categories={"Exploración","Personajes","Bestiario","Objetos","Glosario","Mandato y sellos"};
        public static readonly LearningLesson[] Lessons={
            new LearningLesson("welcome","Tu viaje comienza","Explora a tu ritmo. Los avisos enseñan una acción cada vez; puedes omitirlos o volver a leerlos en Pausa → Guía."),
            new LearningLesson("move","Dar los primeros pasos","Muévete por el sendero. No hace falta correr hacia la siguiente señal.","Move"),
            new LearningLesson("camera","Leer el entorno","En cámara libre, mueve la vista para observar. El modo de seguimiento conserva su encuadre automático.","CameraLookDelta"),
            new LearningLesson("interact","Examinar e interactuar","Acércate al objeto hasta ver su indicación y usa interactuar. Una pared o demasiada distancia impiden alcanzarlo.","Interact"),
            new LearningLesson("mechanism","Probar un mecanismo","Examina las pistas cercanas antes de activar el mecanismo. Una tentativa fallida no exige reiniciar la partida.","Interact"),
            new LearningLesson("basic","Un ataque a la vez","Usa el ataque básico y deja terminar su recuperación antes del siguiente golpe.","AttackBasic"),
            new LearningLesson("strong","Ataque fuerte","Mantén el ataque fuerte para preparar la carga y suelta para ejecutarlo. Busca una apertura antes de comprometerte.","AttackStrong"),
            new LearningLesson("dodge","Salir del peligro","Indica una dirección y esquiva ante la señal de ataque enemiga. La esquiva consume resistencia y tiene recuperación.","Dodge"),
            new LearningLesson("stamina","Conservar resistencia","La barra de resistencia paga acciones de combate. Deja de atacar y espera a que se recupere; no vacíes la barra antes de esquivar."),
            new LearningLesson("block","Defensa y parada","Defiende antes del impacto. Una parada exige iniciar la defensa dentro de su ventana; mantenerla no convierte todos los golpes en paradas.","Block"),
            new LearningLesson("special","Habilidad del arma","Usa el especial cuando sus recursos y enfriamiento lo permitan. El efecto depende del arma equipada.","Special"),
            new LearningLesson("weapons","Elegir equipo","Abre Pausa → Equipamiento para cambiar entre las armas que realmente posees. No se concede equipo por consultar esta guía."),
            new LearningLesson("attributes","Tu crecimiento es automático","Cada nivel desarrolla automáticamente el atributo menos avanzado. En la mochila puedes consultar Vitalidad, Resistencia, Fuerza y Arcano; no hay puntos que repartir.","Inventory"),
            new LearningLesson("level","Has ganado un nivel","La notificación muestra los aumentos reales. El crecimiento conserva tus mejoras anteriores; armas y equipo mantienen sus propios efectos.","Inventory"),
            new LearningLesson("enemy-levels","Reconocer el peligro","El nivel pertenece al enemigo y permanece al regresar a una región. Normal, fuerte, élite, minijefe y jefe describen su categoría; sus señales y patrones siguen siendo decisivos."),
            new LearningLesson("difficulty","El peso del viaje","Fácil amplía los márgenes; Intermedio conserva la referencia; Difícil aumenta la presión. La elección se guarda con esta campaña y no cambia los niveles de los enemigos."),
            new LearningLesson("patterns","Leer una apertura","Observa la preparación del enemigo, sal del área de impacto y responde durante su recuperación. El bestiario sólo registra criaturas y ataques que hayas observado."),
            new LearningLesson("inventory","Consultar la mochila","Abre el inventario para revisar objetos. Los materiales y las piezas de equipo tienen funciones distintas.","Inventory"),
            new LearningLesson("equipment","Equipar una protección","En Inventario → Armaduras selecciona una pieza que poseas y equípala. Revisa sus efectos antes de mejorarla."),
            new LearningLesson("arrows","Provisiones del arquero","Compra flechas al comerciante y revisa la reserva antes de entrar en una mazmorra. El especial gasta varias a la vez; descansar no repone munición.","Inventory"),
            new LearningLesson("items","Usar un objeto","Selecciona un consumible en la mochila y pulsa Usar. Su uso respeta disponibilidad, preparación y enfriamiento. El acceso de trampa pertenece al arco; consulta su asignación en Controles.","Inventory"),
            new LearningLesson("map","Orientarse","Abre el mapa para comparar tu posición con caminos, asentamientos y accesos descubiertos.","Atlas"),
            new LearningLesson("missions","Diario de misiones","Consulta objetivos, requisitos y testimonios en el diario. Seguir una misión destaca sus pistas cercanas.","QuestJournal"),
            new LearningLesson("save","Descansar y guardar","Interactúa con un descanso seguro y confirma el guardado. Morir recupera el último descanso; viajar no sustituye guardarlo.","Interact"),
            new LearningLesson("mandate","Una orden no es una elección inocua","Lee las consecuencias antes de responder a una orden. Resistirse puede aumentar la maldición; los detalles conocidos quedan en la guía.",null,true),
            new LearningLesson("status","Reconocer un estado alterado","Lee el indicador del estado y sus resistencias. Un antídoto o protección sólo ayuda cuando corresponde a ese efecto.",null,true),
            new LearningLesson("roots","Tótems y raíces","Busca el mural y compara sus señales con los tótems. Actívalos según la pista; no hace falta adivinar a ciegas.","Interact",true),
            new LearningLesson("grove","Distinguir las voces","Compara lo que oyes con las señales físicas del cruce. El sendero correcto debe coincidir con ambas pistas.","Interact",true),
            new LearningLesson("pollen","Respirar antes de avanzar","El polen contamina el paso. Observa y calibra los conductos de ventilación; no todos deben mover el aire en el mismo sentido.","Interact",true),
            new LearningLesson("sanctuary","Memoria y voluntad","Lee las inscripciones de cada cámara antes de elegir. Conservar una prueba no exige entregarla al primer altar.","Interact",true),
            new LearningLesson("cold","Exposición al frío","Busca refugio y calor antes de que la exposición se vuelva peligrosa. Consulta la protección del equipo y los consumibles térmicos.",null,true),
            new LearningLesson("heat","Exposición al calor","La lava y el calor son peligros distintos: una protección térmica no convierte un río de lava en un camino seguro.",null,true),
            new LearningLesson("spores","Esporas de la jungla","Observa la contaminación y busca los mecanismos de limpieza de cada sector. Revisa la protección antes de entrar.",null,true),
            new LearningLesson("shipwreck","Hielo e inundación","Observa cómo cambia el nivel de agua al alterar el hielo. Identifica una ruta de salida antes de activar otro mecanismo.","Interact",true),
            new LearningLesson("observatory","Instrumentos del Observatorio","Compara los instrumentos y las señales de las salas antes de alterar su calibración.","Interact",true),
            new LearningLesson("permafrost","Avanzar sobre Permafrost","Observa los cambios del suelo y los accesos seguros. Reserva resistencia para salir de una zona de peligro.",null,true),
            new LearningLesson("crypt","Explorar la Cripta","Lee las marcas funerarias y examina los cierres antes de comprometerte con la siguiente cámara.","Interact",true),
            new LearningLesson("jaws","Observar las mandíbulas","Recoge cebo y espera a que las mandíbulas se abran antes de ofrecerlo. Despeja primero a los defensores del paso.","Interact",true),
            new LearningLesson("acid","Orientar el ácido","Examina la cuba marcada y gira el conducto hacia ella antes de liberar el ácido. Mantente fuera de la corriente.","Interact",true),
            new LearningLesson("dreams","Contrastar una visión","Examina la huella física y la visión del claro antes de compararlas. La imagen debe coincidir con una prueba observable.","Interact",true),
            new LearningLesson("growth","Enlazar el crecimiento","Despeja el sello de sus defensores antes de vincular sus raíces. Observa el paso que se abre antes de avanzar.","Interact",true),
            new LearningLesson("ventilation","Ventilar la mina","Activa la ventilación de los pasos laterales antes de detonar el frente despejado. Observa las señales de calor y mantén una salida segura.","Interact",true),
            new LearningLesson("bastions","Abrir un paso protegido","Examina y activa los baluartes antes de intentar romper el escudo del paso superior.","Interact",true),
            new LearningLesson("forge","Transportar energía de forja","Recoge energía del horno y llévala a un yunque pendiente. Observa el estado de carga antes de volver a buscar otra.","Interact",true),
            new LearningLesson("conduits","Desactivar conductos","Examina los conductos laterales antes de acceder al superior. Confirma cada cierre y conserva una ruta de regreso.","Interact",true)
        };
        public static LearningLesson Find(string id){foreach(var l in Lessons)if(l.Id==id)return l;return null;}
    }
}
