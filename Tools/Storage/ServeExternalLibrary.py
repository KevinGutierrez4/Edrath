"""Read-only loopback library: resolve gallery images directly from verified ZIPs."""
import argparse, hashlib, json, mimetypes, os, shutil, zipfile, threading, gzip
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from pathlib import Path, PurePosixPath
from urllib.parse import unquote, urlsplit

parser=argparse.ArgumentParser();parser.add_argument('--root',required=True);parser.add_argument('--port',type=int,default=8766);args=parser.parse_args()
ROOT=Path(args.root).resolve();marker=json.loads((ROOT/'Library.json').read_text(encoding='utf-8-sig'))
assert marker['id']=='2d561e7f-6452-4464-bb90-c9f63cf8a0e1'
manifest=json.loads((ROOT/'Packs/project-docs-live-20261202-02/Manifest.json').read_text(encoding='utf-8-sig'))
assert manifest.get('verifiedUtc'),'Documentation pack must pass verification'
FILES={'Project/'+r['originalPath']:r for r in manifest['files']}
fullIndex=ROOT/'Project/Docs/ExternalLibrary/FullFileIndex.json.gz'
if fullIndex.is_file():
    with gzip.open(fullIndex,'rt',encoding='utf-8') as source:historical=json.load(source)
    for row in historical:
        FILES.setdefault('Project/'+row['originalPath'],row)
    del historical
DOC_COUNT=sum(key.startswith('Project/Docs/') for key in FILES)
ARCHIVES={};LOCK=threading.Lock()
class Handler(SimpleHTTPRequestHandler):
    def __init__(self,*a,**kw):super().__init__(*a,directory=str(ROOT),**kw)
    def do_POST(self):self.send_error(405,'Read-only library')
    do_PUT=do_POST;do_DELETE=do_POST;do_PATCH=do_POST
    def do_GET(self):self.deliver(False)
    def do_HEAD(self):self.deliver(True)
    def deliver(self,head):
        rel=unquote(urlsplit(self.path).path).lstrip('/')
        if '\\' in rel or '\x00' in rel or '..' in PurePosixPath(rel).parts:self.send_error(400,'Invalid library path');return
        if rel=='api/status':
            data=json.dumps({'libraryId':marker['id'],'readOnly':True,'documents':DOC_COUNT,'indexedFiles':len(FILES),'currentDocuments':len(manifest['files']),'zipGallerySupport':True}).encode()
            self.send_response(200);self.send_header('Content-Type','application/json');self.send_header('Content-Length',str(len(data)));self.end_headers()
            if not head:self.wfile.write(data)
            return
        parts=PurePosixPath(rel).parts
        if len(parts)>2 and parts[0]=='Project' and (parts[1] in ['Assets','ArtDirection'] or parts[1] in ['.phase-backups','.art-backups','.player-backups','.camera-backups'] and rel not in FILES):
            # These are still game sources on the laptop, never copies or writable routes.
            project=Path('C:/Users/Kevin/EDRARH');base=(project/parts[1]).resolve();source=(base/Path(*parts[2:])).resolve()
            try:source.relative_to(base)
            except ValueError:self.send_error(400,'Source path refused');return
            if source.is_file():
                self.send_response(200);self.send_header('Content-Type',mimetypes.guess_type(rel)[0] or 'application/octet-stream');self.send_header('Content-Length',str(source.stat().st_size));self.end_headers()
                if not head:
                    with source.open('rb') as stream:shutil.copyfileobj(stream,self.wfile,1024*1024)
                return
        if rel in FILES and not (ROOT/rel).is_file():
            row=FILES[rel]
            if row.get('storage','file')=='zip':
                archivePath=(ROOT/row['usbPath']).resolve();archivePath.relative_to(ROOT)
                with LOCK:
                    if str(archivePath) not in ARCHIVES:ARCHIVES[str(archivePath)]=zipfile.ZipFile(archivePath)
                    archive=ARCHIVES[str(archivePath)]
                self.send_response(200);self.send_header('Content-Type',mimetypes.guess_type(rel)[0] or 'application/octet-stream');self.send_header('Content-Length',str(row['bytes']));self.send_header('X-Content-Type-Options','nosniff');self.end_headers()
                if not head:
                    with archive.open(row['member']) as stream:shutil.copyfileobj(stream,self.wfile,1024*1024)
                return
            source=(ROOT/row['usbPath']).resolve();source.relative_to(ROOT)
            self.send_response(200);self.send_header('Content-Type',mimetypes.guess_type(rel)[0] or 'application/octet-stream');self.send_header('Content-Length',str(row['bytes']));self.send_header('X-Content-Type-Options','nosniff');self.end_headers()
            if not head:
                with source.open('rb') as stream:shutil.copyfileobj(stream,self.wfile,1024*1024)
            return
        if (rel=='Project' or rel.startswith('Project/')) and any(key.startswith(rel.rstrip('/')+'/') for key in FILES) and not (ROOT/rel).is_dir():
            if not urlsplit(self.path).path.endswith('/'):
                self.send_response(301);self.send_header('Location',urlsplit(self.path).path+'/');self.end_headers();return
            listing=self.list_directory(str(ROOT/rel))
            try:
                if not head:shutil.copyfileobj(listing,self.wfile)
            finally:listing.close()
            return
        super().do_HEAD() if head else super().do_GET()
    def list_directory(self,path):
        # Documentation subdirectories may contain both raw files and ZIP members.
        rel=Path(path).resolve().relative_to(ROOT).as_posix().rstrip('/')
        if rel=='Project' or rel.startswith('Project/'):
            import html
            from urllib.parse import quote
            prefix=rel+'/'
            actual={p.name for p in Path(path).iterdir()} if Path(path).is_dir() else set()
            names=sorted({key[len(prefix):].split('/')[0] for key in FILES if key.startswith(prefix)}|actual)
            links=[]
            for name in names:
                child=prefix+name;directory=(ROOT/child).is_dir() or any(k.startswith(child+'/') for k in FILES)
                links.append('<li><a href="'+quote(name)+('/' if directory else '')+'">'+html.escape(name)+('/' if directory else '')+'</a></li>')
            data=('<!doctype html><meta charset="utf-8"><title>Biblioteca Edrath</title><h1>'+html.escape(rel)+'</h1><ul>'+''.join(links)+'</ul>').encode()
            import io
            self.send_response(200);self.send_header('Content-Type','text/html; charset=utf-8');self.send_header('Content-Length',str(len(data)));self.end_headers();return io.BytesIO(data)
        return super().list_directory(path)

server=ThreadingHTTPServer(('127.0.0.1',args.port),Handler)
print(json.dumps({'ready':True,'url':'http://127.0.0.1:'+str(args.port)+'/','readOnly':True}),flush=True)
try:server.serve_forever()
finally:
    server.server_close()
    for z in ARCHIVES.values():z.close()
