const {execFileSync,spawn}=require('child_process');
const timer=setInterval(()=>{const busy=execFileSync('powershell.exe',['-NoProfile','-Command',"Get-Process -Name Unity -ErrorAction SilentlyContinue | ForEach-Object {$_.Id};exit 0"],{encoding:'utf8',windowsHide:true}).trim();if(busy)return;clearInterval(timer);
 execFileSync(process.execPath,['Tools/Phase11/MonumentalEntrances/AlignBeforeRetry.cjs'],{stdio:'inherit'});
 const base='.phase-work/Phase11/ExteriorIdentity/MonumentalScale';const child=spawn(process.execPath,['Tools/Phase11/Run.cjs','play','f11-monumental-play-02','Edrath.Veldrath.Tests.XalkoraArchipelagoRulesTests;Edrath.Veldrath.Tests.XalkoraArchipelagoJourney'],{env:{...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_CAPTURE_ROOT:base+'/Captures'},stdio:'inherit',windowsHide:true});child.on('exit',code=>process.exitCode=code);
},2500);
