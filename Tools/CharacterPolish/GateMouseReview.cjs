const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto');
process.chdir(path.resolve(__dirname,'../..'));
const root='ArtDirection/candidates/CharacterLocomotion_v004_MouseReview';
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const transient=new Set(['Assets/Resources/PerformanceTestRunInfo.json','Assets/Resources/PerformanceTestRunInfo.json.meta','Assets/Resources/PerformanceTestRunSettings.json','Assets/Resources/PerformanceTestRunSettings.json.meta']);
if(process.argv[2]==='before'){
 const imported=JSON.parse(fs.readFileSync(root+'/Evidence/import-02/NativeResult.json'));assert(imported.success&&imported.nativeExitCode===0);
 const reg=JSON.parse(fs.readFileSync(root+'/Registration.json')),file='Assets/Game/Art/ModularAppearance_v001/parts.json',parts=JSON.parse(fs.readFileSync(file));
 for(const e of reg.entries){assert.equal(sha(e.target),e.sha256);const s=parts.sources.find(s=>s.name===e.name);for(const k of ['waist','torso','headPose','sha256']){if(k==='torso')s.torso={x:e.torso[0],y:e.torso[1],w:e.torso[2],h:e.torso[3]};else s[k]=e[k];}}
 fs.writeFileSync(file,JSON.stringify(parts,null,2)+'\n');
 const files=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')&&!transient.has(p)).concat([root+'/Registration.json','Tools/Art/ActionHeadPixels.cjs','Tools/Art/PrepareLocomotionV3.cjs']);
 fs.writeFileSync(root+'/SourceBeforeTests.json',JSON.stringify({utc:new Date().toISOString(),sources:files.map(path=>({path,sha256:sha(path)}))},null,2),{flag:'wx'});
 const previous='Builds/Windows/edrath-f9-cumulative-20261203-02/Edrath.exe';fs.writeFileSync(root+'/PreviousBuild.json',JSON.stringify({path:previous,sha256:sha(previous)}),{flag:'wx'});console.log({sources:files.length});
}else if(process.argv[2]==='gate'){
 const base=JSON.parse(fs.readFileSync(root+'/SourceBeforeTests.json'));for(const f of base.sources)assert.equal(sha(f.path),f.sha256,f.path);
 const runs=['edit-01','play-01'].map(id=>JSON.parse(fs.readFileSync(root+'/Evidence/'+id+'/NativeResult.json')));for(const r of runs)assert(r.success&&r.fresh&&r.nativeExitCode===0&&+r.result.failed===0&&+r.result.skipped===0,r.id);
 assert.equal(+runs[0].result.passed,9);assert.equal(+runs[1].result.passed,14);
 fs.writeFileSync(root+'/BuildGate.json',JSON.stringify({passed:true,utc:new Date().toISOString(),sources:base.sources,executions:runs.map(r=>({id:r.id,passed:+r.result.passed})),scope:'Video-requested correction: two head masks and128 garment waist anchors in existing cumulative campaign; human visual approval pending'},null,2),{flag:'wx'});console.log({passed:true,edit:9,play:14});
}else throw Error('before or gate required');
