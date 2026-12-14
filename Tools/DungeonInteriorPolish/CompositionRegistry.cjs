const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),doc='Docs/Phase9/DungeonComposition_20261205_01';
const walk=p=>fs.readdirSync(path.join(root,p),{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(p+'/'+e.name):[p+'/'+e.name]);
const parents=['phase9/dungeon-composition-20261205/stone-albedo','phase9/dungeon-composition-20261205/forest-loam','phase9/living-dungeons-20261204/imported'];
const files=walk('Assets/Game/Art/Phase9DungeonComposition_v001').filter(p=>!p.endsWith('.meta')).map(p=>({path:p,role:p.includes('/Navigation/')?'derived':'shipped'}));
files.push({path:'Assets/Game/Scripts/Phase7/Runtime/DungeonWorldSurface.shader',role:'shipped'});
const record={parent:parents,links:parents.map(to=>({rel:'depends-on',to})),files,tool:{skill:'unity-3d-level',script:'Assets/Tools/StudioMapIntegration/Editor/DungeonCompositionAuthor.cs',version:'v001'},source:'authored',status:'candidate',kind:'other',note:'Scene-integrated dressing, material variants, generated-albedo imports, procedural meshes, shader and retained navigation candidates for four Veldrath dungeons. No human visual approval; originals preserved. See task report for exercised fixtures and limits.'};
fs.writeFileSync(path.join(root,doc,'Registry-integrated.json'),JSON.stringify(record,null,2));console.log(JSON.stringify({files:files.length,parents}));
