#!/usr/bin/env python3
"""Duvar 2.0 mesh yazici: atlas hucre UV'si + istege bagli vertex color, tekillestirilmis OBJ.
Atlas: wall_atlas_v2.png (8x8, 128 px hucre). UV'ler hucre ici (u, v) 0..1 -> atlas.
"""
import math
import numpy as np

NCELL = 8.0
MARGIN = 0.05          # hucre kenar payi (komşu hucreye tasmasin)

# --- atlas hucre sabitleri (wall_atlas.py CELLS ile ayni) ---
STONE_COOL = [(0, 0), (0, 3), (0, 4), (0, 5), (0, 6), (0, 7), (1, 3), (1, 5), (1, 6), (1, 7), (5, 4), (5, 5), (5, 6), (6, 0), (6, 1), (6, 2), (6, 3), (6, 4), (6, 5), (6, 6), (6, 7), (7, 0), (7, 1), (7, 2), (7, 3), (7, 4), (7, 5), (7, 6), (7, 7)]
STONE_LIGHT = [(0, 1), (0, 3), (0, 6), (1, 3), (1, 5), (5, 6), (6, 3), (7, 2)]
STONE_DARK = [(0, 2), (0, 4), (0, 7), (1, 4), (1, 7), (4, 7), (5, 4), (5, 7), (6, 4), (6, 7), (7, 0), (7, 7)]
STONE_WARM = [(5, 2), (5, 3), (6, 2)]
STONE_ALL = STONE_COOL + STONE_LIGHT + STONE_DARK + STONE_WARM
MORTAR = (2, 0); MORTAR_D = (2, 1); NICHE_D = (2, 2); NICHE_DD = (2, 3)
GLASS = (2, 4); GLASS_L = (2, 5); MOSS = (2, 6); MOSS_D = (2, 7)
BRONZE = (3, 0); BRONZE_D = (3, 1); GOLD = (3, 2); WOOD = (3, 3); WOOD_D = (3, 4)
IRON = (3, 5); IRON_L = (3, 6); BONE = (3, 7); BONE_L = (4, 4)
ICE = (4, 0); ICE_D = (4, 1); FIRE = (4, 2); FIRE_D = (4, 3); RED = (4, 5); RED_L = (4, 6)

# kaba ton (yalniz --vc icin; atlas tonundan yaklasik)
_HEX = {
    (0, 0): '#5b6c7b', (0, 1): '#7a8b99', (0, 2): '#3f4d5c', (0, 3): '#66788a', (0, 4): '#526273', (0, 5): '#4a5868',
    (0, 6): '#70818f', (0, 7): '#455362', (1, 0): '#6e5a4a', (1, 1): '#7d6a58', (1, 2): '#5a4a3e', (1, 3): '#647684',
    (1, 4): '#3a4755', (1, 5): '#5f6f7d', (1, 6): '#55636f', (1, 7): '#4e5c6b', (2, 0): '#2c3440', (2, 1): '#232a34',
    (2, 2): '#1c232d', (2, 3): '#242c38', (2, 4): '#1a2740', (2, 5): '#2a3a5a', (2, 6): '#4a5a2a', (2, 7): '#33401f',
    (3, 0): '#a48867', (3, 1): '#7a6048', (3, 2): '#b39258', (3, 3): '#483225', (3, 4): '#38271c', (3, 5): '#2a2a2c',
    (3, 6): '#55585c', (3, 7): '#8a7f6c', (4, 0): '#91b3cc', (4, 1): '#5c82a2', (4, 2): '#d07a3a', (4, 3): '#8a4a26',
    (4, 4): '#b0a48c', (4, 5): '#6e1f22', (4, 6): '#8e2a2c', (4, 7): '#2a333f', (5, 0): '#586a66', (5, 1): '#4c5f5e',
    (5, 2): '#665a52', (5, 3): '#6f6a60', (5, 4): '#3c4856', (5, 5): '#566470', (5, 6): '#627280', (5, 7): '#39434f',
}


def cell_rgb(cell):
    h = _HEX.get(cell, '#55636f').lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], float) / 255.0


def auv(cell, u=0.5, v=0.5):
    """Hucre ici (u,v) 0..1 -> atlas UV (v=1 hucre ustu, daha acik)."""
    r, c = cell
    u = MARGIN + (1 - 2 * MARGIN) * min(max(u, 0.0), 1.0)
    v = MARGIN + (1 - 2 * MARGIN) * min(max(v, 0.0), 1.0)
    return ((c + u) / NCELL, 1.0 - (r + 1.0 - v) / NCELL)


def norm(v):
    v = np.asarray(v, float); l = np.linalg.norm(v)
    return v / l if l > 1e-12 else v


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


