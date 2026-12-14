$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH')
$evidenceRoot = Join-Path $workspaceRoot 'Docs\DevelopmentRoadmap\SpaceRecovery_20261201_01'
if (@(Get-CimInstance Win32_Process | Where-Object { $_.Name -in @('Unity.exe','Edrath.exe') }).Count) { throw 'Close Unity/player before inspecting mutable caches.' }
$plainFiles = [Collections.Generic.List[object]]::new()
$summaries = [Collections.Generic.List[object]]::new()
foreach ($relative in @('Library\Bee','Library\Artifacts','Library\PlayerDataCache','Temp')) {
    $cacheRoot = [IO.Path]::GetFullPath((Join-Path $workspaceRoot $relative))
    if (-not $cacheRoot.StartsWith($workspaceRoot+'\',[StringComparison]::OrdinalIgnoreCase)) { throw 'Cache escaped workspace.' }
    if (-not [IO.Directory]::Exists($cacheRoot)) { continue }
    $queue = [Collections.Generic.Stack[IO.DirectoryInfo]]::new()
    $queue.Push([IO.DirectoryInfo]::new($cacheRoot))
    [long]$logical = 0; [long]$plain = 0; [long]$compressed = 0; $count = 0; $skipped = 0
    while ($queue.Count -gt 0) {
        $directory = $queue.Pop()
        if (($directory.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { $skipped++; continue }
        foreach ($child in $directory.GetDirectories()) { $queue.Push($child) }
        foreach ($file in $directory.GetFiles()) {
            if (($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { $skipped++; continue }
            $count++; $logical += $file.Length
            if (($file.Attributes -band [IO.FileAttributes]::Compressed) -ne 0) { $compressed += $file.Length }
            else {
                $plain += $file.Length
                if ($file.Length -ge 65536) { $plainFiles.Add([pscustomobject]@{path=$file.FullName.Substring($workspaceRoot.Length+1).Replace('\','/');bytes=$file.Length}) }
            }
        }
    }
    $summaries.Add([pscustomobject]@{folder=$relative.Replace('\','/');files=$count;logicalBytes=$logical;plainBytes=$plain;alreadyCompressedLogicalBytes=$compressed;skippedReparsePoints=$skipped})
}
if ([IO.File]::Exists((Join-Path $evidenceRoot 'Inventory.json'))) { throw 'Preserve prior inventory.' }
[IO.Directory]::CreateDirectory($evidenceRoot) | Out-Null
@{utc=[DateTime]::UtcNow.ToString('o');freeBytes=(Get-PSDrive C).Free;folders=@($summaries.ToArray());plainLargeFiles=@($plainFiles.ToArray());scope='Inspection only. Regenerable project caches. No deletion, no compression yet.'} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $evidenceRoot 'Inventory.json') -Encoding UTF8
$summaries | Select-Object folder,files,@{n='logicalGiB';e={[math]::Round($_.logicalBytes/1GB,2)}},@{n='plainGiB';e={[math]::Round($_.plainBytes/1GB,2)}} | Format-Table -AutoSize
