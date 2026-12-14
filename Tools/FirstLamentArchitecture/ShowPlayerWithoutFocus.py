"""Show only the opt-in player window without activating it; never drive the Editor."""
import ctypes
from ctypes import wintypes
import json
import os
from pathlib import Path
import sys
import time

pid, expected, output = int(sys.argv[1]), Path(sys.argv[2]).resolve(), Path(sys.argv[3])
if output.exists():
    raise RuntimeError("Preserve previous reveal evidence")
user = ctypes.WinDLL("user32", use_last_error=True)
kernel = ctypes.WinDLL("kernel32", use_last_error=True)
kernel.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
kernel.OpenProcess.restype = wintypes.HANDLE
kernel.QueryFullProcessImageNameW.argtypes = [wintypes.HANDLE, wintypes.DWORD, wintypes.LPWSTR, ctypes.POINTER(wintypes.DWORD)]
kernel.CloseHandle.argtypes = [wintypes.HANDLE]
handle = kernel.OpenProcess(0x1000, False, pid)
if not handle:
    raise RuntimeError("Player process unavailable")
try:
    name = ctypes.create_unicode_buffer(32768)
    size = wintypes.DWORD(len(name))
    if not kernel.QueryFullProcessImageNameW(handle, 0, name, ctypes.byref(size)) or os.path.normcase(name.value) != os.path.normcase(str(expected)):
        raise RuntimeError("Refuse showing an unrelated process")
finally:
    kernel.CloseHandle(handle)

callback_type = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
user.EnumWindows.argtypes = [callback_type, wintypes.LPARAM]
user.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
user.GetClassNameW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
user.GetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
user.GetClientRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
user.ShowWindowAsync.argtypes = [wintypes.HWND, ctypes.c_int]
user.IsWindowVisible.argtypes = [wintypes.HWND]
user.GetForegroundWindow.restype = wintypes.HWND
before = user.GetForegroundWindow()
found = []

@callback_type
def inspect(window, unused):
    owner = wintypes.DWORD()
    user.GetWindowThreadProcessId(window, ctypes.byref(owner))
    if owner.value == pid:
        window_class = ctypes.create_unicode_buffer(256)
        title = ctypes.create_unicode_buffer(256)
        rect = wintypes.RECT()
        user.GetClassNameW(window, window_class, len(window_class))
        user.GetWindowTextW(window, title, len(title))
        user.GetClientRect(window, ctypes.byref(rect))
        if (window_class.value == "UnityWndClass" and title.value.startswith("Edrath")
                and rect.right - rect.left >= 640 and rect.bottom - rect.top >= 360):
            found.append(window)
            return False
    return True

deadline = time.monotonic() + 55
shown = False
observed = []
last_request = 0
visible_since = None
while time.monotonic() < deadline:
    # Re-enumerate: the startup window may be replaced while the player initializes.
    found.clear()
    user.EnumWindows(inspect, 0)
    if found:
        window = found[0]
        if window not in observed:
            observed.append(window)
        if not user.IsWindowVisible(window):
            visible_since = None
            if time.monotonic() - last_request > .5:
                user.ShowWindowAsync(window, 4)  # SW_SHOWNOACTIVATE; never take foreground focus.
                last_request = time.monotonic()
        elif visible_since is None:
            visible_since = time.monotonic()
        elif time.monotonic() - visible_since >= .5:
            shown = True
            break
    else:
        visible_since = None
    time.sleep(.1)
output.write_text(json.dumps({"pid": pid, "exe": str(expected), "shown": shown,
    "showCommand": "SW_SHOWNOACTIVATE", "foregroundBefore": before,
    "foregroundAfter": user.GetForegroundWindow(), "foregroundForced": False,
    "observedHandles": observed, "stableVisibleSeconds": .5}, indent=2), encoding="utf-8")
sys.exit(0 if shown else 2)
