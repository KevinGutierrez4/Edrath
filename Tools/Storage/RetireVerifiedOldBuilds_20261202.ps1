param()
$ErrorActionPreference='Stop'
$workspace='C:\Users\Kevin\EDRARH';$library='D:\EdrathLibrary';$operation=Join-Path $library 'Operations\docs-builds-transfer-20261202-02'
$plan=Get-Content -LiteralPath (Join-Path $operation 'Plan.json') -Raw|ConvertFrom-Json
if((Get-Content -LiteralPath (Join-Path $library 'Library.json') -Raw|ConvertFrom-Json).id -ne '2d561e7f-6452-4464-bb90-c9f63cf8a0e1'){throw 'Wrong library'}
$manifestPath=Join-Path $library 'Packs\old-builds-transfer-20261202-02\Manifest.json'
$verified=Get-Content -LiteralPath (Join-Path $operation 'verify-builds-Result.json') -Raw|ConvertFrom-Json
if(!$verified.success -or (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $verified.manifestSha256){throw 'Verified build receipt mismatch'}
$manifest=Get-Content -LiteralPath $manifestPath -Raw|ConvertFrom-Json
$verifiedUtc=if($manifest.verifiedUtc -is [DateTime]){$manifest.verifiedUtc.ToUniversalTime()}elseif($manifest.verifiedUtc -is [DateTimeOffset]){$manifest.verifiedUtc.UtcDateTime}else{[DateTimeOffset]::Parse([string]$manifest.verifiedUtc).UtcDateTime}
foreach($process in Get-CimInstance Win32_Process|Where-Object {$_.ExecutablePath -and $_.ExecutablePath.StartsWith($workspace+'\Builds\Windows\',[StringComparison]::OrdinalIgnoreCase)}){if(!$process.ExecutablePath.StartsWith($workspace+'\Builds\Windows\'+$plan.keepBuild+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Old distribution is running'}}
function Safe([string]$base,[string]$rel){$p=[IO.Path]::GetFullPath((Join-Path $base $rel));if(!$p.StartsWith($base+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Scope escape'};return $p}
foreach($archive in $manifest.archives){
 $archivePath=Safe $library $archive.usbPath;$info=Get-Item -LiteralPath $archivePath -Force
 if($info.Length -ne $archive.bytes -or $info.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Archive changed after member verification'}
 # The full container and every selected member were just SHA-256 verified. Rehash
 # the container only if a subsequent write invalidated that verification receipt.
 if($info.LastWriteTimeUtc -gt $verifiedUtc.AddSeconds(2)){if((Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $archive.sha256){throw 'Archive changed after verification'}}
}
$items=[Collections.Generic.List[object]]::new()
foreach($row in $manifest.files){
 $parts=$row.originalPath.Split('/')
 if($parts[0] -ne 'Builds' -or $parts[1] -ne 'Windows' -or $parts[2] -eq $plan.keepBuild -or $parts[2] -notin $plan.oldBuilds){throw 'Build selection refused'}
 $items.Add(@{source=(Safe $workspace $row.originalPath);destination=(Safe $library $row.usbPath);row=$row;raw=($row.storage -ne 'zip')})
}
$batches=@();$size=[int][math]::Ceiling($items.Count/8.0)
for($n=0;$n -lt 8;$n++){$lo=$n*$size;$hi=[math]::Min($items.Count-1,($n+1)*$size-1);if($lo -le $hi){$batches+=@{id=('early-build-'+$n);items=@($items[$lo..$hi])}}}
$worker=Join-Path $workspace 'Tools\Storage\RetireRelocatedDocsWorker_20261202.ps1';$staging=Join-Path $workspace 'Docs.local-retirement-20261202-02'
$batches|ForEach-Object -Parallel {& $using:worker -Batch $_ -Operation $using:operation -Workspace $using:workspace -Staging $using:staging} -ThrottleLimit 8
$removed=0;$bytes=[long]0
foreach($batch in $batches){$r=Get-Content -LiteralPath (Join-Path $operation ('RetireResult-'+$batch.id+'.json')) -Raw|ConvertFrom-Json;if(!$r.success){throw 'Incomplete build retirement'};$removed+=$r.removed;$bytes+=$r.bytes}
if($removed -ne $manifest.files.Count){throw 'Retirement count mismatch'}
$proof=@{success=$true;utc=[DateTime]::UtcNow.ToString('o');removed=$removed;bytes=$bytes;manifestSha256=$verified.manifestSha256;files=@($manifest.files|ForEach-Object {@{path=$_.originalPath;sha256=$_.sha256;bytes=$_.bytes}});freeC=([IO.DriveInfo]::new('C')).AvailableFreeSpace}
$proof|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $operation 'EarlyBuildRetirement.json') -Encoding utf8
@{success=$true;removed=$removed;bytes=$bytes;freeC=$proof.freeC}|ConvertTo-Json -Compress
