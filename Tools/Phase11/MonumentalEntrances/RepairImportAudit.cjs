const fs=require('fs'),{execFileSync,spawn}=require('child_process');const base='.phase-work/Phase11/ExteriorIdentity/MonumentalScale';
const pause=ms=>new Promise(r=>setTimeout(r,ms));
async function main(){while(!fs.existsSync(base+'/Runs/f11-monumental-edit-03/Result.json'))await pause(2000);
 while(execFileSync('powershell.exe',['-NoProfile','-Command',"Get-CimInstance Win32_Process -Filter \"name='Unity.exe'\" | Where-Object {$_.CommandLine -notlike '*AssetImportWorker*'} | ForEach-Object {$_.ProcessId};exit 0"],{encoding:'utf8',windowsHide:true}).trim())await pause(3000);
 for(const p of ['Assets/Game/Scripts/Phase11/Tests/EditMode/XalkoraMonumentalTempleTests.cs','Tools/Phase11/MonumentalEntrances/TempleTests.cs.txt']){
  let s=fs.readFileSync(p,'utf8');if(!s.includes('Assert.Greater(f.sharedMesh.bounds.size.y,40);'))throw Error('World bounds repair source guard');
  s=s.replace('Assert.Greater(f.sharedMesh.bounds.size.y,40);','').replace('var filters=model.GetComponentsInChildren<MeshFilter>();','var instance=Object.Instantiate(model);var renderers=instance.GetComponentsInChildren<Renderer>();var measured=renderers[0].bounds;foreach(var r in renderers)measured.Encapsulate(r.bounds);Object.DestroyImmediate(instance);Assert.That(measured.size.y,Is.InRange(55f,65f));var filters=model.GetComponentsInChildren<MeshFilter>();');fs.writeFileSync(p,s);
 }
 const qa='Assets/Game/Scripts/Phase11/Runtime/XalkoraNativeVerification.cs';let s=fs.readFileSync(qa,'utf8');s=s.replace('Shot("ExteriorWide"','var close=p-Vector3.forward*54;close.y=XalkoraArchipelagoLayout.Height(id,close)+7;Shot("NearEntrance"+(id-1),close,p+Vector3.up*14);Shot("ExteriorWide"');fs.writeFileSync(qa,s);
 const pipeline='Tools/Phase11/MonumentalEntrances/Pipeline.cjs';fs.writeFileSync(pipeline,fs.readFileSync(pipeline,'utf8').replaceAll('f11-monumental-edit-02','f11-monumental-edit-04').replaceAll('f11-monumental-edit-03','f11-monumental-edit-04'));
 const env={...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_RUN_ROOT:base+'/Runs'};
 const child=spawn(process.execPath,['Tools/Phase11/Run.cjs','edit','f11-monumental-edit-04','Edrath.Veldrath.Tests.XalkoraExteriorFinishTests;Edrath.Veldrath.Tests.XalkoraMonumentalTempleTests'],{env,stdio:'inherit',windowsHide:true});child.on('exit',code=>{if(code){process.exitCode=code;return;}const p=spawn(process.execPath,[pipeline],{stdio:'inherit',windowsHide:true});p.on('exit',n=>process.exitCode=n);});
}
main().catch(e=>{console.error(e);process.exitCode=2;});
