// Existing official Codex OAuth transport. Studio only; no credential extraction.
const fs=require('node:fs'),path=require('node:path'),{spawn,spawnSync}=require('node:child_process'),readline=require('node:readline'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonAssetBatch_20261204',action=process.argv[2];
const allowed=new Set(['tripo_export_model','tripo_get_model_export','tripo_create_image_upload_grant','tripo_split_image','tripo_get_image_task','tripo_get_image_asset','tripo_image_to_model','tripo_get_model_task','tripo_get_model_asset','tripo_get_model_task_by_idempotency_key','tripo_get_image_task_by_idempotency_key']);
const bin='C:/Program Files/WindowsApps/OpenAI.Codex_26.1123.13983.0_x64__2p2nqsd0c76g0/app/resources/codex.exe';
const child=spawn(bin,['app-server','--stdio'],{cwd:root,windowsHide:true,stdio:['pipe','pipe','pipe']});let sequence=0;const waiting=new Map();child.stderr.on('data',()=>{});
readline.createInterface({input:child.stdout}).on('line',line=>{let m;try{m=JSON.parse(line)}catch{return}if(waiting.has(m.id)){const q=waiting.get(m.id);waiting.delete(m.id);m.error?q.reject(Error(JSON.stringify(m.error))):q.resolve(m.result)}});
function rpc(method,params){return new Promise((resolve,reject)=>{const id=++sequence;waiting.set(id,{resolve,reject});child.stdin.write(JSON.stringify({id,method,params})+'\n')})}
function unpack(r){if(r.structuredContent)return {error:!!r.isError,data:r.structuredContent};for(const c of r.content||[])if(c.type==='text'){try{return{error:!!r.isError,data:JSON.parse(c.text)}}catch{}}return {error:!!r.isError,data:r}}
function clean(v){if(Array.isArray(v))return v.map(clean);if(v&&typeof v==='object')return Object.fromEntries(Object.entries(v).filter(([k])=>!/url|headers|token|secret|cookie|authorization/i.test(k)).map(([k,x])=>[k,clean(x)]));if(typeof v==='string')return v.replace(/https?:\/\/[^\s"<>]+/g,'[URL omitted]');return v}
function inside(p){const f=path.resolve(root,p);if(!f.startsWith(root+path.sep))throw Error('Project-local paths only');return f}
function save(p,v){const f=inside(p);fs.mkdirSync(path.dirname(f),{recursive:true});fs.writeFileSync(f,JSON.stringify(v,null,2),{flag:'wx'})}
(async()=>{
 await rpc('initialize',{clientInfo:{name:'edrath-approved-dungeon-batch',version:'1'},capabilities:{experimentalApi:true}});child.stdin.write(JSON.stringify({method:'initialized'})+'\n');
 const start=await rpc('thread/start',{cwd:root,ephemeral:true,approvalPolicy:'never'}),threadId=start.thread.id;
 let inventory,server;const readyDeadline=Date.now()+65000;
 do{inventory=await rpc('mcpServerStatus/list',{threadId});server=inventory.data.find(s=>s.name==='tripo-studio');if(server?.runtimeStatus!=='starting')break;await new Promise(r=>setTimeout(r,1500));}while(Date.now()<readyDeadline);
 if(!server||server.runtimeStatus!=='connected')throw Error('Studio connection not available: '+JSON.stringify(clean(server?{status:server.runtimeStatus,error:server.error}:inventory.data.map(s=>({name:s.name,status:s.runtimeStatus})))));
 async function call(tool,input){if(!allowed.has(tool)||!server.tools[tool])throw Error('Unsupported scoped Studio tool: '+tool);const schema=server.tools[tool].inputSchema;for(const key of schema.required||[])if(!(key in input))throw Error('Missing '+key);for(const key of Object.keys(input))if(!schema.properties[key])throw Error('Unknown '+key);return unpack(await rpc('mcpServer/tool/call',{threadId,server:'tripo-studio',tool,arguments:input}))}
 if(action==='schema'){const rows=[...allowed].filter(n=>server.tools[n]).map(n=>({name:n,description:server.tools[n].description,input:server.tools[n].inputSchema}));save(doc+'/StudioSchema.json',{utc:new Date().toISOString(),server:'tripo-studio',connected:true,tools:rows});console.log(JSON.stringify({connected:true,tools:rows}));}
 else if(action==='export-fbx'){
  const items=JSON.parse(fs.readFileSync(inside('Docs/Phase9/DungeonLivingInteriors_20261204_01/SourceModels.json')));
  for(const item of items){
   const base='ArtDirection/derived/3d/DungeonLiving_v001/'+item.id,opFile=base+'/ExportOperation.json';let task,op;
   if(fs.existsSync(inside(opFile))){op=JSON.parse(fs.readFileSync(inside(opFile)));if(!op.task)throw Error('Export acceptance unresolved; recover original key '+op.idempotency_key);task=op.task;}
   else{
    const asset=await call('tripo_get_model_asset',{model_id:item.model_id});if(asset.error)throw Error(JSON.stringify(clean(asset)));if(!/\.glb(?:\?|$)/i.test(asset.data.model.model_url||''))throw Error('Unexpected native source format');
    const key='edrath-living-fbx-20261204-'+item.id.toLowerCase(),args={source_model_id:item.model_id,format:'fbx',fbx_preset:'blender',texture_packaging:'embedded',texture_size:2048,pack_uv:false,name:item.id,idempotency_key:key};
    op={utc:new Date().toISOString(),creation_tool:'tripo_export_model',idempotency_key:key,arguments:args};save(opFile,op);let r;
    try{r=await call('tripo_export_model',args)}catch(e){const rec=await call('tripo_get_model_task_by_idempotency_key',{creation_tool:'tripo_export_model',idempotency_key:key});throw Error('Export transport uncertainty; original lookup '+JSON.stringify(clean(rec)));}
    if(r.error){fs.writeFileSync(inside(base+'/ExportRejection.json'),JSON.stringify(clean(r),null,2));if((r.data.error||r.data).action==='recover_task'){const rec=await call('tripo_get_model_task_by_idempotency_key',{creation_tool:'tripo_export_model',idempotency_key:key});throw Error('Export rejected; original state '+JSON.stringify(clean(rec)));}throw Error('Export rejected '+JSON.stringify(clean(r)));}task=r.data.task;op.task=clean(task);fs.writeFileSync(inside(opFile),JSON.stringify(op,null,2));
   }
   console.log(JSON.stringify({asset:item.id,stage:'fbx-export',task_id:task.task_id,status:task.status}));const deadline=Date.now()+600000;
   while(task.status!=='success'){
    if(['fail','expire','cancel','admitting'].includes(task.status)||Date.now()>deadline)throw Error('Export unresolved '+JSON.stringify(clean(task)));
    await new Promise(r=>setTimeout(r,10000));const r=await call('tripo_get_model_task',{task_id:task.task_id});if(r.error)throw Error(JSON.stringify(clean(r)));task=r.data.task;op.task=clean(task);fs.writeFileSync(inside(opFile),JSON.stringify(op,null,2));
   }
   const out=base+'/'+item.id+'.fbx';if(!fs.existsSync(inside(out))){const result=await call('tripo_get_model_export',{export_id:task.export_id});if(result.error)throw Error(JSON.stringify(clean(result)));const info=result.data.export;if(!info?.download_url?.startsWith('https://'))throw Error('Export download unavailable');const response=await fetch(info.download_url,{redirect:'manual'});if(!response.ok)throw Error('Export download HTTP '+response.status);const bytes=Buffer.from(await response.arrayBuffer());if(!bytes.toString('ascii',0,20).startsWith('Kaydara FBX Binary'))throw Error('Invalid binary FBX');fs.writeFileSync(inside(out),bytes,{flag:'wx'});save(base+'/ExportResult.json',{utc:new Date().toISOString(),id:item.id,model_id:item.model_id,task_id:task.task_id,export_id:task.export_id,file:out,bytes:bytes.length,sha256:crypto.createHash('sha256').update(bytes).digest('hex'),scope:'Format conversion only; original GLB preserved, no new model generation'});}
   console.log(JSON.stringify({asset:item.id,status:'fbx-downloaded',file:out}));
  }
 }
 else if(action==='generate-batch'){
  const manifest=JSON.parse(fs.readFileSync(inside(process.argv[3]||doc+'/ModelBatchManifest.json'),'utf8'));
  const sha=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
  function update(file,value){const f=inside(file);fs.mkdirSync(path.dirname(f),{recursive:true});fs.writeFileSync(f+'.tmp',JSON.stringify(value,null,2));fs.renameSync(f+'.tmp',f)}
  async function deliver(url){if(!url?.startsWith('https://'))throw Error('HTTPS delivery required');const response=await fetch(url,{redirect:'manual'});if(!response.ok)throw Error('Download HTTP '+response.status);return Buffer.from(await response.arrayBuffer())}
  function inspect(bytes){if(bytes.toString('ascii',0,4)!=='glTF'||bytes.readUInt32LE(4)!==2||bytes.readUInt32LE(8)!==bytes.length)throw Error('Invalid complete GLB');const data=JSON.parse(bytes.toString('utf8',20,20+bytes.readUInt32LE(12)).trim());let triangles=0,primitives=0,uv=true;for(const mesh of data.meshes||[])for(const p of mesh.primitives||[]){primitives++;if((p.mode??4)!==4)throw Error('Nontriangle primitive');const count=data.accessors[p.indices??p.attributes.POSITION].count;triangles+=count/3;uv&&=p.attributes.TEXCOORD_0!==undefined;}return{triangles,primitives,uv,materials:(data.materials||[]).length,images:(data.images||[]).length,textures:(data.textures||[]).length,extensionsRequired:data.extensionsRequired||[],extensionsUsed:data.extensionsUsed||[]}}
  for(const item of manifest.items){
   const base='ArtDirection/raw/3d/DungeonInteriors_20261204_v001/'+item.id,opFile=base+'/Operation.json';let op,task;
   if(fs.existsSync(inside(opFile))){
    op=JSON.parse(fs.readFileSync(inside(opFile)));task=op.task;
    if(!task){const r=await call('tripo_get_model_task_by_idempotency_key',{creation_tool:op.creation_tool,idempotency_key:op.idempotency_key});if(r.error||!r.data.found||r.data.admission_unconfirmed)throw Error('Original acceptance/charge unresolved: '+JSON.stringify(clean(r)));task=r.data.task;}
   }else{
    const bytes=fs.readFileSync(inside(item.reference));const g=await call('tripo_create_image_upload_grant',{content_type:'image/png',size_bytes:bytes.length});if(g.error)throw Error(JSON.stringify(clean(g)));const grant=g.data.upload_grant;
    if(!grant?.upload_url?.startsWith('https://'))throw Error('Missing HTTPS upload');const upload=await fetch(grant.upload_url,{method:'PUT',headers:grant.required_headers,body:bytes,redirect:'manual'});if(!upload.ok)throw Error('Upload HTTP '+upload.status);
    const key='edrath-dungeon18-20261204-'+item.id+'-v001';op={utc:new Date().toISOString(),creation_tool:'tripo_image_to_model',idempotency_key:key,reference:item.reference,referenceSha256:sha(bytes),parameters:{family:item.family||'smart_mesh',model_version:item.model_version||'Nexus-v1.0-20260214',texture:true,pbr:true,texture_quality:'standard',delight:true,quad:false,face_limit:item.faces}};save(opFile,op);
    console.log(JSON.stringify({asset:item.id,name:item.name,stage:'submitting',faceTarget:item.faces}));
    let r;try{r=await call(op.creation_tool,{...op.parameters,image_key:grant.object_key,idempotency_key:key})}catch(e){
     r=await call('tripo_get_model_task_by_idempotency_key',{creation_tool:op.creation_tool,idempotency_key:key});if(r.error||!r.data.found||r.data.admission_unconfirmed)throw Error('Submission acceptance/charging unresolved '+JSON.stringify(clean(r)));
    }
    if(r.error){const error=r.data.error||r.data;if(error.action==='recover_task'){
     const recovered=await call('tripo_get_model_task_by_idempotency_key',{creation_tool:op.creation_tool,idempotency_key:key});op.error=clean(r);update(opFile,op);if(recovered.error||!recovered.data.found||recovered.data.admission_unconfirmed)throw Error('Recovered state unresolved '+JSON.stringify(clean(recovered)));throw Error('Submission rejected; original record '+JSON.stringify(clean(recovered)));
    }else{op.error=clean(r);update(opFile,op);throw Error('Submission rejected '+JSON.stringify(clean(r)));}}
    task=r.data.task;if(!task?.task_id)throw Error('No task identity');op.task=clean(task);update(opFile,op);
   }
   const deadline=Date.now()+1200000;let last='';
   while(task.status!=='success'){
    if(['fail','expire','cancel','admitting'].includes(task.status)||Date.now()>deadline)throw Error('Task terminal or unresolved '+JSON.stringify(clean(task)));
    if(last!==task.status){console.log(JSON.stringify({asset:item.id,task_id:task.task_id,status:task.status}));last=task.status}
    await new Promise(resolve=>setTimeout(resolve,18000));const r=await call('tripo_get_model_task',{task_id:task.task_id});if(r.error)throw Error(JSON.stringify(clean(r)));task=r.data.task;op.task=clean(task);op.updatedUtc=new Date().toISOString();update(opFile,op);
   }
   if(task.model_ids?.length!==1)throw Error('Unexpected result model count');
   const r=await call('tripo_get_model_asset',{model_id:task.model_ids[0]});if(r.error)throw Error(JSON.stringify(clean(r)));const asset=r.data.model;
   const out=base+'/'+item.id+'.glb',preview=base+'/preview.png';
   if(!/\.glb(?:\?|$)/i.test(asset.model_url||''))throw Error('Native result is not GLB; no automatic new export');
   if(!fs.existsSync(inside(out)))fs.writeFileSync(inside(out),await deliver(asset.model_url),{flag:'wx'});
   if(asset.image_url&&!fs.existsSync(inside(preview)))fs.writeFileSync(inside(preview),await deliver(asset.image_url),{flag:'wx'});
   const bytes=fs.readFileSync(inside(out)),stats=inspect(bytes),result={utc:new Date().toISOString(),id:item.id,name:item.name,task_id:task.task_id,model_id:asset.model_id,model_version:asset.model_version,file:out,bytes:bytes.length,sha256:sha(bytes),stats,requestedFaces:item.faces,withinRequestedBudget:stats.triangles<=item.faces,within30000:stats.triangles<=30000,unityIntegrated:false,humanModelApproved:false};update(base+'/Result.json',result);
   const record={files:[{path:out,role:'source'},...(fs.existsSync(inside(preview))?[{path:preview,role:'preview'}]:[])],inputs:[item.reference],parent:['phase9/dungeon-assets-20261204/reference18'],tool:{skill:'tripo-studio-mcp',script:'Tools/DungeonInteriorPolish/StudioBatch.cjs'},links:[{rel:'made-by',to:'job:'+task.task_id}],gates:[{name:'triangles<=30000',value:stats.triangles,limit:30000,pass:stats.triangles<=30000},{name:'UV-present',value:stats.uv,limit:true,pass:stats.uv}],verdict:stats.triangles<=30000&&stats.uv?'green':'red',note:'Studio generated original downloaded. Local GLB structure/material counts verified; visual/model/Unity acceptance pending. No automatic rerolls.'};update(base+'/RegistryInput.json',record);
   const registered=spawnSync('C:/Users/Kevin/VideoAI/FramePack/framepack_cu126_torch26/system/python/python.exe',['C:/Users/Kevin/.agents/skills/art-asset-registry/scripts/registry.py','record','--root',root,'--json',inside(base+'/RegistryInput.json'),'--id','phase9/dungeon-assets-20261204/'+item.id.toLowerCase(),'--kind','mesh','--source','generated','--status','candidate'],{cwd:root,windowsHide:true,encoding:'utf8'});if(registered.status!==0)throw Error('Registry failed '+registered.stdout+registered.stderr);
   console.log(JSON.stringify({asset:item.id,status:'downloaded',triangles:stats.triangles,images:stats.images,bytes:bytes.length,task_id:task.task_id,model_id:asset.model_id}));
  }
 }
 else if(action==='split-pairs'){
  const source=JSON.parse(fs.readFileSync(inside(doc+'/Tripo/split-complete.json'))).data.task.image_ids;
  for(const i of [0,1,2,4,6,7,8,9]){
   const number=String(i+1).padStart(2,'0'),op=doc+'/Tripo/pair-'+number+'-operation.json',key='edrath-dungeon18-20261204-pair-'+number+'-v001';
   if(fs.existsSync(inside(op)))throw Error('Pair intent exists; inspect original '+number);
   save(op,{utc:new Date().toISOString(),creation_tool:'tripo_split_image',idempotency_key:key,source_image_id:source[i]});
   let r=await call('tripo_split_image',{image_id:source[i],idempotency_key:key});save(doc+'/Tripo/pair-'+number+'-submit.json',clean(r));if(r.error)throw Error('Pair rejected '+JSON.stringify(clean(r)));
   let task=r.data.task;console.log(JSON.stringify({pair:number,task_id:task.task_id,status:task.status}));
   const deadline=Date.now()+240000;
   while(task.status!=='success'){
    if(['fail','expire','cancel','admitting'].includes(task.status)||Date.now()>deadline)throw Error('Pair unresolved '+JSON.stringify(clean(task)));
    await new Promise(resolve=>setTimeout(resolve,12000));r=await call('tripo_get_image_task',{task_id:task.task_id});if(r.error)throw Error(JSON.stringify(clean(r)));task=r.data.task;
   }
   save(doc+'/Tripo/pair-'+number+'-complete.json',clean(task));
   for(const [j,id]of task.image_ids.entries()){
    const r=await call('tripo_get_image_asset',{image_id:id});if(r.error)throw Error(JSON.stringify(clean(r)));const image=r.data.image;
    if(!image.download_url?.startsWith('https://'))throw Error('HTTPS image missing');const response=await fetch(image.download_url,{redirect:'manual'});if(!response.ok)throw Error('Image HTTP '+response.status);
    const out=doc+'/IndividualReferences/Pair-'+number+'-'+String(j+1).padStart(2,'0')+'.png',target=inside(out);fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,Buffer.from(await response.arrayBuffer()),{flag:'wx'});save(out+'.json',clean(image));
   }
   console.log(JSON.stringify({pair:number,status:'success',images:task.image_ids.length}));
  }
 }
 else if(action==='download-references'){
  const result=await call('tripo_get_image_task',{task_id:'01a24330-0b5c-7042-afe7-2aea479c5ec9'});if(result.error||result.data.task.status!=='success')throw Error('Split not successful');
  save(doc+'/Tripo/split-complete.json',clean(result));
  for(const [i,id] of result.data.task.image_ids.entries()){
   const item=await call('tripo_get_image_asset',{image_id:id});if(item.error)throw Error(JSON.stringify(clean(item)));const asset=item.data.image;
   if(!asset.download_url?.startsWith('https://'))throw Error('HTTPS image delivery unavailable');
   const response=await fetch(asset.download_url,{redirect:'manual'});if(!response.ok)throw Error('Image download HTTP '+response.status);
   const output=doc+'/SplitReferences/Split-'+String(i+1).padStart(2,'0')+'.png';const bytes=Buffer.from(await response.arrayBuffer());const target=inside(output);fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,bytes,{flag:'wx'});
   save(output+'.json',clean(asset));console.log(JSON.stringify({image:i+1,path:output,image_id:id,bytes:bytes.length}));
  }
 }
 else if(action==='upload-split'){
  const receipt=doc+'/Tripo/split-operation.json';if(fs.existsSync(inside(receipt)))throw Error('Original split intent exists; inspect or recover it');
  const bytes=fs.readFileSync(inside(doc+'/Veldrath_D2_D3_D4_18Assets_v001.png'));
  if(bytes.length>20971520||bytes.toString('hex',0,8)!=='89504e470d0a1a0a')throw Error('PNG signature/size invalid');
  const grantResult=await call('tripo_create_image_upload_grant',{content_type:'image/png',size_bytes:bytes.length});if(grantResult.error)throw Error(JSON.stringify(clean(grantResult)));
  const grant=grantResult.data.upload_grant;if(!grant?.upload_url?.startsWith('https://'))throw Error('HTTPS upload required');
  const uploaded=await fetch(grant.upload_url,{method:'PUT',headers:grant.required_headers,body:bytes,redirect:'manual'});if(!uploaded.ok)throw Error('Upload HTTP '+uploaded.status);
  const key='edrath-dungeon18-20261204-split-v001';save(receipt,{utc:new Date().toISOString(),creation_tool:'tripo_split_image',idempotency_key:key,submitted:true});
  const result=await call('tripo_split_image',{resource_key:grant.object_key,idempotency_key:key});save(doc+'/Tripo/split-result.json',clean(result));console.log(JSON.stringify(clean(result)));
 }
 else if(action==='call'){const request=JSON.parse(fs.readFileSync(inside(process.argv[3]),'utf8'));const receipt=doc+'/Tripo/'+process.argv[4]+'.json';if(fs.existsSync(inside(receipt)))throw Error('Receipt exists; inspect original operation');const result=await call(request.tool,request.arguments);save(receipt,{utc:new Date().toISOString(),tool:request.tool,arguments:clean(request.arguments),...clean(result)});console.log(JSON.stringify(clean(result)));}
 child.kill();
})().catch(e=>{const message=e.message;console.error(message);const target=inside(doc+'/Tripo/LastBlocker.json');fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,JSON.stringify({utc:new Date().toISOString(),action,message:clean(message),noReplacementSubmissions:true},null,2));child.kill();process.exitCode=2});setTimeout(()=>{console.error('Studio transport timeout; any write acceptance unresolved; use original identity only');child.kill();process.exit(2)},['generate-batch','export-fbx'].includes(action)?7200000:action==='split-pairs'?1200000:110000).unref();
