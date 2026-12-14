param([ValidateSet('switch','retire')][string]$Mode)
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH').TrimEnd('\')
$library=[IO.Path]::GetFullPath('D:\EdrathLibrary').TrimEnd('\')
$operation=Join-Path $library 'Operations\docs-builds-transfer-20261202-02'
$staging=Join-Path $workspace 'Docs.local-retirement-20261202-02'
$docs=Join-Path $workspace 'Docs'
$externalDocs=Join-Path $library 'Project\Docs'
$marker=Get-Content -LiteralPath (Join-Path $library 'Library.json') -Raw|ConvertFrom-Json
if($marker.id -ne '2d561e7f-6452-4464-bb90-c9f63cf8a0e1'){throw 'Wrong removable library'}
$plan=Get-Content -LiteralPath (Join-Path $operation 'Plan.json') -Raw|ConvertFrom-Json
if([IO.Path]::GetFullPath($plan.projectRoot).TrimEnd('\') -ne $workspace){throw 'Workspace mismatch'}
function Safe([string]$base,[string]$rel){
 $result=[IO.Path]::GetFullPath((Join-Path $base $rel))
 if(!$result.StartsWith($base+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Path escapes authorized root'}
 return $result
}
$hash=[Security.Cryptography.SHA256]::Create()
function HashFile([string]$p){$s=[IO.File]::OpenRead($p);try{return [BitConverter]::ToString($hash.ComputeHash($s)).Replace('-','').ToLowerInvariant()}finally{$s.Dispose()}}
$docManifest=Join-Path $library 'Packs\project-docs-live-20261202-02\Manifest.json'
$buildManifest=Join-Path $library 'Packs\old-builds-transfer-20261202-02\Manifest.json'
foreach($pair in @(@('verify-docs-Result.json',$docManifest),@('verify-builds-Result.json',$buildManifest))){
 $verified=Get-Content -LiteralPath (Join-Path $operation $pair[0]) -Raw|ConvertFrom-Json
 if(!$verified.success -or (HashFile $pair[1]) -ne $verified.manifestSha256){throw 'Verified receipt missing or changed'}
}
$dm=Get-Content -LiteralPath $docManifest -Raw|ConvertFrom-Json
$bm=Get-Content -LiteralPath $buildManifest -Raw|ConvertFrom-Json
if(!$dm.verifiedUtc -or !$bm.verifiedUtc){throw 'Incomplete verification'}
if($Mode -eq 'switch'){
 if(Test-Path -LiteralPath $staging){throw 'Staging path already exists; inspect before retry'}
 $item=Get-Item -LiteralPath $docs -Force
 if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Docs already redirected'}
 if(!$staging.StartsWith($workspace+'\') -or !$externalDocs.StartsWith($library+'\Project\')){throw 'Move scope refused'}
 if(![IO.Directory]::Exists($externalDocs)){throw 'Verified external documents absent'}
 $actual=@([IO.Directory]::EnumerateFiles($docs,'*',[IO.SearchOption]::AllDirectories))
 if($actual.Count -ne $plan.docs.Count){throw 'Source directory changed since verification'}
 # Move only this explicit, checked directory within the workspace, then publish its junction.
 Move-Item -LiteralPath $docs -Destination $staging -ErrorAction Stop
 try {New-Item -ItemType Junction -Path $docs -Target $externalDocs -ErrorAction Stop|Out-Null}
 catch {if(!(Test-Path -LiteralPath $docs)){Move-Item -LiteralPath $staging -Destination $docs};throw}
 $link=Get-Item -LiteralPath $docs -Force
 if($link.LinkType -ne 'Junction' -or $link.Target -ne $externalDocs){throw 'Unexpected junction target'}
 foreach($entry in $dm.files|Where-Object {$_.originalPath -match 'GDD.*readonly\.txt$|DefinitiveMasterChecklist\.md$|Checklist_Maestro_Definitivo_.*original\.txt$'}){
  if((HashFile (Safe $workspace $entry.originalPath)) -ne $entry.sha256){throw 'Authoritative document mismatch through junction'}
 }
 @{success=$true;utc=[DateTime]::UtcNow.ToString('o');link=$docs;target=$externalDocs;staging=$staging}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $operation 'JunctionResult.json') -Encoding utf8
 Write-Output 'External Docs junction verified; originals retained in retirement staging.'
} else {
 $link=Get-Item -LiteralPath $docs -Force
 if($link.LinkType -ne 'Junction' -or $link.Target -ne $externalDocs){throw 'Expected Docs junction is absent'}
 if(!(Test-Path -LiteralPath (Join-Path $operation 'JunctionResult.json'))){throw 'Cutover receipt absent'}
 if((Get-Item -LiteralPath $staging -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Retirement source must be a real local directory'}
 $running=@(Get-CimInstance Win32_Process|Where-Object {$_.ExecutablePath -and $_.ExecutablePath.StartsWith($workspace+'\Builds\Windows\',[StringComparison]::OrdinalIgnoreCase)}|Select-Object -ExpandProperty ExecutablePath)
 foreach($p in $running){if(!$p.StartsWith($workspace+'\Builds\Windows\'+$plan.keepBuild+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'An old distribution is still running'}}
 foreach($verifiedPack in @($bm,$dm)){
  $verifiedUtc=if($verifiedPack.verifiedUtc -is [DateTime]){$verifiedPack.verifiedUtc.ToUniversalTime()}elseif($verifiedPack.verifiedUtc -is [DateTimeOffset]){$verifiedPack.verifiedUtc.UtcDateTime}else{[DateTimeOffset]::Parse([string]$verifiedPack.verifiedUtc).UtcDateTime}
  foreach($a in $verifiedPack.archives){
   $archivePath=Safe $library $a.usbPath;$info=Get-Item -LiteralPath $archivePath -Force
   if($info.Length -ne $a.bytes -or $info.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Verified archive metadata changed'}
   if($info.LastWriteTimeUtc -gt $verifiedUtc.AddSeconds(2)){if((HashFile $archivePath) -ne $a.sha256){throw 'Verified archive content changed'}}
  }
 }
 $items=[Collections.Generic.List[object]]::new()
 foreach($row in $dm.files){
  if(!$row.originalPath.StartsWith('Docs/')){throw 'Document manifest scope refused'}
  $items.Add(@{source=(Safe $staging $row.originalPath.Substring(5));destination=(Safe $library $row.usbPath);row=$row;raw=($row.storage -ne 'zip')})
 }
 foreach($row in $bm.files){
  $parts=$row.originalPath.Split('/')
  if($parts[0] -ne 'Builds' -or $parts[1] -ne 'Windows' -or $parts[2] -eq $plan.keepBuild -or $parts[2] -notin $plan.oldBuilds){throw 'Build scope refused'}
  $items.Add(@{source=(Safe $workspace $row.originalPath);destination=(Safe $library $row.usbPath);row=$row;raw=($row.storage -ne 'zip')})
 }
 $worker=Join-Path $workspace 'Tools\Storage\RetireRelocatedDocsWorker_20261202.ps1'
 $batchSize=[int][math]::Ceiling($items.Count/8.0);$batches=@()
 for($i=0;$i -lt 8;$i++){$lo=$i*$batchSize;$hi=[math]::Min($items.Count-1,($i+1)*$batchSize-1);if($lo -le $hi){$batches+=@{id=$i;items=@($items[$lo..$hi])}}}
 $batches|ForEach-Object -Parallel {& $using:worker -Batch $_ -Operation $using:operation -Workspace $using:workspace -Staging $using:staging} -ThrottleLimit 8
 $removed=0;$bytes=[long]0
 foreach($batch in $batches){$r=Get-Content -LiteralPath (Join-Path $operation ('RetireResult-'+$batch.id+'.json')) -Raw|ConvertFrom-Json;if(!$r.success){throw 'Retirement worker failed'};$removed+=$r.removed;$bytes+=$r.bytes}
 # Remove empty directories only. Never recursively delete or traverse the new Docs junction.
 foreach($base in @($staging)+@($plan.oldBuilds|ForEach-Object {Safe $workspace ('Builds/Windows/'+$_)})){
  if(!$base.StartsWith($workspace+'\',[StringComparison]::OrdinalIgnoreCase) -or $base -eq $docs -or $base -eq (Join-Path $workspace ('Builds\Windows\'+$plan.keepBuild))){throw 'Directory scope refused'}
  if(!(Test-Path -LiteralPath $base)){continue}
  if((Get-Item -LiteralPath $base -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in retirement root'}
  $dirs=@([IO.Directory]::EnumerateDirectories($base,'*',[IO.SearchOption]::AllDirectories))|Sort-Object Length -Descending
  foreach($directory in $dirs){[IO.Directory]::Delete($directory,$false)}
  [IO.Directory]::Delete($base,$false)
 }
 $buildRoot=Join-Path $workspace 'Builds\Windows'
 $emptyCollections=0
 foreach($candidate in Get-ChildItem -LiteralPath $buildRoot -Directory -Force){
  if($candidate.Name -eq $plan.keepBuild){continue}
  $base=[IO.Path]::GetFullPath($candidate.FullName)
  if(!$base.StartsWith($buildRoot+'\',[StringComparison]::OrdinalIgnoreCase) -or $candidate.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected old build path'}
  if(@([IO.Directory]::EnumerateFiles($base,'*',[IO.SearchOption]::AllDirectories)).Count -gt 0){throw 'Unplanned file remains in an old build; preserved'}
  $children=@([IO.Directory]::EnumerateDirectories($base,'*',[IO.SearchOption]::AllDirectories))|Sort-Object Length -Descending
  foreach($child in $children){if((Get-Item -LiteralPath $child -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected nested link'};[IO.Directory]::Delete($child,$false)}
  [IO.Directory]::Delete($base,$false);$emptyCollections++
 }
 @{success=$true;removed=$removed;logicalBytes=$bytes;utc=[DateTime]::UtcNow.ToString('o');freeC=([IO.DriveInfo]::new('C')).AvailableFreeSpace;freeD=([IO.DriveInfo]::new('D')).AvailableFreeSpace;keepBuild=$plan.keepBuild;oldBuildCollections=$plan.oldBuilds.Count;additionalEmptyCollectionsRemoved=$emptyCollections;recursiveDelete=$false}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $operation 'RetirementResult.json') -Encoding utf8
 Get-Content -LiteralPath (Join-Path $operation 'RetirementResult.json') -Raw
}
$hash.Dispose()
