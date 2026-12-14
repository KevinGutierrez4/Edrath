const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc='Docs/CharacterPolish/20261202_01';
const refreshing=process.argv.includes('--refresh-ui');
const ids=refreshing?['character-ui-refresh-edit-02','character-polish-play-03','character-ui-refresh-play-01']:['character-polish-edit-final-01','character-polish-play-03','character-npc-campaign-final-01'];
const runs=ids.map(id=>JSON.parse(fs.readFileSync(path.join(root,doc,'Processes',id,'NativeResult.json'))));
for(const r of runs)assert(r.success&&r.fresh&&r.nativeExitCode===0&&+r.result.failed===0&&+r.result.skipped===0,r.id);
assert.equal(+runs[0].result.passed,11);assert.equal(+runs[1].result.passed,24);assert.equal(+runs[2].result.passed,refreshing?3:1);
const manifest=JSON.parse(fs.readFileSync(path.join(root,doc,'AudioManifest.json'),'utf8'));
for(const f of manifest.files)assert.equal(hash(path.join(root,f.path)),f.sha256,'Authored WAV changed: '+f.path);
function walk(rel){return fs.readdirSync(path.join(root,rel),{withFileTypes:true}).flatMap(e=>{
 const p=rel+'/'+e.name;if(e.isSymbolicLink())throw Error('Source reparse point: '+p);return e.isDirectory()?walk(p):[p];
});}
const all=['Assets','Packages','ProjectSettings'].flatMap(walk),excluded=all.filter(p=>p.startsWith('Assets/InitTestScene'));
assert(!fs.readFileSync(path.join(root,'ProjectSettings/EditorBuildSettings.asset'),'utf8').includes('InitTestScene'));
const sources=all.filter(p=>!excluded.includes(p)).map(p=>({path:p,sha256:hash(path.join(root,p))}));
if(refreshing){
 const oldGate=JSON.parse(fs.readFileSync(path.join(root,doc,'BuildGate.json'),'utf8'));
 const allowed=new Map([
  ['Assets/Game/Scripts/Runtime/UI/EdrathOptionsView.cs','68f6240350549895e0fb30a8b83f5d67fa46dbfd4d58a074dac37a12520ddea5'],
  ['Assets/Game/Tests/PlayMode/CharacterOptionsJourneyTests.cs','60f4b045d5b319ec1ff1e83d57bd1e64a8fc034713b7c33888a09493867aa58b']
 ]);
 for(const f of oldGate.sources)assert.equal(hash(path.join(root,f.path)),allowed.get(f.path)||f.sha256,'Unexpected source drift during UI refresh: '+f.path);
 for(const f of sources)assert(oldGate.sources.some(o=>o.path===f.path),'Unexpected source addition: '+f.path);
 fs.copyFileSync(path.join(root,doc,'BuildGate.json'),path.join(root,doc,'BuildGateBeforeUiChange.json'),fs.constants.COPYFILE_EXCL);
}
const previous='Docs/Phase9/RouteContinuity_20261201_01/BuildGate.json';let protectedChecks=[];
if(fs.existsSync(path.join(root,previous))){
 const old=JSON.parse(fs.readFileSync(path.join(root,previous),'utf8'));
 for(const f of old.sources.filter(f=>f.path.startsWith('Assets/Game/Scripts/Runtime/Camera/')||f.path.startsWith('Assets/Game/Scripts/Runtime/Player/')||f.path==='Assets/Scenes/VeldrathReference.unity'||f.path==='Assets/Game/Prefabs/Characters/Protagonist_Provisional.prefab')){
  const actual=hash(path.join(root,f.path));
  if(actual!==f.sha256){
   // The December 1 gate predates the separately authorized Options modal hook.
   // Pin that one exact prior change; never accept arbitrary camera drift or revert it.
   const report=JSON.parse(fs.readFileSync(path.join(root,doc,'PriorUiSourceDifference.json'),'utf8'));
   assert.equal(report.changed.length,1);const known=report.changed[0];
   assert.equal(f.path,'Assets/Game/Scripts/Runtime/Camera/ThirdPersonOrbitControl.cs');
   assert.equal(actual,'66749c693cea8b630f4dbb2372316cc32b2f64ce0c5a08c9ab961874c4740c1b');
   assert.equal(known.currentSha256,actual);assert.equal(known.oldSha256,f.sha256);
   assert(Date.parse(known.mtimeUtc)<Date.parse(report.ownFirstBaselineStartedUtc));
   protectedChecks.push({...f,sha256:actual,reason:'Exact prior Options modal hook, present before this task; preserved and exercised by current CharacterOptionsJourney tests.'});
  }else protectedChecks.push(f);
 }
}
const gate={passed:true,utc:new Date().toISOString(),executions:ids,executedCounts:runs.map(r=>({id:r.id,passed:+r.result.passed,failed:+r.result.failed})),
 scope:'F9 cumulative campaign, existing protagonist/clothing/grips, original game SFX and nonverbal NPC dialogue. No new phase/demo.',
 notPassed:['Two legacy PixelMotion GameView tests failed in initial batch execution because WaitForEndOfFrame is unsupported; not included in final background scope. Runtime camera unchanged. Human visual/listening review remains pending.'],
 protectedChecks,transientTestScenesExcluded:excluded,sources};
fs.writeFileSync(path.join(root,doc,'BuildGate.json'),JSON.stringify({...gate,priorUiRefresh:refreshing},null,2),{flag:refreshing?'w':'wx'});
console.log(JSON.stringify({passed:true,files:sources.length,protectedChecks:protectedChecks.length,counts:gate.executedCounts}));
