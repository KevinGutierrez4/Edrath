const fs=require('fs'),{spawn,execFileSync}=require('child_process');const base='.phase-work/Phase11/ExteriorIdentity/MonumentalScale';
const env={...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_CAPTURE_ROOT:base+'/Captures',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_NATIVE_ROOT:base+'/Native'};
function wait(ms){return new Promise(r=>setTimeout(r,ms));}
async function idle(){while(execFileSync('powershell.exe',['-NoProfile','-Command',"Get-Process -Name Unity -ErrorAction SilentlyContinue | ForEach-Object {$_.Id};exit 0"],{encoding:'utf8',windowsHide:true}).trim())await wait(3000);}
function run(args){return new Promise(resolve=>{const p=spawn(process.execPath,args,{env,windowsHide:true,stdio:'inherit'});p.on('exit',resolve);});}
async function main(){const edit=base+'/Runs/f11-monumental-edit-04/Result.json';while(!fs.existsSync(edit))await wait(2000);if(!JSON.parse(fs.readFileSync(edit)).success){process.exitCode=2;return;}
await idle();execFileSync(process.execPath,['Tools/Phase11/MonumentalEntrances/AddNativeMetrics.cjs'],{stdio:'inherit',windowsHide:true});if(await run(['Tools/Phase11/Run.cjs','play','f11-monumental-play-01','Edrath.Veldrath.Tests.XalkoraArchipelagoRulesTests;Edrath.Veldrath.Tests.XalkoraArchipelagoJourney'])){process.exitCode=2;return;}
await idle();if(await run(['Tools/Phase11/Run.cjs','build','f11-monumental-build-01'])){process.exitCode=2;return;}
process.exitCode=await run(['Tools/Phase11/VerifyNativeArchipelago.cjs','archipelago-native-monumental-01','Builds/Windows/edrath-f11-archipelago-cumulative-20261207-06/Edrath.exe']);

}
main().catch(e=>{console.error(e);process.exitCode=2;});
