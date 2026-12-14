const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/DungeonExteriorSectors_20261129_01');
const[action,id,kit]=process.argv.slice(2);if(!['import','assemble','join','ground','edit','play','build'].includes(action)||!/^[a-zA-Z0-9_-]+$/.test(id||''))throw Error('Scoped action and fresh id required');
const folder=path.join(doc,'Processes',id);if(fs.existsSync(folder))throw Error('Keep prior evidence');fs.mkdirSync(folder,{recursive:true});
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(n=>fs.statSync(path.join(root,'ProjectSettings',n)).isFile()).map(n=>({file:n,bytes:fs.readFileSync(path.join(root,'ProjectSettings',n))}));
for(const s of settings){fs.mkdirSync(path.join(folder,'Before'),{recursive:true});fs.writeFileSync(path.join(folder,'Before',s.file),s.bytes);}
const args=['-batchmode','-projectPath',root,'-force-d3d11','-logFile',path.join(folder,'Editor.log')];
if(action==='edit'||action==='play'){if(!kit)throw Error('Explicit test filter required');args.push('-runTests','-testPlatform',action==='edit'?'EditMode':'PlayMode','-testFilter',kit,'-testResults',path.join(folder,'results.xml'));}
else args.push('-executeMethod','Edrath.StudioMap.Editor.DungeonExteriorSectorAuthor.Batch','-sector-action',action,'-sector-id',id,...(kit?['-sector-kit',kit]:[]));
const startedUtc=new Date().toISOString(),child=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore'});
fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({action,id,args,startedUtc,pid:child.pid,background:true},null,2));console.log(JSON.stringify({id,pid:child.pid}));
const timer=setTimeout(()=>{fs.writeFileSync(path.join(folder,'Timeout.json'),JSON.stringify({utc:new Date().toISOString()}));child.kill();},900000);
child.on('exit',(code,signal)=>{clearTimeout(timer);const restored=[];for(const s of settings){const p=path.join(root,'ProjectSettings',s.file);if(!fs.readFileSync(p).equals(s.bytes)){fs.mkdirSync(path.join(folder,'IncidentalAfter'),{recursive:true});fs.copyFileSync(p,path.join(folder,'IncidentalAfter',s.file));fs.writeFileSync(p,s.bytes);restored.push(s.file);}}
const receipt=action==='build'?path.join(root,'Docs/Phase9/TripoMapIntegration_20261125_01/Runs',id+'-build.json'):path.join(doc,'Runs',id+'.json'),test=path.join(folder,'results.xml'),file=action==='edit'||action==='play'?test:receipt;let result=null,success=false;
const fresh=fs.existsSync(file)&&fs.statSync(file).mtimeMs>=Date.parse(startedUtc);
if(fresh){if(file===test){const x=fs.readFileSync(file,'utf8').match(/<test-run\s+([^>]+)>/);result=x?Object.fromEntries([...x[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(m=>[m[1],m[2]])):null;success=result?.result==='Passed'&&+result.passed>0&&+result.failed===0;}else{result=JSON.parse(fs.readFileSync(file));success=action==='build'?result.result==='Succeeded'&&result.errors===0:result.success===true;}}
const output={id,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,fresh,success:code===0&&fresh&&success,restored,result};fs.writeFileSync(path.join(folder,'NativeResult.json'),JSON.stringify(output,null,2));console.log(JSON.stringify(output));process.exitCode=output.success?0:2;});
