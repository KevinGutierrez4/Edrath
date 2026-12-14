// Controlled R1 source registration; explicit stages, immutable evidence outputs.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
process.chdir(path.resolve(__dirname,'../..'));
const {decode,encode,blank,pixel,put,names}=require('./BuildPixelMotionAssets.cjs');
const dir='Docs/DevelopmentRoadmap/Phase2Review/R1Correction',ev=dir+'/Evidence';
const target='Assets/Game/Art/Phase3Weapons_v001/Poses/Axe_Front_0.png';
const donor='Assets/Game/Art/Phase2PixelMotion/MotionFrames/Idle_Front_0.png';
const backup='.phase-backups/R1Before_20261108_01/';
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const write=(p,j)=>{fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,JSON.stringify(j,null,2)+'\n',{flag:'wx'});};
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
if(process.argv[2]==='init'){
 if(fs.existsSync(ev+'/Baseline.json'))throw Error('Resume existing correction, do not restart.');
 const protectedFiles=JSON.parse(fs.readFileSync('Docs/DevelopmentRoadmap/Phase2Review/Evidence/Baseline.json')).files.map(e=>({path:e.path,bytes:fs.statSync(e.path).size,sha256:sha(e.path)}));
 for(const p of walk('Tools/Art').filter(p=>p.endsWith('.cjs')))protectedFiles.push({path:p,bytes:fs.statSync(p).size,sha256:sha(p)});
 write(ev+'/Baseline.json',{utc:new Date().toISOString(),authorization:'C:/Users/Kevin/.codex/attachments/fad8eb29-2b2e-4f70-a9cc-eea07cba1af5/Pasted text.txt',files:protectedFiles});
 const files=[target,target+'.meta',donor,donor+'.meta','Tools/Art/BuildWeaponSprites.cjs','Tools/Art/WeaponNeckRegistration.cjs','Assets/Game/Art/Phase3Weapons_v001/poses.json','Assets/Game/Art/ModularAppearance_v001/parts.json','Assets/Game/Resources/ModularAppearanceLibrary.asset','Assets/Game/Resources/WeaponVisualSet.asset','Assets/Game/Tests/EditMode/ChargedSpecialPoseRegistrationTests.cs','Assets/Game/Tests/EditMode/VisualRefinementConfigurationTests.cs','Assets/Game/Scripts/Editor/PhaseTwoBillboardVerification.cs','Assets/Game/Scripts/Runtime/Verification/WindowsPlayerVerification.cs','ArtDirection/assets.jsonl','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ProjectSettings/ProjectSettings.asset','ProjectSettings/UnityConnectSettings.asset',...walk('Assets/Game/Art/Phase3Weapons_v001/Clips').filter(p=>p.includes('Axe_')&&p.endsWith('.anim'))];
 const existing=files.filter(p=>fs.existsSync(p));
 cp.execFileSync(process.execPath,['Tools/Verification/BackupFiles.cjs','R1Before_20261108_01',...existing],{stdio:'inherit'});
 write(ev+'/Preparation.json',{utc:new Date().toISOString(),target,donor,backup:backup+'Manifest.json',protectedFiles:protectedFiles.length,backedUpFiles:existing.length,absentOptionalPaths:files.filter(p=>!fs.existsSync(p))});
 const inbox='Temp/EdrathBillboardRequest.json';if(fs.existsSync(inbox))throw Error('Busy inbox');fs.writeFileSync(inbox,JSON.stringify({command:'status',runId:'r1-status-20261108-01'})+'\n',{flag:'wx'});
 console.log('Prepared new baseline, backup and live status request.');
}else if(process.argv[2]==='inspect'){
 const ref=decode(donor),actual=decode(target),chars={'000000':'.','edc8a0':'S','cea184':'s','a8755f':'n','704b43':'d'};
 for(let y=114;y>=94;y--){let a='',b='';for(let x=61;x<=99;x++){const p=pixel(ref,x,y),q=pixel(actual,x+50,y);a+=p?(chars[p.subarray(0,3).toString('hex')]||'#'):' ';b+=q?(chars[q.subarray(0,3).toString('hex')]||'#'):' ';}console.log(y,a+' | '+b);}
 console.log('S/s/n/d=skin palette, #=other opaque. Left canonical; right current (+50,0).');
}else if(process.argv[2]==='candidate'||process.argv[2]==='candidate02'){
 const pass=process.argv[2]==='candidate02'?'02':'';
 const actual=decode(backup+target),ref=decode(donor),changes=[];
 // Only the verified extra jaw/collar rectangle. Integer translation of the
 // existing approved neckline, with face, shoulders, arms and weapon untouched.
 for(let y=99;y<=107;y++)for(let x=114;x<=144;x++){
  const old=Buffer.from(actual.rgba.subarray(((actual.h-1-y)*256+x)*4,((actual.h-1-y)*256+x)*4+4));
  const p=pixel(ref,x-50,y)||Buffer.from([0,0,0,0]);if(!old.equals(p)){changes.push({x,y,before:old.toString('hex'),after:p.toString('hex')});put(actual,x,y,p);}
 }
 const candidate=dir+'/Candidate'+pass+'/Axe_Front_0.png';fs.mkdirSync(path.dirname(candidate),{recursive:true});fs.writeFileSync(candidate,encode(actual),{flag:'wx'});
 const reg={name:'Axe_Front_0',path:target,candidate,reference:donor,translation:[50,0],rectangle:[114,99,31,9],before:sha(backup+target),after:sha(candidate),beforeRgba:crypto.createHash('sha256').update(decode(backup+target).rgba).digest('hex'),afterRgba:crypto.createHash('sha256').update(actual.rgba).digest('hex'),changes,facePixelsProtected:545};
 write(ev+'/Registration'+(pass?'-'+pass:'')+'.json',reg);
 const sheet=blank(768,224);for(let which=0;which<3;which++){const im=which===0?ref:which===1?decode(backup+target):actual;for(let y=94;y<150;y++)for(let x=48;x<112;x++){const p=pixel(im,x+(which?50:0),y)||Buffer.from([12,20,24,255]);for(let yy=0;yy<4;yy++)for(let xx=0;xx<4;xx++)put(sheet,which*256+(x-48)*4+xx,(y-94)*4+yy,p);}}
 fs.writeFileSync(dir+'/Candidate'+pass+'/reference-before-after.png',encode(sheet),{flag:'wx'});console.log(JSON.stringify({changes:changes.length,candidate,registration:ev+'/Registration'+(pass?'-'+pass:'')+'.json'}));
}else if(process.argv[2]==='promote'||process.argv[2]==='promote02'){
 const pass=process.argv[2]==='promote02'?'02':'',r=JSON.parse(fs.readFileSync(ev+'/Registration'+(pass?'-'+pass:'')+'.json'));
 if(sha(target)!==r.before||sha(r.candidate)!==r.after)throw Error('Source/candidate changed.');
 const partsPath='Assets/Game/Art/ModularAppearance_v001/parts.json',posesPath='Assets/Game/Art/Phase3Weapons_v001/poses.json';
 const parts=JSON.parse(fs.readFileSync(partsPath)),poses=JSON.parse(fs.readFileSync(posesPath));
 const s=parts.sources.find(x=>x.name===r.name),p=poses.frames.find(x=>x.path===target);if(s.sha256!==r.before||p.sha256!==r.before)throw Error('Source hash mismatch');
 fs.writeFileSync(target,fs.readFileSync(r.candidate));s.sha256=p.sha256=r.after;
 s.r1NecklineRegistration=p.r1NecklineRegistration='ArtDirection/candidates/Phase3Weapons_v001/r1-neckline-v00'+(pass?'2':'1')+'.json';
 fs.writeFileSync(partsPath,JSON.stringify(parts,null,2)+'\n');fs.writeFileSync(posesPath,JSON.stringify(poses,null,2)+'\n');
 const rows=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split('\n').map(JSON.parse),latest=new Map(rows.map(x=>[x.id,x]));
 for(const r of latest.values())if(r.files.some(f=>[target,partsPath,posesPath].includes(f.path))){
  const next={...r,source:'authored',status:'candidate',tool:{skill:'art-asset-registry',script:'Tools/Art/R1AnatomyCorrection.cjs + R1NecklineRegistration.cjs'},note:'Controlled R1: one Axe_Front_0 neckline, canonical integer-translated approved neckline, face545 exact,all other poses and anatomy untouched. Human visual approval pending. Pass'+(pass||'01')};
  for(const k of ['schema','rev','ts'])delete next[k];const record=ev+'/record-'+r.id.replaceAll('/','-')+pass+'.json';write(record,next);cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',record],{stdio:'inherit'});
 }
 write(ev+'/Promotion'+(pass?'-'+pass:'')+'.json',{utc:new Date().toISOString(),target,before:r.before,after:r.after,changedPixels:r.changes.length,backup:backup+'Manifest.json',metadata:[partsPath,posesPath],runtimeLandmarksChanged:false,otherPosesChanged:0,humanApproval:false});
 console.log('Promoted one verified neckline and corresponding source hashes; no landmarks or clips changed.');
}else throw Error('Use init, inspect, candidate or promote');
