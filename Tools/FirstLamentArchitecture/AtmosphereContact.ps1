param([string]$RunId)
$ErrorActionPreference='Stop'
if($RunId -notmatch '^atmosphere-native-[A-Za-z0-9_-]+$'){throw 'Explicit completed native run ID'}
Add-Type -AssemblyName System.Drawing
$doc=Join-Path (Get-Location) 'Docs/Phase9/FirstLamentAtmosphere_20261128_01'
$source=Join-Path $doc ('Players/'+$RunId+'/Collection')
$index=@()
foreach($site in @('Entry','Mural','Sap','Guardian')){
 $out=Join-Path $doc ($site+'-views.png');if(Test-Path -LiteralPath $out){throw 'Preserve previous sheets'}
 $bitmap=New-Object Drawing.Bitmap 1600,550
 $g=[Drawing.Graphics]::FromImage($bitmap);$g.Clear([Drawing.Color]::FromArgb(17,27,28));$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
 $font=New-Object Drawing.Font 'Segoe UI',12
 try{
  for($i=0;$i -lt 8;$i++){
   $file=Join-Path $source ('Architecture-'+$site+'-view'+$i+'.png');$im=[Drawing.Image]::FromFile($file)
   try{$x=($i%4)*400;$y=[int][math]::Floor($i/4)*260;$g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,400,225));$g.DrawString(($site+' / yaw '+($i*45)+' deg'),$font,[Drawing.Brushes]::White,[single]$x,[single]($y+228))}finally{$im.Dispose()}
   $index+=[pscustomobject]@{sheet=($site+'-views.png');source=('Players/'+$RunId+'/Collection/'+[IO.Path]::GetFileName($file));sha256=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash}
  }
  $g.DrawString('Diagnostic thumbnails. Original native PNGs preserved. Not pixel-grid proof.',$font,[Drawing.Brushes]::White,0,523)
  $bitmap.Save($out,[Drawing.Imaging.ImageFormat]::Png)
 }finally{$font.Dispose();$g.Dispose();$bitmap.Dispose()}
}
$index|ConvertTo-Json -Depth 4|Set-Content -LiteralPath (Join-Path $doc 'ContactIndex.json') -Encoding UTF8
