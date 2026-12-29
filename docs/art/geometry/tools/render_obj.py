#!/usr/bin/env python3
"""Kucuk OBJ rasterizer (onizleme icin; Unity render'i degil).

- OBJ oku (v / vt / vn / f, ucgen-dortgen), atlasli UV ornekleme (bilinear)
- Yonlu isik + nokta isigi (menzilli) + ortam, duz veya yumusak normal
- Z-buffer, perspektif kamera, basit mesafe sisi
- Scene: (obj_yolu, 4x4 donusum, secenekler) listesi
"""
import math
import numpy as np
from PIL import Image


# ------------------------------------------------------------------ OBJ G/Ç
def load_obj(path):
    vs, vts, vns, faces = [], [], [], []
    for line in open(path, errors='ignore'):
        if line.startswith('v '):
            p = line.split(); vs.append((float(p[1]), float(p[2]), float(p[3])))
        elif line.startswith('vt '):
            p = line.split(); vts.append((float(p[1]), float(p[2])))
        elif line.startswith('vn '):
            p = line.split(); vns.append((float(p[1]), float(p[2]), float(p[3])))
        elif line.startswith('f '):
            parts = line.split()[1:]
            idx = []
            for q in parts:
                a = q.split('/')
                vi = int(a[0]); vi = vi - 1 if vi > 0 else len(vs) + vi
                ti = int(a[1]) - 1 if len(a) > 1 and a[1] else -1
                ni = int(a[2]) - 1 if len(a) > 2 and a[2] else -1
                idx.append((vi, ti, ni))
            for k in range(1, len(idx) - 1):
                faces.append((idx[0], idx[k], idx[k + 1]))
    V = np.array(vs, float)
    VT = np.array(vts, float) if vts else np.zeros((0, 2))
    VN = np.array(vns, float) if vns else np.zeros((0, 3))
    n = len(faces)
    tri_v = np.zeros((n, 3, 3)); tri_uv = np.zeros((n, 3, 2)); tri_n = np.zeros((n, 3, 3))
    for i, f in enumerate(faces):
        for j, (vi, ti, ni) in enumerate(f):
            tri_v[i, j] = V[vi]
            if ti >= 0:
                tri_uv[i, j] = VT[ti]
            if ni >= 0:
                tri_n[i, j] = VN[ni]
    return tri_v, tri_uv, tri_n



def load_obj_col(path):
    """load_obj + vertex color (v satirinda 6 deger varsa r g b 0..1; yoksa beyaz)."""
    vs, vcs, vts, faces = [], [], [], []
    for line in open(path, errors='ignore'):
        if line.startswith('v '):
            p = line.split(); vs.append((float(p[1]), float(p[2]), float(p[3])))
            vcs.append((float(p[4]), float(p[5]), float(p[6])) if len(p) >= 7 else (1.0, 1.0, 1.0))
        elif line.startswith('vt '):
            p = line.split(); vts.append((float(p[1]), float(p[2])))
        elif line.startswith('f '):
            parts = line.split()[1:]
            idx = []
            for q in parts:
                a = q.split('/'); vi = int(a[0]); vi = vi - 1 if vi > 0 else len(vs) + vi
                ti = int(a[1]) - 1 if len(a) > 1 and a[1] else -1
                idx.append((vi, ti))
            for k in range(1, len(idx) - 1):
                faces.append((idx[0], idx[k], idx[k + 1]))
    V = np.array(vs, float); VC = np.array(vcs, float)
    VT = np.array(vts, float) if vts else np.zeros((0, 2))
    n = len(faces)
    tv = np.zeros((n, 3, 3)); tuv = np.zeros((n, 3, 2)); tc = np.ones((n, 3, 3))
    for i, f in enumerate(faces):
        for j, (vi, ti) in enumerate(f):
            tv[i, j] = V[vi]; tc[i, j] = VC[vi]
            if ti >= 0: tuv[i, j] = VT[ti]
    return tv, tuv, tc

def save_obj(path, tris, mtl='kaykit_themed.mtl', usemtl='texture', obj_name='mesh'):
    """tris: (n,3,3) konum + (n,3,2) uv + (n,3,3) normal (veya None)."""
    pos, uv, nrm = tris
    with open(path, 'w') as f:
        f.write('# Hexwrath carved - prosedurel oyma (docs/art/geometry/carved)\n')
        f.write('mtllib %s\no %s\n' % (mtl, obj_name))
        for p in pos.reshape(-1, 3):
            f.write('v %.4f %.4f %.4f\n' % (p[0], p[1], p[2]))
        for t in uv.reshape(-1, 2):
            f.write('vt %.5f %.5f\n' % (t[0], t[1]))
        if nrm is not None:
            for n in nrm.reshape(-1, 3):
                f.write('vn %.4f %.4f %.4f\n' % (n[0], n[1], n[2]))
        f.write('usemtl %s\n' % usemtl)
        for i in range(len(pos)):
            a = i * 3 + 1
            if nrm is not None:
                f.write('f %d/%d/%d %d/%d/%d %d/%d/%d\n' % (a, a, a, a + 1, a + 1, a + 1, a + 2, a + 2, a + 2))
            else:
                f.write('f %d/%d %d/%d %d/%d\n' % (a, a, a + 1, a + 1, a + 2, a + 2))


