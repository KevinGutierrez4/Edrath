const fs=require('fs'),crypto=require('crypto'),{spawnSync}=require('child_process');const base='.phase-evidence/XalkoraBeastMelee_20261208';
const env={...process.env,EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_BUILD_FOLDER:'Builds/Windows/edrath-f11-archipelago-cumulative-20261208-06'};
function run(args){const r=spawnSync(process.execPath,args,{env,windowsHide:true,stdio:'inherit'});if(r.status!==0)process.exit(r.status||2);}
run(['Tools/Phase11/OriginalAttacks/Run.cjs','edit','f11-beast-edit-02','XalkoraBeastMeleeTests;XalkoraOriginalAttackTests;RepertoireContractTests;EnemyAbilityTests;XalkoraProgressionTests']);
run(['Tools/Phase11/OriginalAttacks/Run.cjs','play','f11-beast-play-03','XalkoraCreatureTests;EnemyAttackJourneyTests;EnemyAbilityJourneyTests']);
run(['Tools/Phase11/OriginalAttacks/Run.cjs','build','f11-beast-build-04']);
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const files=JSON.parse(fs.readFileSync(base+'/SourceSnapshot-build03.json')).map(f=>f.path).concat(['Assets/Game/Scripts/Phase11/Runtime/XalkoraCast.cs']);
fs.writeFileSync(base+'/SourceSnapshot.json',JSON.stringify(files.map(p=>({path:p,sha256:sha(p)})),null,2));
run([base+'/Native.cjs','original-native-03']);
let video=fs.readFileSync(base+'/Videos.cjs','utf8').replace("base+'/Videos'","base+'/FinalVideos'").replace("base+'/Videos/'","base+'/FinalVideos/'").replace("file:'Videos/'","file:'FinalVideos/'");
fs.writeFileSync(base+'/FinalVideos.cjs',video);fs.copyFileSync(base+'/Videos.json',base+'/Videos-before-direction.json');run([base+'/FinalVideos.cjs','original-native-03']);
// Serial execution: the build has exited before either player, and native capture has
// exited before the cumulative playthrough. Never rebuild while these players are open.
run([base+'/Campaign.cjs','completion-native-beast-02']);
fs.writeFileSync(base+'/FinalVerificationComplete.json',JSON.stringify({success:true,native:'original-native-03',campaign:'completion-native-beast-02',date:new Date().toISOString()},null,2));
