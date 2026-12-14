"""Read downloaded GLB metadata and embedded image headers; never modifies originals."""
from pathlib import Path
from PIL import Image
import datetime, hashlib, io, json, struct

root = Path(__file__).resolve().parents[2]
raw = root / 'ArtDirection/raw/3d/DungeonInteriors_20261204_v001'
doc = root / 'Docs/Phase9/DungeonAssetBatch_20261204'
rows = []
for report in sorted(raw.glob('*/Result.json')):
    recorded = json.loads(report.read_text(encoding='utf-8'))
    file = root / recorded['file']
    data = file.read_bytes()
    magic, version, length = struct.unpack_from('<4sII', data)
    if (magic, version, length) != (b'glTF', 2, len(data)):
        raise ValueError('Invalid GLB header: ' + str(file))
    offset, gltf, binary = 12, None, None
    while offset < len(data):
        size, kind = struct.unpack_from('<II', data, offset)
        chunk = data[offset+8:offset+8+size]
        if len(chunk) != size:
            raise ValueError('Truncated chunk')
        if kind == 0x4E4F534A:
            gltf = json.loads(chunk)
        elif kind == 0x004E4942:
            binary = chunk
        offset += size + 8
    images = []
    for index, image in enumerate(gltf.get('images', [])):
        if 'bufferView' not in image:
            raise ValueError('External or missing image payload')
        view = gltf['bufferViews'][image['bufferView']]
        start = view.get('byteOffset', 0)
        payload = binary[start:start+view['byteLength']]
        with Image.open(io.BytesIO(payload)) as opened:
            opened.verify()
            images.append({'index': index, 'format': opened.format,
                           'width': opened.width, 'height': opened.height,
                           'bytes': len(payload)})
    materials = []
    for material in gltf.get('materials', []):
        pbr = material.get('pbrMetallicRoughness', {})
        materials.append({'baseColorTexture': 'baseColorTexture' in pbr,
                          'metallicRoughnessTexture': 'metallicRoughnessTexture' in pbr,
                          'normalTexture': 'normalTexture' in material,
                          'doubleSided': material.get('doubleSided', False)})
    rows.append({'id': recorded['id'], 'file': recorded['file'],
                 'triangles': recorded['stats']['triangles'],
                 'hashMatches': hashlib.sha256(data).hexdigest() == recorded['sha256'],
                 'images': images, 'materials': materials,
                 'extensionsRequired': gltf.get('extensionsRequired', []),
                 'hasUVs': recorded['stats']['uv'],
                 'withinRequestedBudget': recorded['withinRequestedBudget'],
                 'within30000': recorded['within30000']})
result = {'utc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
          'modelsChecked': len(rows), 'imagesVerified': sum(len(r['images']) for r in rows),
          'allHashesMatch': all(r['hashMatches'] for r in rows),
          'allWithin30000': all(r['within30000'] for r in rows),
          'geometryDecoded': False, 'unityTested': False, 'models': rows}
(doc / 'GLBInspection.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
print(json.dumps({k: v for k, v in result.items() if k != 'models'}))
