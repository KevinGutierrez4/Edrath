// Compare the fixed raised-hand inspection pose used by attack and charge.
const fs=require('fs'),crypto=require('crypto');
const {decode}=require('../Art/BuildPixelMotionAssets.cjs');
const [folder,out]=process.argv.slice(2);if(!folder||!out||fs.existsSync(out))throw Error('Capture folder and fresh report required.');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),rows=[];
for(const weapon of ['Staff','Axe','Rapier','Bow'])for(let direction=0;direction<8;direction++){
 const attack=folder+'/Action-'+weapon+'-'+direction+'-mode3.png',charge=folder+'/Action-'+weapon+'-'+direction+'-mode5.png';
 const a=fs.readFileSync(attack),b=fs.readFileSync(charge),pa=decode(attack),pb=decode(charge);let differences=0;
 if(pa.w!==1920||pa.h!==1080||pb.w!==1920||pb.h!==1080)throw Error('Observed GameView dimensions required.');
 // Full UI has intentionally different animation labels. Compare only the portrait,
 // with the same native, unscaled crop as ReviewCreatorAttachments.
 for(let y=0;y<520;y++)for(let x=1220;x<1600;x++){const i=(y*pa.w+x)*4;for(let c=0;c<4;c++)if(pa.rgba[i+c]!==pb.rgba[i+c]){differences++;break;}}
 rows.push({weapon,direction,attack,charge,attackHash:sha(a),chargeHash:sha(b),wholeUiIdentical:a.equals(b),portraitDifferences:differences,identical:differences===0});
}
const report={utc:new Date().toISOString(),crop:[1220,0,380,520],method:'Native decoded RGBA portrait pixels; animation labels excluded.',rows,success:rows.every(r=>r.identical)};fs.writeFileSync(out,JSON.stringify(report,null,2)+'\n',{flag:'wx'});
console.log(JSON.stringify({pairs:rows.length,identical:rows.filter(r=>r.identical).length,success:report.success}));if(!report.success)process.exitCode=1;
