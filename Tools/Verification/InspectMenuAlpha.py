import hashlib,json,struct,zlib
from pathlib import Path
root=Path(__file__).resolve().parents[2]
rows=[]
for name in ('VeldrathCanopy_v001','VeldrathFerns_v001'):
    path=root/'Assets/Game/Resources/UIIdentity'/f'{name}.png'
    data=path.read_bytes()
    assert data[:8]==b'\x89PNG\r\n\x1a\n'
    width,height,depth,color=struct.unpack('>IIBB',data[16:26])
    assert depth==8 and color==6,'Expected RGBA8 PNG; do not assume transparency'
    offset=8; compressed=[]
    while offset<len(data):
        length=struct.unpack('>I',data[offset:offset+4])[0]
        if data[offset+4:offset+8]==b'IDAT': compressed.append(data[offset+8:offset+8+length])
        offset+=length+12
    raw=zlib.decompress(b''.join(compressed)); stride=width*4; previous=bytearray(stride); offset=0; transparent=0
    for _ in range(height):
        filter_type=raw[offset];offset+=1
        row=bytearray(raw[offset:offset+stride]);offset+=stride
        for i in range(stride):
            a=row[i-4] if i>=4 else 0;b=previous[i];c=previous[i-4] if i>=4 else 0
            if filter_type==1: predictor=a
            elif filter_type==2: predictor=b
            elif filter_type==3: predictor=(a+b)//2
            elif filter_type==4:
                p=a+b-c;pa,pb,pc=abs(p-a),abs(p-b),abs(p-c)
                predictor=a if pa<=pb and pa<=pc else b if pb<=pc else c
            elif filter_type==0: predictor=0
            else: raise ValueError('Unknown PNG filter')
            row[i]=(row[i]+predictor)&255
        transparent+=sum(1 for a in row[3::4] if a==0);previous=row
    fraction=transparent/(width*height)
    rows.append(dict(path=str(path.relative_to(root)),width=width,height=height,mode='RGBA8',transparentFraction=fraction,sha256=hashlib.sha256(data).hexdigest(),passed=fraction>.70))
report=dict(images=rows,passed=all(row['passed'] for row in rows))
(root/'Docs/UI/MenuDepth_20261202_01/AlphaAudit.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
raise SystemExit(0 if report['passed'] else 2)
