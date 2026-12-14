"""Explicit resumable Studio operations. No commercial API, automatic re-rolls, or scene changes."""
from pathlib import Path
import argparse
import datetime
import hashlib
import importlib.util
import json
import os
import queue
import struct
import subprocess
import sys
import time
import shutil
import urllib.error
import urllib.parse
import urllib.request

ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/TripoStudioProduction_20261125_01'
RAW=ROOT/'ArtDirection/raw/3d/VeldrathStudio_v001'
CLIENT=Path.home()/'.codex/backups/TripoStudioMCP_20261125T215339928Z/StudioReadOnlyProbe.py'
spec=importlib.util.spec_from_file_location('verified_codex_mcp_transport',CLIENT)
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
REGISTRY=Path.home()/'.agents/skills/art-asset-registry/scripts/registry.py'

def utc():return datetime.datetime.now(datetime.timezone.utc).isoformat()
def write(p,obj):
    temp=p.with_name(p.name+'.tmp-'+str(os.getpid()))
    temp.write_text(json.dumps(obj,indent=2),encoding='utf-8')
    os.replace(temp,p)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def safe(x):
    if isinstance(x,dict):return {k:safe(v) for k,v in x.items() if not any(s in k.lower() for s in ['url','token','cookie','authorization','secret'])}
    if isinstance(x,list):return [safe(v) for v in x]
    if isinstance(x,str) and ('https://' in x or 'http://' in x):return '[temporary delivery link omitted]'
    return x
def unpack(r):
    d=r.get('structuredContent')
    if not isinstance(d,dict):
        texts='\n'.join(c.get('text','') for c in r.get('content',[]) if c.get('type')=='text')
        try:d=json.loads(texts)
        except json.JSONDecodeError:d={'message':texts}
    return bool(r.get('isError')),d

class Blocker(RuntimeError):pass

