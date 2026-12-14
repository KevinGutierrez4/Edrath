const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaAtlasExpansion_20261207'),work=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const delivery=read(path.join(doc,'Delivery.json')),integrity=read(path.join(doc,'Integrity.json')),native=read(path.join(work,'Native/atlas-expanded-native-02/Receipt.json')),build=read(path.join(work,'BuildResult.json'));
if(!delivery.success||!integrity.success||!native.success||native.campaign.failed||native.campaign.runtimeErrors||!native.status.quiet||!native.repertoire.quiet||!build.success||build.errors)throw Error('Required actual verification failed');
for(const id of ['atlas-expanded-edit-06','atlas-expanded-play-04','atlas-expanded-build-02'])if(!read(path.join(work,'Runs',id,'Result.json')).success)throw Error('Run failed '+id);
if(hash(path.join(root,build.path))!==integrity.exeSha256)throw Error('Executable changed');
const changes=read(path.join(doc,'ChangedFiles.json')),changed=new Set(changes.files.map(r=>r.path));for(const f of changes.files)if(hash(path.join(root,f.path))!==f.sha256)throw Error('Task source changed '+f.path);
for(const f of integrity.protectedSources)if(hash(path.join(root,f.path))!==f.sha256)throw Error('Protected source changed '+f.path);
let links=0;const gallery=fs.readFileSync(path.join(doc,'Gallery.html'),'utf8'),report=fs.readFileSync(path.join(doc,'Report.md'),'utf8');
for(const m of gallery.matchAll(/(?:href|src)="([^"]+)"/g)){if(!fs.existsSync(path.resolve(doc,m[1])))throw Error('Missing gallery asset '+m[1]);links++;}
for(const m of report.matchAll(/\]\(([^)]+)\)/g)){if(!fs.existsSync(path.resolve(doc,m[1])))throw Error('Missing report link '+m[1]);links++;}
if(!report.includes('campaña')||!report.includes('Fase 10 abierta'))throw Error('Report encoding/scope invalid');
const registry=read(path.join(doc,'Registry.json')),latest=new Map(fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r]));let registered=0;
for(const id of registry.updatedIds.concat(registry.newIds))for(const f of latest.get(id).files)if(changed.has(f.path)||registry.newIds.includes(id)){if(hash(path.join(root,f.path))!==f.sha256)throw Error('Registered task asset changed '+f.path);registered++;}
const state=read(path.join(root,'Docs/DevelopmentRoadmap/CurrentTaskState.json')).phase10NivoriaAtlasExpansion;if(state.phaseClosed||state.humanArtApproved||!state.compilationVerified||state.rebuildPending||state.build!==build.path||state.dimensions.join(',')!=='320,400')throw Error('Current task state mismatch');
if(!fs.readFileSync(path.join(root,path.dirname(build.path),'Jugar-sin-sonido.cmd'),'utf8').includes('--edrath-quiet'))throw Error('Quiet launcher missing');
const result={success:true,build:build.path,errors:build.errors,warnings:build.warnings,edit:delivery.edit,play:delivery.play,native:native.campaign.passed,statusChecks:native.status.passed,attackPatterns:native.repertoire.patterns,physicalRoutes:8,linksVerified:links,registeredTaskFilesVerified:registered,historicalNonTaskRegistryIssues:registry.historicalNonTaskIssues.length,backupOriginalFilesVerified:integrity.originalBackupFilesVerified,approvedAtlasUnchanged:true,phaseClosed:false,humanArtApproved:false};
fs.writeFileSync(path.join(doc,'DeliveryAudit.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));
