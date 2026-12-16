# SPDX-License-Identifier: GPL-3.0-only

"""Build the stand-alone CC BY-SA 4.0 subset from an unmodified HYG v4.1 CSV."""
import csv
import hashlib
import math
import struct
import sys
from pathlib import Path


CHECKSUM = 'd9f69fd86bbf90a4e4d52b4c5c53eacfa6dfc0bfdef85bfd94f095e0bebe4ebd'
ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / 'Assets/StreamingAssets/Stars'


def pack(source):
    if hashlib.sha256(source.read_bytes()).hexdigest() != CHECKSUM:
        raise ValueError('Expected unmodified HYG v4.1')
    table = bytearray()
    with source.open(encoding='utf-8') as stream:
        for star in csv.DictReader(stream):
            mag = float(star['mag'])
            if mag > 7.5 or star['id'] == '0':
                continue
            ra = float(star['rarad'])
            dec = float(star['decrad'])
            ci = float(star['ci'] or 0.6)
            x = math.cos(ra) * math.cos(dec)
            y = math.sin(ra) * math.cos(dec)
            z = math.sin(dec)
            phase = math.radians(23.43929)
            up = z * math.cos(phase) - y * math.sin(phase)
            forward = y * math.cos(phase) + z * math.sin(phase)
            table.extend(struct.pack('<5f', x, up, forward, mag, ci))
    assert len(table) % 20 == 0
    for x, y, z, mag, _ in struct.iter_unpack('<5f', table):
        assert abs(x*x + y*y + z*z - 1) < 1e-6 and -2 < mag <= 7.5
    DEST.mkdir(exist_ok=True, parents=True)
    print(len(table) // 20, 'stars')
    (DEST / 'HYG.bin').write_bytes(table)


if __name__ == '__main__':
    pack(Path(sys.argv[1]))
