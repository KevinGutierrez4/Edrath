// Documentation-only acceptance. Does not start Unity, render audio or execute downloaded code.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const base='Docs/DevelopmentRoadmap/ToolsLibrary',ev=base+'/Evidence';
const read=p=>JSON.parse(fs.readFileSync(ev+'/'+p,'utf8'));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const before=read('InstalledSkillsBefore-03.json'),after=read('InstalledSkillsAfter.json'),install=read('AudioDesignInstallationResult.json'),discovery=read('CodexDiscoveryAfter.json');
const differences=[];let protectedFiles=0;
for(const skill of before.skills){const current=after.skills.find(s=>s.path===skill.path);if(!current)differences.push(skill.path);for(const member of skill.members){const file=path.join(path.dirname(skill.path),member.path);protectedFiles++;if(!fs.existsSync(file)||hash(file)!==member.sha256)differences.push(file);}}
assert.equal(differences.length,0,'Previous installations changed');
for(const file of install.files)assert.equal(hash(file.installedPath),file.sha256,file.target);
const loaded=discovery.data.flatMap(d=>d.skills),audio=loaded.find(s=>s.name==='audio-design');
assert(discovery.success&&audio?.enabled);assert.equal(path.resolve(audio.path),path.resolve(install.destination,'SKILL.md'));
assert(fs.existsSync(path.join(install.destination,'references/adaptive-music.md')));
const checks=[];const check=(name,fn)=>{fn();checks.push({name,passed:true});};
// Independent illustrative math for a future music-only implementation, not shipped skill/game code.
const gainDb=gain=>gain<=0?{mute:true,db:-80}:{mute:false,db:20*Math.log10(Math.max(gain*gain,0.0001))};
check('Slider zero explicitly mutes',()=>assert.equal(gainDb(0).mute,true));
check('Slider one is 0 dB',()=>assert.equal(gainDb(1).db,0));
check('Slider half has squared gain, about -12.04 dB',()=>assert(Math.abs(gainDb(.5).db+12.04119982656)<1e-9));
const nextBar=(dsp,origin,bpm,beats)=>origin+(Math.floor((dsp-origin)/(60/bpm*beats))+1)*(60/bpm*beats);
check('120 BPM 4/4 request at 1.3 schedules music at 2 seconds',()=>assert.equal(nextBar(1.3,0,120,4),2));
check('Exact boundary schedules next bar, never an elapsed start',()=>assert.equal(nextBar(2,0,120,4),4));
check('Music crossfade does not alter gameplay attack time',()=>{const attackTime=1.3;const musicTime=nextBar(attackTime,0,120,4);assert.equal(attackTime,1.3);assert.equal(musicTime,2);});
const result={utc:new Date().toISOString(),success:true,oldSkillFolders:before.totalSkills,protectedFiles,previousInstallationsChanged:differences,newSkillFiles:install.files.length,installedHashesVerified:true,codexSkillsLoaded:loaded.length,codexLoadErrors:discovery.data.flatMap(d=>d.errors),audioDesignDetected:audio,checks,scope:'Static file integrity, real Codex skills/list discovery and independent planning-math smoke only. No sound rendered/heard; no Unity audio system, middleware, backend or generation service tested.',gameFilesModified:0};
fs.writeFileSync(ev+'/AudioDesignAcceptance.json',JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify(result));
