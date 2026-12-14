const fs=require('fs'),path=require('path'),crypto=require('crypto'),{spawnSync}=require('child_process');
const base='.phase-evidence/XalkoraBeastMelee_20261208',folder='Builds/Windows/edrath-f11-archipelago-cumulative-20261208-06';
const env={...process.env,EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_BUILD_FOLDER:folder};
function run(args){const r=spawnSync(process.execPath,args,{env,stdio:'inherit',windowsHide:true});if(r.status!==0)process.exit(r.status||2);}
function receipt(p){const r=JSON.parse(fs.readFileSync(p));if(!r.success)throw Error('Unverified '+p);return r;}
receipt(base+'/Runs/f11-beast-edit-01/Result.json');
receipt(base+'/Runs/f11-beast-play-02/Result.json');
run(['Tools/Phase11/OriginalAttacks/Run.cjs','build','f11-beast-build-02']);
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const files=JSON.parse(fs.readFileSync(base+'/Before/Manifest.json')).concat(['Assets/Game/Scripts/Phase11/Runtime/XalkoraCompletionVerification.cs','Assets/Game/Scripts/Phase11/Tests/EditMode/XalkoraBeastMeleeTests.cs','Assets/Game/Scripts/Phase11/Tests/EditMode/XalkoraBeastMeleeTests.cs.meta']);
fs.writeFileSync(base+'/SourceSnapshot.json',JSON.stringify(files.map(p=>({path:p,sha256:sha(p)})),null,2));
for(const [src,name] of [['RunNative.cjs','Native.cjs'],['RunCampaign.cjs','Campaign.cjs']])
{
 let s=fs.readFileSync('Tools/Phase11/OriginalAttacks/'+src,'utf8').replaceAll('XalkoraOriginalAttacks_20261208','XalkoraBeastMelee_20261208').replaceAll('cumulative-20261208-05','cumulative-20261208-06');
 if(name==='Native.cjs')s=s.replace("'-edrath-xalkora-original-attacks',folder,","'-edrath-xalkora-original-attacks',folder,'-edrath-xalkora-beasts-only',");
 fs.writeFileSync(base+'/'+name,s);
}
run([base+'/Native.cjs','original-native-01']);
// Encode only this run's three reviewed creatures; preserve the earlier ten-creature gallery.
let video=fs.readFileSync('Tools/Phase11/OriginalAttacks/Videos.cjs','utf8').replaceAll('XalkoraOriginalAttacks_20261208','XalkoraBeastMelee_20261208').replace('24 secuencias originales con volúmenes 3D; ocho hojas aisladas nuevas y dos conservadas.','Siete ataques cuerpo a cuerpo, con contactos unidos al atacante. Sprites conservados; sin nuevas láminas.').replace('Ataques propios y recortes de Xal’Kora','Cazador, Quimera y Devorarramas — cuerpo a cuerpo');
fs.writeFileSync(base+'/Videos.cjs',video);run([base+'/Videos.cjs','original-native-01']);
run([base+'/Campaign.cjs','completion-native-beast-01']);
fs.writeFileSync(base+'/VerificationComplete.json',JSON.stringify({success:true,published:false,date:new Date().toISOString()},null,2));
