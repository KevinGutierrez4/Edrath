using UnityEngine;
namespace Edrath.Enemies
{
    // Reviewed choreography promoted to runtime. Shape output and hit volumes share one evaluation.
    public sealed partial class EnemyRepertoireChoreography
    {
        void Burst(Vector3 at,float p,Color color,float radius=1)
        {
            if(p<0||p>1)return;
            for(int i=0;i<10;i++)
            {var dir=Quaternion.Euler(0,i*36,0)*Vector3.right;Spike(at+Vector3.up*.3f+dir*p*radius,dir,.25f*(1-p)+.05f,.09f,color);}
        }
        void Blade(Vector3 from,Vector3 to,Color color,float width=.16f)
        {Segment(from,to,width,color);Spike(to,(to-from).normalized,.45f,width,color);}
        void Slash(Vector3 at,float length,float angle,Color color)
        {
            Vector3 d=Quaternion.Euler(0,angle,0)*Vector3.right;
            Blade(at+Vector3.up*.85f,at+Vector3.up*.85f+d*length,color);
            for(int i=0;i<7;i++){var prev=Quaternion.Euler(0,angle-i*4,0)*Vector3.right;Segment(at+Vector3.up*.85f+prev*length*.7f,at+Vector3.up*.85f+prev*length,.025f,color);}
            Contact(at+d*length*.7f,1.3f);
        }
        void Ball(Vector3 at,float radius,Color color){Put(PrimitiveType.Sphere,at,Vector3.one*radius*2,color);Contact(at,radius+.3f);}
        void WarningDisk(Vector3 at,float radius){Ring(at+Vector3.up*.045f,radius,0,warningColor,0);}
        void Root(Vector3 from,Vector3 to,float growth,float thickness,Color tip)
        {
            var wood=new Color(.29f,.21f,.12f);var delta=to-from;var side=Vector3.Cross(delta.normalized,Vector3.up);Vector3 last=from;
            for(int i=1;i<=9;i++){float t=i/9f;if(t>growth+.02f)break;var next=Vector3.Lerp(from,to,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.4f+side*Mathf.Sin(t*9)*.16f;Segment(last,next,thickness*(1-t*.7f),wood);if(i%3==0)Spike(next,side*(i%2==0?1:-1)+Vector3.up,.45f,.2f,tip);last=next;}
        }
        void Anchor(Vector3 at,float angle)
        {
            var rotation=Quaternion.Euler(0,angle,0);var up=Vector3.up;var side=rotation*Vector3.forward;var steel=new Color(.45f,.58f,.65f);
            Segment(at,at+up*1.25f,.09f,steel);Segment(at+up*.9f-side*.3f,at+up*.9f+side*.3f,.075f,steel);
            for(int s=-1;s<=1;s+=2){Segment(at,at+side*s*.5f+up*.2f,.08f,steel);Spike(at+side*s*.5f+up*.2f,up-side*s*.5f,.45f,.18f,steel);}
            Ring(at+up*1.3f,.16f,0,steel,0);
        }
        void Chain(Vector3 a,Vector3 b){for(int i=0;i<8;i++){var at=Vector3.Lerp(a,b,i/7f);Segment(at,at+Vector3.up*.14f,.025f,new Color(.4f,.47f,.49f));Segment(at,at+(b-a).normalized*.17f,.025f,new Color(.4f,.47f,.49f));}}
        void LineContact(Vector3 a,Vector3 b,float width)
        {for(int i=0;i<=12;i++)Contact(Vector3.Lerp(a,b,i/12f),width);}
        void Shot(Vector3 from,Vector3 to,float t,float begin,float end,Color color,float size=.25f,float arc=0,bool pointed=false)
        {
            float q=Step(t,begin,end);
            if(q<1){var at=Vector3.Lerp(from,to,q)+Vector3.up*Mathf.Sin(q*Mathf.PI)*arc;if(pointed)Spike(at,(to-from).normalized,.7f,size,color);else Put(PrimitiveType.Sphere,at,Vector3.one*size*2,color);if(q>0)Contact(at,size+.4f);}
            else if(t<end+.12f)Burst(to,Step(t,end,end+.12f),color,.9f);
        }
        void Sweep(Vector3 pivot,float reach,float t,float begin,float end,float fromAngle,float toAngle,Color color,float height=.8f)
        {
            float q=Step(t,begin,end);var tip=pivot+Quaternion.Euler(0,Mathf.Lerp(fromAngle,toAngle,q),0)*Vector3.right*reach;
            Blade(pivot+Vector3.up*height,tip+Vector3.up*height,color,.13f);
            if(q>0&&q<1)LineContact(pivot+Vector3.up*height,tip+Vector3.up*height,.55f);
        }
        void Falling(Vector3 at,float t,float begin,float end,Color color,float size=.25f)
        {
            float q=Step(t,begin,end);if(q==0)WarningDisk(at,size*2+.3f);
            if(q>0&&q<1){Spike(at+Vector3.up*(4*(1-q)),Vector3.down,1.2f,size,color);if(q>.8f)Contact(at,size+.7f);}
            if(t>=end&&t<end+.14f)Burst(at,Step(t,end,end+.14f),color,1.2f);
        }
        bool DrawExpandedAutonomous(RepertoireMove move,int stage,float t,out string beat)
        {
            bool active=stage==1;var ice=new Color(.45f,.82f,1);var wood=new Color(.43f,.29f,.16f);var steel=new Color(.83f,.88f,.92f);var venom=new Color(.68f,.85f,.22f);var arcane=new Color(.7f,.45f,.94f);
            beat=move.rule;Feature("expanded-repertoire");
            switch(move.pattern)
            {
                case "new_auto_wolf_roar":{
                    body.transform.position=start;WarningDisk(start,4);if(active&&t>.65f&&t<.9f)Contact(aim,1);beat="Aullido: reduce 30% la defensa durante 6 segundos, sin dano";break;}
                case "new_auto_wolf_claws":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.8f,Step(t,.05f,.22f));
                    for(int hand=0;hand<2;hand++){float q=Step(t,.28f+hand*.28f,.44f+hand*.28f);if(active&&q>0&&q<1)for(int claw=0;claw<3;claw++){var a=aim+new Vector3(-.6f,1.4f,claw*.16f-.16f);var b=aim+new Vector3(.6f,.2f,(2-claw)*.16f-.16f);if(hand==1){a.z=-a.z;b.z=-b.z;}Blade(a,Vector3.Lerp(a,b,q),steel,.05f);Contact(aim,.8f);}}
                    beat="Dos zarpazos cruzados, primero una pata y luego la otra";break;}
                case "new_auto_wolf_runbite":{
                    float q=Step(t,.2f,.65f);body.transform.position=Vector3.Lerp(start,aim+Vector3.right,q);if(active&&q>0&&q<1){Contact(body.transform.position,.8f);for(int i=0;i<4;i++)Put(PrimitiveType.Sphere,body.transform.position-Vector3.right*i*.3f+Vector3.up*.1f,Vector3.one*.12f,wood);}
                    if(active&&t>.64f&&t<.8f){Spike(aim+Vector3.up,Vector3.down,.65f,.18f,steel);Contact(aim,1);}beat="Carrera baja seguida de una mordida al pasar";break;}
                case "new_auto_bark_sweep":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*2,Step(t,0,.2f));Sweep(body.transform.position,3,t,.25f,.7f,-80,80,wood);if(active&&t>.7f&&t<.85f)Burst(aim,Step(t,.7f,.85f),wood);beat="Extiende una rama y barre todo el frente";break;}
                case "new_auto_bark_splinters":{
                    var muzzle=start+Vector3.up*1.1f;Root(start,muzzle+Vector3.right*.6f,1,.22f,wood);
                    for(int i=-2;i<=2;i++)Shot(muzzle,aim+Vector3.forward*i*.6f+Vector3.up*.7f,t,.25f,.7f,wood,.18f,0,true);beat="Abre el brazo y dispara un abanico de cinco astillas";break;}
                case "new_auto_bark_heel":{
                    var foot=aim+Vector3.up*(1.5f-Step(t,.25f,.5f)*1.4f);body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.8f,Step(t,0,.2f));Put(PrimitiveType.Cube,foot,new Vector3(.7f,.45f,.8f),wood);WarningDisk(aim,1);
                    if(active&&t>.48f&&t<.9f){Contact(aim,1);for(int i=0;i<8;i++){var d=Quaternion.Euler(0,i*45,0)*Vector3.right;var at=aim+d*Step(t,.5f,.9f)*1.8f;Spike(at,Vector3.up,.55f,.18f,wood);}}beat="Pisoton de talon y ocho raices cortas que se abren alrededor";break;}
                case "new_auto_spore_skip":{
                    float q=Step(t,.12f,.85f);var at=Vector3.Lerp(start,aim+Vector3.right,q)+Vector3.up*(.2f+Mathf.Abs(Mathf.Sin(q*Mathf.PI*3))*1.5f);Put(PrimitiveType.Sphere,at,Vector3.one*.6f,venom);if(active&&q>0&&q<1)Contact(at,.8f);if(active&&t>.85f){Contact(aim,1.3f);Burst(aim,Step(t,.85f,1),venom,1.7f);}beat="Una semilla rebota tres veces y explota al final";break;}
                case "new_auto_spore_breath":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right,Step(t,0,.2f));body.transform.localScale*=1+Mathf.Sin(Step(t,.2f,.6f)*Mathf.PI)*.25f;
                    if(active&&t>.5f&&t<.85f){float r=Step(t,.5f,.85f)*2.3f;for(int i=0;i<18;i++){var at=body.transform.position+Quaternion.Euler(0,i*20,0)*Vector3.right*r+Vector3.up*.6f;Put(PrimitiveType.Sphere,at,Vector3.one*.35f,venom);Contact(at,.75f);}}beat="Se hincha y expulsa una oleada circular de polen";break;}
                case "new_auto_stalker_whips":{
                    for(int side=-1;side<=1;side+=2){float q=Step(t,side<0?.18f:.5f,side<0?.42f:.74f);var from=start+Vector3.forward*side;var tip=Vector3.Lerp(start+Vector3.forward*side*2,aim+Vector3.forward*-side*.25f,q);Root(from,tip+Vector3.up*.7f,1,.12f,wood);if(active&&q>0&&q<1)LineContact(from+Vector3.up*.7f,tip+Vector3.up*.7f,.5f);}beat="Dos latigos de raiz cruzan el frente en tiempos distintos";break;}
                case "new_auto_stalker_burrow":{
                    float q=Step(t,.2f,.65f);body.transform.position=Vector3.Lerp(start,aim,q)-Vector3.up*Mathf.Sin(q*Mathf.PI)*1.5f;body.color=new Color(1,1,1,q>.05f&&q<.95f?.12f:1);WarningDisk(aim,.9f);
                    if(active&&t>.65f&&t<.9f){body.transform.position=aim+Vector3.up*Mathf.Sin(Step(t,.65f,.9f)*Mathf.PI);Contact(aim,1);Burst(aim,Step(t,.65f,.9f),wood,1.3f);}beat="Se hunde, avanza bajo tierra y emerge con un golpe";break;}
                case "new_auto_druid_roothands":{
                    for(int i=0;i<3;i++){var at=aim+Vector3.forward*(i-1)*.8f;float q=Step(t,.18f+i*.18f,.35f+i*.18f);if(q==0)WarningDisk(at,.5f);if(active&&q>0&&q<1){Root(at,at+Vector3.up*q*1.8f,1,.17f,wood);for(int j=0;j<3;j++)Spike(at+Vector3.up*q*1.4f+Vector3.right*(j-1)*.15f,Vector3.up,.5f,.08f,wood);Contact(at,.8f);}}beat="Tres manos de raiz salen del suelo en sucesion";break;}
                case "new_auto_druid_pod":{
                    var pod=Vector3.Lerp(start,aim-Vector3.right*.7f,Step(t,.12f,.4f))+Vector3.up*1.3f;Put(PrimitiveType.Sphere,pod,Vector3.one*.65f,venom);
                    if(active&&t>.5f&&t<.85f)for(int i=0;i<4;i++){var d=Quaternion.Euler(0,i*90,0)*Vector3.right;var at=pod+d*Step(t,.5f,.85f)*2.5f;Spike(at,d,.7f,.17f,wood);Contact(at,.7f);}beat="Una vaina flotante se abre y lanza cuatro espinas en cruz";break;}
                case "new_auto_beast_shoulder":{
                    body.transform.localRotation=Quaternion.Euler(0,0,-15);body.transform.position=Vector3.Lerp(start,aim+Vector3.right*.8f,Step(t,.25f,.65f));if(active&&t>.25f&&t<.75f){Contact(body.transform.position,1.1f);Burst(body.transform.position,Mathf.Repeat(t*4,1),wood,.8f);}beat="Baja el hombro y arrolla en linea recta";break;}
                case "new_auto_beast_tail":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.5f,Step(t,0,.2f));var pivot=body.transform.position;float a=Mathf.Lerp(-110,100,Step(t,.28f,.75f));var tip=pivot+Quaternion.Euler(0,a,0)*Vector3.right*2.6f;Root(pivot+Vector3.up*.4f,tip+Vector3.up*.4f,1,.25f,wood);if(active&&t>.28f&&t<.75f){LineContact(pivot,tip,.8f);Put(PrimitiveType.Sphere,tip+Vector3.up*.4f,Vector3.one*.6f,venom);}beat="Gira la cadera y golpea con una cola pesada";break;}
                case "new_auto_frost_howl":{
                    if(active&&t>.25f&&t<.75f)for(int i=0;i<18;i++){float q=Mathf.Repeat(t*2+i*.071f,1);var d=Quaternion.Euler(0,(i%3-1)*12,0)*Vector3.right;var at=start+d*(.6f+q*5.5f)+Vector3.up*.8f;Spike(at,d,.4f,.12f,ice);Contact(at,.6f);}beat="Exhala una rafaga corta y estrecha de escarcha";break;}
                case "new_auto_frost_backrake":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.8f,Step(t,0,.2f))-Vector3.right*Step(t,.6f,.9f)*1.5f;
                    if(active&&t>.25f&&t<.6f){for(int i=0;i<3;i++)Blade(aim+new Vector3(-.5f,1.3f,i*.18f),aim+new Vector3(.5f,.4f,-i*.18f),ice,.06f);Contact(aim,.9f);}beat="Rasga con ambas patas y se desliza hacia atras";break;}
                case "new_auto_knight_lunge":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.8f,Step(t,.28f,.6f));float reach=Step(t,.3f,.65f)*1.8f;Blade(body.transform.position+Vector3.up,body.transform.position+Vector3.right*reach+Vector3.up,steel);if(active&&t>.3f&&t<.7f)LineContact(body.transform.position+Vector3.up,body.transform.position+Vector3.right*reach+Vector3.up,.5f);beat="Carga una estocada larga y se desplaza con la espada";break;}
                case "new_auto_knight_shield":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.5f,Step(t,.2f,.5f));var shield=body.transform.position+Vector3.right*.5f+Vector3.up;Put(PrimitiveType.Cube,shield,new Vector3(.2f,1.4f,.9f),steel);if(active&&t>.4f&&t<.57f)Contact(shield,1);if(active&&t>.64f&&t<.85f)Sweep(body.transform.position,1.7f,t,.64f,.85f,55,-55,steel);beat="Empuja con el escudo y remata con un corte corto";break;}
                case "new_auto_spectre_pincer":{
                    for(int side=-1;side<=1;side+=2){var from=start+Vector3.forward*side*2+Vector3.up;var to=aim+Vector3.up;float q=Step(t,.23f,.72f);var at=Vector3.Lerp(from,to,q);Blade(at+Vector3.up*.5f,at-Vector3.up*.4f,ice);if(active&&q>.65f&&q<1)Contact(at,.8f);}beat="Dos cuchillas espectrales convergen desde los flancos";break;}
                case "new_auto_spectre_wail":{
                    if(active&&t>.28f&&t<.85f){float radius=Step(t,.28f,.85f)*6;Ring(start+Vector3.up*.6f,radius,0,arcane,0);for(int i=0;i<24;i++){var at=start+Quaternion.Euler(0,i*15,0)*Vector3.right*radius;Contact(at,.6f);}}beat="Grita y libera una onda sonora que se expande";break;}
                case "new_auto_worm_tailsweep":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.5f,Step(t,.05f,.25f));Sweep(body.transform.position,2.7f,t,.3f,.75f,-90,90,ice,.35f);for(int i=0;i<4;i++)Spike(body.transform.position+Vector3.forward*i*.2f,Vector3.up,.6f,.16f,ice);beat="Asoma el cuerpo y barre las piernas con la cola";break;}
                case "new_auto_worm_boulder":{
                    Shot(start+Vector3.up,aim+Vector3.up*.2f,t,.2f,.65f,ice,.6f,2.2f);if(active&&t>.65f&&t<.95f)for(int i=-1;i<=1;i++){var at=aim+new Vector3(1,0,i)*Step(t,.65f,.95f)*2;Spike(at,Vector3.right,.7f,.2f,ice);Contact(at,.6f);}beat="Escupe una roca en arco que se fragmenta al caer";break;}
                case "new_auto_colossus_doublefist":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.4f,Step(t,.05f,.2f));for(int side=-1;side<=1;side+=2){var fist=aim+Vector3.forward*side*.6f+Vector3.up*(2.8f-Step(t,.3f,.55f)*2.5f);Put(PrimitiveType.Cube,fist,Vector3.one*.9f,ice);}if(active&&t>.52f&&t<.85f){Contact(aim,1.5f);Burst(aim,Step(t,.52f,.85f),ice,2);}beat="Levanta ambos punos y aplasta con los dos a la vez";break;}
                case "new_auto_colossus_shards":{
                    for(int i=0;i<5;i++){var from=start+Vector3.up*(.8f+i*.18f);Shot(from,aim+Vector3.forward*(i-2)*.6f+Vector3.up*.7f,t,.2f+i*.06f,.6f+i*.06f,ice,.3f,0,true);}beat="Desprende cinco placas del brazo y las lanza en diagonal";break;}
                case "new_auto_priest_snowball":{
                    float q=Step(t,.2f,.8f);var at=Vector3.Lerp(start,aim,q)+Vector3.up*(.3f+q*.4f);if(q<1){Put(PrimitiveType.Sphere,at,Vector3.one*(.4f+q*1.1f),ice);if(active)Contact(at,.3f+q*.8f);}if(active&&t>.8f){Burst(aim,Step(t,.8f,1),ice,2);Contact(aim,1.5f);}beat="Una bola de nieve crece al avanzar y estalla al llegar";break;}
                case "new_auto_priest_cross":{
                    for(int side=-1;side<=1;side+=2){float q=Step(t,.25f,.75f);var at=aim+new Vector3(side*(1-q)*2,0,side*(1-q)*2);for(int i=-1;i<=1;i++)Spike(at+Vector3.forward*i*.4f,Vector3.up,1.8f,.25f,ice);if(active&&q>0&&q<1)Contact(at,1);}beat="Dos crestas de hielo avanzan en diagonal hasta cruzarse";break;}
                case "new_auto_vigia_uppercut":{
                    float q=Step(t,.3f,.62f);var hand=aim+Vector3.up*(q*2-.3f);Root(start,hand,1,.3f,wood);Put(PrimitiveType.Cube,hand,new Vector3(.8f,.7f,.7f),wood);if(active&&q>0&&q<1){Contact(hand,1);Burst(aim,q,wood,1.2f);}beat="Un puno de raices sale del suelo con un gancho ascendente";break;}
                case "new_auto_vigia_twinlogs":{
                    for(int i=0;i<2;i++){float q=Step(t,.12f+i*.28f,.48f+i*.28f);var at=Vector3.Lerp(start,aim+Vector3.forward*(i==0?-.3f:.5f)+Vector3.right,q);var log=Put(PrimitiveType.Cylinder,at+Vector3.up*.5f,new Vector3(.8f,1.1f,.8f),wood);log.transform.rotation=Quaternion.Euler(90,0,q*500);if(active&&q>0&&q<1)Contact(at,1.1f);}beat="Empuja dos troncos rodantes en corredores consecutivos";break;}
                case "new_auto_vigia_fallinggrove":{
                    for(int i=0;i<4;i++){var from=aim+Quaternion.Euler(0,i*90,0)*Vector3.right*2;float q=Step(t,.15f+i*.1f,.52f+i*.1f);var tip=Vector3.Lerp(from+Vector3.up*3,aim+Vector3.up*.3f,q);Root(from,tip,1,.18f,wood);if(active&&q>.5f&&q<1)LineContact(from,tip,.8f);}beat="Cuatro raices altas se desploman hacia el centro";break;}
                case "new_auto_vigia_drum":{
                    for(int strike=0;strike<3;strike++){float begin=.12f+strike*.24f;float q=Step(t,begin,begin+.14f);if(t>=begin&&t<begin+.22f){int hands=strike==2?2:1;for(int j=0;j<hands;j++){float side=hands==2?(j==0?-.6f:.6f):(strike==0?-.7f:.7f);var fist=aim+Vector3.forward*side+Vector3.up*(2.3f*(1-q)+.3f);Root(start,fist,1,.2f,wood);Put(PrimitiveType.Cube,fist,Vector3.one*.8f,wood);}if(active&&q>.7f){Contact(aim,1.4f);Burst(aim,q,wood,1.4f);}}}beat="Alterna dos golpes y termina aplastando con ambas manos";break;}
                case "new_auto_widow_silkshots":{
                    for(int i=0;i<3;i++){float q=Step(t,.16f+i*.21f,.38f+i*.21f);var at=Vector3.Lerp(start,aim+Vector3.up*.7f,q);if(q<1){Put(PrimitiveType.Sphere,at,Vector3.one*.5f,arcane);for(int j=0;j<4;j++)Segment(at,at-Vector3.right*(j+1)*.16f+Vector3.forward*Mathf.Sin(j+t*10)*.12f,.02f,steel);if(active&&q>0)Contact(at,.8f);}}beat="Dispara tres ovillos de seda con estelas visibles";break;}
                case "new_auto_widow_scissors":{
                    for(int side=-1;side<=1;side+=2){var from=start+Vector3.forward*side*1.5f;var to=Vector3.Lerp(aim+Vector3.forward*side*1.8f,aim+Vector3.forward*-side*.7f,Step(t,.28f,.7f));Blade(from+Vector3.up*.8f,to+Vector3.up*.8f,wood,.2f);if(active&&t>.28f&&t<.7f)LineContact(from+Vector3.up*.8f,to+Vector3.up*.8f,.5f);}beat="Abre dos patas largas y las cierra como tijeras";break;}
                case "new_auto_widow_pinwheel":{
                    float q=Step(t,.18f,.84f);body.transform.position=Vector3.Lerp(start,aim+Vector3.right*.8f,q);for(int i=0;i<4;i++){var to=body.transform.position+Quaternion.Euler(0,t*720+i*90,0)*Vector3.right*1.5f;Blade(body.transform.position+Vector3.up*.7f,to+Vector3.up*.7f,wood,.16f);if(active&&q>0&&q<1)LineContact(body.transform.position+Vector3.up*.7f,to+Vector3.up*.7f,.6f);}beat="Avanza girando las patas extendidas como un molinete";break;}
                case "new_auto_widow_curtain":{
                    float q=Step(t,.25f,.8f);for(int i=-2;i<=2;i++){var at=Vector3.Lerp(start,aim+Vector3.right,q)+Vector3.forward*i*.65f;Segment(at+Vector3.up*.15f,at+Vector3.up*2.4f,.035f,steel);Put(PrimitiveType.Sphere,at+Vector3.up*1.2f,Vector3.one*.18f,arcane);if(active&&q>0&&q<1)Contact(at,.5f);}beat="Empuja una cortina de cinco hilos cortantes";break;}
                case "new_auto_grave_shovel":{
                    var shaft=start+Vector3.up*.9f;var tip=Vector3.Lerp(start+Vector3.right*.7f,aim+Vector3.up*.7f,Step(t,.2f,.55f));Segment(shaft,tip,.07f,wood);Put(PrimitiveType.Cube,tip,new Vector3(.5f,.1f,.7f),steel);if(active&&t>.4f&&t<.85f)for(int i=0;i<8;i++){var at=Vector3.Lerp(start,aim,Step(t,.4f,.85f))+Vector3.forward*Mathf.Sin(i)*.4f+Vector3.up*.5f;Put(PrimitiveType.Sphere,at,Vector3.one*.2f,wood);Contact(at,.7f);}beat="Palea tierra y la arroja en una oleada baja";break;}
                case "new_auto_grave_tombstones":{
                    for(int i=0;i<3;i++){float q=Step(t,.15f+i*.22f,.34f+i*.22f);var at=Vector3.Lerp(start,aim,(i+1)/3f);if(q==0)WarningDisk(at,.6f);if(active&&q>0&&q<1){Put(PrimitiveType.Cube,at+Vector3.up*q*.8f,new Vector3(.8f,q*1.8f,.3f),steel);Contact(at,.9f);}}beat="Tres lapidas brotan hacia delante como una escalera de golpes";break;}
                case "new_auto_grave_censer":{
                    var pivot=start+Vector3.up*2;var end=aim+Vector3.forward*Mathf.Sin(t*Mathf.PI*3)*1.7f+Vector3.up*.7f;Chain(pivot,end);Put(PrimitiveType.Sphere,end,Vector3.one*.65f,steel);if(active&&t>.15f&&t<.9f){Contact(end,.9f);for(int i=0;i<6;i++)Put(PrimitiveType.Sphere,end-Vector3.right*i*.15f+Vector3.up*i*.08f,Vector3.one*(.4f-i*.04f),venom);}beat="Balancea un incensario pesado que deja humo venenoso";break;}
                case "new_auto_grave_domino":{
                    for(int i=0;i<5;i++){float q=Step(t,.12f+i*.13f,.29f+i*.13f);var at=Vector3.Lerp(start,aim,i/4f);var lid=Put(PrimitiveType.Cube,at+Vector3.up*.6f,new Vector3(.3f,1.2f,.8f),wood);lid.transform.rotation=Quaternion.Euler(0,0,-q*90);if(active&&q>0&&q<1)Contact(at,1);}beat="Cinco tapas funerarias caen encadenadas hacia el frente";break;}
                case "new_auto_stag_hooves":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.8f,Step(t,0,.2f))+Vector3.up*Mathf.Sin(Step(t,.2f,.6f)*Mathf.PI)*1.2f;for(int side=-1;side<=1;side+=2){var foot=aim+Vector3.forward*side*.35f+Vector3.up*(1.4f-Step(t,.4f,.62f)*1.3f);Put(PrimitiveType.Cube,foot,new Vector3(.4f,.3f,.4f),wood);}if(active&&t>.6f&&t<.85f){Contact(aim,1);Burst(aim,Step(t,.6f,.85f),wood,1.5f);}beat="Se encabrita y golpea el suelo con las dos pezunas";break;}
                case "new_auto_stag_antlerbolts":{
                    for(int i=0;i<3;i++)Shot(start+new Vector3(.3f,1.8f,(i-1)*.5f),aim+Vector3.forward*(i-1)*.6f+Vector3.up*.8f,t,.25f,.75f,wood,.22f,0,true);beat="La cornamenta hace crecer tres lanzas y las dispara";break;}
                case "new_auto_stag_boundstorm":{
                    float q=Step(t,.2f,.6f);body.transform.position=Vector3.Lerp(start,aim,q)+Vector3.up*Mathf.Sin(q*Mathf.PI)*2;if(active&&t>.58f&&t<.9f){Contact(aim,1.2f);for(int i=0;i<7;i++){var d=Quaternion.Euler(0,i*30-90,0)*Vector3.right;var at=aim+d*Step(t,.6f,.9f)*2.2f;Root(aim,at,1,.12f,wood);Contact(at,.6f);}}beat="Salta y aterriza liberando siete raices en abanico";break;}
                case "new_auto_stag_plough":{
                    float q=Step(t,.18f,.75f);body.transform.position=Vector3.Lerp(start,aim+Vector3.right*.7f,q);for(int side=-1;side<=1;side+=2){var at=body.transform.position+Vector3.forward*side*.7f;Root(at,at+Vector3.up*.8f,1,.14f,wood);}if(active&&q>0&&q<1){Contact(body.transform.position,1);for(int i=0;i<5;i++)Put(PrimitiveType.Sphere,body.transform.position+new Vector3(-i*.25f,.2f,Mathf.Sin(i)*.7f),Vector3.one*.25f,wood);}beat="Ara el suelo con las astas bajas y levanta tierra a los lados";break;}
                case "new_auto_captain_sabre":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.2f,Step(t,0,.2f));if(t<.55f)Sweep(body.transform.position,1.9f,t,.15f,.52f,-70,70,steel);else if(t<.78f)Sweep(body.transform.position,1.9f,t,.55f,.78f,70,-70,steel);else if(active){var boot=Vector3.Lerp(body.transform.position+Vector3.up*.5f,aim+Vector3.up*.6f,Step(t,.8f,.92f));Put(PrimitiveType.Cube,boot,new Vector3(.7f,.4f,.4f),wood);Contact(boot,.8f);}beat="Dos sablazos y una patada para rematar";break;}
                case "new_auto_captain_chainrush":{
                    var hook=Vector3.Lerp(start,aim+Vector3.right*.5f,Step(t,.1f,.32f));Anchor(hook,0);body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.8f,Step(t,.38f,.7f));Chain(body.transform.position+Vector3.up*.6f,hook);if(active&&t>.38f&&t<.7f)Contact(body.transform.position,.9f);if(t>.7f)Sweep(body.transform.position,1.8f,t,.72f,.92f,-60,60,steel);beat="Clava el ancla, se impulsa por la cadena y corta al llegar";break;}
                case "new_auto_captain_broadside":{
                    for(int i=0;i<3;i++){var from=start+Vector3.forward*(i-1)*1.3f+Vector3.up*.8f;Put(PrimitiveType.Cylinder,from,new Vector3(.45f,.3f,.45f),steel);Shot(from,aim+Vector3.forward*(i-1)*.5f+Vector3.up*.6f,t,.15f+i*.18f,.4f+i*.18f,ice,.45f);}beat="Invoca tres bocas de canon y dispara una andanada";break;}
                case "new_auto_captain_execution":{
                    float q=Step(t,.25f,.6f);var at=Vector3.Lerp(start+Vector3.up*3,aim+Vector3.up*.2f,q);Anchor(at,t*180);Chain(body.transform.position+Vector3.up,at);if(active&&t>.58f&&t<.94f){Contact(aim,1.2f);for(int side=-1;side<=1;side+=2){var crest=aim+new Vector3(1,0,side)*Step(t,.62f,.94f)*2;Spike(crest,Vector3.up,1,.25f,ice);Contact(crest,.7f);}}beat="Descarga el ancla desde arriba y abre dos crestas de hielo";break;}
                case "new_auto_astro_comet":{
                    float q=Step(t,.2f,.8f);var at=Vector3.Lerp(start,aim,q)+Vector3.forward*Mathf.Sin(q*Mathf.PI)*1.8f+Vector3.up*.8f;if(q<1){Put(PrimitiveType.Sphere,at,Vector3.one*.65f,arcane);Segment(at,at-Vector3.right*.9f,.12f,steel);if(active)Contact(at,.9f);}if(active&&t>.8f){Contact(aim,1.2f);Burst(aim,Step(t,.8f,1),arcane,1.5f);}beat="Un cometa curva su recorrido y estalla al llegar";break;}
                case "new_auto_astro_ray":{
                    var origin=start+Vector3.up*1.3f;Spike(origin,Vector3.up,.8f,.3f,arcane);var tip=origin+Quaternion.Euler(0,Mathf.Lerp(-45,45,Step(t,.28f,.85f)),0)*Vector3.right*6;
                    if(active&&t>.28f&&t<.85f){Segment(origin,tip,.12f,arcane);LineContact(origin,tip,.55f);}beat="Carga un prisma y barre el frente con un rayo continuo";break;}
                case "new_auto_astro_eclipse":{
                    var star=start+Vector3.up*1.5f;Put(PrimitiveType.Sphere,star,Vector3.one*(.6f+Step(t,0,.3f)),arcane);for(int wave=0;wave<2;wave++){float q=Step(t,.3f+wave*.27f,.62f+wave*.27f);if(active&&q>0&&q<1){float r=q*6;Ring(start+Vector3.up*.7f,r,0,arcane,0);for(int i=0;i<20;i++)Contact(start+Quaternion.Euler(0,i*18,0)*Vector3.right*r,.7f);}}beat="Una estrella oscura descarga dos ondas separadas";break;}
                case "new_auto_astro_triangle":{
                    var points=new[]{new Vector3(-.5f,1,2),new Vector3(4,1,0),new Vector3(-.5f,1,-2)};for(int i=0;i<3;i++){Put(PrimitiveType.Sphere,points[i],Vector3.one*.4f,arcane);int j=(i+1)%3;if(active&&t>.18f+i*.22f&&t<.38f+i*.22f){Segment(points[i],points[j],.12f,arcane);LineContact(points[i],points[j],.9f);}}beat="Tres estrellas activan los lados de un triangulo de rayos";break;}
                case "new_auto_abyss_breach":{
                    float dive=Step(t,.1f,.35f),rise=Step(t,.4f,.7f);body.transform.position=Vector3.Lerp(start,aim,Step(t,.25f,.55f))-Vector3.up*dive*(1-rise)*2;body.color=new Color(1,1,1,t>.25f&&t<.48f?.15f:1);WarningDisk(aim,1.2f);
                    if(active&&t>.55f&&t<.85f){for(int side=-1;side<=1;side+=2)Spike(aim+Vector3.up*(1.2f+side*(1-Step(t,.6f,.8f))*.6f),side>0?Vector3.down:Vector3.up,.75f,.25f,ice);Contact(aim,1.4f);Burst(aim,rise,ice,1.7f);}beat="Se hunde y emerge con una mordida vertical en la marca";break;}
                case "new_auto_abyss_tailfan":{
                    body.transform.position=start+Vector3.up*Step(t,.1f,.3f)*.7f;for(int i=-3;i<=3;i++)Shot(start+Vector3.up*1.2f,aim+Vector3.forward*i*.65f+Vector3.up*.7f,t,.3f,.78f,ice,.23f,0,true);beat="Alza la cola y proyecta siete cuchillas de hielo";break;}
                case "new_auto_abyss_snap":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.5f,Step(t,.18f,.46f));for(int snap=0;snap<2;snap++){float q=Step(t,.42f+snap*.25f,.58f+snap*.25f);if(active&&q>0&&q<1){for(int side=-1;side<=1;side+=2)Blade(aim+Vector3.up*(1+side*(1-q)*.8f)-Vector3.right*.7f,aim+Vector3.up*(1+side*(1-q)*.8f)+Vector3.right*.7f,ice,.2f);Contact(aim,1.2f);}}beat="Se lanza con las fauces abiertas y encadena dos mordidas";break;}
                case "new_auto_abyss_ridge":{
                    for(int i=0;i<6;i++){float q=Step(t,.1f+i*.11f,.27f+i*.11f);var at=Vector3.Lerp(start,aim,i/5f);if(q==0)WarningDisk(at,.7f);if(active&&q>0&&q<1){Put(PrimitiveType.Sphere,at+Vector3.up*Mathf.Sin(q*Mathf.PI),new Vector3(1,1,1.4f),ice);Spike(at+Vector3.up,Vector3.up,.7f,.2f,ice);Contact(at,1);}}beat="El lomo recorre el subsuelo y levanta seis segmentos helados";break;}
                case "new_auto_abyss_ceiling":{
                    for(int i=0;i<4;i++){var at=aim+Vector3.forward*(i-1.5f)*.65f;Falling(at,t,.16f+i*.16f,.36f+i*.16f,ice,.45f);if(active&&t>.76f&&t<.98f){Ring(aim+Vector3.up*.1f,Step(t,.76f,.98f)*2,0,ice,0);Contact(aim,1);}}beat="Ruge, derriba grandes estalactitas y termina con una sacudida";break;}
                case "new_auto_queen_sceptre":{
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.5f,Step(t,0,.2f));var end=Vector3.Lerp(body.transform.position+Vector3.up*2.5f,aim+Vector3.up*.1f,Step(t,.23f,.47f));Blade(body.transform.position+Vector3.up,end,ice,.18f);if(active&&t>.44f&&t<.58f){Contact(aim,1);Burst(aim,Step(t,.44f,.58f),ice,1.4f);}if(t>.6f)Sweep(body.transform.position,2.4f,t,.6f,.88f,60,-60,ice);beat="Golpea con el cetro y enlaza un barrido en media luna";break;}
                case "new_auto_queen_icebird":{
                    float q=Step(t,.2f,.8f);var at=Vector3.Lerp(start,aim,q)+Vector3.up*(1+Mathf.Sin(q*Mathf.PI)*1.1f);Spike(at,Vector3.right,.7f,.2f,ice);for(int side=-1;side<=1;side+=2)Blade(at,at+Vector3.forward*side*(.8f+Mathf.Sin(t*25)*.2f),ice,.12f);if(active&&q>0&&q<1)Contact(at,.9f);if(active&&t>.8f&&t<.98f)Burst(aim,Step(t,.8f,.98f),ice,1.7f);beat="Conjura un ave de hielo que desciende y se rompe al impactar";break;}
                case "new_auto_queen_throne":{
                    body.transform.position=start+Vector3.up*Step(t,0,.25f)*1.2f;Put(PrimitiveType.Cube,start+Vector3.up*.35f,new Vector3(1.4f,.7f,1.4f),ice);for(int side=-1;side<=1;side+=2)Spike(start+Vector3.forward*side*.8f,Vector3.up,2.1f,.3f,ice);
                    for(int wave=0;wave<2;wave++)for(int i=-1;i<=1;i++)Shot(start+Vector3.up*(1.2f+wave*.45f),aim+Vector3.forward*i*.7f+Vector3.up*.8f,t,.22f+wave*.33f,.48f+wave*.33f,ice,.25f,0,true);beat="Se eleva sobre hielo y dispara dos salvas de tres lanzas";break;}
                case "new_auto_queen_prison":{
                    for(int i=0;i<4;i++){var d=Quaternion.Euler(0,i*90+45,0)*Vector3.right;var baseAt=aim+d*(2-Step(t,.4f,.8f)*1.5f);Spike(baseAt,Vector3.up,2.1f*Step(t,.1f,.35f),.3f,ice);if(active&&t>.4f&&t<.85f){Contact(baseAt,.8f);Segment(baseAt+Vector3.up,aim+Vector3.up,.06f,ice);}}beat="Levanta cuatro pilares y los cierra como una jaula";break;}
                default:return false;
            }
            return true;
        }
        bool DrawAutonomousAttack(RepertoireSubject subject,RepertoireMove move,int stage,float p)
        {
            if(move.pattern.StartsWith("new_auto_xk_"))return DrawXalkora(move,stage,p);
            if(!move.pattern.StartsWith("new_auto_"))return false;
            Feature(move.pattern);Feature("autonomous-no-player-action");
            float t=stage==0?0:stage==1?p:1;bool active=stage==1;
            var frost=new Color(.45f,.82f,1);var bark=new Color(.43f,.29f,.16f);var poison=new Color(.68f,.85f,.22f);var metal=new Color(.83f,.88f,.92f);var purple=new Color(.7f,.45f,.94f);

            if(stage==0)body.transform.localRotation=Quaternion.Euler(0,0,-6*p);
            string beat=stage==0?"El enemigo prepara el ataque":stage==2?"Termina el ataque y se recupera":"Ataque en curso";
            switch(move.pattern)
            {
                case "new_auto_wolf_maul":
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.9f,Step(t,0,.18f));
                    if(active)for(int i=0;i<3;i++){float q=(t-.24f-i*.21f)/.14f;if(q>=0&&q<=1){var jaw=aim+Vector3.up*.8f;Spike(jaw+Vector3.up*(1-q)*.3f,Vector3.down,.5f,.15f,metal);Spike(jaw-Vector3.up*(1-q)*.3f,Vector3.up,.5f,.15f,metal);Contact(aim,1);Burst(aim,q,impactColor,.6f);}}
                    beat=t<.2f?"Se abalanza":t<.85f?"Tres mordidas consecutivas":"Suelta la presa y retrocede";if(t>.85f)body.transform.position-=Vector3.right*Step(t,.85f,1);break;
                case "new_auto_bark_hammer":
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*.9f,Step(t,0,.25f));
                    var hammer=body.transform.position+Vector3.right*.8f+Vector3.up*(2.6f-Step(t,.3f,.52f)*2.2f);Segment(body.transform.position+Vector3.up,hammer,.12f,bark);Put(PrimitiveType.Cube,hammer,new Vector3(1.5f,.7f,1),bark);
                    WarningDisk(aim,1.2f);
                    if(active&&t>.5f&&t<.8f){Contact(aim,1.2f);Burst(aim,Step(t,.5f,.8f),impactColor,1.5f);}beat=t<.3f?"Levanta el brazo de madera":t<.52f?"Golpe vertical pesado":"Impacto y recuperacion lenta";break;
                case "new_auto_spore_bomb":
                    body.transform.position=start+Vector3.up*Mathf.Sin(t*Mathf.PI)*1.1f;
                    for(int i=0;i<3;i++){var landing=aim+Vector3.forward*(i-1)*1.2f;WarningDisk(landing,.65f);if(active&&t<.65f){float q=Step(t,.08f+i*.08f,.6f+i*.04f);Put(PrimitiveType.Sphere,Vector3.Lerp(start,landing,q)+Vector3.up*(.7f+Mathf.Sin(q*Mathf.PI)*2),Vector3.one*.5f,poison);}if(active&&t>.75f){Ball(landing+Vector3.up*.2f,.7f*Step(t,.75f,.85f),poison);Burst(landing,Step(t,.75f,1),poison);}}
                    beat=t<.65f?"Lanza tres bombas en arco":t<.75f?"Las vainas se hinchan":"Las tres bombas estallan solas";break;
                case "new_auto_stalker_drill":
                    for(int i=0;i<9;i++){float q=Step(t,i*.055f,.2f+i*.055f);var at=Vector3.Lerp(start,aim,i/8f);if(stage==0)WarningDisk(at,.25f);if(active&&q>0&&q<1)Root(at,at+Vector3.up*Mathf.Sin(q*Mathf.PI)*1.7f,1,.13f,bark);if(active&&q>.35f&&q<.7f)Contact(at,.65f);}
                    beat="Una raiz perforadora avanza bajo el suelo y emerge por tramos";break;
                case "new_auto_druid_scythe":
                    var sickle=Vector3.Lerp(start,aim+Vector3.right*1.3f,Step(t,.1f,.88f))+Vector3.up*.8f;
                    if(stage==0)Spike(start+Vector3.up*1.5f,Vector3.up,.8f,.2f,poison);
                    if(active&&t>.1f&&t<.88f){for(int i=0;i<7;i++){float a=t*900+i*25;var d=Quaternion.Euler(0,a,0)*Vector3.right;Spike(sickle+d*.35f,d,.45f,.13f,poison);}Contact(sickle,.85f);}beat="Invoca y lanza una hoz giratoria que atraviesa la zona";break;
                case "new_auto_beast_spray":
                    if(stage==0)Put(PrimitiveType.Sphere,start+Vector3.up,Vector3.one*(.5f+p*.4f),poison);
                    if(active&&t>.18f&&t<.85f)for(int i=0;i<24;i++){float q=Mathf.Repeat(t*2+i*.071f,1);float angle=(i%5-2)*11;var dir=Quaternion.Euler(0,angle,0)*Vector3.right;var at=start+dir*(.7f+q*5.3f)+Vector3.up*(1-q*.7f);Ball(at,.14f+q*.08f,poison);}
                    beat="Escupe una lluvia continua de savia en abanico";break;
                case "new_auto_frost_pounce":
                    float leap=Step(t,.12f,.55f);body.transform.position=Vector3.Lerp(start,aim,leap)+Vector3.up*Mathf.Sin(leap*Mathf.PI)*2.6f;WarningDisk(aim,1);
                    if(active&&t>.53f){Contact(aim,1);Burst(aim,Step(t,.53f,.85f),frost,1.6f);if(t<.85f){Blade(aim+new Vector3(-.5f,0,-.5f),aim+new Vector3(.5f,1,.5f),frost);Blade(aim+new Vector3(-.5f,0,.5f),aim+new Vector3(.5f,1,-.5f),frost);}}beat=t<.55f?"Salta alto hacia el punto marcado":"Cae con las garras y levanta nieve";break;
                case "new_auto_knight_combo":
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.5f,Step(t,0,.12f));
                    if(stage==0)Blade(start+Vector3.up,start+Vector3.up*2.4f,metal);
                    if(active){if(t<.35f)Slash(body.transform.position,2,Mathf.Lerp(-75,65,Step(t,.12f,.35f)),metal);else if(t<.62f)Slash(body.transform.position,2,Mathf.Lerp(65,-75,Step(t,.4f,.62f)),metal);else{var end=Vector3.Lerp(body.transform.position+Vector3.up*2.6f,aim+Vector3.up*.1f,Step(t,.7f,.85f));Blade(body.transform.position+Vector3.up,end,metal);if(t>.83f){Contact(aim,1);Burst(aim,Step(t,.83f,1),frost);}}}beat="Corte horizontal, corte inverso y tajo vertical";break;
                case "new_auto_spectre_dive":
                    body.transform.position=Vector3.Lerp(start+Vector3.up*2.4f,aim+Vector3.right,Step(t,.2f,.7f));body.color=new Color(.75f,.85f,1,.75f);
                    if(active&&t>.2f&&t<.7f){for(int i=1;i<=5;i++)Spike(body.transform.position-Vector3.right*i*.24f+Vector3.up*.7f,Vector3.up,.8f-i*.1f,.08f,frost);Blade(body.transform.position+Vector3.up,body.transform.position+Vector3.right*1.1f+Vector3.up,frost);Contact(body.transform.position,1);}beat="Se eleva y atraviesa en diagonal con una lanza espectral";break;
                case "new_auto_worm_spit":
                    body.transform.position=start+Vector3.up*Step(t,0,.25f)*.9f;
                    for(int i=0;i<5;i++){float q=Step(t,.22f+i*.09f,.49f+i*.09f);if(active&&q>0&&q<1){var at=Vector3.Lerp(start,aim+Vector3.forward*(i-2)*.4f,q)+Vector3.up*.9f;Spike(at,Vector3.right,.65f,.17f,frost);Contact(at,.6f);}}
                    beat="Se alza y escupe cinco estacas en rafaga";break;
                case "new_auto_colossus_quake":
                    body.transform.position=start+Vector3.up*Mathf.Sin(Step(t,0,.3f)*Mathf.PI)*.5f;
                    for(int i=0;i<5;i++){float q=Step(t,.22f+i*.1f,.4f+i*.1f);var at=Vector3.Lerp(start+Vector3.right,aim,i/4f);if(stage==0)Guide(at+Vector3.back*.7f,at+Vector3.forward*.7f,warningColor);if(active&&q>0){Put(PrimitiveType.Cube,at+Vector3.up*Mathf.Sin(q*Mathf.PI)*.5f,new Vector3(.8f,.35f,1.8f),frost);if(q<.85f)Contact(at,.9f);}}
                    beat="Pisoton que levanta una hilera de placas de hielo";break;
                case "new_auto_priest_hail":
                    for(int i=0;i<6;i++){var at=aim+new Vector3(i%2*.9f-.45f,0,(i/2-1)*.9f);float q=Step(t,.12f+i*.09f,.33f+i*.09f);if(q==0)WarningDisk(at,.5f);if(active&&q>0&&q<1){Spike(at+Vector3.up*(3.3f*(1-q)),Vector3.down,.9f,.18f,frost);if(q>.8f)Contact(at,.8f);}if(active&&q>=1)Burst(at,Step(t,.33f+i*.09f,.55f+i*.09f),frost,.6f);}
                    beat="Invoca seis carambanos que caen uno tras otro";break;
                case "new_auto_vigia_log":
                    float logq=Step(t,.28f,.75f);var log=Vector3.Lerp(start,aim+Vector3.right,logq)+Vector3.up*(2.5f*(1-logq));
                    var beam=Put(PrimitiveType.Cylinder,log,new Vector3(.75f,1.6f,.75f),bark);beam.transform.rotation=Quaternion.Euler(90,0,t*180);WarningDisk(aim,1.5f);
                    if(active&&t>.28f){Contact(log,1.5f);if(t>.72f)Burst(aim,Step(t,.72f,1),impactColor,2);}beat="Arranca un tronco y lo arroja rodando";break;
                case "new_auto_vigia_clap":
                    for(int side=-1;side<=1;side+=2){var hand=aim+Vector3.forward*side*Mathf.Lerp(2.8f,.15f,Step(t,.23f,.55f))+Vector3.up;Root(start,hand,1,.2f,bark);Put(PrimitiveType.Cube,hand,new Vector3(.8f,.6f,.25f),bark);for(int finger=0;finger<4;finger++)Segment(hand+Vector3.right*(finger-1.5f)*.2f+Vector3.up*.2f,hand+Vector3.right*(finger-1.5f)*.24f+Vector3.up*(.8f-Mathf.Abs(finger-1.5f)*.1f),.075f,bark);}
                    if(active&&t>.52f&&t<.72f){Contact(aim,1.5f);Burst(aim,Step(t,.52f,.72f),impactColor,2);}beat="Dos brazos de raices se cierran en un aplauso frontal";break;
                case "new_auto_widow_stabs":
                    for(int i=0;i<3;i++){float q=Step(t,.12f+i*.23f,.25f+i*.23f);var from=aim+new Vector3(-1.4f,0,(i-1)*1.5f);if(stage==0)WarningDisk(aim+Vector3.forward*(i-1)*.45f,.5f);if(active&&q>0&&q<1){Blade(from+Vector3.up*2,Vector3.Lerp(from+Vector3.up*2,aim+Vector3.up*.3f,q),bark,.22f);if(q>.65f)Contact(aim,1);}}
                    beat="Clava tres patas alrededor del frente en sucesion";break;
                case "new_auto_widow_webjump":
                    if(t<.4f&&active)for(int i=-2;i<=2;i++){float q=Step(t,.05f,.38f);var at=Vector3.Lerp(start,aim+Vector3.forward*i*.9f,q);Put(PrimitiveType.Sphere,at+Vector3.up*.5f,Vector3.one*.45f,purple);Contact(at,.65f);}
                    float jump=Step(t,.42f,.8f);body.transform.position=Vector3.Lerp(start,aim,jump)+Vector3.up*Mathf.Sin(jump*Mathf.PI)*2.3f;
                    if(active&&t>.8f){Contact(aim,1.3f);Burst(aim,Step(t,.8f,1),purple,2);}beat=t<.4f?"Lanza un abanico de seda":"Salta y aplasta la zona cubierta";break;
                case "new_auto_grave_coffin":
                    float coffinQ=Step(t,.15f,.6f);var coffin=Vector3.Lerp(start,aim,coffinQ)+Vector3.up*Mathf.Sin(coffinQ*Mathf.PI)*2;
                    Put(PrimitiveType.Cube,coffin+Vector3.up*.45f,new Vector3(.85f,.9f,1.6f),bark);var lid=Put(PrimitiveType.Cube,coffin+Vector3.up*(.95f+Step(t,.62f,.78f)),new Vector3(.9f,.1f,1.7f),metal);lid.transform.rotation=Quaternion.Euler(0,0,Step(t,.62f,.78f)*70);
                    if(active&&t>.58f){Contact(aim,1);for(int i=-1;i<=1;i++){var at=aim+new Vector3(1,0,i)*Step(t,.68f,1)*2;Put(PrimitiveType.Sphere,at+Vector3.up,Vector3.one*.4f,purple);}}beat=t<.6f?"Arroja un ataud cerrado":"El ataud impacta y libera tres almas";break;
                case "new_auto_grave_mushrooms":
                    for(int i=0;i<5;i++){var at=aim+new Vector3((i%2)*.8f-.4f,0,(i-2)*.8f);float q=Step(t,.04f+i*.1f,.25f+i*.1f);WarningDisk(at,.65f);if(q>0){Segment(at,at+Vector3.up*q,.14f,bark);Put(PrimitiveType.Sphere,at+Vector3.up*q,new Vector3(.8f,.3f,.8f),purple);}if(active&&t>.72f){Ball(at+Vector3.up*.5f,.65f,poison);Burst(at,Step(t,.72f,1),poison);}}
                    beat=t<.72f?"Hace brotar cinco hongos altos":"Los hongos revientan en una nube venenosa";break;
                case "new_auto_stag_rake":
                    body.transform.position=Vector3.Lerp(start,aim-Vector3.right*1.2f,Step(t,0,.2f));
                    if(active&&t>.24f&&t<.72f){float a=Mathf.Lerp(-65,65,Step(t,.24f,.72f));Slash(body.transform.position,2.4f,a,bark);for(int i=0;i<4;i++)Spike(body.transform.position+Vector3.up+Vector3.right*(1.1f+i*.3f),Vector3.up,.6f,.12f,bark);}
                    beat="Baja la cornamenta y barre el frente de lado a lado";break;
                case "new_auto_stag_zigzag":
                    var route=new[]{start,new Vector3(2.8f,0,1.2f),new Vector3(-1.2f,0,-1),new Vector3(3.1f,0,-.2f)};
                    if(stage==0)for(int i=0;i<3;i++)Guide(route[i],route[i+1],warningColor);
                    float rush=Step(t,.1f,.85f)*2.999f;int leg=Mathf.Clamp((int)rush,0,2);body.transform.position=Vector3.Lerp(route[leg],route[leg+1],rush-leg);if(active){Contact(body.transform.position,1.2f);for(int i=0;i<3;i++)Root(body.transform.position-Vector3.right*i*.3f,body.transform.position-Vector3.right*i*.3f+Vector3.up*.4f,1,.08f,bark);}
                    beat="Tres embestidas enlazadas en zigzag, con pausas de giro";break;
                case "new_auto_captain_anchor":
                    float anchorQ=t<.62f?Step(t,.15f,.62f):1-Step(t,.7f,.96f);var anchorAt=Vector3.Lerp(start,aim,anchorQ)+Vector3.up*(t<.62f?Mathf.Sin(anchorQ*Mathf.PI)*2.8f:.15f);Anchor(anchorAt,t*180);Chain(start+Vector3.up,anchorAt);
                    if(active){Contact(anchorAt,1);if(t>.6f&&t<.72f)Burst(aim,Step(t,.6f,.72f),frost,1.7f);}beat=t<.62f?"Lanza el ancla por encima":t<.7f?"El ancla golpea el suelo":"La recoge arrastrandola por el suelo";break;
                case "new_auto_captain_whirl":
                    body.transform.position=new Vector3(-.5f,0,0);float turn=Step(t,.1f,.92f)*Mathf.PI*6;float radius=1+Step(t,.1f,.92f)*2.8f;var anchorEnd=body.transform.position+new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn))*radius+Vector3.up*.6f;Anchor(anchorEnd,turn*Mathf.Rad2Deg);Chain(body.transform.position+Vector3.up*.6f,anchorEnd);
                    if(active){Contact(anchorEnd,1);Slash(body.transform.position,radius,-turn*Mathf.Rad2Deg,metal);}beat="Gira el ancla tres veces, alargando la cadena en cada vuelta";break;
                case "new_auto_astro_orbits":
                    for(int i=0;i<3;i++){float release=.2f+i*.2f;var home=start+Vector3.up*1.8f+new Vector3(Mathf.Cos(i*2.1f+t*3),0,Mathf.Sin(i*2.1f+t*3))*1.1f;float q=Step(t,release,release+.3f);var at=Vector3.Lerp(home,aim+Vector3.up*.7f,q);if(q<1){Put(PrimitiveType.Sphere,at,Vector3.one*.28f,purple);for(int j=0;j<5;j++){float a=(j*72+t*300)*Mathf.Deg2Rad;Spike(at,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),.5f,.2f,metal);}}else if(active)Burst(aim,Step(t,release+.3f,release+.42f),purple,.65f);if(active&&q>.8f&&q<1)Contact(at,.8f);}
                    beat="Tres estrellas orbitan y salen disparadas una tras otra";break;
                case "new_auto_astro_meteors":
                    for(int i=0;i<3;i++){var land=aim+Vector3.forward*(i-1)*1.5f;float q=Step(t,.13f+i*.22f,.32f+i*.22f);if(q<1)WarningDisk(land,1);if(active&&q>0&&q<1){var at=land+new Vector3(-3,4,0)*(1-q);Ball(at,.4f,purple);Segment(at,at+new Vector3(-.8f,1,0),.13f,metal);}if(active&&q>=1){if(t<.45f+i*.22f)Contact(land,1.2f);Burst(land,Step(t,.32f+i*.22f,.52f+i*.22f),purple,1.5f);}}
                    beat="Tres meteoros diagonales barren la zona de atras hacia delante";break;
                case "new_auto_abyss_roll":
                    float roll=Step(t,.18f,.8f);body.transform.position=Vector3.Lerp(start,aim+Vector3.right,roll);body.transform.rotation=Quaternion.Euler(0,0,-roll*360);if(active){Contact(body.transform.position,1.5f);for(int i=0;i<5;i++)Spike(body.transform.position+Vector3.up*.4f+Vector3.forward*(i-2)*.45f,Vector3.up,.7f,.2f,frost);}beat="Enrosca el cuerpo y rueda aplastando una franja ancha";break;
                case "new_auto_abyss_breath":
                    body.transform.position=start+Vector3.up*Step(t,0,.22f)*.8f;
                    if(active&&t>.25f&&t<.9f)for(int i=0;i<35;i++){float q=Mathf.Repeat(i*.033f+t,1);float angle=(i%7-3)*8;var dir=Quaternion.Euler(0,angle,0)*Vector3.right;var at=start+dir*(.7f+q*6)+Vector3.up*(.7f+Mathf.Sin(i)*.2f);Spike(at,dir,.45f,.11f,frost);Contact(at,.55f);}
                    beat="Abre las mandibulas y mantiene un aliento de hielo ancho";break;
                case "new_auto_queen_blades":
                    for(int i=0;i<3;i++){float q=Step(t,.12f+i*.24f,.28f+i*.24f);var from=aim+new Vector3(-1.3f,0,(i-1)*1.2f);var tip=Vector3.Lerp(from+Vector3.up*2.4f,aim+Vector3.up*.3f,q);if(q<1)Blade(tip+Vector3.up*.7f,tip,frost,.16f);if(active&&q>.8f&&q<1){Contact(aim,1);Burst(aim,q,frost,.8f);}}
                    beat="Conjura tres espadas flotantes y las clava por turnos";break;
                case "new_auto_queen_avalanche":
                    for(int wave=0;wave<2;wave++)for(int i=0;i<7;i++){float q=Step(t,.1f+wave*.43f,.45f+wave*.43f);var from=new Vector3(-3,0,(i-3)*.85f);var to=new Vector3(4,0,(i-3)*.85f);var at=Vector3.Lerp(from,to,q);if(stage==0)Guide(from,to,warningColor);if(active&&q>0&&q<1){Put(PrimitiveType.Cube,at+Vector3.up*.5f,new Vector3(.7f,1,.7f),frost);Spike(at+Vector3.up*.9f,Vector3.up,.7f,.3f,frost);Contact(at,.65f);}}
                    beat="Dos frentes de hielo avanzan completos por el suelo";break;
                default:if(!DrawExpandedAutonomous(move,stage,t,out beat))throw new System.InvalidOperationException("Unknown autonomous study: "+move.pattern);break;
            }
            return true;
        }
    }
}
