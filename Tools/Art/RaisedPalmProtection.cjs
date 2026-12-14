const fs=require('fs');
const report=JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/creator-raised-palm-restoration-candidate-01/registration.json'));
function raisedPalmProtection(name){return name===report.name?report.restored:[];}
module.exports={raisedPalmProtection};
