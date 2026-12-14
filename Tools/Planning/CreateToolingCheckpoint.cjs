// Fresh bounded checkpoint. Copies project documentation/tools and only the new global skill.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const version=process.argv[2]||'01';if(!/^\d{2}$/.test(version))throw Error('Two-digit checkpoint version required');
const root=fs.realpathSync('.'),base='Docs/DevelopmentRoadmap/ToolsLibrary',backup='.phase-backups/ToolsLibraryClosed_20261108_'+version;
if(fs.existsSync(backup))throw Error('Fresh checkpoint required');
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const scripts=['ResearchToolRepositories','InventoryLocalSkills','ProbeCodexSkills','InstallReviewedAudioSkill','ToolLibraryData','VerifyAudioSkillAcceptance','BuildToolsLibrary','FinalizeToolsLibrary','PolishToolsLibrary','ReviseToolLibraryDocs','ValidateToolsLibrary','CreateToolingCheckpoint'].map(n=>'Tools/Planning/'+n+'.cjs');
function files(p){return fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(p+'/'+e.name):[p+'/'+e.name]);}
const entries=[];
for(const file of ['AGENTS.md',...scripts,...files(base)]){const resolved=fs.realpathSync(file);if(!resolved.startsWith(root+path.sep)||!fs.statSync(resolved).isFile())throw Error('Out of workspace');const bytes=fs.readFileSync(resolved),dest=path.join(backup,file);fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,bytes,{flag:'wx'});if(!fs.readFileSync(dest).equals(bytes))throw Error('Copy failed');entries.push({source:file,backup:dest.replaceAll('\\','/'),sha256:hash(bytes),bytes:bytes.length});}
const install=JSON.parse(fs.readFileSync(base+'/Evidence/AudioDesignInstallationResult.json','utf8'));
if(path.resolve(install.destination)!==path.resolve('C:/Users/Kevin/.agents/skills/audio-design'))throw Error('Unexpected skill');
for(const file of install.files){const bytes=fs.readFileSync(file.installedPath);if(hash(bytes)!==file.sha256)throw Error('Skill changed');const dest=path.join(backup,'GlobalSkillCopy/audio-design',file.target);fs.mkdirSync(path.dirname(dest),{recursive:true});fs.writeFileSync(dest,bytes,{flag:'wx'});if(!fs.readFileSync(dest).equals(bytes))throw Error('Global copy failed');entries.push({source:file.installedPath,backup:dest.replaceAll('\\','/'),sha256:hash(bytes),bytes:bytes.length});}
const manifest={utc:new Date().toISOString(),scope:'Documentation and tooling only; includes 4-file read-only mirror of the single new global skill. No original deleted, moved or overwritten.',entries};
fs.writeFileSync(backup+'/Manifest.json',JSON.stringify(manifest,null,2)+'\n',{flag:'wx'});
const index=version==='01'?'ToolingCheckpoint.json':'ToolingCheckpoint-'+version+'.json';
fs.writeFileSync(base+'/Evidence/'+index,JSON.stringify({utc:new Date().toISOString(),success:true,backup,manifest:backup+'/Manifest.json',files:entries.length,hashesVerified:entries.length,finalEvidenceManifest:backup+'/FinalEvidenceManifest.json',note:'LibraryValidation and this checkpoint index are produced after the main copy and mirrored in FinalEvidenceManifest; previous checkpoints remain intact.'},null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({backup,files:entries.length,verified:true}));
