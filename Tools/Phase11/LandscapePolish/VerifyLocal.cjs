const fs=require('fs'),{execFileSync,spawn}=require('child_process');const wait=ms=>new Promise(r=>setTimeout(r,ms)),src='.phase-work/Phase11/ExteriorIdentity/LandscapePolish',dest='.phase-evidence/XalkoraLandscapePolish_20261207';
async function main(){fs.mkdirSync(dest,{recursive:true});fs.cpSync(src,dest,{recursive:true,filter:p=>!/[\\/]Native(?:[\\/]|$)/.test(p)});
while(execFileSync('powershell',['-NoProfile','-Command','@(Get-Process -Id 31024 -ErrorAction SilentlyContinue).Count'],{encoding:'utf8',windowsHide:true}).trim()!=='0')await wait(10000);
const child=spawn(process.execPath,['Tools/Phase11/VerifyNativeArchipelago.cjs','archipelago-native-landscape-03','Builds/Windows/edrath-f11-archipelago-cumulative-20261207-09/Edrath.exe'],{env:{...process.env,EDRATH_F11_NATIVE_ROOT:dest+'/Native'},stdio:'inherit',windowsHide:true});child.on('exit',code=>process.exitCode=code);}
main().catch(e=>{console.error(e);process.exitCode=2;});
