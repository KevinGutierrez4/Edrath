'use strict';
// A documentation gate. It cannot turn unexecuted or failed checks into completion.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),[buildId,playId,galleryFolder,balanceFile]=process.argv.slice(2);
const read=p=>fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''),data=p=>JSON.parse(read(p));
if(!/^[\w-]+$/.test(buildId||'')||!/^[\w-]+$/.test(playId||'')||!galleryFolder||!balanceFile)throw Error('Build, PlayMode id, gallery directory and balance evidence required.');
const output='Docs/Verification/Phase3/Closure.json';if(fs.existsSync(path.join(root,output)))throw Error('Closure already exists; preserve it.');
const edit=data('Docs/Verification/Phase2Billboard/runs/phase3-final-edit-20261104-05-controls.json'),play=data('Docs/Verification/Phase2Billboard/runs/'+playId+'.json');
const build=data('Docs/Verification/WindowsBuilds/'+buildId+'.json'),playerFolder='Docs/Verification/WindowsBuilds/'+buildId+'-player',player=data(playerFolder+'/result.json'),exit=data(playerFolder+'/exit.json');
const gallery=data(galleryFolder+'/gallery.json'),balance=data(balanceFile),art=data('Docs/Verification/Phase3/art-integrity-20261104-01.json'),integrity=data('Docs/Verification/Phase3/protected-integrity-postbuild03.json');
for(const r of [edit,play])if(!r.success||r.failed||r.skipped||r.inconclusive)throw Error('An Editor test gate failed.');
if(edit.passed!==66||play.passed<65||!build.success||build.errors||!player.success||player.gameErrors||player.frames<20||exit.code!==0||player.checks.length<50||player.checks.some(c=>!c.passed)||!art.success||!integrity.success)throw Error('Build/player/art acceptance gate failed.');
if(gallery.shots.length!==16||gallery.shots.some(s=>s.unequalPixels!==0||!fs.existsSync(path.join(root,galleryFolder,s.image))))throw Error('Four-weapon/four-resolution gallery incomplete.');
if(balance.samples.length!==8||new Set(balance.samples.map(s=>s.weapon)).size!==4||balance.samples.some(s=>s.hits<=0||s.seconds<6))throw Error('Real P0 comparison missing.');
const checkpoint=data('.phase-backups/Phase2Closed_20261104_UI/Manifest.json'),previous=checkpoint.manifest;
const hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase(),modified=[],created=[];
for(const e of previous){const p=e.path.replaceAll('\\','/'),backup=path.join(root,'.phase-backups/Phase2Closed_20261104_UI',p);if(!fs.existsSync(backup)||hash(fs.readFileSync(backup))!==e.sha256.toUpperCase())throw Error('Phase 2 backup damaged: '+p);if(!fs.existsSync(path.join(root,p)))throw Error('Prior source removed: '+p);const after=hash(fs.readFileSync(path.join(root,p)));if(after!==e.sha256.toUpperCase())modified.push({path:p,before:e.sha256,after,backup:'.phase-backups/Phase2Closed_20261104_UI/'+p});}
const known=new Set(previous.map(e=>e.path.replaceAll('\\','/')));
function scan(folder){for(const e of fs.readdirSync(path.join(root,folder),{withFileTypes:true})){const p=folder+'/'+e.name;if(e.isDirectory())scan(p);else if(!known.has(p))created.push({path:p,sha256:hash(fs.readFileSync(path.join(root,p)))});}}
for(const folder of ['Assets/Game','Tools','Docs/Phase3','Docs/Checklists','ArtDirection/candidates/Phase3Weapons_v001'])scan(folder);
let master=read('Docs/Checklists/Checklist_Maestro_v3.md'),start=master.indexOf('4. FASE 3'),end=master.indexOf('5. FASE 4');if(start<0||end<start)throw Error('Master phase boundary missing.');
const section=master.slice(start,end);if((section.match(/- \[[ x]\]/g)||[]).length!==26)throw Error('Expected precisely 26 Phase 3 objectives.');
master=master.slice(0,start)+section.replaceAll('- [ ]','- [x]')+'Cierre técnico de Fase 3 (04-11-2026): '+edit.passed+' EditMode, '+play.passed+' PlayMode, '+player.checks.length+' comprobaciones de build Windows ejecutada, 16 capturas (cuatro armas × cuatro resoluciones) y ocho ensayos comparativos de seis segundos. Balance P0 configurable, no definitivo. Informe: Docs/Phase3/ImplementationReport.md. No se inicia Fase 4; DualShock 4 físico aplazado por el usuario.\n\n'+master.slice(end);
const checklist=read('Docs/Checklists/Checklist_Fase3.md').replace('Estado al reanudar: ninguna arma implementada.','Estado histórico al reanudar: ninguna arma implementada. Estado de cierre y evidencia: [ImplementationReport.md](../Phase3/ImplementationReport.md).').replaceAll('- [ ]','- [x]');
const gate={utc:new Date().toISOString(),phase:3,closed:true,editRun:edit.runId,playRun:play.runId,buildRun:buildId,playerEvidence:playerFolder,editTests:edit.passed,playTests:play.passed,playerChecks:player.checks.length,nativePlayerExitCode:exit.code,build:build.output,buildWarnings:build.warnings,gallery:galleryFolder,balance:balanceFile,modified,created,physicalDualShock4:'Deferred by explicit user instruction; not tested',nextPhase:'Not started; stop for review'};
// User authorized these updates. Existing documents are already in source checkpoints.
fs.writeFileSync(path.join(root,'Docs/Checklists/Checklist_Maestro_v3.md'),master);fs.writeFileSync(path.join(root,'Docs/Checklists/Checklist_Fase3.md'),checklist);
// Record the final checklist bytes, including documents changed by closure itself.
modified.length=0;
for(const e of previous){const p=e.path.replaceAll('\\','/'),after=hash(fs.readFileSync(path.join(root,p)));if(after!==e.sha256.toUpperCase())modified.push({path:p,before:e.sha256,after,backup:'.phase-backups/Phase2Closed_20261104_UI/'+p});}
for(const item of created)item.sha256=hash(fs.readFileSync(path.join(root,item.path)));
fs.writeFileSync(path.join(root,output),JSON.stringify(gate,null,2)+'\n');
console.log(JSON.stringify({...gate,modified:modified.length,created:created.length}));