# ------------------------------------------------------------------ matris
def trs(t=(0, 0, 0), ry=0.0, rx=0.0, rz=0.0, s=1.0):
    t = np.array(t, float); s = np.array([s, s, s], float) if np.isscalar(s) else np.array(s, float)
    cx, sx = math.cos(rx), math.sin(rx); cy, sy = math.cos(ry), math.sin(ry); cz, sz = math.cos(rz), math.sin(rz)
    Rx = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]])
    Ry = np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]])
    Rz = np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
    R = Ry @ Rx @ Rz
    M = np.eye(4); M[:3, :3] = R * s[None, :]; M[:3, 3] = t
    return M


def look_at(eye, target, up=(0, 1, 0), fov=60.0):
    eye = np.array(eye, float); target = np.array(target, float); up = np.array(up, float)
    f = target - eye; f /= np.linalg.norm(f)
    r = np.cross(f, up); r /= np.linalg.norm(r)
    u = np.cross(r, f)
    return eye, r, u, f, fov


def srgb_to_lin(c):
    c = np.asarray(c, float) / 255.0
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def lin_to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)


# ------------------------------------------------------------------ render
DEFAULT_LIGHT = dict(
    ambient=(0.085, 0.075, 0.105),        # lineer ortam (koyu mor-gri)
    dir_dir=(-0.35, -0.75, -0.55),         # isigin gittigi yon (sahneye dogru asagi)
    dir_col=(1.0, 0.86, 0.74),             # #FFDBBD sicak kemik
    dir_int=1.15,
    fill_dir=(0.5, -0.3, -0.6),
    fill_col=(0.40, 0.48, 0.78),           # #6679C7 soguk dolgu
    fill_int=0.35,
    points=[],                              # [(pos, col, int, range)]
    fog_col=(0.06, 0.055, 0.08), fog_d=0.018,
    exposure=1.0,
)


