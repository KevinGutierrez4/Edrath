const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/GroveGround_20261205_01',backup='.phase-backups/GroveGround_20261205_01';
if(fs.existsSync(path.join(root,backup,'Manifest.json')))throw Error('Existing recovery point must be preserved');
const files=['Assets/Scenes/VeldrathWhisperGrove.unity','Assets/Tools/StudioMapIntegration/Tests/EditMode/DungeonCompositionEditTests.cs','Assets/Tools/StudioMapIntegration/Tests/EditMode/LivingDungeonEditTests.cs','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md'];
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
fs.mkdirSync(path.join(root,doc),{recursive:true});fs.mkdirSync(path.join(root,backup),{recursive:true});
const rows=files.map(p=>{const target=path.join(root,backup,p);fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.join(root,p),target,fs.constants.COPYFILE_EXCL);return {path:p,backup:backup+'/'+p,sha256:hash(p)};});
fs.writeFileSync(path.join(root,backup,'Manifest.json'),JSON.stringify({utc:new Date().toISOString(),authority:'Kevin: implement the six approved Grove ground/support recommendations',files:rows},null,2));
const protectedPaths=['Assets/Scenes/VeldrathReference.unity','Assets/Scenes/VeldrathFirstLament.unity','Assets/Scenes/VeldrathBlackPollen.unity','Assets/Scenes/VeldrathSanctuary.unity','Assets/Game/Scripts/Runtime/Player/CharacterMotor3D.cs','Assets/Game/Scripts/Runtime/ArtTests/PixelMotionAvatar.cs','Assets/Game/Scripts/Runtime/Weapons/WeaponCombat.cs','Assets/Game/Data/Player/ProtagonistMovement.asset','Packages/manifest.json','ProjectSettings/ProjectVersion.txt','Docs/DevelopmentRoadmap/DefinitiveMasterChecklist.md','Docs/VisualAuditAndCamera/GDD_v3_FULL_readonly.txt'];
fs.writeFileSync(path.join(root,doc,'Protected.json'),JSON.stringify(protectedPaths.map(p=>({path:p,sha256:hash(p)})),null,2));
for(const [src,dest] of [['Tools/Verification/RunCompositionTests.cjs','Tools/Verification/RunGroveGroundTests.cjs'],['Tools/DungeonInteriorPolish/RunComposition.cjs','Tools/DungeonInteriorPolish/RunGroveGround.cjs']]){
 let s=fs.readFileSync(path.join(root,src),'utf8').replaceAll('Docs/Phase9/DungeonComposition_20261205_01',doc);
 if(dest.endsWith('RunGroveGround.cjs'))s=s.replace('Edrath.StudioMap.Editor.DungeonCompositionAuthor.RunBatch','Edrath.StudioMap.Editor.GroveGroundAuthor.RunBatch').replace("['pilot','apply','refine','finish','seal','materials','clearance','audit','edit','play']","['apply','audit']");
 fs.writeFileSync(path.join(root,dest),s);
}
console.log(JSON.stringify({backup:rows.length,protected:protectedPaths.length,doc}));
