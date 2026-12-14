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
$resultPath=Join-Path $reviewRoot 'Retirement.jsonl'
if(Test-Path -LiteralPath $resultPath){throw 'Fresh retirement journal required'}
$journal=[IO.StreamWriter]::new($resultPath,$false,[Text.UTF8Encoding]::new($false));$journal.AutoFlush=$true
$checkedDirs=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$runningBuildRoots=@(Get-CimInstance Win32_Process | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($projectRoot+'\Builds\Windows\',[StringComparison]::OrdinalIgnoreCase) } | ForEach-Object { [IO.Path]::GetDirectoryName($_.ExecutablePath).TrimEnd('\')+'\' } | Select-Object -Unique)
$freeBefore=([IO.DriveInfo]::new('C')).AvailableFreeSpace
$removed=0;$bytes=0;$kept=0;$done=0;$lastUpdate=[DateTime]::UtcNow
try{
 foreach($entry in $manifest.files){
  if(!$allowed.ContainsKey($entry.originalPath)){throw 'Path absent from reviewed plan'}
  $row=$allowed[$entry.originalPath]
  $relative=$entry.originalPath.Replace('\','/')
  if($relative -notmatch '^(Docs/|\.phase-backups/|Builds/Windows/)'){throw 'Outside authorized historical scope'}
  if($relative.StartsWith('Docs/ExternalLibrary/') -or $relative -match '(?i)GDD|Checklist|BeforeMetadata'){$kept++;$journal.WriteLine((@{path=$relative;status='kept';reason='protected document'}|ConvertTo-Json -Compress));continue}
  foreach($keep in $plan.keepBuilds){if($relative.StartsWith(('Builds/Windows/'+$keep+'/'),[StringComparison]::OrdinalIgnoreCase)){throw 'Retained build selected'}}
  $source=[IO.Path]::GetFullPath((Join-Path $projectRoot $relative))
  if(!$source.StartsWith($projectRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Source outside explicit workspace'}
  if(@($runningBuildRoots | Where-Object { $source.StartsWith($_,[StringComparison]::OrdinalIgnoreCase) }).Count -gt 0){$kept++;$journal.WriteLine((@{path=$relative;status='kept';reason='running distribution'}|ConvertTo-Json -Compress));continue}
  if($ledgerPaths.Contains($relative) -or $additionalPaths.Contains($relative)){$kept++;$journal.WriteLine((@{path=$relative;status='kept';reason='registered artwork or input'}|ConvertTo-Json -Compress));continue}
  if(![IO.File]::Exists($source)){$kept++;$journal.WriteLine((@{path=$relative;status='already-absent'}|ConvertTo-Json -Compress));continue}
  $directory=[IO.Path]::GetDirectoryName($source)
  while($directory -ne $projectRoot){
   if($checkedDirs.Contains($directory)){break}
   if((Get-Item -LiteralPath $directory -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse directory refused'}
   [void]$checkedDirs.Add($directory);$directory=[IO.Path]::GetDirectoryName($directory)
  }
  $item=Get-Item -LiteralPath $source -Force
  if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse file refused'}
  if($item.Length -ne $entry.bytes -or (FileHash $source) -ne $entry.sha256){$kept++;$journal.WriteLine((@{path=$relative;status='kept';reason='source changed'}|ConvertTo-Json -Compress));continue}
  if($entry.storage -ne 'zip'){
   $destination=[IO.Path]::GetFullPath((Join-Path $usbRoot $entry.usbPath))
   if(!$destination.StartsWith($usbRoot+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Destination outside library'}
   if((FileHash $destination) -ne $entry.sha256){throw 'External file failed last verification'}
  }
  # Only reviewed individual files with a verified external equivalent are retired.
  Remove-Item -LiteralPath $source -Force -ErrorAction Stop
  if([IO.File]::Exists($source)){throw 'Original still exists after removal'}
  $removed++;$bytes+=$entry.bytes;$done++
  $journal.WriteLine((@{path=$relative;sha256=$entry.sha256;bytes=$entry.bytes;status='archived-external';pack=$packId}|ConvertTo-Json -Compress))
  if(([DateTime]::UtcNow-$lastUpdate).TotalSeconds -ge 5){@{stage='retire-verified';removed=$removed;logicalBytes=$bytes;kept=$kept;total=$manifest.files.Count;last=$relative}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $reviewRoot 'Progress.json') -Encoding utf8;$lastUpdate=[DateTime]::UtcNow}
 }
}finally{$journal.Dispose();$sha.Dispose()}
$result=@{utc=[DateTime]::UtcNow.ToString('o');success=$true;removed=$removed;logicalBytes=$bytes;kept=$kept;pack=$packId;archivesRetained=$true;directoriesDeleted=0;freeCBefore=$freeBefore;freeCAfter=([IO.DriveInfo]::new('C')).AvailableFreeSpace}
$result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $reviewRoot 'RetirementResult.json') -Encoding utf8
$result|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $usbRoot ('Packs\'+$packId+'\RetirementResult.json')) -Encoding utf8
$result|ConvertTo-Json -Compress
