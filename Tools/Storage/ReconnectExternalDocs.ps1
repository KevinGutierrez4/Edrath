param()
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..')).TrimEnd('\')
$docs=Join-Path $workspace 'Docs'
$libraryId='2d561e7f-6452-4464-bb90-c9f63cf8a0e1'
$library=$null
foreach($letter in 68..90){
 $candidate=([char]$letter)+':\EdrathLibrary'
 $marker=Join-Path $candidate 'Library.json'
 if(Test-Path -LiteralPath $marker){try{if((Get-Content -LiteralPath $marker -Raw|ConvertFrom-Json).id -eq $libraryId){$library=$candidate;break}}catch{}}
}
if(!$library){throw 'Connect the Edrath library pendrive. Its library UUID was not found.'}
$target=Join-Path $library 'Project\Docs'
if(!(Test-Path -LiteralPath (Join-Path $target 'DevelopmentRoadmap\CurrentTaskState.json'))){throw 'The external documentation tree is not ready'}
$existing=Get-Item -LiteralPath $docs -Force -ErrorAction SilentlyContinue
if($existing){
 if($existing.LinkType -ne 'Junction'){throw 'Docs is a real directory; refusing replacement'}
 if($existing.Target -eq $target){Write-Output ('Docs already connected: '+$target);exit 0}
 if($existing.Target -notmatch '^[D-Z]:\\EdrathLibrary\\Project\\Docs$'){throw 'Unexpected existing Docs junction; refusing replacement'}
 # Remove only the checked junction, without recursion; never remove its target tree.
 Remove-Item -LiteralPath $docs -Force -ErrorAction Stop
}
New-Item -ItemType Junction -Path $docs -Target $target -ErrorAction Stop|Out-Null
if(!(Test-Path -LiteralPath (Join-Path $docs 'DevelopmentRoadmap\CurrentTaskState.json'))){throw 'Reconnection verification failed'}
Write-Output ('Docs connected: '+$target)
