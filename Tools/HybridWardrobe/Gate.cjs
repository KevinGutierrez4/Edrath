const fs=require('fs'),crypto=require('crypto'),assert=require('assert/strict');
const root='ArtDirection/candidates/HybridWardrobe_v001',sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const read=p=>JSON.parse(fs.readFileSync(p,'utf8'));
if(process.argv[2]==='before'){
 const transient=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
 const sources=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')&&!transient.has(p)).map(path=>({path,sha256:sha(path)}));
 fs.writeFileSync(root+'/SourceBeforeFinalTests.json',JSON.stringify({utc:new Date().toISOString(),sources},null,2),{flag:'wx'});
 const path='Builds/Windows/edrath-f9-cumulative-20261203-04/Edrath.exe';if(!fs.existsSync(root+'/PreviousBuild.json'))fs.writeFileSync(root+'/PreviousBuild.json',JSON.stringify({path,sha256:sha(path)}),{flag:'wx'});console.log({sources:sources.length});
}else if(process.argv[2]==='gate'){
 const baseline=read(root+'/SourceBeforeFinalTests.json');for(const f of baseline.sources)assert.equal(sha(f.path),f.sha256,'Source changed '+f.path);
 const preserved=read(root+'/PreservedSourcesBefore.json');for(const f of preserved)assert.equal(sha(f.path),f.sha256,'Approved source changed '+f.path);
 const previous=read(root+'/PreviousBuild.json');assert.equal(sha(previous.path),previous.sha256);
 const ids=process.argv.slice(3);assert.equal(ids.length,2);const runs=ids.map(id=>read(root+'/Evidence/'+id+'/NativeResult.json'));
 const names=[];for(const r of runs){assert(r.success&&r.fresh&&r.nativeExitCode===0&&+r.result.failed===0&&+r.result.skipped===0&&+r.result.inconclusive===0);const xml=fs.readFileSync(root+'/Evidence/'+r.id+'/results.xml','utf8'),cases=[...xml.matchAll(/<test-case\s+[^>]*fullname="([^"]+)"/g)].map(m=>m[1]);assert.equal(cases.length,+r.result.passed);names.push(...cases);}
 for(const type of ['HybridWardrobeTests','HybridWardrobeCaptureTests','HybridWardrobeJourney','CharacterOptionsJourneyTests','WeaponGripJourneyTests','WeaponAcceptanceJourneyTests','CharacterMotionPolishJourney'])assert(names.some(n=>n.includes('.'+type+'.')),'Missing current regression '+type);
 fs.writeFileSync(root+'/BuildGate.json',JSON.stringify({passed:true,utc:new Date().toISOString(),sources:baseline.sources,executions:runs.map(r=>({id:r.id,passed:+r.result.passed})),tests:names,humanArtApproved:false,scope:'Full initial hybrid wardrobe integrated into normal cumulative campaign; no phase closure'},null,2),{flag:'wx'});console.log({passed:true,edit:+runs[0].result.passed,play:+runs[1].result.passed,sources:baseline.sources.length});
}else throw Error('before or gate');
