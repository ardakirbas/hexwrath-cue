#!/usr/bin/env python3
"""Heykel/duvar ureticisi icin ilkel geometri (WMesh'e yazar)."""
import math
import numpy as np
from wmesh import WMesh, auv, norm, cell_rgb


def _col(cell, shade=1.0, v=0.5, tint=None):
    base = cell_rgb(cell) if tint is None else np.asarray(tint, float)
    return base * shade * (0.82 + 0.18 * v)


def lathe(m, profile, cx, cz, y0=0.0, n=10, cell=(0, 0), cap_top=True, cap_bottom=True, phase=0.0,
          sx=1.0, sz=1.0, shade_fn=None, flip=False):
    """Donel yuzey: profile = [(r, y)] yukaridan asagi ya da asagi->yukari; r=0 noktalari tepe/dip kapanisi sayilir.
    Disaridan bakinca CCW: profil asagidan yukariya (r artip azalan) verilirse normal disa bakar."""
    rings = []
    for (r, y) in profile:
        ring = []
        for i in range(n):
            a = 2 * math.pi * i / n + phase
            ring.append(np.array([cx + math.cos(a) * r * sx, y0 + y, cz + math.sin(a) * r * sz]))
        rings.append((r, y, ring))
    for k in range(len(rings) - 1):
        r0, y0_, A = rings[k]; r1, y1_, B = rings[k + 1]
        for i in range(n):
            j = (i + 1) % n
            u0, u1 = i / n, (i + 1) / n
            if r0 < 1e-6 and r1 < 1e-6:
                continue
            if r0 < 1e-6:   # alt tepe
                pts = [(A[i], (0.5, 0.1)), (B[j], (u1, 0.8)), (B[i], (u0, 0.8))]
                tri = [pts[0], pts[2], pts[1]] if not flip else [pts[0], pts[1], pts[2]]
            elif r1 < 1e-6:  # ust tepe
                pts = [(A[i], (u0, 0.2)), (A[j], (u1, 0.2)), (B[i], (0.5, 0.9))]
                tri = pts if not flip else [pts[0], pts[2], pts[1]]
            else:
                pts = [(A[i], (u0, 0.2)), (A[j], (u1, 0.2)), (B[j], (u1, 0.8)), (B[i], (u0, 0.8))]
                tri = pts if not flip else [pts[0], pts[3], pts[2], pts[1]]
            for q in range(len(tri) - 2):
                a, b, c = tri[0], tri[q + 1], tri[q + 2]
                sh = shade_fn(a[0][1]) if shade_fn else 1.0
                vv = 0.5 * (a[1][1] + b[1][1])
                cc = _col(cell, sh, vv)
                m.tri(a[0], b[0], c[0], auv(cell, *a[1]), auv(cell, *b[1]), auv(cell, *c[1]), col=(cc, cc, cc))
    if cap_top and rings[-1][0] > 1e-6:
        r, y, R = rings[-1]
        c = np.mean(R, axis=0); cc = _col(cell, 1.0, 0.9)
        for i in range(n):
            j = (i + 1) % n
            m.tri(c, R[i], R[j], auv(cell, .5, .8), auv(cell, .2 + .6 * i / n, .3), auv(cell, .2 + .6 * j / n, .3), col=(cc, cc, cc))
    if cap_bottom and rings[0][0] > 1e-6:
        r, y, R = rings[0]
        c = np.mean(R, axis=0); cc = _col(cell, 0.6, 0.1)
        for i in range(n):
            j = (i + 1) % n
            m.tri(c, R[j], R[i], auv(cell, .5, .2), auv(cell, .2 + .6 * j / n, .8), auv(cell, .2 + .6 * i / n, .8), col=(cc, cc, cc))


def tube(m, path, radii, cell=(0, 0), sides=6, cap=True, shade=1.0, twist=0.0):
    """Yol boyunca halka: path = nokta listesi (n,3), radii = nokta basina yaricap ya da tek sayi."""
    P = [np.asarray(p, float) for p in path]
    n = len(P)
    if np.isscalar(radii):
        radii = [radii] * n
    # ilk cerceve
    t0 = norm(P[1] - P[0]); up = np.array([0, 1, 0.0])
    if abs(np.dot(t0, up)) > 0.95:
        up = np.array([0, 0, 1.0])
    u = norm(np.cross(t0, up)); v = np.cross(t0, u)
    rings = []
    for i in range(n):
        if i == 0: t = norm(P[1] - P[0])
        elif i == n - 1: t = norm(P[-1] - P[-2])
        else: t = norm(P[i + 1] - P[i - 1])
        # paralel tasima
        u = norm(u - t * np.dot(u, t)); v = np.cross(t, u)
        ring = []
        for k in range(sides):
            a = 2 * math.pi * k / sides + twist * i
            ring.append(P[i] + (u * math.cos(a) + v * math.sin(a)) * radii[i])
        rings.append(ring)
    for i in range(n - 1):
        for k in range(sides):
            j = (k + 1) % sides
            a, b, c, d = rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k]
            uvs = [(k / sides, i / (n - 1)), ((k + 1) / sides, i / (n - 1)), ((k + 1) / sides, (i + 1) / (n - 1)), (k / sides, (i + 1) / (n - 1))]
            cc = _col(cell, shade, 0.3 + 0.5 * i / (n - 1))
            # yon: t x (ring disa) -> duzelt
            m.quad(a, d, c, b, cell, uvs=[uvs[0], uvs[3], uvs[2], uvs[1]], cols=[cc] * 4)
    if cap:
        c0 = np.mean(rings[0], axis=0); cc = _col(cell, shade * 0.8, 0.2)
        for k in range(sides):
            j = (k + 1) % sides
            m.tri(c0, rings[0][k], rings[0][j], auv(cell, .5, .3), auv(cell, .3, .3), auv(cell, .3, .5), col=(cc, cc, cc))
        c1 = np.mean(rings[-1], axis=0); cc = _col(cell, shade, 0.9)
        for k in range(sides):
            j = (k + 1) % sides
            m.tri(c1, rings[-1][j], rings[-1][k], auv(cell, .5, .8), auv(cell, .3, .8), auv(cell, .3, .6), col=(cc, cc, cc))


