const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaEntranceExpansion_20261207');
const read=p=>JSON.parse(fs.readFileSync(path.join(doc,p),'utf8'));
if(!read('Pipeline05.json').success)throw Error('Pipeline incomplete');
const native=read('Native/expansion-native-02/Receipt.json'),build=read('BuildResult03.json'),integrity=read('DeliverySources.json'),registry=read('RegistryVerification.json');
if(!native.success||!native.campaign.completed||native.campaign.failed||native.campaign.runtimeErrors||!native.status.quiet||!native.repertoire.quiet||!build.success||!registry.success||!integrity.backupVerified)throw Error('Delivery receipt failed');
for(const name of ['expansion-edit-04','expansion-play-04','expansion-build-04'])if(!read('Runs/'+name+'/Result.json').success)throw Error('Failed final run '+name);
const gallery=fs.readFileSync(path.join(doc,'Gallery.html'),'utf8'),report=fs.readFileSync(path.join(doc,'Report.md'),'utf8');let links=0;
for(const match of gallery.matchAll(/(?:href|src)="([^"]+)"/g)){if(!fs.existsSync(path.resolve(doc,match[1])))throw Error('Missing gallery link '+match[1]);links++;}
for(const match of report.matchAll(/\]\(([^)]+)\)/g)){if(!fs.existsSync(path.resolve(doc,match[1])))throw Error('Missing report link '+match[1]);links++;}
if(!report.includes('campaña')||report.includes('campaÃ±a'))throw Error('Invalid UTF8 report');
const state=JSON.parse(fs.readFileSync(path.join(root,'Docs/DevelopmentRoadmap/CurrentTaskState.json'),'utf8')).phase10NivoriaEntranceExpansion;
if(state.phaseClosed||state.humanArtApproved||state.build!==build.path||!state.build.includes('edrath-f10-entrance-expansion-20261207-03'))throw Error('Task state mismatch');
if(!fs.readFileSync(path.join(root,path.dirname(build.path),'Jugar-sin-sonido.cmd'),'utf8').includes('--edrath-quiet'))throw Error('Quiet launcher missing');
const latest=new Map(fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r]));let hashes=0;
for(const id of registry.ids)for(const file of latest.get(id).files){if(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,file.path))).digest('hex')!==file.sha256)throw Error('Asset changed '+file.path);hashes++;}
const result={success:true,utc:new Date().toISOString(),build:build.path,buildErrors:build.errors,buildWarnings:build.warnings,edit:read('Runs/expansion-edit-04/Result.json').counts,play:read('Runs/expansion-play-04/Result.json').counts,nativeCampaign:native.campaign.passed,statusChecks:native.status.passed,attackPatterns:native.repertoire.patterns,linksVerified:links,registeredFilesVerified:hashes,backupFilesVerified:integrity.backupFiles,humanArtApproved:false,phaseClosed:false};
fs.writeFileSync(path.join(doc,'DeliveryAudit.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));
