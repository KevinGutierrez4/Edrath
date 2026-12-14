// Append explicit lineage and review evidence; this never grants human approval.
const fs=require('fs'),cp=require('child_process'),crypto=require('crypto');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const ledger='ArtDirection/assets.jsonl',base='ArtDirection/candidates/ModularAppearance_v001/';
const records=()=>fs.readFileSync(ledger,'utf8').trim().split('\n').map(JSON.parse);
function append(record,file,metadata=false){if(fs.existsSync(file))throw Error('Fresh record path required');fs.writeFileSync(file,JSON.stringify(record,null,2)+'\n');cp.execFileSync(process.execPath,['Tools/Art/RegisterModularArtwork.cjs',file,...(metadata?['--metadata-only']:[])],{stdio:'inherit'});}
const anchor='ArtDirection/anchors/Protagonist_v001_pixel_anchor.png';
const anchorId='artdirection/anchors/protagonist-v001-pixel-anchor';
append({id:anchorId,kind:'ref',source:'authored',files:[{path:anchor,role:'source'}],links:[{rel:'made-under',to:'art:direction',rev:2}],note:'Existing approved identity reference reused unchanged. Historical approval is documented in the original project, not automatically recreated as a new ledger approval.'},base+'anchor-lineage.record.json');
const request='Docs/Phase3/ModularAppearanceRequest_20261104.txt';
for(const name of ['Hair','Upper','Lower','Capes','Accessories','Boots','Shoulders']){
 const p=base+name+'_source.png',r=records().filter(r=>r.files.some(f=>f.path===p)).at(-1);
 const {schema,id,rev,ts,files,...partial}=r;
 append({...partial,id,files:files.map(({path,role})=>({path,role})),parent:[anchorId],inputs:[{path:anchor,sha256:sha(anchor)},{path:request,sha256:sha(request)}],note:r.note+' Lineage made explicit from the recorded generation reference and user request; metadata-only append, source image unchanged.'},base+name+'-lineage.record.json',true);
}
const r=records().filter(r=>r.files.some(f=>f.path=== 'Assets/Game/Art/ModularAppearance_v001/parts.json')).at(-1);
const {schema,id,rev,ts,files,...partial}=r;
append({...partial,id,files:files.map(({path,role})=>({path,role})),tool:{skill:'art-asset-registry',script:'Tools/Art/BuildModularAppearance.cjs; SplitModularAccessories.cjs; CorrectModularSourceRegistration.cjs; RegisterModularBodyAnchors.cjs'},note:r.note+' Final source registration and material-region body anchors included; metadata-only provenance revision.'},base+'parts-lineage.record.json',true);
const gallery=JSON.parse(fs.readFileSync('Docs/Verification/ModularAppearance/latest-gallery.json'));
const qaFiles=fs.readdirSync(gallery.folder).filter(n=>n.endsWith('-overview.png')).map(n=>({path:gallery.folder+'/'+n,role:'evidence'}));
append({kind:'qa-sheet',source:'authored',files:qaFiles,parent:[id],tool:{skill:'art-asset-registry',script:'Tools/Art/BuildModularGallery.cjs'},verdict:'green',note:'Technical composition review at exact palette/pixel registration. Does not substitute native game verification or human art approval.'},base+'gallery-review.record.json');
const review='Docs/Verification/ModularAppearance/game-review-20261105-01';
append({kind:'qa-sheet',source:'authored',files:fs.readdirSync(review).filter(n=>n.endsWith('.png')).map(n=>({path:review+'/'+n,role:'evidence'})),parent:[id],tool:{skill:'unity-debug',script:'Tools/Verification/ReviewModularCaptures.cjs'},verdict:'green',note:'144 real game locomotion screenshots inspected through six unscaled contact sheets, eight headings and Idle/Walk/Run. Preserved original screenshots and crop index; no image retouching.'},base+'game-review.record.json');
