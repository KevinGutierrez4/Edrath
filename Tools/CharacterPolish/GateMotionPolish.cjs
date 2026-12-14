const fs=require('fs'),assert=require('assert/strict'),crypto=require('crypto');
const root='ArtDirection/candidates/CharacterMotionPolish_v005',sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),read=p=>JSON.parse(fs.readFileSync(p));
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
if(process.argv[2]==='before'){
 const transient=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
 const sources=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')&&!transient.has(p)).map(path=>({path,sha256:sha(path)}));
 const suffix=process.argv[3]||'';assert(/^(|-[a-z0-9-]+)$/.test(suffix));fs.writeFileSync(root+'/SourceBeforePlay'+suffix+'.json',JSON.stringify({utc:new Date().toISOString(),sources},null,2),{flag:'wx'});
 const path='Builds/Windows/edrath-f9-cumulative-20261203-03/Edrath.exe';if(!fs.existsSync(root+'/PreviousBuild.json'))fs.writeFileSync(root+'/PreviousBuild.json',JSON.stringify({path,sha256:sha(path)}),{flag:'wx'});console.log({sources:sources.length,suffix});
}else if(process.argv[2]==='gate'){
 const base=read(root+'/SourceBeforePlay-play-04.json');for(const f of base.sources)assert.equal(sha(f.path),f.sha256,'Source changed '+f.path);
 const runs=['focused-08','play-04'].map(id=>read(root+'/Evidence/'+id+'/NativeResult.json'));for(const r of runs)assert(r.success&&r.fresh&&r.nativeExitCode===0&&+r.result.failed===0&&+r.result.skipped===0&&+r.result.inconclusive===0);
 assert.equal(+runs[0].result.passed,16);assert.equal(+runs[1].result.passed,15);
 for(const [i,r] of runs.entries()){
  const xml=fs.readFileSync(root+'/Evidence/'+r.id+'/results.xml','utf8'),cases=[...xml.matchAll(/<test-case\s+[^>]*fullname="([^"]+)"/g)].map(m=>m[1]);
  assert.equal(cases.length,i===0?16:15);assert.equal(new Set(cases).size,cases.length);
  const allowed=i===0?['CharacterMotionPolishTests','CharacterMotionPolishCaptureTests','CharacterMouseReviewTests','CharacterLocomotionV3Tests','ApprovedAudioAnimationTests']:['CharacterMotionPolishJourney','WeaponGripJourneyTests','WeaponAcceptanceJourneyTests','CharacterOptionsJourneyTests'];
  for(const name of cases)assert(allowed.some(type=>name.includes('.'+type+'.')),'Unexpected test '+name);
 }
 fs.writeFileSync(root+'/BuildGate.json',JSON.stringify({passed:true,utc:new Date().toISOString(),sources:base.sources,executions:runs.map(r=>({id:r.id,passed:+r.result.passed})),scope:'Six authorized character motion refinements plus isolation of interactive test bridge from CLI runs; human naturalness acceptance pending'},null,2),{flag:'wx'});console.log({passed:true,edit:16,play:15});
}else throw Error('before or gate');
