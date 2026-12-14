'use strict';
const fs=require('node:fs'),path=require('node:path');
const {decode,apng,hash}=require('./BuildPixelMotionAssets.cjs');
const root=path.resolve(__dirname,'../..'),evidence='Docs/Verification/Phase2PixelMotion';
const run=process.argv[2];if(!run)throw Error('Supply a completed successful PlayMode run id.');
const verdict=JSON.parse(fs.readFileSync(path.join(root,evidence,run+'-verdict.json'),'utf8'));
if(!verdict.success)throw Error('Failed test run cannot be used as final evidence.');
const start=JSON.parse(fs.readFileSync(path.join(root,evidence,run+'.json'),'utf8'));
const folders=fs.readdirSync(path.join(root,evidence),{withFileTypes:true}).filter(e=>e.isDirectory()&&e.name.startsWith('captures-')).map(e=>evidence+'/'+e.name);
const selected=[];
for(const folder of folders)for(const name of fs.readdirSync(path.join(root,folder))){const p=folder+'/'+name;if(fs.statSync(path.join(root,p)).mtimeMs>=Date.parse(start.utc)-1000&&name.endsWith('.png'))selected.push(p);}
const sequence=selected.filter(p=>/unity-run-back-frame-\d\.png$/.test(p)).sort();
if(sequence.length!==8)throw Error('Expected eight actual Unity frame captures, found '+sequence.length);
const animation=evidence+'/'+run+'-unity-run-back.png';fs.writeFileSync(path.join(root,animation),apng(sequence.map(p=>decode(path.join(root,p))),14));
const sources=fs.readdirSync(path.join(root,'ArtDirection/candidates/Phase2Motion_v002')).filter(p=>p.endsWith('_source.png')||p.startsWith('Prompt_')).map(p=>'ArtDirection/candidates/Phase2Motion_v002/'+p);
const candidate={utc:new Date().toISOString(),status:'candidate-pending-human-motion-review',identityReference:'v001 approved by user to continue development',
 nativeTool:'image_gen.imagegen',imageModel:'not exposed by tool response',normalizer:'Tools/Art/BuildPixelMotionSheets.cjs',
 sourceFiles:sources.map(p=>({path:p,sha256:hash(path.join(root,p))})),
 rejected:['Walk_A_source.png: incorrect Left direction, replaced by Walk_A_corrected_source.png','discarded_cutout_frames and rig_pass01: cutout motion rejected visually','normalized_pass01: earlier normalization, not referenced by Unity motion set'],
 framesMetadata:'ArtDirection/candidates/Phase2Motion_v002/motion_frames.json',unityTestRun:run,unityAnimation:animation,
 captureFiles:selected.map(p=>({path:p,sha256:hash(path.join(root,p))}))};
fs.writeFileSync(path.join(root,evidence,'EvidenceIndex.json'),JSON.stringify(candidate,null,2)+'\n');
let html=fs.readFileSync(path.join(root,'ArtDirection/review/Phase2Motion_v002.html'),'utf8');
const pictures=selected.filter(p=>p.includes('/actual-aspect-')||p.endsWith('/blocked-idle-shadow.png')||p.endsWith('/running-keyboard.png'));
const section='<h2>Capturas reales de Unity · '+run+'</h2><p class="note">Pruebas completadas: '+verdict.passed+' PlayMode, cero fallos. El ciclo inferior usa ocho renders del Animator en Unity; las cuatro resoluciones proceden del Game View real, no de una maqueta.</p><div class="views"><figure><a href="../../'+animation+'"><img src="../../'+animation+'" style="width:100%;height:auto" alt="Ciclo trasero renderizado en Unity"></a><figcaption>Correr · ocho fotogramas del Animator en Unity</figcaption></figure>'+pictures.map(p=>'<figure><a href="../../'+p+'"><img src="../../'+p+'" style="width:100%;height:auto" alt="'+path.basename(p)+'"></a><figcaption>'+path.basename(p)+'</figcaption></figure>').join('')+'</div>';
html=html.replace('</html>',section+'</html>');fs.writeFileSync(path.join(root,'ArtDirection/review/Phase2Motion_v002.html'),html);
console.log(JSON.stringify({run,passed:verdict.passed,captures:selected.length,unityAnimation:animation,sources:sources.length}));
