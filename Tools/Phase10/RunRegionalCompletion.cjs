const fs=require('fs'),path=require('path'),{spawn}=require('child_process');
const root=path.resolve(__dirname,'../..'),[action,id,filter]=process.argv.slice(2);
if(!['edit','play'].includes(action)||!/^\w[\w-]*$/.test(id||''))throw Error('Explicit action and fresh ID required');
const folder=path.join(root,'ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence',id);if(fs.existsSync(folder))throw Error('Preserve evidence');fs.mkdirSync(folder,{recursive:true});
const args=['-batchmode','-force-d3d11','-projectPath',root,'-logFile',path.join(folder,'Editor.log')];
if(action==='bake')args.push('-executeMethod','Edrath.Editor.HybridWardrobeTasks.Bake');else args.push('-runTests','-testPlatform',action==='edit'?'EditMode':'PlayMode','-testFilter',filter,'-testResults',path.join(folder,'results.xml'));
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(p=>fs.statSync(path.join(root,'ProjectSettings',p)).isFile()).map(p=>({path:p,bytes:fs.readFileSync(path.join(root,'ProjectSettings',p))}));
for(const s of settings){fs.mkdirSync(path.join(folder,'SettingsBefore'),{recursive:true});fs.writeFileSync(path.join(folder,'SettingsBefore',s.path),s.bytes);}
const startedUtc=new Date().toISOString(),child=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore'});
fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({startedUtc,pid:child.pid,args,background:true},null,2));console.log(JSON.stringify({folder,pid:child.pid}));
const timer=setTimeout(()=>{fs.writeFileSync(path.join(folder,'Timeout.json'),JSON.stringify({utc:new Date().toISOString()}));child.kill();},1800000);
child.on('exit',(code,signal)=>{clearTimeout(timer);const restored=[];for(const s of settings){const p=path.join(root,'ProjectSettings',s.path);if(!fs.readFileSync(p).equals(s.bytes)){fs.mkdirSync(path.join(folder,'IncidentalSettings'),{recursive:true});fs.copyFileSync(p,path.join(folder,'IncidentalSettings',s.path));fs.writeFileSync(p,s.bytes);restored.push(s.path);}}
 const file=action==='bake'?path.join(root,'ArtDirection/candidates/NivoriaRegionalCompletion_v001/BakeResult.json'):path.join(folder,'results.xml');const fresh=fs.existsSync(file)&&fs.statSync(file).mtimeMs>=Date.parse(startedUtc);let result=null,passed=false;
 if(fresh){if(action==='bake'){result=JSON.parse(fs.readFileSync(file));passed=result.success;}else{const m=fs.readFileSync(file,'utf8').match(/<test-run\s+([^>]+)>/);result=m?Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(m=>[m[1],m[2]])):null;passed=result?.result==='Passed'&&+result.passed>0&&+result.failed===0;}}
 const receipt={action,id,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,fresh,success:code===0&&fresh&&passed,restored,result};fs.writeFileSync(path.join(folder,'NativeResult.json'),JSON.stringify(receipt,null,2));console.log(JSON.stringify(receipt));process.exitCode=receipt.success?0:2;});
