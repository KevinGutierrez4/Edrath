const fs=require('fs'),crypto=require('crypto');
const rt='Assets/Game/Scripts/Phase11/Runtime/',base='.phase-work/Phase11/ExteriorIdentity/LandscapePolish';
function replace(p,a,b){const s=fs.readFileSync(p,'utf8');if(!s.includes(a))throw Error('Guard '+p);fs.writeFileSync(p,s.replace(a,b));}
replace(rt+'XalkoraEnvironmentFinish.cs','            MonumentalBackdrop(dungeon,p,kit);','            MonumentalBackdrop(dungeon,p,kit);');
replace(rt+'XalkoraEnvironmentFinish.cs','        void FinishIslandEnvironments()','        void FinishIslandEnvironments()');
// Finish after all original facade/backdrop/precinct objects, without regrouping them.
replace(rt+'XalkoraEnvironmentFinish.cs','        }\n        void FinishIslandEnvironments()','            FinishEntranceLandscape(dungeon);\n        }\n        void FinishIslandEnvironments()');
replace(rt+'XalkoraMapArt.cs','        void Mushroom(Vector3 at,float height,Material material)\n        {','        void Mushroom(Vector3 at,float height,Material material)\n        {\n            if(XalkoraArchipelagoLayout.Enabled){OrganicMushroom(at,height,material);return;}');
replace(rt+'XalkoraArchipelagoLayout.cs','if(distance<5&&coast<1.04f)ground=TrailHeight(id,p);return ground;',
`if(distance<5&&coast<1.04f)ground=TrailHeight(id,p);
            // Eroded shoulders and broad shallow depressions; protected trails/temple stay exact.
            float detailMask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,22,distance))*shore;
            if(id==0)detailMask=0;if(id==4&&Mathf.Abs(d.x)<58&&d.z>=mouth-65&&d.z<mouth+100)detailMask=0;
            float erosion=Mathf.PerlinNoise(d.x*.12f+14,d.z*.11f+id*13)-.5f;
            float hummock=Mathf.PerlinNoise(d.x*.055f+41,d.z*.067f+id*9)-.38f;
            ground+=(erosion*2.2f+hummock*3.4f)*detailMask;return ground;`);
replace(rt+'XalkoraNativeVerification.cs','Check(environment.FinishedEntrances==4,"Four decorated Tripo entrance assemblies");',
'Check(environment.FinishedEntrances==4,"Four decorated Tripo entrance assemblies");Check(environment.LandscapeEntrances==4,"Four grounded entrance landscapes");for(int polish=0;polish<4;polish++){var group=environment.transform.Find("EntranceLandscape_"+polish);Check(group!=null&&group.GetComponentsInChildren<Renderer>().Length>45,"Landscape composition rendered "+polish);Check(group.GetComponentsInChildren<Light>().Length>=2,"Layered threshold lighting "+polish);Check(!Array.Exists(group.GetComponentsInChildren<Collider>(),c=>c.enabled),"Dressing leaves entrance collision proxies unchanged "+polish);}');
replace('Assets/Game/Scripts/Phase11/Editor/XalkoraArchipelagoBuild.cs','cumulative-20261207-08','cumulative-20261207-09');
fs.writeFileSync(rt+'XalkoraEntranceLandscape.cs.meta','fileFormatVersion: 2\nguid: '+crypto.randomBytes(16).toString('hex')+'\n');
fs.writeFileSync(base+'/Plan.md','# Pase de integración paisajística de las cuatro entradas\n\n7 diciembre2026. Autorización: «okey hace todo no te preocupes por la saturacion». Seis mejoras sobre fachadas y geografía aprobadas: apoyos semienterrados, microrelieve fuera de caminos, profundidad con hitos laterales y luz, relieves/vegetación adheridos al templo real, hongos curvados con láminas y dosel irregular, niebla e iluminación local. Sin arcos interiores nuevos.\n\nRespaldo concreto Before. Sin Git, paquetes, APIs, Tripo ni cambios F10. Se conserva el recorrido central/lateral, requisitos y guardados. Semilla propia de decoración; variación del terreno fuera de9m de caminos con máscara suave, ciudad inicial y plataforma del templo preservadas. Material de piedra y modelos importados sin sustituir. Compilación acumulativa09 y prueba nativa fresca con capturas antes de declarar entrega. Arte candidato y F11 abierta.\n');
console.log('Landscape source edits applied; backups retained on E.');
