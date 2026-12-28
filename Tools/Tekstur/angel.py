"""Membuat tekstur batu Angel 2K dari tekstur aslinya: detail pori dan retakan, mata cekung,
air mata hitam yang basah, dan taring.  python Tools/Tekstur/angel.py "Assets/3D Models/Weeping Angel" Assets/Art/Angel
"""
import site, sys
sys.path.append(site.getusersitepackages())
import cv2, numpy as np

SRC, DST = sys.argv[1], sys.argv[2]
N = 2048
S = N / 1024
rng = np.random.default_rng(7)


def fbm(base, octaves):
    out = np.zeros((N, N), np.float32)
    for i in range(octaves):
        k = min(base * 2 ** i, N)
        out += cv2.resize(rng.random((k, k)).astype(np.float32), (N, N), interpolation=cv2.INTER_CUBIC) * .5 ** i
    lo, hi = np.percentile(out, [1, 99])
    return np.clip((out - lo) / (hi - lo), 0, 1)


def layer():
    return np.zeros((N, N), np.float32)


def soft(mask, radius):
    return cv2.GaussianBlur(mask, (0, 0), radius * S)


def pts(points):
    return np.round(np.array(points, np.float32) * S).astype(np.int32)


def bleed(img, inside):
    """Warna di tepi pulau UV dilebarkan supaya sambungannya tidak menjadi garis hitam."""
    color, weight = img * inside[..., None], inside.copy()
    out, have = color.copy(), weight.copy()
    for r in (2, 6, 16, 48):
        c, w = cv2.GaussianBlur(color, (0, 0), r), cv2.GaussianBlur(weight, (0, 0), r)
        fill = c / np.maximum(w, 1e-4)[..., None]
        use = ((have < .5) & (w > 1e-3))
        out[use] = fill[use]
        have[use] = 1
    return out


def tears():
    """Alur dari sudut dalam dan tengah tiap mata sampai rahang, sedikit berkelok."""
    out = layer()
    for x, y, drift, length, width in [
        (337, 536, -16, 150, 6.5), (312, 538, -14, 175, 5), (296, 537, -14, 105, 3),
        (452, 536, 16, 165, 6.5), (478, 538, 14, 150, 5), (497, 537, 14, 120, 3)]:
        steps = 60
        wobble = np.cumsum(rng.normal(0, .55, steps))
        wobble -= np.linspace(0, wobble[-1], steps)
        path = pts([(x + drift * (t / steps) ** .8 + wobble[t], y + length * t / steps) for t in range(steps)])
        for t in range(steps - 1):
            w = width * (1 - .65 * t / steps)
            cv2.line(out, tuple(map(int, path[t])), tuple(map(int, path[t + 1])), 1 - .55 * t / steps, max(1, int(w * S)), cv2.LINE_AA)
        cv2.circle(out, tuple(map(int, path[-1])), int(width * .55 * S), .6, -1, cv2.LINE_AA)
    return soft(out, 1.1)


