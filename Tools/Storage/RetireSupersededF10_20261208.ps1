$ErrorActionPreference = 'Stop'
$workspace = 'C:\Users\Kevin\EDRARH'
$buildRoot = [IO.Path]::GetFullPath((Join-Path $workspace 'Builds\Windows'))
$keep = @(
    'edrath-f10-four-dungeons-cumulative-20261208-02',
    'edrath-f10-four-dungeons-cumulative-20261208-01',
    'edrath-f10-atlas-expanded-cumulative-20261207-05'
)
$operation = Join-Path $workspace ('.phase-evidence\BuildCleanup_20261208_' + [DateTime]::UtcNow.ToString('HHmmss'))
New-Item -ItemType Directory -Path $operation | Out-Null
$utf8 = [Text.UTF8Encoding]::new($false)
function SaveJson($name, $value) {
    [IO.File]::WriteAllText((Join-Path $operation $name), ($value | ConvertTo-Json -Depth 8), $utf8)
}
function Inventory($folder) {
    $items = @(Get-ChildItem -LiteralPath $folder.FullName -Recurse -Force)
    if ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked build directory refused' }
    if (@($items | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count) { throw 'Linked build contents refused' }
    $files = @($items | Where-Object { !$_.PSIsContainer })
    return @($files | ForEach-Object {
        @{ path=$_.FullName.Substring($buildRoot.Length+1); bytes=$_.Length; modifiedUtc=$_.LastWriteTimeUtc.ToString('o') }
    })
}
$protected = @()
foreach ($name in $keep) {
    $dir = Get-Item -LiteralPath (Join-Path $buildRoot $name)
    $files = @(Inventory $dir)
    $exe = Join-Path $dir.FullName 'Edrath.exe'
    $data = Join-Path $dir.FullName 'Edrath_Data\globalgamemanagers'
    if (!(Test-Path -LiteralPath $exe) -or !(Test-Path -LiteralPath $data)) { throw "Protected distribution incomplete: $name" }
    $protected += @{ name=$name; files=$files; exeSha256=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash; dataSha256=(Get-FileHash -LiteralPath $data -Algorithm SHA256).Hash }
}
$candidates = @(Get-ChildItem -LiteralPath $buildRoot -Directory | Where-Object {
    $_.Name -match '^edrath-f10-(?:cumulative|atlas-expanded-cumulative|entrance-expansion|entrances-cumulative|settlement-cumulative)-2026120[4-7]-\d{2}$' -and $_.Name -notin $keep
})
if (!$candidates.Count) { throw 'No superseded F10 builds matched' }
$selected = @()
foreach ($dir in $candidates) {
    $path = [IO.Path]::GetFullPath($dir.FullName)
    if (![string]::Equals([IO.Path]::GetDirectoryName($path),$buildRoot,[StringComparison]::OrdinalIgnoreCase)) { throw 'Target escaped build root' }
    $selected += @{ name=$dir.Name; absolutePath=$path; files=@(Inventory $dir) }
}
function AssertNotRunning {
    foreach ($proc in Get-CimInstance Win32_Process) {
        foreach ($entry in $selected) {
            if (($proc.ExecutablePath -and $proc.ExecutablePath.StartsWith($entry.absolutePath+'\',[StringComparison]::OrdinalIgnoreCase)) -or
                ($proc.CommandLine -and $proc.CommandLine.IndexOf($entry.absolutePath,[StringComparison]::OrdinalIgnoreCase) -ge 0)) {
                throw "Selected build is in use: $($entry.name)"
            }
        }
    }
}
AssertNotRunning
$before = [IO.DriveInfo]::new('C').AvailableFreeSpace
SaveJson 'Plan.json' @{ authorization='User: elimina build que ya no se usan'; scope='Superseded F10 distributions only; keep latest two dungeon builds and preceding atlas recovery; all F9/F11 untouched'; freeBytesBefore=$before; protected=$protected; selected=$selected; payloadBackedUp=$false; reason='Replaced generated executables deliberately retired to recover disk space; source, scoped backups and verification evidence retained' }
$deleted = @()
foreach ($entry in $selected) {
    AssertNotRunning
    $dir = Get-Item -LiteralPath $entry.absolutePath -Force
    $current = @(Inventory $dir)
    if (($current | ConvertTo-Json -Depth 5 -Compress) -cne ($entry.files | ConvertTo-Json -Depth 5 -Compress)) { throw 'Build changed after inventory; refusing deletion' }
    Remove-Item -LiteralPath $entry.absolutePath -Recurse -Force
    if (Test-Path -LiteralPath $entry.absolutePath) { throw 'Directory still exists after removal' }
    $deleted += $entry.name
    SaveJson 'Progress.json' @{ deleted=$deleted; freeBytes=[IO.DriveInfo]::new('C').AvailableFreeSpace }
}
foreach ($entry in $protected) {
    $dir = Get-Item -LiteralPath (Join-Path $buildRoot $entry.name)
    if ((@(Inventory $dir) | ConvertTo-Json -Depth 5 -Compress) -cne ($entry.files | ConvertTo-Json -Depth 5 -Compress)) { throw 'Protected file inventory changed' }
    if ((Get-FileHash -LiteralPath (Join-Path $dir.FullName 'Edrath.exe') -Algorithm SHA256).Hash -ne $entry.exeSha256) { throw 'Protected executable changed' }
    if ((Get-FileHash -LiteralPath (Join-Path $dir.FullName 'Edrath_Data\globalgamemanagers') -Algorithm SHA256).Hash -ne $entry.dataSha256) { throw 'Protected data changed' }
}
$after = [IO.DriveInfo]::new('C').AvailableFreeSpace
$result = @{ success=$true; removedCount=$deleted.Count; removed=$deleted; kept=$keep; freeBytesBefore=$before; freeBytesAfter=$after; diskFreeDeltaBytes=($after-$before); logicalBytesRemoved=($selected.files | Measure-Object bytes -Sum).Sum; retainedInventoryAndCoreHashesVerified=$true; evidence=$operation }
SaveJson 'Result.json' $result
$result | ConvertTo-Json -Depth 4 -Compress
