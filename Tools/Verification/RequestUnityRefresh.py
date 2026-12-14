"""Post the existing Assets/Refresh menu command to one Editor; never activate a window."""
import ctypes,sys
from ctypes import wintypes as W
u=ctypes.WinDLL('user32',use_last_error=True)
u.GetMenu.argtypes=[W.HWND];u.GetMenu.restype=W.HMENU
u.GetSubMenu.argtypes=[W.HMENU,ctypes.c_int];u.GetSubMenu.restype=W.HMENU
u.GetMenuItemCount.argtypes=[W.HMENU];u.GetMenuItemCount.restype=ctypes.c_int
u.GetMenuStringW.argtypes=[W.HMENU,W.UINT,W.LPWSTR,ctypes.c_int,W.UINT]
u.GetMenuItemID.argtypes=[W.HMENU,ctypes.c_int];u.GetMenuItemID.restype=W.UINT
u.PostMessageW.argtypes=[W.HWND,W.UINT,W.WPARAM,W.LPARAM]
u.GetWindowThreadProcessId.argtypes=[W.HWND,ctypes.POINTER(W.DWORD)]
target=int(sys.argv[1]);windows=[]
callback=ctypes.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
@callback
def collect(hwnd,unused):
    process=W.DWORD();u.GetWindowThreadProcessId(hwnd,ctypes.byref(process))
    if process.value==target and u.GetMenu(hwnd):windows.append(hwnd)
    return True
u.EnumWindows.argtypes=[callback,W.LPARAM];u.EnumWindows(collect,0)
def name(menu,index):
    text=ctypes.create_unicode_buffer(256);u.GetMenuStringW(menu,index,text,256,0x400);return text.value.replace('&','').split('\t')[0]
for hwnd in windows:
    menu=u.GetMenu(hwnd)
    for i in range(u.GetMenuItemCount(menu)):
        if name(menu,i)!='Assets':continue
        submenu=u.GetSubMenu(menu,i)
        for j in range(u.GetMenuItemCount(submenu)):
            if name(submenu,j)=='Refresh':
                if not u.PostMessageW(hwnd,0x111,u.GetMenuItemID(submenu,j),0):raise ctypes.WinError(ctypes.get_last_error())
                print('Assets/Refresh posted to existing Editor; OS foreground and Windows execution policy unchanged.');raise SystemExit(0)
raise RuntimeError('Safe existing Assets/Refresh command not found.')