class Production:
    def __init__(self,codex):
        self.rpc=module.CodexRpc(codex)
        self.rpc.call('initialize',{'clientInfo':{'name':'veldrath_studio_production','version':'1.0.0'},'capabilities':{'experimentalApi':True}})
        self.rpc.send({'method':'initialized','params':{}})
        r=self.rpc.call('thread/start',{'cwd':str(DOC),'ephemeral':True,'approvalPolicy':'never'})
        self.thread=r['thread']['id']
    def call(self,name,args):
        assert name in ['tripo_text_to_model','tripo_image_to_model','tripo_create_image_upload_grant','tripo_export_model','tripo_get_model_task',
                        'tripo_get_model_asset','tripo_get_model_export','tripo_get_model_task_by_idempotency_key']
        return unpack(self.rpc.call('mcpServer/tool/call',{'server':'tripo-studio','threadId':self.thread,'tool':name,'arguments':args},timeout=60))
    def stop(self,asset,stage,data):
        write(DOC/'ProductionBlocker.json',{'utc':utc(),'asset':asset,'stage':stage,'response':safe(data),
              'automaticNewSubmissionsStopped':True,'chargeVerified':False})
        raise Blocker(json.dumps(safe(data)))
    def operation(self,item,stage,tool,args):
        folder=RAW/item['id'];path=folder/(stage+'-op.json')
        if path.exists():
            op=json.loads(path.read_text())
            if op.get('task'):
                task=op['task']
                if task.get('status')=='success':return task
            else:
                err,data=self.call('tripo_get_model_task_by_idempotency_key',{'creation_tool':tool,'idempotency_key':args['idempotency_key']})
                if err or not data.get('found'):self.stop(item['id'],stage,{'acceptanceAndChargingUnresolved':True,'recovery':data})
                task=data['task'];op['task']=task;write(path,op)
        else:
            op={'utc':utc(),'creation_tool':tool,'idempotency_key':args['idempotency_key'],'arguments':args,'submissionCount':1}
            with path.open('x',encoding='utf-8') as f:json.dump(op,f,indent=2)
            print(json.dumps({'asset':item['id'],'stage':stage,'state':'submitting'}),flush=True)
            try:err,data=self.call(tool,args)
            except (TimeoutError,queue.Empty):
                err,data=self.call('tripo_get_model_task_by_idempotency_key',{'creation_tool':tool,'idempotency_key':args['idempotency_key']})
                if err or not data.get('found'):self.stop(item['id'],stage,{'acceptanceAndChargingUnresolved':True,'recovery':data})
            if err:
                error=data.get('error',data)
                if isinstance(error,dict) and error.get('action')=='recover_task':
                    err,data=self.call('tripo_get_model_task_by_idempotency_key',{'creation_tool':tool,'idempotency_key':args['idempotency_key']})
                    if err or not data.get('found'):self.stop(item['id'],stage,{'acceptanceAndChargingUnresolved':True,'recovery':data})
                else:
                    op['error']=safe(data);write(path,op);self.stop(item['id'],stage,data)
            task=data.get('task')
            if not task or not task.get('task_id'):self.stop(item['id'],stage,{'unresolvedSubmission':safe(data)})
            op['task']=safe(task);write(path,op)
        print(json.dumps({'asset':item['id'],'stage':stage,'task':safe(task)}),flush=True)
        deadline=time.monotonic()+1200;last=None
        while task.get('status')!='success':
            if task.get('status') in ['fail','failed','cancel','cancelled','expire','banned']:
                self.stop(item['id'],stage,{'terminalTask':task})
            if time.monotonic()>deadline:self.stop(item['id'],stage,{'pendingAfterBoundedWait':task})
            time.sleep(15)
            err,data=self.call('tripo_get_model_task',{'task_id':task['task_id']})
            if err:self.stop(item['id'],stage,data)
            task=data['task'];op['task']=safe(task);op['lastReadUtc']=utc();write(path,op)
            if task.get('status')!=last:
                print(json.dumps({'asset':item['id'],'stage':stage,'task':safe(task)}),flush=True);last=task.get('status')
        return task
    def get(self,tool,args,asset,stage):
        err,data=self.call(tool,args)
        if err:self.stop(asset,stage,data)
        return data
    def close(self):self.rpc.close()

def download(url,path):
    if path.exists():return
    if urllib.parse.urlparse(url).scheme!='https':raise Blocker('Delivery URL not HTTPS')
    req=urllib.request.Request(url,headers={'User-Agent':'Codex-Tripo-Studio-Production/1.0'})
    try:
        with urllib.request.urlopen(req,timeout=60) as r:
            data=r.read()
    except urllib.error.HTTPError as e:raise Blocker(f'Download HTTP {e.code}; URL withheld') from None
    with path.open('xb') as f:f.write(data)

def reference_upload(pipeline,item,folder):
    receipt=folder/'reference-upload-private.json'
    if receipt.exists():return json.loads(receipt.read_text())['object_key']
    source=ROOT/item['referenceImage'];data=source.read_bytes()
    if data.startswith(b'\x89PNG\r\n\x1a\n'):mime='image/png';ext='.png'
    elif data.startswith(b'\xff\xd8'):mime='image/jpeg';ext='.jpg'
    elif data[:4]==b'RIFF' and data[8:12]==b'WEBP':mime='image/webp';ext='.webp'
    else:raise Blocker('Unsupported reference image signature')
    if not 0<len(data)<=20*1024*1024:raise Blocker('Reference outside image upload size limits')
    ref=folder/('reference'+ext)
    if not ref.exists():shutil.copy2(source,ref)
    write(folder/'reference-provenance.json',{'source':item['referenceImage'],'sha256':sha(source),'mime':mime,'bytes':len(data),'meaning':'Image guidance from the preserved high-resolution model; not an identical-topology copy.'})
    grant=pipeline.get('tripo_create_image_upload_grant',{'content_type':mime,'size_bytes':len(data)},item['id'],'reference upload')['upload_grant']
    if urllib.parse.urlparse(grant['upload_url']).scheme!='https':raise Blocker('Upload grant not HTTPS')
    class NoRedirect(urllib.request.HTTPRedirectHandler):
        def redirect_request(self,*args,**kwargs):raise Blocker('Refused cross-origin or redirected upload')
    opener=urllib.request.build_opener(NoRedirect())
    request=urllib.request.Request(grant['upload_url'],data=data,headers=grant['required_headers'],method='PUT')
    try:
        with opener.open(request,timeout=60) as response:
            if response.status not in [200,201,204]:raise Blocker('Unexpected upload response status')
    except urllib.error.HTTPError as e:raise Blocker(f'Reference upload HTTP {e.code}; grant not logged') from None
    # Only the opaque object key is retained privately for recovery, never the signed grant/headers.
    write(receipt,{'object_key':grant['object_key'],'uploaded':True,'mime':mime,'sha256':sha(source)})
    return grant['object_key']

