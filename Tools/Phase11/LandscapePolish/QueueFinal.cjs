const fs=require('fs'),{spawn,execFileSync}=require('child_process');const base='.phase-work/Phase11/ExteriorIdentity/LandscapePolish',wait=ms=>new Promise(r=>setTimeout(r,ms));
function run(args,env){return new Promise(resolve=>{const c=spawn(process.execPath,args,{env,stdio:'inherit',windowsHide:true});c.on('exit',resolve);});}
function busy(){return execFileSync('powershell',['-NoProfile','-Command',"@(Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\").Count"],{encoding:'utf8',windowsHide:true}).trim()!=='0';}
async function main(){const env={...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_ITERATE_UNPUBLISHED:'1',EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_NATIVE_ROOT:base+'/Native'};
for(let attempt=4;attempt<=7;attempt++){
while(busy())await wait(10000);await wait(4000);if(busy()){attempt--;continue;}
const id='f11-landscape-build-0'+attempt,code=await run(['Tools/Phase11/Run.cjs','build',id],env);if(code!==0){const log=fs.readFileSync(base+'/Runs/'+id+'/Editor.log','utf8');if(/error CS\d+/.test(log))throw Error('Shared compile failure remains; see '+id);continue;}
fs.writeFileSync(base+'/SuccessfulRun.json',JSON.stringify({id},null,2));await run(['Tools/Phase11/VerifyNativeArchipelago.cjs','archipelago-native-landscape-02','Builds/Windows/edrath-f11-archipelago-cumulative-20261207-09/Edrath.exe'],env);return;
}throw Error('Shared editor unavailable after bounded launches');}
main().catch(e=>{console.error(e);process.exitCode=2;});
