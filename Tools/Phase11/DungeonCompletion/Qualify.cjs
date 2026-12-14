const {spawn}=require('child_process');
const base='.phase-evidence/XalkoraDungeonCompletion_20261208';
const env={...process.env,EDRATH_F11_ARCHIPELAGO:'1',EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_CAPTURE_ROOT:base+'/PlayCaptures',EDRATH_F11_ITERATE_UNPUBLISHED:'1',EDRATH_F11_BUILD_RESULT:base+'/BuildResult05.json'};
function run(args){return new Promise((resolve,reject)=>{const child=spawn(process.execPath,args,{env,windowsHide:true,stdio:'inherit'});child.on('exit',code=>code===0?resolve():reject(Error('Verification exit '+code)));});}
(async()=>{await run(['Tools/Phase11/Run.cjs','edit','f11-dungeon-edit-02','Xalkora']);await run(['Tools/Phase11/Run.cjs','play','f11-dungeon-play-01','Xalkora']);await run(['Tools/Phase11/Run.cjs','build','f11-dungeon-build-05']);await run(['Tools/Phase11/DungeonCompletion/RunNative.cjs','completion-native-05']);})().catch(e=>{console.error(e.message);process.exitCode=2;});
