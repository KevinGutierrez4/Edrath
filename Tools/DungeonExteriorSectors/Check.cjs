const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonExteriorSectors_20261129_01',id=process.argv[2];if(!/^[\w-]+$/.test(id||''))throw Error('Fresh report id required');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const before=JSON.parse(fs.readFileSync(path.join(root,doc,'BeforeSources.json'))),known=new Set(before.map(v=>v.path)),modified=[],missing=[];
for(const v of before){if(!fs.existsSync(path.join(root,v.path)))missing.push(v.path);else if(sha(v.path)!==v.sha256)modified.push(v.path);}
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const added=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!known.has(p));
const allowed=new Set(['Assets/Scenes/VeldrathReference.unity','Assets/Game/Scripts/Phase7/Runtime/FirstLamentExteriorAcceptance.cs']);
const unexpected=modified.filter(p=>!allowed.has(p));const records=new Map(fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(l=>{const r=JSON.parse(l);return[r.id,r];}));
let checked=0;const assetProblems=[];for(const [key,r]of records)if(key.startsWith('phase9/exterior-kits/')||key.startsWith('phase9/exterior-sectors/'))for(const f of r.files){checked++;if(!fs.existsSync(path.join(root,f.path))||sha(f.path)!==f.sha256)assetProblems.push(f.path);}
const backupPath='.phase-backups/DungeonExteriorSectorsBefore_20261129_01',backup=JSON.parse(fs.readFileSync(path.join(root,backupPath,'Manifest.json')));const extra=JSON.parse(fs.readFileSync(path.join(root,backupPath,'SupplementalManifest.json')));const backupProblems=[...backup.files,...extra.files].filter(f=>sha(backupPath+'/'+f.path)!==f.sha256).map(f=>f.path);
const ledgerBefore=fs.readFileSync(path.join(root,backupPath,'ArtDirection/assets.jsonl')),ledgerNow=fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl')),ledgerAppendOnly=ledgerNow.subarray(0,ledgerBefore.length).equals(ledgerBefore);
const output={utc:new Date().toISOString(),success:!missing.length&&!unexpected.length&&!assetProblems.length&&!backupProblems.length&&ledgerAppendOnly,modified,added,missing,unexpected,registryFilesChecked:checked,assetProblems,backupProblems,ledgerAppendOnly};const file=path.join(root,doc,id+'.json');fs.writeFileSync(file,JSON.stringify(output,null,2),{flag:'wx'});console.log(JSON.stringify(output));process.exitCode=output.success?0:2;
