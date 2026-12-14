// Local, Docs-only content consolidation. Never writes Assets/builds/backups/ledger.
// Historical paths remain usable through NTFS hard links; mutable/recent files excluded.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),zlib=require('node:zlib');
const root=path.resolve(__dirname,'../..'),docs=path.join(root,'Docs');
const [action,id]=process.argv.slice(2);
if(!['plan','apply','verify'].includes(action)||!/^EvidenceDedup_\d{8}_\d{2}$/.test(id||''))throw Error('Explicit action and audit id required');
const audit=path.join(docs,'DevelopmentRoadmap',id),rel=p=>path.relative(root,p).replaceAll('\\','/');
const load=p=>JSON.parse((p.endsWith('.gz')?zlib.gunzipSync(fs.readFileSync(p)).toString('utf8'):fs.readFileSync(p,'utf8')).replace(/^\uFEFF/,''));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const write=(name,v)=>{const body=JSON.stringify(v,null,2)+'\n';fs.writeFileSync(path.join(audit,name),name.endsWith('.gz')?zlib.gzipSync(body):body,{flag:'wx'});};
const inside=(p,base)=>p.toLowerCase().startsWith((base+path.sep).toLowerCase());
if(path.resolve(root).toLowerCase()!=='c:\\users\\kevin\\edrarh')throw Error('Unexpected workspace');
if(fs.realpathSync(docs).toLowerCase()!==docs.toLowerCase())throw Error('Docs is a reparse target');
function safe(p){p=path.resolve(p);if(!inside(p,docs)||inside(p,audit))throw Error('Only original Docs evidence paths allowed: '+p);if(fs.realpathSync(path.dirname(p)).toLowerCase()!==path.dirname(p).toLowerCase()||fs.lstatSync(p).isSymbolicLink())throw Error('Reparse path refused: '+p);return p;}
function info(p){const s=fs.statSync(p,{bigint:true});return{size:Number(s.size),mtime:String(s.mtimeNs),ino:String(s.ino),dev:String(s.dev),nlink:Number(s.nlink)};}
function matches(p,r){const s=info(p);return s.size===r.size&&s.mtime===r.mtime&&s.ino===r.ino&&s.dev===r.dev;}
const imageExt=new Set(['.png','.jpg','.jpeg','.webp','.gif','.bmp','.tga','.tif','.tiff']);
const dataExt=new Set(['.json','.xml','.txt']);
const protectedNames=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl'];
function protectedHashes(){return protectedNames.map(p=>({path:p,sha256:hash(path.join(root,p))}));}
if(action==='plan'){
 if(fs.existsSync(audit))throw Error('Preserve previous audit');fs.mkdirSync(audit);
 write('Authorization.json',{utc:new Date().toISOString(),authority:'User: eliminalo, following exact duplicate Docs audit of images/documents',scope:'Historical duplicate image/data bodies in Docs only; paths/content preserved by hardlinks',noGameChanges:true,noBuildCleanup:true,noBackupCleanup:true});
 const fixture=path.join(audit,'LinkPreflight');fs.mkdirSync(fixture);const a=path.join(fixture,'canonical.txt'),b=path.join(fixture,'duplicate.txt'),tmp=path.join(fixture,'temporary.txt');fs.writeFileSync(a,'hardlink-preflight\n');fs.writeFileSync(b,'hardlink-preflight\n');fs.linkSync(a,tmp);fs.renameSync(tmp,b);const ia=info(a),ib=info(b);if(ia.ino!==ib.ino||ia.nlink!==2||hash(a)!==hash(b))throw Error('Atomic hardlink replacement unavailable');write('LinkPreflight.json',{passed:true,canonical:ia,duplicate:ib,atomicReplacement:true});
 const cutoff=Date.now()-24*60*60*1000,rows=[],excluded={},errors=[];
 function scan(dir){for(const e of fs.readdirSync(dir,{withFileTypes:true})){const p=path.join(dir,e.name);if(inside(p,audit)||p===audit)continue;if(e.isSymbolicLink()){errors.push({path:rel(p),error:'reparse skipped'});continue;}if(e.isDirectory())scan(p);else if(e.isFile()){const s=fs.statSync(p);const r={path:rel(p),...info(p),ext:path.extname(p).toLowerCase()};let reason='';if(s.mtimeMs>=cutoff)reason='Recent: younger than24h';else if(r.nlink!==1)reason='Already linked: leave independent existing topology';else if(/\/(References|Checklists|Planning|ToolsLibrary|Sources)\//i.test(r.path))reason='Protected source/reference';else if(/^Docs\/Phase9\/FirstLamentFinish_/i.test(r.path))reason='Current task';else if(imageExt.has(r.ext))r.kind='image';else if(dataExt.has(r.ext)&&/\/(Verification|Evidence|Processes|Players|Captures|runs)\//i.test(r.path))r.kind='archived-data';else reason='Editable document or non-evidence';if(reason)excluded[reason]=(excluded[reason]||0)+1;else rows.push(r);}}}scan(docs);
 const buckets=new Map();for(const r of rows){const key=r.size;if(key===0)continue;let a=buckets.get(key);if(!a)buckets.set(key,a=[]);a.push(r);}
 const operations=[],groups=[];let checked=0;for(const list of buckets.values()){if(list.length<2)continue;const hashes=new Map();for(const r of list){const p=path.join(root,r.path);if(!matches(p,r))throw Error('Evidence changed during scan: '+r.path);r.sha256=hash(p);let a=hashes.get(r.sha256);if(!a)hashes.set(r.sha256,a=[]);a.push(r);checked++;if(checked%10000===0)console.log(JSON.stringify({phase:'hash',checked}));}for(const g of hashes.values()){if(g.length<2)continue;g.sort((a,b)=>a.path.localeCompare(b.path));for(let start=0;start<g.length;start+=900){const set=g.slice(start,start+900);if(set.length<2)continue;const canonical=set[0];groups.push({canonical,paths:set});for(const candidate of set.slice(1))operations.push({canonical:canonical.path,candidate:candidate.path,sha256:candidate.sha256,bytes:candidate.size,kind:candidate.kind,expected:candidate,canonicalExpected:canonical});}}}
 const inventory=rows.map(r=>({path:r.path,size:r.size,mtime:r.mtime,ino:r.ino,dev:r.dev,nlink:r.nlink}));
 write('Plan.json.gz',{utc:new Date().toISOString(),cutoffUtc:new Date(cutoff).toISOString(),policy:'Historical images and archived JSON/XML/TXT only; editable/recent/current/source files excluded. At most900 paths per group. Content and paths retained.',operations,groups,excluded,errors,protected:protectedHashes(),inventory,expectedCopies:operations.length,expectedLogicalBodiesBytes:operations.reduce((n,r)=>n+r.bytes,0)});
 console.log(JSON.stringify({phase:'planned',copies:operations.length,GB:operations.reduce((n,r)=>n+r.bytes,0)/1e9,groups:groups.length,excluded,errors:errors.length}));
}else if(action==='apply'){
 const plan=load(path.join(audit,'Plan.json.gz')),journal=path.join(audit,'Journal.jsonl');if(fs.existsSync(journal))throw Error('Preserve previous execution; inspect journal before resuming');
 const fd=fs.openSync(journal,'wx');const trusted=new Map(),success=[],skipped=[];let count=0;
 try{for(const op of plan.operations){const a=safe(path.join(root,op.canonical)),b=safe(path.join(root,op.candidate));let temp='';try{
   if(!trusted.has(a)){if(!matches(a,op.canonicalExpected)||hash(a)!==op.sha256)throw Error('Canonical changed');trusted.set(a,info(a));}
   const ca=info(a),known=trusted.get(a);if(ca.ino!==known.ino||ca.size!==known.size||ca.mtime!==known.mtime)throw Error('Canonical changed in execution');
   if(!matches(b,op.expected)||info(b).nlink!==1||hash(b)!==op.sha256)throw Error('Candidate changed');
   temp=b+'.dedup-'+process.pid+'.tmp';if(fs.existsSync(temp))throw Error('Temp collision');fs.linkSync(a,temp);
   const link=info(temp);if(link.ino!==ca.ino||link.dev!==ca.dev)throw Error('Hardlink identity failed');
   if(!matches(b,op.expected))throw Error('Candidate modified while linking');
   fs.renameSync(temp,b);temp='';const after=info(b);if(after.ino!==ca.ino||after.dev!==ca.dev)throw Error('Final link identity mismatch');
   const r={candidate:op.candidate,canonical:op.canonical,sha256:op.sha256,bytes:op.bytes,kind:op.kind,original:op.expected,after,utc:new Date().toISOString()};fs.writeSync(fd,JSON.stringify({type:'consolidated',...r})+'\n');success.push(r);
 }catch(e){if(temp&&fs.existsSync(temp))fs.unlinkSync(temp);const r={candidate:op.candidate,error:e.message};skipped.push(r);fs.writeSync(fd,JSON.stringify({type:'skipped',...r})+'\n');}
 count++;if(count%5000===0){fs.fsyncSync(fd);console.log(JSON.stringify({phase:'applying',processed:count,total:plan.operations.length,linked:success.length,skipped:skipped.length}));}}
 }finally{fs.fsyncSync(fd);fs.closeSync(fd);}
 write('Execution.json',{utc:new Date().toISOString(),consolidated:success.length,skipped,logicalRedundantBodiesBytes:success.reduce((n,r)=>n+r.bytes,0),note:'Paths and logical summed file lengths remain; redundant independent file bodies replaced by hardlinks. Not a physical free-space measurement.'});console.log(JSON.stringify({phase:'applied',consolidated:success.length,skipped:skipped.length,GB:success.reduce((n,r)=>n+r.bytes,0)/1e9}));
}else{
 const plan=load(path.join(audit,'Plan.json.gz')),execution=load(path.join(audit,'Execution.json')),lines=fs.readFileSync(path.join(audit,'Journal.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse).filter(r=>r.type==='consolidated');
 const failures=[],canon=new Map();let bytes=0;for(const r of lines){try{const a=safe(path.join(root,r.canonical)),b=safe(path.join(root,r.candidate));const x=info(a),y=info(b);if(x.ino!==y.ino||x.dev!==y.dev||y.size!==r.bytes||y.nlink<2)throw Error('Linked content/path identity failed');if(!canon.has(a)){if(hash(a)!==r.sha256)throw Error('Canonical content hash changed');canon.set(a,r.sha256);}bytes+=r.bytes;}catch(e){failures.push({path:r.candidate,error:e.message});}}
 const missing=plan.inventory.filter(r=>!fs.existsSync(path.join(root,r.path))).map(r=>r.path);const changedProtected=plan.protected.filter(r=>hash(path.join(root,r.path))!==r.sha256).map(r=>r.path);
 const result={utc:new Date().toISOString(),passed:failures.length===0&&missing.length===0&&changedProtected.length===0&&lines.length===execution.consolidated,consolidated:lines.length,images:lines.filter(r=>r.kind==='image').length,archivedData:lines.filter(r=>r.kind==='archived-data').length,redundantBodiesBytes:bytes,redundantBodiesGB:bytes/1e9,canonicalGroupsChecked:canon.size,failures,missing,changedProtected,skipped:execution.skipped.length,allOriginalPathsRetained:missing.length===0,scope:'Only historical Docs file bodies; no source asset/build/backup/ledger changes. No game tests required for unchanged contents.'};write('Verification.json',result);console.log(JSON.stringify(result));if(!result.passed)process.exitCode=2;
}
