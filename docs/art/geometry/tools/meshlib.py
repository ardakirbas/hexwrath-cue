#!/usr/bin/env python3
"""Kucuk mesh kutuphanesi: ucgen biriktirme, atlas hucre UV'si, kutu/prizma.

Tum parcalar Y-yukari, metre. KayKit Dungeon ile ayni olcek (4 m duvar modulu).
"""
import math
import numpy as np

# Atlas hucreleri (satir, sutun) - make_kaykit_atlas.py RAMP ile ayni anlam
STONE_L = (0, 1); STONE_M = (1, 1); STONE_D = (1, 0); STONE_XD = (0, 0)
FLOOR_L = (0, 5); FLOOR_M = (1, 5)
WOOD_L = (0, 4); WOOD_D = (1, 4); WOOD_T = (2, 1)
RUBBLE_L = (0, 7); RUBBLE = (1, 7)
IRON = (6, 2); IRON_D = (7, 2); STEEL = (3, 0)
BONE = (7, 0); CANDLE = (6, 0)
RED_L = (4, 3); RED_D = (5, 3); CLOTH = (2, 0)
BRONZE_L = (4, 7); BRONZE_D = (5, 7); GOLD_L = (4, 4); GOLD_D = (5, 4)
MOSS_D = (5, 0); MOSS = (4, 0); LEAF = (4, 1); LEAF_D = (5, 1)
ICE_L = (4, 6); ICE_D = (5, 6)
PATINA = (3, 5); PATINA_D = (2, 5)


def cuv(cell, u=0.5, v=0.5):
    """Hucre icinde (u,v) 0..1 -> atlas UV. v=1 hucrenin ustu (daha acik).
    Kenar bantlarindan kacinmak icin hucrenin %18..%82'si kullanilir."""
    r, c = cell
    u = 0.18 + 0.64 * min(max(u, 0.0), 1.0)
    v = 0.18 + 0.64 * min(max(v, 0.0), 1.0)
    return ((c + u) / 8.0, 1.0 - (r + 1.0 - v) / 8.0)


