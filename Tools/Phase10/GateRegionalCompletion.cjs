const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),base='ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence';
const ids=process.argv.slice(2);if(ids.length<3)throw Error('Explicit fresh EditMode, integration and regression receipts required');
const receipts=ids.map(id=>{if(!/^(edit|play)\d+$/.test(id))throw Error('Invalid QA ID');const r=JSON.parse(fs.readFileSync(path.join(root,base,id,'NativeResult.json')));if(!r.success||!r.fresh||r.nativeExitCode!==0||!r.result||+r.result.passed<=0||+r.result.failed!==0)throw Error('Unsuccessful QA: '+id);return {id,passed:+r.result.passed,utc:r.finishedUtc};});
if(!ids.some(x=>x.startsWith('edit'))||ids.filter(x=>x.startsWith('play')).length<2)throw Error('Both integration and regression required');
const prior=JSON.parse(fs.readFileSync(path.join(root,'ArtDirection/candidates/NivoriaMapPolish_v001/Evidence/BuildGate.json')));const files=new Set(prior.sources.map(x=>x.path));
function collect(dir,predicate){for(const e of fs.readdirSync(path.join(root,dir),{withFileTypes:true})){const p=dir+'/'+e.name;if(e.isDirectory())collect(p,predicate);else if(predicate(p))files.add(p);}}
collect('Assets/Game/Scripts',p=>/\.(cs|asmdef|asmref)(\.meta)?$/.test(p));collect('Assets/Game/Resources/Nivoria',()=>true);collect('Assets/Game/Data/Phase4Demo',()=>true);
for(const p of ['Assets/Game/Tests/EditMode/NivoriaRegionalRulesTests.cs','Assets/Game/Tests/EditMode/NivoriaRegionalRulesTests.cs.meta'])files.add(p);
const sources=[...files].sort().map(p=>({path:p,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex')}));
const file=path.join(root,base,'BuildGate.json');if(fs.existsSync(file))throw Error('Preserve gate; use a new revision if source changed');
fs.writeFileSync(file,JSON.stringify({success:true,utc:new Date().toISOString(),receipts,sources},null,2));console.log(JSON.stringify({success:true,receipts,sources:sources.length}));
