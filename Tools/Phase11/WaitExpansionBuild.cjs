const {execFileSync,spawn}=require('child_process');const fs=require('fs');
const started=Date.now();let announced=false;
const timer=setInterval(()=>{
 let busy;try{busy=execFileSync('powershell.exe',['-NoProfile','-Command',"$p=Get-Process -Name Unity -ErrorAction SilentlyContinue; foreach($item in $p){try{$item.Refresh();if(-not $item.HasExited -and $item.Path -like '*\\Editor\\Unity.exe'){$item.Id}}catch{}}"],{windowsHide:true,encoding:'utf8'}).trim();}catch{return;}
 if(busy){if(!announced){console.log('Waiting for existing Editor job, without terminating it.');announced=true;}if(Date.now()-started>900000){clearInterval(timer);console.error('Editor remained busy; no build launched.');process.exitCode=2;}return;}
 clearInterval(timer);console.log('Editor released; launching one fresh build attempt.');const child=spawn(process.execPath,['Tools/Phase11/Run.cjs','build','f11-expansion-build-02'],{windowsHide:true,stdio:'inherit',env:{...process.env,EDRATH_F11_ARCHIPELAGO:'1'}});child.on('exit',code=>{process.exitCode=code;});
},6000);
