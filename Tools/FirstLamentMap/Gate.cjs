const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),doc=path.join(root,'Docs/Phase9/FirstLamentMapIntegration_20261127_01');
const ids=process.argv.slice(2);if(ids.length<2)throw Error('Executed EditMode and PlayMode run ids required');
const runs=ids.map(id=>{if(!/^[A-Za-z0-9_-]+$/.test(id))throw Error('Unsafe id');const r=JSON.parse(fs.readFileSync(path.join(doc,'Processes',id,'NativeResult.json'),'utf8'));if(!r.success||!r.fresh||r.nativeExitCode!==0||!r.counts||+r.counts.passed<1||['failed','skipped','inconclusive'].some(k=>+(r.counts[k]||0)>0))throw Error('Executed passing suite required: '+id);return r;});
if(!runs.some(r=>r.action==='edit')||!runs.some(r=>r.action==='play'))throw Error('Both modes required');
function walk(p){return fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);}
const sources=['Assets','Packages','ProjectSettings'].flatMap(walk).filter(p=>!p.startsWith('Assets/InitTestScene')).sort().map(p=>({path:p,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex')}));
const file=path.join(doc,'BuildGate.json');if(fs.existsSync(file))throw Error('Preserve existing gate');fs.writeFileSync(file,JSON.stringify({utc:new Date().toISOString(),passed:true,runs:runs.map(r=>({id:r.id,action:r.action,passed:+r.counts.passed})),sources},null,2));console.log(JSON.stringify({passed:true,sourceFiles:sources.length,runs:runs.map(r=>({id:r.id,passed:+r.counts.passed}))}));
