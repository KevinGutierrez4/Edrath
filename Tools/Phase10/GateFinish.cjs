const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),base='ArtDirection/candidates/NivoriaFinish_v001/Evidence';
const prior=JSON.parse(fs.readFileSync(path.join(root,'ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence/BuildGate.json')));const files=new Set(prior.sources.map(x=>x.path));
function collect(dir,predicate){for(const e of fs.readdirSync(path.join(root,dir),{withFileTypes:true})){const p=dir+'/'+e.name;if(e.isDirectory())collect(p,predicate);else if(predicate(p))files.add(p);}}
collect('Assets/Game/Scripts',p=>/\.(cs|asmdef|asmref)(\.meta)?$/.test(p));collect('Assets/Game/Resources/Nivoria',()=>true);collect('Assets/Game/Data/Phase4Demo',()=>true);
collect('Assets/Game/Tests/EditMode',p=>/Nivoria.*\.cs(\.meta)?$/.test(p));
const sources=[...files].sort().map(p=>({path:p,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex')}));
const ids=process.argv.slice(2),freezePath=path.join(root,base,'FrozenSources.json');
if(ids[0]==='snapshot'){
 if(fs.existsSync(freezePath))throw Error('Preserve the source freeze');
 const launch=JSON.parse(fs.readFileSync(path.join(root,base,ids[1],'Launch.json')));
 const newer=sources.filter(s=>/\.(cs|shader|unity|png)$/.test(s.path)&&fs.statSync(path.join(root,s.path)).mtimeMs>Date.parse(launch.startedUtc)).map(s=>s.path);
 if(newer.length)throw Error('Sources changed after QA launch: '+newer.join(', '));
 fs.writeFileSync(freezePath,JSON.stringify({capturedUtc:new Date().toISOString(),qaRun:ids[1],qaStartedUtc:launch.startedUtc,sources},null,2));console.log(JSON.stringify({frozen:sources.length,qaRun:ids[1],newer}));process.exit(0);
}
if(ids.length<2||!ids.some(x=>x.startsWith('edit'))||!ids.some(x=>x.startsWith('play')))throw Error('Explicit EditMode and combined integration/regression receipts required');
const receipts=ids.map(id=>{if(!/^(edit|play)\d+$/.test(id))throw Error('Invalid QA ID');const r=JSON.parse(fs.readFileSync(path.join(root,base,id,'NativeResult.json')));if(!r.success||!r.fresh||r.nativeExitCode!==0||!r.result||+r.result.passed<=0||+r.result.failed!==0)throw Error('Unsuccessful QA: '+id);return {id,passed:+r.result.passed,utc:r.finishedUtc};});
const combined=ids.filter(x=>x.startsWith('play')).map(id=>fs.readFileSync(path.join(root,base,id,'results.xml'),'utf8')).join('\n');
for(const fixture of ['NivoriaFinishJourney','NivoriaRegionalJourney','EnemyAttackJourneyTests','EnemyCoordinationJourneyTests','CombatBalanceJourneyTests'])if(!combined.includes(fixture))throw Error('Missing required integration/regression fixture: '+fixture);
const frozen=JSON.parse(fs.readFileSync(freezePath));const old=new Map(frozen.sources.map(s=>[s.path,s.sha256]));const changed=sources.filter(s=>old.get(s.path)!==s.sha256).map(s=>s.path);if(changed.length||old.size!==sources.length)throw Error('Sources changed during QA: '+changed.join(', '));
const file=path.join(root,base,'BuildGate.json');if(fs.existsSync(file))throw Error('Preserve gate; use a new revision if source changed');
fs.writeFileSync(file,JSON.stringify({success:true,utc:new Date().toISOString(),receipts,sources},null,2));console.log(JSON.stringify({success:true,receipts,sources:sources.length}));
