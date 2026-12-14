param([switch]$NoBrowser)
$ErrorActionPreference='Stop'
$library=$PSScriptRoot
$marker=Get-Content -LiteralPath (Join-Path $library 'Library.json') -Raw|ConvertFrom-Json
if($marker.id -ne '2d561e7f-6452-4464-bb90-c9f63cf8a0e1'){throw 'Wrong library marker'}
$url='http://127.0.0.1:8766/'
$ready=$false
try{$status=Invoke-RestMethod ($url+'api/status') -TimeoutSec 2;$ready=$status.libraryId -eq $marker.id}catch{}
if(!$ready){
 $server=Join-Path $library 'ServeExternalLibrary.py'
 $python=(Get-Command python.exe -ErrorAction Stop).Source
 $arguments=@('"'+$server+'"','--root','"'+$library+'"','--port','8766')
 Start-Process -FilePath $python -ArgumentList $arguments -WindowStyle Hidden
 $deadline=[DateTime]::UtcNow.AddSeconds(60)
 while([DateTime]::UtcNow -lt $deadline){
  try{$status=Invoke-RestMethod ($url+'api/status') -TimeoutSec 2;if($status.libraryId -eq $marker.id){$ready=$true;break}}catch{}
  Start-Sleep -Milliseconds 300
 }
}
if(!$ready){throw 'Library viewer did not become ready; inspect port 8766 and the USB connection'}
if(!$NoBrowser){Start-Process $url}
Write-Output $url
