$ErrorActionPreference='Stop'
$executable=Join-Path $PSScriptRoot 'Edrath.exe'
if(-not (Test-Path -LiteralPath $executable)){throw 'No se encontro Edrath.exe junto a este lanzador.'}
$reviewRoot=Join-Path $env:LOCALAPPDATA 'Edrath/XalkoraPreview'
$review=Join-Path $reviewRoot ((Get-Date -Format 'yyyyMMdd-HHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,6))
# The player creates the new folder and isolates both campaign and appearance persistence there.
# Nothing is copied from or written to the normal campaign save.
New-Item -ItemType Directory -Path $reviewRoot -Force | Out-Null
Write-Host 'Abriendo XalKora en una partida de revision aislada. Tu campana original se conserva.'
$argumentList=@('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-edrath-xalkora-preview',('"'+$review+'"'))
Start-Process -FilePath $executable -ArgumentList $argumentList -WorkingDirectory $PSScriptRoot
