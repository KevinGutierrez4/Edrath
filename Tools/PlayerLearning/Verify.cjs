const fs=require('fs'),path=require('path'),crypto=require('crypto'),{spawn,execFileSync}=require('child_process');
const root=path.resolve(__dirname,'../..'),[mode,id,filter]=process.argv.slice(2),evidence='Docs/PlayerLearning_20261209/Evidence';
if(!['author','edit','play'].includes(mode)||!/^learning-[\w-]+$/.test(id||''))throw Error('Explicit fresh quest run required');
const run=path.join(root,evidence,'Runs',id);if(fs.existsSync(run))throw Error('Preserve earlier run');
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
const sha=file=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
function snapshot(){let rows=[];function walk(dir){for(const e of fs.readdirSync(path.join(root,dir),{withFileTypes:true})){const file=dir+'/'+e.name;if(e.isDirectory())walk(file);else if(/\.(cs|asmdef|json|asset|shader|prefab|mat|png)(\.meta)?$/.test(file))rows.push({path:file,sha256:sha(path.join(root,file))});}}walk('Assets/Game/Scripts');walk('Assets/Game/Tests');walk('Assets/Game/Resources/VeldrathQuests');for(const n of ['F9Dungeon1.asset','F9Dungeon2.asset','F9Dungeon3.asset','F7CanonicalContent.asset']){const f='Assets/Game/Resources/'+n;if(fs.existsSync(path.join(root,f)))rows.push({path:f,sha256:sha(path.join(root,f))});}return rows;}
(async()=>{
 const waiting=Date.now();let notified=false;
 while(+execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"@(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object {$_.CommandLine -match 'EDRARH'}).Count"],{windowsHide:true,encoding:'utf8'}).trim()){
  if(!notified)console.log('Waiting for occupied Unity; prologue execution will not be interrupted.');notified=true;
  if(Date.now()-waiting>40*60*1000)throw Error('Unity occupied; no test executed');await sleep(5000);
 }
 fs.mkdirSync(run,{recursive:true});const before=snapshot();fs.writeFileSync(path.join(run,'SourcesBefore.json'),JSON.stringify(before,null,2));
 const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(n=>fs.statSync(path.join(root,'ProjectSettings',n)).isFile()).map(n=>({n,bytes:fs.readFileSync(path.join(root,'ProjectSettings',n))}));
 const args=['-batchmode','--edrath-quiet','-force-d3d11','-projectPath',root,'-logFile',path.join(run,'Editor.log')];
 if(mode==='author')args.push('-executeMethod','Edrath.Veldrath.Editor.VeldrathQuestNpcAuthor.Build','-quit');
 else{if(!filter)throw Error('Explicit filter');args.push('-runTests','-testPlatform',mode==='edit'?'EditMode':'PlayMode','-testFilter',filter,'-testResults',path.join(run,'Results.xml'));}
 const startedUtc=new Date().toISOString(),p=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore',env:{...process.env,EDRATH_VELDRATH_QUEST_EVIDENCE:run}});
 fs.writeFileSync(path.join(run,'Launch.json'),JSON.stringify({startedUtc,pid:p.pid,args},null,2));console.log(JSON.stringify({id,mode,pid:p.pid}));
 const timeout=setTimeout(()=>p.kill(),20*60*1000);
 p.on('exit',(code,signal)=>{
  clearTimeout(timeout);const incidental=[];
  for(const s of settings){const file=path.join(root,'ProjectSettings',s.n);if(!fs.readFileSync(file).equals(s.bytes)){fs.mkdirSync(path.join(run,'ChangedSettings'),{recursive:true});fs.writeFileSync(path.join(run,'ChangedSettings',s.n+'.before'),s.bytes);fs.copyFileSync(file,path.join(run,'ChangedSettings',s.n+'.after'));incidental.push(s.n);}}
  const after=snapshot(),map=new Map(after.map(x=>[x.path,x.sha256]));const changed=before.filter(x=>map.get(x.path)!==x.sha256).map(x=>x.path);
  const isolatedPrologue=changed.filter(x=>x.includes('/Runtime/Prologue/')||/\/Prologue[^/]+\.cs(\.meta)?$/.test(x));
  const relevant=changed.filter(x=>!isolatedPrologue.includes(x));
  let fresh=false,counts=null,passed=false;
  if(mode==='author'){const file=path.join(root,evidence,'NpcAuthor.json');fresh=fs.existsSync(file)&&fs.statSync(file).mtimeMs>=Date.parse(startedUtc);passed=fresh;}
  else{const file=path.join(run,'Results.xml');fresh=fs.existsSync(file)&&fs.statSync(file).mtimeMs>=Date.parse(startedUtc);if(fresh){const m=fs.readFileSync(file,'utf8').match(/<test-run\s+([^>]+)>/);if(m){counts=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]]));passed=counts.result==='Passed'&&+counts.passed>0&&+counts.failed===0&&+counts.skipped===0;}}}
  const result={id,mode,startedUtc,finishedUtc:new Date().toISOString(),code,signal,fresh,counts,changed,isolatedPrologue,relevant,incidental,success:code===0&&fresh&&passed&&relevant.length===0};
  fs.writeFileSync(path.join(run,'Result.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));process.exitCode=result.success?0:2;
 });
})().catch(e=>{console.error(e.stack);process.exitCode=2;});
