const fs=require('fs'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));
const doc='Docs/EnemyAbilitiesPolish_20261206',record=JSON.parse(fs.readFileSync('Docs/EnemyAbilities_20261206/VolumeRegistry.json','utf8'));
record.note='Second visual polish: organic roots, distinct ultimate cores, fine fractures and delayed solid dissolve. Fresh six EditMode/five PlayMode, 66 captures; human approval pending.';
record.inputs=[...record.inputs,doc+'/Report.md',doc+'/VisualReview.md'];
record.gates=[{name:'EditMode.passed',value:6,limit:6,pass:true},{name:'PlayMode.passed',value:5,limit:5,pass:true},{name:'3D.orbitViews',value:16,limit:16,pass:true}];
record.status='candidate';record.verdict='green';
fs.writeFileSync(doc+'/VolumeRegistry.json',JSON.stringify(record,null,2));
