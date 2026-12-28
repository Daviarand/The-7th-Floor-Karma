"""Gambar untuk cutscene: langit di luar jendela dan foto Ibu bersama anaknya.
Jalankan: python cutscene.py <Assets/Art/Surfaces>"""
import cv2, os, sys
import numpy as np

OUT = sys.argv[1]
os.makedirs(f'{OUT}/langit', exist_ok=True)
rng = np.random.default_rng(7)

def ramp(h, w, stops):
    y = np.linspace(0, 1, h); out = np.zeros((h, w, 3), np.float32)
    for c in range(3): out[..., c] = np.interp(y, [s[0] for s in stops], [s[1][2 - c] for s in stops])[:, None]
    return out
def cloud(h, w, scale, seed):
    r = np.random.default_rng(seed); n = np.zeros((h, w), np.float32)
    for o in range(5): n += cv2.resize(r.random((2 + int(scale * 2**o), 2 + int(scale * 2.2 * 2**o)), np.float32), (w, h), interpolation=cv2.INTER_CUBIC) / 2**o
    return (n - n.min()) / (n.max() - n.min())
def city(img, base, color, lit, seed, rows, share):
    r = np.random.default_rng(seed); h, w = img.shape[:2]; x = 0
    while x < w:
        bw = int(r.integers(40, 120)); top = int(h * (base - r.random() * .20)); img[top:, x:x + bw] = color
        for yy in range(top + 14, h - 4, rows):
            for xx in range(x + 8, x + bw - 10, 14):
                if r.random() < share: img[yy:yy + 7, xx:xx + 6] = np.array(lit) * r.uniform(.5, 1)
        x += bw + int(r.integers(-6, 18))

H, W = 640, 1024
sky = ramp(H, W, [(0, (92, 84, 128)), (.35, (196, 118, 112)), (.62, (255, 158, 84)), (.8, (255, 196, 120)), (1, (250, 190, 130))])
c = cloud(H, W, 3, 3)[..., None]; sky += (c - .5) * np.array([40, 60, 90], np.float32)
yy, xx = np.mgrid[0:H, 0:W]; sky += np.exp(-(((xx - 640) / 150.)**2 + ((yy - 430) / 110.)**2))[..., None] * np.array([60, 120, 150], np.float32)
city(sky, .84, (58, 52, 78), (120, 200, 255), 4, 18, .10); sky = cv2.GaussianBlur(sky, (0, 0), 2.6)
city(sky, .97, (34, 30, 48), (110, 190, 255), 9, 20, .12); sky = cv2.GaussianBlur(sky, (0, 0), 1.8)
cv2.imwrite(f'{OUT}/langit/senja.png', np.clip(sky, 0, 255).astype(np.uint8))

sky = ramp(H, W, [(0, (7, 10, 20)), (.6, (16, 22, 38)), (1, (30, 34, 48))]); c = cloud(H, W, 3, 12)[..., None]; sky += (c - .4) * np.array([22, 15, 10], np.float32)
city(sky, .84, (14, 11, 9), (90, 150, 205), 4, 18, .05); sky = cv2.GaussianBlur(sky, (0, 0), 2.4)
city(sky, .97, (8, 6, 5), (90, 150, 205), 9, 20, .035); sky = cv2.GaussianBlur(sky, (0, 0), 1.6)
cv2.imwrite(f'{OUT}/langit/malam.png', np.clip(sky, 0, 255).astype(np.uint8))

# Foto lama: Ibu dan anaknya dari belakang, bergandengan di tepi pantai. Wajahnya memang tidak terlihat.
S = 4; w, h = 420 * S, 540 * S
img = ramp(h, w, [(0, (206, 196, 176)), (.45, (238, 214, 170)), (.56, (246, 222, 172)), (.561, (150, 158, 152)), (.70, (184, 184, 168)), (.701, (206, 186, 150)), (1, (176, 152, 118))])
for i in range(90):
    y = int(h * (.565 + .13 * (i / 90)**1.4)); x = int(rng.integers(0, w)); cv2.line(img, (x, y), (x + int(rng.integers(40, 240)), y), (190, 212, 220), int(1 + 4 * i / 90))
