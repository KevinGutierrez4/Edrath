from pathlib import Path
import sys, subprocess, json

root=Path(__file__).resolve().parents[2]
candidate=root/'ArtDirection/candidates/HybridWardrobe_v001'
ident=sys.argv[1]
assert ident.replace('-','').isalnum()
profile=root/'.phase-private'/('HybridWardrobeBrowser-'+ident)
folder=candidate/'Evidence'/('Browser-'+ident)
profile.mkdir(parents=True,exist_ok=False)
folder.mkdir(parents=True,exist_ok=False)
args=['C:/Program Files/Google/Chrome/Application/chrome.exe','--headless=new','--disable-gpu','--disable-background-networking','--disable-extensions','--no-first-run','--no-default-browser-check','--no-pings','--hide-scrollbars','--window-size=1280,1100','--force-device-scale-factor=1','--run-all-compositor-stages-before-draw','--virtual-time-budget=3000','--user-data-dir='+str(profile),'--screenshot='+str(folder/'Review.png'),'--dump-dom',(candidate/'Review.html').as_uri()]
result=subprocess.run(args,capture_output=True,timeout=40,creationflags=subprocess.CREATE_NO_WINDOW)
ready=b'data-ready="true"' in result.stdout
receipt=dict(exitCode=result.returncode,ready=ready,pngExists=(folder/'Review.png').exists(),screenshot=(folder/'Review.png').relative_to(root).as_posix(),scope='Real headless Chrome screenshot of embedded local QA gallery; not a Unity game capture')
(folder/'Result.json').write_text(json.dumps(receipt,indent=2))
(candidate/'ReviewBrowserCheck.json').write_text(json.dumps(receipt,indent=2))
print(json.dumps(receipt))
assert result.returncode==0 and ready and receipt['pngExists']