class WMesh:
    """Ucgen listesi; her kose (konum, uv, normal, renk)."""

    def __init__(self, name='bay'):
        self.name = name
        self.p = []    # (3,3) konum
        self.uv = []   # (3,2)
        self.n = []    # (3,3)
        self.c = []    # (3,3) renk (vc modu icin)

    def tri(self, p0, p1, p2, uv0, uv1, uv2, col=None, nrm=None):
        p0 = np.asarray(p0, float); p1 = np.asarray(p1, float); p2 = np.asarray(p2, float)
        nn = np.cross(p1 - p0, p2 - p0)
        if np.linalg.norm(nn) < 1e-12:
            return
        nn = norm(nn) if nrm is None else np.asarray(nrm, float)
        self.p.append((p0, p1, p2)); self.uv.append((uv0, uv1, uv2)); self.n.append((nn, nn, nn))
        self.c.append(col if col is not None else ((0.8, 0.8, 0.8),) * 3)

    def quad(self, p0, p1, p2, p3, cell, uvs=None, cell2=None, cols=None, nrm=None, u_rep=1.0):
        """p0..p3 disaridan bakinca CCW. uvs: 4 hucre-ici (u,v); yoksa (0,0),(u_rep,0),(u_rep,1),(0,1)."""
        if uvs is None:
            uvs = [(0, 0), (u_rep, 0), (u_rep, 1), (0, 1)]
        q = [auv(cell, *uvs[i]) for i in range(4)]
        q2 = [auv(cell2, *uvs[i]) for i in range(4)] if cell2 is not None else q
        if cols is None:
            base = cell_rgb(cell)
            cols = [base * (0.80 + 0.20 * uvs[i][1]) for i in range(4)]
        P = [np.asarray(p, float) for p in (p0, p1, p2, p3)]
        self.tri(P[0], P[1], P[2], q[0], q[1], q[2], col=(cols[0], cols[1], cols[2]), nrm=nrm)
        self.tri(P[0], P[2], P[3], q2[0], q2[2], q2[3], col=(cols[0], cols[2], cols[3]), nrm=nrm)

    def poly(self, pts, cell, uvs=None, cols=None, flip=False):
        """Disbukey/icbukey poligon (fan) CCW; uvs: nokta basina (u,v)."""
        P = [np.asarray(p, float) for p in pts]
        n = len(P)
        if uvs is None:
            xs = [p[0] for p in P]; ys = [p[1] for p in P]
            x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
            uvs = [((p[0] - x0) / max(1e-9, x1 - x0), (p[1] - y0) / max(1e-9, y1 - y0)) for p in P]
        q = [auv(cell, *uvs[i]) for i in range(n)]
        if cols is None:
            base = cell_rgb(cell)
            cols = [base * (0.80 + 0.20 * uvs[i][1]) for i in range(n)]
        for i in range(1, n - 1):
            a, b, c = (P[0], P[i], P[i + 1]) if not flip else (P[0], P[i + 1], P[i])
            ia, ib, ic = (0, i, i + 1) if not flip else (0, i + 1, i)
            self.tri(a, b, c, q[ia], q[ib], q[ic], col=(cols[ia], cols[ib], cols[ic]))

    def transform(self, M):
        R = M[:3, :3]; t = M[:3, 3]
        self.p = [tuple(R @ p + t for p in tri) for tri in self.p]
        self.n = [tuple(R @ n for n in tri) for tri in self.n]

    def count(self):
        return len(self.p)

    def bounds(self):
        a = np.array(self.p, float).reshape(-1, 3)
        return a.min(0), a.max(0)

    def save(self, path, mtl='wall_bay.mtl', usemtl='wall', vc=False, header='', title='Hexwrath Duvar 2.0 - prosedurel duvar bolmesi (docs/art/geometry/wallgen)'):
        """Tekillestirilmis OBJ (v/vt/vn paylasimli). vc=True: 'v x y z r g b' (Blender; Unity OBJ vertex color okumaz)."""
        vmap = {}; tmap = {}; nmap = {}
        vs = []; ts = []; ns = []; faces = []
        def idx(mp, arr, key, val):
            k = mp.get(key)
            if k is None:
                k = len(arr) + 1; mp[key] = k; arr.append(val)
            return k
        for ti in range(len(self.p)):
            f = []
            for j in range(3):
                p = self.p[ti][j]; uv = self.uv[ti][j]; nn = self.n[ti][j]; cc = self.c[ti][j]
                vi = idx(vmap, vs, (round(p[0], 4), round(p[1], 4), round(p[2], 4)), (p, cc))
                tix = idx(tmap, ts, (round(uv[0], 5), round(uv[1], 5)), uv)
                ni = idx(nmap, ns, (round(nn[0], 3), round(nn[1], 3), round(nn[2], 3)), nn)
                f.append('%d/%d/%d' % (vi, tix, ni))
            faces.append('f ' + ' '.join(f))
        with open(path, 'w') as fh:
            fh.write('# ' + title + '\n')
            if header:
                fh.write('# ' + header.replace('\n', ' ') + '\n')
            fh.write('mtllib %s\no %s\n' % (mtl, self.name))
            if vc:
                for p, cc in vs:
                    fh.write('v %.4f %.4f %.4f %.4f %.4f %.4f\n' % (p[0], p[1], p[2], cc[0], cc[1], cc[2]))
            else:
                for p, cc in vs:
                    fh.write('v %.4f %.4f %.4f\n' % (p[0], p[1], p[2]))
            for uv in ts:
                fh.write('vt %.5f %.5f\n' % (uv[0], uv[1]))
            for nn in ns:
                fh.write('vn %.4f %.4f %.4f\n' % (nn[0], nn[1], nn[2]))
            fh.write('usemtl %s\n' % usemtl)
            fh.write('\n'.join(faces) + '\n')
        return len(vs), len(ts), len(faces)