def shape(pts, color, blur=0): cv2.fillPoly(img, [np.array([(p[0] * S, p[1] * S) for p in pts], np.int32)], color[::-1], cv2.LINE_AA)
def oval(c, r, color, a=0): cv2.ellipse(img, (int(c[0]*S), int(c[1]*S)), (int(r[0]*S), int(r[1]*S)), a, 0, 360, color[::-1], -1, cv2.LINE_AA)
def limb(a, b, t, color): cv2.line(img, (int(a[0]*S), int(a[1]*S)), (int(b[0]*S), int(b[1]*S)), color[::-1], int(t*S), cv2.LINE_AA)
for x0, x1 in ((120, 262), (232, 330)): oval(((x0 + x1) / 2 + 16, 494), ((x1 - x0) / 2, 7), (142, 120, 92))
skin, dress, scarf = (138, 96, 70), (126, 62, 54), (158, 146, 122)
for x in (172, 206): limb((x, 440), (x, 488), 15, skin)
shape([(140, 262), (238, 262), (246, 330), (262, 462), (122, 462), (134, 330)], dress)                       # daster
limb((230, 262), (252, 345), 19, dress); limb((250, 338), (264, 372), 12, skin)                              # lengan ke anaknya
limb((146, 262), (130, 350), 19, dress); limb((130, 345), (128, 372), 12, skin)
oval((189, 190), (33, 38), scarf); shape([(156, 190), (222, 190), (236, 240), (250, 292), (218, 330), (189, 338), (160, 330), (128, 292), (142, 240)], scarf)
for k in range(9): limb((162 + k*7, 214 + abs(k - 4)*3), (146 + k*11, 316 - abs(k - 4)*5), 1.6, (122, 110, 90))
for x in (284, 306): limb((x, 432), (x + 1, 486), 13, skin)
shape([(272, 396), (318, 396), (320, 446), (298, 446), (296, 420), (292, 446), (270, 446)], (70, 84, 104))    # celana
shape([(268, 336), (322, 336), (320, 404), (270, 404)], (196, 160, 84)); limb((272, 342), (264, 374), 14, (196, 160, 84)); limb((318, 342), (332, 384), 14, (196, 160, 84)); limb((332, 384), (334, 404), 9, skin)
limb((295, 326), (295, 340), 14, skin); oval((295, 306), (23, 25), (46, 34, 28)); oval((273, 310), (4, 6), skin); oval((317, 310), (4, 6), skin)
img = cv2.GaussianBlur(img, (0, 0), 1.1 * S); img = cv2.resize(img, (420, 540), interpolation=cv2.INTER_AREA)
g = img.mean(2, keepdims=True); img = g * np.array([.80, .97, 1.08], np.float32) * .5 + img * .5                                       # warna pudar
yy, xx = np.mgrid[0:540, 0:420]; v = 1 - .42 * (((xx - 210) / 260.)**2 + ((yy - 270) / 330.)**2); img = (img * .86 + 26) * v[..., None]
img += np.exp(-(((xx - 350) / 90.)**2 + ((yy - 90) / 120.)**2))[..., None] * np.array([30, 60, 80], np.float32) + cv2.GaussianBlur(rng.normal(0, 16, (540, 420)).astype(np.float32), (0, 0), .7)[..., None]
cv2.imwrite(f'{OUT}/foto/foto_berdua.jpg', np.clip(img, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 93])

