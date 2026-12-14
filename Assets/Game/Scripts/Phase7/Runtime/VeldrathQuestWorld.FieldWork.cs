using System;
using System.Collections;
using System.Collections.Generic;
using Edrath.Character;
using Edrath.Enemies;
using Edrath.Inventory;
using Edrath.UI;
using UnityEngine;
namespace Edrath.Veldrath
{
    public sealed partial class VeldrathQuestWorld
    {
        sealed class WorkSpec
        {public string Id,Verb,Instruction;public int Kind;public WorkSpec(string id,int kind,string verb,string instruction){Id=id;Kind=kind;Verb=verb;Instruction=instruction;}}
        static readonly WorkSpec[] workSpecs={
            new WorkSpec("r.trail",0,"Retirar el musgo","Despeja la cara antigua del mojón para comprobar la dirección original. La lectura no lo limpia por sí sola."),
            new WorkSpec("r.routeMark",5,"Orientar el mojón","Ya contrastaste la ruta con Iria. Devuelve la marca hacia las ruinas para dejar una referencia de regreso."),
            new WorkSpec("r.relief",1,"Obtener el calco","Copia las marcas visibles sin accionar el sello. El calco conserva la disposición que podrás comparar dentro."),
            new WorkSpec("r.drain",2,"Abrir la compuerta","Gira la válvula para levantar la piedra y bajar la savia del conducto. El drenaje permite escuchar la voz del fondo."),
            new WorkSpec("g.routeMark",5,"Fijar la referencia","La llamada cambia; la piedra permanece. Fija una referencia física antes de seguir hacia los susurros."),
            new WorkSpec("g.rock",5,"Marcar la roca hendida","Coloca la marca en la veta estable. Quedará visible incluso cuando la voz señale otro camino."),
            new WorkSpec("g.rill",5,"Marcar el cauce seco","Orienta la señal siguiendo las marcas que dejó el agua, en lugar de la cuesta que ofrece la voz."),
            new WorkSpec("g.hideout",3,"Deslizar la raíz del escondite","La frase descifrada indica qué cubierta aflojar. Desplázala para descubrir el registro protegido por las raíces."),
            new WorkSpec("p.resinSeal",4,"Sellar la muestra de resina","Aísla la resina examinada sin tocar la piel. Conserva una muestra cerrada para contrastarla con el vivero."),
            new WorkSpec("p.thresholdSurvey",2,"Comprobar el tiro de aire","Abre la corredera del acceso y observa el descenso del residuo. Esta comprobación no sustituye los conductos interiores."),
            new WorkSpec("p.sample",4,"Cerrar y recuperar la cápsula","Cierra el recipiente antes de levantar la muestra. No se concede otra dosis ni otro objeto por repetir la operación."),
            new WorkSpec("p.stabilize",4,"Estabilizar la cápsula","Los conductos ya aportan aire limpio. Ajusta la tapa para separar la condensación; después podrás decidir cómo usar la muestra."),
            new WorkSpec("s.routeMark",6,"Asegurar el anclaje","Examina el apoyo del umbral y asienta su cuña. Esta preparación conserva el paso sin alimentar los sellos."),
            new WorkSpec("s.memoryComparison",1,"Contrastar las dos inscripciones","Compara el calco del registro exterior con la inscripción del acceso. Conserva sus diferencias sin completar lo que falta."),
            new WorkSpec("s.drain",2,"Desviar el drenaje del altar","Levanta la compuerta del canal vacío. La savia debe dejar de alimentar el altar antes de copiar la inscripción."),
            new WorkSpec("s.altar",1,"Copiar la inscripción preservada","El drenaje ya está desviado. Obtén el calco de la línea expuesta sin reactivar el cuenco.")
        };
        readonly Dictionary<string,VeldrathQuestWorkView> workViews=new Dictionary<string,VeldrathQuestWorkView>();
        WorkSpec activeWork;VeldrathQuestNode workingNode;Coroutine workRoutine;
        public bool FieldWorkBusy=>activeWork!=null;
        public bool FieldWorkPending=>currentNode!=null&&WorkPending(currentNode);
        public IReadOnlyDictionary<string,VeldrathQuestWorkView> FieldWorkViews=>workViews;
        WorkSpec Spec(VeldrathQuestNode node)=>node==null?null:Array.Find(workSpecs,s=>s.Id==node.id);
        bool WorkPending(VeldrathQuestNode node)=>Spec(node)!=null&&!Session.VeldrathFact(node.eventId);
        void CreateFieldWork()
        {
            var art=Resources.Load<VeldrathQuestWorkArt>("VeldrathQuests/FieldWorkArt");if(art==null||art.Tablet==null||art.Stone==null||art.Brass==null||art.Wood==null||art.Plant==null)throw new InvalidOperationException("Existing authored field-work art is required.");
            StartCoroutine(LivingPlaces(art));
            foreach(var spec in workSpecs)
            {
                var node=Array.Find(Catalogue.nodes,n=>n.id==spec.Id);if(node==null||node.scene!=SceneCode)continue;
                var root=views[node.id];foreach(string name in new[]{"InscribedQuestStone","DryStoneLatch"}){var generic=root.transform.Find(name);if(generic!=null){generic.name="RetainedFieldWorkLegacyStone";generic.gameObject.SetActive(false);}}
                var seed=root.transform.Find("QuestDiscoverySeed");if(seed!=null)seed.gameObject.SetActive(false);
                var model=new GameObject("FieldWork_"+node.id);model.transform.SetParent(root.transform,false);var view=model.AddComponent<VeldrathQuestWorkView>();view.Reader=Canonical.Host.Actor.transform;view.Build(spec.Kind,art.Stone,art.Brass,art.Plant,art.Wood,art.Tablet);workViews.Add(node.id,view);view.SetProgress(Session.VeldrathFact(node.eventId)?1:0);
            }
        }
        readonly List<Transform> galleries=new List<Transform>();
        public static string HollowClaim(Transform place)=>place.name=="Gruta del helecho"?"veldrath:fern-hollow":"veldrath:slab-hollow";
        public IReadOnlyList<Transform> HollowWays=>galleries;
        Mesh crag;
        void BuildHollows(VeldrathQuestWorkArt art)
        {
            var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();
            if(ground==null||ground.RegionalSurface==null)return;
            // Two short walk-through shelters on existing terrain, no new scene or loading trigger.
            foreach(var seed in new[]{new Vector2(-52,34),new Vector2(94,87)})
            {
                for(int step=0;step<80;step++){
                    float theta=step*2.39996f;
                    var xz=seed+new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*Mathf.Sqrt(step)*3;
                    if(!ground.RegionalSurface.TrySample(xz,out var height))continue;
                    var guess=new Vector3(xz.x,height,xz.y);
                    if(!UnityEngine.AI.NavMesh.SamplePosition(guess,out var nav,2,UnityEngine.AI.NavMesh.AllAreas))continue;
                    var at=nav.position;
                    if(Physics.CheckBox(at+Vector3.up*2.6f,new Vector3(4.7f,1.9f,6),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))continue;
                    bool clear=true;
                    for(int k=-1;k<=1;k++){
                        var p=at+Vector3.right*1.4f*k;
                        if(UnityEngine.AI.NavMesh.Raycast(p,p+Vector3.forward*8,out _,UnityEngine.AI.NavMesh.AllAreas)||
                           UnityEngine.AI.NavMesh.Raycast(p,p-Vector3.forward*8,out _,UnityEngine.AI.NavMesh.AllAreas))clear=false;
                        foreach(int sign in new[]{-1,1})
                            if(!UnityEngine.AI.NavMesh.SamplePosition(p+Vector3.forward*sign*6,out var end,.65f,UnityEngine.AI.NavMesh.AllAreas)||Mathf.Abs(end.position.y-at.y)>.58f)clear=false;
                    }
                    if(!clear)continue;
                    var river=ground.RegionalSurface.RiverTerrain;
                    if(river!=null&&river.Nearest(new Vector2(at.x,at.z),out _,out var gap)&&gap<12)continue;
                    if(crag==null)crag=Rock();
                    var root=new GameObject(seed.x<0?"Gruta del helecho":"Paso de las losas").transform;
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,gameObject.scene);root.position=at;galleries.Add(root);
                    var rnd=new System.Random(seed.x<0?529:721);
                    float Rand()=> (float)rnd.NextDouble();
                    Transform Block(Vector3 offset,Vector3 size,Material mat,float tilt)
                    {
                        var block=new GameObject("Estrato");block.transform.SetParent(root,false);
                        block.transform.localPosition=offset;block.transform.localScale=size;
                        block.transform.localRotation=Quaternion.Euler(7*Rand(),9*Rand(),tilt);
                        block.AddComponent<MeshFilter>().sharedMesh=crag;block.AddComponent<MeshRenderer>().sharedMaterial=mat;
                        return block.transform;
                    }
                    foreach(int sign in new[]{-1,1})
                    {
                        var side=new GameObject("Muro erosionado");side.transform.SetParent(root,false);side.transform.localPosition=new Vector3(sign*3.42f,1.4f,0);
                        side.AddComponent<BoxCollider>().size=new Vector3(2.24f,4.6f,9.6f);
                        var wall=side.AddComponent<UnityEngine.AI.NavMeshObstacle>();wall.shape=UnityEngine.AI.NavMeshObstacleShape.Box;wall.size=new Vector3(2.28f,4.6f,9.6f);wall.carving=true;
                        for(int i=0;i<6;i++)
                        {
                            float z=-4.1f+1.64f*i,peak=4.4f+Rand()*1.4f;
                            Block(new Vector3(sign*3.55f,1.45f,z),new Vector3(3.25f,peak,2.98f),art.Stone,sign*(6+Rand()*7));
                            Block(new Vector3(sign*(seed.x<0?3.18f:3.5f),3.45f+.22f*Mathf.Cos(2*i+sign),z),new Vector3(seed.x<0?3.3f:2.96f,2.05f,2.9f),art.Stone,-sign*(seed.x<0?24:8));
                            Block(new Vector3(sign*2.32f,.19f,z),new Vector3(.7f+Rand(),1.14f,1.7f),art.Stone,sign*26);
                            for(int j=0;j<4;j++)Block(new Vector3(sign*(2.15f+Rand()*.24f),2.99f,z+Rand()),new Vector3(.07f,.52f+Rand()*1.25f,.11f),art.Stone,sign*Rand()*18);
                        }
                        for(int k=0;k<5;k++)
                            Block(new Vector3(sign*(1.15f+Rand()*.6f),-.09f,-6-k*1.25f),new Vector3(.66f,.3f,.96f),art.Stone,8);
                    }
                    for(int i=0;i<6;i++){
                        if(i==3)continue;
                        Block(new Vector3(0,4.46f,-4+i*1.6f),new Vector3(7.7f,2,2.94f),art.Stone,5*Rand()-2.5f);
                    }
                    for(int k=0;k<3;k++){
                        // Ribbed masonry in the gallery, hanging mineral teeth in the grotto.
                        foreach(int wall in new[]{-1,1}){
                            float depth=-3.2f+3.1f*k;
                            if(seed.x<0){
                                for(int j=0;j<5;j++){
                                    float h=.32f+.67f*Mathf.Abs(Mathf.Sin(3.5f*j+k+wall));
                                    Block(new Vector3(wall*(1.1f+j*.18f),3.62f-h*.5f,depth+j*.21f),new Vector3(.16f,h,.21f),art.Stone,wall*(j-4)*3);
                                }
                            }else{
                                Block(new Vector3(wall*1.91f,1.6f,depth),new Vector3(.48f,3.6f,.61f),art.Stone,0);
                                Block(new Vector3(wall*1.61f,2.97f,depth),new Vector3(1.2f,.32f,.8f),art.Brass,wall*-21);
                            }
                            var niche=new GameObject("Luz de veta");niche.transform.SetParent(root,false);
                            niche.transform.localPosition=new Vector3(wall*1.32f,1.55f,depth);
                            var vein=niche.AddComponent<Light>();vein.range=2.65f;vein.intensity=1.45f;
                            vein.color=seed.x<0?new Color(.21f,.83f,.66f):new Color(1,.54f,.19f);
                        }
                        float x=1.76f-k*1.68f;
                        Block(new Vector3(x,-.11f,-5),new Vector3(1.65f,.27f,1.14f),art.Stone,0);
                        if(k==1||seed.x<0)continue;
                        for(int j=0;j<4;j++)Block(new Vector3(x,j*.62f+.2f,-5),new Vector3(.78f,.83f,.87f),art.Stone,j-1);
                        Block(new Vector3(x,2.62f,-5),new Vector3(1.08f,.35f,1.02f),art.Brass,4);
                    }
                    var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");
                    void Grow(string id,Vector3 where,float size,float turn)
                    {
                        var entry=library?.Find(id);
                        if(entry==null||entry.Prefab==null)return;
                        var twig=Instantiate(entry.Prefab,root,false);
                        twig.transform.localPosition=where;twig.transform.localRotation=Quaternion.Euler(0,turn,0);
                        foreach(var col in twig.GetComponentsInChildren<Collider>())col.enabled=false;
                        var meshes=twig.GetComponentsInChildren<Renderer>();
                        if(meshes.Length==0)return;
                        Bounds Extent(){var box=meshes[0].bounds;foreach(var r in meshes)box.Encapsulate(r.bounds);return box;}
                        var range=Extent().size;
                        twig.transform.localScale*=size/Mathf.Max(.01f,range.x,range.y,range.z);
                        var extent=Extent();
                        twig.transform.position+=at+where-new Vector3(extent.center.x,extent.min.y,extent.center.z);
                    }
                    bool fern=seed.x<0;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Grow(fern?"TwistedTree":"DryTree",new Vector3(sign*4.2f,-.81f,sign*2),fern?10.4f:8,34*sign);
                        Grow(fern?"ExposedRoots":"FallenLog",new Vector3(sign*3.65f,-.5f,-5.4f),4.5f,sign*25);
                        for(int j=0;j<13;j++){
                            float x=sign*(2.4f+Rand()*2.4f),z=-5.1f-Rand()*2.8f;
                            var worldXZ=new Vector2(at.x+x,at.z+z);
                            float y=ground.RegionalSurface.TrySample(worldXZ,out var landHeight)?landHeight-at.y:0;
                            Grow(j%4==0?(fern?"VioletBuds":"Mushrooms"):fern?"WitheredFern":"DryGrass",new Vector3(x,y-.14f,z),1+Rand()*1.45f,Rand()*360);
                        }
                        for(int j=0;j<6;j++){
                            float x=sign*(1.9f+Rand()*1.6f);
                            Grow(fern?"DarkShrub":"DryGrassB",new Vector3(x,4.04f,-4.35f+j*1.44f),1.5f+Rand()*1.4f,45*j);
                            if(fern)Grow("ExposedRoots",new Vector3(sign*2.1f,-.42f,j*1.6f-4),1.95f,Rand()*360);
                        }
                        for(int j=0;j<4;j++){
                            Block(new Vector3(sign*(5.13f+j*.54f),.54f,-1.4f+j),new Vector3(3.3f,5.2f-j*.76f,7),art.Stone,sign*(24+Rand()*18));
                        }
                    }
                    for(int i=0;i<16;i++)
                    {
                        float x=(i%2==0?-1:1)*(2.1f+Rand()*2.25f);
                        Grow(fern?"Broadleaf":"DryGrass",new Vector3(x,3.28f+Rand()*.62f,-5.05f),.8f+Rand()*.85f,Rand()*360);
                    }
                    if(fern){
                        Grow("TwistedTree",new Vector3(-1.1f,3.88f,-1),8.4f,64);
                        Grow("ExposedRoots",new Vector3(0,3.36f,-4.2f),6.8f,15);
                    }else{
                        for(int j=0;j<5;j++)Block(new Vector3(0,3.15f+j*.46f,-5),new Vector3(5.45f-j*.83f,.77f,1.75f),j==2?art.Brass:art.Stone,0);
                        for(int j=0;j<3;j++)Block(new Vector3(-3.5f+j*3.35f,5.1f,-2),new Vector3(1.6f,3.8f+Rand()*1.5f,2.4f),art.Stone,12-j*8);
                    }
                    var glow=new GameObject("Luz de la grieta");glow.transform.SetParent(root,false);glow.transform.localPosition=new Vector3(0,2,0);
                    var light=glow.AddComponent<Light>();light.range=7;light.intensity=3.5f;light.color=seed.x<0?new Color(.34f,1,.73f):new Color(1,.62f,.25f);
                    break;
                }
            }
        }
        static Mesh Rock()
        {
            var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();
            Vector3 Corner(int row,int j){
                float t=j*Mathf.PI*.25f+.1f*row;
                float r=(row==1?.58f:.45f)+.057f*Mathf.Sin(j*13+row);
                return new Vector3(Mathf.Cos(t)*r,(row-1)*.5f+.04f*Mathf.Cos(j*2+row),Mathf.Sin(t)*r);}
            void Tri(Vector3 a,Vector3 b,Vector3 c){
                int n=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);uv.Add(Vector2.zero);uv.Add(Vector2.up);uv.Add(Vector2.one);}
            for(int i=0;i<8;i++){
                int next=(i+1)%8;
                for(int h=0;h<2;h++){
                    Tri(Corner(h,i),Corner(h+1,i),Corner(h,next));
                    Tri(Corner(h,next),Corner(h+1,i),Corner(h+1,next));}
                Tri(Vector3.up*.51f,Corner(2,next),Corner(2,i));Tri(Vector3.down*.51f,Corner(0,i),Corner(0,next));}
            var mesh=new Mesh{name="Piedra hendida"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();return mesh;
        }

        sealed class Forage
        {
            public readonly string Key,Name,Material,Product,Story;
            public readonly Vector2 Seed;
            public readonly int Amount;
            public Transform Root,Cluster;
            public string Reward=>Key+":delivery";
            public readonly string Boss;public readonly int Level;
            public string Victory=>Key+":victory";
            public Forage(string id,string name,int x,int z,string material,int amount,string product,string story,string boss=null,int level=0)
            {
                Key="veldrath:trade:"+id;Name=name;Seed=new Vector2(x,z);Material="material."+material;
                Amount=amount;Product=product;Story=story;Boss=boss;Level=level;
            }
        }
        readonly Forage[] sites={
            new Forage("garden","Vergel violeta",-69,48,"plant",6,"gear.gloves","Las espinas atraviesan los vendajes de los recolectores. Trenzá los tallos tiernos para proteger las manos."),
            new Forage("quarry","Cantera muda",194,68,"ore",6,"gear.signet","Los canteros reconocían a sus compañeros por la marca de un anillo. Recuperá su sello en la piedra."),
            new Forage("oak","Roble herido",-31,239,"region.1",8,"gear.heart","La savia cristaliza antes de tocar el suelo. Encerrá una gota en un amuleto para conservar el latido del árbol."),
            new Forage("trail","Senda de las zarzas",48,-48,"plant",5,"gear.boots","Los arrieros perdieron la senda durante la última tormenta. Cosé unas botas con fibras del matorral y refuerzos de la cantera."),
            new Forage("vein","Filón del eco",392,134,"ore",5,"gear.echo","El mineral vibra cerca de la savia del roble. Combiná ambos en un anillo que guarde el eco del bosque."),
            new Forage("apiary","Colmenar silente",116,108,"plant",4,"gear.helm","La miel tiene gusto a hierro. Recuperá la fibra de las colmenas y protegé la cabeza de los apicultores."),
            new Forage("kiln","Horno hundido",125,299,"ore",4,"gear.greaves","Quedaron placas bajo las cenizas. Recogé mineral para reforzar las calzas del turno de noche."),
            new Forage("spring","Manantial de ámbar",285,212,"region.1",3,"relic.bud","La savia endurecida guarda una semilla. Combiná su ámbar con mineral y plantas en la mesa."),
            new Forage("watch","Puesto del cordel",465,283,"plant",4,"gear.boots","La patrulla dejó las botas en el barro. Recogé sus fibras para devolverles el paso."),
            new Forage("bell","Campana partida",516,442,"ore",4,"gear.echo","El tañido sigue bajo tierra. Recuperá las esquirlas de la campana y llevá su eco en un anillo."),
            new Forage("fang","Cubil de ceniza",72,157,"plant",3,"lobo-corrupto","El depredador siguió el olor de las colmenas hasta su cubil.","Colmillo de hollín",3),
            new Forage("thorn","Desfiladero de espinas",49,337,"ore",3,"acechador-raices","Algo arrastra las herramientas del horno por las raíces.","El Desollarramas",5),
            new Forage("shield","Bastión del alcor",309,303,"region.1",2,"guardian-corteza","Un centinela petrificado bloquea el camino del manantial.","Coraza de ámbar",6),
            new Forage("ash","Círculo de bruma",429,349,"plant",3,"druida-marchito","El guardián de la niebla conoce la suerte de los exploradores.","El Tejedor de bruma",8),
            new Forage("husk","Fosa del repique",573,496,"region.1",3,"bestia-savia","La criatura que quebró la campana todavía responde a su llamada.","La Quebrantacampanas",10)
        };
        public IEnumerable<(Vector2 point,string name)> HarvestedSites()
        {
            foreach(var site in sites)if(site.Root!=null&&Session.HasClaimed(site.Key))
                yield return (new Vector2(site.Root.position.x,site.Root.position.z),site.Name);
        }
        public IEnumerable<(Vector2 point,string name,char symbol,string info)> TradeMap()
        {
            for(int n=0;n<sites.Length;n++){
                var site=sites[n];if(site.Root==null)continue;
                bool hunt=site.Boss!=null,taken=Session.HasClaimed(site.Key);
                if(hunt&&!Session.HasClaimed(sites[n-5].Key)&&!taken)continue;
                string stage=taken?(Session.HasClaimed(site.Reward)?"Completado":"Volvé al taller"):
                    hunt?(Session.HasClaimed(site.Victory)?"Recogé el botín":site.Boss+" · Nv. "+site.Level):"Recolectá en el paraje";
                yield return (new Vector2(site.Root.position.x,site.Root.position.z),site.Name,
                    taken?'F':hunt?'B':site.Material=="material.ore"?'O':site.Material=="material.plant"?'P':'R',
                    stage+"\n"+ItemCatalogue.Get(site.Material).Name+" ×"+site.Amount+"\n"+(hunt?site.Story:ItemCatalogue.Get(site.Product).Name));
            }
        }
        string SitePrompt(Forage site)
        {
            if(site.Boss==null)return "Recolectar · "+site.Name;
            int index=Array.IndexOf(sites,site);
            if(!Session.HasClaimed(sites[index-5].Key))return "Buscar pistas · "+sites[index-5].Name;
            return Session.HasClaimed(site.Victory)?"Recoger botín":"Desafiar · "+site.Boss+" · Nv. "+site.Level;
        }
        public Vector3? GatheringPoint(int index)=>sites[index].Root?.position;
        void BuildGatheringSites(VeldrathQuestWorkArt art)
        {
            var ground=UnityEngine.Object.FindAnyObjectByType<VeldrathGround>();
            if(ground==null||ground.RegionalSurface==null)return;
            var library=Resources.Load<VeldrathVegetationLibrary>("VeldrathVegetationLibrary");
            if(crag==null)crag=Rock();
            for(int i=0;i<sites.Length;i++)
            {
                var site=sites[i];
                for(int k=0;k<240;k++)
                {
                    float angle=k*2.39996f;
                    Vector2 xz=site.Seed+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*Mathf.Sqrt(k)*2;
                    if(!ground.RegionalSurface.TrySample(xz,out var h))continue;
                    if(!UnityEngine.AI.NavMesh.SamplePosition(new Vector3(xz.x,h,xz.y),out var hit,1,UnityEngine.AI.NavMesh.AllAreas))continue;
                    var at=hit.position;
                    if(Physics.CheckBox(at+Vector3.up*1.7f,new Vector3(2,1.15f,2),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))continue;
                    var river=ground.RegionalSurface.RiverTerrain;
                    if(river!=null&&river.Nearest(xz,out _,out float gap)&&gap<6)continue;
                    if(galleries.Exists(t=>(t.position-at).sqrMagnitude<144))continue;
                    bool blocked=false;
                    foreach(var pos in positions.Values)if((pos-at).sqrMagnitude<64){blocked=true;break;}
                    if(blocked)continue;
                    for(int n=-1;n<=1;n++){
                        if(!UnityEngine.AI.NavMesh.SamplePosition(at+new Vector3(n*1.6f,0,1.2f),out var edge,.65f,UnityEngine.AI.NavMesh.AllAreas)||Mathf.Abs(edge.position.y-at.y)>.38f)blocked=true;
                    }
                    if(blocked)continue;
                    var root=site.Root=new GameObject(site.Name).transform;
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,gameObject.scene);
                    root.position=at;
                    site.Cluster=new GameObject("Cosecha").transform;site.Cluster.SetParent(root,false);
                    void Grow(string id,float x,float z,float size,float yaw,bool harvest=false)
                    {
                        var asset=library?.Find(id);
                        if(asset==null||asset.Prefab==null)return;
                        var t=Instantiate(asset.Prefab,harvest?site.Cluster:root,false).transform;
                        foreach(var c in t.GetComponentsInChildren<Collider>())c.enabled=false;
                        t.localRotation=Quaternion.Euler(0,yaw,0);
                        var renderers=t.GetComponentsInChildren<Renderer>();if(renderers.Length==0)return;
                        Bounds BoundsOf(){var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;}
                        var extent=BoundsOf().size;t.localScale*=size/Mathf.Max(.01f,extent.x,extent.y,extent.z);
                        var box=BoundsOf();var p=at+new Vector3(x,0,z);
                        if(ground.RegionalSurface.TrySample(new Vector2(p.x,p.z),out var floor))p.y=floor;
                        t.position+=p-Vector3.up*.08f-new Vector3(box.center.x,box.min.y,box.center.z);
                    }
                    bool ore=site.Material=="material.ore";
                    Grow(new[]{"FallenLog","DryTree","TwistedTree","ForestThicket","WitheredTree","Broadleaf","FallenLog","TwistedTreeB","DryTreeB","WitheredTree","TwistedTree","ForestThicket","DryTreeB","TwistedTreeB","WitheredTree"}[i],.8f,2.4f,i==2?8:4,37*i);
                    Grow("ExposedRoots",-1,1.4f,2.8f,78);
                    for(int j=0;j<12;j++){
                        float a=j*2.4f,x=Mathf.Sin(a),z=Mathf.Cos(a);
                        Grow(i==0?"VioletBuds":i==3?"DarkShrub":"WitheredFern",x*1.9f,1+z*1.3f,1.1f+.25f*z,30*j);
                        if(ore||site.Material=="material.region.1"){
                            bool gold=j%2==0;
                            var stone=new GameObject(gold?"Veta":"Roca");stone.transform.SetParent(gold?site.Cluster:root,false);
                            stone.transform.localPosition=new Vector3(x*(gold?.6f:1.15f),.17f,1+z*.53f);
                            stone.transform.localScale=gold?new Vector3(.24f,.85f+.4f*x,.26f):new Vector3(1.4f,1+z*.46f,1.3f);
                            stone.transform.localRotation=Quaternion.Euler(5,30*j,30*x);
                            stone.AddComponent<MeshFilter>().sharedMesh=crag;stone.AddComponent<MeshRenderer>().sharedMaterial=gold?art.Brass:art.Stone;
                        }else if(j%2==0)Grow("HarvestPlant",x*.72f,.45f+z*.6f,1.36f,j*20,true);
                    }
                    // Leave the southern approach clear. The outer growth follows the local slope.
                    void Outcrop(float x,float z,float w,float h,float tilt,Material material)
                    {
                        var pos=at+new Vector3(x,0,z);
                        if(!ground.RegionalSurface.TrySample(new Vector2(pos.x,pos.z),out var floor))return;
                        var t=new GameObject("Afloramiento").transform;t.SetParent(root,false);
                        t.position=new Vector3(pos.x,floor+h*.28f,pos.z);
                        t.localRotation=Quaternion.Euler(0,x*29,tilt);
                        t.localScale=new Vector3(w,h,w*.77f);
                        t.gameObject.AddComponent<MeshFilter>().sharedMesh=crag;
                        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
                    }
                    for(int j=0;j<23;j++){
                        float a=2.52f*Mathf.Sin(j*1.87f),r=2.15f+1.68f*Mathf.Abs(Mathf.Sin(j*2.23f));
                        float x=Mathf.Sin(a)*r,z=1.2f+Mathf.Cos(a)*r;
                        Grow(j%3==0?"DryLeaves":"DarkGrass",x,z,1.45f+.42f*Mathf.Cos(j),j*41);
                        if(!ore)Grow(i==0?"FlowerGroup":i==2?"Mushrooms":"VioletBuds",x,z,1.3f+.52f*Mathf.Sin(j),j*23);
                    }
                    if(site.Boss!=null){
                        Grow("CorruptedPlant",-2.1f,1.8f,2.3f,34*i);
                        Grow("CorruptedPlant",2.1f,1.8f,2.3f,-34*i);
                    }
                    if(ore||site.Boss!=null){
                        for(int j=0;j<9;j++){
                            float x=(j-4)*.92f;
                            float peakHeight=site.Boss!=null?1.2f+(j%2)*2.1f+.4f*Mathf.Sin(i+j):i==1?1.1f+2.1f*Mathf.Abs(Mathf.Cos(j*.57f)):4.4f-.75f*Mathf.Abs(x);
                            Outcrop(x,3.6f-.14f*x*x,2.2f,peakHeight,x*6,art.Stone);
                            Outcrop(x,2.75f-.14f*x*x,.19f,peakHeight*.93f,x*6,art.Brass);
                        }
                        Grow(i==1?"FallenLog":"ExposedRoots",-2.5f,.7f,3.6f,38);
                    }
                    else if(i==0){
                        Grow("TwistedTree",-3,3,7.2f,42);
                        Grow("Broadleaf",2.3f,1,3.2f,28);
                        Grow("VioletBuds",-1.9f,1,2.9f,93);
                    }
                    else if(i==2){
                        Grow("ExposedRoots",0,2,6.1f,27);
                        Grow("Vines",1.4f,2,2.6f,143);
                    }
                    else{
                        Grow("FallenLog",-2.6f,1,4.3f,51);
                        Grow("ForestThicket",2.7f,2,3.5f,125);
                    }
                    var glow=new GameObject("Resplandor").transform;
                    glow.SetParent(site.Cluster,false);glow.localPosition=new Vector3(0,.9f,.6f);
                    var light=glow.gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=4;light.intensity=1.45f;
                    light.color=site.Boss!=null?new Color(.99f,.18f,.13f):ore?new Color(.98f,.54f,.18f):new Color(.50f,.86f,.64f);
                    site.Cluster.localPosition=Vector3.up*.12f;
                    site.Cluster.gameObject.SetActive(!Session.HasClaimed(site.Key));
                    break;
                }
            }
        }
        Forage NearbySite()
        {
            if(SceneCode!="outside"||!Usable)return null;
            var player=Canonical.Host.Actor.transform.position;
            foreach(var site in sites){
                if(site.Root==null||(site.Root.position-player).sqrMagnitude>7.84f||Session.HasClaimed(site.Key))continue;
                if(!Physics.Linecast(player+Vector3.up,site.Root.position+Vector3.up,Canonical.Host.Arena.Player.Settings.GroundLayers,QueryTriggerInteraction.Ignore))return site;
            }
            return null;
        }
        bool Gather()
        {
            var site=NearbySite();if(site==null)return false;
            if(site.Boss!=null&&!Session.HasClaimed(site.Victory)){
                int n=Array.IndexOf(sites,site);
                if(!Session.HasClaimed(sites[n-5].Key))Canonical.World.SetNotice(SitePrompt(site));
                else if(Canonical.StartHunt(n-10,site.Product,site.Boss,site.Level,site.Victory,site.Root.position))site.Cluster.gameObject.SetActive(false);
                else Canonical.World.SetNotice("No hay espacio libre para el desafío.");
                return true;
            }
        if(!Session.Claim(site.Key,0,new[]{new ItemStack(site.Material,site.Amount)})){
                Canonical.World.SetNotice("Hacé espacio en la mochila para recoger los materiales.");return true;
            }
            site.Cluster.gameObject.SetActive(false);
            int index=Array.IndexOf(sites,site);
            string tip=index>=5&&index<10?"Rastro · "+sites[index+5].Name:"Diario / Oficios";
            Canonical.World.SetNotice(site.Name+" · +"+site.Amount+" "+ItemCatalogue.Get(site.Material).Name+" · "+tip);
            return true;
        }
        void CheckTrades()
        {
            // Claims survive loading a pre-trophy victory and cannot be repeated after crafting.
            for(int k=10;k<15;k++){
                var entry=sites[k];
                if(Session.HasClaimed(entry.Victory)&&!Session.HasClaimed(entry.Key+":relic"))
                    Session.Claim(entry.Key+":relic",0,new[]{new ItemStack("trophy."+ForestSmith.Parts[k],1)});
            }
            foreach(var site in sites){
                if(site.Root==null)continue;
                bool taken=Session.HasClaimed(site.Key);
                bool display=!taken&&(site.Boss==null||Canonical.ActiveRegionalEncounter<0);
                if(site.Cluster.gameObject.activeSelf!=display)site.Cluster.gameObject.SetActive(display);
                if(!taken||Session.HasClaimed(site.Reward))continue;
                if(site.Boss==null&&!Session.HasCrafted(site.Product)&&Session.Count(site.Product)==0)continue;
                if(Session.Claim(site.Reward,0,new[]{new ItemStack("material.coins",12)})){
                    Canonical.World.SetNotice(site.Name+" · Encargo completo · +12 monedas");
                    break;
                }
            }
        }
        void DiscoverHollows()
        {
            if(Canonical.Host.Panel.IsOpen||!Canonical.Host.Arena.PlayerVitals.Alive)return;
            foreach(var place in galleries){
                Vector3 relative=place.InverseTransformPoint(Canonical.Host.Actor.transform.position);
                if(Mathf.Abs(relative.x)>1.7f||Mathf.Abs(relative.z)>1.9f||Mathf.Abs(relative.y)>1)continue;
                string key=HollowClaim(place);
                if(!Session.HasClaimed(key)&&Session.Claim(key,10,new[]{new ItemStack("material.coins",3)}))
                    Canonical.World.SetNotice(place.name+" · Encontraste 3 monedas");
            }
        }
        // Pair observations already present in the journal. Each pair pays once through the campaign ledger.
        static readonly string[] TraceStart={"r.rope","g.hollow","p.duct","s.hiddenA"};
        static readonly string[] TraceEnd={"r.compass","g.hideout","p.secretGrave","s.hiddenB"};
        static readonly string[] TraceNews={"—La brújula era de los nuestros. Ahora sabemos dónde buscarlos.","—¿Oís ese silbido? Viene del escondite bajo las raíces.","—Dejá flores junto al conducto. Hay una tumba al otro lado.","—Anoche dos voces cantaron juntas en el santuario."};
        IEnumerator LivingPlaces(VeldrathQuestWorkArt art)
        {
            yield return null;
            if(!Ready)yield break;
            var rest=new WaitForSeconds(.45f);
            var a=TraceStart;
            var b=TraceEnd;
            string[] clues={"La cuerda se pierde junto a una brújula.","El aire atraviesa las raíces. Buscá el escondite.","Seguí el conducto hasta la tumba oculta.","Hay otra memoria al otro lado del santuario."};
            if(SceneCode!="outside")
            {
                int index=SceneCode=="d0"?0:SceneCode=="d1"?1:SceneCode=="d2"?2:3;
                if(!positions.TryGetValue(b[index],out var site))yield break;
                string key="veldrath:echo-pair:"+index;
                bool told=false;
                while(Canonical!=null&&Ready&&!Session.HasClaimed(key))
                {
                    yield return rest;
                    if(Canonical==null||!Ready||Canonical.Host.Panel.IsOpen||!Canonical.Host.Arena.PlayerVitals.Alive)continue;
                    bool first=Session.VeldrathFact(a[index]),second=Session.VeldrathFact(b[index]);
                    if(first!=second&&!told){told=true;Canonical.World.SetNotice(first?clues[index]:"Hay otra huella en esta zona. Buscá el origen del rastro.");}
                    if(first&&second&&Session.Claim(key,12,Array.Empty<ItemStack>()))
                        Canonical.World.SetNotice("Dos huellas, una historia · Investigación completada");
                }
                yield break;
            }
            BuildHollows(art);BuildGatheringSites(art);
            var services=UnityEngine.Object.FindObjectsByType<Edrath.Phase6.InventoryWorldSource>();
            var lamps=new List<Light>();
            foreach(var src in services)
            {
                if(src.gameObject.scene!=gameObject.scene||src.Kind!=Edrath.Phase6.ResourceSourceKind.Merchant)continue;
                var lantern=new GameObject("Lumbre de la ruta");lantern.transform.SetParent(src.transform,false);
                lantern.transform.position=src.transform.position+Vector3.up*2;
                var light=lantern.AddComponent<Light>();light.range=5;light.intensity=0;light.color=new Color(1,.58f,.19f);lamps.Add(light);
                var birds=new GameObject("Vencejos");birds.transform.SetParent(lantern.transform,false);
                for(int i=0;i<4;i++){
                    var bird=new GameObject("Vencejo");bird.transform.SetParent(birds.transform,false);
                    var line=bird.AddComponent<LineRenderer>();line.sharedMaterial=Canonical.Host.Arena.TelegraphMaterial;
                    line.positionCount=5;line.useWorldSpace=false;line.startColor=line.endColor=new Color(.12f,.11f,.09f,1);
                    line.widthCurve=new AnimationCurve(new Keyframe(0,.009f),new Keyframe(.5f,.085f),new Keyframe(1,.009f));
                    StartCoroutine(Flight(line,i));}
            }
            float speak=Time.time+8;
            var town=UnityEngine.Object.FindObjectsByType<UrbanLifeDirector>();
            while(Canonical!=null&&Ready)
            {
                yield return rest;
                if(Canonical==null||!Ready)yield break;
                DiscoverHollows();
                if(!Canonical.Host.Panel.IsOpen&&Canonical.Host.Arena.PlayerVitals.Alive)CheckTrades();
                int paths=(Session.VeldrathFact("r.routeMarked")?1:0)+(Session.VeldrathFact("g.routeMarked")?1:0)+(Session.VeldrathFact("p.resinSealed")?1:0)+(Session.VeldrathFact("s.anchorSecured")?1:0);
                int news=-1;
                for(int n=0;n<4;n++)if(Session.HasClaimed("veldrath:echo-pair:"+n))news=n;
                foreach(var lamp in lamps)if(lamp!=null){
                    lamp.intensity=.42f+paths*.53f+(news<0?0:.42f);
                    if(news>=0)lamp.color=Color.Lerp(new Color(1,.58f,.19f),new Color(.45f,1,.76f),.45f);
                }
                if(Time.time<speak||Canonical.Host.Panel.IsOpen||Canonical.Host.Arena.State==ArenaState.Fighting||NearestNode()!=null)continue;
                foreach(var district in town)
                {
                    if(district==null||!district.Ready)continue;
                    foreach(var npc in district.Residents)
                    {
                        if(npc==null||npc.Activity!=UrbanActivity.Conversing||(npc.transform.position-Canonical.Host.Actor.transform.position).sqrMagnitude>20)continue;
                        Canonical.World.SetNotice(news>=0&&((int)(Time.time/55)%2==0||paths==0)?TraceNews[news]:paths==0?"—¿Viste cómo cerraron el sendero las raíces?":paths<3?"—Volvieron las luces. Ya podemos seguir las marcas.":"—Encendé el farol. Todavía falta gente por volver.");
                        speak=Time.time+55;break;
                    }
                    if(speak>Time.time)break;
                }
            }
        }
        IEnumerator Flight(LineRenderer bird,int i)
        {
            while(bird!=null)
            {
                bird.enabled=!EdrathUiTheme.ReducedMotion&&EdrathOptionsSettings.Choice("ForestEffects",3)<2;
                float t=Time.time+i*.73f,angle=t*.63f;
                bird.transform.localPosition=new Vector3(Mathf.Sin(angle)*(5+i),4+i*.54f+.44f*Mathf.Sin(t),Mathf.Cos(angle)*5);
                bird.transform.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg+90,0);
                float beat=.19f*Mathf.Sin(t*16);
                bird.SetPosition(0,new Vector3(-.39f,beat,-.15f));bird.SetPosition(1,new Vector3(-.17f,.08f+beat*.35f,0));
                bird.SetPosition(2,Vector3.zero);bird.SetPosition(3,new Vector3(.17f,.08f+beat*.35f,0));bird.SetPosition(4,new Vector3(.39f,beat,-.15f));
                yield return null;
            }
        }
        void RefreshFieldWork()
        {foreach(var pair in workViews){var node=Array.Find(Catalogue.nodes,n=>n.id==pair.Key);if(workingNode!=node)pair.Value.SetProgress(Session.VeldrathFact(node.eventId)?1:0);}}
        void ShowFieldWork(VeldrathQuestNode node)
        {
            if(!WorkPending(node))return;var spec=Spec(node);SetBodyText(spec.Instruction+"\n\nAcércate al mecanismo y confirma la operación. Puedes interrumpirla; sólo se registra cuando termina.");
            foreach(var button in optionButtons)button.gameObject.SetActive(false);var action=optionButtons[0];action.gameObject.SetActive(true);action.GetComponentInChildren<UnityEngine.UI.Text>().text=spec.Verb;action.interactable=!FieldWorkBusy;EdrathPanelStyle.Button(action,false,null,true);
            if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(action.gameObject);
        }
        bool BeginFieldWork()
        {
            var node=currentNode;if(FieldWorkBusy||node==null||!WorkPending(node)||!NodeAvailable(node)||!NearNode(node)||!QuestContextOpen||!Canonical.Host.Arena.PlayerVitals.Alive||Time.timeScale<=0)return false;
            activeWork=Spec(node);workingNode=node;Canonical.Host.Panel.Close();Canonical.World.SetNotice(activeWork.Verb+"…");workRoutine=StartCoroutine(PerformFieldWork(node));return true;
        }
        IEnumerator PerformFieldWork(VeldrathQuestNode node)
        {
            var view=workViews[node.id];bool completed=false;float elapsed=0;long revision=Session.RestoreRevision;
            try
            {
                while(elapsed<.85f)
                {
                    if(!WorkConditionsMet(node,revision))yield break;
                    elapsed+=Time.deltaTime;view.SetProgress(elapsed/.85f);yield return null;
                }
                while(Time.timeScale<=0){if(!WorkConditionsMet(node,revision))yield break;yield return null;}
                if(!WorkConditionsMet(node,revision))yield break;
                completed=Session.RecordVeldrathFact(node.eventId)||Session.VeldrathFact(node.eventId);view.SetProgress(completed?1:0);Canonical.World.SetNotice(completed?"Operación completada · "+node.label:"La operación no pudo registrarse. Puedes reintentarlo.");ResolveQuests();RefreshQuestContent();
            }
            finally{if(view!=null)view.SetProgress(boundSession!=null&&boundSession.VeldrathFact(node.eventId)?1:0);activeWork=null;workingNode=null;workRoutine=null;}
        }
        bool WorkConditionsMet(VeldrathQuestNode node,long revision)=>Session.RestoreRevision==revision&&NodeAvailable(node)&&Canonical.Host.Arena.PlayerVitals.Alive&&NearNode(node)&&!Canonical.Host.Panel.IsOpen&&Canonical.Host.Arena.State!=ArenaState.Fighting&&!Canonical.Host.Arena.Player.GetComponent<CharacterActions>().Busy;
        void CancelFieldWork()
        {
            var node=workingNode;if(workRoutine!=null)StopCoroutine(workRoutine);
            // Unity stopping an iterator does not guarantee that its finally has run
            // before the damage callback returns. Restore the authoritative pose here.
            if(node!=null&&workViews.TryGetValue(node.id,out var view)&&view!=null)view.SetProgress(boundSession!=null&&boundSession.VeldrathFact(node.eventId)?1:0);
            workRoutine=null;activeWork=null;workingNode=null;
        }
    }
}
