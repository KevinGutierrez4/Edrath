// Native Unity execution with fresh evidence and exact incidental-settings restoration.
const fs=require('node:fs');
const path=require('node:path');
const crypto=require('node:crypto');
const {spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..');
const doc=path.join(root,'Docs/Phase9/TripoMapIntegration_20261125_01');
const [action,id]=process.argv.slice(2);
if(!['inspect','capture-before','apply','scale-apply','scale-porch','scale-keepers','scale-build','polish-inspect','polish-apply','polish-details','polish-accents','polish-town-mask','polish-build','npc-neck-inspect','npc-neck-apply','npc-neck-build','verify','capture-after','edit-tests','play-tests','build'].includes(action)||!id||!/^[A-Za-z0-9_-]+$/.test(id))throw Error('Explicit allowed action and fresh id required');
const folder=path.join(doc,'Processes',id);if(fs.existsSync(folder))throw Error('Preserve previous execution');fs.mkdirSync(folder,{recursive:true});
const settings=['ProjectSettings/TimeManager.asset','ProjectSettings/ProjectSettings.asset','ProjectSettings/UnityConnectSettings.asset'];
const originals=settings.map(p=>({path:p,bytes:fs.readFileSync(path.join(root,p))}));
for(const x of originals){const p=path.join(folder,'Before',x.path);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,x.bytes);}
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const scene=path.join(root,'Assets/Scenes/VeldrathReference.unity');const beforeScene=hash(scene);
const executable='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe';
const isTest=action.endsWith('-tests');
const visibleTest=isTest&&process.env.EDRATH_TEST_WINDOWED==='1';
const args=[...(visibleTest?[]:['-batchmode']),'-projectPath',root,'-force-d3d11','-logFile',path.join(folder,'Editor.log')];
if(isTest){
 args.push('-runTests','-testPlatform',action==='edit-tests'?'EditMode':'PlayMode','-testResults',path.join(folder,'results.xml'));
 const filter=process.argv[4];if(!filter)throw Error('Explicit test filter required');args.push('-testFilter',filter);
}else args.push('-executeMethod','Edrath.StudioMap.Editor.StudioMapIntegrationAuthor.RunBatch','-studio-map-action',action,'-studio-map-id',id);
const startedUtc=new Date().toISOString();const child=spawn(executable,args,{cwd:root,windowsHide:!visibleTest,stdio:'ignore'});
fs.writeFileSync(path.join(folder,'launch.json'),JSON.stringify({id,action,startedUtc,pid:child.pid,args},null,2));
console.log(JSON.stringify({id,action,pid:child.pid,evidence:path.relative(root,folder)}));
const timeout=setTimeout(()=>{fs.writeFileSync(path.join(folder,'timeout.json'),JSON.stringify({utc:new Date().toISOString(),limitSeconds:900}));child.kill();},900000);
child.on('error',e=>{fs.writeFileSync(path.join(folder,'spawn-error.json'),JSON.stringify({name:e.name,message:e.message}));process.exitCode=3;});
child.on('exit',(code,signal)=>{
 clearTimeout(timeout);
 const restore=originals.map(x=>{const p=path.join(root,x.path);const current=fs.readFileSync(p);const changed=!current.equals(x.bytes);if(changed){const q=path.join(folder,'IncidentalAfter',x.path);fs.mkdirSync(path.dirname(q),{recursive:true});fs.writeFileSync(q,current);fs.writeFileSync(p,x.bytes);}return {path:x.path,changed,restoredExact:fs.readFileSync(p).equals(x.bytes)};});
 let fresh=false,success=false,receipt=null,tests=null;
 if(isTest){const p=path.join(folder,'results.xml');if(fs.existsSync(p)){const xml=fs.readFileSync(p,'utf8');const header=xml.match(/<test-run\s+([^>]+)>/);if(header){tests=Object.fromEntries([...header[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(m=>[m[1],m[2]]));fresh=fs.statSync(p).mtimeMs>=Date.parse(startedUtc);success=tests.result==='Passed'&&+tests.total>0&&['failed','skipped','inconclusive'].every(k=>+(tests[k]||0)===0);}}}
 else{const p=path.join(doc,'Runs',id+'.json');if(fs.existsSync(p)){receipt=JSON.parse(fs.readFileSync(p,'utf8'));fresh=receipt.id===id&&fs.statSync(p).mtimeMs>=Date.parse(startedUtc);success=receipt.success;}}
 const unchanged=beforeScene===hash(scene);const result={id,action,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,freshResult:fresh,success:code===0&&fresh&&success&&restore.every(r=>r.restoredExact)&&(['apply','scale-apply','scale-porch','polish-apply','polish-details','polish-accents','polish-town-mask'].includes(action)||unchanged),sceneUnchanged:unchanged,settingsRestoration:restore,tests,receipt};
 fs.writeFileSync(path.join(folder,'native-result.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));process.exitCode=result.success?0:2;
});
