const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const root='ArtDirection/candidates/CharacterMotionPolish_v005',rows=JSON.parse(fs.readFileSync('ArtDirection/candidates/CharacterLocomotion_v004_MouseReview/Registration.json')).entries;
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
for(const row of rows)assert.equal(sha(row.target),row.sha256,'Approved source frame changed');
const events=[];for(const gait of ['Walk','Run'])for(let d=0;d<8;d++)for(const arm of ['left','right']){
 const cycle=rows.filter(r=>r.gait===gait&&r.direction===d).sort((a,b)=>a.frame-b.frame);
 const sides=cycle.map(r=>{const x=r.neck[0]-r.waist[0],y=r.neck[1]-r.waist[1],n=Math.hypot(x,y);return (r[arm][0]-r.neck[0])*y/n-(r[arm][1]-r.neck[1])*x/n>=0?1:-1;});
 for(let i=0;i<8;i++)if(sides[i]!==sides[(i+7)%8])events.push({gait,direction:d,arm,frame:i});
}
const evidence='ArtDirection/review/CharacterMotionPolish_v005',dirs=fs.readdirSync(evidence),before=dirs.filter(x=>x.startsWith('before-')).sort().at(-1),after=dirs.filter(x=>x.startsWith('after-')).sort().at(-1);
const changed=[];for(const name of fs.readdirSync(evidence+'/'+before).filter(n=>n.endsWith('.png'))){if(sha(evidence+'/'+before+'/'+name)!==sha(evidence+'/'+after+'/'+name))changed.push(name);}
const result={utc:new Date().toISOString(),sourceTexturesVerified:128,oldHandSideCrossings:events.length,events,before:evidence+'/'+before,after:evidence+'/'+after,changedContactSheets:changed.length,contactSheets:64,changed,scope:'Source silhouettes unchanged; actual cosmetic output compared by SHA. Crossings describe the previous heuristic, not an artistic pass/fail.'};
fs.mkdirSync(root,{recursive:true});fs.writeFileSync(root+'/StaticReview.json',JSON.stringify(result,null,2));console.log(JSON.stringify({sourceTexturesVerified:128,oldHandSideCrossings:events.length,changedContactSheets:changed.length,before,after}));
