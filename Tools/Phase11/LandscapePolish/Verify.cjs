const fs=require('fs'),{spawn,execFileSync}=require('child_process');const base='.phase-work/Phase11/ExteriorIdentity/LandscapePolish';
const wait=ms=>new Promise(r=>setTimeout(r,ms));
async function main(){let loops=0;while(!fs.existsSync(base+'/Runs/f11-landscape-build-02/Result.json')){if(++loops>110)throw Error('Build receipt timeout');await wait(10000);}const r=JSON.parse(fs.readFileSync(base+'/Runs/f11-landscape-build-02/Result.json'));if(!r.success)throw Error('Build failed: '+JSON.stringify(r));
while(execFileSync('powershell',['-NoProfile','-Command',"@(Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\").Count"],{encoding:'utf8',windowsHide:true}).trim()!=='0')await wait(10000);
const env={...process.env,EDRATH_F11_NATIVE_ROOT:base+'/Native'};
const child=spawn(process.execPath,['Tools/Phase11/VerifyNativeArchipelago.cjs','archipelago-native-landscape-02','Builds/Windows/edrath-f11-archipelago-cumulative-20261207-09/Edrath.exe'],{env,stdio:'inherit',windowsHide:true});child.on('exit',c=>process.exitCode=c);}
main().catch(e=>{console.error(e);process.exitCode=2;});
