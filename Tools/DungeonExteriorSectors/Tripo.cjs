// Direct Codex app-server MCP RPC, no model turn and no credential extraction.
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process'),readline=require('node:readline');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonExteriorSectors_20261129_01',args=process.argv.slice(2),action=args[0];
const allowed=new Set(['tripo_create_image_upload_grant','tripo_image_to_model','tripo_get_model_task','tripo_get_model_task_by_idempotency_key','tripo_get_model_asset','tripo_export_model','tripo_get_model_export']);
const child=spawn('C:/Users/Kevin/.vscode-insiders/extensions/openai.chatgpt-26.51120.50957-win32-x64/bin/windows-x86_64/codex.exe',['app-server','--stdio'],{cwd:'C:/Codex/Cuenta2',windowsHide:true,stdio:['pipe','pipe','pipe']});let sequence=0;const waiting=new Map();child.stderr.on('data',()=>{});
readline.createInterface({input:child.stdout}).on('line',line=>{let m;try{m=JSON.parse(line)}catch{return;}if(waiting.has(m.id)){const q=waiting.get(m.id);waiting.delete(m.id);m.error?q.reject(Error(JSON.stringify(m.error))):q.resolve(m.result);}});
function rpc(method,params){return new Promise((resolve,reject)=>{const id=++sequence;waiting.set(id,{resolve,reject});child.stdin.write(JSON.stringify({id,method,params})+'\n');});}
function data(r){if(r.isError)throw Error(JSON.stringify(clean(r)));if(r.structuredContent)return r.structuredContent;for(const c of r.content||[])if(c.type==='text'){try{return JSON.parse(c.text)}catch{}}return r;}
function clean(v){if(Array.isArray(v))return v.map(clean);if(v&&typeof v==='object')return Object.fromEntries(Object.entries(v).filter(([k])=>!/url|headers|token|secret|cookie/i.test(k)).map(([k,x])=>[k,clean(x)]));if(typeof v==='string')return v.replace(/https?:\/\/[^\s"<>]+/g,'[URL omitted]');return v;}
function inside(p){const full=path.resolve(root,p);if(!full.startsWith(root+path.sep))throw Error('Project-local path required');return full;}
function save(file,value){const p=inside(file);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,JSON.stringify(value,null,2),{flag:'wx'});}
(async()=>{
 await rpc('initialize',{clientInfo:{name:'edrath-authorized-tripo-production',version:'1'},capabilities:{experimentalApi:true}});child.stdin.write(JSON.stringify({method:'initialized'})+'\n');
 const thread=await rpc('thread/start',{cwd:'C:/Codex/Cuenta2',ephemeral:true});const threadId=thread.thread.id;
 const inventory=await rpc('mcpServerStatus/list',{threadId,serverName:'tripo'}),server=inventory.data.find(s=>s.name==='tripo');if(server.runtimeStatus!=='connected')throw Error('Tripo not connected');
 async function call(tool,input){if(!allowed.has(tool)||!server.tools[tool])throw Error('Unsupported scoped tool');const schema=server.tools[tool].inputSchema;for(const field of schema.required||[])if(!(field in input))throw Error('Missing '+field);for(const field of Object.keys(input))if(!schema.properties[field])throw Error('Unknown '+field);return data(await rpc('mcpServer/tool/call',{threadId,server:'tripo',tool,arguments:input}));}
 if(action==='schema'){console.log(JSON.stringify({connected:true,tools:[...allowed].map(n=>({name:n,input:server.tools[n].inputSchema}))}));}
 else if(action==='upload'){
  const file=inside(args[1]),bytes=fs.readFileSync(file);if(bytes.length>20971520||!bytes.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10])))throw Error('Valid PNG under20MiB required');
  const response=await call('tripo_create_image_upload_grant',{content_type:'image/png',size_bytes:bytes.length});const grant=response.upload_grant;if(!grant?.upload_url||!grant.object_key)throw Error('Unrecognized grant contract');
  if(!grant.upload_url.startsWith('https://'))throw Error('HTTPS grant required');const result=await fetch(grant.upload_url,{method:'PUT',headers:grant.required_headers,body:bytes,redirect:'manual'});if(!result.ok)throw Error('Upload failed HTTP '+result.status);
  const receipt={uploaded:true,bytes:bytes.length,object_key:grant.object_key,source:args[1],utc:new Date().toISOString()};save(doc+'/Tripo/'+args[2]+'-upload.json',receipt);console.log(JSON.stringify(receipt));
 }else if(action==='download'){
  const response=await call('tripo_get_model_asset',{model_id:args[1]});const model=response.model;if(!model?.model_url?.startsWith('https://'))throw Error('Downloadable HTTPS model missing');
  const out=inside(args[2]);if(fs.existsSync(out))throw Error('Preserve raw model');const download=await fetch(model.model_url,{redirect:'manual'});if(!download.ok)throw Error('Download HTTP '+download.status);const bytes=Buffer.from(await download.arrayBuffer());if(bytes.toString('ascii',0,4)!=='glTF')throw Error('Expected native GLB');fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,bytes,{flag:'wx'});
  if(model.image_url){const preview=await fetch(model.image_url,{redirect:'manual'});if(preview.ok)fs.writeFileSync(out+'.preview.png',Buffer.from(await preview.arrayBuffer()),{flag:'wx'});}
  const receipt={source:clean(response),path:args[2],bytes:bytes.length,utc:new Date().toISOString()};save(doc+'/Tripo/'+args[3]+'-download.json',receipt);console.log(JSON.stringify(receipt));
 }else if(action==='download-export'){
  const response=await call('tripo_get_model_export',{export_id:args[1]});const item=response.export;if(!item?.download_url?.startsWith('https://'))throw Error('HTTPS export unavailable');
  const out=inside(args[2]);if(fs.existsSync(out))throw Error('Preserve original export');const result=await fetch(item.download_url,{redirect:'manual'});if(!result.ok)throw Error('Export download HTTP '+result.status);const bytes=Buffer.from(await result.arrayBuffer());if(!bytes.toString('ascii',0,20).startsWith('Kaydara FBX Binary'))throw Error('Expected binary FBX export');fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,bytes,{flag:'wx'});const receipt={source:clean(response),file:args[2],bytes:bytes.length,utc:new Date().toISOString()};save(doc+'/Tripo/'+args[3]+'-fbx.json',receipt);console.log(JSON.stringify(receipt));
 }else if(action==='call'){
  const request=JSON.parse(fs.readFileSync(inside(args[1]),'utf8'));const result=await call(request.tool,request.arguments);const receipt={utc:new Date().toISOString(),tool:request.tool,arguments:request.arguments,result:clean(result)};save(doc+'/Tripo/'+args[2]+'.json',receipt);console.log(JSON.stringify(receipt));
 }else throw Error('schema/upload/call');
 child.kill();
})().catch(e=>{console.error(e.message);child.kill();process.exitCode=2;});setTimeout(()=>{console.error('MCP request timed out; acceptance of writes may be unknown, preserve original idempotency key');child.kill();process.exit(2)},120000).unref();
