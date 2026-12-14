const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-work/NivoriaAtlasExpansion_20261207'),[editId,playId,suffix]=process.argv.slice(2);
if(!/^atlas-expanded-edit-\d\d$/.test(editId||'')||!/^atlas-expanded-play-\d\d$/.test(playId||'')||!/^\d\d$/.test(suffix||''))throw Error('Explicit verified run IDs and fresh output required');
for(const id of [editId,playId]){const r=JSON.parse(fs.readFileSync(path.join(doc,'Runs',id,'Result.json'),'utf8'));if(!r.success||!r.fresh||!r.counts||+r.counts.failed||+r.counts.skipped)throw Error('Real verification missing '+id);}
const visual=JSON.parse(fs.readFileSync(path.join(doc,'VisualReview.json'),'utf8'));if(!visual.readyForBuild)throw Error('Read real captures before building');
const sources=JSON.parse(fs.readFileSync(path.join(doc,'Runs',playId,'SourcesBefore.json'),'utf8')).filter(r=>!r.path.startsWith('Assets/Game/Scripts/Phase11/'));
for(const row of sources)if(crypto.createHash('sha256').update(fs.readFileSync(path.join(root,row.path))).digest('hex')!==row.sha256)throw Error('Source changed since PlayMode '+row.path);
const outputFolder='Builds/Windows/edrath-f10-atlas-expanded-cumulative-20261207-'+suffix;if(fs.existsSync(path.join(root,outputFolder)))throw Error('Preserve previous output');
fs.writeFileSync(path.join(doc,'BuildGate.json'),JSON.stringify({success:true,sources,outputFolder,editId,playId,scope:'Nivoria and shared atlas; concurrent F11 source retained but not certified'},null,2),{flag:'wx'});console.log(JSON.stringify({sourceGate:true,sources:sources.length,outputFolder}));
