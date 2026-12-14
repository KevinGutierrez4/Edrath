$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$doc=Join-Path (Get-Location) 'Docs/Phase9/FirstLamentArchitecture_20261128_01'
$source=Join-Path $doc 'Players/architecture-native-20261128-01/Collection'
$rows=@()
foreach($site in @('Entry','Mural','Sap','Guardian')){
 $destination=Join-Path $doc ($site+'-views-v2.png')
 if(Test-Path -LiteralPath $destination){throw 'Preserve existing review sheet'}
 $bitmap=New-Object Drawing.Bitmap 1600,550
 $graphics=[Drawing.Graphics]::FromImage($bitmap)
 $graphics.Clear([Drawing.Color]::FromArgb(18,27,28))
 $graphics.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
 $font=New-Object Drawing.Font 'Segoe UI',12
 try{
  for($i=0;$i -lt 8;$i++){
   $file=Join-Path $source ('Architecture-'+$site+'-view'+$i+'.png')
   $image=[Drawing.Image]::FromFile($file)
   try{$x=($i%4)*400;$y=[int][math]::Floor($i/4)*260;$graphics.DrawImage($image,[Drawing.Rectangle]::new($x,$y,400,225));$graphics.DrawString(($site+' / yaw '+($i*45)+' deg'),$font,[Drawing.Brushes]::White,[single]$x,[single]($y+228))}finally{$image.Dispose()}
   $rows+=[pscustomobject]@{sheet=($site+'-views-v2.png');source=('Players/architecture-native-20261128-01/Collection/'+[IO.Path]::GetFileName($file));sha256=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash}
  }
  $graphics.DrawString('Diagnostic thumbnails. Original PNGs retained without retouching. Not pixel-grid proof.',$font,[Drawing.Brushes]::White,0,523)
  $bitmap.Save($destination,[Drawing.Imaging.ImageFormat]::Png)
 }finally{$font.Dispose();$graphics.Dispose();$bitmap.Dispose()}
}
$rows|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $doc 'ReviewSheetsIndexV2.json') -Encoding UTF8
Write-Output '4 sheets, 32 originals preserved. Deterministic thumbnails for framing review.'
