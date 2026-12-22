"""Draw the panel's lit edges: one colour per side, black in the middle."""
import random, struct, sys, zlib

W, H, REACH = 960, 540, 78
SIDES = {"top": (255, 170, 40), "right": (40, 110, 255), "bottom": (20, 200, 110), "left": (255, 60, 130)}
rng = random.Random(1)
rows = bytearray()
for y in range(H):
    rows.append(0)
    for x in range(W):
        near = {"top": y, "right": W - 1 - x, "bottom": H - 1 - y, "left": x}
        weight = {side: max(0.0, 1 - d / REACH) ** 2 for side, d in near.items()}
        total = sum(weight.values())
        dark = 1.0
        for w in weight.values():
            dark *= 1 - w
        level = 1 - dark
        for c in range(3):
            value = level * sum(weight[s] * SIDES[s][c] for s in SIDES) / total if total else 0
            # Dither, so the slow fade to black does not show bands on a TV.
            rows.append(max(0, min(255, int(value + rng.random()))) if value else 0)

def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

with open(sys.argv[1], "wb") as out:
    out.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B", W, H, 8, 2, 0, 0, 0))
              + chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + chunk(b"IEND", b""))
