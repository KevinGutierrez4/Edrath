$ErrorActionPreference='Stop'
$workspace=(Resolve-Path -LiteralPath 'C:/Users/Kevin/EDRARH').Path
$buildRoot=(Resolve-Path -LiteralPath (Join-Path $workspace 'Builds/Windows')).Path
if($buildRoot -ne (Join-Path $workspace 'Builds/Windows')){throw 'Unexpected build root'}
if((Get-Item -LiteralPath $buildRoot).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Build root is a reparse point'}
$keep=@('edrath-f10-four-dungeons-cumulative-20261208-01','edrath-f10-four-dungeons-cumulative-20261208-02','edrath-f11-archipelago-cumulative-20261208-01','edrath-f11-archipelago-cumulative-20261208-02','edrath-f9-cumulative-20261204-01')
$active=@(Get-CimInstance Win32_Process -Filter "name='Edrath.exe'" | ForEach-Object { $_.ExecutablePath })
$targets=@()
foreach($folder in Get-ChildItem -LiteralPath $buildRoot -Directory){
 if($keep -contains $folder.Name){continue}
 if($folder.Name -notmatch '^edrath-f(9|10|11)-[a-z0-9-]+$'){continue}
 $resolved=(Resolve-Path -LiteralPath $folder.FullName).Path
 if(-not $resolved.StartsWith($buildRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Target outside build root'}
 if([IO.Path]::GetDirectoryName($resolved) -ne $buildRoot){throw 'Not a direct build child'}
 if($folder.Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Reparse build: $resolved"}
 if(@($active | Where-Object { $_ -and $_.StartsWith($resolved+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) }).Count){throw "Running build: $resolved"}
 if(@(Get-ChildItem -LiteralPath $resolved -Recurse -Force | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count){throw "Nested reparse item: $resolved"}
 $bytes=(Get-ChildItem -LiteralPath $resolved -Recurse -File -Force | Measure-Object Length -Sum).Sum
 $targets+= [pscustomobject]@{path=$resolved;bytes=[long]$bytes;deleted=$false;error=$null}
}
$manifestPath=Join-Path $workspace '.phase-evidence/XalkoraInteriorPlacement_20261208/BuildCleanup_20261208_01.json'
$report=[ordered]@{authority='User: elimina build antiguas que ya no se usan';dateLocal='2026-12-08';freeBefore=[long](Get-PSDrive C).Free;kept=$keep;targets=$targets;freeAfter=$null}
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath
foreach($target in $targets){
 try{Remove-Item -LiteralPath $target.path -Recurse -Force;$target.deleted=(-not(Test-Path -LiteralPath $target.path))}
 catch{$target.error=$_.Exception.Message}
 $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath
}
$report.freeAfter=[long](Get-PSDrive C).Free
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestPath
[pscustomobject]@{deleted=@($targets | Where-Object deleted).Count;failed=@($targets | Where-Object { -not $_.deleted }).Count;logicalGB=[math]::Round((($targets | Where-Object deleted | Measure-Object bytes -Sum).Sum/1GB),2);freedDiskGB=[math]::Round(($report.freeAfter-$report.freeBefore)/1GB,2);freeNowGB=[math]::Round($report.freeAfter/1GB,2);kept=$keep} | ConvertTo-Json
