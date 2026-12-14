const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaEntranceExpansion_20261207');
const read=p=>JSON.parse(fs.readFileSync(path.join(doc,p),'utf8').replace(/^\uFEFF/,''));
const pending=read('PendingDeliveryStatus.json'),native=read('Native/expansion-native-candidate-02/Receipt.json'),build=read('CandidateArtifact.json'),integrity=read('DeliverySources.json'),registry=read('RegistryVerification.json');
if(!pending.implementationIntegrated||!pending.rebuildPending||pending.compilationVerified||!native.success||native.campaign.failed||native.campaign.runtimeErrors||!native.status.quiet||!native.repertoire.quiet||!integrity.backupVerified||!registry.success)throw Error('Pending delivery scope mismatch');
for(const run of ['expansion-edit-04','expansion-play-04'])if(!read('Runs/'+run+'/Result.json').success)throw Error('Failed final test '+run);
let links=0;const gallery=fs.readFileSync(path.join(doc,'Gallery.html'),'utf8'),report=fs.readFileSync(path.join(doc,'Report.md'),'utf8');
for(const m of gallery.matchAll(/(?:href|src)="([^"]+)"/g)){if(!fs.existsSync(path.resolve(doc,m[1])))throw Error('Missing gallery link '+m[1]);links++;}
for(const m of report.matchAll(/\]\(([^)]+)\)/g)){if(!fs.existsSync(path.resolve(doc,m[1])))throw Error('Missing report link '+m[1]);links++;}
if(!report.includes('campaña')||!report.includes('certificación pendiente'))throw Error('Report missing explicit scope');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
if(hash(path.join(root,build.path))!==build.exeSha256||hash(path.join(root,build.path))!==integrity.exeSha256)throw Error('Candidate executable changed');
const latest=new Map(fs.readFileSync(path.join(root,'ArtDirection/assets.jsonl'),'utf8').trim().split(/\r?\n/).map(JSON.parse).map(r=>[r.id,r]));let hashes=0;
for(const id of registry.ids)for(const f of latest.get(id).files){if(hash(path.join(root,f.path))!==f.sha256)throw Error('Registered asset changed '+f.path);hashes++;}
const state=JSON.parse(fs.readFileSync(path.join(root,'Docs/DevelopmentRoadmap/CurrentTaskState.json'),'utf8')).phase10NivoriaEntranceExpansion;
if(state.phaseClosed||state.humanArtApproved||state.compilationVerified||!state.rebuildPending||state.build!==build.path)throw Error('Task state mismatch');
if(!fs.readFileSync(path.join(root,path.dirname(build.path),'Jugar-sin-sonido.cmd'),'utf8').includes('--edrath-quiet'))throw Error('Quiet launcher missing');
const result={success:true,scope:'Integrated implementation and verified candidate executable; clean rebuild explicitly pending while another instance needs Unity',edit:51,play:3,native:native.campaign.passed,statusChecks:native.status.passed,attackPatterns:native.repertoire.patterns,linksVerified:links,registeredFilesVerified:hashes,backupFilesVerified:integrity.backupFiles,compilationVerified:false,phaseClosed:false,humanArtApproved:false,build:build.path};
fs.writeFileSync(path.join(doc,'DeliveryAudit.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));
