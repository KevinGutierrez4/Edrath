"""Inspect the delivered collection, preserving the original; no remote work."""
from pathlib import Path
import hashlib,json,math,struct,sys,datetime
ROOT=Path(__file__).resolve().parents[2]
DOC=ROOT/'Docs/Phase9/FirstLamentCollection_20261127_01'
RAW=ROOT/'ArtDirection/raw/3d/FirstLamentCollection_20261127_01'

def image_size(data):
    if data.startswith(b'\x89PNG\r\n\x1a\n'):return list(struct.unpack_from('>II',data,16))
    if data.startswith(b'\xff\xd8'):
        i=2
        while i+8<len(data):
            if data[i]!=255:i+=1;continue
            mark=data[i+1]
            if mark==0xda:break
            length=struct.unpack_from('>H',data,i+2)[0]
            if mark in (0xc0,0xc1,0xc2,0xc3,0xc5,0xc6,0xc7,0xc9,0xca,0xcb,0xcd,0xce,0xcf):return [struct.unpack_from('>H',data,i+7)[0],struct.unpack_from('>H',data,i+5)[0]]
            i+=length+2
    return None

def main():
    source=RAW/'source.glb';blob=source.read_bytes()
    if len(blob)<20 or blob[:4]!=b'glTF':raise ValueError('Not a GLB binary')
    magic,version,length=struct.unpack_from('<4sII',blob)
    if version!=2 or length!=len(blob):raise ValueError('GLB version/total length mismatch')
    chunks=[];offset=12;doc=None;binary=None
    while offset<len(blob):
        if offset+8>len(blob):raise ValueError('Truncated chunk header')
        size,kind=struct.unpack_from('<II',blob,offset);offset+=8
        if offset+size>len(blob):raise ValueError('Truncated chunk')
        payload=blob[offset:offset+size];offset+=size
        chunks.append({'kind':kind,'bytes':size})
        if kind==0x4e4f534a:doc=json.loads(payload)
        if kind==0x004e4942:binary=payload
    if not isinstance(doc,dict) or binary is None:raise ValueError('Required JSON/BIN absent')
    buffers=doc.get('buffers',[])
    if not buffers or buffers[0].get('uri') or buffers[0]['byteLength']>len(binary):raise ValueError('Unexpected external/truncated buffer')
    for extra in buffers[1:]:
        if extra.get('uri') or not extra.get('extensions',{}).get('EXT_meshopt_compression',{}).get('fallback'):raise ValueError('Unexpected additional buffer')
    views=doc.get('bufferViews',[]);accessors=doc.get('accessors',[])
    for view in views:
        b=view.get('buffer',0)
        if b>=len(buffers) or view.get('byteOffset',0)+view['byteLength']>buffers[b]['byteLength']:raise ValueError('Invalid bufferView extent')
        c=view.get('extensions',{}).get('EXT_meshopt_compression')
        if c and (c.get('buffer',0)!=0 or c.get('byteOffset',0)+c['byteLength']>len(binary)):raise ValueError('Truncated meshopt payload')
    compressed=any('EXT_meshopt_compression' in v.get('extensions',{}) for v in views) or 'KHR_draco_mesh_compression' in doc.get('extensionsRequired',[])
    rows=[];triangles=0;vertices=0;finite=True;index_valid=True
    for mi,mesh in enumerate(doc.get('meshes',[])):
        for pi,p in enumerate(mesh.get('primitives',[])):
            attr=p.get('attributes',{});pos=accessors[attr['POSITION']];n=pos['count'];vertices+=n
            count=accessors[p['indices']]['count'] if 'indices' in p else n
            mode=p.get('mode',4)
            tris=count//3 if mode==4 else max(0,count-2) if mode in (5,6) else 0
            if mode==4 and count%3:raise ValueError('Incomplete triangle index triplet')
            triangles+=tris
            if not compressed and 'indices' in p:
                acc=accessors[p['indices']];view=views[acc['bufferView']];fmt={5121:'B',5123:'H',5125:'I'}[acc['componentType']];step=struct.calcsize(fmt)
                start=view.get('byteOffset',0)+acc.get('byteOffset',0);stride=view.get('byteStride',step)
                for k in range(acc['count']):
                    if struct.unpack_from('<'+fmt,binary,start+k*stride)[0]>=n:index_valid=False;break
            if not compressed and pos['componentType']==5126 and 'bufferView' in pos:
                view=views[pos['bufferView']];start=view.get('byteOffset',0)+pos.get('byteOffset',0);stride=view.get('byteStride',12)
                for k in range(n):
                    if not all(math.isfinite(x) for x in struct.unpack_from('<3f',binary,start+k*stride)):finite=False;break
            rows.append({'mesh':mi,'primitive':pi,'vertices':n,'triangles':tris,'material':p.get('material'),'mode':mode,'uv':'TEXCOORD_0' in attr,'normals':'NORMAL' in attr,'positionComponentType':pos['componentType'],'localBounds':{'min':pos.get('min'),'max':pos.get('max')}})
    textures=[]
    for i,img in enumerate(doc.get('images',[])):
        if 'uri' in img:raise ValueError('Unexpected external image; do not resolve arbitrary paths')
        v=views[img['bufferView']];data=binary[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']]
        ext='.png' if data.startswith(b'\x89PNG') else '.jpeg' if data.startswith(b'\xff\xd8') else '.ktx2' if data.startswith(b'\xabKTX 20') else '.bin'
        dest=RAW/('texture-'+str(i)+ext)
        if dest.exists():raise ValueError('Preserve existing extracted image')
        dest.write_bytes(data)
        textures.append({'index':i,'file':dest.relative_to(ROOT).as_posix(),'bytes':len(data),'sha256':hashlib.sha256(data).hexdigest(),'mime':img.get('mimeType'),'dimensions':image_size(data)})
    materials=[]
    for i,m in enumerate(doc.get('materials',[])):
        materials.append({'index':i,'name':m.get('name'),'alphaMode':m.get('alphaMode','OPAQUE'),'doubleSided':m.get('doubleSided',False),'pbr':m.get('pbrMetallicRoughness',{}),'normalTexture':m.get('normalTexture'),'occlusionTexture':m.get('occlusionTexture'),'emissiveTexture':m.get('emissiveTexture'),'extensions':m.get('extensions',{})})
    result={'utc':datetime.datetime.now(datetime.timezone.utc).isoformat(),'file':source.relative_to(ROOT).as_posix(),'sha256':hashlib.sha256(blob).hexdigest(),'bytes':len(blob),'validGlb':True,'version':version,'chunks':chunks,'triangles':triangles,'vertices':vertices,'meshCount':len(doc.get('meshes',[])),'nodeCount':len(doc.get('nodes',[])),'primitiveCount':len(rows),'materialCount':len(materials),'imageCount':len(textures),'geometryDecoded':not compressed,'finitePositions':finite if not compressed else None,'indicesInRange':index_valid if not compressed else None,'allNormals':all(r['normals'] for r in rows),'allUv':all(r['uv'] for r in rows),'primitives':rows,'textures':textures,'materials':materials,'extensionsRequired':doc.get('extensionsRequired',[]),'extensionsUsed':doc.get('extensionsUsed',[]),'generator':doc.get('asset',{}).get('generator'),'nodes':doc.get('nodes',[]),'notes':['Counts are unique mesh primitives, not a count of visually recognizable assets.','Accessor bounds are local; transformed world bounds and component sizes require native import.','Requested face_limit is not proof of actual output count.']}
    (DOC/'GlbInspection.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    (DOC/'SourceGltf.json').write_text(json.dumps(doc,indent=2),encoding='utf-8')
    print(json.dumps({k:result[k] for k in ['validGlb','bytes','triangles','vertices','meshCount','primitiveCount','materialCount','imageCount','geometryDecoded','finitePositions','indicesInRange','extensionsRequired']},ensure_ascii=False))
    print(json.dumps({'textures':textures},ensure_ascii=False))
    if not finite or not index_valid:raise SystemExit(2)
if __name__=='__main__':main()
