'use strict';
// Evidence-gated documentation update and an immutable source checkpoint. Never deletes originals.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),read=p=>fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,'');
const data=p=>JSON.parse(read(p)),hash=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
const amended=process.argv.includes('--ui-amendment');
const edit=data('Docs/Verification/Phase2Billboard/runs/'+(amended?'phase2-ui-final-edit-20261104-06':'phase2-final-edit-20261104-05')+'.json');
const play=data('Docs/Verification/Phase2Billboard/runs/'+(amended?'phase2-ui-final-play-20261104-04':'phase2-final-play-20261104-03')+'.json');
const buildId=amended?'phase2-complete-win64-20261104-03-ui':'phase2-complete-win64-20261104-02';
const build=data('Docs/Verification/WindowsBuilds/'+buildId+'.json');
const player=data('Docs/Verification/WindowsBuilds/'+buildId+'-player/result.json');
const integrity=data('Docs/Verification/Phase2Completion/'+(amended?'integrity-20261104-04-ui-postbuild':'integrity-20261104-03-postbuild')+'.json');
if(!edit.success||edit.passed!==58||edit.failed||edit.skipped||edit.inconclusive||!play.success||play.passed!==(amended?47:46)||play.failed||play.skipped||play.inconclusive||!build.success||build.errors||!player.success||player.gameErrors||player.checks.length!==(amended?24:21)||!integrity.success)throw Error('Phase 2 acceptance gate is not satisfied.');
const checkpoint='.phase-backups/Phase2Closed_20261104'+(amended?'_UI':''),checkpointPath=path.join(root,checkpoint);
if(fs.existsSync(checkpointPath))throw Error('Closure checkpoint already exists; refusing replacement.');
let master=read('Docs/Checklists/Checklist_Maestro_v3.md');
const start=master.indexOf('3. FASE 2'),end=master.indexOf('4. FASE 3');if(start<0||end<start)throw Error('Master section not found.');
let section=master.slice(start,end).replaceAll('- [ ]','- [x]');
section=section.replace(/- \[x\] Crear al protagonista\.[^\n]*/,'- [x] Crear al protagonista. (Base Pixel Art aprobada preservada; cosméticos conservadores opcionales de prototipo.)');
section=section.replace(/- \[x\] Verificar movimiento y profundidad 2\.5D\.[^\n]*/,'- [x] Verificar movimiento y profundidad 2.5D. (Cierre completo: '+edit.passed+' EditMode, '+play.passed+' PlayMode y '+player.checks.length+' comprobaciones en build Windows; ocho vistas, recursos, acciones, Cinemachine, Billboard, colisiones y cuatro resoluciones. Docs/Phase2/Completion_20261104/CloseoutReport.md.)');
section=section.replace(/Estado de cierre \(04-11-2026\):[^\n]*\n\n/g,'');
section+='Estado de cierre (04-11-2026): 18 tareas verificadas para el prototipo'+(amended?', incluida rectificación de clic real UI sin ataque':'')+'. Perfil P0 configurable autorizado; mando físico aplazado expresamente y no bloqueante. Build ejecutada: Builds/Windows/'+buildId+'/Edrath.exe. Continuación a Fase 3 autorizada.\n\n';
master=master.slice(0,start)+section+master.slice(end);fs.writeFileSync(path.join(root,'Docs/Checklists/Checklist_Maestro_v3.md'),master);
const checklist='Docs/Checklists/Checklist_Fase2.md';fs.writeFileSync(path.join(root,checklist),read(checklist).replaceAll('- [ ]','- [x]')+'\nCierre técnico '+(amended?'rectificado tras prueba de ratón ':'')+'verificado el 04-11-2026: '+edit.passed+'/'+edit.passed+' EditMode, '+play.passed+'/'+play.passed+' PlayMode y '+player.checks.length+'/'+player.checks.length+' comprobaciones del ejecutable. Evidencia y límites: [informe de cierre](../Phase2/Completion_20261104/CloseoutReport.md). La prueba física aplazada y la revisión de producción no se presentan como ejecutadas.\n');
for(const p of ['Docs/Checklists/Checklist_Protagonista_Base.md','Docs/Phase2/PixelArt/Billboard_Final_Verification_Report.md'])fs.appendFileSync(path.join(root,p),'\n\nActualización del 04-11-2026: la autorización posterior amplió el alcance a toda Fase 2 y a la continuación automática de Fase 3. Este informe histórico se conserva; el estado vigente y las nuevas evidencias están en Docs/Phase2/Completion_20261104/CloseoutReport.md y Docs/Checklists/Checklist_Fase2.md.\n');
const roots=['Assets','Packages','ProjectSettings','Tools','Docs/Checklists','Docs/Phase2/Completion_20261104'];
const files=[];
function walk(relative){for(const e of fs.readdirSync(path.join(root,relative),{withFileTypes:true})){const p=relative+'/'+e.name;if(e.isDirectory())walk(p);else if(e.isFile())files.push(p);}}
for(const p of roots)walk(p);
files.push('ART_DIRECTION.md','ArtDirection/Phase2Completion_v003.md','ArtDirection/candidates/Phase2Actions_v003/action_frames.json');
const manifest=[];
for(const p of files){const bytes=fs.readFileSync(path.join(root,p)),to=path.join(checkpointPath,p);if(!to.startsWith(checkpointPath+path.sep))throw Error('Unsafe checkpoint target');fs.mkdirSync(path.dirname(to),{recursive:true});fs.writeFileSync(to,bytes);const before=hash(bytes),after=hash(fs.readFileSync(to));if(before!==after)throw Error('Backup mismatch '+p);manifest.push({path:p,sha256:before});}
const result={utc:new Date().toISOString(),phase:2,closed:true,amendedForMouseUi:amended,editTests:edit.passed,playTests:play.passed,standaloneChecks:player.checks.length,build:build.output,physicalDualShock4:'Explicitly deferred by user; nonblocking',checkpoint,files:manifest.length,manifest};
fs.writeFileSync(path.join(checkpointPath,'Manifest.json'),JSON.stringify(result,null,2)+'\n');
fs.writeFileSync(path.join(root,'Docs/Verification/Phase2Completion/'+(amended?'ClosureUIAmended':'Closure')+'.json'),JSON.stringify({...result,manifest:undefined},null,2)+'\n');
console.log(JSON.stringify({phase2Closed:true,files:manifest.length,checkpoint,editTests:edit.passed,playTests:play.passed,standaloneChecks:player.checks.length}));
