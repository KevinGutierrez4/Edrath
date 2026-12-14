$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$source='Docs/Phase9/FirstLamentOrganic_20261128_01/Players/organic-native-20261128-01/Collection/Architecture-Bow-900x1600.png'
$image=[Drawing.Bitmap]::FromFile((Join-Path (Get-Location) $source))
$black=0;$pixels=0
try{for($y=150;$y -lt 185;$y++){for($x=155;$x -lt 395;$x++){$c=$image.GetPixel($x,$y);if([math]::Abs($c.R-6) -le 1 -and [math]::Abs($c.G-8) -le 1 -and [math]::Abs($c.B-11) -le 1){$black++};$pixels++}}}finally{$image.Dispose()}
[pscustomobject]@{source=$source;sha256=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash;roiTopLeft=@(155,150,240,35);clearColor='#06080B';clearPixels=$black;pixels=$pixels;clearFraction=$black/[double]$pixels;note='Measured prior native build02 witness, not a fresh game run. Earlier pure-black threshold was not sensitive to actual clear colour and is retained separately.'}|ConvertTo-Json|Set-Content -LiteralPath 'Docs/Phase9/FirstLamentAtmosphere_20261128_01/BeforeClearColor.json' -Encoding UTF8
Write-Output ('Prior native witness: '+$black+'/'+$pixels+' clear-colour pixels')
