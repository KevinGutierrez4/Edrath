// Authored correction coordinates retain the exact raw-generation registration.
// A changed source must be reviewed again; never erase arbitrary small weapon pieces.
const fs=require('fs');
function removeRegisteredWeaponHeadResidues(image,name){
 const report=JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/weapon-head-residue-candidate-01/registration.json'));
 const e=report.entries.find(e=>e.path.endsWith('/'+name+'.png'));if(!e)return 0;
 for(const p of e.removed){const i=((image.h-1-p.y)*image.w+p.x)*4;if(image.rgba.subarray(i,i+4).toString('hex')!==p.rgba)throw Error('Source head residue registration changed '+name+' '+p.x+','+p.y);}
 for(const p of e.removed){const i=((image.h-1-p.y)*image.w+p.x)*4;image.rgba.fill(0,i,i+4);}return e.removed.length;
}
module.exports={removeRegisteredWeaponHeadResidues};
