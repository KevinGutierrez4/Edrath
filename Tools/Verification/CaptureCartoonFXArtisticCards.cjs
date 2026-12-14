// Scroll the actual page in background Chrome, then wait for real compositor frames.
const fs=require('fs'),path=require('path'),cp=require('child_process'),net=require('net');
const root=path.resolve(__dirname,'../..'),base=path.join(root,'Docs/Phase4/Evidence/CartoonFXArtisticAudit');
const delay=ms=>new Promise(r=>setTimeout(r,ms));
(async()=>{
 const port=await new Promise(r=>{const s=net.createServer();s.listen(0,'127.0.0.1',()=>{const p=s.address().port;s.close(()=>r(p));});});
 const child=cp.spawn('C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--disable-gpu','--disable-background-networking','--disable-component-update','--disable-sync','--no-first-run','--no-default-browser-check','--remote-debugging-port='+port,'--user-data-dir='+path.join(root,'Temp/CfxArtCardsCDP'),'about:blank'],{windowsHide:true,stdio:'ignore'});
 let ws;
 try{
  let target;
  for(let i=0;i<40;i++){try{target=(await(await fetch('http://127.0.0.1:'+port+'/json')).json()).find(t=>t.type==='page');if(target)break;}catch{}await delay(100);}
  if(!target)throw Error('No local Chrome target');
  ws=new WebSocket(target.webSocketDebuggerUrl);await new Promise((r,j)=>{ws.onopen=r;ws.onerror=j;});
  let id=0;const pending=new Map();ws.onmessage=e=>{const m=JSON.parse(e.data);if(pending.has(m.id)){const [r,j]=pending.get(m.id);pending.delete(m.id);m.error?j(Error(JSON.stringify(m.error))):r(m.result);}};
  const send=(method,params={})=>new Promise((r,j)=>{const n=++id;pending.set(n,[r,j]);ws.send(JSON.stringify({id:n,method,params}));});
  await send('Page.enable');
  const outputs=[];
  for(const [width,height] of [[1920,1080],[1024,768]]){
   await send('Emulation.setDeviceMetricsOverride',{width,height,deviceScaleFactor:1,mobile:false});
   await send('Page.navigate',{url:'file:///'+path.join(root,'Docs/Phase4/CartoonFXGallery/index.html').replace(/\\/g,'/')});
   for(let i=0;i<50;i++){const r=await send('Runtime.evaluate',{expression:'document.readyState==="complete" && document.querySelectorAll("#grid article").length===24',returnByValue:true});if(r.result.value)break;if(i===49)throw Error('Page not ready');await delay(100);}
   const r=await send('Runtime.evaluate',{expression:'window.scrollTo(0,document.querySelector("#grid").getBoundingClientRect().top+scrollY-document.querySelector(".toolbar").offsetHeight-20);JSON.stringify({width:innerWidth,height:innerHeight,cards:document.querySelectorAll("#grid article").length,scrollY})',returnByValue:true});
   await delay(500);
   const shot=await send('Page.captureScreenshot',{format:'png',captureBeyondViewport:false});
   const p=path.join(base,'HTML-Cards-CDP-'+width+'x'+height+'.png');fs.writeFileSync(p,Buffer.from(shot.data,'base64'));outputs.push({...JSON.parse(r.result.value),path:path.relative(root,p).replace(/\\/g,'/')});
  }
  fs.writeFileSync(path.join(base,'BrowserCardsQA.json'),JSON.stringify({utc:new Date().toISOString(),outputs,initialCLICompositorCaptures:'HTML-Cards-*.png were blank/partially painted; preserved as failed harness evidence; CDP captures replace them for visual inspection.'},null,2));console.log(JSON.stringify(outputs));
 }finally{if(ws)ws.close();child.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
