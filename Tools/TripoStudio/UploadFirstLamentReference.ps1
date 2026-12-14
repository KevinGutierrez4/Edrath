$ErrorActionPreference = 'Stop'
$workspaceRoot = 'C:\Users\Kevin\EDRARH'
$privatePath = Join-Path $workspaceRoot '.phase-private\FirstLamentCollection_20261127_01\upload-grant.private.json'
$sourcePath = Join-Path $workspaceRoot 'ArtDirection\raw\3d\FirstLamentCollection_20261127_01\reference.jpeg'
$reportPath = Join-Path $workspaceRoot 'Docs\Phase9\FirstLamentCollection_20261127_01\UploadReceipt.json'
if ((Get-Item -LiteralPath $sourcePath).Length -ne 272312 -or (Get-FileHash -LiteralPath $sourcePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne '6f04288acee28a7c530c30fbceddc3d3b2d5774e10c28fffb617a83b2edefbb1') { throw 'Reference mismatch.' }
$grant = [IO.File]::ReadAllText($privatePath) | ConvertFrom-Json
if ([DateTime]::Parse($grant.expire_time).ToUniversalTime() -le [DateTime]::UtcNow) { throw 'Upload grant expired before use.' }
$uri = [Uri]$grant.upload_url
if ($uri.Scheme -ne 'https') { throw 'HTTPS required.' }
function Escape-CurlConfig([string]$value) { return $value.Replace('\','\\').Replace('"','\"').Replace("`r",'').Replace("`n",'') }
$config = New-Object 'System.Collections.Generic.List[string]'
$config.Add('url = "' + (Escape-CurlConfig $grant.upload_url) + '"')
$config.Add('request = "PUT"')
$config.Add('upload-file = "' + (Escape-CurlConfig $sourcePath) + '"')
foreach ($header in $grant.required_headers.PSObject.Properties) { $config.Add('header = "' + (Escape-CurlConfig ($header.Name + ': ' + [string]$header.Value)) + '"') }
# Signed URL is supplied over stdin, never on the process command line or in logs.
# No --location: do not follow a redirect to another origin.
$output = $config.ToArray() | & 'C:\Windows\System32\curl.exe' --disable --config - --silent --fail --output NUL --write-out '%{http_code}' --connect-timeout 30 --max-time 90
$curlExit = $LASTEXITCODE
$status = [int]([string]$output).Trim()
$receipt = [ordered]@{utc=[DateTime]::UtcNow.ToString('o');uploaded=($curlExit -eq 0 -and $status -ge 200 -and $status -lt 300);httpStatus=$status;curlExit=$curlExit;bytes=272312;sourceSha256='6f04288acee28a7c530c30fbceddc3d3b2d5774e10c28fffb617a83b2edefbb1';redirectsFollowed=$false}
$receipt | ConvertTo-Json | Set-Content -LiteralPath $reportPath -Encoding UTF8
$receipt | ConvertTo-Json -Compress
if (-not $receipt.uploaded) { throw 'Image PUT failed; see sanitized receipt.' }
