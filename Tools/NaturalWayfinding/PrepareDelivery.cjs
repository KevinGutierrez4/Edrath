const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),backup='.phase-backups/NaturalWayfindingDeliveryBefore_20261201_01';
assert(!fs.existsSync(path.join(root,backup)));
const files=['Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','ArtDirection/assets.jsonl','Docs/Phase9/PurposefulEncounters_20261201_01/ImplementationReport.md'];
const manifest=files.map(p=>{const dest=path.join(root,backup,p);fs.mkdirSync(path.dirname(dest),{recursive:true});fs.copyFileSync(path.join(root,p),dest,fs.constants.COPYFILE_EXCL);const sha256=hash(dest);assert.equal(sha256,hash(path.join(root,p)));return {path:p,sha256};});
fs.writeFileSync(path.join(root,backup,'Manifest.json'),JSON.stringify({verified:true,files:manifest},null,2),{flag:'wx'});console.log('Delivery metadata backed up: '+manifest.length);
