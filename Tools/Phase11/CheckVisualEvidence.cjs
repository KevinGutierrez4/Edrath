const fs=require('fs'),path=require('path');process.chdir(path.resolve(__dirname,'../..'));
const ids=new Set(['xalkora/map-composition-20261207-v001','xalkora/map-preview-20261207-v001']);
const lines=fs.readFileSync('ArtDirection/assets.jsonl','utf8').trim().split(/\r?\n/).filter(l=>ids.has(JSON.parse(l).id));fs.writeFileSync('Docs/Phase11/Visuals/ScopedLedger.jsonl',lines.join('\n')+'\n');
const html=fs.readFileSync('Docs/Phase11/Visuals/Gallery.html','utf8');let n=0;
for(const m of html.matchAll(/src="([^"]+)"/g)){if(!fs.existsSync(path.resolve('Docs/Phase11/Visuals',m[1])))throw Error(m[1]);n++;}
console.log('Gallery image references verified: '+n);
