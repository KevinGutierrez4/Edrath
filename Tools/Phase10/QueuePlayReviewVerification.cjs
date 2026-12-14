const {spawn,execFileSync}=require('node:child_process'),fs=require('node:fs');
const root='C:/Users/Kevin/EDRARH',args=process.argv.slice(2),sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const start=Date.now();let shown=false;
 while(+execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"@(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object {$_.CommandLine -match 'EDRARH'}).Count"],{windowsHide:true,encoding:'utf8'}).trim()){
  if(!shown)console.log('Waiting for existing Unity run; no interruption.');shown=true;
  if(Date.now()-start>30*60*1000)throw Error('Unity remains occupied; no test executed');await sleep(4000);
 }
 if(args[3]==='refine')execFileSync('C:/Users/Kevin/AppData/Local/Python/bin/python.exe',['Tools/Phase10/RefinePlayReviewMarkers.py'],{cwd:root,windowsHide:true,stdio:'inherit'});
 const child=spawn(process.execPath,['Tools/Phase10/RunPlayReviewVerification.cjs',...args.slice(0,3)],{cwd:root,windowsHide:true,stdio:'inherit'});
 child.on('exit',code=>process.exitCode=code);child.on('error',e=>{throw e;});
})().catch(e=>{console.error(e.stack);process.exitCode=2;});