def render(scene, eye, target, W=1280, H=720, fov=58.0, light=None, bg=(10, 9, 14), ss=1, gamma=True):
    """scene: [dict(obj=..., M=4x4, tex=PIL.Image|None, tint=(r,g,b)|None, two_sided=True, flat=True)]"""
    L = dict(DEFAULT_LIGHT); L.update(light or {})
    W *= ss; H *= ss
    eye, r, u, f, _ = look_at(eye, target, fov=fov)
    fpx = (H / 2) / math.tan(math.radians(fov) / 2)
    img = np.zeros((H, W, 3), float) + srgb_to_lin(np.array(bg, float))
    zbuf = np.full((H, W), 1e9)
    amb = np.array(L['ambient'], float); dcol = np.array(L['dir_col']) * L['dir_int']
    fcol = np.array(L['fill_col']) * L['fill_int']
    dd = np.array(L['dir_dir'], float); dd /= np.linalg.norm(dd)
    fd = np.array(L['fill_dir'], float); fd /= np.linalg.norm(fd)
    texcache = {}
    for item in scene:
        pos, uv, _tc = load_obj_col(item['obj'])
        M = item.get('M', np.eye(4))
        P = pos @ M[:3, :3].T + M[:3, 3]
        Rm = M[:3, :3]
        N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
        ln = np.linalg.norm(N, axis=1, keepdims=True); ln[ln < 1e-12] = 1
        N = N / ln
        tex = item.get('tex')
        if tex is not None and id(tex) not in texcache:
            texcache[id(tex)] = np.asarray(tex.convert('RGB')).astype(float) / 255.0
        T = texcache.get(id(tex)) if tex is not None else None
        tint = np.array(item.get('tint', (1, 1, 1)), float)
        # kamera uzayi
        rel = P - eye
        zc = rel @ f                                   # (n,3)
        xc = rel @ r; yc = rel @ u
        sx = W / 2 + fpx * xc / np.where(np.abs(zc) < 1e-6, 1e-6, zc)
        sy = H / 2 - fpx * yc / np.where(np.abs(zc) < 1e-6, 1e-6, zc)
        # arka yuz ayikla
        viewmid = (eye - P.mean(1))
        facing = np.einsum('ij,ij->i', N, viewmid)
        keep = np.ones(len(P), bool)
        if not item.get('two_sided', True):
            keep &= facing > 0
        keep &= (zc > 0.05).all(1)
        # tamamen ekran disi
        keep &= ~((sx.max(1) < 0) | (sx.min(1) >= W) | (sy.max(1) < 0) | (sy.min(1) >= H))
        idxs = np.nonzero(keep)[0]
        for i in idxs:
            x0, x1, x2 = sx[i]; y0, y1, y2 = sy[i]
            minx = max(int(math.floor(min(x0, x1, x2))), 0); maxx = min(int(math.ceil(max(x0, x1, x2))), W - 1)
            miny = max(int(math.floor(min(y0, y1, y2))), 0); maxy = min(int(math.ceil(max(y0, y1, y2))), H - 1)
            if maxx < minx or maxy < miny:
                continue
            area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
            if abs(area) < 1e-9:
                continue
            xs = np.arange(minx, maxx + 1) + 0.5; ys = np.arange(miny, maxy + 1) + 0.5
            gx, gy = np.meshgrid(xs, ys)
            w0 = ((x1 - gx) * (y2 - gy) - (x2 - gx) * (y1 - gy)) / area
            w1 = ((x2 - gx) * (y0 - gy) - (x0 - gx) * (y2 - gy)) / area
            w2 = 1 - w0 - w1
            inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
            if not inside.any():
                continue
            # perspektif dogru derinlik: 1/z dogrusal
            iz0, iz1, iz2 = 1 / zc[i, 0], 1 / zc[i, 1], 1 / zc[i, 2]
            iz = w0 * iz0 + w1 * iz1 + w2 * iz2
            z = 1.0 / iz
            sub = zbuf[miny:maxy + 1, minx:maxx + 1]
            mask = inside & (z < sub)
            if not mask.any():
                continue
            # perspektif dogru uv
            a0 = w0 * iz0 * z; a1 = w1 * iz1 * z; a2 = w2 * iz2 * z
            uu = a0 * uv[i, 0, 0] + a1 * uv[i, 1, 0] + a2 * uv[i, 2, 0]
            vv = a0 * uv[i, 0, 1] + a1 * uv[i, 1, 1] + a2 * uv[i, 2, 1]
            if T is not None:
                th, tw = T.shape[:2]
                tu = np.clip(uu, 0, 0.9999) * tw - 0.5; tv = np.clip(1 - vv, 0, 0.9999) * th - 0.5
                tx = np.floor(tu).astype(int); ty = np.floor(tv).astype(int)
                fx = (tu - tx)[..., None]; fy = (tv - ty)[..., None]
                tx1 = np.clip(tx + 1, 0, tw - 1); ty1 = np.clip(ty + 1, 0, th - 1)
                tx = np.clip(tx, 0, tw - 1); ty = np.clip(ty, 0, th - 1)
                alb = (T[ty, tx] * (1 - fx) + T[ty, tx1] * fx) * (1 - fy) + (T[ty1, tx] * (1 - fx) + T[ty1, tx1] * fx) * fy
            else:
                alb = np.ones(uu.shape + (3,))
            alb = srgb_to_lin(alb * 255.0) * tint
            if not item.get('no_vc', False):
                _tc_i = a0[..., None] * _tc[i, 0] + a1[..., None] * _tc[i, 1] + a2[..., None] * _tc[i, 2]
            else:
                _tc_i = 1.0
            # dunya konumu
            wx = a0 * P[i, 0, 0] + a1 * P[i, 1, 0] + a2 * P[i, 2, 0]
            wy = a0 * P[i, 0, 1] + a1 * P[i, 1, 1] + a2 * P[i, 2, 1]
            wz = a0 * P[i, 0, 2] + a1 * P[i, 1, 2] + a2 * P[i, 2, 2]
            n = N[i]
            if facing[i] < 0:
                n = -n
            nd = max(0.0, float(n @ (-dd))); nf = max(0.0, float(n @ (-fd)))
            col = amb + dcol * nd + fcol * nf
            for (pp, pc, pi, pr) in L['points']:
                dx = pp[0] - wx; dy = pp[1] - wy; dz = pp[2] - wz
                d2 = dx * dx + dy * dy + dz * dz
                dist = np.sqrt(d2)
                ln_ = np.maximum(1e-4, np.sqrt(d2))
                ndl = np.maximum(0.0, (n[0] * dx + n[1] * dy + n[2] * dz) / ln_)
                att = np.clip(1.0 - dist / pr, 0, 1) ** 2
                col = col + np.array(pc, float)[None, None, :] * (pi * ndl * att)[..., None]
            c = alb * (col[None, None, :] if col.ndim == 1 else col)
            if not item.get('no_vc', False):
                c = c * _tc_i
            # sis
            if L['fog_d'] > 0:
                fg = 1 - np.exp(-L['fog_d'] * np.maximum(0, z - 6.0))
                c = c * (1 - fg[..., None]) + srgb_to_lin(np.array(L['fog_col']) * 255.0)[None, None, :] * fg[..., None]
            sub[mask] = z[mask]
            img[miny:maxy + 1, minx:maxx + 1][mask] = c[mask]
    img *= L['exposure']
    if gamma:
        out = (lin_to_srgb(img) * 255).astype(np.uint8)
    else:
        out = np.clip(img * 255, 0, 255).astype(np.uint8)
    im = Image.fromarray(out)
    if ss > 1:
        im = im.resize((W // ss, H // ss), Image.LANCZOS)
    return im


def luma_stats(im):
    a = np.asarray(im.convert('RGB')).astype(float)
    Y = 0.2126 * a[..., 0] + 0.7152 * a[..., 1] + 0.0722 * a[..., 2]
    mx = a.max(2); mn = a.min(2)
    S = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)
    return dict(med=float(np.median(Y)), p90=float(np.percentile(Y, 90)), dark=float((Y < 12).mean() * 100), sat=float(S.mean()))
