$ErrorActionPreference = 'Stop'
$cleanupWorkspace = [IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH')
$cleanupAudit = Join-Path $cleanupWorkspace 'Docs\DevelopmentRoadmap\RetiredScreenshots_20261202_01'
if (Test-Path -LiteralPath (Join-Path $cleanupAudit 'DeletionJournal.jsonl')) { throw 'Inspect prior execution instead of repeating.' }
$cleanupStream = [IO.File]::OpenRead((Join-Path $cleanupAudit 'RemovalPlan.json.gz'))
try {
    $cleanupGzip = New-Object IO.Compression.GZipStream($cleanupStream, [IO.Compression.CompressionMode]::Decompress)
    $cleanupReader = New-Object IO.StreamReader($cleanupGzip)
    try { $cleanupPlan = $cleanupReader.ReadToEnd() | ConvertFrom-Json } finally { $cleanupReader.Dispose() }
} finally { $cleanupStream.Dispose() }
$cleanupChecked = @()
foreach ($cleanupRow in $cleanupPlan.targets) {
    if ($cleanupRow.path -notmatch '^Docs/(Phase9|Verification|VisualAuditAndCamera)/.+\.png$' -or $cleanupRow.path.Contains('..')) { throw 'Unexpected screenshot scope.' }
    $cleanupAbsolute = [IO.Path]::GetFullPath((Join-Path $cleanupWorkspace $cleanupRow.path))
    if (-not $cleanupAbsolute.StartsWith($cleanupWorkspace + '\Docs\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Outside project Docs.' }
    $cleanupFile = Get-Item -LiteralPath $cleanupAbsolute -Force
    if ($cleanupFile.PSIsContainer) { throw 'Files only.' }
    $cleanupAncestor = $cleanupFile
    while ($null -ne $cleanupAncestor) {
        if (($cleanupAncestor.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Reparse path refused.' }
        if ($cleanupAncestor.FullName -eq $cleanupWorkspace) { break }
        if ($cleanupAncestor -is [IO.FileInfo]) { $cleanupAncestor = $cleanupAncestor.Directory } else { $cleanupAncestor = $cleanupAncestor.Parent }
    }
    if ($null -eq $cleanupAncestor) { throw 'Unverified workspace ancestor.' }
    if ($cleanupFile.Length -ne $cleanupRow.bytes -or (Get-FileHash -LiteralPath $cleanupAbsolute -Algorithm SHA256).Hash.ToLowerInvariant() -ne $cleanupRow.sha256) { throw ('Screenshot changed: ' + $cleanupRow.path) }
    if ($cleanupFile.LastWriteTimeUtc -gt [DateTime]::UtcNow.AddHours(-48)) { throw 'Recent screenshot refused.' }
    $cleanupChecked += [PSCustomObject]@{path=$cleanupRow.path;absolute=$cleanupAbsolute;bytes=$cleanupRow.bytes;sha256=$cleanupRow.sha256}
}
$cleanupFreeBefore = (Get-PSDrive C).Free
foreach ($cleanupImage in $cleanupChecked) {
    # Recheck content immediately before each explicitly authorized file removal.
    if ((Get-FileHash -LiteralPath $cleanupImage.absolute -Algorithm SHA256).Hash.ToLowerInvariant() -ne $cleanupImage.sha256) { throw 'Image changed after preflight.' }
    Remove-Item -LiteralPath $cleanupImage.absolute -Force
    if (Test-Path -LiteralPath $cleanupImage.absolute) { throw 'Removal incomplete.' }
    @{path=$cleanupImage.path;bytes=$cleanupImage.bytes;removed=$true;utc=[DateTime]::UtcNow.ToString('o')} | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $cleanupAudit 'DeletionJournal.jsonl') -Encoding UTF8
}
@{filesRemoved=$cleanupChecked.Count;logicalBytesRemoved=($cleanupChecked | Measure-Object bytes -Sum).Sum;freeBefore=$cleanupFreeBefore;freeAfter=(Get-PSDrive C).Free} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $cleanupAudit 'RemovalResult.json') -Encoding UTF8
