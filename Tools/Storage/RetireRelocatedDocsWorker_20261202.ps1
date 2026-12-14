param($Batch,[string]$Operation,[string]$Workspace,[string]$Staging)
$ErrorActionPreference='Stop'
$hasher=[Security.Cryptography.SHA256]::Create()
function HashFile([string]$p){$s=[IO.File]::OpenRead($p);try{return [BitConverter]::ToString($hasher.ComputeHash($s)).Replace('-','').ToLowerInvariant()}finally{$s.Dispose()}}
$journalRoot=Join-Path $Workspace 'Tools\Storage\.transfer-state-20261202-02'
[IO.Directory]::CreateDirectory($journalRoot)|Out-Null
$journalPath=Join-Path $journalRoot ('RetireJournal-'+$Batch.id+'.jsonl')
$done=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
if(Test-Path -LiteralPath $journalPath){foreach($line in [IO.File]::ReadLines($journalPath)){if($line){$r=$line|ConvertFrom-Json;[void]$done.Add($r.path)}}}
$journal=[IO.StreamWriter]::new($journalPath,$true,[Text.UTF8Encoding]::new($false));$journal.AutoFlush=$true
$removed=0;$bytes=[long]0;$last=[DateTime]::UtcNow;$checked=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$early=@{}
$earlyPath=Join-Path $Operation 'EarlyBuildRetirement.json'
if(Test-Path -LiteralPath $earlyPath){$proof=Get-Content -LiteralPath $earlyPath -Raw|ConvertFrom-Json;if(!$proof.success){throw 'Early retirement proof failed'};foreach($entry in $proof.files){$early[$entry.path]=$entry.sha256}}
try{
 foreach($item in $Batch.items){
  $source=[IO.Path]::GetFullPath($item.source);$row=$item.row
  if(!$source.StartsWith($Workspace+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Source outside workspace'}
  if(!$source.StartsWith($Staging+'\',[StringComparison]::OrdinalIgnoreCase) -and !$source.StartsWith($Workspace+'\Builds\Windows\',[StringComparison]::OrdinalIgnoreCase)){throw 'Deletion scope refused'}
  if($done.Contains($row.originalPath)){if([IO.File]::Exists($source)){throw 'Retired path recreated'};$removed++;$bytes+=$row.bytes;continue}
  if(![IO.File]::Exists($source) -and $early.ContainsKey($row.originalPath) -and $early[$row.originalPath] -eq $row.sha256){
   $journal.WriteLine((@{path=$row.originalPath;sha256=$row.sha256;bytes=$row.bytes;status='previously-retired-after-build-verification'}|ConvertTo-Json -Compress));$removed++;$bytes+=$row.bytes;continue
  }
  $directory=[IO.Path]::GetDirectoryName($source)
  while($directory -ne $Workspace){if($checked.Contains($directory)){break};if((Get-Item -LiteralPath $directory -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse path refused'};[void]$checked.Add($directory);$directory=[IO.Path]::GetDirectoryName($directory)}
  $file=Get-Item -LiteralPath $source -Force
  if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse file refused'}
  if($file.Length -ne $row.bytes -or (HashFile $source) -ne $row.sha256){throw ('Source changed; retirement stopped: '+$row.originalPath)}
  if($item.raw -and (HashFile $item.destination) -ne $row.sha256){throw 'External document changed; original retained'}
  Remove-Item -LiteralPath $source -Force -ErrorAction Stop
  if([IO.File]::Exists($source)){throw 'Local file removal failed'}
  $journal.WriteLine((@{path=$row.originalPath;sha256=$row.sha256;bytes=$row.bytes;status='verified-external-original-retired'}|ConvertTo-Json -Compress));$removed++;$bytes+=$row.bytes
  if(([DateTime]::UtcNow-$last).TotalSeconds -ge 5){@{removed=$removed;total=$Batch.items.Count;bytes=$bytes;utc=[DateTime]::UtcNow.ToString('o')}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $Operation ('RetireProgress-'+$Batch.id+'.json')) -Encoding utf8;$last=[DateTime]::UtcNow}
 }
}finally{$journal.Dispose();$hasher.Dispose()}
Copy-Item -LiteralPath $journalPath -Destination (Join-Path $Operation ('RetireJournal-'+$Batch.id+'.jsonl')) -Force -ErrorAction Stop
@{success=$true;removed=$removed;bytes=$bytes}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $Operation ('RetireResult-'+$Batch.id+'.json')) -Encoding utf8
