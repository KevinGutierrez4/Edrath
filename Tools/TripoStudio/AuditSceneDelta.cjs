const fs=require('node:fs');
const doc='Docs/Phase9/TripoMapIntegration_20261125_01';
function blocks(s){return new Map(s.replace(/\r\n/g,'\n').split(/^--- /m).slice(1).map(body=>{const m=body.match(/^!u!(\d+) &([^ \n]+)/);return [m[2],{type:+m[1],body}];}));}
function modifications(body){return new Map([...body.matchAll(/    - target: ([^\n]+)\n      propertyPath: ([^\n]+)\n      value:([^\n]*)\n      objectReference: ([^\n]+)/g)].map(m=>[m[1]+'|'+m[2],{property:m[2],value:m[3].trim(),object:m[4]}]));}
const old=blocks(fs.readFileSync('.phase-backups/Phase9StudioMapBefore_20261125_01/Assets/Scenes/VeldrathReference.unity','utf8')),now=blocks(fs.readFileSync('Assets/Scenes/VeldrathReference.unity','utf8'));
const changes=[],missing=[],unexpected=[];
for(const [id,a] of old){const b=now.get(id);if(!b){missing.push(id);continue;}if(a.body===b.body)continue;let kind='',detail=[];
 if(a.type===1001){const aa=modifications(a.body),bb=modifications(b.body);for(const key of new Set([...aa.keys(),...bb.keys()])){const x=aa.get(key),y=bb.get(key);if(JSON.stringify(x)===JSON.stringify(y))continue;if(y?.property==='m_Enabled'&&y.value==='0')detail.push({key,before:x??null,after:y});else unexpected.push({id,type:a.type,key,before:x??null,after:y??null});}kind=detail.length?'Disabled previous presentation overrides':'Prefab serialization order only';}
 else if([23,65].includes(a.type)&&a.body.replace(/m_Enabled: 1/g,'m_Enabled: 0')===b.body)kind=a.type===23?'Previous renderer disabled':'Replaced relief box disabled';
 else if(a.type===114){const x=a.body.split('\n'),y=b.body.split('\n'),removed=x.filter(s=>!y.includes(s)),added=y.filter(s=>!x.includes(s));if([...removed,...added].every(s=>s.includes('m_NavMeshData:')))kind='New proxy-only navigation reference';else unexpected.push({id,type:a.type,removed,added});}
 else if(a.type===4){const strip=s=>s.replace(/  m_Children:[\s\S]*?  m_Father:/,'  m_Father:');if(strip(a.body)===strip(b.body))kind='New environment child under existing geometry';else unexpected.push({id,type:a.type});}
 else unexpected.push({id,type:a.type});changes.push({id,type:a.type,kind,detail});
}
const result={utc:new Date().toISOString(),scope:'Semantic comparison of saved cumulative scene with backed-up baseline; prefab override order is ignored, values are checked.',originalBlocks:old.size,currentBlocks:now.size,missing,unexpected,cameraComponentsChanged:changes.filter(c=>[20,81,104].includes(c.type)),changes,passed:missing.length===0&&unexpected.length===0};
fs.writeFileSync(doc+'/SceneDeltaAuditFinal.json',JSON.stringify(result,null,2));console.log(JSON.stringify({passed:result.passed,originalBlocks:old.size,currentBlocks:now.size,missing,unexpected,cameraChanges:result.cameraComponentsChanged}));if(!result.passed)process.exitCode=2;
