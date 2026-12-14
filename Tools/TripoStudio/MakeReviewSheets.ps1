param([Parameter(Mandatory=$true)][string]$RunFolder)
Add-Type -AssemblyName System.Drawing
$receipt=Get-Content -LiteralPath (Join-Path $RunFolder 'native-result.json') -Raw | ConvertFrom-Json
$rows=@($receipt.receipt.items)
$font=[System.Drawing.Font]::new('Arial',13)
try {
 for($page=0;$page -lt [Math]::Ceiling($rows.Count/3.0);$page++){
  $slice=@($rows | Select-Object -Skip ($page*3) -First 3)
  $sheet=[System.Drawing.Bitmap]::new(1800,($slice.Count*480))
  $graphics=[System.Drawing.Graphics]::FromImage($sheet)
  try {
   $graphics.Clear([System.Drawing.Color]::FromArgb(17,26,32))
   for($row=0;$row -lt $slice.Count;$row++){
    $column=0
    foreach($view in @(0,2,4)){
     $im=[System.Drawing.Image]::FromFile($slice[$row].captures[$view])
     try{$graphics.DrawImage($im,[int]($column*600),[int]($row*480),[int]600,[int]450)}finally{$im.Dispose()}
     $label=$slice[$row].id+' | '+$slice[$row].triangles+' tris | v'+$view
     $graphics.DrawString($label,$font,[System.Drawing.Brushes]::White,[single]($column*600+4),[single]($row*480+451))
     $column++
    }
   }
   $sheet.Save((Join-Path $RunFolder ('review-'+$page+'.png')),[System.Drawing.Imaging.ImageFormat]::Png)
  } finally{$graphics.Dispose();$sheet.Dispose()}
 }
} finally{$font.Dispose()}
