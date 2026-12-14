const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/SectorGround_20261130_01',backup='.phase-backups/SectorGroundBefore_20261130_01';
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
if(fs.existsSync(path.join(root,backup)))throw Error('Preserve backup');
const files=['Assets/Scenes/VeldrathReference.unity','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl'].map(p=>{const d=path.join(root,backup,p);fs.mkdirSync(path.dirname(d),{recursive:true});fs.copyFileSync(path.join(root,p),d,fs.constants.COPYFILE_EXCL);if(hash(p)!==hash(backup+'/'+p))throw Error('Backup mismatch');return{path:p,sha256:hash(p)};});
fs.mkdirSync(path.join(root,doc),{recursive:true});fs.writeFileSync(path.join(root,backup,'Manifest.json'),JSON.stringify({verified:true,files},null,2));
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
fs.writeFileSync(path.join(root,doc,'BeforeSources.json'),JSON.stringify(['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')).map(p=>({path:p,sha256:hash(p)})),null,2));
for(const name of ['Run.cjs','RunPlayer.cjs','Gate.cjs']){let s=fs.readFileSync(path.join(root,'Tools/LandscapeFinish',name),'utf8').replaceAll('Docs/Phase9/LandscapeFinish_20261130_01',doc).replaceAll('Edrath.StudioMap.Editor.LandscapeFinishAuthor.Batch','Edrath.StudioMap.Editor.SectorGroundAuthor.Batch');if(name==='Run.cjs')s=s.replace("['apply','refine','sightlines','river-placement','edit','play','build']","['audit','apply','edit','play','build']");fs.writeFileSync(path.join(root,'Tools/SectorGround',name),s,{flag:'wx'});}
console.log(JSON.stringify({backup,verified:files.length,doc}));
