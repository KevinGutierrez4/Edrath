// Reviewed projected palms are explicit registration data, never inferred again from a head cut.
const fs=require('fs');
const report='Docs/VisualAuditAndCamera/Evidence/creator-action-palms-candidate-03/registration.json';
const rows=new Map(JSON.parse(fs.readFileSync(report)).entries.map(e=>[e.name,e]));
const restoration=JSON.parse(fs.readFileSync('Docs/VisualAuditAndCamera/Evidence/creator-raised-palm-restoration-candidate-01/registration.json'));
function registeredActionPalms(frame){const row=rows.get(frame.name);if(!row)return frame;const restored=row.path===restoration.path&&row.sha256===restoration.before&&frame.sha256===restoration.after;if(row.path!==frame.path||row.sha256!==frame.sha256&&!restored)throw Error('Action palm source changed: '+frame.name);return{...frame,left:row.next.left,right:row.next.right};}
module.exports={registeredActionPalms};
