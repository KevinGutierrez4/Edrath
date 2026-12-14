// Public, read-only GitHub research. Downloads are staged as inert evidence, never executed.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const root=path.resolve(__dirname,'../..');process.chdir(root);
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh evidence directory required.');
fs.mkdirSync(out,{recursive:true});
const repositories=['Unity-Technologies/skills','gamedev-skills/awesome-gamedev-agent-skills','poorvith-mp/skills-gamedev','openai/skills'];
const stages={
 'gamedev-skills/awesome-gamedev-agent-skills':['skills/disciplines/audio-design/','skills/disciplines/shader-programming/','skills/disciplines/level-design/','skills/disciplines/ai-behavior-trees-utility-ai/'],
 'poorvith-mp/skills-gamedev':['skills/game-audio/','skills/unity-shaders/','skills/narrative-design/','skills/blender-modeling/'],
 'Unity-Technologies/skills':[], 'openai/skills':[]
};
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
async function get(url,json=true){const response=await fetch(url,{headers:{'User-Agent':'Edrath-ReadOnly-Tooling-Audit','Accept':'application/vnd.github+json'},signal:AbortSignal.timeout(45000)});if(!response.ok)throw Error(response.status+' '+url);return json?response.json():Buffer.from(await response.arrayBuffer());}
async function main(){const results=[];
 for(const repo of repositories){const record={repo,source:'https://github.com/'+repo,utc:new Date().toISOString()};
  try{
   const api='https://api.github.com/repos/'+repo,info=await get(api),commit=await get(api+'/commits/'+info.default_branch),tree=await get(api+'/git/trees/'+commit.sha+'?recursive=1');
   if(tree.truncated)throw Error('Repository tree truncated; cannot claim complete inventory.');
   record.commit=commit.sha;record.commitDate=commit.commit.committer.date;record.defaultBranch=info.default_branch;record.pushedAt=info.pushed_at;record.updatedAt=info.updated_at;record.archived=info.archived;record.stars=info.stargazers_count;record.forks=info.forks_count;record.openIssues=info.open_issues_count;record.license=info.license;record.skillPaths=tree.tree.filter(e=>e.type==='blob'&&/(^|\/)SKILL\.md$/i.test(e.path)).map(e=>({path:e.path,gitBlob:e.sha,bytes:e.size}));
   const directory=path.resolve(out,repo.replaceAll('/','__'));fs.mkdirSync(directory,{recursive:true});
   const selected=tree.tree.filter(e=>e.type==='blob'&&(stages[repo].some(p=>e.path.startsWith(p))||/^(LICENSE(?:\.md|\.txt)?|NOTICE|README\.md)$/i.test(e.path)));
   record.staged=[];
   for(const entry of selected){if(entry.path.split('/').some(p=>p==='..'||p==='.')||path.isAbsolute(entry.path))throw Error('Unsafe repository path.');if(entry.size>1500000)throw Error('Unexpected oversized candidate: '+entry.path);
    const url='https://raw.githubusercontent.com/'+repo+'/'+commit.sha+'/'+entry.path,bytes=await get(url,false),target=path.resolve(directory,entry.path);if(!target.startsWith(directory+path.sep))throw Error('Target escaped staging directory.');
    fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});record.staged.push({path:entry.path,file:target.replaceAll('\\','/'),source:url,bytes:bytes.length,sha256:sha(bytes)});
   }
   record.success=true;
  }catch(error){record.success=false;record.error=String(error);}
  results.push(record);fs.writeFileSync(path.join(out,'repositories.json'),JSON.stringify({utc:new Date().toISOString(),method:'Public GET only, pinned commits, no tokens, no installation or script execution.',repositories:results},null,2)+'\n');console.log(JSON.stringify({repo,success:record.success,commit:record.commit,skillPaths:record.skillPaths?.length,staged:record.staged?.length,error:record.error}));
 }
 if(results.some(r=>!r.success))process.exitCode=1;
}
main().catch(e=>{console.error(String(e));process.exitCode=1;});
