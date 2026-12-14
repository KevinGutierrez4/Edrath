// Fresh candidate-only audit using the project's existing importer. No campaign writes.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/FirstLamentCollection_20261127_01'),raw=path.join(root,'ArtDirection/raw/3d/FirstLamentCollection_20261127_01');
const revision=process.argv[2]||'01';if(!['01','02'].includes(revision))throw Error('Explicit known review revision required');
const runId='first-lament-collection-native-20261127-'+revision,folder=path.join(doc,revision==='01'?'UnityImport':'UnityImport_'+revision),resultDir=path.join(folder,'Result');
if(fs.existsSync(folder)||fs.existsSync(path.join(root,'Assets/Game/Art/Phase9TripoStudioCandidates_v001/FirstLamentCollection_v001')))throw Error('Preserve existing import; inspect rather than rerun');
fs.mkdirSync(folder,{recursive:true});
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
function list(relative){let out=[],stack=[relative];while(stack.length){const r=stack.pop();for(const name of fs.readdirSync(path.join(root,r))){const p=r+'/'+name,s=fs.lstatSync(path.join(root,p));if(s.isSymbolicLink())throw Error('Link forbidden in integrity scope');if(s.isDirectory())stack.push(p);else out.push(p);}}return out;}
const files=['Assets','Packages','ProjectSettings'].flatMap(list),before=files.map(p=>({path:p,sha256:hash(fs.readFileSync(path.join(root,p)))}));
fs.writeFileSync(path.join(folder,'SourceIntegrityBefore.json'),JSON.stringify(before,null,2));
const settings=list('ProjectSettings').map(p=>({path:p,bytes:fs.readFileSync(path.join(root,p))}));
for(const r of settings){const p=path.join(folder,'Before',r.path);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,r.bytes);}
const entries=[{id:'FirstLamentCollection_v001',group:'collection',fbxSource:path.join(raw,'FirstLamentCollection.fbx'),baseColorSource:path.join(raw,'texture-0.jpeg'),normalSource:path.join(raw,'texture-2.png'),ormSource:path.join(raw,'texture-1.jpeg'),targetSize:{x:1,y:1,z:1},textureSize:2048,triangleTarget:1000000}];
const job={runId,outputDirectory:resultDir,entries};fs.writeFileSync(path.join(folder,'job.json'),JSON.stringify(job,null,2));
const unity='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe';
const args=['-batchmode','-projectPath',root,'-executeMethod','Edrath.TripoStudio.Editor.StudioCandidateAudit.RunBatch','-tripoStudioAuditJob',path.join(folder,'job.json'),'-force-d3d11','-logFile',path.join(folder,'Editor.log')];
const startedUtc=new Date().toISOString(),child=spawn(unity,args,{cwd:root,windowsHide:true,stdio:'ignore'});
fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({runId,startedUtc,pid:child.pid,args,reviewNormalization:'Whole collection longest dimension normalized to 1 review unit; not real-world scale or campaign placement'},null,2));console.log(JSON.stringify({runId,pid:child.pid,status:'started'}));
const timer=setTimeout(()=>{fs.writeFileSync(path.join(folder,'Timeout.json'),JSON.stringify({utc:new Date().toISOString(),limitSeconds:600}));child.kill();},600000);
child.on('error',e=>{fs.writeFileSync(path.join(folder,'SpawnError.json'),JSON.stringify({name:e.name,message:e.message}));});
child.on('exit',(exitCode,signal)=>{
clearTimeout(timer);const restored=[];
for(const r of settings){const p=path.join(root,r.path),now=fs.readFileSync(p),changed=!now.equals(r.bytes);if(changed){const q=path.join(folder,'IncidentalAfter',r.path);fs.mkdirSync(path.dirname(q),{recursive:true});fs.writeFileSync(q,now);fs.writeFileSync(p,r.bytes);}restored.push({path:r.path,changed,restoredExact:fs.readFileSync(p).equals(r.bytes)});}
const changed=before.filter(r=>!fs.existsSync(path.join(root,r.path))||hash(fs.readFileSync(path.join(root,r.path)))!==r.sha256);
const newFiles=['Assets','Packages','ProjectSettings'].flatMap(list).filter(p=>!files.includes(p));
const permittedPrefix='Assets/Game/Art/Phase9TripoStudioCandidates_v001/FirstLamentCollection_v001';
const unexpectedNew=newFiles.filter(p=>p!==permittedPrefix+'.meta'&&!p.startsWith(permittedPrefix+'/'));
const receiptPath=path.join(resultDir,'receipt.json'),receipt=fs.existsSync(receiptPath)?JSON.parse(fs.readFileSync(receiptPath,'utf8')):null;
const fresh=!!receipt&&receipt.runId===runId&&fs.statSync(receiptPath).mtimeMs>=Date.parse(startedUtc);
const result={runId,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:exitCode,signal,freshReceipt:fresh,receipt,protectedOriginalFiles:before.length,changedOriginals:changed,newFiles,unexpectedNew,settingsRestoration:restored,success:exitCode===0&&fresh&&receipt.success&&changed.length===0&&unexpectedNew.length===0,scope:'Isolated import and PreviewRenderUtility renders; not gameplay performance or human artistic approval'};
fs.writeFileSync(path.join(folder,'NativeResult.json'),JSON.stringify(result,null,2));
console.log(JSON.stringify({success:result.success,nativeExitCode:exitCode,freshReceipt:fresh,originalsChanged:changed.length,unexpectedNew:unexpectedNew.length,items:receipt?.items,error:receipt?.error}));process.exitCode=result.success?0:2;
});
