const fs=require('node:fs'),path=require('node:path'),{execFileSync,spawn}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',[mode,id,filter,prepare]=process.argv.slice(2);
if(!['edit','play','build','author','fit'].includes(mode)||!/^atlas-expanded-[\w-]+$/.test(id||''))throw Error('Explicit task run required');
if(prepare&&!['PrepareNivoriaNativeMelee.py','PrepareNivoriaBackdrop.py','PrepareNivoriaFinalPolish.py','PrepareNivoriaModelIntegration.py','PrepareNivoriaModelOrientation.py','PrepareNivoriaNativeCaptureFix.py','PrepareNivoriaVisiblePropsFix.py','PrepareNivoriaBridgeTerrain.py','PrepareNivoriaRestLedge.py','ApplyNivoriaEntranceExpansion.py'].includes(prepare))throw Error('Unsupported preparation');
const sleep=ms=>new Promise(r=>setTimeout(r,ms));
function child(file,args){return new Promise((resolve,reject)=>{const p=spawn(file,args,{cwd:root,windowsHide:true,stdio:'inherit'});p.on('error',reject);p.on('exit',code=>resolve(code));});}
(async()=>{
 const start=Date.now();let announced=false;
 while(true){const count=Number(execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"$p=@(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object {$_.CommandLine -match 'EDRARH'}); $p.Count"],{windowsHide:true,encoding:'utf8'}).trim());if(count===0)break;if(!announced){console.log('Waiting for the other Unity execution to finish; no editor interrupted.');announced=true;}if(Date.now()-start>25*60*1000)throw Error('Unity still occupied; no test launched');await sleep(5000);}
 if(prepare){const code=await child('python',[path.join(root,'Tools/Verification',prepare)]);if(code)throw Error('Preparation failed');}
 const args=[path.join(root,'Tools/Verification/RunNivoriaAtlasExpansion.cjs'),mode,id];if(filter)args.push(filter);process.exitCode=await child(process.execPath,args);
})().catch(e=>{console.error(e.message);process.exitCode=2;});
