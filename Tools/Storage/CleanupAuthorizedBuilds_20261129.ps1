$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH')
$buildRoot = Join-Path $workspaceRoot 'Builds\Windows'
$auditRoot = Join-Path $workspaceRoot 'Docs\DevelopmentRoadmap\StorageCleanup_20261129_01'
$removeNames = @(
 'edrath-f9-cumulative-20261127-05', 'edrath-f9-cumulative-20261127-06',
 'edrath-f9-cumulative-20261127-07', 'edrath-f9-cumulative-20261127-08',
 'edrath-f9-cumulative-20261127-09', 'edrath-f9-cumulative-20261128-06',
 'edrath-f9-cumulative-20261128-07', 'edrath-f9-cumulative-20261128-08',
 'edrath-f9-cumulative-20261129-01'
)
$keepNames = @('edrath-f9-cumulative-20261129-02', 'edrath-f9-cumulative-20261128-05', 'edrath-f9-cumulative-20261122-04', 'edrath-f7-integrated-20261117-01')
if ((Get-Location).Path.TrimEnd('\') -ne $workspaceRoot) { throw 'Wrong workspace.' }
if (Test-Path -LiteralPath (Join-Path $auditRoot 'DeletionJournal.jsonl')) { throw 'Execution already started; preserve journal and inspect.' }
$plan = Get-Content -LiteralPath (Join-Path $auditRoot 'BuildPlan.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if (@(Compare-Object $removeNames @($plan.remove.name)).Count) { throw 'Exact nine-build authorization differs.' }
if (@(Compare-Object $keepNames @($plan.keep.name)).Count) { throw 'Protected builds differ.' }
$active = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -match '^(Unity|Edrath)\.exe$' -and $_.CommandLine -like '*EDRARH*' })
if ($active.Count) { throw 'Project Editor or player active; abort cleanup.' }
foreach ($name in $keepNames) {
 if (-not (Test-Path -LiteralPath (Join-Path $buildRoot ($name + '\Edrath.exe')))) { throw "Missing protected player: $name" }
}
function Assert-SafeTarget([string]$name) {
 if ($removeNames -notcontains $name -or $keepNames -contains $name) { throw 'Not in explicit deletion allowlist.' }
 $absolute = [IO.Path]::GetFullPath((Join-Path $buildRoot $name))
 if ([IO.Path]::GetDirectoryName($absolute) -ne $buildRoot -or -not $absolute.StartsWith($workspaceRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Unsafe resolved path: $absolute" }
 $cursor = $absolute
 while ($cursor -ne $workspaceRoot) {
  if ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Reparse point forbidden: $cursor" }
  $cursor = [IO.Path]::GetDirectoryName($cursor)
 }
 return $absolute
}
function Get-SafeEntries([string]$absolute) {
 $pending = New-Object 'System.Collections.Generic.Stack[string]'
 $pending.Push($absolute)
 while ($pending.Count) {
  foreach ($item in (Get-ChildItem -LiteralPath $pending.Pop() -Force)) {
   if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Reparse point forbidden: $($item.FullName)" }
   if ($item.PSIsContainer) { $pending.Push($item.FullName) } else { $item }
  }
 }
}
# Revalidate all absolute paths and complete subtrees before any recursive removal.
$validated = @()
foreach ($name in $removeNames) {
 $absolute = Assert-SafeTarget $name
 $entries = @(Get-SafeEntries $absolute)
 $expected = @($plan.remove | Where-Object { $_.name -eq $name })[0]
 $bytes = [long](($entries | Measure-Object Length -Sum).Sum)
 if ($entries.Count -ne $expected.files -or $bytes -ne $expected.bytes) { throw "Payload changed after inventory: $name" }
 $validated += [pscustomobject]@{name=$name;absolute=$absolute;files=$entries.Count;bytes=$bytes}
}
$journal = Join-Path $auditRoot 'DeletionJournal.jsonl'
$rows = @()
$driveInfo = [IO.DriveInfo]::new([IO.Path]::GetPathRoot($workspaceRoot))
$freeBefore = $driveInfo.AvailableFreeSpace
foreach ($item in $validated) {
 $absolute = Assert-SafeTarget $item.name
 $row = [ordered]@{utc=[DateTime]::UtcNow.ToString('o');name=$item.name;absolute=$absolute;files=$item.files;bytes=$item.bytes;stage='before-removal'}
 $row | ConvertTo-Json -Compress | Add-Content -LiteralPath $journal -Encoding UTF8
 Remove-Item -LiteralPath $absolute -Recurse -Force
 if (Test-Path -LiteralPath $absolute) { throw "Removal incomplete: $absolute" }
 # Retain a small historical marker at the referenced distribution path.
 New-Item -ItemType Directory -Path $absolute | Out-Null
 'Executable payload removed with explicit user authorization on 2026-11-29. Results/screenshots retained in Docs. See Docs/DevelopmentRoadmap/StorageCleanup_20261129_01/CleanupReport.md. Current player: edrath-f9-cumulative-20261129-02.' | Set-Content -LiteralPath (Join-Path $absolute 'PAYLOAD_REMOVED.txt') -Encoding UTF8
 $row.stage = 'removed-payload-marker-retained'
 $row | ConvertTo-Json -Compress | Add-Content -LiteralPath $journal -Encoding UTF8
 $rows += [pscustomobject]$row
 Write-Output ("Removed authorized payload: " + $item.name)
}
$freeAfter = $driveInfo.AvailableFreeSpace
[ordered]@{utc=[DateTime]::UtcNow.ToString('o');removed=$rows;protectedBuilds=$keepNames;removedLogicalBytes=[long](($rows | Measure-Object bytes -Sum).Sum);diskFreeBefore=$freeBefore;diskFreeAfter=$freeAfter;observedVolumeFreeChange=($freeAfter-$freeBefore)} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $auditRoot 'BuildRemovalResult.json') -Encoding UTF8
