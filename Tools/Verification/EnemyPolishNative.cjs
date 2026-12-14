const fs=require('fs'),path=require('path'),{spawn}=require('child_process');
const root=path.resolve(__dirname,'../..'),[build,id]=process.argv.slice(2);
if(!/^edrath-f10-cumulative-\d{8}-\d{2}$/.test(build||'')||!/^native\d{2}$/.test(id||''))throw Error('Explicit build and fresh native ID required');
const evidence=path.join(root,'Docs/EnemyAbilitiesPolish_20261206/Native'),folder=path.join(evidence,id),receiptPath=path.join(evidence,'receipt.json'),log=path.join(evidence,id+'-Player.log');
if(fs.existsSync(folder)||fs.existsSync(receiptPath)||fs.existsSync(log))throw Error('Preserve native evidence');
const args=['-batchmode','-force-d3d11','-screen-width','1280','-screen-height','720','-logFile',log,'-edrath-nivoria-verify',folder,'-edrath-nivoria-regional-content','-edrath-nivoria-finish',...process.argv.slice(4)];
const startedUtc=new Date().toISOString(),exe=path.join(root,'Builds/Windows',build,'Edrath.exe');if(!fs.existsSync(exe))throw Error('Built executable required');
const child=spawn(exe,args,{cwd:root,windowsHide:true,stdio:'ignore'});console.log(JSON.stringify({build,id,pid:child.pid,folder}));
fs.writeFileSync(path.join(evidence,id+'-Launch.json'),JSON.stringify({exe,args,pid:child.pid,startedUtc,background:true},null,2));const timeout=setTimeout(()=>child.kill(),900000);
child.on('exit',(code,signal)=>{clearTimeout(timeout);const file=path.join(folder,'result.json'),fresh=fs.existsSync(file)&&fs.statSync(file).mtimeMs>=Date.parse(startedUtc);const result=fresh?JSON.parse(fs.readFileSync(file)):null;const receipt={build,id,startedUtc,finishedUtc:new Date().toISOString(),nativeExitCode:code,signal,fresh,result,success:code===0&&fresh&&result.completed&&result.passed>0&&result.failed===0&&result.runtimeErrors===0};fs.writeFileSync(receiptPath,JSON.stringify(receipt,null,2));console.log(JSON.stringify(receipt));process.exitCode=receipt.success?0:2;});

