'use strict';
const fs=require('fs'),cp=require('child_process'),crypto=require('crypto');
const root='Docs/DevelopmentRoadmap/Phase2Review/AnatomyMotion',traceFile=root+'/Evidence/FinalEvidenceDriver02.json',read=p=>JSON.parse(fs.readFileSync(p)),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
if(fs.existsSync(traceFile))throw Error('Fresh evidence run only');const trace={started:new Date().toISOString(),state:'waiting for actual tests/build/player',steps:[]};const save=()=>fs.writeFileSync(traceFile,JSON.stringify(trace,null,2)+'\n'),delay=ms=>new Promise(r=>setTimeout(r,ms));
const run=(script,args=[])=>{trace.state=script;save();cp.execFileSync(process.execPath,[script,...args],{stdio:'inherit'});trace.steps.push({script,args,completed:new Date().toISOString()});save();};
async function main(){save();const deadline=Date.now()+45*60*1000;let actual;
 while(true){actual=read(root+'/Evidence/VerificationDriver03.json');if(actual.state==='stopped on error')throw Error('Main verification stopped: '+actual.error);if(actual.completed)break;if(Date.now()>deadline)throw Error('Verification still incomplete after bounded wait');await delay(1500);}
 const native=root+'/Evidence/WindowsPlayer',result=read(native+'/result.json'),exit=read(native+'/exit.json');if(!result.success||exit.code!==0||result.gameErrors)throw Error('Actual executable did not pass');
 const id='anatomy-project-final-20261108-01',inbox='Temp/EdrathVisualAuditRequest.json',folder='Docs/VisualAuditAndCamera/Evidence/'+id;
 if(fs.existsSync(inbox)||fs.existsSync(folder))throw Error('Project audit requires fresh idle slot');fs.writeFileSync(inbox,JSON.stringify({command:'project',runId:id})+'\n',{flag:'wx'});trace.state='read-only Editor project inspection';save();
 const auditDeadline=Date.now()+180000;while(!fs.existsSync(folder+'/result.json')){if(Date.now()>auditDeadline)throw Error('Project inspection timed out');await delay(1000);}if(!read(folder+'/result.json').success)throw Error('Project audit failed');trace.project=folder;save();
 const xml=fs.readFileSync('Docs/Verification/Phase2Billboard/runs/anatomy-full-play-20261108-02.xml','utf8'),neck=xml.match(/\[NECK-INTEGRITY\] (Docs\/Verification\/NeckIntegrity\/play-[^\s<]+)/)?.[1];if(!neck)throw Error('Missing actual neck journey path');
 run('Tools/Verification/BuildAnatomyReview.cjs',[neck]);run('Tools/Verification/BuildAnatomyGallery.cjs');
 run('Tools/Verification/ValidateAnatomyGallery.cjs',[root+'/Evidence/GalleryValidation-Final.json']);
 run('Tools/Verification/AuditAnatomyFinal.cjs',[root+'/Evidence/IntegrityFinal.json']);
 const snapshot=read(root+'/Evidence/BuildSourceSnapshot.json'),changed=snapshot.files.filter(r=>!fs.existsSync(r.path)||sha(r.path)!==r.sha256);if(changed.length)throw Error('Built content differs from current source: '+changed.map(r=>r.path));
 const gdds=read('Docs/DevelopmentRoadmap/Phase2Review/Evidence/DocumentInventory.json').documents.filter(r=>r.path.includes('GDD'));
 const docs=gdds.map(r=>({path:r.path,expected:r.sha256,actual:sha(r.path),match:r.sha256===sha(r.path)}));if(docs.some(r=>!r.match))throw Error('GDD differs from earlier read-only audit');
 const buildDir='Builds/Windows/anatomy-motion-win64-20261108-01',walk=d=>fs.readdirSync(d,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(d+'/'+e.name):[d+'/'+e.name]);
 const binaries=walk(buildDir).map(path=>({path,bytes:fs.statSync(path).size,sha256:sha(path)}));fs.writeFileSync(root+'/Evidence/BuildCorrespondenceFinal.json',JSON.stringify({utc:new Date().toISOString(),sourceFiles:snapshot.files.length,changed,gdd:docs,binaries,success:true},null,2)+'\n',{flag:'wx'});
 const performance=fs.readFileSync(native+'/orbit-performance.jsonl','utf8').trim().split('\n').map(JSON.parse).map(r=>({mode:r.mode,round:r.round,width:r.width,height:r.height,warmup:r.warmup,count:r.count,medianMs:r.medianMs,p95Ms:r.p95Ms,maximumMs:r.maximumMs,unavailableCounters:r.counters.filter(c=>c.missing||c.zeroAll).map(c=>c.name)}));fs.writeFileSync(root+'/Evidence/PerformanceSummary.json',JSON.stringify({utc:new Date().toISOString(),scope:'Actual release-player end-of-frame intervals,90 samples after30 warmup frames per window. No capture during measured windows. Not a controlled before/after benchmark.',windows:performance},null,2)+'\n',{flag:'wx'});
 run('Tools/Art/RecordAnatomyFinal.cjs',['Provenance03']);run('Tools/Verification/CheckCurrentArtLedger.cjs',[root+'/Evidence/LedgerFinal.json']);
 trace.state='Evidence prepared; explicit image inspection, report completion and checkpoint still required';trace.completed=new Date().toISOString();save();
}
main().catch(e=>{trace.state='stopped on error';trace.error=String(e);save();console.error(e);process.exitCode=1;});
