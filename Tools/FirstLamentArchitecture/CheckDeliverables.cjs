const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),base='Docs/Phase9/FirstLamentArchitecture_20261128_01';
let links=0;const missing=[];
for(const name of ['Gallery.html','ArchitectureReport.md','Progress.md']){
 const file=path.join(root,base,name),text=fs.readFileSync(file,'utf8');
 const targets=name.endsWith('.html')?[...text.matchAll(/(?:href|src)="([^"]+)"/g)].map(m=>m[1]):[...text.matchAll(/\]\(([^)]+)\)/g)].map(m=>m[1]);
 for(const target of targets){if(/^(?:https?:|#)/.test(target))continue;links++;const resolved=path.resolve(path.dirname(file),target.split('#')[0]);if(!fs.existsSync(resolved))missing.push({file:name,target});}
}
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const native=read(base+'/Processes/player-architecture-native-20261128-01/NativeResult.json'),ledger=read(base+'/LedgerAudit.json'),integrity=read(base+'/Integrity.json'),visual=read(base+'/VisualReview.json'),state=read('Docs/DevelopmentRoadmap/CurrentTaskState.json').phase9FirstLamentArchitecture;
const result={utc:new Date().toISOString(),localLinks:links,missing,integrity:integrity.success,ledger:ledger.success,native:native.success,phaseClosed:state.phaseClosed,humanArtApproved:state.humanArtApproved,protectedDocsPreserved:visual.protectedDocs.every(p=>p.unchanged)};
result.success=!missing.length&&result.integrity&&result.ledger&&result.native&&!result.phaseClosed&&!result.humanArtApproved&&result.protectedDocsPreserved;
fs.writeFileSync(path.join(root,base,'DeliverableCheck.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));if(!result.success)process.exitCode=2;
