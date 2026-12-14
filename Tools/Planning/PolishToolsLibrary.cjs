// Correct prose spacing without changing exact invocations; documentation only.
const fs=require('fs');const base='Docs/DevelopmentRoadmap/ToolsLibrary';
const skills=JSON.parse(fs.readFileSync(base+'/Evidence/InstalledSkillsAfter.json','utf8')).skills;
for(const file of fs.readdirSync(base).filter(f=>f.endsWith('.md'))){const p=base+'/'+file;let text=fs.readFileSync(p,'utf8');
 for(const s of skills){const spaced=s.explicitInvocation.replace(/([\p{L}])(?=\d)/gu,'$1 ').replace(/(\d)(?=[\p{L}])/gu,'$1 ');text=text.replaceAll(spaced,s.explicitInvocation);}
 text=text.replace(/\b([23])\s+[dD]\b/g,'$1D').replace(/\bF\s+(\d+)\b/g,'F$1').replace(/\bP\s+0\b/g,'P0').replace(/\bSFXv\s+(\d)\b/g,'SFXv$1').replace(/Fecha:?(?=\d)/g,'Fecha: ').replace(/\b(\d+)globales\b/g,'$1 globales').replace(/\b(\d+)definiciones\b/g,'$1 definiciones').replace(/\*\*Instaladas antes:\*\*(?=\d)/g,'**Instaladas antes:** ');
 fs.writeFileSync(p,text);
}
console.log('Prose and exact invocations normalized.');