class Mesh:
    def __init__(self, name='mesh'):
        self.name = name
        self.P = []   # ucgen basina 3 nokta
        self.UV = []
        self.N = []

    # --- temel ---
    def tri(self, p0, p1, p2, uv0, uv1, uv2, normal=None):
        p0 = np.asarray(p0, float); p1 = np.asarray(p1, float); p2 = np.asarray(p2, float)
        if normal is None:
            n = np.cross(p1 - p0, p2 - p0)
            ln = np.linalg.norm(n)
            if ln < 1e-12:
                return
            n = n / ln
        else:
            n = np.asarray(normal, float)
        self.P.append((p0, p1, p2)); self.UV.append((uv0, uv1, uv2)); self.N.append((n, n, n))

    def quad(self, p0, p1, p2, p3, cell, uvs=None, normal=None):
        """p0..p3 disaridan bakinca saat yonu tersi (CCW). uvs: 4 (u,v) hucre-ici."""
        if uvs is None:
            uvs = [(0, 0), (1, 0), (1, 1), (0, 1)]
        q = [cuv(cell, *uvs[i]) for i in range(4)]
        p0, p1, p2, p3 = [np.asarray(p, float) for p in (p0, p1, p2, p3)]
        n = None
        if normal is None:
            n = np.cross(p1 - p0, p2 - p0)
            if np.linalg.norm(n) < 1e-12:
                n = np.cross(p2 - p0, p3 - p0)
            n = n / max(1e-12, np.linalg.norm(n))
        self.tri(p0, p1, p2, q[0], q[1], q[2], n)
        self.tri(p0, p2, p3, q[0], q[2], q[3], n)

    def count(self):
        return len(self.P)

    # --- yardimcilar ---
    def box(self, x0, x1, y0, y1, z0, z1, cell, top=None, front=None, skip=(), xf=None, jitter=0.0, rng=None,
            u_rep=1.0):
        """Eksen hizali kutu; xf: 4x4 matris (donusum + oteleme). jitter: kose kaymasi (kirik tas)."""
        c = [np.array(p, float) for p in [
            (x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
            (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
        if jitter > 0 and rng is not None:
            sx, sy, sz = abs(x1 - x0), abs(y1 - y0), abs(z1 - z0)
            for i in range(8):
                c[i] = c[i] + np.array([rng.uniform(-1, 1) * sx * jitter, rng.uniform(-1, 1) * sy * jitter,
                                        rng.uniform(-1, 1) * sz * jitter])
        if xf is not None:
            c = [xf[:3, :3] @ p + xf[:3, 3] for p in c]
        faces = {
            'front': (4, 5, 6, 7), 'back': (1, 0, 3, 2), 'left': (0, 4, 7, 3),
            'right': (5, 1, 2, 6), 'bottom': (0, 1, 5, 4), 'top': (7, 6, 2, 3)}
        for nm, idx in faces.items():
            if nm in skip:
                continue
            cellf = cell
            if nm == 'top' and top is not None:
                cellf = top
            if nm == 'front' and front is not None:
                cellf = front
            p = [c[i] for i in idx]
            if nm in ('top', 'bottom'):
                # yatay: u x boyunca, v z boyunca
                if nm == 'top':
                    uvs = [(0, 0), (u_rep, 0), (u_rep, 1), (0, 1)]
                else:
                    uvs = [(0, 1), (u_rep, 1), (u_rep, 0), (0, 0)]
            else:
                # dikey: v dunya y'sine gore (kutu icinde 0..1)
                ys = [q[1] for q in p]
                lo, hi = min(ys), max(ys)
                if hi - lo < 1e-9:
                    vs = [0.5] * 4
                else:
                    vs = [(q[1] - lo) / (hi - lo) for q in p]
                if nm == 'back':
                    uvs = [(u_rep, vs[0]), (0, vs[1]), (0, vs[2]), (u_rep, vs[3])]
                else:
                    uvs = [(0, vs[0]), (u_rep, vs[1]), (u_rep, vs[2]), (0, vs[3])]
            self.quad(p[0], p[1], p[2], p[3], cellf, uvs)

    def prism(self, ring_bottom, ring_top, cell, side_cells=None, cap_top=None, cap_bottom=None, v_bottom=0.0,
              v_top=1.0):
        """Iki halka (ayni sayida nokta, CCW yukaridan bakinca) arasinda yan yuzey + kapaklar."""
        n = len(ring_bottom)
        for i in range(n):
            j = (i + 1) % n
            p0, p1, p2, p3 = ring_bottom[i], ring_bottom[j], ring_top[j], ring_top[i]
            cc = cell if side_cells is None else side_cells[i]
            u0, u1 = i / n, (i + 1) / n
            self.quad(p0, p1, p2, p3, cc, uvs=[(u0, v_bottom), (u1, v_bottom), (u1, v_top), (u0, v_top)])
        if cap_top is not None:
            c = np.mean(np.array(ring_top, float), axis=0)
            for i in range(n):
                j = (i + 1) % n
                a = cuv(cap_top, 0.5, 0.6); b = cuv(cap_top, 0.2 + 0.6 * i / n, 0.2); d = cuv(cap_top, 0.2 + 0.6 * j / n, 0.2)
                self.tri(c, ring_top[i], ring_top[j], a, b, d)
        if cap_bottom is not None:
            c = np.mean(np.array(ring_bottom, float), axis=0)
            for i in range(n):
                j = (i + 1) % n
                a = cuv(cap_bottom, 0.5, 0.4); b = cuv(cap_bottom, 0.2 + 0.6 * i / n, 0.8); d = cuv(cap_bottom, 0.2 + 0.6 * j / n, 0.8)
                self.tri(c, ring_bottom[j], ring_bottom[i], a, d, b)

    def transform(self, M):
        P = []
        for (a, b, c) in self.P:
            P.append((M[:3, :3] @ a + M[:3, 3], M[:3, :3] @ b + M[:3, 3], M[:3, :3] @ c + M[:3, 3]))
        self.P = P
        R = M[:3, :3]
        self.N = [(R @ n0, R @ n1, R @ n2) for (n0, n1, n2) in self.N]

    def bounds(self):
        a = np.array(self.P, float).reshape(-1, 3)
        return a.min(0), a.max(0)

    def save(self, path, mtl='kaykit_themed.mtl', usemtl='texture'):
        with open(path, 'w') as f:
            f.write('# Hexwrath carved - prosedurel oyma (docs/art/geometry/carved)\n')
            f.write('mtllib %s\no %s\n' % (mtl, self.name))
            vi = 1; ti = 1
            for (a, b, c) in self.P:
                for p in (a, b, c):
                    f.write('v %.4f %.4f %.4f\n' % (p[0], p[1], p[2]))
            for uvs in self.UV:
                for (u, v) in uvs:
                    f.write('vt %.5f %.5f\n' % (u, v))
            for ns in self.N:
                for n in ns:
                    f.write('vn %.4f %.4f %.4f\n' % (n[0], n[1], n[2]))
            f.write('usemtl %s\n' % usemtl)
            for i in range(len(self.P)):
                f.write('f %d/%d/%d %d/%d/%d %d/%d/%d\n' % (vi, ti, vi, vi + 1, ti + 1, vi + 1, vi + 2, ti + 2, vi + 2))
                vi += 3; ti += 3


def rot_y(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, 0, s, 0], [0, 1, 0, 0], [-s, 0, c, 0], [0, 0, 0, 1]], float)


def rot_x(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[1, 0, 0, 0], [0, c, -s, 0], [0, s, c, 0], [0, 0, 0, 1]], float)


def rot_z(a):
    c, s = math.cos(a), math.sin(a)
    return np.array([[c, -s, 0, 0], [s, c, 0, 0], [0, 0, 1, 0], [0, 0, 0, 1]], float)


def trans(x, y, z):
    M = np.eye(4); M[:3, 3] = (x, y, z); return M


def scale(x, y=None, z=None):
    y = x if y is None else y; z = x if z is None else z
    return np.diag([x, y, z, 1.0])
