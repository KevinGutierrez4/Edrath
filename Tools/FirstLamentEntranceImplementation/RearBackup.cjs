const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),backup='.phase-backups/FirstLamentEntranceRearBefore_20261129_01',doc='Docs/Phase9/FirstLamentEntranceRear_20261129_01';
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
function files(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(p+'/'+e.name):[p+'/'+e.name]);}
if(fs.existsSync(path.join(root,backup)))throw Error('Preserve backup');
const important=[...files('Assets/Game/Art/Phase9FirstLamentEntrance_v002'),'Assets/Scenes/VeldrathFirstLament.unity','Assets/Game/Scripts/Editor/FirstLamentEntranceLiveBridge.cs','Assets/Tools/StudioMapIntegration/Tests/EditMode/FirstLamentEntranceTests.cs','Assets/Game/Scripts/Phase7/Tests/PlayMode/FirstLamentEntranceJourney.cs','Tools/FirstLamentEntranceImplementation/Live.cjs','Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl'];
const manifest=important.map(p=>{const target=path.join(root,backup,p);fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.join(root,p),target,fs.constants.COPYFILE_EXCL);if(hash(p)!==hash(backup+'/'+p))throw Error('Backup mismatch '+p);return{path:p,sha256:hash(p)};});
fs.mkdirSync(path.join(root,doc),{recursive:true});fs.writeFileSync(path.join(root,backup,'Manifest.json'),JSON.stringify({utc:new Date().toISOString(),verified:true,files:manifest},null,2));
fs.writeFileSync(path.join(root,doc,'BeforeSources.json'),JSON.stringify([...files('Assets'),...files('Packages'),...files('ProjectSettings')].map(p=>({path:p,sha256:hash(p)})),null,2),{flag:'wx'});
console.log(JSON.stringify({backup,verifiedFiles:manifest.length,doc}));
