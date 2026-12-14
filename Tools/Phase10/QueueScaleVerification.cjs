const {spawn,execFileSync}=require('node:child_process');
const root='C:/Users/Kevin/EDRARH',args=process.argv.slice(2),sleep=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const start=Date.now();let shown=false;while(+execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"@(Get-CimInstance Win32_Process -Filter \"Name='Unity.exe'\" | Where-Object {$_.CommandLine -match 'EDRARH'}).Count"],{windowsHide:true,encoding:'utf8'}).trim()){if(!shown)console.log('Waiting for existing Unity run; no interruption.');shown=true;if(Date.now()-start>30*60*1000)throw Error('Unity remains occupied; no test executed');await sleep(4000);}
 if(args[3]==='apply-test') {
  const fs=require('node:fs'),crypto=require('node:crypto'),base=root+'/.phase-work/NivoriaScaleClimate_20261208/',gate=JSON.parse(fs.readFileSync(base+'TestBefore.json','utf8'));
  if(crypto.createHash('sha256').update(fs.readFileSync(root+'/'+gate.path)).digest('hex')!==gate.sha256)throw Error('Test changed externally');
  fs.copyFileSync(base+'NivoriaSilhouetteTests.cs',root+'/'+gate.path);
 }
 const p=spawn(process.execPath,['Tools/Phase10/RunScaleVerification.cjs',...args.slice(0,3)],{cwd:root,windowsHide:true,stdio:'inherit'});p.on('exit',code=>process.exitCode=code);p.on('error',e=>{throw e;});
})().catch(e=>{console.error(e.stack);process.exitCode=2;});
