const fs=require('node:fs'),path=require('node:path');
const root='C:/Users/Kevin/EDRARH',evidence=path.join(root,'.phase-evidence/NivoriaEntranceExpansion_20261207'),publicDoc=path.join(root,'Docs/Phase10/EntranceExpansion_20261207');
const audit=JSON.parse(fs.readFileSync(path.join(evidence,'DeliveryAudit.json'),'utf8'));if(!audit.success||audit.compilationVerified)throw Error('Expected explicit pending-rebuild delivery');
fs.mkdirSync(publicDoc,{recursive:true});
const relative=p=>path.relative(publicDoc,p).replaceAll('\\','/');
const gallery=relative(path.join(evidence,'Gallery.html'));
fs.writeFileSync(path.join(publicDoc,'Gallery.html'),'<!doctype html><html lang="es"><meta charset="utf-8"><meta http-equiv="refresh" content="0;url='+gallery+'"><title>Nivoria · entradas ampliadas</title><p><a href="'+gallery+'">Abrir galería de las entradas, en el orden del mapa</a></p><p>Las evidencias se conservaron en C: tras llenarse D:.</p></html>');
const report=fs.readFileSync(path.join(evidence,'Report.md'),'utf8').replace(/\]\(([^)]+)\)/g,(_,p)=>']('+relative(path.resolve(evidence,p))+')');
fs.writeFileSync(path.join(publicDoc,'Report.md'),report);
let links=0;for(const m of report.matchAll(/\]\(([^)]+)\)/g)){if(!fs.existsSync(path.resolve(publicDoc,m[1])))throw Error('Broken published link '+m[1]);links++;}
if(!fs.existsSync(path.resolve(publicDoc,gallery)))throw Error('Missing gallery target');
const result={success:true,canonicalReport:'Docs/Phase10/EntranceExpansion_20261207/Report.md',canonicalGallery:'Docs/Phase10/EntranceExpansion_20261207/Gallery.html',evidence:'.phase-evidence/NivoriaEntranceExpansion_20261207',publishedLinksVerified:links+1,compilationVerified:false,rebuildPending:true};
fs.writeFileSync(path.join(evidence,'PublishedReview.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result));
