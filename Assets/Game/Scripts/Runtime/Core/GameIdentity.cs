using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Edrath.Core
{
    public static class GameIdentity
    {
        public const string Title = "Edrath: El Último Mandato";
        // Published title and storage identity are independent. Keep existing Windows saves in place.
        public const string WindowsStorageName = "EDRARH";
        private static string windowsLocalLow;
        public static string PersistentRoot
        {
            get
            {
                string root=Application.persistentDataPath;
                bool windows=Application.platform==RuntimePlatform.WindowsEditor||Application.platform==RuntimePlatform.WindowsPlayer;
                return windows&&string.IsNullOrWhiteSpace(root)
                    ? ResolvePersistentRoot(root,Application.platform,ReadWindowsLocalLow(),Application.companyName)
                    : ResolvePersistentRoot(root,Application.platform);
            }
        }

        public static string ResolvePersistentRoot(string applicationRoot, RuntimePlatform platform, string windowsLocalLow=null, string companyName=null)
        {
            bool windows=platform==RuntimePlatform.WindowsEditor||platform==RuntimePlatform.WindowsPlayer;
            if (string.IsNullOrWhiteSpace(applicationRoot))
            {
                if(!windows||string.IsNullOrWhiteSpace(windowsLocalLow)||string.IsNullOrWhiteSpace(companyName))throw new ArgumentException("Application persistence path or Windows known folder/company required.",nameof(applicationRoot));
                return Path.Combine(Path.GetFullPath(windowsLocalLow),companyName,WindowsStorageName);
            }
            if (platform != RuntimePlatform.WindowsEditor && platform != RuntimePlatform.WindowsPlayer) return applicationRoot;
            string parent = Path.GetDirectoryName(Path.GetFullPath(applicationRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrEmpty(parent)) throw new ArgumentException("Application persistence path must have a company directory.", nameof(applicationRoot));
            return Path.Combine(parent, WindowsStorageName);
        }

        // LocalLow has no Environment.SpecialFolder member in Unity's .NET profile.
        // Query its Windows known-folder ID, respecting redirected user profiles.
        private static string ReadWindowsLocalLow()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if(windowsLocalLow!=null)return windowsLocalLow;
            var id=new Guid("A520A1A4-1780-4FF6-BD18-167343C5AF16");IntPtr pointer=IntPtr.Zero;
            try
            {
                int hr=SHGetKnownFolderPath(ref id,0x4000,IntPtr.Zero,out pointer); // KF_FLAG_DONT_VERIFY, no creation.
                if(hr>=0&&pointer!=IntPtr.Zero)return windowsLocalLow=Marshal.PtrToStringUni(pointer);
                if(hr!=unchecked((int)0x80070002)&&hr!=unchecked((int)0x80070003))Marshal.ThrowExceptionForHR(hr);
                string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,Environment.SpecialFolderOption.DoNotVerify);
                if(string.IsNullOrEmpty(local))local=Environment.GetEnvironmentVariable("LOCALAPPDATA");
                windowsLocalLow=ResolveConventionalWindowsLocalLow(local);
                Debug.LogWarning("[EDRATH-STORAGE] LocalLow known-folder lookup unavailable (0x"+hr.ToString("X8")+"); using the conventional LocalApplicationData sibling: "+windowsLocalLow);
                return windowsLocalLow;
            }
            finally{if(pointer!=IntPtr.Zero)Marshal.FreeCoTaskMem(pointer);}
#else
            throw new PlatformNotSupportedException("Windows known folder requested on another platform.");
#endif
        }
        public static string ResolveConventionalWindowsLocalLow(string localApplicationData)
        {
            if(string.IsNullOrWhiteSpace(localApplicationData)||!Path.IsPathRooted(localApplicationData))throw new ArgumentException("An absolute Windows LocalApplicationData path is required.");
            string local=Path.GetFullPath(localApplicationData).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(!string.Equals(Path.GetFileName(local),"Local",StringComparison.OrdinalIgnoreCase)||!string.Equals(Path.GetFileName(Path.GetDirectoryName(local)),"AppData",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Nonstandard LocalApplicationData layout; refusing to guess a LocalLow folder.");
            return Path.Combine(Path.GetDirectoryName(local),"LocalLow");
        }
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [DllImport("shell32.dll",ExactSpelling=true)] private static extern int SHGetKnownFolderPath(ref Guid id,uint flags,IntPtr token,out IntPtr path);
#endif
    }
}
