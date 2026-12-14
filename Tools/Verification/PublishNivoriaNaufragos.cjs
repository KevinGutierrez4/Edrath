const fs=require('node:fs'),path=require('node:path');
const root='C:/Users/Kevin/EDRARH',doc=path.join(root,'.phase-evidence/NivoriaNaufragosInterior_20261207'),published=path.join(root,'Docs/Phase10/NaufragosInterior_20261207');
if(!JSON.parse(fs.readFileSync(path.join(doc,'Delivery.json'),'utf8')).success)throw Error('Verified delivery required');fs.mkdirSync(published,{recursive:true});
const relative=p=>path.relative(published,p).replaceAll('\\','/'),gallery=relative(path.join(doc,'Gallery.html'));
fs.writeFileSync(path.join(published,'Gallery.html'),'<!doctype html><html lang="es"><meta charset="utf-8"><meta http-equiv="refresh" content="0;url='+gallery+'"><title>Nivoria · interior de los Naufragos</title><p><a href="'+gallery+'">Abrir comparación de entradas y puentes</a></p></html>');
const report=fs.readFileSync(path.join(doc,'Report.md'),'utf8').replace(/\]\(([^)]+)\)/g,(_,p)=>']('+relative(path.resolve(doc,p))+')');fs.writeFileSync(path.join(published,'Report.md'),report);
for(const m of report.matchAll(/\]\(([^)]+)\)/g))if(!fs.existsSync(path.resolve(published,m[1])))throw Error('Broken report link '+m[1]);
if(!fs.existsSync(path.resolve(published,gallery)))throw Error('Broken gallery link');
console.log(JSON.stringify({success:true,gallery:relative(path.join(doc,'Gallery.html'))}));
