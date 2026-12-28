"""Ikon HUD dan gambar krayon anak. Jalankan dari akar project: python -I Tools/Tekstur/ui.py"""
import site, sys; sys.path.append(site.getusersitepackages())
import cv2, numpy as np
UI, GB = 'Assets/Art/UI', 'Assets/Art/Surfaces/gambar'
S = 1024  # digambar besar lalu diperkecil supaya tepinya halus

def ikon(nama, gambar, ukuran=128):
    m = np.zeros((S, S), np.uint8); gambar(m)
    m = cv2.resize(m, (ukuran, ukuran), interpolation=cv2.INTER_AREA)
    cv2.imwrite(f'{UI}/{nama}.png', np.dstack([np.full_like(m, 255)] * 3 + [m]))

def garis(m, titik, tebal=44, tutup=False, warna=255):
    cv2.polylines(m, [np.int32(titik)], tutup, warna, tebal, cv2.LINE_AA)

def isi(m, titik, warna=255): cv2.fillPoly(m, [np.int32(titik)], warna, cv2.LINE_AA)

def lidah(cx, cy, h, w):
    t = np.linspace(0, 1, 60); lebar = w * np.sin(np.pi * t ** 0.62) ** 1.15
    miring = 26 * np.sin(t * np.pi * 1.3) * (h / 330)
    kiri = np.c_[cx - lebar + miring, cy - h * t]; kanan = np.c_[cx + lebar + miring, cy - h * t]
    return np.r_[kiri, kanan[::-1]]

def lilin(nyala):
    def g(m):
        # Badan lilin dengan lelehan di bibirnya.
        isi(m, [(360, 960), (360, 520), (400, 486), (470, 512), (530, 480), (610, 500), (664, 486), (664, 960)])
        isi(m, [(664, 500), (664, 690), (640, 720), (616, 690), (616, 500)])
        garis(m, [(600, 540), (600, 676), (616, 700)], 16, warna=0)
        garis(m, [(512, 500), (512, 420)], 22)
        if nyala:
            isi(m, lidah(512, 420, 360, 96)); isi(m, lidah(512, 400, 170, 42), 0)
        else:
            # Asap tipis dari sumbu yang padam.
            y = np.linspace(390, 90, 50); garis(m, np.c_[512 + 46 * np.sin((390 - y) / 58) * ((390 - y) / 300), y], 20, warna=150)
    return g

def kunci(m):
    cv2.circle(m, (512, 250), 150, 255, 58, cv2.LINE_AA)
    cv2.circle(m, (512, 250), 40, 255, -1, cv2.LINE_AA)
    cv2.rectangle(m, (484, 400), (540, 940), 255, -1)
    cv2.rectangle(m, (455, 430), (569, 470), 255, -1)
    isi(m, [(540, 760), (690, 760), (690, 940), (630, 940), (630, 860), (600, 860), (600, 940), (540, 940)])

def koin(m):
    cv2.circle(m, (512, 512), 400, 255, 52, cv2.LINE_AA)
    cv2.circle(m, (512, 512), 316, 255, 16, cv2.LINE_AA)
    # Angka 7 di tengahnya.
    isi(m, [(372, 340), (660, 340), (660, 408), (520, 700), (438, 700), (572, 412), (372, 412)])

def senter(m):
    r = lambda p: [((x - 512) * .866 + (y - 512) * .5 + 512, -(x - 512) * .5 + (y - 512) * .866 + 512) for x, y in p]
    isi(m, r([(100, 440), (520, 440), (520, 584), (100, 584)]))
    isi(m, r([(545, 440), (690, 360), (690, 664), (545, 584)]))
    garis(m, r([(250, 512), (360, 512)]), 34, warna=0)
    for a, b in (((745, 400), (880, 330)), ((760, 512), (930, 512)), ((745, 624), (880, 694))): garis(m, r([a, b]), 38)

def lift(m):
    cv2.rectangle(m, (150, 120), (874, 904), 255, 56)
    isi(m, [(330, 470), (430, 330), (530, 470)][:3]); isi(m, [(494, 560), (694, 560), (594, 700)])
    garis(m, [(430, 440), (430, 700)], 40); garis(m, [(594, 330), (594, 590)], 40)

