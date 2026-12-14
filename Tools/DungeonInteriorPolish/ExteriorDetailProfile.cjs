const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/ExteriorDetail_20261206_01';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8').replace(/^\uFEFF/,''));
const folder=doc+'/PlayerCheckDelivery/Performance',files=fs.readdirSync(path.join(root,folder)).filter(p=>/^D[1-4]-(off|on)-[0-2]\.json$/.test(p));
if(files.length!==24)throw Error('24 actual windows required');
const windows=files.map(p=>read(folder+'/'+p)),signature=w=>JSON.stringify([w.mode,w.device,w.unity,w.screen,w.seed,w.frames,w.warmup]);
if(new Set(windows.map(signature)).size!==1||windows.some(w=>w.frames!==90||w.warmup!==30))throw Error('Instrument mismatch');
const median=a=>a.toSorted((x,y)=>x-y)[Math.floor(a.length/2)];
const rows=[];for(let i=1;i<=4;i++){
 const off=windows.filter(w=>w.label.startsWith('D'+i+'-off-')),on=windows.filter(w=>w.label.startsWith('D'+i+'-on-'));
 if(off.length!==3||on.length!==3)throw Error('Three windows per state required');
 const group=a=>({frameMedianMs:median(a.map(w=>w.frameMs.median)),frameP95Ms:median(a.map(w=>w.frameMs.p95)),windowMediansMs:a.map(w=>w.frameMs.median),windowP95Ms:a.map(w=>w.frameMs.p95),worstMs:Math.max(...a.map(w=>w.frameMs.max)),missing:[...new Set(a.flatMap(w=>w.missing))],zeroAll:[...new Set(a.flatMap(w=>w.zeroAll))]});
 const names=[...new Set(windows.flatMap(w=>w.counters.map(c=>c.name)))];
 const counters=names.map(name=>{const a=off.map(w=>w.counters.find(c=>c.name===name)),b=on.map(w=>w.counters.find(c=>c.name===name));if(a.concat(b).some(c=>!c))return {name,unavailable:true};if(new Set(a.concat(b).map(c=>c.unit)).size!==1)throw Error('Unit mismatch');return {name,unit:a[0].unit,offMedian:median(a.map(c=>c.median)),onMedian:median(b.map(c=>c.median)),delta:median(b.map(c=>c.median))-median(a.map(c=>c.median)),offWindowMedians:a.map(c=>c.median),onWindowMedians:b.map(c=>c.median),allZero:a.concat(b).every(c=>c.max===0)};});
 rows.push({dungeon:i,off:group(off),on:group(on),counters});
}
const result={utc:new Date().toISOString(),success:true,windows:24,sampledFrames:2160,warmupFrames:720,instrument:JSON.parse(signature(windows[0])),scope:'Incremental visual on/off in release D3D11 with explicit 1280x720 offscreen rendering; terrain colliders and loaded resources retained in both states. Not GPU/windowed FPS or full project memory comparison. Zero/absent counters are not evidence of zero cost.',rows};
fs.writeFileSync(path.join(root,doc,'PerformanceSummary.json'),JSON.stringify(result,null,2));
console.log(JSON.stringify({windows:24,rows:rows.map(r=>({dungeon:r.dungeon,offMedianMs:r.off.frameMedianMs,onMedianMs:r.on.frameMedianMs,offP95Ms:r.off.frameP95Ms,onP95Ms:r.on.frameP95Ms,missing:r.on.missing}))}));
