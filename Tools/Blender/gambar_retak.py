"""Gambar kaca HP yang retak, berjamur sidik jari, dan lecet. Latar tembus pandang."""
import site, sys; sys.path.append(site.getusersitepackages())
import numpy as np, cv2, math, random
W, H = 720, 1536
S = 2; w, h = W*S, H*S
rng = random.Random(7); nr = np.random.default_rng(7)
crack = np.zeros((h, w), np.float32); shade = np.zeros((h, w), np.float32)
hit = (w*.90, h*.085)                      # titik benturan di sudut kanan atas
def jag(p, ang, length, step=26, wob=.16):
    pts = [p]; a = ang; done = 0
    while done < length:
        a += rng.gauss(0, wob); a += (ang - a)*.25; d = step*rng.uniform(.5, 1.5)
        p = (p[0] + math.cos(a)*d, p[1] + math.sin(a)*d); pts.append(p); done += d
    return pts
def draw(img, pts, width, val):
    q = np.array(pts, np.float32)
    for i in range(len(q)-1):
        f = 1 - i/len(q)
        cv2.line(img, tuple(int(x) for x in q[i]), tuple(int(x) for x in q[i+1]), float(val*(.35 + .65*f)), max(1, int(round(width*(.4 + .6*f)))), cv2.LINE_AA)
rays = []
n = 15
for i in range(n):
    a = 2*math.pi*i/n + rng.uniform(-.16, .16)
    long = rng.choice([.2, .3, .42, .62]) if math.sin(a) > -.2 else .25
    r = jag(hit, a, h*long*rng.uniform(.7, 1.15)); rays.append(r); draw(crack, r, 3.4, 1.0)
    if len(r) > 9:                          # cabang
        for _ in range(rng.randint(1, 2)):
            k = rng.randint(4, len(r)-3); draw(crack, jag(r[k], a + rng.choice([-1, 1])*rng.uniform(.35, .8), h*rng.uniform(.05, .16)), 2, .7)
# lingkar sarang laba-laba di dekat benturan
for ring in range(1, 6):
    for i in range(n):
        a, b = rays[i], rays[(i+1) % n]; k = ring + rng.randint(0, 1)
        if k < min(len(a), len(b)) and rng.random() < .85: draw(crack, [a[k], ((a[k][0]+b[k][0])/2 + rng.uniform(-8, 8), (a[k][1]+b[k][1])/2 + rng.uniform(-8, 8)), b[k]], 2.2, .75)
# pecahan kecil yang memantulkan cahaya berbeda
for i in range(n):
    a, b = rays[i], rays[(i+1) % n]; k = rng.randint(1, 4)
    if k+1 < min(len(a), len(b)): cv2.fillPoly(shade, [np.array([a[k], a[k+1], b[k+1], b[k]], np.int32)], rng.uniform(.05, .32))
cv2.circle(shade, tuple(int(x) for x in hit), 26, .85, -1, cv2.LINE_AA)
draw(crack, jag((0, h*.71), -.32, w*.75), 2.6, .7); draw(crack, jag((w*.12, h*.69), .5, w*.22), 1.6, .5)
glow = cv2.GaussianBlur(crack, (0, 0), 5)*.55
# sidik jari dan noda
smear = np.zeros((h, w), np.float32)
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
for cx, cy, r, rot in ((.33, .62, 120, .3), (.62, .47, 130, -.4), (.24, .30, 105, .1), (.55, .80, 125, .6)):
    x, y = xx - w*cx, yy - h*cy; u = x*math.cos(rot) + y*math.sin(rot); v = -x*math.sin(rot) + y*math.cos(rot); d = np.sqrt((u/r)**2 + (v/(r*1.35))**2)
    ridge = .5 + .5*np.sin(np.sqrt((u*1.1)**2 + ((v + r*.4)*.9)**2)*.42 + 2.2*np.sin(u/r*2 + v/r))
    smear += np.clip(1 - d, 0, 1)**.6*(.35 + .65*ridge)*.5
low = cv2.resize(nr.random((24, 12)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC); streak = cv2.GaussianBlur(cv2.resize(nr.random((300, 40)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC), (0, 0), 6)
smear = smear*.55 + np.clip(low - .45, 0, 1)*.35*(.4 + streak)
scratch = np.zeros((h, w), np.float32)
for _ in range(130):
    p = (rng.uniform(0, w), rng.uniform(0, h)); a = rng.gauss(.9, .7); L = rng.uniform(20, 190); cv2.line(scratch, tuple(map(int, p)), (int(p[0]+math.cos(a)*L), int(p[1]+math.sin(a)*L)), rng.uniform(.1, .5), 1, cv2.LINE_AA)
light = np.clip(crack + shade*.5, 0, 1); alpha = np.clip(crack*.78 + glow*.22 + shade*.24 + smear*.13 + scratch*.22, 0, 1)
col = np.stack([np.clip(.62 + .38*light, 0, 1)]*3, -1)*np.array([1.0, .97, .92], np.float32)     # BGR kebiruan
out = np.dstack([col, alpha]); out = cv2.resize(out, (W, H), interpolation=cv2.INTER_AREA)
cv2.imwrite(sys.argv[1], (out*255).astype(np.uint8))
prev = out[..., :3]*out[..., 3:] + np.array([.16, .11, .07])*(1 - out[..., 3:]); cv2.imwrite(sys.argv[2], (np.clip(prev, 0, 1)*255).astype(np.uint8))
