$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$doc=Join-Path (Get-Location) 'Docs/Phase9/FirstLamentOrganic_20261128_01'
$plan=(Get-Content -LiteralPath (Join-Path $doc 'Plan.json') -Raw -Encoding UTF8|ConvertFrom-Json).areas
$before=[IO.File]::ReadAllText((Join-Path (Get-Location) 'Assets/Tools/StudioMapIntegration/Editor/FirstLamentArchitectureAuthor.cs'))
$old=[regex]::Matches($before,'new Area\("([^"]+)",true,new float\[\]\{([^}]+)\}')
$bitmap=New-Object Drawing.Bitmap 1120,1160
$g=[Drawing.Graphics]::FromImage($bitmap)
$g.Clear([Drawing.Color]::FromArgb(17,27,28))
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$font=New-Object Drawing.Font 'Segoe UI',16
$pen=New-Object Drawing.Pen ([Drawing.Color]::FromArgb(210,220,180)),1
$fill=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(90,105,88))
try{
 $g.DrawString('BEFORE: chamfered rooms',$font,[Drawing.Brushes]::White,20,12)
 $g.DrawString('AFTER: curved asymmetrical rooms',$font,[Drawing.Brushes]::White,575,12)
 foreach($match in $old){$v=$match.Groups[2].Value.Split(',')|ForEach-Object{[float]::Parse($_,[Globalization.CultureInfo]::InvariantCulture)};$p=New-Object 'System.Collections.Generic.List[Drawing.PointF]';for($i=0;$i -lt $v.Length;$i+=2){$p.Add([Drawing.PointF]::new([single](270+$v[$i]*9),[single](1050-$v[$i+1]*9)))};$g.FillPolygon($fill,$p.ToArray());$g.DrawPolygon($pen,$p.ToArray())}
 foreach($area in $plan){$p=New-Object 'System.Collections.Generic.List[Drawing.PointF]';foreach($v in $area.points){$p.Add([Drawing.PointF]::new([single](825+$v.x*9),[single](1050-$v.y*9)))};$g.FillPolygon($fill,$p.ToArray());$g.DrawPolygon($pen,$p.ToArray())}
 foreach($xOffset in @(270,825)){foreach($point in @(@(0,4),@(-9,26),@(-20,32),@(-8,35),@(0,37),@(8,35),@(0,44),@(0,60),@(0,77),@(0,96))){$g.FillEllipse([Drawing.Brushes]::Orange,[single]($xOffset+$point[0]*9-3),[single](1050-$point[1]*9-3),6,6)}}
 $g.DrawString('Diagnostic floor contours. Orange: preserved mechanical anchors. Not a gameplay screenshot.',$font,[Drawing.Brushes]::White,20,1115)
 $bitmap.Save((Join-Path $doc 'FloorplanComparison.png'),[Drawing.Imaging.ImageFormat]::Png)
}finally{$fill.Dispose();$pen.Dispose();$font.Dispose();$g.Dispose();$bitmap.Dispose()}
