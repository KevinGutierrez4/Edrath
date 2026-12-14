// Final evidence and bounded archival. Never writes Assets/Packages/ProjectSettings/master.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');process.chdir(path.resolve(__dirname,'../..'));
const root='Docs/DevelopmentRoadmap/Phase2Review/R1Correction',ev=root+'/Evidence';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const write=(p,j)=>fs.writeFileSync(p,JSON.stringify(j,null,2)+'\n',{flag:'wx'});
if(process.argv[2]==='verify'){
 const suffix=process.argv.includes('--final')?'-02':'';
 const runs='Docs/Verification/Phase2Billboard/runs/',tests=[];
 for(const id of ['r1-after-edit-20261108-01','r1-after-play-20261108-01','r1-full-edit-20261108-01',process.argv[3]?.startsWith('r1-')?process.argv[3]:'r1-full-play-20261108-02']){
  const j=read(runs+id+'.json'),xml=fs.readFileSync(runs+id+'.xml','utf8'),cases=[...xml.matchAll(/<test-case\b[^>]*>/g)];
  if(!j.success||j.failed||j.skipped||j.inconclusive||cases.length!==j.passed||cases.some(m=>!m[0].includes('result="Passed"')))throw Error('Executed test run not fully passed: '+id);
  tests.push({id,passed:j.passed,utc:j.utc,json:runs+id+'.json',xml:runs+id+'.xml'});
 }
 const native=read(ev+'/WindowsPlayer/result.json'),exit=read(ev+'/WindowsPlayer/exit.json'),build=read('Docs/Verification/WindowsBuilds/r1-anatomy-win64-20261108-02.json');
 if(!build.success||build.errors||!native.success||native.gameErrors||exit.code!==0||native.checks.some(c=>!c.passed)||!native.checks.some(c=>c.name==='R1 native single-jaw neckline'))throw Error('New build/native execution has not passed.');
 if(Date.parse(exit.started)<Date.parse(build.utc))throw Error('Native executable ran before this build completed');
 const baseline=read(ev+'/Baseline.json'),allowed=new Set(['Assets/Game/Art/ModularAppearance_v001/parts.json','Assets/Game/Art/Phase3Weapons_v001/Poses/Axe_Front_0.png','Assets/Game/Art/Phase3Weapons_v001/poses.json','Assets/Game/Scripts/Editor/PhaseTwoBillboardVerification.cs','Assets/Game/Scripts/Editor/WindowsBuildTasks.cs','Assets/Game/Scripts/Runtime/Verification/StandaloneMotionArtifactVerification.cs','Assets/Game/Tests/EditMode/ChargedSpecialPoseRegistrationTests.cs','Assets/Game/Tests/EditMode/VisualRefinementConfigurationTests.cs','ArtDirection/assets.jsonl','Tools/Art/BuildWeaponSprites.cjs','Tools/Art/R1AnatomyCorrection.cjs']);
 const differences=baseline.files.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256).map(f=>({path:f.path,before:f.sha256,after:fs.existsSync(f.path)?sha(f.path):null}));
 if(differences.some(f=>!allowed.has(f.path)||!f.after))throw Error('Unexpected protected source difference: '+JSON.stringify(differences.filter(f=>!allowed.has(f.path)||!f.after)));
 const oldPaths=new Set(baseline.files.map(f=>f.path)),newFiles=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!oldPaths.has(p));
 const newSources=['Assets/Game/Tests/EditMode/R1AnatomyTests.cs','Assets/Game/Tests/PlayMode/R1AnatomyJourneyTests.cs','Assets/Game/Scripts/Runtime/Verification/StandaloneR1AnatomyVerification.cs'];
 const expectedNew=new Set(newSources.flatMap(p=>[p,p+'.meta']));if(newFiles.some(p=>!expectedNew.has(p))||newFiles.length!==expectedNew.size)throw Error('Unexpected new runtime/importer artifact '+JSON.stringify(newFiles));
 const snapshot=read(ev+'/BuildSourceSnapshot-02.json'),buildDifferences=snapshot.files.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256);if(buildDifferences.length)throw Error('Source differs from new built snapshot: '+JSON.stringify(buildDifferences));
 const prefix=fs.readFileSync('.phase-backups/R1Before_20261108_01/ArtDirection/assets.jsonl'),ledger=fs.readFileSync('ArtDirection/assets.jsonl');if(!ledger.subarray(0,prefix.length).equals(prefix))throw Error('Ledger history changed instead of append');
 const prior=read('Docs/DevelopmentRoadmap/Phase2Review/Evidence/DeliveryManifest.json');const priorAudit=prior.files.filter(f=>f.path.startsWith('Docs/DevelopmentRoadmap/Phase2Review/'));if(priorAudit.some(f=>sha(f.path)!==f.sha256))throw Error('Original audit evidence altered');
 const projectPath='Docs/VisualAuditAndCamera/Evidence/r1-project-final-20261108-01/project.json',project=read(projectPath),editor=read(path.dirname(projectPath)+'/result.json');
 if(project.issues.length||project.scenes.some(s=>s.dirtyBefore||s.dirtyAfter||s.missingScripts)||editor.playing||editor.compiling||!editor.success)throw Error('Final Editor project state not clean');
 const buildRoot='Builds/Windows/r1-anatomy-win64-20261108-02',files=walk(buildRoot).map(p=>({path:p,bytes:fs.statSync(p).size,sha256:sha(p)}));write(ev+'/BuildArtifacts'+suffix+'.json',{utc:new Date().toISOString(),files});
 write(ev+'/FinalVerification'+suffix+'.json',{utc:new Date().toISOString(),scope:'Controlled R1 Front0 correction only; related poses and phase acceptance remain pending.',tests,newBuild:{path:buildRoot+'/Edrath.exe',report:'Docs/Verification/WindowsBuilds/r1-anatomy-win64-20261108-02.json',errors:build.errors,warnings:build.warnings,duration:build.duration,sourceFiles:snapshot.files.length,sourceDifferences:buildDifferences},native:{checks:native.checks.length,passed:native.checks.filter(c=>c.passed).length,errors:native.gameErrors,externalTelemetryWarnings:native.externalTelemetryWarnings,completeScope:native.completeScope,deferredChecks:native.deferredChecks,...exit},protectedFiles:baseline.files.length,allowedDifferences:differences,newGameFiles:newFiles,unchangedPriorAuditFiles:priorAudit.length,appendOnlyLedger:true,finalProjectAudit:projectPath,humanArtApproval:false,phaseClosed:false});
 console.log(JSON.stringify({tests:tests.map(t=>[t.id,t.passed]),native:native.checks.length,sourceFiles:snapshot.files.length,protectedDifferences:differences.length,newGameFiles:newFiles.length}));
}else if(process.argv[2]==='archive'){
 const v=read(ev+'/FinalVerification-02.json');if(!fs.existsSync(ev+'/ImageReview.json'))throw Error('Explicit image review must be recorded first');
 const links=[],broken=[];for(const p of [root+'/R1CorrectionReport.md',root+'/Gallery.html']){
  const text=fs.readFileSync(p,'utf8');const targets=p.endsWith('.html')?[...text.matchAll(/(?:src|href)="([^"]+)"/g)].map(m=>m[1]):[...text.matchAll(/\]\(([^)]+)\)/g)].map(m=>m[1]);
  for(const target of targets){if(/^[a-z]+:/i.test(target))continue;const to=path.resolve(path.dirname(p),decodeURIComponent(target.split('#')[0]));links.push({from:p,to:path.relative(process.cwd(),to).replaceAll('\\','/')});if(!fs.existsSync(to)&&links.at(-1).to!==ev+'/DeliveryValidation.json'&&links.at(-1).to!==ev+'/DeliveryManifest.json')broken.push(links.at(-1));}
 }if(broken.length)throw Error('Broken evidence links '+JSON.stringify(broken));
 const tools=['Tools/Art/R1AnatomyCorrection.cjs','Tools/Art/R1NecklineRegistration.cjs','Tools/Art/ReviewR1RelatedPoses.cjs','Tools/Art/RecordR1Provenance.cjs','Tools/Art/BuildWeaponSprites.cjs','Tools/Verification/RunR1Verification.cjs','Tools/Verification/AuditR1Anatomy.cjs','Tools/Verification/BuildR1Comparisons.cjs','Tools/Verification/BuildR1Gallery.cjs','Tools/Verification/BuildR1NativeReview.cjs','Tools/Verification/RecordR1ImageReview.cjs','Tools/Verification/FinalizeR1Delivery.cjs'];
 const registrations=['ArtDirection/candidates/Phase3Weapons_v001/r1-neckline-v001.json','ArtDirection/candidates/Phase3Weapons_v001/r1-neckline-v002.json'];
 const evidence=new Set([...walk(root),...tools,...registrations,...v.allowedDifferences.map(x=>x.path),...v.newGameFiles,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md']);
 for(const p of walk('Docs/Verification/Phase2Billboard/runs'))if(path.basename(p).startsWith('r1-'))evidence.add(p);
 for(const p of walk('Docs/Verification/WindowsBuilds'))if(path.basename(p).startsWith('r1-anatomy-win64-20261108-'))evidence.add(p);
 for(const p of walk('Docs/VisualAuditAndCamera/Evidence/r1-project-final-20261108-01'))evidence.add(p);
 write(ev+'/DeliveryManifest.json',{utc:new Date().toISOString(),scope:'Files and hashes; PNG evidence retained in place, not duplicated wholesale in backup. DeliveryValidation is a later self-excluded annex.',files:[...evidence].sort().map(p=>({path:p,bytes:fs.statSync(p).size,sha256:sha(p)}))});
 const copy=[...new Set([...walk(root).filter(p=>!p.endsWith('.png')),...tools,...registrations,...v.allowedDifferences.map(x=>x.path),...v.newGameFiles,'Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'])];
 const backup='R1CorrectionClosed_20261108_01';const r=cp.spawnSync(process.execPath,['Tools/Verification/BackupFiles.cjs',backup,...copy],{encoding:'utf8'});if(r.status!==0)throw Error(r.stderr||r.stdout);console.log(r.stdout.trim());
 const manifest=read('.phase-backups/'+backup+'/Manifest.json');for(const e of manifest.entries)if(sha(e.path)!==e.sha256||sha(e.backup)!==e.sha256)throw Error('Backup mismatch '+e.path);
 write(ev+'/DeliveryValidation.json',{utc:new Date().toISOString(),technicalR1CorrectionComplete:true,onlyAxeFront0Patched:true,otherConfirmedPosesUncorrected:9,humanArtApproval:false,phaseClosed:false,stoppedForReview:true,linksChecked:links.length,brokenLinks:broken,backup:'.phase-backups/'+backup+'/Manifest.json',verifiedCopies:manifest.entries.length});
 const annex=cp.spawnSync(process.execPath,['Tools/Verification/BackupFiles.cjs',backup+'_Validation',ev+'/DeliveryValidation.json'],{encoding:'utf8'});if(annex.status!==0)throw Error(annex.stderr||annex.stdout);console.log(annex.stdout.trim());
 for(const link of links)if(!fs.existsSync(link.to))throw Error('A final evidence link is still missing: '+link.to);
 console.log('Completed controlled R1 evidence delivery; phase remains open.');
}else throw Error('Choose verify or archive');
