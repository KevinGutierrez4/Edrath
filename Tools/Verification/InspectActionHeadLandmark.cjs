const fs=require('fs'),{decode}=require('../Art/BuildPixelMotionAssets.cjs'),{registerActionHead}=require('../Art/ActionHeadPixels.cjs');
const data=JSON.parse(fs.readFileSync('Assets/Game/Art/ModularAppearance_v001/parts.json'));
const current=data.sources.find(s=>s.name==='Dodge_FrontLeft_6'),source={...current,...current.actionHeadRegistrationOriginal},donor=data.sources.find(s=>s.name==='Idle_FrontLeft_0');
const report=registerActionHead(decode('.phase-backups/VisualAuditActionHeads_20261105_01/'+source.path),source,decode(donor.path),donor);
console.log(JSON.stringify({sourceHead:source.head,sourceCut:source.cut,scalp:report.detectedScalp,face:report.faceRegion,donorHead:donor.head,donorCut:donor.cut}));
