const fs=require('fs'),path=require('path'),{spawn}=require('child_process');
const root=path.resolve(__dirname,'../..'),id=process.argv[2];
if(!/^edrath-f10-cumulative-\d{8}-\d{2}$/.test(id||''))throw Error('Fresh cumulative F10 build ID required');
const evidence=path.join(root,'ArtDirection/candidates/NivoriaRegionalCompletion_v001/Evidence'),folder=path.join(evidence,id+'-build');
if(fs.existsSync(folder)||fs.existsSync(path.join(root,'Builds/Windows',id)))throw Error('Preserve previous build/evidence');fs.mkdirSync(folder,{recursive:true});
const settings=fs.readdirSync(path.join(root,'ProjectSettings')).filter(p=>fs.statSync(path.join(root,'ProjectSettings',p)).isFile()).map(p=>({path:p,bytes:fs.readFileSync(path.join(root,'ProjectSettings',p))}));
for(const s of settings){fs.mkdirSync(path.join(folder,'SettingsBefore'),{recursive:true});fs.writeFileSync(path.join(folder,'SettingsBefore',s.path),s.bytes);}
const args=['-batchmode','-force-d3d11','-projectPath',root,'-logFile',path.join(folder,'Editor.log'),'-executeMethod','Edrath.Nivoria.Editor.NivoriaWindowsBuild.BuildRegionalCompletion','-edrath-build-id',id];
const startedUtc=new Date().toISOString(),child=spawn('C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe',args,{cwd:root,windowsHide:true,stdio:'ignore'});
fs.writeFileSync(path.join(folder,'Launch.json'),JSON.stringify({startedUtc,pid:child.pid,args,background:true},null,2));console.log(JSON.stringify({folder,pid:child.pid}));
const timeout=setTimeout(()=>{fs.writeFileSync(path.join(folder,'Timeout.json'),JSON.stringify({utc:new Date().toISOString()}));child.kill();},1800000);
child.on('exit',(code,signal)=>{clearTimeout(timeout);const restored=[];for(const s of settings){const p=path.join(root,'ProjectSettings',s.path);if(!fs.readFileSync(p).equals(s.bytes)){fs.mkdirSync(path.join(folder,'IncidentalSettings'),{recursive:true});fs.copyFileSync(p,path.join(folder,'IncidentalSettings',s.path));fs.writeFileSync(p,s.bytes);restored.push(s.path);}}
const receiptPath=path.join(evidence,id+'.json');const fresh=fs.existsSync(receiptPath)&&fs.statSync(receiptPath).mtimeMs>=Date.parse(startedUtc);const result=fresh?JSON.parse(fs.readFileSync(receiptPath)):null;const receipt={startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,fresh,restored,result,success:code===0&&fresh&&result?.result==='Succeeded'&&result.errors===0};fs.writeFileSync(path.join(folder,'NativeResult.json'),JSON.stringify(receipt,null,2));console.log(JSON.stringify(receipt));process.exitCode=receipt.success?0:2;});
