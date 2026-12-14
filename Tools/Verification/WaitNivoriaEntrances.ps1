$ErrorActionPreference='Stop'
Set-Location -LiteralPath 'C:/Users/Kevin/EDRARH'
$taskDeadline=(Get-Date).AddMinutes(25)
$taskAnnounced=$false
while($true){
    $taskEditors=@(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object {$_.CommandLine -match 'EDRARH'})
    if($taskEditors.Count -eq 0){break}
    if(-not $taskAnnounced){Write-Output ('Waiting for current Unity work to finish: '+(($taskEditors | Select-Object -ExpandProperty ProcessId)-join ','));$taskAnnounced=$true}
    if((Get-Date)-gt $taskDeadline){throw 'Unity remains occupied; no test launched and no result approved'}
    Start-Sleep -Seconds 5
}
python Tools/Verification/FixNivoriaAscentLandings.py
if($LASTEXITCODE-ne 0){exit $LASTEXITCODE}
node Tools/Verification/RunNivoriaEntrances.cjs play entrances-play-04 'Edrath.Veldrath.Tests.Nivoria(EntranceJourney|ApproachGeometryTests)'
exit $LASTEXITCODE
