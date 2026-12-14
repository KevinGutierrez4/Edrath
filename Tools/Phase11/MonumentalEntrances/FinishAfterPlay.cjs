const fs=require('fs'),{spawn,execFileSync}=require('child_process');const base='.phase-work/Phase11/ExteriorIdentity/MonumentalScale';const pause=ms=>new Promise(r=>setTimeout(r,ms));
const env={...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_NATIVE_ROOT:base+'/Native'};
function run(args){return new Promise(resolve=>{const p=spawn(process.execPath,args,{env,stdio:'inherit',windowsHide:true});p.on('exit',resolve);});}
async function main(){const p=base+'/Runs/f11-monumental-play-01/Result.json';while(!fs.existsSync(p))await pause(2000);if(!JSON.parse(fs.readFileSync(p)).success){process.exitCode=2;return;}
 while(execFileSync('powershell.exe',['-NoProfile','-Command',"Get-Process -Name Unity -ErrorAction SilentlyContinue | ForEach-Object {$_.Id};exit 0"],{encoding:'utf8',windowsHide:true}).trim())await pause(3000);
 for(const art of ['Assets/Game/Scripts/Phase11/Runtime/XalkoraMonumentalBackdrops.cs','Tools/Phase11/MonumentalEntrances/XalkoraMonumentalBackdrops.cs.txt']){const previous=fs.readFileSync(art,'utf8');if(!previous.includes('new Vector3(0,32.6f,51)'))throw Error('Upper sanctuary alignment guard');if(art.startsWith('Assets/'))fs.writeFileSync(base+'/Before/TempleBeforeFacadeAlignment.cs',previous);fs.writeFileSync(art,previous.replace('new Vector3(0,32.6f,51)','new Vector3(0,30.2f,62.5f)'));}
 fs.writeFileSync(base+'/OrchestrationNote.md','# Ajuste de ensamble\n\nSe dejó terminar PlayMode01 y se sustituyó únicamente el controlador de cola, sin interrumpir Unity, para alinear la talla superior con la terraza de apoyo antes de compilar. El recorrido nativo verificará el ensamble final.\n');
 if(await run(['Tools/Phase11/Run.cjs','build','f11-monumental-build-01'])){process.exitCode=2;return;}
 process.exitCode=await run(['Tools/Phase11/VerifyNativeArchipelago.cjs','archipelago-native-monumental-01','Builds/Windows/edrath-f11-archipelago-cumulative-20261207-06/Edrath.exe']);
}
main().catch(e=>{console.error(e);process.exitCode=2;});
