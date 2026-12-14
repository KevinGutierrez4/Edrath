#if UNITY_EDITOR
using UnityEngine;

namespace Edrath.Veldrath.Tests
{
    // Offline explanations only. The target never attacks, moves or operates objects.
    public sealed partial class ProposedAttackVideoGallery
    {
        bool previewContact;
        string autonomousSubject;
        float autonomousScale;
        readonly Color warningColor=new Color(1,.68f,.15f);
        readonly Color impactColor=new Color(1,.24f,.12f);
        void Contact(Vector3 at,float radius)
        {
            if(at.y>2.1f+radius)return;
            var d=at-aim;d.y=0;if(d.sqrMagnitude<radius*radius)previewContact=true;
        }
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
        bool DrawAutonomousAttack(Subject subject,Move move,int stage,float p)
        {
            previewContact=false;if(!move.pattern.StartsWith("new_auto_"))return false;
            Feature(move.pattern);Feature("autonomous-no-player-action");
            float t=stage==0?0:stage==1?p:1;bool active=stage==1;
            var frost=new Color(.45f,.82f,1);var bark=new Color(.43f,.29f,.16f);var poison=new Color(.68f,.85f,.22f);var metal=new Color(.83f,.88f,.92f);var purple=new Color(.7f,.45f,.94f);
            if(autonomousSubject!=subject.id){autonomousSubject=subject.id;autonomousScale=(subject.boss?2.8f:2.2f)/Mathf.Max(.1f,body.sprite.bounds.size.y);}
            body.transform.localScale=Vector3.one*autonomousScale;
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
            // Deliberately no player movement, attack, dodge, parry or interaction.
            PlayerPawn(aim,0);pawn.transform.localScale*=1.25f;
            // Re-anchor feet after increasing only the preview sprite size.
            pawn.transform.position=aim-Vector3.up*pawn.sprite.bounds.min.y*pawn.transform.localScale.y;
            pawn.color=previewContact&&active?new Color(1,.32f,.22f):Color.white;
            if(previewContact&&active){Ring(aim+Vector3.up*.05f,.7f,0,impactColor,0);Feature("visual-contact-stationary-target");}
            string phase=stage==0?"PREPARA":stage==2?"RECUPERA":previewContact?"CONTACTO VISUAL":"EJECUTA";
            subtitle.text=move.name+" / "+phase;
            hint.text="BLANCO INMOVIL | ATAQUE AUTONOMO\n"+(stage==0?"Aviso: "+move.rule:stage==2?"Fin del ataque. El enemigo queda en recuperacion.":beat);
            // Fit the longest teaching caption without clipping the camera edges.
            if(hint.text.Length>125)hint.characterSize=.085f;else hint.characterSize=.1f;
            return true;
        }
    }
}
#endif
