// Remove auth values from this task's own Unity logs. XML and verdicts remain untouched.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/ExteriorDetail_20261206_01');
const walk=p=>fs.readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(p,e.name)):[path.join(p,e.name)]);
const digest=s=>crypto.createHash('sha256').update(s).digest('hex');const changed=[];
for(const dir of ['Processes','Runs','PlayerCheck','PlayerCheckFinal','PlayerCheckRelease','PlayerCheckDelivery'])for(const p of (fs.existsSync(path.join(doc,dir))?walk(path.join(doc,dir)):[]).filter(p=>/(?:Editor|Player)\.log$|Cli\.(stdout|stderr)\.txt$/.test(p)))
{
 const old=fs.readFileSync(p,'utf8');let count=0;const redact=(_,prefix)=>{count++;return prefix+'[REDACTED]';};
 let s=old.replace(/((?:--?)(?:hub[-_]?)?(?:access|auth|session)[-_]?token["']?\s+(?:["']?))[^\s"']+/gi,redact)
 .replace(/((?:access_token|refresh_token|authorization)\s*[=:]\s*(?:Bearer\s+)?)[^\s,;"']+/gi,redact)
 .replace(/\beyJ[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}\b/g,()=>{count++;return '[REDACTED-JWT]';});
 if(s!==old){fs.writeFileSync(p,s);changed.push({path:path.relative(root,p).replaceAll('\\','/'),redactions:count,beforeSha256:digest(old),afterSha256:digest(s)});}
}
fs.writeFileSync(path.join(doc,'LogSanitization.json'),JSON.stringify({utc:new Date().toISOString(),scope:'Own Unity and CLI logs only; NUnit XML and receipts retained unchanged',changed},null,2));console.log(JSON.stringify({logsSanitized:changed.length,redactions:changed.reduce((n,r)=>n+r.redactions,0)}));
