'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/CharacterPolish/AudioR02Integration_20261202_01');
const command=process.argv[2];
function walk(rel){return fs.readdirSync(path.join(root,rel),{withFileTypes:true}).flatMap(e=>{const p=rel+'/'+e.name;if(e.isSymbolicLink())throw Error('Unexpected source link: '+p);return e.isDirectory()?walk(p):[p];});}
function rows(files){return files.map(p=>({path:p,sha256:hash(path.join(root,p))}));}
function compare(files){for(const f of files)assert.equal(hash(path.join(root,f.path)),f.sha256,'Source changed: '+f.path);}
if(command==='runtime-before'){
 const files=walk('Assets').filter(p=>(p.endsWith('.cs')||p.startsWith('Assets/Game/Resources/GameAudio_r02/'))&&!p.endsWith('.meta'));
 fs.writeFileSync(path.join(doc,'RuntimeBeforePlay.json'),JSON.stringify({utc:new Date().toISOString(),sources:rows(files)},null,2),{flag:'wx'});console.log(JSON.stringify({runtimeFiles:files.length}));
}else if(command==='source-before'){
 const files=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene'));
 const revision=process.argv[3]||'';assert(!revision||/^[0-9]{2}$/.test(revision));
 fs.writeFileSync(path.join(doc,'SourceBeforeFinalEdit'+revision+'.json'),JSON.stringify({utc:new Date().toISOString(),sources:rows(files)},null,2),{flag:'wx'});console.log(JSON.stringify({sourceFiles:files.length,revision}));
}else if(command==='gate'){
 const ids=['audio-animation-r02-edit-final-04','audio-animation-r02-play-01','audio-animation-room-help-02'];
 const runs=ids.map(id=>JSON.parse(fs.readFileSync(path.join(doc,'Processes',id,'NativeResult.json'),'utf8')));
 for(const run of runs)assert(run.success&&run.fresh&&run.nativeExitCode===0&&+run.result.failed===0&&+run.result.skipped===0,run.id);
 assert.equal(+runs[0].result.passed,6);assert(+runs[1].result.passed>=25,'Actual combat, NPC, options, grips and movement tests required');
 assert.equal(+runs[2].result.passed,1);
 const before=JSON.parse(fs.readFileSync(path.join(doc,'SourceBeforeFinalEdit04.json'),'utf8'));compare(before.sources);
 const runtime=JSON.parse(fs.readFileSync(path.join(doc,'RuntimeBeforePlay.json'),'utf8'));
 const probeFix=JSON.parse(fs.readFileSync(path.join(root,'.phase-backups/AudioR02ResumeBefore_20261202_01/NativeProbeFix.json'),'utf8'));
 const apiFix=JSON.parse(fs.readFileSync(path.join(root,'.phase-backups/AudioR02ResumeBefore_20261202_01/NativeApiCorrection.json'),'utf8'));
 const uiFix=JSON.parse(fs.readFileSync(path.join(root,'.phase-backups/AudioR02ResumeBefore_20261202_01/RoomHelp/Correction.json'),'utf8'));
 assert.equal(probeFix.path,'Assets/Game/Scripts/Phase7/Runtime/ApprovedAudioAnimationAcceptance.cs');
 assert.equal(apiFix.path,probeFix.path);assert.equal(apiFix.beforeSha256,probeFix.afterSha256);
 assert.deepEqual(uiFix.files.map(f=>f.path).sort(),['Assets/Game/Scripts/Phase7/Runtime/FirstLamentRoomArt.cs','Assets/Game/Scripts/Phase7/Runtime/FirstLamentMapAcceptance.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/FirstLamentEntranceJourney.cs'].sort());
 for(const f of runtime.sources){const ui=uiFix.files.find(p=>p.path===f.path);if(f.path===probeFix.path){assert.equal(f.sha256,probeFix.beforeSha256);assert.equal(hash(path.join(root,f.path)),apiFix.afterSha256);}else if(ui){assert.equal(f.sha256,ui.beforeSha256);assert.equal(hash(path.join(root,f.path)),ui.afterSha256);}else compare([f]);}
 const approved=JSON.parse(fs.readFileSync(path.join(root,'Docs/CharacterPolish/AudioRevision_r02/Manifest.json'),'utf8'));
 assert.equal(approved.samples.length,16);for(const sample of approved.samples)assert.equal(hash(path.join(root,'Assets/Game/Resources/GameAudio_r02',sample.name+'.wav')),sample.sha256);
 assert(!fs.existsSync(path.join(root,'.git')));assert(!fs.existsSync('C:/Users/Kevin/.git'));
 const gate={passed:true,utc:new Date().toISOString(),scope:'Approved R02 audio and locomotion continuity in cumulative F9 campaign; no Git; no new phase or independent demo.',executions:runs.map(r=>({id:r.id,passed:+r.result.passed,failed:+r.result.failed})),sources:before.sources,verificationOnlyChangesAfterPlay:[probeFix,apiFix],nativeRegressionCorrectionAfterPlay:uiFix,limits:['Human in-game mix and animation acceptance remain pending.','No new hand-drawn animation set claimed.','Historical batch GameView tests are not counted as passed.','Native-only probe correction compiled after PlayMode; its execution must pass in the new player before delivery.']};
 fs.writeFileSync(path.join(doc,'BuildGate.json'),JSON.stringify(gate,null,2),{flag:'wx'});console.log(JSON.stringify({passed:true,sourceFiles:gate.sources.length,executions:gate.executions}));
}else throw Error('Expected runtime-before, source-before or gate');
