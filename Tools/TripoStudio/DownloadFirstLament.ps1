param([switch]$Fbx)
$ErrorActionPreference = 'Stop'
$workspaceRoot = 'C:\Users\Kevin\EDRARH'
$privatePath = Join-Path $workspaceRoot $(if($Fbx){'.phase-private\FirstLamentCollection_20261127_01\export.private.json'}else{'.phase-private\FirstLamentCollection_20261127_01\delivery.private.json'})
$delivery = [IO.File]::ReadAllText($privatePath) | ConvertFrom-Json
$raw = Join-Path $workspaceRoot 'ArtDirection\raw\3d\FirstLamentCollection_20261127_01'
$report = Join-Path $workspaceRoot $(if($Fbx){'Docs\Phase9\FirstLamentCollection_20261127_01\ExportDownloadReceipt.json'}else{'Docs\Phase9\FirstLamentCollection_20261127_01\DownloadReceipt.json'})
function Escape-CurlConfig([string]$value) { return $value.Replace('\','\\').Replace('"','\"').Replace("`r",'').Replace("`n",'') }
$rows = @()
$items = $(if($Fbx){@(@{field='download_url';file='FirstLamentCollection.fbx'})}else{@(@{field='model_url';file='source.glb'},@{field='image_url';file='studio-preview.png'})})
foreach ($item in $items) {
 $url = $delivery.($item.field)
 if (-not $url -or ([Uri]$url).Scheme -ne 'https') { throw 'Missing HTTPS delivery URL.' }
 $destination = Join-Path $raw $item.file
 if (Test-Path -LiteralPath $destination) { throw 'Preserve existing download.' }
 $config = 'url = "' + (Escape-CurlConfig $url) + '"'
 $output = $config | & 'C:\Windows\System32\curl.exe' --disable --config - --silent --fail --output $destination --write-out '%{http_code}' --connect-timeout 30 --max-time 180
 $code = $LASTEXITCODE
 $status = [int]([string]$output).Trim()
 $rows += [pscustomobject]@{file=$item.file;httpStatus=$status;curlExit=$code;bytes=$(if(Test-Path -LiteralPath $destination){(Get-Item -LiteralPath $destination).Length}else{0});success=($code -eq 0 -and $status -ge 200 -and $status -lt 300)}
 if (-not $rows[-1].success) { $rows|ConvertTo-Json|Set-Content -LiteralPath $report -Encoding UTF8;throw 'Delivery download failed; see sanitized receipt.' }
}
$rows | ConvertTo-Json | Set-Content -LiteralPath $report -Encoding UTF8
$rows | ConvertTo-Json -Compress
# Delete only this short-lived transfer credential created by this task.
Remove-Item -LiteralPath $privatePath -Force
