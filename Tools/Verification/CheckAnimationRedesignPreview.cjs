'use strict';
const fs=require('fs'),path=require('path');
const root='Docs/DevelopmentRoadmap/Phase2Review/AnimationRedesign',html=fs.readFileSync(root+'/PreviewGallery.html','utf8'),inventory=JSON.parse(fs.readFileSync(root+'/Evidence/PreviewInventory.json'));
for(const m of html.matchAll(/<script>([\s\S]*?)<\/script>/g))new Function(m[1]);
const files=[...new Set(inventory.clips.flatMap(c=>[...c.old,...c.candidate]).concat(inventory.newRuntimeCaptures.map(c=>c.path)))],missing=files.filter(p=>!fs.existsSync(path.resolve(root,p)));
if(missing.length)throw Error('Missing actual source/evidence: '+missing.join(', '));
console.log(JSON.stringify({syntax:true,actualFiles:files.length,clips:inventory.clips.length,candidateClips:inventory.clips.filter(c=>c.candidate.length).length,notABrowserVisualReview:true}));
