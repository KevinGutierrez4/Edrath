"""Read a document from the external library without restoring a laptop copy."""
import argparse,json,sys,zipfile
from pathlib import Path
p=argparse.ArgumentParser();p.add_argument('library');p.add_argument('pack');p.add_argument('original');p.add_argument('--limit',type=int,default=1048576);args=p.parse_args()
root=Path(args.library).resolve()
assert json.loads((root/'Library.json').read_text(encoding='utf-8-sig'))['id']=='2d561e7f-6452-4464-bb90-c9f63cf8a0e1'
assert args.pack and all(c in 'abcdefghijklmnopqrstuvwxyz0123456789-' for c in args.pack)
m=json.loads((root/'Packs'/args.pack/'Manifest.json').read_text(encoding='utf-8-sig'));row=next(r for r in m['files'] if r['originalPath']==args.original)
target=(root/row['usbPath']).resolve();target.relative_to(root)
if row.get('storage')=='zip':
    with zipfile.ZipFile(target) as z:
        with z.open(row['member']) as s:data=s.read(args.limit+1)
else:
    with target.open('rb') as s:data=s.read(args.limit+1)
if b'\x00' in data[:4096]:raise SystemExit('Binary entry: use the library gallery or restore this single path into the external Docs directory.')
sys.stdout.buffer.write(data[:args.limit])
if len(data)>args.limit:sys.stderr.write('\n[Limited to '+str(args.limit)+' bytes]\n')
