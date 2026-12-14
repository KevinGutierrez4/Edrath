// Read-only portable audit of recorded ownership, current bytes and lineage.
// This does not confer human artistic approval or implement the Python orphan scanner.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const out=process.argv[2];if(!out||fs.existsSync(out))throw Error('Fresh evidence path required.');
const lines=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split('\n').filter(Boolean),rows=lines.map(JSON.parse),latest=new Map(),owners=new Map(),errors=[];
for(const [i,r]of rows.entries()){
 const old=latest.get(r.id);if(r.schema!==1||r.rev!==(old?old.rev+1:1))errors.push({line:i+1,id:r.id,problem:'schema/revision'});
 for(const id of r.parent||[])if(!latest.has(id))errors.push({line:i+1,id:r.id,parent:id,problem:'parent not recorded before child'});
 latest.set(r.id,r);
}
const checked=[];for(const [id,r]of latest)for(const f of r.files){
 if(owners.has(f.path)&&owners.get(f.path)!==id)errors.push({path:f.path,problem:'multiple owners'});owners.set(f.path,id);
 const safe=!path.isAbsolute(f.path)&&!f.path.split(/[\\/]/).includes('..');if(!safe||!fs.existsSync(f.path)){errors.push({path:f.path,id,problem:'invalid/missing file'});continue;}
 const bytes=fs.readFileSync(f.path),sha=crypto.createHash('sha256').update(bytes).digest('hex');if(sha!==f.sha256.toLowerCase())errors.push({path:f.path,id,problem:'current bytes differ from recorded revision',expected:f.sha256,actual:sha});
 checked.push({path:f.path,id,rev:r.rev,status:r.status,sha256:sha,bytes:bytes.length});
}
const result={utc:new Date().toISOString(),scope:'Current recorded asset bytes, unique ownership, monotonically appended revisions, prior parents. No approval granted; not an orphan scan.',records:rows.length,assets:latest.size,files:checked.length,errors,checked,success:errors.length===0};
fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({...result,checked:checked.length}));process.exitCode=result.success?0:1;
