const fs=require('node:fs'),path=require('node:path');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaAtlasExpansion_20261207'),published=path.join(root,'Docs/Phase10/AtlasExpansion_20261207');
if(!JSON.parse(fs.readFileSync(path.join(doc,'Delivery.json'),'utf8')).success)throw Error('Verified delivery required');fs.mkdirSync(published,{recursive:true});
const relative=p=>path.relative(published,p).replaceAll('\\','/'),gallery=relative(path.join(doc,'Gallery.html'));
fs.writeFileSync(path.join(published,'Gallery.html'),'<!doctype html><html lang="es"><meta charset="utf-8"><meta http-equiv="refresh" content="0;url='+gallery+'"><title>Nivoria · mapa ampliado</title><p><a href="'+gallery+'">Abrir galería del mapa ampliado y sus entradas</a></p><p>Las imágenes y evidencias se conservan en C:.</p></html>');
const report=fs.readFileSync(path.join(doc,'Report.md'),'utf8').replace(/\]\(([^)]+)\)/g,(_,p)=>']('+relative(path.resolve(doc,p))+')');fs.writeFileSync(path.join(published,'Report.md'),report);
let links=1;for(const m of report.matchAll(/\]\(([^)]+)\)/g)){if(!fs.existsSync(path.resolve(published,m[1])))throw Error('Broken report link '+m[1]);links++;}
if(!fs.existsSync(path.resolve(published,gallery)))throw Error('Broken gallery forwarding route');
fs.writeFileSync(path.join(doc,'Published.json'),JSON.stringify({success:true,linksVerified:links,report:'Docs/Phase10/AtlasExpansion_20261207/Report.md',gallery:'Docs/Phase10/AtlasExpansion_20261207/Gallery.html'},null,2));console.log(JSON.stringify({published:true,linksVerified:links}));
