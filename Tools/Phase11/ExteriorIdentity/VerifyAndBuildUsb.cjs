const fs=require('fs'),{spawn,execFileSync}=require('child_process');
const base='.phase-work/Phase11/ExteriorIdentity';
const env={...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_CAPTURE_ROOT:base+'/Captures',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_NATIVE_ROOT:base+'/Native'};
function run(args){return new Promise(resolve=>{const p=spawn(process.execPath,args,{env,stdio:'inherit',windowsHide:true});p.on('exit',resolve);});}
console.log('Waiting for fresh PlayMode03, then cumulative build and native journey on USB E.');
const timer=setInterval(async()=>{const file=base+'/Runs/f11-exterior-play-03/Result.json';if(!fs.existsSync(file))return;
 const receipt=JSON.parse(fs.readFileSync(file));if(!receipt.success){clearInterval(timer);console.error('PlayMode did not pass; build withheld.');process.exitCode=2;return;}
 const busy=execFileSync('powershell.exe',['-NoProfile','-Command',"Get-Process -Name Unity -ErrorAction SilentlyContinue | ForEach-Object {$_.Id};exit 0"],{windowsHide:true,encoding:'utf8'}).trim();if(busy)return;
 clearInterval(timer);const build=await run(['Tools/Phase11/Run.cjs','build','f11-exterior-build-01']);if(build){process.exitCode=build;return;}
 process.exitCode=await run(['Tools/Phase11/VerifyNativeArchipelago.cjs','archipelago-native-exterior-01','Builds/Windows/edrath-f11-archipelago-cumulative-20261207-05/Edrath.exe']);
},2500);
