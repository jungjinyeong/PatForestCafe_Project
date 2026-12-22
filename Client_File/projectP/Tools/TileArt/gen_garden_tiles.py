"""Forest-garden terrace placeholder tiles (32px, PPU 32). Usage: python gen_garden_tiles.py <TilesRootDir> <outDir>"""
import json, os, random, sys, math
from PIL import Image

T = 32
root, outdir = sys.argv[1], sys.argv[2]
rnd = random.Random(21)

def save(img, rel):
    path = os.path.join(root, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", rel)

def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c + (255,) if len(c) == 3 else c)

def rect(img, x0, y0, w, h, c):
    for y in range(y0, y0 + h):
        for x in range(x0, x0 + w):
            px(img, x, y, c)

def disc(img, cx, cy, r, c):
    for y in range(int(cy - r) - 1, int(cy + r) + 2):
        for x in range(int(cx - r) - 1, int(cx + r) + 2):
            if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                px(img, x, y, c)

def shade(c, d):
    return tuple(max(0, min(255, v + d)) for v in c[:3])

# ---------------- palette ----------------
GRASS = (104, 150, 70)
GRASS_D = (84, 126, 58)
GRASS_L = (128, 172, 84)
LEAF = (70, 114, 56)
LEAF_D = (50, 86, 44)
LEAF_L = (98, 146, 68)
LEAF_HL = (132, 178, 84)
OUTLINE = (30, 52, 34)
WOOD = (176, 122, 74)
WOOD_D = (122, 80, 48)
WOOD_L = (206, 152, 96)
STONE = (170, 166, 150)
STONE_D = (108, 104, 94)
STONE_L = (198, 194, 178)

def grass_base(img, ox, oy, seed):
    r = random.Random(seed)
    rect(img, ox, oy, T, T, GRASS)
    for _ in range(70):
        x, y = r.randrange(T), r.randrange(T)
        px(img, ox + x, oy + y, r.choice((GRASS_D, GRASS_D, GRASS_L)))
    for _ in range(10):  # tiny blades
        x, y = r.randrange(1, T - 1), r.randrange(2, T)
        px(img, ox + x, oy + y, GRASS_L); px(img, ox + x, oy + y - 1, GRASS_L)

# ---------------- floor sheet: 0..3 grass variants, 4..5 stepping stones ----------------
floor = Image.new("RGBA", (T * 6, T))
for i in range(6):
    grass_base(floor, i * T, 0, 100 + i)
