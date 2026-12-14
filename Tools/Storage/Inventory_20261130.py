import os,json,gzip,ctypes,time
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/DevelopmentRoadmap/UnusedCleanup_20261130_01';doc.mkdir(exist_ok=True)
folders=['Assets','Docs','ArtDirection','Builds','.phase-tests','Library','.phase-backups','.phase-tools','Evidence','Logs','Temp']
fn=ctypes.windll.kernel32.GetCompressedFileSizeW;fn.argtypes=[ctypes.c_wchar_p,ctypes.POINTER(ctypes.c_ulong)];fn.restype=ctypes.c_ulong
files=[];groups={};seen=set();links={}
def scan(folder):
    for entry in os.scandir(folder):
        if entry.is_symlink():continue
        if entry.is_dir(follow_symlinks=False):scan(entry.path)
        elif entry.is_file(follow_symlinks=False):
            s=os.stat(entry.path,follow_symlinks=False);p=Path(entry.path).relative_to(root).as_posix();high=ctypes.c_ulong();low=fn(entry.path,ctypes.byref(high));allocated=(high.value<<32)|low
            if low==0xffffffff and ctypes.windll.kernel32.GetLastError():allocated=None
            record=dict(path=p,bytes=s.st_size,allocated=allocated,mtime=s.st_mtime,ino=str(s.st_ino),links=s.st_nlink)
            files.append(record);key='/'.join(p.split('/')[:2]);g=groups.setdefault(key,dict(files=0,logical=0,uniqueAllocated=0));g['files']+=1;g['logical']+=s.st_size
            if s.st_ino not in seen:g['uniqueAllocated']+=allocated or 0;seen.add(s.st_ino)
            identity=(s.st_dev,s.st_ino);links.setdefault(identity,[]).append(p)
            if identity not in seen:seen.add(identity);g['uniqueAllocated']+=allocated or 0
for folder in folders:
    if (root/folder).exists():scan(root/folder)
with gzip.open(doc/'Inventory.json.gz','wt',encoding='utf-8') as out:json.dump(dict(timeUtc=time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),root=str(root),files=files,groups=groups),out,separators=(',',':'))
ordered=sorted(groups.items(),key=lambda x:x[1]['uniqueAllocated'],reverse=True)
(doc/'SizeSummary.json').write_text(json.dumps(ordered,indent=2),encoding='utf-8');print(json.dumps(dict(files=len(files),top=ordered[:30]),indent=2))
