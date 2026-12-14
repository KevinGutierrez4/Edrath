param()
$ErrorActionPreference='Stop'
$library=$PSScriptRoot
if(!(Test-Path -LiteralPath (Join-Path $library 'Library.json'))){throw 'Run the copy of this script stored in the library root'}
$marker=Get-Content -LiteralPath (Join-Path $library 'Library.json') -Raw|ConvertFrom-Json
if($marker.id -ne '2d561e7f-6452-4464-bb90-c9f63cf8a0e1'){throw 'Wrong library'}
$server=Join-Path $library 'ServeExternalLibrary.py'
$viewerProcesses=@(Get-CimInstance Win32_Process|Where-Object {$_.Name -match '^python(w)?\.exe$' -and $_.CommandLine -and $_.CommandLine.Contains($server) -and $_.CommandLine.Contains('--port 8766')})
foreach($process in $viewerProcesses){Stop-Process -Id $process.ProcessId -ErrorAction SilentlyContinue}
Write-Output 'Library viewer stopped. The removable drive can now be safely ejected using Windows.'
