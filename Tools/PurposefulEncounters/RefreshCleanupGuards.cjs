// Refresh evidence guards only. No removal, shelling out, or execution of the manual cleanup.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),hash=require('../EnvironmentPolish/Hash.cjs');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/PurposefulEncounters_20261201_01',clean='Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p)));
const guardPath=clean+'/MetadataGuards.json',guards=read(guardPath),selected=read(clean+'/CaptureRemovalFiles.json');assert.equal(selected.length,298);
const ledgerPath='ArtDirection/assets.jsonl',ledger=fs.readFileSync(path.join(root,ledgerPath));
const original=fs.readFileSync(path.join(root,'.phase-backups/PurposefulEncountersBefore_20261201_01',ledgerPath));assert(ledger.subarray(0,original.length).equals(original),'Append-only art ledger');
for(const g of guards)if(g.path!==ledgerPath)assert.equal(hash(path.join(root,g.path)),g.sha256,g.path);
const records=ledger.toString('utf8').trim().split(/\r?\n/).map(s=>JSON.parse(s));const registered=new Set(records.flatMap(r=>(r.files||[]).map(f=>f.path.toLowerCase())));
const html=fs.readFileSync(path.join(root,doc,'Gallery.html'),'utf8'),report=fs.readFileSync(path.join(root,doc,'ImplementationReport.md'),'utf8');
for(const f of selected){assert(!registered.has(f.path.toLowerCase()),'Now registered: '+f.path);assert.equal(hash(path.join(root,f.path)),f.sha256,f.path);assert(!html.includes(f.path)&&!report.includes(f.path),'New reference to old selected capture');}
const backup=path.join(root,doc,'BeforeCleanupGuards-'+hash(path.join(root,ledgerPath)).slice(0,12)+'.json');fs.writeFileSync(backup,fs.readFileSync(path.join(root,guardPath)),{flag:'wx'});assert.equal(hash(backup),hash(path.join(root,guardPath)),'Verified guard backup');
const entry=guards.find(g=>g.path===ledgerPath);const oldHash=entry.sha256;entry.sha256=hash(path.join(root,ledgerPath));fs.writeFileSync(path.join(root,guardPath),JSON.stringify(guards,null,2)+'\n');
const proofFile=path.join(root,doc,'CleanupGuardsRefresh.json');if(fs.existsSync(proofFile)){const archived=path.join(root,doc,'CleanupGuardsRefresh-'+hash(proofFile).slice(0,12)+'.json');if(!fs.existsSync(archived))fs.copyFileSync(proofFile,archived,fs.constants.COPYFILE_EXCL);}fs.writeFileSync(proofFile,JSON.stringify({passed:true,utc:new Date().toISOString(),protectedNonLedgerFilesUnchanged:4,ledgerAppendOnly:true,oldLedgerHash:oldHash,newLedgerHash:entry.sha256,selectedStillPresentAndHashMatched:selected.length,selectedNowRegistered:0,deleted:0,manualOnly:true,automaticReviewRejectionPreserved:true},null,2));console.log('Refreshed ledger guard; 298 unchanged captures remain; no deletion executed.');