def make(name, source):
    color = cv2.imread(f"{SRC}/{source}.png", -1)[..., :3].astype(np.float32) / 255
    normal = cv2.imread(f"{SRC}/{source}_nrm.png", -1)[..., :3].astype(np.float32) / 255
    color = cv2.resize(color, (N, N), interpolation=cv2.INTER_CUBIC)
    normal = cv2.resize(normal, (N, N), interpolation=cv2.INTER_CUBIC) * 2 - 1
    gray = np.clip(color.mean(2), 0, 1)
    inside = cv2.erode((soft((gray > .1).astype(np.float32), 3) > .5).astype(np.float32), np.ones((9, 9)))
    color = bleed(color, inside)
    gray = np.clip(color.mean(2), 0, 1)

    broad, pores = fbm(6, 6), fbm(400, 2)
    veins = np.abs(fbm(9, 5) - .5)
    cracks = np.clip(1 - veins / .011, 0, 1) * np.clip((fbm(5, 3) - .52) * 6, 0, 1)
    pits = np.clip((pores - .80) * 5, 0, 1)

    # Batu tua: kontras naik, noda gelap melebar, sedikit kehijauan.
    stone = np.clip((gray - .5) * 1.25 + .47, .03, 1) * (.70 + .42 * broad)
    stone *= 1 - .75 * cracks
    stone *= 1 - .35 * pits
    out = stone[..., None] * np.array([.93, .99, .97], np.float32)
    moss = np.clip((fbm(4, 5) - .62) * 3, 0, 1)[..., None]
    out = out * (1 - .35 * moss) + out * np.array([.55, .80, .72], np.float32) * .35 * moss
    rough = np.clip(.80 + .16 * broad - .10 * (gray - .5), .5, 1)
    ao = np.clip(1 - .7 * cracks - .3 * pits, 0, 1)
    height = -1.3 * cracks - .45 * pits + .10 * pores

    if name == "wajah":
        eyes = layer()
        for cx, cy in ((92, 96), (264, 96)):
            cv2.circle(eyes, tuple(map(int, pts([(cx, cy)])[0])), int(92 * S), 1, -1)
        sockets = layer()
        for cx in (308, 484):
            cv2.ellipse(sockets, tuple(map(int, pts([(cx, 530)])[0])), (int(36 * S), int(15 * S)), 0, 0, 360, 1, -1)
        sockets = soft(sockets, 9)
        streak = tears()
        dark = np.clip(np.maximum(sockets * .80, streak * .92), 0, 1)[..., None]
        ink = np.array([.030, .024, .024], np.float32)
        out = out * (1 - dark) + ink * dark
        out = out * (1 - eyes[..., None]) + np.array([.012, .010, .010], np.float32) * eyes[..., None]
        rough = rough * (1 - streak) + .16 * streak
        rough = rough * (1 - eyes) + .10 * eyes
        ao *= 1 - .5 * sockets
        height += .5 * streak

        mouth, teeth = layer(), layer()
        cv2.rectangle(mouth, tuple(map(int, pts([(372, 4)])[0])), tuple(map(int, pts([(572, 134)])[0])), 1, -1)
        for l, r, top, tip in ((391, 425, 16, 80), (420, 447, 8, 64), (445, 471, 8, 64), (470, 496, 8, 64), (495, 521, 8, 64), (518, 553, 16, 80)):
            cv2.fillConvexPoly(teeth, pts([(l, 0), (r, 0), (r, top), ((l + r) / 2, tip), (l, top)]), 1, cv2.LINE_AA)
        for cx, cy in ((419, 112), (443, 116), (466, 118), (488, 118), (511, 115), (533, 112)):
            cv2.circle(teeth, tuple(map(int, pts([(cx, cy)])[0])), int(12 * S), 1, -1, cv2.LINE_AA)
        teeth = soft(teeth, .8)
        shade = (.42 + .25 * broad) * (1 - .5 * pits)
        bone = shade[..., None] * np.array([.62, .80, .86], np.float32)
        throat = np.array([.012, .009, .016], np.float32)
        inner = throat * (1 - teeth[..., None]) + bone * teeth[..., None]
        out = out * (1 - mouth[..., None]) + inner * mouth[..., None]
        rough = rough * (1 - mouth) + .30 * mouth
        height *= 1 - np.maximum(mouth, eyes)
        normal[..., :2] *= 1 - eyes[..., None]
    elif name == "badan":
        # Rembesan air mata di dada dan debu di kaki gaun.
        rough = np.clip(rough - .12 * np.clip((fbm(8, 4) - .6) * 4, 0, 1), .4, 1)

    height = height.astype(np.float32)
    gx, gy = cv2.Sobel(height, cv2.CV_32F, 1, 0, ksize=3), cv2.Sobel(height, cv2.CV_32F, 0, 1, ksize=3)
    # Urutan OpenCV: B = Z, G = Y (ke atas), R = X.
    normal[..., 2] -= gx * .16
    normal[..., 1] += gy * .16
    normal[..., 0] = np.maximum(normal[..., 0], .2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)

    def save(kind, img):
        cv2.imwrite(f"{DST}/{name}_{kind}.jpg", np.clip(img * 255, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 93])
    save("warna", out)
    save("normal", normal * .5 + .5)
    save("mask", np.dstack([np.zeros_like(ao), rough, ao]))


for name, source in (("wajah", "angelface"), ("badan", "angelbody"), ("sayap", "angelwings")):
    make(name, source)
