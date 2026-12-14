const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),base=path.join(root,'Docs/Phase10/EnemyPolish_20261206/Evidence');
fs.mkdirSync(base,{recursive:true});
const prior=JSON.parse(fs.readFileSync(path.join(root,'ArtDirection/candidates/NivoriaFinish_v001/Evidence/BuildGate.json')));
const files=new Set(prior.sources.map(s=>s.path));
function collect(dir,test){for(const e of fs.readdirSync(path.join(root,dir),{withFileTypes:true})){const p=dir+'/'+e.name;if(e.isDirectory())collect(p,test);else if(test(p))files.add(p);}}
collect('Assets/Game/Scripts',p=>/\.(cs|asmdef|asmref)(\.meta)?$/.test(p));
for(const dir of ['Assets/Game/Resources/Nivoria','Assets/Game/Resources/EnemyAbilities'])collect(dir,()=>true);
const sources=[...files].sort().map(p=>({path:p,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex')}));
const args=process.argv.slice(2),freezePath=path.join(base,'FrozenSources.json'),runs=path.join(root,'ArtDirection/candidates/NivoriaFinish_v001/Evidence');
if(args[0]==='snapshot'){
 if(fs.existsSync(freezePath))throw Error('Preserve prior source freeze');
 const launch=JSON.parse(fs.readFileSync(path.join(runs,args[1],'Launch.json')));
 const newer=sources.filter(s=>/\.(cs|shader|png|unity)$/.test(s.path)&&fs.statSync(path.join(root,s.path)).mtimeMs>Date.parse(launch.startedUtc));
 if(newer.length)throw Error('Source changed since QA launch: '+JSON.stringify(newer));
 fs.writeFileSync(freezePath,JSON.stringify({utc:new Date().toISOString(),qaRun:args[1],sources},null,2));console.log(JSON.stringify({frozen:sources.length}));process.exit(0);
}
if(args.length!==3)throw Error('Final EditMode, complete PlayMode regression and verifier follow-up IDs required');
const receipts=args.map(id=>{if(!/^enemy-polish-(edit|play)\d+$/.test(id))throw Error('Invalid run ID');const r=JSON.parse(fs.readFileSync(path.join(runs,id,'NativeResult.json')));if(!r.success||!r.fresh||r.nativeExitCode!==0||+r.result.failed!==0)throw Error('QA failed: '+id);return{id,passed:+r.result.passed,finishedUtc:r.finishedUtc};});
const edit=fs.readFileSync(path.join(runs,args[0],'results.xml'),'utf8'),play=args.slice(1).map(id=>fs.readFileSync(path.join(runs,id,'results.xml'),'utf8')).join('\n');
if(!edit.includes('NivoriaSilhouetteTests'))throw Error('Missing silhouette acceptance tests');
for(const name of ['EnemySilhouetteAtlasAndAttackPreparationReview','EnemyAttackJourneyTests','EnemyCoordinationJourneyTests','CombatBalanceJourneyTests','EnemyAbilityJourneyTests','EnemyAbilityCampaignJourney','NivoriaRegionalJourney'])if(!play.includes(name))throw Error('Missing fixture '+name);
const frozen=JSON.parse(fs.readFileSync(freezePath)),old=new Map(frozen.sources.map(s=>[s.path,s.sha256]));
const changed=sources.filter(s=>old.get(s.path)!==s.sha256);if(changed.length||old.size!==sources.length)throw Error('Sources changed during QA: '+JSON.stringify(changed));
const priorGate=JSON.parse(fs.readFileSync(path.join(base,'BuildGate-Build09.json'))),priorMap=new Map(priorGate.sources.map(s=>[s.path,s.sha256]));
const verifierOnlyChanges=sources.filter(s=>priorMap.get(s.path)!==s.sha256);
if(verifierOnlyChanges.some(s=>s.path!=='Assets/Game/Scripts/Phase10/Runtime/NivoriaNativeVerification.Regional.cs'))throw Error('Changes beyond opt-in verifier follow-up');
const target=path.join(base,'BuildGate.json');if(fs.existsSync(target))throw Error('Preserve existing gate');
fs.writeFileSync(target,JSON.stringify({success:true,utc:new Date().toISOString(),receipts,verifierOnlyChanges,sources},null,2));console.log(JSON.stringify({success:true,receipts,sources:sources.length}));
