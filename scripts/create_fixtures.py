"""Create fresh synthetic UI fixtures. Never reads personal images."""
from pathlib import Path
import json
import hashlib
import shutil
import struct
import sys
import uuid
import zlib

repo = Path(__file__).absolute().parent.parent
tests = repo / '.artifacts' / 'tests'
for ancestor in (tests, *tests.parents):
    if ancestor.exists() and (ancestor.is_symlink() or ancestor.is_junction()):
        raise RuntimeError('Refusing a reparse point')
tests.mkdir(parents=True, exist_ok=True)
root = tests / ('ui-' + uuid.uuid4().hex[:8] if '--short' in sys.argv else 'ui-' + uuid.uuid4().hex)
root.mkdir(exist_ok=False)
(root / '.pic-sorter-test').write_text(root.name, encoding='utf-8')
source = root / 'source'
source.mkdir()

def chunk(kind, data):
    return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)

def png(path, index):
    width, height = 480, 320
    lines = bytearray()
    for y in range(height):
        lines.append(0)
        for x in range(width):
            lines.extend(((index * 37 + x // 3) % 256, (index * 61 + y // 2) % 256, (index * 19 + (x + y) // 4) % 256))
    data = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 2, 0, 0, 0))
    data += chunk(b'tEXt', b'Source\0Synthetic Pic Sorter test fixture')
    data += chunk(b'IDAT', zlib.compress(lines)) + chunk(b'IEND', b'')
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open('xb') as file:
        file.write(data)

for i in range(18):
    png(source / ('nested' if i > 11 else '') / f'synthetic-{i:02}.png', i)
(source / 'unsupported.heic').write_bytes(b'Synthetic unsupported HEIC placeholder; no real image data')
(source / 'not-an-image.txt').write_text('Not an image; must never appear', encoding='utf-8')
# Two 160x120 frames. Clear before each literal keeps the LZW code width at three bits.
gif = bytearray(b'GIF89a' + struct.pack('<HHBBB', 160, 120, 0x80, 0, 0) + bytes.fromhex('ff00000000ff'))
gif.extend(bytes.fromhex('21ff0b4e45545343415045322e300301000000'))
for color in (0, 1):
    codes = [code for _ in range(160 * 120) for code in (4, color)] + [5]
    packed = bytearray(); accumulator = bits = 0
    for code in codes:
        accumulator |= code << bits; bits += 3
        while bits >= 8:
            packed.append(accumulator & 255); accumulator >>= 8; bits -= 8
    if bits: packed.append(accumulator & 255)
    gif.extend(bytes.fromhex('21f90400280000002c00000000') + struct.pack('<HH', 160, 120) + bytes((0, 2)))
    for offset in range(0, len(packed), 255):
        block = packed[offset:offset + 255]; gif.append(len(block)); gif.extend(block)
    gif.append(0)
gif.append(0x3b)
(source / 'animated.gif').write_bytes(gif)
inside = source / 'already-sorted'
inside.mkdir()
png(inside / 'excluded.png', 90)
targets = []
for i in range(12):
    folder = root / f'target-{i+1:02}'
    folder.mkdir()
    targets.append({'Id': str(uuid.uuid4()), 'Name': f'Target {i+1:02}', 'Path': str(folder), 'Digit': i+1 if i < 9 else None})
targets.append({'Id': str(uuid.uuid4()), 'Name': 'Internal excluded', 'Path': str(inside), 'Digit': None})
targets.append({'Id': str(uuid.uuid4()), 'Name': 'Unavailable', 'Path': str(root / 'not-connected'), 'Digit': None})
targets.append({'Id': str(uuid.uuid4()), 'Name': 'Same as source', 'Path': str(source), 'Digit': None})
png(root / 'target-01' / 'synthetic-00.png', 100)
alternate = root / ('b' if '--short' in sys.argv else 'second-source')
alternate.mkdir()
png(alternate / 'second.png', 80)
build = repo / '.artifacts' / 'build' / 'bin' / 'Edremy.PicSorter' / 'debug'
if '--published' in sys.argv:
    build = repo / '.artifacts' / 'publish' / 'Edremy.PicSorter-win-x64'
application = root / ('a' if '--short' in sys.argv else 'application')
application.mkdir()
for file in build.iterdir():
    if file.is_file():
        shutil.copy2(file, application / file.name)
    elif file.name == 'licenses':
        shutil.copytree(file, application / 'licenses')
data = application / 'data'
data.mkdir()
settings = {'Version': 1, 'SourceFolder': str(source), 'Sort': 1, 'Descending': False, 'ThumbnailSize': 160,
            'TargetPlacement': 0, 'ConfirmGridDelete': True, 'Targets': targets,
            'FavoriteFolders': [str(source)], 'RecentFolders': [str(source), str(alternate)]}
(data / 'settings.json').write_text(json.dumps(settings, indent=2), encoding='utf-8')
if '--recovery' in sys.argv or '--uncertain' in sys.argv:
    # Simulate a process exit between a real synthetic move and its durable completion.
    moved = source / 'synthetic-00.png'
    pending = source / 'synthetic-01.png'
    destination = root / 'target-02' / moved.name
    fingerprint = {'Length': moved.stat().st_size,
                   'ModifiedTicks': moved.stat().st_mtime_ns // 100 + 621355968000000000,
                   'Sha256': hashlib.sha256(moved.read_bytes()).hexdigest().upper()}
    if destination.exists():
        raise RuntimeError('Fixture destination must be new')
    moved.rename(destination)
    items = [{'Source': str(moved), 'Destination': str(destination), 'Fingerprint': fingerprint, 'State': 1},
             {'Source': str(pending), 'Destination': str(root / 'target-02' / pending.name), 'State': 0}]
    if '--uncertain' in sys.argv:
        ambiguous = source / 'synthetic-02.png'
        possible = root / 'target-02' / ambiguous.name
        shutil.copy2(ambiguous, possible)
        items.append({'Source': str(ambiguous), 'Destination': str(possible), 'State': 1,
                      'Fingerprint': {'Length': ambiguous.stat().st_size,
                                      'ModifiedTicks': ambiguous.stat().st_mtime_ns // 100 + 621355968000000000,
                                      'Sha256': hashlib.sha256(ambiguous.read_bytes()).hexdigest().upper()}})
    journal = {'Id': str(uuid.uuid4()), 'Action': 0, 'Items': items, 'Finished': False}
    (data / 'operation.jsonl').write_text(json.dumps(journal) + '\n', encoding='utf-8')
info = {'Root': str(root), 'Source': str(source), 'AlternateSource': str(alternate), 'Application': str(application / 'Edremy.PicSorter.exe')}
(tests / 'latest-ui.json').write_text(json.dumps(info, indent=2), encoding='utf-8')
print(json.dumps(info, indent=2))
