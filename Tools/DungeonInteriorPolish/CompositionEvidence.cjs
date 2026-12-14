// Read-only inventory and hashes; writes only this task's evidence.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonComposition_20261205_01';
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const walk=p=>fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const protectedFiles=JSON.parse(fs.readFileSync(path.join(root,doc,'ProtectedFiles.json'))).map(r=>({...r,actual:hash(r.path),unchanged:hash(r.path)===r.sha256}));
const scenes=['VeldrathFirstLament','VeldrathWhisperGrove','VeldrathBlackPollen','VeldrathSanctuary'].map(name=>{
 const p='Assets/Scenes/'+name+'.unity',s=fs.readFileSync(path.join(root,p),'utf8'),num=k=>Number(s.match(new RegExp('  '+k+': (\\d+)'))?.[1]);
 return {path:p,sha256:hash(p),bytes:fs.statSync(path.join(root,p)).size,addedColliders:num('AddedColliderCount'),authoredTriangles:num('AuthoredTriangles'),importedTriangles:num('ImportedTriangles')};
});
const art=walk('Assets/Game/Art/Phase9DungeonComposition_v001').filter(p=>!p.endsWith('.meta')).map(p=>({path:p,sha256:hash(p),bytes:fs.statSync(path.join(root,p)).size}));
const results=walk(doc+'/Runs').filter(p=>p.endsWith('/Result.json')).map(p=>({path:p,...JSON.parse(fs.readFileSync(path.join(root,p)))}));
const ledger=fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(s=>JSON.parse(s));const own=new Map();for(const r of ledger)if(r.id.startsWith('phase9/dungeon-composition-20261205/'))own.set(r.id,r);
const registryTask=[...own.values()].map(r=>({id:r.id,rev:r.rev,status:r.status,files:r.files.length,missing:r.files.filter(f=>!fs.existsSync(path.join(root,f.path))).map(f=>f.path),changed:r.files.filter(f=>fs.existsSync(path.join(root,f.path))&&hash(f.path)!==f.sha256).map(f=>f.path)}));
const codeFolders=['Assets/Tools/StudioMapIntegration/Editor','Assets/Tools/StudioMapIntegration/Tests/EditMode','Assets/Game/Scripts/Phase7/Runtime','Assets/Game/Scripts/Phase7/Tests/PlayMode','Tools/DungeonInteriorPolish'];
const code=codeFolders.flatMap(dir=>fs.readdirSync(path.join(root,dir)).filter(n=>/^(DungeonComposition|DungeonCompletedExit|CanonicalDungeonCompletedExit|DungeonWorldSurface|Composition|RunComposition)/.test(n)&&/\.(cs|shader|cjs|py)$/.test(n)).map(n=>dir+'/'+n));
code.push('Assets/Tools/StudioMapIntegration/Tests/EditMode/LivingDungeonEditTests.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/FirstLamentMapJourney.cs','Tools/Verification/RunCompositionTests.cjs');
const files=[...new Set([...code,...scenes.map(r=>r.path),...art.map(r=>r.path)])].map(p=>({path:p,sha256:hash(p),bytes:fs.statSync(path.join(root,p)).size}));
const output={utc:new Date().toISOString(),protectedFiles,scenes,art,artBytes:art.reduce((n,r)=>n+r.bytes,0),results,registryTask,files};
fs.writeFileSync(path.join(root,doc,'EvidenceInventory.json'),JSON.stringify(output,null,2));
fs.writeFileSync(path.join(root,doc,'RegistryTaskCheck.json'),JSON.stringify({utc:output.utc,success:registryTask.every(r=>!r.missing.length&&!r.changed.length),records:registryTask},null,2));
console.log(JSON.stringify({protectedUnchanged:protectedFiles.filter(r=>r.unchanged).length,protectedTotal:protectedFiles.length,scenes,artFiles:art.length,artMiB:output.artBytes/1048576,results:results.map(r=>({id:r.id,success:r.success,counts:r.counts?{passed:r.counts.passed,failed:r.counts.failed}:null}))}));
