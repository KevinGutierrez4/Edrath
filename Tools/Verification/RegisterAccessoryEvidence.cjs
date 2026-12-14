const fs=require('fs'),cp=require('child_process');
const folders=['before-review-20261107-02-matte','after-review-20261107-01-matte'];
for(let n=0;n<folders.length;n++){
 const folder='Docs/Verification/Accessories/'+folders[n],files=fs.readdirSync(folder).filter(p=>p.endsWith('.png')||p==='index.json');if(files.length!==17)throw Error('Complete sixteen-sheet review required');
 const out=folder+'/ledger-record.json';if(fs.existsSync(out))throw Error('Already recorded');
 const record={id:'accessories/'+(n?'after':'before')+'-review-20261107-01',kind:'qa-sheet',source:'authored',status:'diagnostic',parent:['assets/game/art/modularappearance-v001/hair/1-front'],tool:{skill:'art-asset-registry',script:'Tools/Verification/ReviewAccessoryCaptures.cjs'},params:{method:'Exact captured texels, nearest3x, alpha0 on opaque matte. Originals retained. No source artwork altered; no human approval.'},files:files.map(p=>({path:folder+'/'+p,role:'evidence'}))};
 fs.writeFileSync(out,JSON.stringify(record,null,2)+'\n',{flag:'wx'});const r=cp.spawnSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',out],{stdio:'inherit'});if(r.status!==0)throw Error('Registry rejected evidence');
}
