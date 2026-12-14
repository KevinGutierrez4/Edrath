'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
process.chdir(path.resolve(__dirname,'../..'));const root='ArtDirection/candidates/CharacterLocomotion_v003';
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
// Generated and removed by com.unity.test-framework.performance/Runtime/Utils.cs.
const runnerArtifacts=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
if(process.argv[2]==='before'){
 const sources=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')&&!runnerArtifacts.has(p)).map(p=>({path:p,sha256:sha(p)}));
 fs.writeFileSync(root+'/SourceBeforeFinalTests.json',JSON.stringify({utc:new Date().toISOString(),sources},null,2),{flag:'wx'});console.log({sources:sources.length});
}else if(process.argv[2]==='harness-revision'){
 const old=JSON.parse(fs.readFileSync(root+'/SourceBeforeFinalTests.json')),file='Assets/Game/Scripts/Phase7/Tests/PlayMode/CharacterLocomotionV3Journey.cs',backup='.phase-backups/CharacterLocomotionPixelGripTestBefore_20261203_01/'+file;
 assert.equal(sha(backup),old.sources.find(s=>s.path===file).sha256);
 for(const f of old.sources)if(f.path!==file&&!runnerArtifacts.has(f.path))assert.equal(sha(f.path),f.sha256,'Unexpected source change: '+f.path);
 fs.copyFileSync(root+'/SourceBeforeFinalTests.json',root+'/SourceBeforeFinalTests-initial-tolerance.json');
 const sources=old.sources.filter(f=>!runnerArtifacts.has(f.path)).map(f=>f.path===file?{path:file,sha256:sha(file)}:f);
 fs.writeFileSync(root+'/SourceBeforeFinalTests.json',JSON.stringify({utc:new Date().toISOString(),sources,excludedRunnerArtifacts:[...runnerArtifacts],harnessOnlyChange:{path:file,beforeSha256:sha(backup),afterSha256:sha(file),reason:'Measure grip in source texels with a real one-texel negative control; no gameplay or asset change after EditMode'}},null,2));
 console.log({harnessOnlyChange:file});
}else if(process.argv[2]==='gate'){
 const source=JSON.parse(fs.readFileSync(root+'/SourceBeforeFinalTests.json'));
 for(const f of source.sources)assert.equal(sha(f.path),f.sha256,'Changed after final test baseline: '+f.path);
 const ids=['edit-final-02','play-final-04'],runs=ids.map(id=>JSON.parse(fs.readFileSync(root+'/Evidence/'+id+'/NativeResult.json')));
 for(const r of runs)assert(r.success&&r.fresh&&r.nativeExitCode===0&&+r.result.failed===0&&+r.result.skipped===0,r.id);
 assert.equal(+runs[0].result.passed,7);assert.equal(+runs[1].result.passed,14);
 if(fs.existsSync(root+'/BuildGate.json')&&!fs.existsSync(root+'/BuildGate-attempt01.json'))fs.copyFileSync(root+'/BuildGate.json',root+'/BuildGate-attempt01.json');
 const gate={passed:true,utc:new Date().toISOString(),sources:source.sources,harnessOnlyChange:source.harnessOnlyChange,excludedRunnerArtifacts:source.excludedRunnerArtifacts,scope:'New walk/run anatomy and existing weapons verified in cumulative campaign',executions:runs.map(r=>({id:r.id,passed:+r.result.passed})),limits:['Human artistic acceptance pending.','Initial precision failure, first-import visual defect and interrupted build retained separately.']};
 fs.writeFileSync(root+'/BuildGate.json',JSON.stringify(gate,null,2));console.log({passed:true,sources:source.sources.length,tests:21});
}else throw Error('before or gate required');
