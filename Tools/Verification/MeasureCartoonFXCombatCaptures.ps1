param([Parameter(Mandatory=$true)][string]$CaptureFolder)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;using System.Drawing;using System.Drawing.Imaging;using System.Runtime.InteropServices;
public static class CfxCombatPixelDiff {
 public static int Count(string a,string b){using(var x=new Bitmap(a))using(var y=new Bitmap(b)){
  if(x.Size!=y.Size)throw new InvalidOperationException("Different capture dimensions");
  var r=new Rectangle(0,0,x.Width,x.Height);var p=x.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);var q=y.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
  try{var u=new byte[p.Stride*x.Height];var v=new byte[q.Stride*y.Height];Marshal.Copy(p.Scan0,u,0,u.Length);Marshal.Copy(q.Scan0,v,0,v.Length);int n=0;
   for(int j=0;j<x.Height;j++)for(int i=0;i<x.Width;i++){int k=j*p.Stride+i*3;if(Math.Abs(u[k]-v[k])+Math.Abs(u[k+1]-v[k+1])+Math.Abs(u[k+2]-v[k+2])>12)n++;}return n;
  }finally{x.UnlockBits(p);y.UnlockBits(q);}
 }}
}
'@
$captureResolved=(Resolve-Path -LiteralPath $CaptureFolder).Path
$captureRows=@(foreach($captureBefore in Get-ChildItem -LiteralPath $captureResolved -Filter '*-without-cfx.png') {
    $captureAfter=$captureBefore.FullName.Replace('-without-cfx.png','-with-cfx.png')
    if(-not(Test-Path -LiteralPath $captureAfter)){throw "Missing after capture: $captureAfter"}
    $capturePixels=[CfxCombatPixelDiff]::Count($captureBefore.FullName,$captureAfter)
    [pscustomobject]@{Case=$captureBefore.BaseName.Replace('-without-cfx','');ChangedPixels=$capturePixels;VisibleInThisView=($capturePixels -gt 0)}
})
$captureResult=[pscustomobject]@{Scope='Same-state camera renders, only Cartoon FX renderers hidden/restored. RGB absolute-sum threshold >12. Visibility evidence, not artistic approval.';Pairs=$captureRows.Count;Rows=$captureRows}
$captureResult | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $captureResolved 'PixelEvidence.json') -Encoding UTF8
$captureRows | Format-Table
