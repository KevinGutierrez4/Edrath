const fs=require('fs'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));
const f='Assets/Game/Scripts/Phase11/Runtime/XalkoraMapArt.cs',backup='Docs/Phase11/Before/VisualRefinement05/XalkoraMapArt.cs';if(fs.existsSync(backup))throw Error('Backup exists');fs.mkdirSync(path.dirname(backup),{recursive:true});fs.copyFileSync(f,backup);let s=fs.readFileSync(f,'utf8');
s=s.replace('Fit("RootLow",foot+new Vector3(1,0,0),Range(.35f,.7f),Range(0,360));','// Native RootLow has an unsuitable upright silhouette; authored trunk roots replace it.');
s=s.replace('Fit("RootLow",p+Vector3.right*4,.8f,Range(0,360));','Canopy(p+Vector3.right*4,16,1.3f,.3f,leaf);');
s=s.replace('Fit("RootLow",p,1.5f,Range(0,360));','Canopy(p,18,1.8f,.4f,leaf);');
s=s.replace('Mathf.Cos(angle)*width,height*Mathf.Sin(angle),Mathf.Sin(p*9+root)*.25f+(root-2)*.22f','Mathf.Cos(angle)*(width+Mathf.Sin(p*7+root)*.24f),height*Mathf.Sin(angle)+Mathf.Sin(p*13+root)*.18f,Mathf.Sin(p*9+root)*.42f+(root-2)*.3f');
fs.writeFileSync(f,s);console.log('Unsuitable upright root decoration removed; passage silhouette cleared.');
