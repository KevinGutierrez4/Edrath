// Read-only installed-skill survey. Never executes a skill's scripts or alters discovery settings.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const output=process.argv[2];if(!output||fs.existsSync(output))throw Error('Fresh inventory path required.');
const roots=[
 ['user','C:/Users/Kevin/.agents/skills'],
 ['system','C:/Users/Kevin/.codex/skills/.system'],
 ['plugin:computer-use','C:/Users/Kevin/.codex/plugins/cache/openai-bundled/computer-use/26.1103.31037/skills'],
 ['plugin:visualize','C:/Users/Kevin/.codex/plugins/cache/openai-bundled/visualize/1.0.84/skills'],
 ['plugin:plugin-management','C:/Users/Kevin/.codex/plugins/cache/openai-curated-remote/plugin-management/0.1.0/skills'],
 ['plugin:sites','C:/Users/Kevin/.codex/plugins/cache/openai-curated-remote/sites/1.1.4/skills'],
 ['plugin:work-pets','C:/Users/Kevin/.codex/plugins/cache/openai-curated-remote/work-pets/0.1.6/skills'],
 ['plugin:documents','C:/Users/Kevin/.codex/plugins/cache/openai-primary-runtime/documents/26.1105.12137/skills'],
 ['plugin:pdf','C:/Users/Kevin/.codex/plugins/cache/openai-primary-runtime/pdf/26.1105.12137/skills'],
 ['plugin:presentations','C:/Users/Kevin/.codex/plugins/cache/openai-primary-runtime/presentations/26.1105.12137/skills'],
 ['plugin:template-creator','C:/Users/Kevin/.codex/plugins/cache/openai-primary-runtime/template-creator/26.1105.12137/skills'],
 ['plugin:spreadsheets','C:/Users/Kevin/.codex/plugins/cache/openai-primary-runtime/spreadsheets/26.1105.12137/skills']
];
const sha=bytes=>crypto.createHash('sha256').update(bytes).digest('hex');
function files(dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(path.join(dir,e.name)):e.isFile()?[path.join(dir,e.name)]:[]);}
function field(front,key){front=front.replaceAll('\r','');const m=new RegExp('^'+key+':\\s*(.*(?:\\n[ \\t]+.*)*)','m').exec(front);return m?m[1].trim().replace(/^[>|][-+]?\s*/,'').replace(/^['"]|['"]$/g,'').replace(/\s+/g,' '):null;}
const skills=[],missing=[];
for(const [scope,root] of roots){if(!fs.existsSync(root)){missing.push({scope,root});continue;}
 for(const directory of fs.readdirSync(root,{withFileTypes:true}).filter(d=>d.isDirectory())){
  const base=path.join(root,directory.name),file=path.join(base,'SKILL.md');if(!fs.existsSync(file)){missing.push({scope,path:base,reason:'No SKILL.md'});continue;}
  const text=fs.readFileSync(file,'utf8'),front=/^---\s*\r?\n([\s\S]*?)\r?\n---/.exec(text)?.[1]||'';
  const members=files(base).map(p=>{const bytes=fs.readFileSync(p),ext=path.extname(p),script=/\.(py|js|cjs|mjs|ps1|sh|bat|cmd)$/.test(ext);let flags=[];if(script||/\.(md|yaml|yml|json|toml)$/.test(ext)){const body=bytes.toString('utf8');for(const [name,re] of [['network',/https?:\/\//],['install-command',/\b(?:pip|npm|npx|uv|brew|winget)\b/],['deletion-or-reset',/rm -rf|Remove-Item|rmtree|git reset --hard/],['external-auth',/API_KEY|access_token|OAuth/i],['subprocess',/subprocess|execSync|spawn\(|Start-Process/]])if(re.test(body))flags.push(name);}
   return{path:path.relative(base,p).replaceAll('\\','/'),bytes:bytes.length,sha256:sha(bytes),script,flags};});
  const name=field(front,'name')||directory.name,description=field(front,'description');
  const openai=path.join(base,'agents','openai.yaml');
  const requirements=text.split(/\r?\n/).filter(l=>/requires?|prerequis|dependenc|Unity 6\.|6\.6|6\.7|6000\.|API.key|Blender [0-9]|ComfyUI|Pipeline package/i.test(l)).map(l=>l.trim()).filter(Boolean);
  skills.push({scope,directory:directory.name,name,description,path:file,sha256:sha(Buffer.from(text)),bytes:Buffer.byteLength(text),license:field(front,'license'),metadataPresent:!!front,formatCompatible:!!front&&!!description&&!!name,portableNameConformance:/^[a-z0-9-]{1,64}$/.test(name),explicitInvocation:'$'+name,implicitPolicy:fs.existsSync(openai)&&/allow_implicit_invocation:\s*false/.test(fs.readFileSync(openai,'utf8'))?'explicit-only':'eligible; actual use depends on task and current catalog',headings:text.split(/\r?\n/).filter(l=>/^#{1,3} /.test(l)),requirementEvidence:requirements,documentationUrls:[...new Set(text.match(/https?:\/\/[^\s)<>"`]+/g)||[])],members,scriptCount:members.filter(m=>m.script).length,flags:[...new Set(members.flatMap(m=>m.flags))]});
 }
}
const grouped={};for(const s of skills)(grouped[s.name]??=[]).push(s.path);
const result={utc:new Date().toISOString(),method:'Read every listed SKILL.md and every file in its directory. Static metadata/content scan only; scripts not executed; listed risk flags require contextual review, not malware verdicts.',requestedLiteralPathExists:fs.existsSync('C:/Users/Kevin.agents/skills'),roots:roots.map(([scope,path])=>({scope,path})),counts:Object.fromEntries(roots.map(([scope])=>[scope,skills.filter(s=>s.scope===scope).length])),skills,totalSkills:skills.length,files:skills.reduce((n,s)=>n+s.members.length,0),missing,duplicateNames:Object.entries(grouped).filter(([,paths])=>paths.length>1),limitations:['Only active plugin versions named in this session are counted. Other cached versions are not active installations.','Front matter validation is conservative and does not prove a running Codex session has loaded a new installation.','Public provenance must be independently matched; a Unity prefix alone is not ownership evidence.']};
fs.mkdirSync(path.dirname(output),{recursive:true});fs.writeFileSync(output,JSON.stringify(result,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({counts:result.counts,total:skills.length,files:result.files,missing,invalid:skills.filter(s=>!s.formatCompatible).map(s=>s.name),duplicates:result.duplicateNames}));
