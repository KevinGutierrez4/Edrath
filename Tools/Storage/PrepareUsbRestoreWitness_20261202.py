import json,zipfile,hashlib,time
from pathlib import Path
root=Path.cwd();usb=Path('D:/EdrathLibrary');review=root/'Docs/ExternalLibrary/Transfer_20261202_01';archive=usb/'Packs/history-transfer-20261202-01/Archives/part-001.zip'
with zipfile.ZipFile(archive) as z:
 info=min(z.infolist(),key=lambda i:len(i.filename));data=z.read(info)
entry={'originalPath':info.filename,'usbPath':archive.relative_to(usb).as_posix(),'storage':'zip','member':info.filename,'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),'title':'Restore diagnostic','text':''}
media=next((usb/'Packs/history-transfer-20261202-01/Files/Docs').rglob('*.png'));relative=media.relative_to(usb/'Packs/history-transfer-20261202-01/Files').as_posix();entry2={'originalPath':relative,'usbPath':media.relative_to(usb).as_posix(),'storage':'file','bytes':media.stat().st_size,'sha256':hashlib.sha256(media.read_bytes()).hexdigest(),'title':'Raw restore diagnostic','text':''}
p=usb/'Packs/restore-check-20261202-01';p.mkdir(exist_ok=False);(p/'Manifest.json').write_text(json.dumps({'id':'restore-check-20261202-01','diagnostic':True,'format':'verified-files-and-zip','verifiedUtc':time.strftime('%Y-%m-%dT%H:%M:%SZ',time.gmtime()),'archives':[{'usbPath':archive.relative_to(usb).as_posix(),'sha256':hashlib.sha256(archive.read_bytes()).hexdigest()}],'files':[entry,entry2]}),encoding='utf-8')
fixture=review/'RestoreWitness';(fixture/'Assets').mkdir(parents=True);(fixture/'ProjectSettings').mkdir();(review/'RestoreWitnessEntries.json').write_text(json.dumps([entry,entry2]),encoding='utf-8');print('Prepared real ZIP/raw restoration diagnostic')
