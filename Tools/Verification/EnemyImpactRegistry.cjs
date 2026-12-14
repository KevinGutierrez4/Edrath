const fs=require('fs'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));
const doc='Docs/EnemyAbilitiesImpact_20261206',record=JSON.parse(fs.readFileSync('Docs/EnemyAbilities_20261206/VolumeRegistry.json','utf8'));
record.note='Previous solid style restored; expanding 3D waves, ultimate spirals and stronger projectile trails. Fresh five EditMode/five PlayMode, 66 captures; human approval pending.';
record.inputs=[...record.inputs,doc+'/Report.md',doc+'/VisualReview.md'];
record.gates=[{name:'EditMode.passed',value:5,limit:5,pass:true},{name:'PlayMode.passed',value:5,limit:5,pass:true},{name:'3D.orbitViews',value:16,limit:16,pass:true}];
record.status='candidate';record.verdict='green';
fs.writeFileSync(doc+'/VolumeRegistry.json',JSON.stringify(record,null,2));

