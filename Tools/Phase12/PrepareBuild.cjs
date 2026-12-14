const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'.phase-evidence/IgnarothStart_20261208');
const [editId,playId,suffix,regressionId]=process.argv.slice(2);
if(!/^spatial-edit-\d\d$/.test(editId||'')||!/^spatial-play-\d\d$/.test(playId||'')||!/^\d\d$/.test(suffix||''))throw Error('Verified fresh run IDs required');
if(!/^spatial-regression-\d\d$/.test(regressionId||''))throw Error('Regional regression required');
for(const id of [editId,playId,regressionId]){const r=JSON.parse(fs.readFileSync(path.join(doc,'Runs',id,'Result.json')));if(!r.success||!r.fresh||!r.counts||+r.counts.failed||+r.counts.skipped)throw Error('Verification failed: '+id);}
if(!JSON.parse(fs.readFileSync(path.join(doc,'VisualReview.json'))).readyForBuild)throw Error('Actual camera review required');
const sources=JSON.parse(fs.readFileSync(path.join(doc,'Runs',playId,'SourcesBefore.json')));
for(const s of sources)if(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,s.path))).digest('hex')!==s.sha256)throw Error('Changed after verification: '+s.path);
const outputFolder='Builds/Windows/edrath-f12-ignaroth-start-20261208-'+suffix;if(fs.existsSync(path.join(root,outputFolder)))throw Error('Preserve existing build');
fs.writeFileSync(path.join(doc,'BuildGate.json'),JSON.stringify({success:true,sources,outputFolder,editId,playId,regressionId,scope:'Ignaroth first cumulative exterior. No phase closure or completed dungeon claims. Full historical suite has 41 unresolved failures; see InitialFailures.json/report.'},null,2),{flag:'wx'});
console.log(JSON.stringify({sourceCount:sources.length,outputFolder}));
