$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$buildRoot = (Resolve-Path -LiteralPath (Join-Path $workspace 'Builds/Windows')).Path
$recordRoot = Join-Path $workspace 'Docs/Phase9/FirstLamentFinish_20261128_01/Storage'
New-Item -ItemType Directory -Path $recordRoot -Force | Out-Null
if (Test-Path -LiteralPath (Join-Path $recordRoot 'CleanupResult.json')) { throw 'Cleanup already recorded' }
$names = @('edrath-f9-cumulative-20261128-01','edrath-f9-cumulative-20261128-02','edrath-f9-cumulative-20261128-03','edrath-f9-cumulative-20261128-04')
$targets = foreach ($name in $names) {
    $target = (Resolve-Path -LiteralPath (Join-Path $buildRoot $name)).Path
    if (-not $target.StartsWith($buildRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Escaped build workspace' }
    if ((Split-Path -Leaf $target) -ne $name -or $name -eq 'edrath-f9-cumulative-20261128-05') { throw 'Wrong target' }
    $items = @(Get-ChildItem -LiteralPath $target -Recurse -Force)
    if (@($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -gt 0) { throw 'Refuse reparse points' }
    [pscustomobject]@{Path=$target;Name=$name;Files=@($items | Where-Object { -not $_.PSIsContainer } | ForEach-Object { [pscustomobject]@{Path=$_.FullName;Bytes=$_.Length} });ExecutableHash=(Get-FileHash -LiteralPath (Join-Path $target 'Edrath.exe') -Algorithm SHA256).Hash}
}
$targets | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $recordRoot 'IntermediateBuildFiles.json') -Encoding UTF8
$before = (Get-PSDrive -Name C).Free
foreach ($target in $targets) {
    Remove-Item -LiteralPath $target.Path -Recurse -Force
    New-Item -ItemType Directory -Path $target.Path | Out-Null
    'Historical reproducible executable payload removed on 2026-11-28 under prior user cleanup authorization. Source assets/backups and test/capture receipts retained. Latest verified Windows 05 preserved. See Docs/Phase9/FirstLamentFinish_20261128_01/Storage/IntermediateBuildFiles.json.' | Set-Content -LiteralPath (Join-Path $target.Path 'PAYLOAD_REMOVED.txt') -Encoding UTF8
}
$after = (Get-PSDrive -Name C).Free
$result = [pscustomobject]@{Utc=[DateTime]::UtcNow.ToString('o');Authority='Previous user: borrar lo innecesario / limpieza de builds históricas; actual disk-full import failure';Targets=$names;BytesBefore=$before;BytesAfter=$after;BytesListed=($targets.Files | Measure-Object Bytes -Sum).Sum;Current05Preserved=(Test-Path -LiteralPath (Join-Path $buildRoot 'edrath-f9-cumulative-20261128-05/Edrath.exe'));AssetsBackupsEvidenceUntouched=$true}
$result | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $recordRoot 'CleanupResult.json') -Encoding UTF8
$result | ConvertTo-Json -Depth 4
