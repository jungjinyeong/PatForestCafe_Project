"""Interior shop placeholder tiles (32px, PPU 32). Usage: python gen_interior_tiles.py <TilesRootDir>"""
import json, os, random, sys
from PIL import Image

T = 32
root = sys.argv[1]
rnd = random.Random(7)

def save(img, rel):
    path = os.path.join(root, rel)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path)
    print("wrote", path)

def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c + (255,) if len(c) == 3 else c)

def rect(img, x0, y0, w, h, c):
    for y in range(y0, y0 + h):
        for x in range(x0, x0 + w):
            px(img, x, y, c)

def shade(c, d):
    return tuple(max(0, min(255, v + d)) for v in c)

# ---------------- floor checker (2 tiles) ----------------
def floor_tile(img, ox, base):
    rect(img, ox, 0, T, T, base)
    for _ in range(40):  # speckle
        x, y = rnd.randrange(T), rnd.randrange(T)
        px(img, ox + x, y, shade(base, rnd.choice((-8, -5, 5))))
    rect(img, ox, 0, T, 1, shade(base, 14))       # top bevel
    rect(img, ox, 0, 1, T, shade(base, 10))       # left bevel
    rect(img, ox, T - 1, T, 1, shade(base, -16))  # bottom grout
    rect(img, ox + T - 1, 0, 1, T, shade(base, -12))

floor = Image.new("RGBA", (T * 2, T))
floor_tile(floor, 0, (204, 202, 184))   # light cream
floor_tile(floor, T, (118, 136, 144))   # blue grey
save(floor, "Floor/flr_0200_interior_checker/Sprites/flr_0200_interior_checker.png")

# ---------------- back wall (top / mid / panel) ----------------
PAPER = (150, 154, 96)
PAPER_D = (124, 130, 78)
PAPER_L = (172, 174, 116)

def wallpaper(img, ox, y0, y1):
    for y in range(y0, y1):
        for x in range(T):
            c = PAPER
            m = x % 8
            if m == 0: c = PAPER_D
            elif m == 1: c = PAPER_L
            px(img, ox + x, y, c)
    for _ in range(18):  # drip streaks
        x = rnd.randrange(T)
        if x % 8 in (0, 1): continue
        y = rnd.randrange(y0, y1)
        for k in range(rnd.randint(2, 5)):
            if y + k < y1: px(img, ox + x, y + k, shade(PAPER, -10))

WOOD_TRIM = (184, 120, 76)
WOOD_TRIM_D = (138, 84, 52)
WOOD = (112, 64, 42)
WOOD_SEAM = (78, 42, 28)
WOOD_L = (132, 80, 52)
BASE = (66, 38, 28)

wall = Image.new("RGBA", (T * 3, T))
# 0 = top row (under cap): wallpaper + shadow from cap
wallpaper(wall, 0, 0, T)
rect(wall, 0, 0, T, 3, (52, 46, 40))
rect(wall, 0, 3, T, 2, shade(PAPER, -30))
# 1 = mid row: plain wallpaper
wallpaper(wall, T, 0, T)
# 2 = bottom row: wallpaper 10px, trim rail, boards, baseboard
o = T * 2
wallpaper(wall, o, 0, 10)
rect(wall, o, 10, T, 1, WOOD_TRIM_D)
rect(wall, o, 11, T, 1, shade(WOOD_TRIM, 24))
rect(wall, o, 12, T, 2, WOOD_TRIM)
rect(wall, o, 14, T, 1, WOOD_TRIM_D)
for y in range(15, T - 3):
    for x in range(T):
        m = x % 8
        c = WOOD_SEAM if m == 7 else (WOOD_L if m == 0 else WOOD)
        px(wall, o + x, y, c)
rect(wall, o, T - 3, T, 1, shade(BASE, 20))
rect(wall, o, T - 2, T, 2, BASE)
save(wall, "Wall/wal_0200_interior_shop_wall_set/Sprites/wal_0200_interior_shop_wall_set.png")

# ---------------- wall cap outline: 47-blob ----------------
# bit order: N NE E SE S SW W NW
N, NE, E, SE, S, SW, W, NW = (1 << i for i in range(8))

def canon(m):
    for d, a, b in ((NE, N, E), (SE, S, E), (SW, S, W), (NW, N, W)):
        if not (m & a and m & b):
            m &= ~d
    return m

masks = sorted({canon(m) for m in range(256)})
assert len(masks) == 47, len(masks)

LINE = (24, 18, 26)
CAP = (64, 52, 66)
CAP_L = (92, 78, 94)
CAP_D = (46, 37, 48)
B = 3  # outline thickness

def cap_tile(img, ox, oy, m):
    rect(img, ox, oy, T, T, CAP)
    for _ in range(30):
        px(img, ox + rnd.randrange(T), oy + rnd.randrange(T), rnd.choice((CAP_L, CAP_D)))
    # image y grows downward: N = top edge
    if not m & N:
        rect(img, ox, oy, T, B, LINE); rect(img, ox, oy + B, T, 1, CAP_L)
    if not m & S:
        rect(img, ox, oy + T - B, T, B, LINE); rect(img, ox, oy + T - B - 1, T, 1, CAP_D)
    if not m & W:
        rect(img, ox, oy, B, T, LINE); rect(img, ox + B, oy, 1, T, CAP_L)
    if not m & E:
        rect(img, ox + T - B, oy, B, T, LINE); rect(img, ox + T - B - 1, oy, 1, T, CAP_D)
    # re-stamp outer lines so highlights never overlap them
    if not m & N: rect(img, ox, oy, T, B, LINE)
    if not m & S: rect(img, ox, oy + T - B, T, B, LINE)
    if not m & W: rect(img, ox, oy, B, T, LINE)
    if not m & E: rect(img, ox + T - B, oy, B, T, LINE)
    # inner corners (both cardinals present, diagonal missing)
    for d, a, b, cx, cy in ((NE, N, E, T - B, 0), (SE, S, E, T - B, T - B),
                            (SW, S, W, 0, T - B), (NW, N, W, 0, 0)):
        if m & a and m & b and not m & d:
            rect(img, ox + cx, oy + cy, B, B, LINE)

COLS = 8
rows = (len(masks) + COLS - 1) // COLS
cap = Image.new("RGBA", (T * COLS, T * rows), (0, 0, 0, 0))
for i, m in enumerate(masks):
    cap_tile(cap, (i % COLS) * T, (i // COLS) * T, m)
save(cap, "WallOutline/wol_0200_interior_wall_cap/Sprites/wol_0200_interior_wall_cap.png")

with open(os.path.join(sys.argv[2] if len(sys.argv) > 2 else ".", "cap_masks.json"), "w") as f:
    json.dump({"cols": COLS, "rows": rows, "masks": masks}, f)
print("masks", len(masks))
