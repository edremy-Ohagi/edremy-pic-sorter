"""Create 100,000 independent synthetic PNGs. Hard links are unsuitable for live indexing."""
from pathlib import Path
import json
import struct
import time
import uuid
import zlib

repo = Path(__file__).absolute().parent.parent
parent = repo / '.artifacts' / 'tests'
for ancestor in (parent, *parent.parents):
    if ancestor.exists() and (ancestor.is_symlink() or ancestor.is_junction()):
        raise RuntimeError('Refusing a reparse point')
parent.mkdir(parents=True, exist_ok=True)
root = parent / ('performance-' + uuid.uuid4().hex)
root.mkdir(exist_ok=False)
(root / '.pic-sorter-test').write_text(root.name, encoding='utf-8')
(root / 'source').mkdir()
def chunk(kind, content):
    return struct.pack('>I', len(content)) + kind + content + struct.pack('>I', zlib.crc32(kind + content) & 0xffffffff)
png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', 32, 32, 8, 2, 0, 0, 0))
png += chunk(b'IDAT', zlib.compress((b'\x00' + b'\x28\x78\xc8' * 32) * 32)) + chunk(b'IEND', b'')
started = time.perf_counter()
for group in range(100):
    folder = root / 'source' / ('group-%03d' % group); folder.mkdir()
    for number in range(1000):
        with (folder / ('image-%06d.png' % (group * 1000 + number))).open('xb') as file:
            file.write(png)
    if group % 20 == 19: print('Created %s synthetic names' % ((group + 1) * 1000), flush=True)
result = {'Root': str(root), 'Source': str(root / 'source'), 'Count': 100000, 'CreationSeconds': round(time.perf_counter() - started, 2), 'SyntheticOnly': True, 'ReadOnlyCapacityTest': True}
(root / 'fixture.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
(parent / 'latest-performance-fixture.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
print(json.dumps(result, indent=2), flush=True)
