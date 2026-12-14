const fs=require('node:fs'),path=require('node:path');
process.chdir(path.resolve(__dirname,'../..'));
const [action,id,filter]=process.argv.slice(2),doc='Docs/Phase9/DungeonInteriors_20261203_01',remote='Docs/Phase9/FirstLamentEntranceImplementation_20261129_02/Processes/';
if(!/^[\w-]+$/.test(id||''))throw Error('Explicit fresh id');
const own=`${doc}/Runs/${id}`;
if(action==='start'){
 const queue='Temp/FirstLamentEntranceImplementationRequest.json';if(fs.existsSync(queue))throw Error('Existing queue');
 fs.mkdirSync(own,{recursive:false});
 for(const name of fs.readdirSync('ProjectSettings')){const p='ProjectSettings/'+name;if(fs.statSync(p).isFile()){fs.mkdirSync(own+'/Before/ProjectSettings',{recursive:true});fs.copyFileSync(p,own+'/Before/'+p);}}
 fs.writeFileSync(own+'/Launch.json',JSON.stringify({id,filter,startedUtc:new Date().toISOString(),method:'Existing fixed local TestRunnerApi bridge; no Pipeline package installation'},null,2));
 fs.writeFileSync(queue,JSON.stringify({id,action:process.argv[5]||'play',filter}));console.log({queued:id});
}else if(action==='collect'){
 const result=JSON.parse(fs.readFileSync(remote+id+'/LiveResult.json'));
 fs.copyFileSync(remote+id+'/LiveResult.json',own+'/LiveResult.json');
 if(fs.existsSync(remote+id+'/results.xml'))fs.copyFileSync(remote+id+'/results.xml',own+'/results.xml');
 const changed=[],restored=[];
 for(const name of fs.readdirSync(own+'/Before/ProjectSettings')){const file='ProjectSettings/'+name,before=fs.readFileSync(own+'/Before/'+file),after=fs.readFileSync(file);if(before.equals(after))continue;
  const old=before.toString(),current=after.toString(),m=old.match(/  runInBackground: [01]/);if(m&&current.replace(/  runInBackground: [01]/,m[0])===old){fs.writeFileSync(file,before);restored.push(file+': runInBackground only');}else changed.push(file);
 }
 fs.writeFileSync(own+'/SettingsComparison.json',JSON.stringify({restored,unexpected:changed},null,2));console.log({result,restored,unexpected:changed});
}else throw Error('start or collect');
