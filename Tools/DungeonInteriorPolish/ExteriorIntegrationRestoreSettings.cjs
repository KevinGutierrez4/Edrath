const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/ExteriorIntegration_20261206_01';
const build=JSON.parse(fs.readFileSync(path.join(root,doc,'BuildResult.json'),'utf8'));
const id=path.basename(path.dirname(build.path)),p='ProjectSettings/UnityConnectSettings.asset';
const old=fs.readFileSync(path.join(root,doc,'Processes',id,'Before',p)),current=fs.readFileSync(path.join(root,p));
const digest=b=>crypto.createHash('sha256').update(b).digest('hex');let restored=false;
if(!old.equals(current)){
 const expected=old.toString('utf8'),actual=current.toString('utf8'),m=expected.match(/^  m_Enabled: [01]\r?$/m);
 if(!m||actual.replace(/^  m_Enabled: [01]\r?$/m,m[0])!==expected)throw Error('Unexpected settings difference; preserve concurrent edits');
 if(!fs.readFileSync(path.join(root,p)).equals(current))throw Error('Concurrent settings edit');
 fs.writeFileSync(path.join(root,p),old);restored=true;
}
fs.writeFileSync(path.join(root,doc,'IncidentalSettingsRestoration.json'),JSON.stringify({utc:new Date().toISOString(),path:p,restored,scope:'Exact restoration only when sole diff is incidental Unity build cloud m_Enabled',beforeSha256:digest(old),observedAfterBuildSha256:digest(current),finalSha256:digest(fs.readFileSync(path.join(root,p)))},null,2));
console.log(JSON.stringify({restored,path:p}));
