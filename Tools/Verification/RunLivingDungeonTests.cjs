const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonLivingInteriors_20261204_01',[action,id]=process.argv.slice(2);
if(!['prepare','edit','play'].includes(action)||!/^cinematic-[\w-]+$/.test(id||''))throw Error('Explicit action and fresh id');
const filter=process.argv[4]; const dir=path.join(root,doc,'Runs',id);fs.mkdirSync(path.dirname(dir),{recursive:true});fs.mkdirSync(dir,{recursive:false});
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(p=>fs.statSync(path.join(root,'ProjectSettings',p)).isFile()).map(p=>({path:'ProjectSettings/'+p,bytes:fs.readFileSync(path.join(root,'ProjectSettings',p))}));
for(const row of settings){const p=path.join(dir,'Before',row.path);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,row.bytes);}
const editor='C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe';
const args=action==='prepare'?['run',root,'--editor-path',editor,'--timeout','900','--log-file',path.join(dir,'Editor.log'),'--no-tail','--format','json','--non-interactive','--','-force-d3d11','-executeMethod','Edrath.Editor.CinematicMenuSetup.Prepare']:
 ['test',root,'--mode',action==='edit'?'EditMode':'PlayMode','--editor-path',editor,'--timeout','900','--filter',filter||(action==='edit'?'Edrath.Tests.CinematicMenuEditTests;Edrath.Tests.UIIdentityEditTests;Edrath.Tests.MenuDepthEditTests;Edrath.Tests.CharacterOptionsEditTests;Edrath.Tests.MenuDecorationEditTests':'Edrath.Tests.CinematicMenuJourneyTests;Edrath.Tests.CharacterOptionsJourneyTests'),'--output',path.join(dir,'results.xml'),'--format','json','--non-interactive','--','-force-d3d11','-logFile',path.join(dir,'Editor.log')];
const startedUtc=new Date().toISOString(),child=spawn('C:/Users/Kevin/AppData/Local/Unity/bin/unity.exe',args,{cwd:root,windowsHide:true,env:{...process.env,EDRATH_UI_EVIDENCE_ROOT:doc,EDRATH_UI_VIDEO_HD:"0"},stdio:['ignore','pipe','pipe']});
const stdout=fs.createWriteStream(path.join(dir,'Cli.stdout.txt')),stderr=fs.createWriteStream(path.join(dir,'Cli.stderr.txt'));child.stdout.pipe(stdout);child.stderr.pipe(stderr);fs.writeFileSync(path.join(dir,'Launch.json'),JSON.stringify({id,action,args,pid:child.pid,startedUtc},null,2));console.log(JSON.stringify({action,id,pid:child.pid,background:true}));
child.on('exit',(code,signal)=>{
 const restored=[],unexpected=[];
 for(const row of settings){const file=path.join(root,row.path),after=fs.readFileSync(file);if(after.equals(row.bytes))continue;
  const p=path.join(dir,'IncidentalAfter',row.path);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,after);
  const old=row.bytes.toString('utf8'),now=after.toString('utf8'),m=old.match(/  runInBackground: [01]/);const fixed=m?now.replace(/  runInBackground: [01]/,m[0]):now;
  if(m&&fixed===old){fs.writeFileSync(file,row.bytes);restored.push(row.path+': runInBackground only');}else unexpected.push(row.path);
 }
 let fresh=false,success=false,counts=null;const output=action==='prepare'?path.join(root,doc,'Import.json'):path.join(dir,'results.xml');
 if(fs.existsSync(output)){fresh=fs.statSync(output).mtimeMs>=Date.parse(startedUtc);if(action==='prepare')success=JSON.parse(fs.readFileSync(output)).success;else{const xml=fs.readFileSync(output,'utf8'),m=xml.match(/<test-run\s+([^>]+)>/);if(m){counts=Object.fromEntries([...m[1].matchAll(/([\w-]+)="([^"]*)"/g)].map(m=>[m[1],m[2]]));success=counts.result==='Passed'&&+counts.passed>0&&['failed','skipped','inconclusive'].every(k=>+(counts[k]||0)===0);}}}
 const r={id,action,startedUtc,finishedUtc:new Date().toISOString(),nativeCliExit:code,signal,fresh,success:code===0&&fresh&&success&&!unexpected.length,counts,restored,unexpected};fs.writeFileSync(path.join(dir,'Result.json'),JSON.stringify(r,null,2));console.log(JSON.stringify(r));process.exitCode=r.success?0:2;
});