def inspect_glb(path):
    blob=path.read_bytes()
    if len(blob)<20 or blob[:4]!=b'glTF':raise Blocker('Downloaded source is not a GLB')
    _,version,total=struct.unpack_from('<4sII',blob)
    if version!=2 or total!=len(blob):raise Blocker('Invalid GLB header/length')
    size,kind=struct.unpack_from('<II',blob,12)
    d=json.loads(blob[20:20+size]);offset=20+size
    binbytes=b''
    while offset+8<=len(blob):
        n,k=struct.unpack_from('<II',blob,offset)
        if k==0x004e4942:binbytes=blob[offset+8:offset+8+n]
        offset+=8+n
    r={'validGlb':True,'bytes':len(blob),'meshes':len(d.get('meshes',[])),
       'materials':len(d.get('materials',[])),'images':len(d.get('images',[])),
       'triangles':0,'primitives':0,'uvPresent':True,'normalPresent':True,
       'extensionsRequired':d.get('extensionsRequired',[]),'positionBounds':[],
       'materialSlots':[],'textures':[],'geometryDecoded':False}
    for m in d.get('meshes',[]):
        for p in m.get('primitives',[]):
            r['primitives']+=1;a=p.get('attributes',{})
            r['uvPresent'] &= 'TEXCOORD_0' in a;r['normalPresent'] &= 'NORMAL' in a
            if 'POSITION' in a:
                pos=d['accessors'][a['POSITION']];r['positionBounds'].append({'min':pos.get('min'),'max':pos.get('max'),'vertices':pos['count']})
            if p.get('mode',4)==4 and 'indices' in p:r['triangles']+=d['accessors'][p['indices']]['count']//3
    for m in d.get('materials',[]):
        r['materialSlots'].append({'baseColor':bool(m.get('pbrMetallicRoughness',{}).get('baseColorTexture')),
                                  'metallicRoughness':bool(m.get('pbrMetallicRoughness',{}).get('metallicRoughnessTexture')),
                                  'normal':bool(m.get('normalTexture')),'occlusion':bool(m.get('occlusionTexture'))})
    for i,img in enumerate(d.get('images',[])):
        if 'bufferView' not in img:continue
        v=d['bufferViews'][img['bufferView']]
        if v.get('buffer',0)!=0:continue
        data=binbytes[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']]
        ext='.png' if data.startswith(b'\x89PNG') else '.jpg' if data.startswith(b'\xff\xd8') else '.bin'
        image=path.parent/f'texture-{i}{ext}'
        if not image.exists():image.write_bytes(data)
        dims=list(struct.unpack_from('>II',data,16)) if ext=='.png' else None
        r['textures'].append({'file':image.name,'bytes':len(data),'dimensions':dims,'mime':img.get('mimeType')})
    return r

def register(item,stage,files,metrics=None):
    folder=RAW/item['id'];marker=folder/(stage+'-registry.json')
    if marker.exists():return
    ident='phase9/tripo-studio/v001/'+item['id'].lower()+'/'+stage
    record={'id':ident,'kind':'mesh','class':'hero-prop' if item['group'] in ['bridges','monuments','transition'] else 'env-prop',
      'status':'candidate','source':'generated',
      'files':[{'path':p.relative_to(ROOT).as_posix(),'role':'preview' if 'preview' in p.name else 'source' if stage=='generation' else 'derived'} for p in files],
      'tool':{'script':'Tools/TripoStudio/Production.py','version':'1'},
      'params':{'model':item['modelVersion'],'prompt_file':item['promptFile'],
                'prompt_sha256':sha(ROOT/item['promptFile']),'server_label':'tripo-studio',
                'target_triangles':item['targetTriangles']},
      'links':[{'rel':'made-under','to':'spec:veldrath-studio-production-01','rev':item.get('artBriefRevision',1)}],
      'note':'Raw Studio candidate. No human artistic approval; no campaign replacement.'}
    if stage=='export':record['parent']=['phase9/tripo-studio/v001/'+item['id'].lower()+'/generation']
    if stage=='generation' and item.get('referenceSourceId'):
        record['parent']=['phase9/tripo-studio/v001/'+item['referenceSourceId'].lower()+'/generation']
        record['inputs']=[{'path':item['referenceImage'],'sha256':sha(ROOT/item['referenceImage'])}]
        record['params']['generation_input']='image-guided budget revision'
    if metrics:record['gates']=[{'name':'glb-header','value':True,'limit':True,'pass':True}]
    request=folder/(stage+'-registry-input.json');write(request,record)
    result=subprocess.run([sys.executable,str(REGISTRY),'record','--root',str(ROOT),'--json',str(request)],capture_output=True,text=True,encoding='utf-8',cwd=ROOT)
    write(marker,{'exitCode':result.returncode,'stdout':result.stdout,'stderr':result.stderr})
    if result.returncode:raise Blocker('Registry refused new candidate; see sanitized registry receipt')

def update_state():
    manifest=json.loads((DOC/'ProductionManifest.json').read_text())
    active={i['id']:i for i in manifest['items']}
    generated=[];exported=[]
    for folder in RAW.iterdir():
        p=folder/'generation-op.json'
        if p.exists() and json.loads(p.read_text()).get('task',{}).get('status')=='success':generated.append(folder.name)
        p=folder/'export-op.json'
        if p.exists() and json.loads(p.read_text()).get('task',{}).get('status')=='success':exported.append(folder.name)
    write(DOC/'ProductionState.json',{'updatedUtc':utc(),'status':'in progress; first representative quality gate',
          'closed':False,'generated':len(generated),'generatedIds':generated,
          'exported':len(exported),'exportedIds':exported,'humanArtApproval':False,
          'activeCatalogueGenerated':[n for n in generated if n in active],
          'historicalGenerated':[n for n in generated if n not in active],
          'activeCatalogueReferenceCredits':sum(active[n]['referenceGenerationCredits'] for n in generated if n in active),
          'actualChargeVerified':False})

def main():
    ap=argparse.ArgumentParser();ap.add_argument('action',choices=['generate','export']);ap.add_argument('asset');ap.add_argument('--codex',required=True)
    opts=ap.parse_args();manifest=json.loads((DOC/'ProductionManifest.json').read_text())
    item=next(x for x in manifest['items'] if x['id']==opts.asset);folder=RAW/item['id']
    pipeline=Production(opts.codex)
    try:
        if opts.action=='generate':
            args={'family':item['family'],'model_version':item['modelVersion'],'texture':True,
              'texture_quality':item.get('textureQuality','standard'),'pbr':True,'quad':False,'face_limit':item['targetTriangles'],
              'idempotency_key':'veldrath-studio-v001-'+item['id']+'-generation-01'}
            args['face_limit']=item.get('faceLimit',item['targetTriangles'])
            tool='tripo_text_to_model'
            existing=folder/'generation-op.json'
            if item.get('generationInput')=='image':
                tool='tripo_image_to_model'
                if existing.exists():args=json.loads(existing.read_text())['arguments']
                else:
                    args['image_key']=reference_upload(pipeline,item,folder)
                    args['delight']=True
            else:args['prompt_text']=(ROOT/item['promptFile']).read_text(encoding='utf-8')
            task=pipeline.operation(item,'generation',tool,args)
            if not task.get('model_ids'):pipeline.stop(item['id'],'generation',{'successWithoutModelIds':task})
            asset=pipeline.get('tripo_get_model_asset',{'model_id':task['model_ids'][0]},item['id'],'delivery')
            write(folder/'generation-result.json',safe(asset))
            model=asset['model']
            if not model.get('model_url'):pipeline.stop(item['id'],'delivery',{'modelDownloadUnavailable':model['model_id']})
            download(model['model_url'],folder/'source.glb')
            if model.get('image_url'):download(model['image_url'],folder/'studio-preview.png')
            metrics=inspect_glb(folder/'source.glb');write(folder/'source-metrics.json',metrics)
            files=[folder/'source.glb',ROOT/item['promptFile'],folder/'generation-result.json',folder/'source-metrics.json']
            if (folder/'studio-preview.png').exists():files.append(folder/'studio-preview.png')
            files.extend(x for x in folder.glob('reference*') if x.name!='reference-upload-private.json')
            files.extend(sorted(folder.glob('texture-*')))
            register(item,'generation',files,metrics)
            if item.get('hardTriangleCeiling') and metrics['triangles']>item['hardTriangleCeiling']:
                pipeline.stop(item['id'],'geometry quality gate',{'triangles':metrics['triangles'],'ceiling':item['hardTriangleCeiling'],'outcome':'Source preserved; not eligible for runtime use.'})
            print(json.dumps({'asset':item['id'],'generated':True,'taskId':task['task_id'],
                              'modelId':model['model_id'],'metrics':metrics}),flush=True)
        else:
            source=json.loads((folder/'generation-op.json').read_text())['task']
            assert source['status']=='success'
            model_id=source['model_ids'][0]
            # Explicit Unity preparation requires a natively importable FBX, not another GLB export.
            args={'source_model_id':model_id,'format':'fbx','fbx_preset':'blender',
                  'texture_packaging':'embedded','texture_size':item.get('textureSize',2048),'name':item['id'],
                  'idempotency_key':'veldrath-studio-v001-'+item['id']+'-fbx-01'}
            task=pipeline.operation(item,'export','tripo_export_model',args)
            if not task.get('export_id'):pipeline.stop(item['id'],'export',{'successWithoutExportId':task})
            data=pipeline.get('tripo_get_model_export',{'export_id':task['export_id']},item['id'],'export delivery')
            write(folder/'export-result.json',safe(data));result=data['export']
            if not result.get('download_url'):pipeline.stop(item['id'],'export delivery',{'downloadUnavailable':result['export_id']})
            name=Path(result['file_name']).name
            if not name or len(name)>240:raise Blocker('Unsafe export filename')
            target=folder/name
            if target.suffix.lower() not in ['.fbx','.zip']:target=folder/(item['id']+'.fbx')
            download(result['download_url'],target)
            register(item,'export',[target,folder/'export-result.json'])
            print(json.dumps({'asset':item['id'],'exported':True,'file':str(target),
                             'bytes':target.stat().st_size,'sha256':sha(target),'signatureHex':target.read_bytes()[:24].hex()}),flush=True)
    except Blocker as e:
        print(json.dumps({'blocked':True,'asset':item['id'],'reason':str(e)}),flush=True)
        raise SystemExit(2)
    finally:
        update_state();pipeline.close()

if __name__=='__main__':main()
