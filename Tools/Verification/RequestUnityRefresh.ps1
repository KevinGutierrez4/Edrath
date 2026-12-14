param([Parameter(Mandatory=$true)][int]$EditorProcessId)
# Invoke the Editor's existing Assets/Refresh menu without changing OS focus or global preferences.
Add-Type -TypeDefinition 'using System; using System.Text; using System.Runtime.InteropServices; public static class UrbanMenuRefresh { [DllImport("user32.dll")] public static extern IntPtr GetMenu(IntPtr h); [DllImport("user32.dll")] public static extern IntPtr GetSubMenu(IntPtr h,int n); [DllImport("user32.dll")] public static extern int GetMenuItemCount(IntPtr h); [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetMenuString(IntPtr h,uint n,StringBuilder s,int max,uint flags); [DllImport("user32.dll")] public static extern uint GetMenuItemID(IntPtr h,int n); [DllImport("user32.dll",SetLastError=true)] public static extern bool PostMessage(IntPtr h,uint m,IntPtr w,IntPtr l); }'
$editorWindow=(Get-Process -Id $EditorProcessId -ErrorAction Stop).MainWindowHandle
if($editorWindow -eq [IntPtr]::Zero){throw 'Editor window missing; preserve process.'}
$menu=[UrbanMenuRefresh]::GetMenu($editorWindow);$found=$false
for($i=0;$i -lt [UrbanMenuRefresh]::GetMenuItemCount($menu);$i++){
    $label=New-Object System.Text.StringBuilder 256;[UrbanMenuRefresh]::GetMenuString($menu,$i,$label,256,1024) | Out-Null
    if($label.ToString().Replace('&','') -ne 'Assets'){continue}
    $assetsMenu=[UrbanMenuRefresh]::GetSubMenu($menu,$i)
    for($j=0;$j -lt [UrbanMenuRefresh]::GetMenuItemCount($assetsMenu);$j++){
        $entry=New-Object System.Text.StringBuilder 256;[UrbanMenuRefresh]::GetMenuString($assetsMenu,$j,$entry,256,1024) | Out-Null
        if($entry.ToString().Replace('&','') -notmatch '^Refresh(\t|$)'){continue}
        $item=[UrbanMenuRefresh]::GetMenuItemID($assetsMenu,$j);$found=[UrbanMenuRefresh]::PostMessage($editorWindow,273,[IntPtr]$item,[IntPtr]::Zero)
    }
}
if(-not $found){throw 'Native Refresh menu could not be invoked safely.'}
[PSCustomObject]@{Menu='Assets/Refresh';Posted=$found;ForegroundChanged=$false}
