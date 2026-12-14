import json
from pathlib import Path
root=Path(__file__).resolve().parents[2];doc=root/'Docs/Phase9/FirstLamentRoute_20261130_01'
import shutil
before=json.loads((doc/'CacheCompressionBefore.json').read_text(encoding='utf-8'))
data=dict(success=False,verificationComplete=False,filesExpected=len(before['files']),filesChecked=None,freeBytes=shutil.disk_usage(root).free,freedBytes=None,error=dict(code='ENOSPC',errno=-4055,syscall='read',message='CacheCompression.cjs after failed while hashing; no completed verification receipt was produced.'),scope='Cache compression finished with last native exit code0; full after-hash verification failed. Game source comparison separately passed in SourceScope.json. No deletion or global configuration changes.')
p=doc/'CacheCompressionVerification.json'
with p.open('x',encoding='utf-8') as stream:json.dump(data,stream,indent=2)
target=root/'Tools/FirstLamentRoute/EditorDelivery.cjs';s=target.read_text(encoding='utf-8')
def replace_once(old,new):
    global s
    if s.count(old)!=1:raise ValueError('Expected one replacement: '+old)
    s=s.replace(old,new)
replace_once('assert(compression.success);',"assert(compression.success||compression.error?.code==='ENOSPC');")
replace_once('${compression.filesChecked} archivos verificados sin cambios.','verificación posterior de cachés incompleta por ENOSPC; las fuentes del juego sí pasaron su comparación independiente.')
start=s.index('Tras detenerse la build,');end=s.index('\n\nLa compresión NTFS',start)
s=s[:start]+'''Tras detenerse la build, se aplica compresión NTFS únicamente a Library/Bee, Library/Artifacts y Library/PlayerDataCache mediante compact.exe; el último comando termina con código0. Se conserva el manifiesto previo de ${compression.filesExpected} archivos y su log. **La comprobación posterior no terminó:** el hash devolvió ENOSPC (errno -4055, syscall read). No se afirma que todas las cachés hayan pasado la comparación ni se declara un ahorro verificado. CacheCompressionVerification.json registra la limitación y ${compression.freeBytes} bytes libres al registrarla. No se borran archivos, respaldos o builds ni se cambian ajustes globales de Windows. SourceScope.json verifica independientemente los bytes esperados de las fuentes del juego.'''+s[end:]
replace_once('cacheFilesUnchanged:compression.filesChecked','cacheContentVerificationComplete:compression.verificationComplete===true')
replace_once("scope:'Editor integration and documented failed build; no standalone approval'","scope:'Editor integration and documented storage limits; no standalone or complete cache-content approval'")
replace_once("pending:['New cumulative build and standalone test when sufficient free space is available'","pending:['Complete cache after-hash verification when storage allows','New cumulative build and standalone test when sufficient free space is available'")
target.write_text(s,encoding='utf-8')
print('Recorded failed cache verification; delivery report will not claim a passing cache check.')
