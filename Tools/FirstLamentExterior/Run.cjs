const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/FirstLamentExterior_20261129_01');
const[action,id,filter]=process.argv.slice(2);if(!['edit','play','build','finish'].includes(action)||!/^[A-Za-z0-9_-]+$/.test(id||''))throw Error('Scoped action and fresh id required');
const folder=path.join(doc,'Processes',id);if(fs.existsSync(folder))throw Error('Preserve prior evidence');fs.mkdirSync(folder,{recursive:true});
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex'),scenes=['Assets/Scenes/VeldrathReference.unity','Assets/Scenes/VeldrathFirstLament.unity'],before=scenes.map(sha);
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(n=>fs.statSync(path.join(root,'ProjectSettings',n)).isFile()).map(n=>({path:'ProjectSettings/'+n,bytes:fs.readFileSync(path.join(root,'ProjectSettings',n))}));
for(const s of settings){const file=path.join(folder,'Before',s.path);fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,s.bytes);}
const args=['-batchmode','-projectPath',root,'-force-d3d11','-logFile',path.join(folder,'Editor.log')];
if(action==='build')args.push('-executeMethod','Edrath.StudioMap.Editor.FirstLamentArchitectureAuthor.BuildExteriorBatch','-edrath-exterior-build-id',id);
else if(action==='finish')args.push('-executeMethod','Edrath.StudioMap.Editor.FirstLamentArchitectureAuthor.FinishExteriorBatch','-edrath-exterior-finish-id',id);
else {if(!filter)throw Error('Explicit test filter required');args.push('-runTests','-testPlatform',action==='edit'?'EditMode':'PlayMode','-testFilter',filter,'-testResults',path.join(folder,'results.xml'));}
const startedUtc=new Date().toISOString(),child=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore'});
fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({id,action,startedUtc,pid:child.pid,args,mode:'background batch, camera renders are offscreen evidence'},null,2));console.log(JSON.stringify({id,action,pid:child.pid}));
const timer=setTimeout(()=>{fs.writeFileSync(path.join(folder,'Timeout.json'),JSON.stringify({utc:new Date().toISOString(),seconds:900}));child.kill();},900000);
child.on('error',e=>fs.writeFileSync(path.join(folder,'SpawnError.json'),JSON.stringify({message:e.message})));
child.on('exit',(code,signal)=>{
 clearTimeout(timer);const settingsChanges=[];
 for(const s of settings){const p=path.join(root,s.path),now=fs.readFileSync(p);if(!now.equals(s.bytes)){const file=path.join(folder,'IncidentalAfter',s.path);fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,now);fs.writeFileSync(p,s.bytes);settingsChanges.push(s.path);}}
 const output=action==='build'?path.join(root,'Docs/Phase9/TripoMapIntegration_20261125_01/Runs',id+'-build.json'):action==='finish'?path.join(doc,'Runs',id+'.json'):path.join(folder,'results.xml');
 const fresh=fs.existsSync(output)&&fs.statSync(output).mtimeMs>=Date.parse(startedUtc);let counts=null,build=null,passed=false;
 if(fresh&&action==='build'){build=JSON.parse(fs.readFileSync(output,'utf8'));passed=build.result==='Succeeded'&&build.errors===0;}
 else if(fresh&&action==='finish'){build=JSON.parse(fs.readFileSync(output,'utf8'));passed=build.success===true;}
 else if(fresh){const xml=fs.readFileSync(output,'utf8'),m=xml.match(/<test-run\s+([^>]+)>/);if(m){const raw=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]]));counts={result:raw.result,total:+raw.total,passed:+raw.passed,failed:+raw.failed,skipped:+raw.skipped,inconclusive:+raw.inconclusive};passed=counts.result==='Passed'&&counts.passed>0&&!counts.failed&&!counts.skipped&&!counts.inconclusive;}}
 const sceneUnchanged=scenes.every((s,i)=>sha(s)===before[i]);const result={id,action,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,fresh,success:code===0&&fresh&&passed&&(sceneUnchanged||action==='finish'&&sha(scenes[1])===before[1]),sceneUnchanged,settingsChanges,counts,build};
 fs.writeFileSync(path.join(folder,'NativeResult.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));process.exitCode=result.success?0:2;
});
