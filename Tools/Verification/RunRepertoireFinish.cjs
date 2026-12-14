const fs=require('fs'),path=require('path'),{spawn}=require('child_process'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),[mode,id,filter]=process.argv.slice(2),doc='Docs/VFX/RepertoireFinish_20261207';
if(!['author','edit','play','build'].includes(mode)||!/^finish-[\w-]+$/.test(id||''))throw Error('Fresh explicit mode/run required');
const dir=path.join(root,doc,'Runs',id);if(fs.existsSync(dir))throw Error('Preserve previous evidence');fs.mkdirSync(dir,{recursive:true});
const sources=[];function snapshot(dir){for(const e of fs.readdirSync(path.join(root,dir),{withFileTypes:true})){const file=dir+'/'+e.name;if(e.isDirectory())snapshot(file);else if(/\.(cs|asmdef|asmref|asset|shader|json)(\.meta)?$/.test(file))sources.push({path:file,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,file))).digest('hex')});}}
snapshot('Assets/Game/Scripts');snapshot('Assets/Game/Resources/RepertoireFinish_v001');for(const file of ['Assets/Game/Resources/EnemyRepertoires_v001.json','Assets/Game/Resources/AttackIdentity_v001/SpatialStatus.shader'])sources.push({path:file,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,file))).digest('hex')});fs.writeFileSync(path.join(dir,'SourcesBefore.json'),JSON.stringify(sources,null,2));
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(n=>fs.statSync(path.join(root,'ProjectSettings',n)).isFile()).map(n=>({n,bytes:fs.readFileSync(path.join(root,'ProjectSettings',n))}));
for(const s of settings){fs.mkdirSync(path.join(dir,'SettingsBefore'),{recursive:true});fs.writeFileSync(path.join(dir,'SettingsBefore',s.n),s.bytes);}
const args=['-batchmode','--edrath-quiet','-force-d3d11','-projectPath',root,'-logFile',path.join(dir,'Editor.log')];
if(mode==='author'||mode==='build')args.push('-executeMethod',mode==='author'?'Edrath.Enemies.Editor.RepertoireFinishAuthor.Create':'Edrath.Enemies.Editor.RepertoireFinishBuild.Build','-quit');
else {if(!filter)throw Error('Explicit test filter required');args.push('-runTests','-testPlatform',mode==='edit'?'EditMode':'PlayMode','-testFilter',filter,'-testResults',path.join(dir,'Results.xml'));}
const startedUtc=new Date().toISOString(),p=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore',env:{...process.env,EDRATH_ABILITY_REVIEW_ROOT:doc,EDRATH_STATUS_DIAGNOSTICS_ROOT:dir}});
fs.writeFileSync(path.join(dir,'Launch.json'),JSON.stringify({mode,id,startedUtc,pid:p.pid,args},null,2));console.log(JSON.stringify({mode,id,pid:p.pid}));
const timeout=setTimeout(()=>p.kill(),1200000);p.on('exit',(code,signal)=>{
 clearTimeout(timeout);const restored=[];for(const s of settings){const f=path.join(root,'ProjectSettings',s.n);if(!fs.readFileSync(f).equals(s.bytes)){fs.mkdirSync(path.join(dir,'IncidentalAfter'),{recursive:true});fs.copyFileSync(f,path.join(dir,'IncidentalAfter',s.n));fs.writeFileSync(f,s.bytes);restored.push(s.n);}}
 const output=mode==='author'?path.join(root,doc,'TextureCreated.json'):mode==='build'?path.join(root,doc,'BuildResult.json'):path.join(dir,'Results.xml');
 const fresh=fs.existsSync(output)&&fs.statSync(output).mtimeMs>=Date.parse(startedUtc);let passed=false,counts=null;
 if(fresh){if(mode==='author'||mode==='build')passed=JSON.parse(fs.readFileSync(output)).success;else{const m=fs.readFileSync(output,'utf8').match(/<test-run\s+([^>]+)>/);if(m){counts=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]]));passed=counts.result==='Passed'&&+counts.passed>0&&+counts.failed===0&&+counts.skipped===0;}}}
 const changedSources=sources.filter(s=>!fs.existsSync(path.join(root,s.path))||crypto.createHash('sha256').update(fs.readFileSync(path.join(root,s.path))).digest('hex')!==s.sha256).map(s=>s.path);
 const result={changedSources,id,mode,startedUtc,finishedUtc:new Date().toISOString(),code,signal,fresh,counts,restored,success:code===0&&fresh&&passed&&!changedSources.length};fs.writeFileSync(path.join(dir,'Result.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));process.exitCode=result.success?0:2;
});
