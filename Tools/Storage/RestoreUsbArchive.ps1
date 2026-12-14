param([Parameter(Mandatory=$true)][string]$ProjectRoot,[Parameter(Mandatory=$true)][string]$PackId,[string]$OriginalPath,[string]$OriginalPrefix,[switch]$VerifyOnly)
$ErrorActionPreference='Stop'
if($PackId -notmatch '^[a-z0-9-]+$'){throw 'Invalid pack id'}
$libraryRoot=[IO.Path]::GetFullPath($PSScriptRoot)
$marker=Get-Content -LiteralPath (Join-Path $libraryRoot 'Library.json') -Raw | ConvertFrom-Json
if($marker.id -ne '2d561e7f-6452-4464-bb90-c9f63cf8a0e1'){throw 'Wrong USB library'}
$projectPath=[IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
if(!(Test-Path -LiteralPath (Join-Path $projectPath 'Assets')) -or !(Test-Path -LiteralPath (Join-Path $projectPath 'ProjectSettings'))){throw 'Explicit existing Unity project required'}
$manifestPath=Join-Path $libraryRoot ('Packs/'+$PackId+'/Manifest.json')
$manifest=Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if($manifest.format -eq 'verified-files-and-zip' -and !$manifest.verifiedUtc){throw 'Pack has not passed full verification'}
function SafePath([string]$base,[string]$relative){$target=[IO.Path]::GetFullPath((Join-Path $base $relative));if(!$target.StartsWith($base.TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Path escapes its root'};return $target}
function StreamHash([IO.Stream]$stream){$hasher=[Security.Cryptography.SHA256]::Create();try{return [BitConverter]::ToString($hasher.ComputeHash($stream)).Replace('-','').ToLowerInvariant()}finally{$hasher.Dispose()}}
function FileHash([string]$name){$stream=[IO.File]::OpenRead($name);try{return StreamHash $stream}finally{$stream.Dispose()}}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$selection=@($manifest.files|Where-Object {(!$OriginalPath -or $_.originalPath -eq $OriginalPath) -and (!$OriginalPrefix -or $_.originalPath.StartsWith($OriginalPrefix.TrimEnd('/')+'/',[StringComparison]::OrdinalIgnoreCase))})
if(!$selection.Count -and ($OriginalPath -or $OriginalPrefix)){throw 'Requested original path is not in pack'}
$neededArchives=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach($entry in $selection){if($entry.storage -eq 'zip'){[void]$neededArchives.Add($entry.usbPath)}}
foreach($archive in $manifest.archives){if(!$neededArchives.Contains($archive.usbPath)){continue};$archiveFile=SafePath $libraryRoot $archive.usbPath;if((FileHash $archiveFile) -ne $archive.sha256){throw "Archive hash mismatch: $archiveFile"}}
$docsLink=Get-Item -LiteralPath (Join-Path $projectPath 'Docs') -Force -ErrorAction SilentlyContinue
$externalDocs=$null
if($docsLink -and $docsLink.Attributes -band [IO.FileAttributes]::ReparsePoint){
 $expected=Join-Path $libraryRoot 'Project\Docs'
 if($docsLink.LinkType -ne 'Junction' -or $docsLink.Target -ne $expected){throw 'Unexpected Docs link; restoration refused'}
 $externalDocs=$expected
}
if(!$VerifyOnly){
 $missingByDrive=@{}
 foreach($entry in $selection){
  $candidate=SafePath $projectPath $entry.originalPath
  if($externalDocs -and $entry.originalPath.StartsWith('Docs/')){$effective=SafePath $externalDocs $entry.originalPath.Substring(5)}else{$effective=$candidate}
  $drive=[IO.Path]::GetPathRoot($effective)
  if(![IO.File]::Exists($candidate)){$missingByDrive[$drive]+=[long]$entry.bytes}
 }
 foreach($drive in $missingByDrive.Keys){$free=([IO.DriveInfo]::new($drive)).AvailableFreeSpace;if($missingByDrive[$drive]+536870912 -gt $free){throw ('Not enough space on '+$drive+' for this selection. Restore a smaller folder.') }}
}
$opened=@{};$restored=0;$present=0;$verified=0
try{
 foreach($entry in $selection){
  if($entry.originalPath -notmatch '^(Docs/|\.phase-backups/|Builds/Windows/)'){throw 'Restore scope refused'}
  $target=SafePath $projectPath $entry.originalPath
  if(!$VerifyOnly -and [IO.File]::Exists($target)){if((FileHash $target) -ne $entry.sha256){throw "Existing file differs; no overwrite: $($entry.originalPath)"};$present++;continue}
  $source=SafePath $libraryRoot $entry.usbPath
  if($entry.storage -eq 'zip'){
   if(!$opened.ContainsKey($source)){$opened[$source]=[IO.Compression.ZipFile]::OpenRead($source)}
   $member=$opened[$source].GetEntry($entry.member);if(!$member){throw 'ZIP member missing'};$stream=$member.Open()
  }else{$stream=[IO.File]::OpenRead($source)}
  try{
   if($VerifyOnly){if((StreamHash $stream) -ne $entry.sha256){throw 'Entry hash mismatch'};$verified++;continue}
   [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
   $temporary=$target+'.usb-restoring'
   $output=[IO.File]::Open($temporary,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
   try{$stream.CopyTo($output)}finally{$output.Dispose()}
   if((FileHash $temporary) -ne $entry.sha256){throw 'Restored temporary hash mismatch; original not replaced'}
   [IO.File]::Move($temporary,$target);$restored++
  }finally{$stream.Dispose()}
 }
 if(($OriginalPath -or $OriginalPrefix) -and $restored+$present+$verified -eq 0){throw 'Requested original path is not in pack'}
}finally{foreach($archive in $opened.Values){$archive.Dispose()}}
[pscustomobject]@{pack=$PackId;restored=$restored;alreadyPresent=$present;verified=$verified;overwritten=0} | ConvertTo-Json -Compress
