param([switch]$Watch,[int]$Seconds=5400)
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class QuietDeviceEnumerator {}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface QDevices { int EnumAudioEndpoints(int flow,uint mask,out IntPtr devices); int GetDefaultAudioEndpoint(int flow,int role,out QDevice device); }
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface QDevice { int Activate(ref Guid iid,uint context,IntPtr parameters,[MarshalAs(UnmanagedType.IUnknown)]out object value); }
[ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface QSessions { int GetAudioSessionControl(ref Guid id,uint flags,out IntPtr control); int GetSimpleAudioVolume(ref Guid id,uint flags,out IntPtr volume); int GetSessionEnumerator(out QSessionList sessions); }
[ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface QSessionList { int GetCount(out int count); int GetSession(int index,[MarshalAs(UnmanagedType.IUnknown)]out object session); }
[ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface QSession { int GetState(out int state); int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)]out string name); int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)]string name,ref Guid context); int GetIconPath([MarshalAs(UnmanagedType.LPWStr)]out string path); int SetIconPath([MarshalAs(UnmanagedType.LPWStr)]string path,ref Guid context); int GetGroupingParam(out Guid grouping); int SetGroupingParam(ref Guid grouping,ref Guid context); int RegisterAudioSessionNotification(IntPtr client); int UnregisterAudioSessionNotification(IntPtr client); int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string id); int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string id); int GetProcessId(out uint pid); }
[ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface QVolume { int SetMasterVolume(float level,ref Guid context); int GetMasterVolume(out float level); int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context); int GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute); }
public static class QuietGameAudio {
 public static string[] Apply(int[] pids) { var result=new List<string>();var en=(QDevices)new QuietDeviceEnumerator();
 try{for(int role=0;role<3;role++){QDevice device;if(en.GetDefaultAudioEndpoint(0,role,out device)!=0)continue;object manager;var iid=new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");Marshal.ThrowExceptionForHR(device.Activate(ref iid,23,IntPtr.Zero,out manager));QSessionList sessions;Marshal.ThrowExceptionForHR(((QSessions)manager).GetSessionEnumerator(out sessions));int count;sessions.GetCount(out count);
 for(int i=0;i<count;i++){object session;sessions.GetSession(i,out session);try{var control=session as QSession;if(control==null)continue;uint process;control.GetProcessId(out process);if(Array.IndexOf(pids,(int)process)<0)continue;var volume=session as QVolume;if(volume==null)continue;bool before,after;volume.GetMute(out before);var context=Guid.Empty;Marshal.ThrowExceptionForHR(volume.SetMute(true,ref context));volume.GetMute(out after);if(!before)result.Add("PID="+process+" muted="+after);}finally{Marshal.ReleaseComObject(session);}}
 Marshal.ReleaseComObject(sessions);Marshal.ReleaseComObject(manager);Marshal.ReleaseComObject(device);
 }}finally{Marshal.ReleaseComObject(en);}return result.ToArray(); }
}
'@
$quietDeadline=(Get-Date).AddSeconds($Seconds)
do {
    try {
        $quietProcesses=@(Get-Process -Name Unity,Edrath -ErrorAction SilentlyContinue)
        $quietIds=[int[]]@($quietProcesses | Where-Object { $_.Id -gt 0 } | ForEach-Object { $_.Id })
        if($quietIds.Length -gt 0){ [QuietGameAudio]::Apply($quietIds) }
    } catch { Write-Output $_.Exception.Message }
    if($Watch){Start-Sleep -Milliseconds 400}
} while($Watch -and (Get-Date) -lt $quietDeadline)
