const fs=require('fs'),path=require('path'),crypto=require('crypto');
const base='.phase-evidence/XalkoraDungeonCompletion_20261208',run=process.argv[2],folder='Builds/Windows/edrath-f11-archipelago-cumulative-20261208-03';
if(!/^completion-native-\d+$/.test(run||''))throw Error('Explicit verified run required');const receipt=JSON.parse(fs.readFileSync(`${base}/Native/${run}.receipt.json`));
const hashes=JSON.parse(fs.readFileSync(base+'/FinalHashAudit.json')),png=JSON.parse(fs.readFileSync(base+'/PngIntegrity.json')),links=JSON.parse(fs.readFileSync(base+'/GalleryLinks.json'));
if(!receipt.success||!JSON.parse(fs.readFileSync(base+'/InteractivePreview-01.receipt.json')).success||!fs.existsSync(base+'/ImplementationReport.md')||[...hashes,...png,...links].some(r=>!r.pass_))throw Error('Required evidence failed');
if(fs.existsSync(folder+'/LEEME-XALKORA.md'))throw Error('Already delivered; preserve release');
const script=`$ErrorActionPreference = 'Stop'
$project = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$null = New-Item -ItemType Directory -Force -Path (Join-Path $project '.phase-evidence/ReviewSessions')
$review = Join-Path $project ('.phase-evidence/ReviewSessions/Xalkora-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$env:EDRATH_F11_ARCHIPELAGO = '1'
$env:EDRATH_F11_ART = '1'
$env:EDRATH_F11_REVIEW = '1'
Start-Process -FilePath (Join-Path $PSScriptRoot 'Edrath.exe') -WorkingDirectory $project -ArgumentList @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-edrath-xalkora-play',('"' + $review + '"'),'-logFile',('"' + $review + '.Player.log"'))
`;
fs.writeFileSync(folder+'/Ver-Xalkora.ps1',script.replace(/\n/g,'\r\n'));
fs.writeFileSync(folder+'/Ver-Xalkora.cmd','@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Ver-Xalkora.ps1"\r\n');
fs.writeFileSync(folder+'/LEEME-XALKORA.md',`# Edrath: El Último Mandato — Xal’Kora\n\n8 diciembre2026.\n\n- Edrath.exe: campaña acumulativa normal y tus partidas habituales. Xal’Kora conserva sus requisitos de acceso desde Nivoria.\n- Ver-Xalkora.cmd: revisión interactiva directa, nueva partida aislada de nivel20, prerrequisitos anteriores y consumibles preparados. Los cuatro guardianes regionales siguen vivos; las victorias y recompensas F11 deben obtenerse jugando. No cambia tu partida habitual. Cada inicio crea un directorio nuevo en .phase-evidence/ReviewSessions/.\n- Informe: ../../../${base}/ImplementationReport.md\n- Galería: ../../../${base}/Gallery.html\n\n${receipt.result.checks} comprobaciones nativas, cero errores de ejecución. Arte y balance humano pendientes; F11 abierta. Las capturas de cámara no incluyen el HUD Canvas. Sin F12. No se eliminaron las entregas anteriores.\n`);
const managed=folder+'/Edrath_Data/Managed',binaryPaths=[folder+'/Edrath.exe',...fs.readdirSync(managed).filter(n=>/^Edrath\..*\.dll$/.test(n)||n==='Assembly-CSharp.dll').map(n=>managed+'/'+n)],files=binaryPaths.map(p=>({path:p,bytes:fs.statSync(p).size,sha256:crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex')}));
fs.writeFileSync(base+'/LocalRelease.json',JSON.stringify({date:new Date().toISOString(),run,folder,files,phaseClosed:false,humanArtApproved:false},null,2));
fs.renameSync(folder+'/.xalkora-unpublished-review.json',base+'/UnpublishedMarker-at-delivery.json');console.log(JSON.stringify({delivered:folder,files}));
