param($Batch,$Context)
$ErrorActionPreference='Stop'
$projectRoot=$Context.ProjectRoot;$reviewRoot=$Context.ReviewRoot;$usbRoot=$Context.UsbRoot;$packId=$Context.PackId
$allowed=$Context.Allowed;$ledgerPaths=$Context.LedgerPaths;$additionalPaths=$Context.AdditionalPaths;$runningBuildRoots=$Context.RunningBuildRoots;$plan=@{keepBuilds=$Context.KeepBuilds}
$batchId=$Batch.Id;$manifest=@{files=$Batch.Rows};$sha=[Security.Cryptography.SHA256]::Create()
function FileHash([string]$p){$stream=[IO.File]::OpenRead($p);try{return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','').ToLowerInvariant()}finally{$stream.Dispose()}}
$journalPath=Join-Path $reviewRoot ('Retirement-worker-'+$batchId+'.jsonl')
if(Test-Path -LiteralPath $journalPath){throw 'Fresh worker journal required'}
$journal=[IO.StreamWriter]::new($journalPath,$false,[Text.UTF8Encoding]::new($false));$journal.AutoFlush=$true
$checkedDirs=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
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
  if(([DateTime]::UtcNow-$lastUpdate).TotalSeconds -ge 5){@{stage='retire-verified';removed=$removed;logicalBytes=$bytes;kept=$kept;total=$manifest.files.Count;last=$relative}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $reviewRoot ('Progress-worker-'+$batchId+'.json')) -Encoding utf8;$lastUpdate=[DateTime]::UtcNow}
 }
}finally{$journal.Dispose();$sha.Dispose()}
@{id=$batchId;success=$true;removed=$removed;bytes=$bytes;kept=$kept}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $reviewRoot ('WorkerResult-'+$batchId+'.json')) -Encoding utf8
