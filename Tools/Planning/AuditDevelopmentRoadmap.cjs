// Read-only acceptance of roadmap state, local links and recovery copies.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
process.chdir(path.resolve(__dirname,'../..'));
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh audit output required.');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toLowerCase();
const errors=[],initial=read('Docs/DevelopmentRoadmap/Evidence/InitialTaskAudit.json');
const state=read('Docs/DevelopmentRoadmap/CurrentTaskState.json');
const checklist=fs.readFileSync('Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','utf8');
const original=read('Docs/Planning/ChecklistDefinitivo_20261108/Evidence.json');
if(state.tasks.length!==292||state.phases.length!==19||new Set(state.tasks.map(t=>t.id)).size!==292)errors.push('Task/phase count or duplicate id.');
for(const t of original.items){const current=state.tasks.find(s=>s.id===t.id);if(!current||current.text!==t.text||!checklist.includes('| '+t.id+' | '+t.text+' |'))errors.push('Original objective lost: '+t.id);}
for(const t of state.tasks){if(!state.states[t.status]||t.statusLabel!==state.states[t.status])errors.push('Invalid classification: '+t.id);if(t.phase>3&&t.status==='verified')errors.push('Future content approved: '+t.id);}
if((checklist.match(/^## Fase \d+ /gm)||[]).length!==19)errors.push('Checklist phase headings missing.');
const ruleText=checklist.split('## Reglas obligatorias de desarrollo')[1]||'';
if((ruleText.match(/^\d+\. /gm)||[]).length!==21)errors.push('Mandatory rules lost.');
if(!state.phase1Closed||state.firstPendingPhase!==2||state.phase2Authorized||state.phase4Started)errors.push('Phase gate violated.');
if(initial.tasks.find(t=>t.id==='F01-09').status!=='error'||state.tasks.find(t=>t.id==='F01-09').status!=='verified')errors.push('Initial finding/current resolution not distinguished.');
if(state.tasks.find(t=>t.id==='F02-17').status!=='manual')errors.push('Human visual approval invented.');
const backup=read('.phase-backups/Phase1IdentityBefore_20261108_01/Manifest.json');
for(const e of backup.entries)if(!fs.existsSync(e.backup)||sha(e.backup)!==e.sha256.toLowerCase())errors.push('Recovery copy altered: '+e.path);
const oldMaster='.phase-backups/Phase1IdentityBefore_20261108_01/Docs/Checklists/Checklist_Maestro_Definitivo.md';
if(!fs.readFileSync('Docs/Checklists/Checklist_Maestro_Definitivo.md','utf8').endsWith(fs.readFileSync(oldMaster,'utf8')))errors.push('Historical checklist body changed.');
const docs=['Docs/DevelopmentRoadmap/InitialProjectAudit.md','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/DevelopmentRoadmap/Phase1IdentityCloseout.md'];
let links=0;for(const doc of docs){const text=fs.readFileSync(doc,'utf8');for(const m of text.matchAll(/\[[^\]]*\]\(([^)]+)\)/g)){const target=m[1].split('#')[0].replace(/^<|>$/g,'');if(!target||/^https?:/.test(target))continue;links++;if(!fs.existsSync(path.resolve(path.dirname(doc),decodeURIComponent(target))))errors.push('Missing link: '+doc+' -> '+target);}}
const results={utc:new Date().toISOString(),phases:state.phases.length,tasks:state.tasks.length,counts:state.counts,mandatoryRules:21,localLinks:links,recoveryCopies:backup.entries.length,initialFindingPreserved:true,phase1Closed:true,nextPhase:2,nextPhaseAuthorized:false,errors,success:errors.length===0};
fs.writeFileSync(out,JSON.stringify(results,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify(results));if(errors.length)process.exitCode=1;
