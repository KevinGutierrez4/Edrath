$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH')
$cleanupRoot = Join-Path $workspaceRoot 'Docs\DevelopmentRoadmap\UnusedCleanup_20261130_01'
if ((Get-Location).Path.TrimEnd('\') -ne $workspaceRoot) { throw 'Wrong workspace.' }
if (Test-Path -LiteralPath (Join-Path $cleanupRoot 'CaptureDeletionJournal.jsonl')) { throw 'Inspect prior capture execution before continuing.' }
if (@(Get-CimInstance Win32_Process | Where-Object { $_.Name -in @('Unity.exe','Edrath.exe') }).Count) { throw 'Close Editor/player before capture retirement.' }
$captures = @(Get-Content -LiteralPath (Join-Path $cleanupRoot 'CaptureRemovalFiles.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
$guards = @(Get-Content -LiteralPath (Join-Path $cleanupRoot 'MetadataGuards.json') -Raw -Encoding UTF8 | ConvertFrom-Json)
if ($captures.Count -ne 298) { throw 'Unexpected capture list.' }
foreach ($guard in $guards) {
    if ((Get-FileHash -LiteralPath (Join-Path $workspaceRoot $guard.path) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $guard.sha256) { throw ('Protected metadata changed: ' + $guard.path) }
}
$verifiedCaptures = @()
foreach ($capture in $captures) {
    if ($capture.path -notmatch '^Docs/Phase9/[^/]+/Play/[0-9a-f]{32}/.+\.png$' -or $capture.path.Contains('..')) { throw 'Capture outside reviewed scope.' }
    $absolute = [IO.Path]::GetFullPath((Join-Path $workspaceRoot $capture.path))
    if (-not $absolute.StartsWith($workspaceRoot + '\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Target escaped workspace.' }
    $cursor = Get-Item -LiteralPath $absolute -Force
    while ($null -ne $cursor) {
        if (($cursor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Reparse point in capture path.' }
        if ($cursor.FullName -eq $workspaceRoot) { break }
        if ($cursor -is [IO.FileInfo]) { $cursor = $cursor.Directory } else { $cursor = $cursor.Parent }
    }
    if ($null -eq $cursor) { throw 'Could not reach verified workspace ancestor.' }
    if ((Get-Item -LiteralPath $absolute).Length -ne $capture.bytes -or (Get-FileHash -LiteralPath $absolute -Algorithm SHA256).Hash.ToLowerInvariant() -ne $capture.sha256) { throw ('Capture changed: ' + $capture.path) }
    $verifiedCaptures += [PSCustomObject]@{path=$capture.path;absolute=$absolute;bytes=$capture.bytes}
}
$freeBefore = (Get-PSDrive C).Free
foreach ($capture in $verifiedCaptures) {
    Remove-Item -LiteralPath $capture.absolute -Force
    if (Test-Path -LiteralPath $capture.absolute) { throw 'Capture removal incomplete.' }
    @{path=$capture.path;bytes=$capture.bytes;stage='removed';utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $cleanupRoot 'CaptureDeletionJournal.jsonl') -Encoding UTF8
}
$result = @{completed=$true;captures=$verifiedCaptures.Count;logicalBytesRemoved=($verifiedCaptures | Measure-Object bytes -Sum).Sum;freeBefore=$freeBefore;freeAfter=(Get-PSDrive C).Free;utc=[DateTime]::UtcNow.ToString('o')}
$result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $cleanupRoot 'CaptureRemovalResult.json') -Encoding UTF8
$result | ConvertTo-Json -Compress
