const fs=require('fs'),path=require('path'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));
const doc='Docs/EnemyAbilities_20261206',shared='ArtDirection/candidates/NivoriaFinish_v001/Evidence/',buildDoc='Docs/Phase10/AttackMotion_20261206/Evidence/';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const gate=read(buildDoc+'BuildGate.json');if(!gate.success||gate.sources.length<1000)throw Error('Shared frozen source gate required');
const changed=gate.sources.filter(r=>!fs.existsSync(r.path)||hash(r.path)!==r.sha256).map(r=>r.path);if(changed.length)throw Error('Shared sources differ: '+changed.join(','));
const receipts=[];
for(const [original,id,action] of [['enemy-motion-edit02','shared-motion-edit02','edit'],['enemy-motion-play01','shared-motion-play01','play']])
{
 const source=shared+original+'/NativeResult.json',r=read(source),xml=shared+original+'/results.xml';
 if(!r.success||!r.fresh||r.result.result!=='Passed'||+r.result.failed!==0||+r.result.skipped!==0)throw Error('Actual shared test run must have passed');
 const cases=[...fs.readFileSync(xml,'utf8').matchAll(/<test-case\b([^>]+)>/g)].map(m=>Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(a=>[a[1],a[2]])));
 const own=cases.filter(c=>(c.fullname||'').includes('EnemyAbility'));if(own.length<5||own.some(c=>c.result!=='Passed'))throw Error('Own 3D contract and campaign tests must actually be included');
 const folder=doc+'/Runs/'+id;fs.mkdirSync(folder,{recursive:true});const receipt={id,action,success:true,fresh:true,counts:r.result,started:r.startedUtc,finished:r.finishedUtc,provenance:'Existing shared Unity run on this same project; not a new execution',originalReceipt:source,originalReceiptSha256:hash(source),originalXml:xml,originalXmlSha256:hash(xml),ownTests:own.map(c=>({name:c.fullname,result:c.result}))};
 fs.writeFileSync(folder+'/Result.json',JSON.stringify(receipt,null,2));receipts.push(receipt);
}
const source=buildDoc+'edrath-f10-cumulative-20261206-11-build/NativeResult.json',native=read(source),r=native.result;
if(!native.success||!native.fresh||r.result!=='Succeeded'||r.errors!==0||!fs.existsSync(r.path))throw Error('Completed cumulative build required');
fs.writeFileSync(doc+'/BuildResult.json',JSON.stringify({...r,success:true,configuration:'Development Windows x64',sharedExistingBuild:true,originalReceipt:source,originalReceiptSha256:hash(source)},null,2));
fs.writeFileSync(doc+'/BuildGate.json',JSON.stringify({...gate,success:true,originalGate:buildDoc+'BuildGate.json',originalGateSha256:hash(buildDoc+'BuildGate.json'),adoptedUtc:new Date().toISOString(),noAdditionalBuildCreated:true},null,2));
fs.writeFileSync(doc+'/SharedVerification.json',JSON.stringify({success:true,utc:new Date().toISOString(),sourceCount:gate.sources.length,changed:[],receipts:receipts.map(r=>({id:r.id,passed:r.counts.passed,ownTests:r.ownTests})),build:r.path,noAdditionalEditorOrBuildStarted:true},null,2));
console.log(JSON.stringify({sharedSourcesVerified:gate.sources.length,edit:receipts[0].counts.passed,play:receipts[1].counts.passed,build:r.path}));
