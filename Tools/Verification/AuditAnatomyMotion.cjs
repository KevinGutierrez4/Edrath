'use strict';
// Read-only source audit. All output is fresh evidence outside Assets.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const {decode,encode,blank,pixel,put}=require('../Art/BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const out='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion';
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(d+'/'+e.name):[d+'/'+e.name]);
function save(p,v){fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,v,{flag:'wx'});}
function json(p,v){save(p,JSON.stringify(v,null,2)+'\n');}
const sources=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json')).sources;
if(fs.existsSync(out+'/Evidence/Baseline.json'))throw Error('Audit already exists; use a new version.');
const files=[...walk('Assets'),...walk('Packages'),...walk('ProjectSettings'),...walk('Tools/Art'),
 'ART_DIRECTION.md','ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/DevelopmentRoadmap/CurrentTaskState.json'];
json(out+'/Evidence/Baseline.json',{utc:new Date().toISOString(),readOnly:true,files:files.map(p=>({path:p,sha256:sha(fs.readFileSync(p)),bytes:fs.statSync(p).size}))});
const controllers=walk('Assets/Game').filter(p=>p.endsWith('.controller')).map(p=>{const text=fs.readFileSync(p,'utf8');return{path:p,states:(text.match(/--- !u!1102 /g)||[]).length,transitions:(text.match(/--- !u!1101 /g)||[]).length,parameters:(text.match(/m_AnimatorParameters: \[\]/)||[]).length===1?0:'inspect'};});
const clips=walk('Assets/Game').filter(p=>p.endsWith('.anim')).map(p=>{const text=fs.readFileSync(p,'utf8'),curve=text.split('m_PPtrCurves:')[1]?.split('attribute:')[0]||'',refs=[...curve.matchAll(/- time: ([\d.Ee+-]+)\s+value: \{fileID: \d+, guid: ([a-f\d]+)/g)].map(m=>({time:Number(m[1]),guid:m[2]}));return{path:p,name:text.match(/m_Name: (.+)/)?.[1].trim(),keys:refs.length,uniqueSpriteReferences:new Set(refs.map(r=>r.guid)).size,configuredFps:Number(text.match(/m_SampleRate: ([\d.]+)/)?.[1]),duration:Number(text.match(/m_StopTime: ([\d.]+)/)?.[1]),loop:text.match(/m_LoopTime: (\d)/)?.[1]==='1',refs};});
json(out+'/Evidence/AnimationTiming.json',{utc:new Date().toISOString(),clips,controllers,clock:{owner:'PixelMotionAvatar.Present / LateUpdate',animatorSpeed:0,manualEvaluation:'Animator.Play(normalizedPhase), Animator.Update(0)',idleCyclesPerSecond:.625,walkCyclesPerSecond:'1.25 * (actualSpeed / MoveSpeed) / 0.5',runCyclesPerSecond:'1.75 * (actualSpeed / MoveSpeed)',actions:'CharacterActions.NormalizedTime; WeaponAnimationBridge; combat duration unchanged',gameFrequency:'Not inferred from asset FPS; pending runtime measurement'}});
const rows=[];
for(const family of ['Idle','Walk','Run','Attack','Dodge','Hurt','Death','Staff','Axe','Rapier','Bow']){
 const sheet=blank(8*160,8*140),entries=[];
 for(let d=0;d<8;d++)for(let f=0;f<8;f++){
  const s=sources.find(s=>s.name===family+'_'+['Front','FrontLeft','Left','BackLeft','Back','BackRight','Right','FrontRight'][d]+'_'+f);if(!s)throw Error('Missing '+family+'/'+d+'/'+f);
  const image=decode(s.path),cx=Math.round(s.head[0]),cy=Math.round(s.neck[1]);
  // 80x70 head/torso crop, exact 2x nearest-neighbour, no artistic retouch.
  const crop=[cx-40,cy-30,80,70];
  for(let y=0;y<70;y++)for(let x=0;x<80;x++){const p=pixel(image,crop[0]+x,crop[1]+y);if(p)for(let yy=0;yy<2;yy++)for(let xx=0;xx<2;xx++)put(sheet,f*160+x*2+xx,(7-d)*140+y*2+yy,p);}
  const e={name:s.name,path:s.path,sha256:sha(fs.readFileSync(s.path)),rgbaSha256:sha(image.rgba),direction:d,frame:f,head:s.head,neck:s.neck,waist:s.waist,headPose:s.headPose||null,cropLowerLeft:crop};entries.push(e);rows.push(e);
 }
 save(out+'/Before/'+family+'-head-torso.png',encode(sheet));
 json(out+'/Before/'+family+'-index.json',entries);
}
json(out+'/Evidence/SourceInventory.json',{utc:new Date().toISOString(),sources:rows,counts:{frames:rows.length,clips:clips.length,locomotionClips:clips.filter(c=>/^(Idle|Walk|Run)_/.test(c.name)).length}});
const md=['# Auditoría de tiempos — línea base','', 'Valores leídos de los clips actuales. Los slots repetidos no son dibujos nuevos. La duración del asset no sustituye al reloj de juego.','', '| Clip | Slots | Referencias únicas | FPS asset | Duración asset (s) | Loop |','|---|---:|---:|---:|---:|---|',...clips.map(c=>`| ${c.name} | ${c.keys} | ${c.uniqueSpriteReferences} | ${c.configuredFps} | ${c.duration} | ${c.loop} |`),'','Animator: speed=0; evaluación explícita Update(0) una vez por LateUpdate. Idle: 0,625 ciclos/s → 5 slots/s y 1,6 s/ciclo. Walk a velocidad normalizada 0,5: 1,25 ciclos/s → 10 slots/s y 0,8 s/ciclo. Run a normalizada 1: 1,75 ciclos/s → 14 slots/s y 0,5714 s/ciclo. Durante aceleración/deceleración las frecuencias de locomoción varían con velocidad real. Las acciones utilizan su duración de juego; carga mantiene una pose. La frecuencia real del juego queda pendiente de medición.',''];
save(out+'/AnimationTimingBefore.md',md.join('\n'));
console.log(JSON.stringify({out,sources:rows.length,clips:clips.length,controllers}));
