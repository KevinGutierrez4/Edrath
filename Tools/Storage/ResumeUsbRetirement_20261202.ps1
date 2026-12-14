param()
$ErrorActionPreference='Stop'
$projectRoot='C:\Users\Kevin\EDRARH'
$reviewRoot=Join-Path $projectRoot 'Docs\ExternalLibrary\Transfer_20261202_01'
$usbRoot='D:\EdrathLibrary'
$packId='history-transfer-20261202-01'
$manifestPath=Join-Path $usbRoot ('Packs\'+$packId+'\Manifest.json')
$marker=Get-Content -LiteralPath (Join-Path $usbRoot 'Library.json') -Raw | ConvertFrom-Json
if($marker.id -ne '2d561e7f-6452-4464-bb90-c9f63cf8a0e1'){throw 'Wrong external library'}
$verified=Get-Content -LiteralPath (Join-Path $reviewRoot 'VerifiedCopy.json') -Raw | ConvertFrom-Json
if(!$verified.success){throw 'No verified external copy'}
$sha=[Security.Cryptography.SHA256]::Create()
function FileHash([string]$p){$stream=[IO.File]::OpenRead($p);try{return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','').ToLowerInvariant()}finally{$stream.Dispose()}}
if((FileHash $manifestPath) -ne $verified.manifestSha256){throw 'Verified manifest changed'}
$manifest=Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if(!$manifest.verifiedUtc -or $manifest.files.Count -ne $verified.files){throw 'Incomplete archive'}
$plan=Get-Content -LiteralPath (Join-Path $reviewRoot 'Plan.json') -Raw | ConvertFrom-Json
$allowed=@{};foreach($row in $plan.files){$allowed[$row.path]=$row}
$additionalProtected=Get-Content -LiteralPath (Join-Path $reviewRoot 'AdditionalProtected.json') -Raw | ConvertFrom-Json
$additionalPaths=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach($p in $additionalProtected.files){[void]$additionalPaths.Add($p)}
$ledgerPaths=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach($line in [IO.File]::ReadLines((Join-Path $projectRoot 'ArtDirection\assets.jsonl'))){if(!$line.Trim()){continue};$record=$line|ConvertFrom-Json;foreach($file in @($record.files)+@($record.inputs)){if($file.path){[void]$ledgerPaths.Add($file.path.Replace('\','/'))}};if($record.file.path){[void]$ledgerPaths.Add($record.file.path.Replace('\','/'))}}
# Validate every archive once against its already member-verified container hash.
foreach($archive in $manifest.archives){$p=[IO.Path]::GetFullPath((Join-Path $usbRoot $archive.usbPath));if(!$p.StartsWith($usbRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Archive outside library'};if((FileHash $p) -ne $archive.sha256){throw 'Archive no longer matches verified copy'}}

$completed=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$originalJournal=Join-Path $reviewRoot 'Retirement.jsonl'
foreach($line in [IO.File]::ReadLines($originalJournal)){if($line.Trim()){$row=$line|ConvertFrom-Json;[void]$completed.Add($row.path)}}
$remaining=@($manifest.files|Where-Object{!$completed.Contains($_.originalPath)})
$running=@(Get-CimInstance Win32_Process|Where-Object{$_.ExecutablePath -and $_.ExecutablePath.StartsWith($projectRoot+'\Builds\Windows\',[StringComparison]::OrdinalIgnoreCase)}|ForEach-Object{[IO.Path]::GetDirectoryName($_.ExecutablePath).TrimEnd('\')+'\'}|Select-Object -Unique)
$context=@{ProjectRoot=$projectRoot;ReviewRoot=$reviewRoot;UsbRoot=$usbRoot;PackId=$packId;Allowed=$allowed;LedgerPaths=$ledgerPaths;AdditionalPaths=$additionalPaths;RunningBuildRoots=$running;KeepBuilds=$plan.keepBuilds}
$worker=Join-Path $projectRoot 'Tools\Storage\RetireUsbBatch_20261202.ps1'
$batches=@();$batchSize=[int][math]::Ceiling($remaining.Count/8.0)
for($n=0;$n -lt 8;$n++){$lo=$n*$batchSize;$hi=[math]::Min($remaining.Count-1,($n+1)*$batchSize-1);if($lo -le $hi){$batches+=@{Id=$n;Rows=@($remaining[$lo..$hi])}}}
$batches | ForEach-Object -Parallel { & $using:worker -Batch $_ -Context $using:context } -ThrottleLimit 8
foreach($batch in $batches){$r=Get-Content -LiteralPath (Join-Path $reviewRoot ('WorkerResult-'+$batch.Id+'.json')) -Raw|ConvertFrom-Json;if(!$r.success){throw 'Worker did not complete'}}
$writer=[IO.StreamWriter]::new($originalJournal,$true,[Text.UTF8Encoding]::new($false))
try{foreach($batch in $batches){foreach($line in [IO.File]::ReadLines((Join-Path $reviewRoot ('Retirement-worker-'+$batch.Id+'.jsonl')))){$writer.WriteLine($line)}}}finally{$writer.Dispose()}
$removed=0;$bytes=[long]0;$kept=0
foreach($line in [IO.File]::ReadLines($originalJournal)){$row=$line|ConvertFrom-Json;if($row.status -eq 'archived-external'){$removed++;$bytes+=[long]$row.bytes}else{$kept++}}
$beforeCopy=Get-Content -LiteralPath (Join-Path $reviewRoot 'DiskBefore.json') -Raw|ConvertFrom-Json
$result=@{utc=[DateTime]::UtcNow.ToString('o');success=$true;removed=$removed;logicalBytes=$bytes;kept=$kept;pack=$packId;archivesRetained=$true;directoriesDeleted=0;freeCBefore=$beforeCopy.C.free;freeCAfter=([IO.DriveInfo]::new('C')).AvailableFreeSpace;freeSpaceBaseline='Observed before resumed archival copy; not an isolated deletion benchmark';resumed=$true;workers=8}
$result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $reviewRoot 'RetirementResult.json') -Encoding utf8
$result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $usbRoot ('Packs\'+$packId+'\RetirementResult.json')) -Encoding utf8
$result|ConvertTo-Json -Compress
