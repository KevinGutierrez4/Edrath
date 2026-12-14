const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaRemainingInteriors_20261208'),[editId,playId,suffix]=process.argv.slice(2);
if(!/^identity-edit-\d\d$/.test(editId||'')||!/^identity-play-\d\d$/.test(playId||'')||!/^\d\d$/.test(suffix||''))throw Error('Verified IDs and fresh suffix required');
for(const id of [editId,playId]){const r=JSON.parse(fs.readFileSync(path.join(doc,'Runs',id,'Result.json'),'utf8'));if(!r.success||!r.fresh||!r.counts||+r.counts.failed||+r.counts.skipped)throw Error('Fresh verification missing '+id);}
if(!JSON.parse(fs.readFileSync(path.join(doc,'VisualReview.json'),'utf8')).readyForBuild)throw Error('Actual capture review required');
const sources=JSON.parse(fs.readFileSync(path.join(doc,'Runs',playId,'SourcesBefore.json'),'utf8')).filter(s=>!s.path.startsWith('Assets/Game/Scripts/Phase11/'));
for(const s of sources)if(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,s.path))).digest('hex')!==s.sha256)throw Error('Source changed after verification '+s.path);
const outputFolder='Builds/Windows/edrath-f10-identity-climate-cumulative-20261208-'+suffix;if(fs.existsSync(path.join(root,outputFolder)))throw Error('Preserve previous build');
fs.writeFileSync(path.join(doc,'BuildGate.json'),JSON.stringify({success:true,sources,outputFolder,editId,playId,scope:'Current Nivoria/shared sources. Concurrent Phase11 retained, not certified.'},null,2),{flag:'wx'});console.log(JSON.stringify({success:true,sourceCount:sources.length,outputFolder}));
