const fs=require('fs'),crypto=require('crypto'),{spawnSync}=require('child_process');const base='.phase-evidence/XalkoraBeastMelee_20261208',build='Builds/Windows/edrath-f11-archipelago-cumulative-20261208-06';
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const dll=build+'/Edrath_Data/Managed/Edrath.Enemies.dll',before=sha(dll);
function run(args){const r=spawnSync(process.execPath,args,{env:{...process.env,EDRATH_F11_RUN_ROOT:base+'/Runs',EDRATH_F11_BUILD_RESULT:base+'/BuildResult.json',EDRATH_F11_BUILD_FOLDER:build},windowsHide:true,stdio:'inherit'});if(r.status!==0)process.exit(r.status||2);}
run(['Tools/Phase11/OriginalAttacks/Run.cjs','build','f11-beast-build-03']);
const previous=JSON.parse(fs.readFileSync(base+'/SourceSnapshot-build02.json')),changed=previous.filter(f=>sha(f.path)!==f.sha256).map(f=>f.path);
if(changed.length!==1||!changed[0].endsWith('/XalkoraOriginalAttackReview.cs')||sha(dll)!==before)throw Error('Only editorial QA is allowed to differ');
fs.writeFileSync(base+'/EditorialOnlyDelta.json',JSON.stringify({success:true,changed,enemyLibraryUnchanged:true,beforeEnemyDll:before,afterEnemyDll:sha(dll),campaignBuild:'02',finalBuild:'03'},null,2));
fs.writeFileSync(base+'/SourceSnapshot.json',JSON.stringify(previous.map(f=>({path:f.path,sha256:sha(f.path)})),null,2));
run([base+'/Native.cjs','original-native-02']);
let video=fs.readFileSync(base+'/Videos.cjs','utf8').replace("base+'/Videos'","base+'/FacingVideos'").replace("base+'/Videos/'","base+'/FacingVideos/'").replace("file:'Videos/'","file:'FacingVideos/'");
fs.writeFileSync(base+'/FacingVideos.cjs',video);fs.copyFileSync(base+'/Videos.json',base+'/Videos-before-facing.json');run([base+'/FacingVideos.cjs','original-native-02']);
fs.writeFileSync(base+'/EditorialVerificationComplete.json',JSON.stringify({success:true,native:'original-native-02',date:new Date().toISOString()},null,2));
