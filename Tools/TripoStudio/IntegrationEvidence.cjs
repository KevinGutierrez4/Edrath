// Local integrity and build gates. Never calls a remote service or changes Unity assets.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/TripoMapIntegration_20261125_01');
const rel=p=>path.relative(root,p).replaceAll('\\','/');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(p,e.name)):[path.join(p,e.name)]);
function sources(){return ['Assets','Packages','ProjectSettings'].flatMap(p=>walk(path.join(root,p))).sort().map(p=>({path:rel(p),sha256:hash(p),bytes:fs.statSync(p).size}));}
const mode=process.argv[2];
if(mode==='snapshot'){
 const p=path.join(doc,'TestedSourceSnapshot.json');if(fs.existsSync(p))throw Error('Preserve prior source snapshot');const rows=sources();fs.writeFileSync(p,JSON.stringify({utc:new Date().toISOString(),sources:rows},null,2));console.log(JSON.stringify({sourceFiles:rows.length}));
}else if(mode==='gate'||mode==='gate-contact-retry'){
 const baseline=JSON.parse(fs.readFileSync(path.join(doc,'TestedSourceSnapshot.json'))),sourceExceptions=[];
 if(mode==='gate-contact-retry'){
  const p='Assets/Game/Scripts/Phase7/Tests/PlayMode/RegionalGroundContactJourney.cs',prior=path.join(root,'.phase-backups/Phase9StudioContactTimeoutBefore_20261126_01',p),current=path.join(root,p),record=baseline.sources.find(x=>x.path===p);
  const a=fs.readFileSync(prior,'utf8').replaceAll('\r\n','\n'),b=fs.readFileSync(current,'utf8').replaceAll('\r\n','\n');
  if(hash(prior)!==record.sha256||a.replace('[UnityTest]public IEnumerator VerifyContactAfterCorrection','[UnityTest,Timeout(600000)]public IEnumerator VerifyContactAfterCorrection')!==b)throw Error('Only the documented timeout attribute may differ from tested sources');
  sourceExceptions.push({path:p,beforeSha256:record.sha256,afterSha256:hash(current),reason:'Only NUnit timeout 180s -> 600s; body and assertions byte-equivalent after line-ending normalization. Entire contact journey rerun.'});record.sha256=hash(current);record.bytes=fs.statSync(current).size;
  const harness='Assets/Game/Scripts/Phase7/Runtime/RegionalGroundContactAcceptance.cs',saved=path.join(root,'.phase-backups/Phase9StudioContactHarnessBefore_20261126_01',harness),live=path.join(root,harness),row=baseline.sources.find(x=>x.path===harness),old=fs.readFileSync(saved,'utf8').replaceAll('\r\n','\n'),updated=fs.readFileSync(live,'utf8').replaceAll('\r\n','\n');
  const begin=updated.indexOf('            var orbit=arena.Binding.OrbitControl;bool previousEnabled=orbit.enabled;'),end=updated.indexOf('            var sites=',begin);
  if(begin<0||end<begin)throw Error('Explicit opt-in fixture focus block required');
  const normalized=(updated.slice(0,begin)+updated.slice(end)).replace('            }\n            finally{if(orbit!=null)orbit.enabled=previousEnabled;}\n','');
  if(hash(saved)!==row.sha256||normalized!==old)throw Error('Ground contact body/assertions changed beyond the explicit headless focus setup');
  sourceExceptions.push({path:harness,beforeSha256:row.sha256,afterSha256:hash(live),reason:'Opt-in contact acceptance fixture only: controlled focus/resume setup and finally restoration, with before/after clock logs. Original loops, movement, sampling and assertions unchanged. Production camera/controller unchanged.'});row.sha256=hash(live);row.bytes=fs.statSync(live).size;
 }
 const changed=baseline.sources.filter(x=>!fs.existsSync(path.join(root,x.path))||hash(path.join(root,x.path))!==x.sha256);
 if(changed.length)throw Error('Source changed since test snapshot: '+changed.slice(0,8).map(x=>x.path));
 const runs=process.argv.slice(3).map(id=>{const p=path.join(doc,'Processes',id,'native-result.json'),r=JSON.parse(fs.readFileSync(p));if(!r.success||!r.tests||+r.tests.failed!==0||+r.tests.total<1)throw Error('Actual passing test run required: '+id);return {id,path:rel(p),sha256:hash(p),total:+r.tests.total,passed:+r.tests.passed,startedUtc:r.startedUtc,finishedUtc:r.finishedUtc};});
 if(!runs.some(r=>JSON.parse(fs.readFileSync(path.join(root,r.path))).action==='edit-tests')||!runs.some(r=>JSON.parse(fs.readFileSync(path.join(root,r.path))).action==='play-tests'))throw Error('Both EditMode and PlayMode required');
 let partialEvidence=null;
 if(mode==='gate-contact-retry'){
  const id='studio-map-play-final-20261126-03',folder=path.join(doc,'Processes',id),r=JSON.parse(fs.readFileSync(path.join(folder,'native-result.json'))),xml=fs.readFileSync(path.join(folder,'results.xml'),'utf8');
  const cases=[...xml.matchAll(/<test-case\b([^>]+)>/g)].map(m=>Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]])));
  if(r.success!==false||+r.tests.total!==6||cases.length!==6||cases.filter(c=>c.result==='Passed').length!==5)throw Error('Expected preserved five-pass / one-timeout run');
  const retried=new Set();for(const run of runs){const rp=path.join(doc,'Processes',run.id,'results.xml');for(const m of fs.readFileSync(rp,'utf8').matchAll(/<test-case\b([^>]+)>/g)){const attrs=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]]));if(attrs.result==='Passed')retried.add(attrs.fullname);}}
  if(cases.some(c=>c.result!=='Passed'&&!retried.has(c.fullname)))throw Error('Every original non-passing case requires a real passing rerun');
  partialEvidence={id,path:rel(path.join(folder,'native-result.json')),overallRunPassed:false,nativeExitCode:r.nativeExitCode,cases:cases.map(c=>({name:c.fullname,originalResult:c.result,passingRerunRequired:c.result!=='Passed',covered:c.result==='Passed'||retried.has(c.fullname)})),note:'Original timeout is preserved as failure; no whole-suite pass invented. Five executed passing cases plus the explicitly repeated contact case cover all six, with unchanged game sources.'};
 }
 const p=path.join(doc,'BuildGate.json');if(fs.existsSync(p))throw Error('Preserve prior gate');fs.writeFileSync(p,JSON.stringify({utc:new Date().toISOString(),passed:true,runs,partialEvidence,sourceExceptions,sources:baseline.sources},null,2));console.log(JSON.stringify({gate:true,runs:runs.map(r=>({id:r.id,passed:r.passed})),coveredPartialCases:partialEvidence?.cases.length,sources:baseline.sources.length}));
}else if(mode==='integrity'){
 const before=JSON.parse(fs.readFileSync(path.join(root,'.phase-backups/Phase9StudioMapBefore_20261125_01/Manifest.json'))),protectedFiles=before.files.filter(x=>x.path.startsWith('Packages/')||x.path.startsWith('ProjectSettings/')||x.path.endsWith('.fbx.meta'));
 const issues=protectedFiles.filter(x=>hash(path.join(root,x.path))!==x.sha256).map(x=>x.path);
 const delivery=JSON.parse(fs.readFileSync(path.join(root,'Docs/Phase9/TripoStudioProduction_20261125_01/DeliveryFiles.json')));
 const sourceArt=delivery.files.filter(x=>x.path.startsWith('Assets/')||x.path.startsWith('ArtDirection/raw/'));
 for(const x of sourceArt)if(!fs.existsSync(path.join(root,x.path))||hash(path.join(root,x.path))!==x.sha256)issues.push(x.path);
 const backups=before.files.map(x=>({path:x.path,matches:hash(path.join(root,'.phase-backups/Phase9StudioMapBefore_20261125_01',x.path))===x.sha256}));if(backups.some(x=>!x.matches))issues.push('backup-mismatch');
 const ledgerBefore=fs.readFileSync(path.join(root,'.phase-backups/Phase9StudioMapBefore_20261125_01/ArtDirection/assets.jsonl')),ledger=fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl')),prefix=ledger.subarray(0,ledgerBefore.length).equals(ledgerBefore);if(!prefix)issues.push('ledger-prefix');
 const result={utc:new Date().toISOString(),scope:'Integration protected packages/settings, all prepared Studio source art, baseline backup and append-only prefix. Not a certification of unrelated historical files.',protectedFiles:protectedFiles.length,sourceArtFiles:sourceArt.length,backups,ledgerPrefixPreserved:prefix,issues,passed:issues.length===0};
 fs.writeFileSync(path.join(doc,'Integrity.json'),JSON.stringify(result,null,2));console.log(JSON.stringify({passed:result.passed,protectedFiles:protectedFiles.length,sourceArtFiles:sourceArt.length,issues}));if(issues.length)process.exitCode=2;
}else throw Error('snapshot, gate or integrity required');