# Baja sikat untuk kabin lift: garis halus tegak, sidik tangan, dan goresan di bagian bawah.
os.makedirs(f'{OUT}/baja_sikat', exist_ok=True)
S = 1024; r = np.random.default_rng(12)
def wrap(a, k): return cv2.GaussianBlur(np.tile(a, (3, 3)), (0, 0), sigmaX=k[0], sigmaY=k[1])[S:2 * S, S:2 * S]
def unit(a): return (a - a.mean()) / (a.std() + 1e-6)
brush = unit(wrap(r.random((S, S), np.float32), (.7, 70))) * .6 + unit(wrap(r.random((S, S), np.float32), (3, 160))) * .4
smudge = unit(wrap(r.random((S, S), np.float32), (46, 60)))
marks = np.zeros((S, S), np.float32)
for _ in range(70):
    x, y = r.integers(0, S, 2); a = r.normal(0, .5); n = int(r.integers(12, 90))
    cv2.line(marks, (int(x), int(y)), (int(x + np.sin(a) * n), int(y + np.cos(a) * n)), float(r.uniform(.3, 1)), 1, cv2.LINE_AA)
tone = 150 + brush * 7 + smudge * 6 + marks * 26
cv2.imwrite(f'{OUT}/baja_sikat/warna.jpg', np.clip(np.dstack([tone * 1.0, tone * .985, tone * .965]), 0, 255), [1, 93])
hgt = brush * .35 - marks * 1.2
gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * .22; gy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) * .22
nrm = np.dstack([np.ones_like(gx), gy, -gx]); nrm /= np.linalg.norm(nrm, axis=2, keepdims=True)
cv2.imwrite(f'{OUT}/baja_sikat/normal.jpg', nrm * 127.5 + 127.5, [1, 95])
rough = np.clip(112 + smudge * 16 + brush * 6 - marks * 30, 60, 220)
cv2.imwrite(f'{OUT}/baja_sikat/mask.jpg', np.dstack([np.full((S, S), 90.), rough, np.full((S, S), 255.)]), [1, 95])

# Kaca foto yang retak: titik benturnya di antara Ibu dan anaknya.
S2 = (1280, 1024); r = np.random.default_rng(5); glow = np.zeros(S2, np.float32); dark = np.zeros(S2, np.float32)
hit = np.array([600., 610.])
def crack(p, a, length, width, depth=0):
    while length > 0 and width > .5:
        n = r.uniform(18, 60); q = p + np.array([np.cos(a), np.sin(a)]) * n
        cv2.line(dark, tuple(map(int, p + 2)), tuple(map(int, q + 2)), 1., max(1, int(width + 1.5)), cv2.LINE_AA)
        cv2.line(glow, tuple(map(int, p)), tuple(map(int, q)), float(r.uniform(.65, 1)), max(1, int(width)), cv2.LINE_AA)
        if depth < 2 and r.random() < .2: crack(q, a + r.choice([-1, 1]) * r.uniform(.35, .9), length * .5, width * .6, depth + 1)
        p = q; a += r.normal(0, .13); length -= n; width *= .955
angles = np.sort(r.uniform(0, 2 * np.pi, 11))
for a in angles: crack(hit.copy(), a, r.uniform(420, 980), r.uniform(3.4, 5.5))
for ring in (46, 105, 190):                       # sambungan melingkar di sekitar titik bentur
    for a in np.arange(0, 2 * np.pi, .5):
        if r.random() < .62:
            b = a + r.uniform(.3, .55); pa, pb = [hit + ring * r.uniform(.85, 1.15) * np.array([np.cos(k), np.sin(k)]) for k in (a, b)]
            cv2.line(dark, tuple(map(int, pa + 2)), tuple(map(int, pb + 2)), .9, 3, cv2.LINE_AA); cv2.line(glow, tuple(map(int, pa)), tuple(map(int, pb)), .85, 2, cv2.LINE_AA)
cv2.circle(glow, tuple(map(int, hit)), 13, .9, -1, cv2.LINE_AA)
alpha = np.clip(np.maximum(glow, cv2.GaussianBlur(dark, (0, 0), 1.6) * .75), 0, 1)
tone2 = np.clip(glow / np.maximum(alpha, .01), 0, 1) * 235 + 12
cv2.imwrite(f'{OUT}/foto/retak_foto.png', np.dstack([tone2, tone2, tone2 * .98, alpha * 255]).astype(np.uint8))