r = random.Random(5)
# 1: grass tufts
for _ in range(4):
    x, y = r.randrange(4, T - 4), r.randrange(6, T - 2)
    for k in (-2, 0, 2):
        for h in range(4):
            px(floor, T + x + k + (h // 2) * (1 if k > 0 else -1 if k < 0 else 0), y - h, GRASS_D if h == 0 else LEAF_HL)
# 2: wildflowers
for _ in range(5):
    x, y = r.randrange(3, T - 3), r.randrange(3, T - 3)
    c = r.choice(((240, 238, 224), (244, 210, 92), (232, 152, 172)))
    for dx, dy in ((0, -1), (-1, 0), (1, 0), (0, 1)):
        px(floor, 2 * T + x + dx, y + dy, c)
    px(floor, 2 * T + x, y, (244, 200, 80) if c != (244, 210, 92) else (200, 120, 40))
# 3: clover patches
for _ in range(4):
    x, y = r.randrange(3, T - 3), r.randrange(3, T - 3)
    for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (-1, 0), (0, -1)):
        px(floor, 3 * T + x + dx, y + dy, shade(GRASS_L, 10))
    px(floor, 3 * T + x, y, (236, 236, 226))

def stone(img, cx, cy, rx, ry):
    for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
        for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d <= 1.0:
                c = STONE
                if d > 0.72: c = STONE_D
                elif (y - cy) < -ry * 0.35 and (x - cx) < rx * 0.3: c = STONE_L
                px(img, x, y, c)
    # drop shadow under the stone
    for x in range(int(cx - rx) + 1, int(cx + rx)):
        y = int(cy + ry) + 1
        px(img, x, y, GRASS_D)

stone(floor, 4 * T + 15, 14, 10, 7.5); px(floor, 4 * T + 26, 25, STONE_D); px(floor, 4 * T + 27, 25, STONE)
stone(floor, 5 * T + 17, 17, 9, 7); stone(floor, 5 * T + 6, 6, 3, 2.5)
save(floor, "Floor/flr_0210_garden_grass/Sprites/flr_0210_garden_grass.png")

# ---------------- foliage helper ----------------
def foliage(img, ox, oy, w, h, seed, base=LEAF):
    r = random.Random(seed)
    rect(img, ox, oy, w, h, base)
    for _ in range(w * h // 18):
        cx, cy = ox + r.randrange(w), oy + r.randrange(h)
        rad = r.uniform(2.0, 3.6)
        disc(img, cx, cy + 1, rad, LEAF_D)
        disc(img, cx, cy, rad - 0.6, base)
        px(img, int(cx - 1), int(cy - 1), LEAF_L)
        px(img, int(cx), int(cy - 2), LEAF_HL if r.random() < 0.4 else LEAF_L)

# ---------------- back wall: 0 canopy top, 1 hedge, 2 fence ----------------
wall = Image.new("RGBA", (T * 3, T), (0, 0, 0, 0))
# 0 canopy: tree crowns (two big round crowns per tile, seamless), transparent sky above
foliage(wall, 0, 0, T, T, 7, base=shade(LEAF, -6))
for x in range(T):
    # crown centers at x=8 and x=24 (and wrap), radius 9 -> top edge
    best = 99
    for cx, cy, rad in ((8, 17, 12), (24, 21, 12), (-8, 21, 12), (40, 17, 12)):
        dx = x - cx
        if abs(dx) <= rad:
            best = min(best, int(cy - math.sqrt(rad * rad - dx * dx)))
    e = max(1, best)
    for y in range(0, e):
        px(wall, x, y, (0, 0, 0, 0))
    px(wall, x, e, OUTLINE); px(wall, x, e + 1, LEAF_HL); px(wall, x, e + 2, LEAF_HL); px(wall, x, e + 3, LEAF_L)
for cx, cy in ((8, 17), (24, 21)):  # crown volume: light top-left, dark rim between crowns
    disc(wall, cx - 3, cy - 4, 4, LEAF_L)
    px(wall, cx - 4, cy - 6, LEAF_HL); px(wall, cx - 2, cy - 7, LEAF_HL)
for y in range(14, T):
    px(wall, 16, y, LEAF_D); px(wall, 0, y, LEAF_D)
# 1 hedge mid
foliage(wall, T, 0, T, T, 9)
# 2 fence over hedge
foliage(wall, 2 * T, 0, T, T, 10, base=shade(LEAF, -10))
rect(wall, 2 * T, T - 4, T, 4, shade(LEAF_D, -10))           # ground shadow
for ry in (12, 22):                                          # rails behind pickets
    rect(wall, 2 * T, ry, T, 3, WOOD_D)
for px0 in range(1, T, 8):                                   # pickets: 6px wide, pointed
    rect(wall, 2 * T + px0, 7, 6, T - 9, WOOD)
    rect(wall, 2 * T + px0, 7, 1, T - 9, WOOD_L)
    rect(wall, 2 * T + px0 + 5, 7, 1, T - 9, WOOD_D)
    rect(wall, 2 * T + px0 + 1, 5, 4, 2, WOOD); rect(wall, 2 * T + px0 + 2, 3, 2, 2, WOOD)
    px(wall, 2 * T + px0 + 2, 3, WOOD_L)
    rect(wall, 2 * T + px0, T - 3, 6, 1, WOOD_D)
    for ry in (12, 22): px(wall, 2 * T + px0 + 2, ry + 1, WOOD_D); px(wall, 2 * T + px0 + 3, ry + 1, WOOD_D)  # nails
save(wall, "Wall/wal_0210_garden_hedge_fence_set/Sprites/wal_0210_garden_hedge_fence_set.png")

# ---------------- sky: 0 horizon, 1 plain, 2 cloud A, 3 cloud B, 4 top fade ----------------
SKY_H = (190, 228, 244)
SKY = (156, 210, 238)
sky = Image.new("RGBA", (T * 5, T), (0, 0, 0, 0))
for y in range(T):  # horizon gradient
    t = y / (T - 1)
    c = tuple(int(SKY[i] + (SKY_H[i] - SKY[i]) * t) for i in range(3))
    rect(sky, 0, y, T, 1, c)
for i in (1, 2, 3):
    rect(sky, i * T, 0, T, T, SKY)

def cloud(img, ox, oy, seed):
    r = random.Random(seed)
    puffs = [(r.uniform(7, 25), r.uniform(14, 20), r.uniform(4.5, 7.5)) for _ in range(5)] + [(16, 22, 8)]
    for cx, cy, rad in puffs: disc(img, ox + cx, oy + cy + 1.5, rad, (206, 226, 238))
    for cx, cy, rad in puffs: disc(img, ox + cx, oy + cy, rad, (248, 250, 252))

cloud(sky, 2 * T, 0, 1); cloud(sky, 3 * T, 0, 2)
SKY_T = (130, 190, 230)
for y in range(T):  # top fade: alpha ramp to transparent
    a = int(255 * (y / (T - 1)) ** 1.4)
    rect(sky, 4 * T, y, T, 1, SKY_T + (a,))
save(sky, "Background/bg_0210_garden_sky/Sprites/bg_0210_garden_sky.png")

# ---------------- hedge border: 47-blob ----------------
N, NE, E, SE, S, SW, W, NW = (1 << i for i in range(8))

def canon(m):
    for d, a, b in ((NE, N, E), (SE, S, E), (SW, S, W), (NW, N, W)):
        if not (m & a and m & b):
            m &= ~d
    return m

masks = sorted({canon(m) for m in range(256)})
B = 3

def bump_edge(seed, n):
    # 4 round bumps per tile edge (period 8px), seamless across tiles
    out = []
    for i in range(n):
        d = (i % 8) - 3.5
        out.append(int(round(1 + 3.2 * (1 - math.sqrt(max(0.0, 1 - (d / 4.0) ** 2))))))
    return out

def bush(img, ox, oy, seed):
    r = random.Random(seed)
    rect(img, ox, oy, T, T, LEAF_D)
    for _ in range(26):
        cx, cy = ox + r.randrange(-2, T + 2), oy + r.randrange(-2, T + 2)
        rad = r.uniform(3.5, 6.0)
        disc(img, cx + 1, cy + 1, rad, shade(LEAF_D, -12))
        disc(img, cx, cy, rad, LEAF)
        disc(img, cx - 1, cy - 1, rad * 0.55, LEAF_L)
        px(img, int(cx - rad * 0.4), int(cy - rad * 0.5), LEAF_HL)
    # clamp drawing to the tile
    for y in range(oy - 8, oy + T + 8):
        for x in range(ox - 8, ox + T + 8):
            if not (ox <= x < ox + T and oy <= y < oy + T) and 0 <= x < img.width and 0 <= y < img.height:
                pass

def hedge_tile(img, ox, oy, m, seed):
    tile = Image.new("RGBA", (T, T), (0, 0, 0, 0))
    bush(tile, 0, 0, seed)
    img.paste(tile, (ox, oy))
    clear = (0, 0, 0, 0)
    if not m & N:
        e = bump_edge(seed + 1, T)
        for x in range(T):
            for y in range(e[x]): px(img, ox + x, oy + y, clear)
            px(img, ox + x, oy + e[x], OUTLINE); px(img, ox + x, oy + e[x] + 1, LEAF_HL); px(img, ox + x, oy + e[x] + 2, LEAF_L)
    if not m & S:
        e = bump_edge(seed + 2, T)
        for x in range(T):
            for y in range(e[x]): px(img, ox + x, oy + T - 1 - y, clear)
            px(img, ox + x, oy + T - 1 - e[x], OUTLINE); px(img, ox + x, oy + T - 2 - e[x], LEAF_D)
    if not m & W:
        e = bump_edge(seed + 3, T)
        for y in range(T):
            for x in range(e[y]): px(img, ox + x, oy + y, clear)
            if img.getpixel((ox + e[y], oy + y))[3]: px(img, ox + e[y], oy + y, OUTLINE)
    if not m & E:
        e = bump_edge(seed + 4, T)
        for y in range(T):
            for x in range(e[y]): px(img, ox + T - 1 - x, oy + y, clear)
            if img.getpixel((ox + T - 1 - e[y], oy + y))[3]: px(img, ox + T - 1 - e[y], oy + y, OUTLINE)
    # inner corners: small dark notch
    for d, a, b, cx, cy in ((NE, N, E, T - B, 0), (SE, S, E, T - B, T - B), (SW, S, W, 0, T - B), (NW, N, W, 0, 0)):
        if m & a and m & b and not m & d:
            rect(img, ox + cx, oy + cy, B, B, LEAF_D)
            px(img, ox + cx + (B - 1 if cx else 0), oy + cy + (B - 1 if cy else 0), OUTLINE)

COLS = 8
rows = (len(masks) + COLS - 1) // COLS
hedge = Image.new("RGBA", (T * COLS, T * rows), (0, 0, 0, 0))
for i, m in enumerate(masks):
    hedge_tile(hedge, (i % COLS) * T, (i // COLS) * T, m, 300 + i)
save(hedge, "WallOutline/wol_0210_garden_hedge_border/Sprites/wol_0210_garden_hedge_border.png")

with open(os.path.join(outdir, "hedge_masks.json"), "w") as f:
    json.dump({"cols": COLS, "masks": masks}, f)