def ellipsoid(m, c, r, cell=(0, 0), nu=8, nv=5, shade=1.0, sx=1.0, sy=1.0, sz=1.0, rot=None):
    """Merkezli elipsoid; r = ortalama yaricap, sx/sy/sz carpan."""
    prof = []
    for i in range(nv + 1):
        a = math.pi * i / nv           # 0 = kuzey (ust), pi = guney
        prof.append((r * math.sin(a), r * math.cos(a)))
    # lathe yukaridan asagi profili (r, y): yukaridan asagi -> normal ters; ters cevir
    prof = prof[::-1]
    sub = WMesh('e')
    lathe(sub, prof, 0, 0, 0.0, n=nu, cell=cell, cap_top=False, cap_bottom=False, sx=sx, sz=sz, shade_fn=lambda y: shade, flip=True)
    # olcek y
    P = []
    for tri in sub.p:
        P.append(tuple(np.array([p[0] * 1.0, p[1] * sy, p[2] * 1.0]) for p in tri))
    for ti, tri in enumerate(P):
        T = [np.array(p) for p in tri]
        if rot is not None:
            T = [rot[:3, :3] @ p for p in T]
        T = [p + np.asarray(c, float) for p in T]
        m.tri(T[0], T[1], T[2], sub.uv[ti][0], sub.uv[ti][1], sub.uv[ti][2], col=sub.c[ti])


def box(m, x0, x1, y0, y1, z0, z1, cell=(0, 0), skip=(), shade=1.0, cell_top=None, jitter=0.0, rng=None, cols=None):
    c = [np.array(p, float) for p in [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
    if jitter > 0 and rng is not None:
        sx, sy, sz = abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)
        for i in range(8):
            c[i] = c[i] + np.array([rng.uniform(-1, 1) * sx * jitter, rng.uniform(-1, 1) * sy * jitter, rng.uniform(-1, 1) * sz * jitter])
    faces = {'front': (4, 5, 6, 7), 'back': (1, 0, 3, 2), 'left': (0, 4, 7, 3), 'right': (5, 1, 2, 6), 'bottom': (0, 1, 5, 4), 'top': (7, 6, 2, 3)}
    for nm, idx in faces.items():
        if nm in skip:
            continue
        cl = cell_top if (nm == 'top' and cell_top is not None) else cell
        p = [c[i] for i in idx]
        if nm in ('top', 'bottom'):
            uvs = [(0, 0), (1, 0), (1, 1), (0, 1)] if nm == 'top' else [(0, 1), (1, 1), (1, 0), (0, 0)]
        else:
            ys = [q[1] for q in p]; lo, hi = min(ys), max(ys)
            vs = [0.5 if hi - lo < 1e-9 else (q[1] - lo) / (hi - lo) for q in p]
            uvs = [(0, vs[0]), (1, vs[1]), (1, vs[2]), (0, vs[3])] if nm != 'back' else [(1, vs[0]), (0, vs[1]), (0, vs[2]), (1, vs[3])]
        cc = cols if cols is not None else [_col(cl, shade, uvs[i][1] if nm in ('top', 'bottom') else (p[i][1] - y0) / max(1e-9, y1 - y0)) for i in range(4)]
        m.quad(p[0], p[1], p[2], p[3], cl, uvs=uvs, cols=cc)


def prism(m, ring_bottom, ring_top, cell=(0, 0), cap_top=True, cap_bottom=True, shade=1.0, shade_top=None, uvs_side=None):
    n = len(ring_bottom)
    for i in range(n):
        j = (i + 1) % n
        p0, p1, p2, p3 = ring_bottom[i], ring_bottom[j], ring_top[j], ring_top[i]
        u0, u1 = i / n, (i + 1) / n
        uvs = [(u0, 0.0), (u1, 0.0), (u1, 1.0), (u0, 1.0)]
        cc = [_col(cell, shade, 0.0), _col(cell, shade, 0.0), _col(cell, shade, 1.0), _col(cell, shade, 1.0)]
        m.quad(p0, p1, p2, p3, cell, uvs=uvs, cols=cc)
    if cap_top:
        c = np.mean(np.array(ring_top, float), axis=0); cc = _col(cell, shade if shade_top is None else shade_top, 0.9)
        for i in range(n):
            j = (i + 1) % n
            m.tri(c, ring_top[i], ring_top[j], auv(cell, .5, .8), auv(cell, .2 + .6 * i / n, .3), auv(cell, .2 + .6 * j / n, .3), col=(cc, cc, cc))
    if cap_bottom:
        c = np.mean(np.array(ring_bottom, float), axis=0); cc = _col(cell, shade * 0.6, 0.1)
        for i in range(n):
            j = (i + 1) % n
            m.tri(c, ring_bottom[j], ring_bottom[i], auv(cell, .5, .2), auv(cell, .2 + .6 * j / n, .8), auv(cell, .2 + .6 * i / n, .8), col=(cc, cc, cc))
