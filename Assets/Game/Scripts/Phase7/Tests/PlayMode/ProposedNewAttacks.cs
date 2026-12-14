#if UNITY_EDITOR
using Edrath.ArtTests;
using Edrath.Character;
using NUnit.Framework;
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    public sealed partial class ProposedAttackVideoGallery
    {
        SpriteRenderer pawn;CharacterVisualLibrary pawnArt;Vector3 previousPawn;
        float Step(float p,float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,p));
        void PlayerPawn(Vector3 position,float p,bool strike=false,bool dodge=false)
        {
            if(pawn==null){pawnArt=Resources.Load<CharacterVisualLibrary>("CharacterVisualLibrary");Assert.NotNull(pawnArt);Assert.NotNull(pawnArt.Motion);pawn=new GameObject("Scripted response - existing protagonist art").AddComponent<SpriteRenderer>();pawn.gameObject.layer=31;pawn.transform.SetParent(root.transform,false);pawn.sharedMaterial=spriteMaterial;}
            var delta=position-previousPawn;bool moving=delta.sqrMagnitude>.00001f;int direction=delta.x<0?2:6;
            int frameIndex=Mathf.Clamp((int)(Mathf.Repeat(p*5,1)*8),0,7);
            pawn.sprite=(strike||dodge)&&pawnArt.Actions!=null?pawnArt.Actions.Frame(dodge?CharacterAction.Dodge:CharacterAction.Attack,direction,frameIndex):pawnArt.Motion.Frame(moving?PixelGait.Walk:PixelGait.Idle,direction,frameIndex);
            Assert.NotNull(pawn.sprite);float scale=1.7f/Mathf.Max(.1f,pawnArt.Motion.Frame(PixelGait.Idle,6,0).bounds.size.y);pawn.transform.localScale=Vector3.one*scale;pawn.transform.SetPositionAndRotation(position-Vector3.up*pawn.sprite.bounds.min.y*scale,Quaternion.Euler(0,camera.transform.eulerAngles.y,0));previousPawn=position;
            Ring(position+Vector3.up*.02f,.38f,0,new Color(.3f,.7f,.65f),0);
        }
        void Seal(Vector3 at,bool active,float amount=1)
        {
            var color=active?new Color(1,.72f,.3f):new Color(.4f,.5f,.55f);Ring(at+Vector3.up*.6f,.3f,amount,color,0);
            Spike(at+Vector3.up*.25f,Vector3.up,.7f*amount,.2f,color);
        }
        void CounterCut(Vector3 from,Vector3 at,float p)
        {var tip=Vector3.Lerp(from+Vector3.up,at+Vector3.up*.6f,p);Segment(from+Vector3.up,tip,.04f,new Color(.94f,.9f,.65f));}
        void Guide(Vector3 a,Vector3 b,Color color){for(int i=0;i<8;i++){var from=Vector3.Lerp(a,b,i/8f);var to=Vector3.Lerp(a,b,(i+.45f)/8f);Segment(from+Vector3.up*.025f,to+Vector3.up*.025f,.025f,color);}}
        bool DrawNewAttack(Subject subject,Move move,int stage,float p,Color danger)
        {
            if(DrawAutonomousAttack(subject,move,stage,p))return true;
            if(!move.pattern.StartsWith("new_")){if(pawn!=null)pawn.gameObject.SetActive(false);return false;}
            if(pawn!=null)pawn.gameObject.SetActive(true);Feature(move.pattern);
            bool fire=stage==1;float t=fire?p:stage==2?1:0;var player=aim;bool strike=false,dodge=false;
            var blue=new Color(.5f,.82f,1);var wood=new Color(.4f,.26f,.13f);var gold=new Color(.95f,.64f,.2f);var violet=new Color(.7f,.5f,.85f);
            string beat="Observar la preparacion";
            switch(move.pattern)
            {
                case "new_wolf_bait":
                    body.transform.position=start-Vector3.right*Step(t,0,.25f);player=Vector3.Lerp(aim,start+Vector3.right*1.8f,Step(t,.08f,.35f));
                    Guide(start+Vector3.right*1.8f,start+new Vector3(1.8f,0,-1.8f),danger);
                    if(t>.35f){var from=start-Vector3.right;var target=start+Vector3.right*1.8f;body.transform.position=Vector3.Lerp(from,target,Step(t,.4f,.68f))+Vector3.forward*Mathf.Sin(Step(t,.4f,.68f)*Mathf.PI)*1.4f;player+=Vector3.back*Step(t,.48f,.68f)*1.8f;dodge=t>.48f&&t<.68f;}
                    beat=t<.35f?"El lobo retrocede y atrae":t<.7f?"Emboscada lateral; el jugador se aparta":"Fallo de la emboscada: oportunidad de castigo";break;
                case "new_bark_anchor":
                    var brace=start+Vector3.back*1.4f;Root(start,brace,1,.2f,new Color(.4f,.7f,.2f));
                    for(int i=-1;i<=1;i++)Put(PrimitiveType.Cube,start+Vector3.right*.65f+Vector3.forward*i*.55f+Vector3.up,new Vector3(.18f,1.8f,.5f),wood);
                    player=Vector3.Lerp(aim,brace+Vector3.back*.6f,Step(t,.08f,.55f));Seal(brace,t<.68f);if(t>.55f){strike=t<.75f;CounterCut(player,brace,Step(t,.55f,.7f));if(t>.7f){for(int i=0;i<3;i++)Spike(start+Vector3.up,Quaternion.Euler(0,i*120,0)*Vector3.right,.6f,.2f,wood);body.transform.localRotation=Quaternion.Euler(0,0,-14);}}
                    beat=t<.5f?"Frente protegido; el jugador rodea":"Se corta el apoyo: la defensa cede";break;
                case "new_spore_latch":
                    if(t<.3f)Put(PrimitiveType.Sphere,Vector3.Lerp(start,aim,Step(t,.03f,.28f))+Vector3.up,Vector3.one*.3f,violet);
                    player=aim+Vector3.back*Step(t,.48f,.67f)*2;dodge=t>.48f&&t<.67f;var seed=t<.5f?player+Vector3.up*.8f:aim+Vector3.up*.15f;
                    if(t>.28f&&t<.82f){Put(PrimitiveType.Sphere,seed,Vector3.one*(.2f+Mathf.Sin(t*50)*.05f),violet);Ring(seed,.28f,0,gold,0);}if(t>.8f)Cloud(aim,1,t,violet,28);
                    beat=t<.3f?"Vaina adherente":t<.5f?"El brote avisa con una pulsacion":t<.8f?"La esquiva desprende la vaina":"El brote queda lejos del portador";break;
                case "new_stalker_molt":
                    Root(start,start+Vector3.up*1.7f,1,.13f,new Color(.4f,.65f,.2f));Ghost(start,.35f);
                    var exit=new Vector3(2,0,2);Ring(exit+Vector3.up*.03f,.7f,p,danger,0);
                    body.transform.position=Vector3.Lerp(start,exit,Step(t,.22f,.42f));body.color=new Color(1,1,1,t>.22f&&t<.35f?.15f:1);
                    player=aim+Vector3.back*Step(t,.4f,.65f)*1.7f;if(t>.55f){Root(start,start+Vector3.right*1.5f,Step(t,.55f,.8f),.15f,gold);Spike(exit+Vector3.up,Vector3.back,Step(t,.48f,.7f)*1.7f,.18f,wood);}
                    beat=t<.3f?"Queda una envoltura vacia":t<.55f?"La salida lateral se anuncia":"Emboscada lateral y estallido de la muda";break;
                case "new_druid_return":
                    var orb=start+Vector3.right*1.4f+Vector3.up;Put(PrimitiveType.Sphere,orb,Vector3.one*(t>.3f&&t<.65f?.75f:.4f),new Color(.45f,.65f,.2f));
                    if(t<.32f)Put(PrimitiveType.Sphere,Vector3.Lerp(aim+Vector3.up,orb,Step(t,.06f,.32f)),Vector3.one*.16f,gold);
                    if(t>.32f&&t<.65f)for(int i=0;i<5;i++)Spike(orb,Quaternion.Euler(0,i*72+t*180,0)*Vector3.right,.45f,.15f,gold);
                    if(t>.65f)Put(PrimitiveType.Sphere,Vector3.Lerp(orb,aim+Vector3.up,Step(t,.65f,.9f)),Vector3.one*.3f,gold);
                    player=aim+Vector3.back*Step(t,.69f,.84f)*1.7f;dodge=t>.69f&&t<.84f;beat=t<.32f?"La semilla captura el proyectil":t<.65f?"Carga visible: se puede interrumpir de cerca":"Devuelve la carga a la posicion comprometida";break;
                case "new_beast_pressure":
                    var core=start+Vector3.up*1.1f;Put(PrimitiveType.Sphere,core,Vector3.one*(.25f+Step(t,.05f,.45f)*.5f),gold);
                    for(int i=0;i<2;i++){float time=.12f+i*.2f;if(t>time&&t<time+.1f)CounterCut(aim,start,Step(t,time,time+.1f));}
                    player=Vector3.Lerp(aim,start+Vector3.back*1.8f,Step(t,.45f,.66f));if(t>.58f&&t<.85f)for(int i=0;i<20;i++){float x=Mathf.Repeat(t*3+i*.047f,1);Put(PrimitiveType.Sphere,core+Vector3.right*(.5f+x*5)+Vector3.forward*Mathf.Sin(i)*.3f,Vector3.one*.19f,gold);}
                    strike=t>.87f;beat=t<.45f?"Dos impactos llenan el nucleo":t<.85f?"Ventila al frente; el jugador rodea":"Exhausta y expuesta por detras";break;
                case "new_frost_flank":
                    float orbit=Step(t,.05f,.45f)*Mathf.PI;var around=aim+new Vector3(-Mathf.Cos(orbit)*2.5f,0,Mathf.Sin(orbit)*2.5f);body.transform.position=t<.45f?around:Vector3.Lerp(aim+Vector3.right*2.5f,aim+Vector3.left*.5f,Step(t,.53f,.78f));
                    for(int i=0;i<9;i++){float a=i/8f*Mathf.PI;Put(PrimitiveType.Sphere,aim+new Vector3(-Mathf.Cos(a)*2.5f,.04f,Mathf.Sin(a)*2.5f),new Vector3(.15f,.04f,.3f),blue);}
                    player=aim+Vector3.back*Step(t,.57f,.75f)*1.8f;dodge=t>.57f&&t<.75f;beat=t<.45f?"Rodea dejando huellas":t<.55f?"Fija la acometida lateral":"El jugador sale de la linea fijada";break;
                case "new_knight_riposte":
                    var blade=start+Vector3.up;Spike(blade,new Vector3(1,1,0),1.3f,.16f,new Color(.8f,.85f,.9f));Seal(start+Vector3.right*.5f,true);
                    player=Vector3.Lerp(aim,start+Vector3.right*1.5f,Step(t,.1f,.3f));strike=t>.27f&&t<.4f;if(strike)CounterCut(player,start,Step(t,.27f,.4f));
                    if(t>.43f){Spike(start+Vector3.up,Vector3.right,Step(t,.43f,.65f)*2,.2f,blue);player+=Vector3.back*Step(t,.46f,.65f)*1.6f;dodge=t<.65f;}
                    beat=t<.27f?"Guardia de respuesta anunciada":t<.43f?"Un ataque visible la provoca":t<.7f?"Estocada comprometida; se esquiva":"El contraataque fallido deja recuperacion";break;
                case "new_spectre_tether":
                    var pillar=new Vector3(1,0,-1);Put(PrimitiveType.Cylinder,pillar+Vector3.up, new Vector3(.7f,1,.7f),new Color(.4f,.45f,.5f));player=Vector3.Lerp(aim,new Vector3(.5f,0,-2.1f),Step(t,.18f,.65f));
                    if(t<.68f)Segment(start+Vector3.up,player+Vector3.up,.035f+t*.035f,violet);else{body.color=new Color(.8f,.85f,1,.5f);Ghost(start+Vector3.right*.3f,.3f);}
                    beat=t<.2f?"El espectro establece el vinculo":t<.68f?"Se busca cobertura para cortar la vision":"El vinculo se rompe; queda vulnerable";break;
                case "new_worm_plates":
                    var plates=new[]{new Vector3(.5f,0,0),new Vector3(2,0,1.3f),new Vector3(3.5f,0,0)};
                    for(int i=0;i<3;i++){bool armed=t>.12f+i*.14f;Put(PrimitiveType.Cylinder,plates[i]+Vector3.up*.025f,new Vector3(.8f,.025f,.8f),armed?blue:danger);if(i==0&&t>.48f&&t<.75f)for(int j=0;j<5;j++)Spike(plates[i]+Quaternion.Euler(0,j*72,0)*Vector3.right*.3f,Vector3.up,1,.18f,blue);}
                    player=t<.5f?Vector3.Lerp(aim,plates[0],Step(t,.25f,.5f)):Vector3.Lerp(plates[0],new Vector3(3,0,-1.5f),Step(t,.5f,.8f));dodge=t>.5f&&t<.65f;beat=t<.48f?"Las placas se arman una a una":t<.75f?"Se provoca una placa y se esquiva":"Se atraviesa el flanco sin placas";break;
                case "new_colossus_boulder":
                    var cover=new Vector3(2.6f,0,.3f);Put(PrimitiveType.Cylinder,cover+Vector3.up,new Vector3(.7f,1,.7f),new Color(.35f,.4f,.45f));var rock=t<.3f?start+Vector3.up*(.4f+Step(t,0,.3f)*1.8f):Vector3.Lerp(start+Vector3.up*2.2f,cover+Vector3.up*.6f,Step(t,.3f,.67f));
                    if(t<.67f)Put(PrimitiveType.Sphere,rock,Vector3.one*1.1f,blue);else for(int i=-2;i<=2;i++)Spike(cover+Vector3.up*.4f+new Vector3(1,0,i*.7f)*Step(t,.67f,.92f),new Vector3(1,.2f,i*.4f),.6f,.22f,blue);
                    player=Vector3.Lerp(aim,new Vector3(3.2f,0,-.7f),Step(t,.27f,.55f));beat=t<.3f?"Arranca el bloque del suelo":t<.67f?"Se usa una columna como cobertura":"El bloque se rompe; evitar los flancos";break;
                case "new_priest_vow":
                    var ally=new Vector3(.3f,0,1.3f);Ghost(ally,.8f);var conduit=new Vector3(-1.2f,0,1.1f);Seal(conduit,t<.65f);if(t<.65f){Segment(start+Vector3.up,ally+Vector3.up,.08f,blue);for(int i=0;i<6;i++)Spike(ally+Quaternion.Euler(0,i*60,0)*Vector3.right*.6f,Vector3.up,1.1f,.15f,blue);}
                    player=Vector3.Lerp(aim,conduit+Vector3.back*.8f,Step(t,.16f,.56f));strike=t>.56f&&t<.7f;if(strike)CounterCut(player,conduit,Step(t,.56f,.7f));beat=t<.5f?"El aliado recibe proteccion por el conducto":t<.7f?"El jugador corta el conducto cercano":"La proteccion se apaga y el sacerdote queda expuesto";break;
                case "new_vigia_gallows":
                    var support=new Vector3(.2f,0,2);Root(support,new Vector3(.2f,3,0),1,.18f,wood);Root(new Vector3(.2f,0,-2),new Vector3(.2f,3,0),1,.18f,wood);Seal(support,t<.52f);
                    var mass=new Vector3(.2f,3,0);if(t>.52f)mass=Vector3.Lerp(mass,new Vector3(-1,0,1),Step(t,.52f,.8f));Put(PrimitiveType.Sphere,mass,Vector3.one*1.2f,wood);
                    player=Vector3.Lerp(aim,support+Vector3.right*.7f,Step(t,.05f,.4f));strike=t>.4f&&t<.55f;if(strike)CounterCut(player,support,Step(t,.4f,.55f));player+=Vector3.right*Step(t,.55f,.75f);beat=t<.4f?"Piedra suspendida; el apoyo es vulnerable":t<.55f?"Se corta un apoyo lateral":"La caida cambia y abre al guardian";break;
                case "new_vigia_pact":
                    for(int i=0;i<3;i++){var tree=new Vector3(.5f,0,(i-1)*2.2f);Root(tree,tree+Vector3.up*2,1,.2f,wood);Seal(tree,i==0&&t<.6f);if(i!=0||t<.6f)Root(start,tree,1,.08f,new Color(.6f,.8f,.3f));}
                    var cut=new Vector3(.5f,0,-2.2f);player=Vector3.Lerp(aim,cut+Vector3.right*.8f,Step(t,.1f,.5f));strike=t>.5f&&t<.66f;if(strike)CounterCut(player,cut,Step(t,.5f,.65f));if(t>.65f){player=Vector3.Lerp(cut+Vector3.right*.8f,start+Vector3.back*1.5f,Step(t,.65f,.95f));body.color=new Color(.7f,.7f,.5f);}
                    beat=t<.5f?"Tres fuentes sostienen la armadura":t<.66f?"Se rompe un enlace":"El hueco creado permite llegar al Vigia";break;
                case "new_widow_threads":
                    Vector3 knotA=new Vector3(1,0,-2),knotB=new Vector3(1,0,2);Seal(knotA,t<.65f);Seal(knotB,false);if(t<.65f){Segment(knotA+Vector3.up*.7f,knotB+Vector3.up*.7f,.035f,violet);Put(PrimitiveType.Sphere,Vector3.Lerp(knotB,knotA,Step(t,.15f,.6f))+Vector3.up*.7f,Vector3.one*.25f,violet);}
                    player=Vector3.Lerp(aim,knotA+Vector3.right*.6f,Step(t,.12f,.5f));strike=t>.5f&&t<.67f;if(strike)CounterCut(player,knotA,Step(t,.5f,.65f));beat=t<.5f?"El nudo perseguidor cierra el hilo":t<.67f?"Se corta el anclaje":"El hilo colapsa antes del agarre";break;
                case "new_widow_memory":
                    var route=new[]{aim,new Vector3(2,0,2),new Vector3(0,0,2),new Vector3(0,0,-1)};int segment=Mathf.Clamp((int)(Step(t,.05f,.45f)*3),0,2);float local=Mathf.Repeat(Step(t,.05f,.45f)*3,1);player=t<.45f?Vector3.Lerp(route[segment],route[segment+1],local):new Vector3(1,0,-2);
                    for(int i=0;i<3;i++)Guide(route[i],route[i+1],danger);
                    if(t>.52f){float chase=Step(t,.52f,.95f)*2.99f;int at=Mathf.Clamp((int)chase,0,2);Ghost(Vector3.Lerp(route[at],route[at+1],Mathf.Repeat(chase,1)),.65f);}
                    beat=t<.45f?"La Viuda registra las huellas":t<.52f?"La ruta queda fijada":"El eco repite la ruta; el jugador toma otra salida";break;
                case "new_grave_procession":
                    for(int i=-2;i<=2;i++){var coffin=new Vector3(-.5f+Step(t,.1f,.9f)*3,0,i*1.15f);if(i==0&&t>.58f)continue;Put(PrimitiveType.Cube,coffin+Vector3.up*.5f,new Vector3(.8f,1,.85f),new Color(.3f,.25f,.29f));if(i==0)Seal(coffin,true);}
                    player=aim+Vector3.back*.15f;strike=t>.42f&&t<.6f;if(strike)CounterCut(player,new Vector3(1,0,0),Step(t,.42f,.6f));if(t>.6f)player=Vector3.Lerp(aim,new Vector3(-1,0,0),Step(t,.6f,.9f));beat=t<.42f?"La procesion ocupa el ancho":t<.6f?"Se rompe el sello debil":"Se cruza por el ataud destruido";break;
                case "new_grave_lungs":
                    for(int i=0;i<3;i++){var vent=new Vector3(1,0,(i-1)*2.1f);Put(PrimitiveType.Cylinder,vent+Vector3.up*.2f,new Vector3(.8f,.2f,.8f),wood);if(i==0)Seal(vent,t<.57f);if(t>.6f&&i!=0)Cloud(vent,1.2f,t,violet,25);if(t<.5f)for(int j=0;j<7;j++)Put(PrimitiveType.Sphere,Vector3.Lerp(vent+Vector3.right*2,vent,Mathf.Repeat(j*.14f+t,1))+Vector3.up*.4f,Vector3.one*.12f,violet);}
                    var refuge=new Vector3(1,0,-2.1f);player=Vector3.Lerp(aim,refuge,Step(t,.12f,.45f));strike=t>.45f&&t<.58f;if(strike)CounterCut(player,refuge,Step(t,.45f,.56f));beat=t<.45f?"Los pulmones aspiran polen":t<.6f?"Se sella un conducto":"El conducto sellado conserva aire respirable";break;
                case "new_stag_catch":
                    var antlers=start+Vector3.up*1.9f;if(t<.3f)Put(PrimitiveType.Sphere,Vector3.Lerp(aim+Vector3.up,antlers,Step(t,.05f,.3f)),Vector3.one*.17f,blue);else if(t<.66f){Put(PrimitiveType.Sphere,antlers,Vector3.one*(.25f+Mathf.Sin(t*35)*.05f),blue);Ring(antlers,.4f,p,gold,150);}else Put(PrimitiveType.Sphere,Vector3.Lerp(antlers,aim+Vector3.up,Step(t,.66f,.9f)),Vector3.one*.3f,blue);
                    player=aim+Vector3.back*Step(t,.65f,.85f)*1.7f;dodge=t>.65f&&t<.85f;beat=t<.3f?"La cornamenta intercepta":t<.66f?"Retiene la carga: hay tiempo para acercarse":"Devuelve la carga a la posicion anterior";break;
                case "new_stag_bound":
                    Vector3 postA=new Vector3(-1,0,2),postB=new Vector3(-1,0,-2);for(int i=0;i<2;i++){var post=i==0?postA:postB;Root(post,post+Vector3.up*2,1,.2f,wood);if(t<.65f)Root(start+Vector3.up*1.5f,post+Vector3.up*1.5f,1,.07f,wood);}
                    player=Vector3.Lerp(aim,postA+Vector3.right*.6f,Step(t,.08f,.4f));body.transform.position=Vector3.Lerp(start,postA,Step(t,.42f,.66f));if(t>.48f)player+=Vector3.right*Step(t,.48f,.67f)*1.7f;if(t>.66f)body.transform.localRotation=Quaternion.Euler(0,0,-28);dodge=t>.48f&&t<.67f;beat=t<.4f?"La cornamenta queda atada":t<.66f?"Se ceba la carga contra el apoyo":"La atadura rota derriba al Ciervo";break;
                case "new_captain_board":
                    var mast=new Vector3(-.5f,0,2);Segment(mast,mast+Vector3.up*3.3f,.12f,wood);Anchor(mast+Vector3.up*3,0);
                    float swing=Step(t,.18f,.72f);body.transform.position=Vector3.Lerp(start,aim,swing)+Vector3.forward*Mathf.Sin(swing*Mathf.PI)*1.5f+Vector3.up*Mathf.Sin(swing*Mathf.PI)*1.8f;Chain(mast+Vector3.up*3.2f,body.transform.position+Vector3.up);
                    Ring(aim+Vector3.up*.03f,1,p,danger,0);player=aim+Vector3.back*Step(t,.35f,.62f)*1.7f;dodge=t>.35f&&t<.62f;beat=t<.18f?"El ancla se fija al mastil":t<.72f?"Abordaje en arco; se evita el aterrizaje":"Cae lejos del jugador y debe recuperarse";break;
                case "new_captain_ballast":
                    var ballast=new Vector3(.5f,0,0);Anchor(ballast,0);Seal(ballast,t<.72f);float rotation=Step(t,.1f,.7f)*Mathf.PI*2;body.transform.position=ballast+new Vector3(Mathf.Cos(rotation)*2.7f,0,Mathf.Sin(rotation)*2.7f);if(t<.72f)Chain(ballast+Vector3.up*.5f,body.transform.position+Vector3.up*.5f);
                    player=Vector3.Lerp(aim,ballast+Vector3.right*.6f,Step(t,.3f,.6f));strike=t>.6f&&t<.75f;if(strike)CounterCut(player,ballast,Step(t,.6f,.73f));if(t>.74f)body.transform.localRotation=Quaternion.Euler(0,0,18);beat=t<.3f?"El lastre fija el centro del barrido":t<.6f?"El jugador entra al espacio central":t<.75f?"Se rompe el ancla":"La cadena se suelta y corta la secuencia";break;
                case "new_astro_prism":
                    var prism=new Vector3(1,0,1);Spike(prism,Vector3.up,1.8f,.7f,violet);var mirror=Put(PrimitiveType.Cube,aim+Vector3.forward*1.5f+Vector3.up*.8f,new Vector3(.12f,1.6f,.8f),blue);mirror.transform.rotation=Quaternion.Euler(0,35+Step(t,.35f,.55f)*75,0);Seal(aim+Vector3.forward*1.5f,t<.55f);
                    player=Vector3.Lerp(aim,aim+Vector3.forward*1.5f,Step(t,.12f,.35f));strike=t>.35f&&t<.55f;if(t>.58f){Segment(start+Vector3.up,prism+Vector3.up,.1f,violet);Segment(prism+Vector3.up,aim+Vector3.forward*1.5f+Vector3.up,.1f,violet);Segment(aim+Vector3.forward*1.5f+Vector3.up,start+Vector3.up,.08f,gold);player+=Vector3.back*Step(t,.55f,.7f);body.color=new Color(.7f,.7f,.85f);}
                    beat=t<.35f?"El prisma almacena la descarga":t<.58f?"Se orienta el espejo cercano":"El rayo regresa hacia su origen";break;
                case "new_astro_lens":
                    var lens=new Vector3(.5f,0,0);Ring(lens+Vector3.up,.8f,p,violet,0);Vector3 last=start+Vector3.up;
                    for(int i=1;i<20;i++){float q=i/19f;var next=new Vector3(-3+q*7,1,Mathf.Sin(q*Mathf.PI)*2.1f);Segment(last,next,.02f,danger);last=next;}
                    if(fire){float q=Step(t,.2f,.9f);var star=new Vector3(-3+q*7,1,Mathf.Sin(q*Mathf.PI)*2.1f);for(int i=0;i<5;i++)Spike(star,Quaternion.Euler(0,i*72+t*150,0)*Vector3.right,.45f,.12f,blue);}
                    player=Vector3.Lerp(aim,new Vector3(.6f,0,-.7f),Step(t,.25f,.6f));beat=t<.2f?"La lente deforma la trayectoria anunciada":t<.6f?"Se cruza hacia el interior de la curva":"La estrella pasa por el arco exterior";break;
                case "new_abyss_inhale":
                    for(int i=0;i<14;i++){float q=Mathf.Repeat(i*.071f+t*1.5f,1);var at=Vector3.Lerp(aim+new Vector3(2,0,Mathf.Sin(i)*1.5f),start,q);Put(PrimitiveType.Sphere,at+Vector3.up*.25f,Vector3.one*.18f,blue);}
                    var tooth=start+Vector3.right*.9f+Vector3.back;Spike(tooth,Vector3.up,1.3f,.35f,blue);Seal(tooth,t<.7f);
                    player=t<.35f?Vector3.Lerp(aim,new Vector3(.4f,0,-.5f),Step(t,.1f,.35f)):Vector3.Lerp(new Vector3(.4f,0,-.5f),tooth+Vector3.back*.6f,Step(t,.35f,.65f));strike=t>.65f&&t<.76f;if(strike)CounterCut(player,tooth,Step(t,.65f,.74f));if(t>.75f)body.transform.localRotation=Quaternion.Euler(0,0,-12);beat=t<.35f?"La garganta aspira escombros":t<.65f?"Se avanza por el lateral":t<.76f?"Se rompe el colmillo":"Cesa la aspiracion y queda expuesto";break;
                case "new_abyss_anchor":
                    var hook=new Vector3(1,0,1.5f);Anchor(hook,0);Chain(hook,new Vector3(4,0,2));Ring(hook+Vector3.up*.03f,1,p,danger,0);
                    player=t<.38f?Vector3.Lerp(aim,hook,Step(t,.08f,.38f)):hook+Vector3.back*Step(t,.4f,.6f)*1.9f;dodge=t>.4f&&t<.6f;
                    if(t>.48f){body.transform.position=hook+Vector3.up*Mathf.Sin(Step(t,.48f,.7f)*Mathf.PI)*.6f;Chain(hook+Vector3.up,body.transform.position+Vector3.up*1.6f);if(t>.7f)body.transform.localRotation=Quaternion.Euler(0,0,-12);}
                    beat=t<.38f?"Se lleva la marca hacia el ancla":t<.6f?"El objetivo queda fijo; se esquiva":"Engulle el ancla y la cadena retiene la cabeza";break;
                case "new_queen_echo":
                    var echoAt=new Vector3(.5f,0,1.5f);PlayerEcho(echoAt,t);var endpoint=aim+Vector3.up;
                    if(t>.28f&&t<.65f){Spike(echoAt+Vector3.up,(endpoint-echoAt-Vector3.up).normalized,Step(t,.28f,.55f)*2.5f,.15f,blue);Guide(echoAt,aim,danger);}
                    player=t<.4f?aim:Vector3.Lerp(aim,start+Vector3.back*1.1f,Step(t,.4f,.78f));strike=t>.8f;beat=t<.28f?"El eco del portador toma forma":t<.65f?"El eco compromete su tecnica":"El jugador pasa por el flanco y presiona a la Reina";break;
                case "new_queen_tombs":
                    for(int i=0;i<3;i++){var tomb=new Vector3(.5f,0,(i-1)*2);Put(PrimitiveType.Cube,tomb+Vector3.up*.35f,new Vector3(1,.7f,1.3f),new Color(.32f,.42f,.5f));int active=Mathf.Clamp((int)(t*3),0,2);Seal(tomb,i==active&&t<.7f);if(fire&&i==active&&t<.7f){if(i==0)Spike(tomb+Vector3.up,Vector3.right,1.5f,.16f,blue);if(i==1)IceFan(tomb,3,Mathf.Repeat(t*3,1),20,true);if(i==2)Ring(tomb+Vector3.up*.4f,1.5f,p,blue,90);}}
                    var focus=new Vector3(.5f,0,0);player=Vector3.Lerp(aim,focus+Vector3.back*.7f,Step(t,.32f,.57f));strike=t>.57f&&t<.72f;if(strike)CounterCut(player,focus,Step(t,.57f,.7f));if(t>.72f){body.color=new Color(.65f,.7f,.85f);player=Vector3.Lerp(focus,start+Vector3.right,Step(t,.72f,.95f));}
                    beat=t<.32f?"Los sepulcros anuncian su orden":t<.57f?"Se busca el sello que va a activarse":t<.72f?"Se rompe el sello activo":"La cadena se interrumpe: la Reina queda expuesta";break;
                default:throw new System.InvalidOperationException("Unknown new attack scenario: "+move.pattern);
            }
            if(stage==2)beat="Recuperacion y oportunidad de contraataque";
            hint.text="RESPUESTA GUIADA | SIN DANO REAL\n"+beat;
            PlayerPawn(player,p,strike,dodge);return true;
        }
        void PlayerEcho(Vector3 at,float t)
        {
            if(pawnArt==null)pawnArt=Resources.Load<CharacterVisualLibrary>("CharacterVisualLibrary");
            if(pawnArt==null||pawnArt.Motion==null)return;
            // Reuse the ghost pool, temporarily pointing it at an existing protagonist frame.
            var original=body.sprite;var color=body.color;body.sprite=pawnArt.Actions!=null?pawnArt.Actions.Frame(CharacterAction.Attack,6,Mathf.Clamp((int)(t*7),0,7)):pawnArt.Motion.Frame(PixelGait.Idle,6,0);Ghost(at,.6f);body.sprite=original;body.color=color;
        }
    }
}
#endif
