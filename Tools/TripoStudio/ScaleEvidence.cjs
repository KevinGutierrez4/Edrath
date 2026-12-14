// Focused evidence gate for the user-requested scale correction. Local files only.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/ScaleReview_20261126_01',prior='Docs/Phase9/TripoMapIntegration_20261125_01';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(p,e.name)):[path.join(p,e.name)]);
const rel=p=>path.relative(root,p).replaceAll('\\','/');const sources=()=>['Assets','Packages','ProjectSettings'].flatMap(d=>walk(path.join(root,d))).sort().map(p=>({path:rel(p),sha256:hash(rel(p)),bytes:fs.statSync(p).size}));
const mode=process.argv[2];
function write(name,r){const p=path.join(root,doc,name);if(fs.existsSync(p))throw Error('Preserve evidence '+p);fs.writeFileSync(p,JSON.stringify(r,null,2));}
if(['snapshot','snapshot-final','snapshot-smith'].includes(mode)){const rows=sources();write(mode==='snapshot'?'TestedSourceSnapshot.json':mode==='snapshot-smith'?'TestedSourceSnapshotSmith.json':'TestedSourceSnapshotFinal.json',{utc:new Date().toISOString(),sources:rows});console.log(JSON.stringify({sources:rows.length}));}
else if(mode==='gate'||mode==='gate-final'){
 const baseline=read(doc+(mode==='gate-final'?'/TestedSourceSnapshotSmith.json':'/TestedSourceSnapshotFinal.json'));for(const f of baseline.sources)if(hash(f.path)!==f.sha256)throw Error('Source changed: '+f.path);
 const runs=process.argv.slice(3).map(id=>{const p=prior+'/Processes/'+id+'/native-result.json',r=read(p);if(!r.success||!r.freshResult||r.nativeExitCode!==0||!r.tests||+r.tests.failed!==0||+r.tests.skipped!==0)throw Error('Executed passing tests required: '+id);return {id,path:p,sha256:hash(p),action:r.action,passed:+r.tests.passed};});
 if(!runs.some(r=>r.action==='edit-tests')||!runs.some(r=>r.action==='play-tests'))throw Error('Edit and Play required');write(mode==='gate-final'?'BuildGateFinal.json':'BuildGate.json',{utc:new Date().toISOString(),passed:true,runs,sources:baseline.sources});console.log(JSON.stringify({passed:true,runs}));
}else if(mode==='integrity'||mode==='integrity-final'){
 const integrated=read('.phase-backups/Phase9StudioMapIntegrated_20261126_01/Manifest.json');
 const protectedRows=read('Docs/Phase9/TripoStudioProduction_20261125_01/DeliveryFiles.json').files.filter(x=>x.path.startsWith('Assets/')||x.path.startsWith('ArtDirection/raw/'));
 const issues=protectedRows.filter(f=>hash(f.path)!==f.sha256).map(f=>f.path);
 const allBackups=['Phase9ScaleBefore_20261126_01','Phase9ScaleNpcBefore_20261126_01','Phase9ScaleVerificationBefore_20261126_01','Phase9ScalePorchBefore_20261126_01','Phase9ScaleSmithBefore_20261127_01'];let backupFiles=0;const allowed=new Set();
 for(const b of allBackups){const m=read('.phase-backups/'+b+'/Manifest.json');for(const f of m.files){backupFiles++;allowed.add(f.path);if(hash('.phase-backups/'+b+'/'+f.path)!==f.sha256)issues.push('backup:'+f.path);}}
 const previous=read(prior+'/BuildGate.json').sources;const sourceChanges=[];let previousSourceUnchanged=0;
 for(const f of previous){if(/^Assets\/InitTestScene/.test(f.path))continue;if(fs.existsSync(path.join(root,f.path))&&hash(f.path)===f.sha256){previousSourceUnchanged++;continue;}sourceChanges.push(f.path);if(!allowed.has(f.path))issues.push('unplanned-source:'+f.path);}
 const baseline=read('.phase-backups/Phase9ScaleBefore_20261126_01/Manifest.json');const settings=baseline.files.filter(f=>f.path.startsWith('Packages/')||f.path.startsWith('ProjectSettings/'));for(const f of settings)if(hash(f.path)!==f.sha256)issues.push(f.path);
 const prefix=fs.readFileSync(path.join(root,'.phase-backups/Phase9ScaleBefore_20261126_01/ArtDirection/assets.jsonl'));if(!fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl')).subarray(0,prefix.length).equals(prefix))issues.push('ledger-prefix');
 const result={utc:new Date().toISOString(),passed:issues.length===0,sourceArtFiles:protectedRows.length,settings:settings.length,backupFiles,previousSourceUnchanged,sourceChanges,issues};write(mode==='integrity-final'?'IntegrityFinal.json':'Integrity.json',result);console.log(JSON.stringify(result));if(issues.length)process.exitCode=2;
}else throw Error('snapshot, gate or integrity required');
