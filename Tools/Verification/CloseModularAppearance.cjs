const fs=require('fs'),path=require('path'),crypto=require('crypto');
const buildId=process.argv[2],out=process.argv[3];if(!buildId||!out||fs.existsSync(out))throw Error('Build id and fresh manifest required');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const read=p=>JSON.parse(fs.readFileSync(p));const base='Docs/Verification/ModularAppearance/';
const evidence={edit:'Docs/Verification/Phase2Billboard/runs/modular-final-edit-20261105-01.json',play:'Docs/Verification/Phase2Billboard/runs/modular-final-play-20261105-02.json',build:`Docs/Verification/WindowsBuilds/${buildId}.json`,player:`Docs/Verification/WindowsBuilds/${buildId}-player/result.json`,exit:`Docs/Verification/WindowsBuilds/${buildId}-player/exit.json`,reopened:`Docs/Verification/WindowsBuilds/${buildId}-reopened/result.json`,reopenedExit:`Docs/Verification/WindowsBuilds/${buildId}-reopened/exit.json`,integrity:base+'integrity-final.json',source:base+'build-source-final.json',visual:base+'visual-review-final.json',gallery:'Docs/Verification/Phase3/captures-20261105T050857036/gallery.json'};
evidence.source=base+'build-source-final-02.json';
evidence.integrity=base+'integrity-final-02.json';
const r=Object.fromEntries(Object.entries(evidence).map(([k,p])=>[k,read(p)]));
evidence.ui='Docs/Verification/Phase2Billboard/runs/modular-tabs-ui-play-20261105-01.json';
const ui=read(evidence.ui);if(!ui.success||ui.passed!==1||ui.failed||ui.skipped||ui.inconclusive)throw Error('Final caption and creator regression failed');
for(const [mode,count]of [['edit',74],['play',82]]){
 const v=r[mode];if(!v.success||v.passed!==count||v.failed||v.skipped||v.inconclusive)throw Error(mode+' did not pass');
 const xml=fs.readFileSync(evidence[mode].replace(/json$/,'xml'),'utf8'),header=xml.match(/<test-run\s[^>]*>/)[0];
 if(!header.includes(`passed="${count}"`)||!header.includes('failed="0"'))throw Error(mode+' XML mismatch');
 evidence[mode+'Xml']=evidence[mode].replace(/json$/,'xml');
}
if(!r.build.success||r.build.errors)throw Error('Build failed');
for(const [name,exit,min]of [['player','exit',196],['reopened','reopenedExit',8]])if(!r[name].success||r[name].error||r[name].gameErrors||r[name].checks.length<min||!r[name].checks.every(c=>c.passed)||r[exit].code!==0)throw Error(name+' native verification failed');
if(!r.player.checks.some(c=>c.name==='Native continue restores latest confirmed appearance')||!r.reopened.checks.some(c=>c.name==='Fresh process continue restores the selected modular parts'))throw Error('Wrong native journey');
for(const k of ['integrity','source','visual'])if(!r[k].success)throw Error(k+' failed');
if(r.gallery.shots.length!==16||r.gallery.shots.some(s=>s.unequalPixels!==0))throw Error('Actual four-resolution gallery failed');
const baseline='.phase-backups/ModularAppearanceBefore_20261104_01',old=new Map(read(baseline+'/Manifest.json').manifest.map(e=>[e.path.replaceAll('\\','/'),e]));
const files=[];function visit(p){for(const e of fs.readdirSync(p,{withFileTypes:true})){const f=p+'/'+e.name;if(e.isDirectory())visit(f);else if(f!==out)files.push(f);}}
for(const p of ['Assets','Tools','Docs/Phase3','Docs/Checklists','Packages','ProjectSettings','ArtDirection/candidates/ModularAppearance_v001'])visit(p);files.push('ArtDirection/assets.jsonl');
const created=[],modified=[];for(const p of new Set(files)){const hash=sha(p),entry=old.get(p);if(!entry)created.push({path:p,bytes:fs.statSync(p).size,sha256:hash});else if(hash!==entry.sha256)modified.push({path:p,before:entry.sha256,sha256:hash,backup:baseline+'/'+p});}
const artifactPaths=[];function artifactVisit(p){const s=fs.statSync(p);if(s.isDirectory()){for(const n of fs.readdirSync(p))artifactVisit(p+'/'+n);}else artifactPaths.push(p);}
artifactVisit(base.replace(/\/$/,''));
for(const folder of ['Docs/Verification/WindowsBuilds','Docs/Verification/Phase2Billboard/runs','Docs/Verification/Phase3/runs','Docs/Verification/Phase1'])for(const name of fs.readdirSync(folder))if(name.startsWith('modular-'))artifactVisit(folder+'/'+name);
for(const folder of ['Docs/Verification/Phase3/captures-20261105T045318599','Docs/Verification/Phase3/captures-20261105T050857036'])artifactVisit(folder);
const artifacts=[...new Set(artifactPaths)].map(p=>({path:p,bytes:fs.statSync(p).size,sha256:sha(p)}));
const buildFiles=[];function buildVisit(p){for(const e of fs.readdirSync(p,{withFileTypes:true})){const f=p+'/'+e.name;if(e.isDirectory())buildVisit(f);else buildFiles.push({path:f,bytes:fs.statSync(f).size,sha256:sha(f)});}}buildVisit('Builds/Windows/'+buildId);
const result={utc:new Date().toISOString(),scope:'Authorized modular appearance extension of Phase 3; Phase 4 excluded; prototype art candidate, no human approval inferred.',success:true,counts:{edit:r.edit.passed,play:r.play.passed,native:r.player.checks.length,reopened:r.reopened.checks.length,originalFrames:704,partPNGs:288,selectablePartPNGs:264,generatedSheets:7,compositionImages:360,gameLocomotionImages:144,gameCombatImages:144,actualResolutionImages:16},buildId,baseline,protectedFiles:r.integrity.protectedFiles,modified,created,evidence:Object.fromEntries(Object.entries(evidence).map(([k,p])=>[k,{path:p,sha256:sha(p)}])),manifestSelfHashExcluded:true};
result.artifacts=artifacts;result.buildFiles=buildFiles;
fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({...result,modified:modified.length,created:created.length,artifacts:artifacts.length,buildFiles:buildFiles.length,evidence:Object.keys(evidence)}));
