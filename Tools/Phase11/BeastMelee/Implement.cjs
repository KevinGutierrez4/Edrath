const fs=require('fs'),path=require('path');
const base='.phase-evidence/XalkoraBeastMelee_20261208';
if(fs.existsSync(base+'/Before/Manifest.json'))throw Error('Never overwrite checkpoint');
fs.mkdirSync(base+'/Before',{recursive:true});
const files=['Assets/Game/Scripts/Phase11/Combat/XalkoraRepertoire.cs','Assets/Game/Scripts/Phase11/Combat/XalkoraAttackChoreography.cs','Assets/Game/Scripts/Phase11/Runtime/XalkoraCreatureMotion.cs','Assets/Game/Scripts/Phase11/Runtime/XalkoraOriginalAttackReview.cs','Assets/Game/Scripts/Phase11/Tests/EditMode/XalkoraOriginalAttackTests.cs','Assets/Game/Scripts/Phase11/Editor/XalkoraOriginalAttackBuild.cs'];
for(const p of files){const to=base+'/Before/'+p;fs.mkdirSync(path.dirname(to),{recursive:true});fs.copyFileSync(p,to);}fs.writeFileSync(base+'/Before/Manifest.json',JSON.stringify(files,null,2));
const edit=(p,fn)=>{const before=fs.readFileSync(p,'utf8'),after=fn(before);if(before===after)throw Error('No change '+p);fs.writeFileSync(p,after);};
edit(files[0],s=>{
 s=s.replace('new[]{"suture","zipper"}','new[]{"hunter_hook","hunter_cross"}').replace('new[]{"forktail","split_maw"}','new[]{"chimera_tail","chimera_bite"}').replace('new[]{"timber_rack","bark_mill","living_corridor"}','new[]{"devo_hammer","devo_shoulder","devo_trample"}');
 s=s.replace('new[]{"Sutura de lianas","Cremallera de espinas"}','new[]{"Garfio de zarza","Tijera del acechador"}').replace('new[]{"Cola bífida","Mandíbula hendida"}','new[]{"Barrido de cola astillada","Mordida de doble mandíbula"}').replace('new[]{"Costillar de madera","Molinillo de corteza","El corredor que mastica"}','new[]{"Mazazo de tronco","Costado de corteza","La tierra bajo sus patas"}');
 s=s.replace('new[]{"Salir lateralmente antes de que la sutura cierre","Cruzar detrás de la punta que cose"}','new[]{"Esquivar hacia el flanco sin garra; castigar el brazo extendido","Retroceder del primer corte y entrar tras el segundo"}').replace('new[]{"Buscar la costura entre las dos colas","Evitar los dos lóbulos; conservar la hendidura central"}','new[]{"Alejarse del arco corto de la cola o entrar al flanco opuesto","Salir de delante de la cabeza antes de que cierre la mandíbula"}').replace('new[]{"Salir de los dientes laterales del costillar","Pasar detrás del rodillo de corteza","Seguir el hueco que atraviesa el corredor vivo"}','new[]{"Salir de debajo de los brazos elevados y castigar el mazazo","Rodear su costado cuando carga el hombro","Retirarse de sus tres pisotones; volver durante el agotamiento"}');
 s=s.replace('public static EnemyAttackDefinition[] Create', 'public static bool IsBeast(string id)=>id=="xalkora:cazador-lianas"||id=="xalkora:quimera-jungla"||id=="xalkora:devorarramas";\n        public static EnemyAttackDefinition[] Create');
 s=s.replace('if(k==0){result[i].Affliction=EnemyAffliction.Root;result[i].StatusDuration=.65f;}',`if(IsBeast(p.Id))
                {
                    // Root-owned close combat: no ranged fallback, no target-position spawns.
                    var a=result[i];a.Range=k==0?(i==0?2.1f:2.4f):k==4?(i==0?2.8f:2.7f):i==2?3.5f:3.3f;
                    a.Windup=k==0?(i==0?.85f:1.05f):k==4?(i==0?1.15f:1.05f):i==2?2.2f:1.55f;
                    a.ActiveSeconds=k==0?(i==0?.65f:1.25f):k==4?(i==0?.95f:.8f):i==2?2.6f:1.15f;
                    a.Recovery=k==0?1.25f:k==4?1.65f:i==2?3.1f:2.25f;
                    a.Cooldown=k==0?2.2f:k==4?3.1f:i==2?14:4.8f;
                    a.Kind=DamageKind.Physical;a.DefenseDamage=k==6?(i==2?30:22):k==4?12:7;
                }`);
 return s;
});
edit(files[1],s=>{
 s=s.replace('var target=aim;float d=target.x-start.x;','var target=aim;float d=target.x-start.x;\n            if(DrawXalkoraBeast(id,stage,t,tell))return true;');
 for(const [a,b] of [['suture','acid_rill'],['forktail','procession'],['timber_rack','resin_shuttle']]){
 const begin=s.indexOf('                case "'+a+'":'),end=s.indexOf('                case "'+b+'":',begin);if(begin<0||end<0)throw Error(a);s=s.slice(0,begin)+s.slice(end);
 }
 const tail=s.lastIndexOf('    }');
 return s.slice(0,tail)+`
        // All coordinates are measured from the creature, never from the committed target.
        // The telegraph is the footprint of a limb, not a magical attack across the room.
        bool DrawXalkoraBeast(string id,int stage,float t,Color tell)
        {
            bool active=stage==1;Color bark=new Color(.39f,.30f,.12f),edge=new Color(.85f,.72f,.38f);
            switch(id)
            {
                case "hunter_hook": case "hunter_cross":
                {
                    bool cross=id=="hunter_cross";int beats=cross?2:1;
                    for(int hit=0;hit<beats;hit++)
                    {
                        float begin=cross?(hit==0?.12f:.56f):.20f,end=cross?(hit==0?.36f:.82f):.68f;
                        float q=Step(t,begin,end),a=Mathf.Lerp(hit==0?-65:65,hit==0?65:-65,q)*Mathf.Deg2Rad,r=cross?1.85f:1.6f;
                        if(stage==0)XkCurve(start,r,hit==0?-65:0,65,.08f,tell,false,.025f);
                        if(active&&t>begin&&t<end)for(int claw=0;claw<3;claw++)
                        {
                            var tip=start+new Vector3(Mathf.Cos(a)*r,.65f+claw*.19f,Mathf.Sin(a)*r);
                            var heel=tip-new Vector3(.4f,0,0);XkTube(heel,tip,.055f,edge,false);Contact(tip,.30f);
                            Segment(start+new Vector3(.25f,1,hit==0?-.4f:.4f),heel,.075f,bark);
                        }
                    }
                    break;
                }
                case "chimera_tail":
                {
                    if(stage==0)XkCurve(start,2.3f,-100,200,.07f,tell,false,.025f);
                    float a=Mathf.Lerp(-100,100,Step(t,.14f,.8f))*Mathf.Deg2Rad;
                    if(active&&t>.14f&&t<.8f){var tip=start+new Vector3(Mathf.Cos(a)*2.3f,.6f,Mathf.Sin(a)*2.3f);var bend=start+(tip-start)*.55f+Vector3.up*.45f;XkTube(start+Vector3.up*.6f,bend,.16f,bark,false);XkTube(bend,tip,.21f,bark,true);for(int j=0;j<3;j++)Spike(tip+Vector3.up*j*.15f,Vector3.up,.4f,.11f,edge);}
                    break;
                }
                case "chimera_bite":
                {
                    if(stage==0){Guide(start+new Vector3(.8f,0,-.55f),start+new Vector3(2.6f,0,-.55f),tell);Guide(start+new Vector3(.8f,0,.55f),start+new Vector3(2.6f,0,.55f),tell);}
                    if(active&&t>.18f&&t<.68f)for(int side=-1;side<=1;side+=2){float opening=Mathf.Lerp(.7f,.05f,Step(t,.18f,.56f));var jaw=start+new Vector3(2.25f,.65f,side*opening);XkTube(start+new Vector3(.8f,.85f,side*.4f),jaw,.13f,bark,false);for(int tooth=0;tooth<4;tooth++)Spike(jaw+Vector3.left*tooth*.22f,-Vector3.forward*side,.24f,.08f,edge);if(t>.4f)Contact(jaw,.42f);}
                    break;
                }
                case "devo_hammer":
                {
                    if(stage==0)XkCurve(start+Vector3.right*2.6f,1,0,360,.07f,tell,false,.025f);
                    if(active&&t>.16f&&t<.7f)for(int side=-1;side<=1;side+=2){float h=Mathf.Lerp(2.8f,.35f,Step(t,.16f,.48f));var fist=start+new Vector3(2.6f,h,side*.48f);XkTube(start+new Vector3(.3f,2.3f,side*.65f),fist,.24f,bark,false);XkBud(fist,.55f,bark,false);if(t>.43f&&t<.65f)Contact(fist,.68f);}
                    break;
                }
                case "devo_shoulder":
                {
                    if(stage==0)XkCurve(start,2.65f,-70,140,.07f,tell,false,.03f);
                    if(active&&t>.2f&&t<.7f){float a=Mathf.Lerp(-70,70,Step(t,.2f,.7f))*Mathf.Deg2Rad;var c=start+new Vector3(Mathf.Cos(a)*2.25f,1,Mathf.Sin(a)*2.25f);XkTube(start+Vector3.up*1.2f,c,.37f,bark,false);XkBud(c,.7f,bark,false);Contact(c,.85f);}
                    break;
                }
                case "devo_trample":
                {
                    for(int hit=0;hit<3;hit++)
                    {
                        var c=start+new Vector3(2.1f,0,hit==0?-.8f:hit==1?.8f:0);float begin=.10f+hit*.28f,end=begin+.18f,q=Step(t,begin,end);
                        if(stage==0)XkCurve(c,1.15f,0,360,.07f,tell,false,.025f);
                        if(active&&t>begin&&t<end){var foot=c+Vector3.up*Mathf.Lerp(1.2f,.15f,q);XkBud(foot,.65f,bark,false);if(q>.65f){Contact(c+Vector3.up*.2f,1.15f);for(int j=0;j<6;j++){float a=j*Mathf.PI/3;var chip=c+new Vector3(Mathf.Cos(a)*q,.18f+Mathf.Sin(q*Mathf.PI)*.5f,Mathf.Sin(a)*q);Spike(chip,Vector3.up,.2f,.09f,edge);}}}
                    }
                    break;
                }
                default:return false;
            }
            return true;
        }
`+s.slice(tail);
});
edit(files[3],s=>s.replace('if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-xalkora-echo-only")>=0&&n!=8)continue;', 'if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-xalkora-echo-only")>=0&&n!=8)continue;\n                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-edrath-xalkora-beasts-only")>=0&&n!=0&&n!=4&&n!=6)continue;').replace('actor.Definition.Role==EnemyRole.Boss?at:', '(actor.Definition.Role==EnemyRole.Boss||XalkoraRepertoire.IsBeast(data.Id))?at:').replace('var cancelPoint=actor.transform.position+Vector3.forward*3;', 'var cancelPoint=actor.transform.position+Vector3.forward*Mathf.Min(3,cancelAttack.Range*.8f);').replace('wide=true;int recoveryBefore=', 'if(XalkoraRepertoire.IsBeast(data.Id))Check(!actor.Attack.CanUse(attack,actor.transform.position+Vector3.forward*8),"Beast refuses ranged activation "+attack.Label);\n                    wide=true;int recoveryBefore='));
edit(files[4],s=>s.replace('Assert.GreaterOrEqual(a.Windup,1.2f);','Assert.GreaterOrEqual(a.Windup,XalkoraRepertoire.IsBeast(p.Id)?.8f:1.2f);').replace('shape.Evaluate(subject,subject.actions[2],1,i/240f,5);','float reach=n==6?2.8f:5;shape.Evaluate(subject,subject.actions[2],1,i/240f,reach);').replace('new Vector2(2,0))<v.radius+.32f)threat=true;', 'new Vector2(n==6?-.2f:2,0))<v.radius+.32f)threat=true;').replace('shape.Evaluate(subject,subject.actions[move],1,i/240f,4.5f);','shape.Evaluate(subject,subject.actions[move],1,i/240f,n==6?2.8f:4.5f);').replace('new Vector2(1.5f,0))<v.radius+.32f)threat=true;', 'new Vector2(n==6?-.2f:1.5f,0))<v.radius+.32f)threat=true;'));
edit(files[5],s=>s.replace('const string folder="Builds/Windows/edrath-f11-archipelago-cumulative-20261208-05";', 'string folder=Environment.GetEnvironmentVariable("EDRATH_F11_BUILD_FOLDER")??"Builds/Windows/edrath-f11-archipelago-cumulative-20261208-05";if(!System.Text.RegularExpressions.Regex.IsMatch(folder,@"^Builds/Windows/edrath-f11-archipelago-cumulative-20261208-0[56]$"))throw new IOException("Explicit protected candidate required");'));
fs.writeFileSync(base+'/Design.md',`# Xal’Kora — cuerpo a cuerpo\n\nSolicitud del usuario, 8 diciembre 2026. Sólo Cazador, Quimera y Devorarramas; siete ataques sustituyen sus habilidades lejanas. Los otros diecisiete ataques se conservan. Efectos y contactos nacen del cuerpo, no del objetivo. Cazador: garfio y tijera de dos cortes; Quimera: cola y mandíbula; Devorarramas: mazazo, costado y tres pisotones de fase dos. No proyectiles ni filas de raíces lejanas para estos tres. La IA existente debe aproximarse por sus rangos reales de 2,1–3,5m. Sin alterar cámara, motor, otras regiones ni GDD.\n\n## Arte individual\n\nDirectiva permanente: futuras correcciones/generaciones de estas criaturas se harán por imagen individual de pose y dirección, a resolución propia. No generar otra lámina de múltiples poses para ahorrar llamadas. Un atlas de importación puede empaquetar imágenes ya aprobadas sin reducir su resolución. Este pase conserva los píxeles actuales; no confundir separar o ampliar una imagen con recuperar detalle. No se reclama arte nuevo ni mayor resolución en esta entrega.\n\n## Verificación pendiente\n\nRangos, límites de daño, amenaza frontal cercana, ausencia de contactos lejanos, preparación/recuperación sin daño, blancos con dos colliders, cancelación, vídeos nuevos y regresión de campaña. Copias concretas en Before/.\n`);
console.log(base);
