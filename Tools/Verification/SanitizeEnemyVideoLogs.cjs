const fs=require('fs'),path=require('path'),crypto=require('crypto');process.chdir(path.resolve(__dirname,'../..'));const doc='Docs/EnemyAbilitiesImpact_20261206/Videos';
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(p,e.name)):[path.join(p,e.name)]);const changes=[];
for(const p of walk(doc+'/Runs').filter(p=>/Editor\.log$|Native\.(stdout|stderr)\.txt$/.test(p)))
{
 const old=fs.readFileSync(p,'utf8');let count=0;
 const text=old.replace(/((?:--?)(?:hub[-_]?)?(?:access|auth|session)[-_]?token["']?\s+["']?)[^\s"']+/gi,(_,prefix)=>{count++;return prefix+'[REDACTED]';}).replace(/((?:access_token|refresh_token|authorization)\s*[=:]\s*(?:Bearer\s+)?)[^\s,;"']+/gi,(_,prefix)=>{count++;return prefix+'[REDACTED]';}).replace(/\beyJ[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}\b/g,()=>{count++;return '[REDACTED-JWT]';});
 if(old!==text){fs.writeFileSync(p,text);changes.push({path:p,redactions:count,beforeSha256:crypto.createHash('sha256').update(old).digest('hex'),afterSha256:crypto.createHash('sha256').update(text).digest('hex')});}
}
fs.writeFileSync(doc+'/LogSanitization.json',JSON.stringify({utc:new Date().toISOString(),scope:'Own logs only, not XML or original shared evidence',changes},null,2));console.log(JSON.stringify({sanitized:changes.length}));



