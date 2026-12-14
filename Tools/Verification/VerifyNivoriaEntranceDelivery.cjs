const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'Docs/Phase10/EntrancesImplementation_20261207'),read=p=>JSON.parse(fs.readFileSync(path.join(doc,p),'utf8'));
const pipeline=read('FinalPipeline.json');if(!pipeline.success)throw Error('Pipeline not complete');
const native=read('Native/entrances-native-04/Receipt.json'),build=read('BuildResult.json'),backup=read('BackupVerification.json'),registry=read('ArtRegistryVerification.json');
if(!native.success||!native.campaign.completed||native.campaign.failed||native.campaign.runtimeErrors||!native.status.quiet||!native.repertoire.quiet||!build.success||!registry.success||!backup.verified)throw Error('Delivery receipt not approved');
for(const name of ['entrances-edit-10','entrances-play-08','entrances-play-15','entrances-build-04'])if(!read('Runs/'+name+'/Result.json').success)throw Error('Required run failed: '+name);
const html=fs.readFileSync(path.join(doc,'Gallery.html'),'utf8'),report=fs.readFileSync(path.join(doc,'Report.md'),'utf8');let links=0;
for(const match of html.matchAll(/(?:href|src)="([^"]+)"/g)){if(!fs.existsSync(path.resolve(doc,match[1])))throw Error('Missing gallery link: '+match[1]);links++;}
for(const match of report.matchAll(/\]\(([^)]+)\)/g)){if(!fs.existsSync(path.resolve(doc,match[1])))throw Error('Missing report link: '+match[1]);links++;}
if(report.includes('campaÃ±a')||!report.includes('campaña'))throw Error('UTF8 prose corrupted');
const state=JSON.parse(fs.readFileSync(path.join(root,'Docs/DevelopmentRoadmap/CurrentTaskState.json'),'utf8')).phase10NivoriaEntrancesTask;
if(state.phaseClosed||state.humanArtApproved||state.build!==build.path||!state.build.includes('20261207-04'))throw Error('Task state does not match final pending-human delivery');
const launcher=path.join(root,path.dirname(build.path),'Jugar-sin-sonido.cmd');if(!fs.readFileSync(launcher,'utf8').includes('--edrath-quiet'))throw Error('Quiet launcher missing');
const ledger=fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse),latest=new Map(ledger.map(r=>[r.id,r]));let hashes=0;
for(const id of ['nivoria/entrance-model-sheet-20261207-v001','nivoria/entrance-model-batch-20261207-v001','nivoria/entrance-runtime-kit-20261207-v001','nivoria/entrance-runtime-review-20261207-v001','nivoria/entrance-surface-atlas-20261207-v001'])for(const f of latest.get(id).files){if(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,f.path))).digest('hex')!==f.sha256)throw Error('Changed registered asset: '+f.path);hashes++;}
const result={success:true,utc:new Date().toISOString(),build:build.path,buildErrors:build.errors,buildWarnings:build.warnings,edit:49,broadPlayBeforeHeroModels:30,finalAffectedPlay:3,nativeCampaign:native.campaign.passed,statusChecks:native.status.passed,attackPatterns:native.repertoire.patterns,linksVerified:links,registeredFilesVerified:hashes,backupFilesVerified:backup.files.length,humanArtApproved:false,phaseClosed:false};
fs.writeFileSync(path.join(doc,'DeliveryAudit.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));
