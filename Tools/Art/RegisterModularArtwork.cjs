// Portable append-only subset of art-asset-registry schema 1 (no Python installed).
// Every record is validated before append. Candidate never means human approved.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const input=process.argv[2],ledger='ArtDirection/assets.jsonl';
if(!input)throw Error('Partial record JSON required');
const partial=JSON.parse(fs.readFileSync(input,'utf8').replace(/^\uFEFF/,''));
const prior=fs.existsSync(ledger)?fs.readFileSync(ledger,'utf8').trim().split('\n').filter(Boolean).map(JSON.parse):[];
const validPath=p=>typeof p==='string'&&!path.isAbsolute(p)&&!p.split(/[\\/]/).includes('..')&&fs.existsSync(p);
for(const f of partial.files||[])if(!validPath(f.path))throw Error('Invalid/missing project file '+f.path);
const id=partial.id||partial.files[0].path.replace(/\.[^.]+$/,'').toLowerCase().replace(/[^a-z0-9/]+/g,'-');
const files=partial.files.map(f=>({...f,sha256:sha(f.path),bytes:fs.statSync(f.path).size}));
for(const f of files)if(prior.some(r=>r.id!==id&&r.files.some(old=>old.path===f.path)))throw Error('Dual file ownership '+f.path);
for(const p of partial.parent||[])if(!prior.some(r=>r.id===p))throw Error('Unknown parent '+p);
if(!/^[a-z0-9][a-z0-9/._-]*$/.test(id)||!['generated','authored','unknown'].includes(partial.source)||!['sheet','frames','qa-sheet','ref','other'].includes(partial.kind))throw Error('Invalid schema vocabulary');
if(partial.params?.prompt||/\w+:\/\//.test(JSON.stringify(partial.params||{})))throw Error('Prompt text/URL must not be stored in params');
const record={schema:1,id,rev:prior.filter(r=>r.id===id).length+1,ts:new Date().toISOString(),status:'candidate',...partial,files};
if(!['candidate','diagnostic','unused'].includes(record.status))throw Error('Human approval is not performed by this writer.');record.id=id;
if(record.params?.prompt_file){if(!validPath(record.params.prompt_file))throw Error('Missing prompt');record.params.prompt_sha256=sha(record.params.prompt_file);}
const latest=prior.filter(r=>r.id===id).at(-1),same=latest&&JSON.stringify(latest.files)===JSON.stringify(files);
if(same&&!process.argv.includes('--metadata-only'))throw Error('Already recorded; use explicit metadata-only revision for provenance/status details.');
if(!same&&process.argv.includes('--metadata-only'))throw Error('Metadata-only revision cannot replace asset bytes.');
const lock=ledger+'.lock',fd=fs.openSync(lock,'wx');
try{fs.appendFileSync(ledger,JSON.stringify(record)+'\n');}finally{fs.closeSync(fd);fs.unlinkSync(lock);}
console.log(JSON.stringify({id,rev:record.rev,files:files.length,status:record.status}));
