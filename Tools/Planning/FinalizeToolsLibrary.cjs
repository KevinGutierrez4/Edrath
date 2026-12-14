// Final documentation corrections, observations and source-integrity check; no game changes.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),cp=require('child_process');
const base='Docs/DevelopmentRoadmap/ToolsLibrary',ev=base+'/Evidence';
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const put=(p,v)=>fs.writeFileSync(p,JSON.stringify(v,null,2)+'\n',{flag:'wx'});
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
if(fs.existsSync(ev+'/EnvironmentObserved-02.json'))throw Error('Fresh completion required');
const observed=read(ev+'/EnvironmentObserved.json');
const extensions=fs.readdirSync('C:/Users/Kevin/.vscode/extensions',{withFileTypes:true}).filter(x=>x.isDirectory()).flatMap(x=>{const dir=path.join('C:/Users/Kevin/.vscode/extensions',x.name),p=path.join(dir,'package.json');if(!fs.existsSync(p))return[];const j=read(p);return[{name:j.name,publisher:j.publisher,version:j.version,path:dir}];});
const lfs=cp.spawnSync('git',['lfs','version'],{encoding:'utf8',timeout:30000,windowsHide:true});
put(ev+'/EnvironmentObserved-02.json',{utc:new Date().toISOString(),commands:observed.commands,extensions,editorVersion:observed.editorVersion,packages:observed.packages,nodeVersion:process.version,gitLfs:{exitCode:lfs.status,stdout:lfs.stdout?.trim(),stderr:lfs.stderr?.trim(),error:lfs.error?.message},limitations:['Original EnvironmentObserved.json used PowerShell ConvertFrom-Json which rejected case-distinct envFile/envfile extension keys; its extension list is not authoritative. This second inventory uses Node JSON parsing and succeeds.','PATH and registry observations do not rule out portable applications.','Registry/CLI versions from the preceding read-only observations are documented in ExternalToolsGuide; no program was installed.']});
if(lfs.status!==0||!lfs.stdout.includes('3.7.1'))throw Error('Review actual Git LFS result before editing docs');
function replace(file,oldValue,newValue){let text=fs.readFileSync(file,'utf8');if(!text.includes(oldValue))throw Error('Expected text not found in '+file);fs.writeFileSync(file,text.replace(oldValue,newValue));}
replace('Tools/Planning/ToolLibraryData.cjs','com.unity.test-framework@1.4','com.unity.test-framework@1.7');
replace(base+'/ToolsInventory.md','com.unity.test-framework@1.4','com.unity.test-framework@1.7');
replace(base+'/ToolsInventory.md','Configuración no modificada; validar versión antes de adoptar','Instalado3.7.1; actualización de seguridad recomendada, no realizada');
replace(base+'/ExternalToolsGuide.md','No se comprobó aquí la versión local de LFS ni se migró historia.','La comprobación posterior devolvió **git-lfs3.7.1**. El proveedor recomienda actualizar a3.8.1 por correcciones de seguridad; se deja la actualización como intervención pendiente, sin instalar ni migrar historia. [Release oficial](https://github.com/git-lfs/git-lfs/releases/tag/v3.8.1).');
replace(base+'/PendingApprovals.md','Sin configurar','LFS3.7.1 detectado; revisar actualización3.8.1 antes de adoptar; sin configurar');
replace(base+'/FinalReport.md','Wwise403 impidió confirmar precios/versiones; licencias/API no heredadas por la skill.','Wwise403 impidió confirmar precios/versiones; GitLFS3.7.1 necesita revisar la actualización de seguridad3.8.1 indicada por el proveedor; licencias/API no heredadas por la skill.');
const docs=fs.readdirSync(base).filter(f=>f.endsWith('.md'));
for(const file of docs){const p=base+'/'+file;let text=fs.readFileSync(p,'utf8');text=text.replace(/([\p{L}])(?=\d)/gu,'$1 ').replace(/(\d)(?=[\p{L}])/gu,'$1 ');fs.writeFileSync(p,text);}
// The spacing pass also touches product/version labels and prose only; restore URL/path/code-like identifiers.
for(const file of docs){const p=base+'/'+file;let text=fs.readFileSync(p,'utf8');text=text.replace(/\]\(([^)]+)\)/g,(_,url)=>']('+url.replace(/ /g,'')+')');
 // Backtick inline names are exact invocations; derive from audited names rather than prose normalization.
 const skills=read(ev+'/InstalledSkillsAfter.json').skills;for(const s of skills){const spaced=s.explicitInvocation.replace(/([\p{L}])(?=\d)/gu,'$1 ').replace(/(\d)(?=[\p{L}])/gu,'$1 ');text=text.replaceAll('`'+spaced+'`','`'+s.explicitInvocation+'`');}
 fs.writeFileSync(p,text);
}
const snapshot=read('Docs/DevelopmentRoadmap/Evidence/BuildSourceSnapshot-03.json');
const changed=snapshot.files.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256);
const checkpoint=read('.phase-backups/Phase1IdentityClosed_20261108_01/Manifest.json');
const protectedSource=checkpoint.manifest.filter(f=>/^(Assets|Packages|ProjectSettings)\//.test(f.path)||/GDD.*readonly|Sources\/Checklist_Maestro_Definitivo/.test(f.path));
const protectedChanged=protectedSource.filter(f=>!fs.existsSync(f.path)||sha(f.path)!==f.sha256);
const currentGame=[];const visit=p=>{for(const e of fs.readdirSync(p,{withFileTypes:true})){const f=p+'/'+e.name;if(e.isDirectory())visit(f);else currentGame.push(f);}};['Assets','Packages','ProjectSettings'].forEach(visit);
const priorGame=new Set(protectedSource.filter(f=>/^(Assets|Packages|ProjectSettings)\//.test(f.path)).map(f=>f.path)),added=currentGame.filter(p=>!priorGame.has(p));
put(ev+'/GameSourceUnchanged.json',{utc:new Date().toISOString(),buildSnapshot:'../Evidence/BuildSourceSnapshot-03.json',buildFiles:snapshot.files.length,buildDifferences:changed,fullCheckpoint:'.phase-backups/Phase1IdentityClosed_20261108_01/Manifest.json',allGameFilesIncludingEditorAndGdd:protectedSource.length,protectedDifferences:protectedChanged,newGameFiles:added,success:!changed.length&&!protectedChanged.length&&!added.length});
if(changed.length||protectedChanged.length||added.length)throw Error('Game source changed');
put(ev+'/ReadOnlyPluginObservations.json',{date:'2026-11-08',method:'Read-only plugin search/dependency calls performed during the audit. No install/connect/grant or outbound user message.',results:[{query:'GitHub',name:'GitHub',pluginId:'plugin_connector_1p_1a69035c238881919c4190932b2df699',installed:false,requiredConnector:'connector_76869538009648d5b282a4bb21c3d157',enterpriseDependency:'no_unique_canonical'},{query:'Blender',results:[]},{query:'Unity',result:'Databricks Genie',relevant:false},{query:'audio sound music',name:'Descript',pluginId:'plugin_asdk_app_69f0dc45f6048191876c14c1016fe778',installed:false},{query:'audio sound music',name:'fal',pluginId:'plugin_asdk_app_6a19d5012d308191a00a48780f7dcdcc',installed:false}],limitations:['This is a concise record of observed tool responses, not a full export of connector permissions.','An initial dependency query used an unsupported plugin_id field; corrected to plugin_reference. No account state changed.']});
console.log(JSON.stringify({extensions:extensions.length,gitLfs:lfs.stdout.trim(),sourceProtected:protectedSource.length,buildFiles:snapshot.files.length,gameAdded:added.length,gameChanged:protectedChanged.length}));
