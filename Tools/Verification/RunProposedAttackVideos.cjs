const fs=require('fs'),path=require('path'),crypto=require('crypto'),{spawn}=require('child_process');
const root=path.resolve(__dirname,'../..'),id=process.argv[2];if(!/^proposal-video-\d+$/.test(id||''))throw Error('Fresh run ID required');
const base=path.join(root,'Docs/CombatAttackVideoGallery_20261206'),folder=path.join(base,'Runs',id),output=path.join(base,'Clips',id);
if(fs.existsSync(folder)||fs.existsSync(output))throw Error('Preserve previous evidence');fs.mkdirSync(folder,{recursive:true});fs.mkdirSync(path.dirname(output),{recursive:true});
const sources=[];function collect(dir){for(const e of fs.readdirSync(path.join(root,dir),{withFileTypes:true})){const p=dir+'/'+e.name;if(e.isDirectory())collect(p);else if(/\.(cs|asmdef|asmref|shader|asset|png)(\.meta)?$/.test(p))sources.push({path:p,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex')});}}
for(const dir of ['Assets/Game/Scripts','Assets/Game/Resources/Nivoria','Assets/Game/Resources/EnemyAbilities','Assets/Game/Resources/AttackIdentity_v001','Assets/Game/Art/AttackIdentity3D_v001','Assets/Game/Data/Phase9Veldrath','Assets/Game/Data/Phase7Canonical'])collect(dir);
fs.writeFileSync(path.join(folder,'SourcesBefore.json'),JSON.stringify(sources,null,2));
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(n=>fs.statSync(path.join(root,'ProjectSettings',n)).isFile()).map(n=>({name:n,bytes:fs.readFileSync(path.join(root,'ProjectSettings',n))}));
for(const s of settings){fs.mkdirSync(path.join(folder,'SettingsBefore'),{recursive:true});fs.writeFileSync(path.join(folder,'SettingsBefore',s.name),s.bytes);}
const args=['-batchmode','--edrath-quiet','-force-d3d11','-projectPath',root,'-logFile',path.join(folder,'Editor.log'),'-runTests','-testPlatform','PlayMode','-testFilter','Edrath.Veldrath.Tests.ProposedAttackVideoGallery','-testResults',path.join(folder,'Results.xml')];
const startedUtc=new Date().toISOString(),child=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore',env:{...process.env,EDRATH_VIDEO_FFMPEG:'C:/Users/Kevin/AppData/Local/Microsoft/WinGet/Links/ffmpeg.exe',EDRATH_PROPOSED_VIDEO_OUTPUT:path.relative(root,output)}});
fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({startedUtc,pid:child.pid,args,output,background:true},null,2));console.log(JSON.stringify({id,pid:child.pid,folder}));
const timeout=setTimeout(()=>child.kill(),1500000);
child.on('exit',(code,signal)=>{
 clearTimeout(timeout);const restored=[];for(const s of settings){const p=path.join(root,'ProjectSettings',s.name);if(!fs.readFileSync(p).equals(s.bytes)){fs.mkdirSync(path.join(folder,'IncidentalAfter'),{recursive:true});fs.copyFileSync(p,path.join(folder,'IncidentalAfter',s.name));fs.writeFileSync(p,s.bytes);restored.push(s.name);}}
 const xml=path.join(folder,'Results.xml'),fresh=fs.existsSync(xml)&&fs.statSync(xml).mtimeMs>=Date.parse(startedUtc);let counts=null;
 if(fresh){const m=fs.readFileSync(xml,'utf8').match(/<test-run\s+([^>]+)>/);if(m)counts=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]]));}
 const changed=sources.filter(s=>!fs.existsSync(path.join(root,s.path))||crypto.createHash('sha256').update(fs.readFileSync(path.join(root,s.path))).digest('hex')!==s.sha256).map(s=>s.path);
 const result={id,startedUtc,finishedUtc:new Date().toISOString(),code,signal,fresh,counts,restored,changedSources:changed,success:code===0&&fresh&&counts?.result==='Passed'&&+counts.passed===1&&+counts.failed===0&&!changed.length&&fs.existsSync(path.join(output,'Completed.json'))};
 fs.writeFileSync(path.join(folder,'Result.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));process.exitCode=result.success?0:2;
});