ikon('lilin_nyala', lilin(True)); ikon('lilin_padam', lilin(False)); ikon('kunci', kunci); ikon('koin', koin); ikon('lift', lift); ikon('senter', senter)

def alpha(nama, a): cv2.imwrite(f'{UI}/{nama}.png', np.dstack([np.full(a.shape, 255, np.uint8)] * 3 + [np.uint8(np.clip(a, 0, 1) * 255)]))
x = np.linspace(-1, 1, 512); halus = lambda t: np.clip(t, 0, 1) ** 2 * (3 - 2 * np.clip(t, 0, 1))
alpha('garis', np.repeat(halus(1 - np.abs(x))[None], 4, 0))                                  # garis yang memudar di kedua ujung
alpha('bayangan', halus(1 - np.abs(np.linspace(-1, 1, 128)))[:, None] * halus((1 - np.abs(x)) * 1.6)[None])  # alas teks
alpha('gelap_kiri', np.repeat(halus((1 - x) / 2)[None], 4, 0))
alpha('gelap_bawah', np.repeat(halus((np.linspace(-1, 1, 256) + 1) / 2)[:, None], 4, 1))
X, Y = np.meshgrid(np.linspace(-1, 1, 512), np.linspace(-1, 1, 512)); R = np.hypot(X, Y)
alpha('cincin', np.exp(-((R - .9) / .035) ** 2) + .22 * np.exp(-((R - .9) / .12) ** 2) * (R < .92))
alpha('putih', np.ones((8, 8)))
alpha('titik', halus((1 - R) * 3))
alpha('kilat', cv2.resize(np.clip(.9 * np.exp(-np.abs(X) * 60 - np.abs(Y) * 5) * (1 - np.abs(Y)) + .9 * np.exp(-np.abs(Y) * 60 - np.abs(X) * 5) * (1 - np.abs(X)) + .55 * np.exp(-(R / .10) ** 2), 0, 1), (128, 128), interpolation=cv2.INTER_AREA))  # kilatan koin
alpha('pendar', cv2.resize(np.exp(-(R * 2.1) ** 2) * np.clip(1 - R, 0, 1), (128, 128), interpolation=cv2.INTER_AREA))  # pendar lembut di sekitar koin
b = np.hypot(np.maximum(np.abs(X) - .62, 0), np.maximum(np.abs(Y) - .62, 0)); alpha('kotak_tombol', cv2.resize(halus((.045 - np.abs(b - .28)) / .02), (128, 128), interpolation=cv2.INTER_AREA))

# Gambar krayon: garis bergetar di atas kertas kusam.
acak = np.random.default_rng(7)
def kertas():
    k = np.full((512, 384, 3), (196, 214, 222), np.float32)
    n = cv2.GaussianBlur(acak.normal(size=(512, 384)).astype(np.float32), (0, 0), 30); k *= (1 + n / np.abs(n).max() * .1)[..., None]
    return k * (1 + acak.normal(size=(512, 384, 1)) * .02)
def krayon(k, titik, warna, tebal=6, ulang=2):
    for _ in range(ulang):
        p = np.array(titik, float); d = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; t = np.arange(0, d[-1] + 1, 4)
        q = np.c_[np.interp(t, d, p[:, 0]), np.interp(t, d, p[:, 1])] + cv2.GaussianBlur(acak.normal(size=(len(t), 2)), (1, 9), 0) * 3
        m = np.zeros(k.shape[:2], np.uint8); cv2.polylines(m, [np.int32(q)], False, 255, tebal, cv2.LINE_AA)
        butir = np.clip(cv2.GaussianBlur(acak.random(k.shape[:2]), (3, 3), 0) * 2.6 - .45, .15, 1)
        a = (m / 255 * butir * .85)[..., None]; k[:] = k * (1 - a) + np.array(warna, np.float32) * a
