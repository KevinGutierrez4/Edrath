// Rebuild prose from original structured data; preserve identifiers, paths, commits and prior evidence.
const fs=require('fs'),path=require('path'),cp=require('child_process');
const base='Docs/DevelopmentRoadmap/ToolsLibrary',draft='Temp/ToolsLibraryDocReview-20261108-02';
if(!fs.existsSync('.phase-backups/ToolsLibraryClosed_20261108_01/Manifest.json'))throw Error('Prior document backup required');
if(fs.existsSync(draft))throw Error('Fresh review required');
cp.execFileSync(process.execPath,['Tools/Planning/BuildToolsLibrary.cjs',draft],{stdio:'pipe',windowsHide:true});
const units='globales|definiciones|rutas|nombres|skills|archivos|objetivos|fases|reglas|habilitadas|errores|casos|filas|mazmorras|instalaciones|carpetas|segundos|días|USD';
for(const file of fs.readdirSync(draft).filter(f=>f.endsWith('.md'))){let text=fs.readFileSync(draft+'/'+file,'utf8');
 text=text.replace(new RegExp('\\b(\\d+)('+units+')\\b','g'),'$1 $2').replaceAll('Fecha2026','Fecha: 2026').replaceAll('Fecha:2026','Fecha: 2026').replaceAll('**Instaladas antes:**93','**Instaladas antes:** 93');
 // Quoted metadata contains paths relative to the original SKILL directory, not this catalog.
 if(file==='SkillsCatalog.md')text=text.split('\n').map(line=>line.startsWith('| `$')?line.replace(/\[([^\]]+)\]\((?!https?:|#)([^)]+)\)/g,'$1 (archivo relativo a la skill: $2)'):line).join('\n');
 text=text.replaceAll('Evidence/LibraryValidation.json','Evidence/LibraryValidation-02.json').replaceAll('Evidence/ToolingCheckpoint.json','Evidence/ToolingCheckpoint-02.json');
 text=text.replace('Configuración no modificada; validar versión antes de adoptar','Instalado3.7.1; actualización de seguridad recomendada, no realizada');
 text=text.replace('No se comprobó aquí la versión local de LFS ni se migró historia.','La comprobación posterior devolvió **git-lfs3.7.1**. El proveedor recomienda actualizar a3.8.1 por correcciones de seguridad; se deja como intervención pendiente, sin instalar ni migrar historia. [Release oficial](https://github.com/git-lfs/git-lfs/releases/tag/v3.8.1).');
 text=text.replace('Sin configurar','LFS3.7.1 detectado; revisar actualización3.8.1 antes de adoptar; sin configurar');
 text=text.replace('Wwise403 impidió confirmar precios/versiones; licencias/API no heredadas por la skill.','Wwise403 impidió confirmar precios/versiones; Git LFS3.7.1 requiere revisar la actualización de seguridad3.8.1 del proveedor; licencias/API no heredadas por la skill.');
 if(file==='FinalReport.md')text=text.replace('Se aplicaron alternativas de solo lectura','La primera validación documental detectó enlaces de referencias trasladadas fuera de su skill; se corrigieron sin modificar los originales y se conserva LibraryValidation.json como intento fallido. Se aplicaron alternativas de solo lectura');
 if(file==='SkillsCatalog.md')text+='\nAuditoría adicional:489 enlaces Markdown de los SKILL instalados; dos rutas inexistentes pertenecen a un ejemplo de plantilla en skill-creator, no a referencias obligatorias de esa skill. No se cambiaron archivos globales para repararlas. [Detalle estático](Evidence/InstalledReferenceAudit.json).\n';
 if(file==='ExternalToolsGuide.md')text+='\n[Observaciones locales finales](Evidence/EnvironmentObserved-02.json), [búsquedas de apps](Evidence/ReadOnlyPluginObservations.json). La primera sonda de extensiones PowerShell no distinguió envFile/envfile y su lista se descarta; la segunda usa JSON de Node y preserva ambas claves.\n';
 fs.writeFileSync(base+'/'+file,text);
}
// Verify exact immutable source identifiers in the final prose, not just numeric totals.
const repos=JSON.parse(fs.readFileSync(base+'/Evidence/Repositories-20261108-01/repositories.json','utf8')).repositories;
const catalog=fs.readFileSync(base+'/SkillsCatalog.md','utf8');for(const r of repos)if(!catalog.includes('| '+r.commit+' |'))throw Error('Commit identifier not preserved');
console.log('Eight documents regenerated from original metadata with exact commits and paths.');
