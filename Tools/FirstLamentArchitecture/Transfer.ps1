param([ValidateSet('upload','download','fbx')][string]$Mode='upload')
$ErrorActionPreference='Stop'
$workspaceRoot='C:\Users\Kevin\EDRARH'
$raw=Join-Path $workspaceRoot 'ArtDirection\raw\3d\FirstLamentArchitecture_20261128_01'
$private=Join-Path $workspaceRoot '.phase-private\FirstLamentArchitecture_20261128_01'
$doc=Join-Path $workspaceRoot 'Docs\Phase9\FirstLamentArchitecture_20261128_01'
function Escape-Config([string]$value){return $value.Replace('\','\\').Replace('"','\"').Replace("`r",'').Replace("`n",'')}
$lines=New-Object 'System.Collections.Generic.List[string]'
if($Mode -eq 'upload'){
 $grant=(Get-Content -LiteralPath (Join-Path $private 'upload-grant.private.json') -Raw|ConvertFrom-Json).upload_grant
 if([DateTime]::Parse($grant.expire_time).ToUniversalTime() -le [DateTime]::UtcNow){throw 'Upload grant expired'}
 $source=Join-Path $raw 'reference.png'
 if((Get-Item -LiteralPath $source).Length -ne 2177896){throw 'Image byte count mismatch'}
 $url=$grant.upload_url
 $lines.Add('request = "PUT"');$lines.Add('upload-file = "'+(Escape-Config $source)+'"')
 foreach($header in $grant.required_headers.PSObject.Properties){$lines.Add('header = "'+(Escape-Config ($header.Name+': '+[string]$header.Value))+'"')}
 $output='NUL'
}else{
 $delivery=Get-Content -LiteralPath (Join-Path $private 'delivery.private.json') -Raw|ConvertFrom-Json
 $url=$delivery.model_url;$output=Join-Path $raw $(if($Mode -eq 'fbx'){'Collection.fbx'}else{'source.glb'});if(Test-Path -LiteralPath $output){throw 'Preserve existing source'}
}
if(([Uri]$url).Scheme -ne 'https'){throw 'HTTPS required'}
$lines.Add('url = "'+(Escape-Config $url)+'"')
$status=$lines.ToArray()|& 'C:\Windows\System32\curl.exe' --disable --config - --silent --fail --output $output --write-out '%{http_code}' --connect-timeout 25 --max-time 120
$exit=$LASTEXITCODE
$receipt=[ordered]@{utc=[DateTime]::UtcNow.ToString('o');mode=$Mode;curlExit=$exit;httpStatus=[string]$status;success=($exit -eq 0 -and [string]$status -match '^2\d\d$');redirectsFollowed=$false}
$receipt|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $doc ($Mode+'-receipt.json')) -Encoding UTF8
$receipt|ConvertTo-Json -Compress
if(-not $receipt.success){throw 'Transfer failed; sanitized receipt retained'}
