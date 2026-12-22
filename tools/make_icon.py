"""Draw the app icon: a dark screen lit from behind, one colour per side.

Some older TVs crop or stretch the square icon to a wide tile, so everything
that matters stays in the middle 16:9 band.
"""
import math, random, struct, sys, zlib

SIZE, HALF_W, HALF_H, CORNER, REACH = 512, 156, 86, 14, 72
# The same sides as the panel's edges (tools/make_edges.py).
TOP, RIGHT, BOTTOM, LEFT = (255, 170, 40), (40, 110, 255), (20, 200, 110), (255, 60, 130)
rng = random.Random(1)

def smooth(x):
    x = max(0.0, min(1.0, x))
    return x * x * (3 - 2 * x)

rows = bytearray()
for y in range(SIZE):
    rows.append(0)
    for x in range(SIZE):
        px, py = x + .5 - SIZE / 2, y + .5 - SIZE / 2
        # Distance to the rounded screen; negative inside.
        qx, qy = abs(px) - HALF_W + CORNER, abs(py) - HALF_H + CORNER
        d = math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0) - CORNER
        # How much this point belongs to the left/right sides rather than top/bottom.
        side = smooth((abs(px) - HALF_W - abs(py) + HALF_H) / 90 + .5)
        level = max(0.0, 1 - max(d, 0) / REACH) ** 1.35 * smooth(d + .5)
        a, b = (RIGHT if px > 0 else LEFT), (BOTTOM if py > 0 else TOP)
        for c in range(3):
            value = level * (a[c] * side + b[c] * (1 - side))
            rows.append(min(255, int(value + rng.random())) if value > 0 else 0)

def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

with open(sys.argv[1], "wb") as out:
    out.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B", SIZE, SIZE, 8, 2, 0, 0, 0))
              + chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + chunk(b"IEND", b""))
