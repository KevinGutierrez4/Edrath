$ErrorActionPreference = 'Stop'
$workspaceRoot = [IO.Path]::GetFullPath('C:\Users\Kevin\EDRARH')
if ((Get-Location).Path.TrimEnd('\') -ne $workspaceRoot) { throw 'Run in the intended workspace.' }
$evidenceRoot = Join-Path $workspaceRoot 'Docs\DevelopmentRoadmap\StorageCleanup_20261127_01'
if ((Test-Path -LiteralPath (Join-Path $evidenceRoot 'DeletionJournal.jsonl')) -or (Test-Path -LiteralPath (Join-Path $evidenceRoot 'IntegrityBefore.json')) -or (Test-Path -LiteralPath (Join-Path $evidenceRoot 'Result.json'))) { throw 'Baseline/deletions already exist; inspect rather than rerun.' }
$analysis = Get-Content -LiteralPath (Join-Path $workspaceRoot 'Docs\DevelopmentRoadmap\StorageReview_20261127_01\Analysis.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$expectedBuilds = @(
 'Builds/Windows/edrath-f9-cumulative-20261127-04',
 'Builds/Windows/edrath-f9-cumulative-20261126-02',
 'Builds/Windows/edrath-f9-cumulative-20261127-03',
 'Builds/Windows/edrath-f9-cumulative-20261126-01',
 'Builds/Windows/edrath-f9-cumulative-20261122-03',
 'Builds/Windows/edrath-f9-cumulative-20261122-02',
 'Builds/Windows/edrath-f9-cumulative-20261122-01',
 'Builds/Windows/edrath-f7-canonical-20261117-01',
 'Builds/Windows/edrath-f7-canonical-20261117-02'
)
$expectedCaches = @(
 '.phase-tests/Phase5Mandate-20261114-01/Library',
 '.phase-tests/CartoonFXCombat-20261113-01/Library',
 '.phase-tests/StorageCleanupRestore-20261113-01/Library'
)
$expectedKeep = @(
 'Builds/Windows/edrath-f9-cumulative-20261127-06',
 'Builds/Windows/edrath-f9-cumulative-20261127-05',
 'Builds/Windows/edrath-f7-integrated-20261117-01',
 'Builds/Windows/edrath-f9-cumulative-20261122-04'
)
if (@(Compare-Object $expectedBuilds @($analysis.retentionProposal.buildCandidates.path)).Count) { throw 'Build candidate set changed.' }
if (@(Compare-Object $expectedCaches @($analysis.testCaches.path)).Count) { throw 'Cache candidate set changed.' }
if (@(Compare-Object $expectedKeep @($analysis.retentionProposal.keep)).Count) { throw 'Retention set changed.' }

function Assert-SafePath([string]$relative) {
 $absolute = [IO.Path]::GetFullPath((Join-Path $workspaceRoot $relative))
 if (-not $absolute.StartsWith($workspaceRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw "Outside workspace: $absolute" }
 $cursor = $absolute
 while ($cursor -ne $workspaceRoot) {
  $item = Get-Item -LiteralPath $cursor -Force
  if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Link forbidden: $cursor" }
  $cursor = [IO.Path]::GetDirectoryName($cursor)
 }
 return $absolute
}
function Get-SafeFiles([string]$absolute) {
 $pending = New-Object 'System.Collections.Generic.Stack[string]'
 $pending.Push($absolute)
 while ($pending.Count) {
  $directory = $pending.Pop()
  foreach ($item in (Get-ChildItem -LiteralPath $directory -Force)) {
   if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Link forbidden: $($item.FullName)" }
   if ($item.PSIsContainer) { $pending.Push($item.FullName) } else { $item }
  }
 }
}
function Assert-NoActiveUse {
 $active = @(Get-Process | Where-Object { $_.ProcessName -match '^(Unity|Edrath|EDRARH|UnityShaderCompiler|UnityPackageManager)$' })
 if ($active.Count) { throw ('Close Editor/player/test processes before cache cleanup: ' + (($active | Select-Object -ExpandProperty ProcessName) -join ', ')) }
}
function Write-Json([string]$name, $value) { $value | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $evidenceRoot $name) -Encoding UTF8 }
Assert-NoActiveUse
$targets = @($analysis.retentionProposal.buildCandidates) + @($analysis.testCaches)
$groups = New-Object 'System.Collections.Generic.List[object]'
foreach ($target in $targets) {
 $absolute = Assert-SafePath $target.path
 if ($expectedKeep -contains $target.path) { throw 'Protected build selected.' }
 $items = @(Get-SafeFiles $absolute)
 $bytes = ($items | Measure-Object Length -Sum).Sum
 if ($bytes -ne $target.bytes -or $items.Count -ne $target.files) { throw "Target changed since measurement: $($target.path)" }
 $groups.Add([pscustomobject]@{path=$target.path; absolute=$absolute; files=$items.Count; bytes=[long]$bytes; kind=$(if ($expectedBuilds -contains $target.path) {'superseded-build'} else {'regenerable-test-cache'})})
}
foreach ($keep in $expectedKeep) { $null = Assert-SafePath $keep; if (-not (Test-Path -LiteralPath (Join-Path $workspaceRoot ($keep+'/Edrath.exe')))) { throw "Missing retained player: $keep" } }
New-Item -ItemType Directory -Path $evidenceRoot -Force | Out-Null
Write-Json 'Authorization.json' ([ordered]@{utc=[DateTime]::UtcNow.ToString('o');userRequest='bora lo que veas inecesario actualmente';scope='Nine specifically audited superseded build distributions and three regenerable Library caches in old test projects';retainedBuilds=$expectedKeep;noSourceOrEvidenceDeletion=$true;root=$workspaceRoot})
Write-Json 'Plan.json' ($groups.ToArray())
foreach ($relative in @('Docs/DevelopmentRoadmap/CurrentTaskState.json','Docs/DevelopmentRoadmap/ToolsLibrary/UsageLog.md','Docs/DevelopmentRoadmap/ProgressHistory.jsonl')) {
 $destination = Join-Path $evidenceRoot ('Before/'+$relative)
 $null = New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($destination)) -Force
 if (-not (Test-Path -LiteralPath $destination)) { Copy-Item -LiteralPath (Join-Path $workspaceRoot $relative) -Destination $destination }
}
# Node only reads/hashes content; all deletion/enumeration decisions remain in this PowerShell script.
& 'C:\Program Files\nodejs\node.exe' (Join-Path $workspaceRoot 'Tools\Storage\CleanupIntegrity_20261127.cjs') before
if ($LASTEXITCODE -ne 0) { throw 'Baseline hashing failed.' }
Write-Output 'Integrity baseline recorded. Starting explicitly authorized cleanup.'
$results = New-Object 'System.Collections.Generic.List[object]'
foreach ($group in $groups) {
 Assert-NoActiveUse
 $absolute = Assert-SafePath $group.path
 $items = @(Get-SafeFiles $absolute)
 if (($items | Measure-Object Length -Sum).Sum -ne $group.bytes -or $items.Count -ne $group.files) { throw "Target changed before deletion: $($group.path)" }
 $index = $results.Count + 1
 $manifest = @($items | ForEach-Object { [pscustomobject]@{path=$_.FullName.Substring($workspaceRoot.Length+1).Replace('\','/');bytes=$_.Length;mtimeUtc=$_.LastWriteTimeUtc.ToString('o')} })
 $manifest | Export-Csv -LiteralPath (Join-Path $evidenceRoot ('DeletedGroup-{0:D2}.csv' -f $index)) -NoTypeInformation -Encoding UTF8
 # Absolute target, all ancestors and descendants verified inside the fixed workspace.
 Remove-Item -LiteralPath $absolute -Recurse -Force
 if (Test-Path -LiteralPath $absolute) { throw "Deletion incomplete: $absolute" }
 $result = [pscustomobject]@{path=$group.path;kind=$group.kind;deletedFiles=$group.files;deletedLogicalBytes=$group.bytes;finishedUtc=[DateTime]::UtcNow.ToString('o');absentAfter=$true}
 $results.Add($result)
 $result | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $evidenceRoot 'DeletionJournal.jsonl') -Encoding UTF8
 Write-Output "Removed $($group.path): $($group.files) files, $($group.bytes) logical bytes."
}
& 'C:\Program Files\nodejs\node.exe' (Join-Path $workspaceRoot 'Tools\Storage\CleanupIntegrity_20261127.cjs') after
if ($LASTEXITCODE -ne 0) { throw 'Integrity verification failed; see IntegrityAfter.json.' }
$check = Get-Content -LiteralPath (Join-Path $evidenceRoot 'IntegrityAfter.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$summary = [ordered]@{utc=[DateTime]::UtcNow.ToString('o');status='Completed and content integrity verified';deletedGroups=$results.Count;deletedFiles=($results|Measure-Object deletedFiles -Sum).Sum;deletedLogicalBytes=($results|Measure-Object deletedLogicalBytes -Sum).Sum;sourceAndRetainedBuildsChecked=$check.checked;integrityFailures=@($check.failures);retainedBuilds=$expectedKeep;sourceModified=$false;gameTestsRun=$false;physicalFreeSpaceNotMeasured=$true}
Write-Json 'Result.json' $summary
$summary | ConvertTo-Json -Depth 4