def lingkar(cx, cy, r, ry=None): a = np.linspace(0, 6.6, 30); return np.c_[cx + r * np.cos(a), cy + (ry or r) * np.sin(a)]
def orang(k, x, y, h, warna, rok=False, senyum=True):
    s = h / 200; H = (30, 30, 40)
    krayon(k, lingkar(x, y, 28 * s), H)
    if rok: krayon(k, [(x, y + 28 * s), (x - 42 * s, y + 130 * s), (x + 42 * s, y + 130 * s), (x, y + 28 * s)], warna, 7, 3); krayon(k, [(x - 24 * s, y + 118 * s), (x + 4 * s, y + 60 * s), (x + 20 * s, y + 122 * s)], warna, 9)
    else: krayon(k, [(x, y + 28 * s), (x, y + 128 * s)], warna, 11, 3)
    for d in (-1, 1): krayon(k, [(x + d * 8 * s, y + 128 * s), (x + d * 18 * s, y + 178 * s)], H); krayon(k, [(x, y + 52 * s), (x + d * 48 * s, y + 88 * s)], H)
    for d in (-1, 1): krayon(k, lingkar(x + d * 10 * s, y - 5 * s, 2.5 * s), H, 4)
    a = np.linspace(.5, 2.6, 9) if senyum else np.linspace(3.7, 5.7, 9); krayon(k, np.c_[x + 13 * s * np.cos(a), y + (3 if senyum else 20) * s + 11 * s * np.sin(a)], (40, 40, 190), 4)
def simpan(i, k): cv2.imwrite(f'{GB}/gambar_{i}.jpg', np.uint8(np.clip(k, 0, 255)), [cv2.IMWRITE_JPEG_QUALITY, 92])
k = kertas(); krayon(k, lingkar(310, 70, 32), (40, 190, 235), 8, 3); [krayon(k, [(310 + 44 * np.cos(a), 70 + 44 * np.sin(a)), (310 + 66 * np.cos(a), 70 + 66 * np.sin(a))], (40, 190, 235)) for a in np.arange(0, 6.2, .8)]
orang(k, 145, 180, 220, (150, 60, 190), True); orang(k, 250, 260, 140, (190, 110, 40)); krayon(k, [(20, 440), (120, 428), (260, 440), (365, 430)], (60, 150, 60), 12, 3); simpan(0, k)
k = kertas(); krayon(k, [(90, 420), (90, 220), (290, 220), (290, 420), (90, 420)], (50, 80, 150), 7, 3); krayon(k, [(70, 225), (190, 110), (310, 225)], (40, 40, 180), 9, 3)
[krayon(k, [(a, c), (a + 34, c), (a + 34, c + 34), (a, c + 34), (a, c)], (40, 180, 230), 6) for a in (115, 230) for c in (245, 300)]; krayon(k, [(170, 420), (170, 350), (210, 350), (210, 420)], (30, 30, 40)); simpan(1, k)
k = kertas(); orang(k, 192, 170, 250, (130, 130, 130), True, False)
for d in (-1, 1): krayon(k, [(192 + d * 20, 230), (192 + d * 120, 130), (192 + d * 150, 250), (192 + d * 125, 350), (192 + d * 40, 300)], (120, 120, 120), 8, 3)
for d in (-1, 1): krayon(k, [(192 + d * 12, 172), (192 + d * 15, 215), (192 + d * 13, 270)], (190, 120, 50), 4)
simpan(2, k)
k = kertas(); orang(k, 192, 260, 150, (190, 110, 40), False, False)
for _ in range(26): p = acak.uniform((10, 10), (374, 502), (6, 2)); krayon(k, p, (25, 22, 28), 9, 1)
simpan(3, k)
k = np.hstack([cv2.imread(f'{GB}/gambar_{i}.jpg') for i in range(4)]); ic = np.hstack([cv2.resize(cv2.imread(f'{UI}/{n}.png', -1)[..., 3], (256, 256)) for n in ('lilin_nyala', 'lilin_padam', 'kunci', 'koin', 'senter', 'cincin')])
if len(sys.argv) > 1: cv2.imwrite(sys.argv[1], np.vstack([k, cv2.cvtColor(ic, cv2.COLOR_GRAY2BGR)]))
