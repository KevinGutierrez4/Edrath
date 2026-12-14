const fs=require('fs'),path=require('path'),{spawn}=require('child_process');
const id=process.argv[2];if(!/^completion-native-[\w-]+$/.test(id||''))throw Error('Fresh explicit run id required');
const base=path.resolve('.phase-evidence/XalkoraDungeonCompletion_20261208/Native'),folder=path.join(base,id),exe=path.resolve('Builds/Windows/edrath-f11-archipelago-cumulative-20261208-03/Edrath.exe');
fs.mkdirSync(base,{recursive:true});if(fs.existsSync(folder)||fs.existsSync(path.join(base,id+'.receipt.json')))throw Error('Preserve previous evidence');
const started=new Date().toISOString(),args=['-batchmode','-force-d3d11','-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-logFile',path.join(base,id+'.Player.log'),'-edrath-xalkora-completion',folder];
const child=spawn(exe,args,{windowsHide:true,env:{...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_ART:'1',EDRATH_F11_REVIEW:'1'},stdio:'ignore'});
console.log(JSON.stringify({id,pid:child.pid,folder}));const timer=setTimeout(()=>{fs.writeFileSync(path.join(base,id+'.timeout.json'),JSON.stringify({pid:child.pid}));child.kill();},1500000);
child.on('exit',code=>{clearTimeout(timer);const resultPath=path.join(folder,'Result.json');const result=fs.existsSync(resultPath)?JSON.parse(fs.readFileSync(resultPath)):null;const receipt={id,started,finished:new Date().toISOString(),code,result,success:code===0&&result?.completed&&result.runtimeErrors===0};fs.writeFileSync(path.join(base,id+'.receipt.json'),JSON.stringify(receipt,null,2));console.log(JSON.stringify(receipt));process.exitCode=receipt.success?0:2;});
