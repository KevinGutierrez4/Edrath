$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH')
$cleanupRoot = Join-Path $workspaceRoot 'Docs\DevelopmentRoadmap\UnusedCleanup_20261130_01'
$expectedTargets = @('20261129-03','20261129-04','20261129-06','20261130-01','20261130-02','20261130-03') | ForEach-Object { 'Builds/Windows/edrath-f9-cumulative-' + $_ }
if ((Get-Location).Path.TrimEnd('\') -ne $workspaceRoot) { throw 'Wrong workspace.' }
if (Test-Path -LiteralPath (Join-Path $cleanupRoot 'DeletionJournal.jsonl')) { throw 'Do not repeat a completed or partial execution.' }
$active = @(Get-CimInstance Win32_Process | Where-Object { $_.Name -in @('Unity.exe','Edrath.exe') })
if ($active.Count) { throw 'An Editor/player is active; no deletion performed.' }
$plan = Get-Content -LiteralPath (Join-Path $cleanupRoot 'RemovalPlan.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$captures = @(Get-Content -LiteralPath (Join-Path $cleanupRoot 'CaptureRemovalFiles.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
$guards = @(Get-Content -LiteralPath (Join-Path $cleanupRoot 'MetadataGuards.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
if (@(Compare-Object $expectedTargets @($plan.targets | ForEach-Object { $_.path })).Count) { throw 'Unexpected build list.' }
function Assert-SafeTarget([string]$relative) {
    $absolute = [IO.Path]::GetFullPath((Join-Path $workspaceRoot $relative))
    if (-not $absolute.StartsWith($workspaceRoot + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Target escaped workspace.' }
    $cursor = Get-Item -LiteralPath $absolute -Force
    while ($null -ne $cursor -and $cursor.FullName.StartsWith($workspaceRoot,[StringComparison]::OrdinalIgnoreCase)) {
        if (($cursor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw ('Reparse point: ' + $cursor.FullName) }
        if ($cursor.FullName -eq $workspaceRoot) { break }
        $cursor = $cursor.Parent
        if ($null -eq $cursor) { $cursor = Get-Item -LiteralPath ([IO.Path]::GetDirectoryName($absolute)) -Force }
    }
    return $absolute
}
foreach ($guard in $guards) {
    $actual = (Get-FileHash -LiteralPath (Join-Path $workspaceRoot $guard.path) -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $guard.sha256) { throw ('Protected metadata changed: ' + $guard.path) }
}
$buildTargets = @()
foreach ($target in $plan.targets) {
    if ($plan.keep -contains $target.path) { throw 'Protected build selected.' }
    $absolute = Assert-SafeTarget $target.path
    $entries = @(Get-ChildItem -LiteralPath $absolute -Recurse -Force)
    if (@($entries | Where-Object { ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0 }).Count) { throw 'Reparse descendant.' }
    $files = @($entries | Where-Object { -not $_.PSIsContainer })
    $bytes = ($files | Measure-Object Length -Sum).Sum
    if ($files.Count -ne $target.files -or $bytes -ne $target.logicalBytes) { throw ('Build changed: ' + $target.path) }
    $buildTargets += [PSCustomObject]@{ path=$target.path; absolute=$absolute; files=$files.Count; bytes=$bytes }
}
$imageTargets = @()
foreach ($capture in $captures) {
    if ($capture.path -notmatch '^Docs/Phase9/[^/]+/Play/[0-9a-f]{32}/.+\.png$' -or $capture.path.Contains('..')) { throw 'Capture outside allowed retired PlayMode scope.' }
    if ($capture.path -notmatch '^Docs/Phase9/[^/]+/Play/[0-9a-f]{32}/.+\.png$') { throw 'Capture outside reviewed evidence scope.' }
    $absolute = Assert-SafeTarget $capture.path
    $item = Get-Item -LiteralPath $absolute -Force
    if ($item.Length -ne $capture.bytes -or (Get-FileHash -LiteralPath $absolute -Algorithm SHA256).Hash.ToLowerInvariant() -ne $capture.sha256) { throw ('Capture changed: ' + $capture.path) }
    $imageTargets += [PSCustomObject]@{ path=$capture.path; absolute=$absolute; files=1; bytes=$capture.bytes }
}
$freeBefore = (Get-PSDrive C).Free
foreach ($target in $buildTargets) {
    @{stage='before';kind='superseded-build';path=$target.path;files=$target.files;bytes=$target.bytes;utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $cleanupRoot 'DeletionJournal.jsonl') -Encoding UTF8
    Remove-Item -LiteralPath $target.absolute -Recurse -Force
    if (Test-Path -LiteralPath $target.absolute) { throw 'Build removal incomplete.' }
    @{stage='removed';kind='superseded-build';path=$target.path;files=$target.files;bytes=$target.bytes;utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $cleanupRoot 'DeletionJournal.jsonl') -Encoding UTF8
}
foreach ($target in $imageTargets) {
    Remove-Item -LiteralPath $target.absolute -Force
    if (Test-Path -LiteralPath $target.absolute) { throw 'Capture removal incomplete.' }
    @{stage='removed';kind='retired-capture';path=$target.path;files=1;bytes=$target.bytes;utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $cleanupRoot 'DeletionJournal.jsonl') -Encoding UTF8
}
$result = @{completed=$true;builds=$buildTargets.Count;captures=$imageTargets.Count;logicalBytesRemoved=(($buildTargets + $imageTargets) | Measure-Object bytes -Sum).Sum;freeBefore=$freeBefore;freeAfter=(Get-PSDrive C).Free;utc=[DateTime]::UtcNow.ToString('o')}
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $cleanupRoot 'RemovalResult.json') -Encoding UTF8
$result | ConvertTo-Json -Compress
