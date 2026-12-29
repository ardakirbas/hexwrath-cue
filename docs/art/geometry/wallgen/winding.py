#!/usr/bin/env python3
"""Disa bakan yuz normalleri: alt-mesh bazinda isin testi ile yonlendirme.

Sorun: prims.lathe (yukselen profil), prims.tube, statues._ring, _jag_top, _disc ve CCW tabanli
prism ice bakan ucgen uretiyordu; iki yuzlu onizleme bunu gizliyor, Unity _Cull:2 ile yuzler kaybolur.
Cozum: her prim cagrisi gecici bir WMesh'e uretilir, sonra `orient_out` her ucgenin merkezinden
kendi normali yonunde isin atip ayni alt-meshin diger ucgenleriyle kac kez kesistigini sayar:
  - cift (genelde 0) -> normal disa bakiyor
  - tek              -> normal ice bakiyor -> ters cevrilir
Acik yuzeylerde (duz levha vb.) isin hicbir seyle kesismez, bu durumda isaretli hacme (n . (c - merkez))
bakilir; o da sifirsa dokunulmaz.

Kullanim: `from winding import lathe, tube, prism, ring, jag_top, disc, lathe_at, orient_out, stats`
"""
import math
import numpy as np
from wmesh import WMesh
from prims import lathe as _L0, tube as _T0, prism as _P0, ellipsoid as _E0, box as _B0, _col
import statues as _st


def _tris(sub):
    P = np.asarray(sub.p, float)
    if len(P) == 0:
        return P
    return P


def _flip_mask(sub, mask):
    """mask True olan ucgenleri ters cevirir (ucgen ici, uv ve renk sirasi korunur)."""
    for ti in np.nonzero(mask)[0]:
        a, b, c = sub.p[ti]; ua, ub, uc = sub.uv[ti]; ca, cb, cc = sub.c[ti]
        sub.p[ti] = (a, c, b); sub.uv[ti] = (ua, uc, ub); sub.c[ti] = (ca, cc, cb)
        na, nb, nc = sub.n[ti]
        sub.n[ti] = (na, nc, nb)


def _components(sub):
    """Ayni vertex (4 hane) paylasan ucgenler = bir kabuk. Donus: (P, n, nn, comp, ncomp)."""
    P = np.asarray(sub.p, float); N = len(P)
    a = P[:, 0]; b = P[:, 1]; c = P[:, 2]
    n = np.cross(b - a, c - a); ln = np.linalg.norm(n, axis=1); ln[ln < 1e-12] = 1.0
    nn = n / ln[:, None]
    # vertex kimlikleri
    key = np.round(P.reshape(-1, 3), 4)
    _, inv = np.unique(key, axis=0, return_inverse=True)
    vid = inv.reshape(N, 3)
    par = list(range(int(vid.max()) + 1))
    def find(x):
        while par[x] != x:
            par[x] = par[par[x]]; x = par[x]
        return x
    for t in vid:
        ra, rb, rc = find(t[0]), find(t[1]), find(t[2])
        if rb != ra: par[rb] = ra
        if rc != ra: par[find(rc)] = ra
    roots = np.array([find(t[0]) for t in vid])
    _, comp = np.unique(roots, return_inverse=True)
    return P, n, nn, comp, int(comp.max()) + 1


def _parity(sub, eps=1e-4):
    """Her ucgen icin +normal yonunde isin; ayni kabuktaki diger ucgenlerle kesism sayisi (tek = ice bakiyor).
    Donus: bool dizi (True: ters). Kabugu olmayan/kesismeyen (acik yuzey) ucgenler None kalir -> isaretli hacim karari."""
    P, n, nn, comp, nc = _components(sub)
    N = len(P)
    a = P[:, 0]; b = P[:, 1]; c = P[:, 2]
    e1 = b - a; e2 = c - a
    par = np.zeros(N, bool); decided = np.zeros(N, bool)
    if N < 2:
        return par, decided
    order = [np.nonzero(comp == k)[0] for k in range(nc)]
    for idx in order:
        if len(idx) < 2:
            continue
        A, E1, E2, NN = a[idx], e1[idx], e2[idx], nn[idx]
        cen = (A + b[idx] + c[idx]) / 3.0
        O = cen + NN * eps
        M = len(idx)
        for ii in range(M):
            d = NN[ii]; oi = O[ii]
            h = np.cross(d[None, :], E2); det = (E1 * h).sum(1)
            ok = np.abs(det) > 1e-10
            inv = np.where(ok, 1.0 / np.where(ok, det, 1.0), 0.0)
            sv = oi[None, :] - A
            u = (sv * h).sum(1) * inv
            q = np.cross(sv, E1)
            v = (d[None, :] * q).sum(1) * inv
            t = (E2 * q).sum(1) * inv
            hit = ok & (u >= -1e-7) & (v >= -1e-7) & (u + v <= 1 + 1e-7) & (t > 1e-5)
            hit[ii] = False
            nh = int(hit.sum())
            par[idx[ii]] = (nh % 2) == 1
            decided[idx[ii]] = nh > 0      # 0 kesisim: duz levha/kapak -> karar yok
    return par, decided


def orient_out(sub, mode='auto', verbose=False):
    """Alt-meshi disa bakan hale getirir. Kabuk basina: isin kesismi tek -> ters cevir.
    Hic kesismeyen (duz levha/kapak) ucgenler: ayni alt-meshin isaretli hacmi (n.(c-merkez)) negatifse cevrilir."""
    if len(sub.p) == 0:
        return sub
    if mode == 'flip':
        _flip_mask(sub, np.ones(len(sub.p), bool)); return sub
    if mode == 'keep':
        return sub
    par, dec = _parity(sub)
    mask = par.copy()
    und = ~dec
    if und.any():
        # kesismeyen (acik yuzey/duz levha) ucgenler: alt-meshin sinir kutusu merkezinden disa bakan normal
        P = np.asarray(sub.p, float)
        flat = P.reshape(-1, 3); mid = (flat.min(0) + flat.max(0)) / 2.0
        n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); cen = P.mean(1)
        sgn = (n * (cen - mid)).sum(1)
        mask[und] = sgn[und] < 0
    if verbose:
        print('orient_out', len(sub.p), int(mask.sum()), 'cevrildi')
    _flip_mask(sub, mask)
    return sub


def stats(sub):
    """(ice bakan ucgen, toplam ucgen) — orient_out sonrasi 0 olmali."""
    par, _ = _parity(sub)
    return int(par.sum()), len(sub.p)


def _comp_flip_mask(sub):
    """Her kabuk (vertex paylasimli ucgen grubu) icin kendi merkezine gore isaretli hacim; negatifse ters cevir."""
    P = np.asarray(sub.p, float); N = len(P)
    key = np.round(P.reshape(-1, 3), 4)
    _, inv = np.unique(key, axis=0, return_inverse=True)
    vid = inv.reshape(N, 3)
    par = list(range(int(vid.max()) + 1))
    def find(x):
        while par[x] != x:
            par[x] = par[par[x]]; x = par[x]
        return x
    for t in vid:
        ra, rb, rc = find(int(t[0])), find(int(t[1])), find(int(t[2]))
        if rb != ra: par[rb] = ra
        if rc != ra: par[find(rc)] = ra
    roots = np.array([find(int(t[0])) for t in vid])
    _, comp = np.unique(roots, return_inverse=True)
    mask = np.zeros(N, bool)
    for k in range(int(comp.max()) + 1):
        idx = np.nonzero(comp == k)[0]
        Q = P[idx]; c = Q.reshape(-1, 3).mean(0)
        vol = float(((Q[:, 0] - c) * np.cross(Q[:, 1] - c, Q[:, 2] - c)).sum() / 6.0)
        if vol < 0:
            mask[idx] = True
    return mask


def _merge_into(dst, sub, flip=None):
    """sub'u dst'ye katar. flip None: kabuk basina isaretli hacim karari; True/False: zorla."""
    if flip is None:
        _flip_mask(sub, _comp_flip_mask(sub))
    elif flip:
        _flip_mask(sub, np.ones(len(sub.p), bool))
    for ti in range(len(sub.p)):
        a, b, c = sub.p[ti]; ua, ub, uc = sub.uv[ti]; ca, cb, cc = sub.c[ti]
        dst.tri(a, b, c, ua, ub, uc, col=(ca, cb, cc))


def _lathe_build(sub, profile, cx, cz, y0, kw):
    """prims.lathe + yon duzeltmesi.
    Olculen prims davranisi: yukselen profilde yan seritler ice bakar -> tumu cevrilir (kivrilmis profiller dahil
    tek yuzey tutarli kalir). Alcalan profilde yan seritler disa bakar; yalniz r=0 tepe konileri ice bakar -> onlar
    eksenden disa bakacak sekilde, kapaklar da halkanin konumuna gore (+y ustte, -y altta) cevrilir.
    inner=True: kase ici gibi ic yuzey -> alcalan profil de tumu cevrilir."""
    n = kw.get('n', 10)
    inner = kw.pop('inner', False)
    kw.pop('flip', None)        # prims.lathe flip bayragi yalnizca yan seritlere uygulaniyor, kapaklari ters birakiyordu
    _L0(sub, profile, cx, cz, y0, **kw)
    P = np.asarray(sub.p, float); N = len(P)
    if N == 0: return sub
    if inner or profile[-1][1] > profile[0][1]:
        _flip_mask(sub, np.ones(N, bool)); return sub
    tri = P.reshape(N, 3, 3)
    nrm = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); cen = tri.mean(1)
    m = np.zeros(N, bool)
    t = 0
    for k in range(len(profile) - 1):
        r0 = profile[k][0]; r1 = profile[k + 1][0]
        if r0 < 1e-6 and r1 < 1e-6: continue
        cnt = n if (r0 < 1e-6 or r1 < 1e-6) else 2 * n
        if r0 < 1e-6 or r1 < 1e-6:
            rad = cen[t:t + cnt][:, [0, 2]] - np.array([cx, cz])
            d = np.einsum('ij,ij->i', nrm[t:t + cnt][:, [0, 2]], rad)
            m[t:t + cnt] = d < 0
        t += cnt
    y_first = profile[0][1]; y_last = profile[-1][1]
    if kw.get('cap_top', True) and profile[-1][0] > 1e-6:
        want_y = 1.0 if y_last > y_first else -1.0
        m[t:t + n] = (nrm[t:t + n][:, 1] * want_y) < 0; t += n
    if kw.get('cap_bottom', True) and profile[0][0] > 1e-6:
        want_y = 1.0 if y_first > y_last else -1.0
        m[t:t + n] = (nrm[t:t + n][:, 1] * want_y) < 0; t += n
    if m.any(): _flip_mask(sub, m)
    return sub


# ---- sarmalayicilar (prims/statues imzalarini korur; yon her zaman disa) ----
def lathe(m, profile, cx, cz, y0=0.0, **kw):
    sub = WMesh('l'); _lathe_build(sub, profile, cx, cz, y0, kw); _merge_into(m, sub, False)


def tube(m, path, radii, **kw):
    # govde: prims her zaman ice bakar; kapaklar (bas/son) disa bakar -> ayir
    sub = WMesh('t'); _T0(sub, path, radii, **kw); _merge_into(m, sub)


def prism(m, rb, rt, **kw):
    sub = WMesh('p'); _P0(sub, rb, rt, **kw); _merge_into(m, sub)


def ring(m, c, R, r, cell=(0, 0), plane='xy', seg=12, sides=5):
    sub = WMesh('r'); _st._ring(sub, c, R, r, cell=cell, plane=plane, seg=seg, sides=sides); _merge_into(m, sub)


def jag_top(m, cx, cz, y, r, rng, cell, **kw):
    from props_v3 import _jag_top as _JT0   # tembel import (dongusel import olmasin)
    sub = WMesh('j'); _JT0(sub, cx, cz, y, r, rng, cell, **kw); _merge_into(m, sub)


def disc(m, c, r, cell, n=8, up=True, shade=1.0):
    from props_v3 import _disc as _D0
    sub = WMesh('d'); _D0(sub, c, r, cell, n=n, up=up, shade=shade); _merge_into(m, sub, False)   # props_v3._disc(up=True) asagi, up=False yukari bakar; kendi yonu zaten dogru


def ellipsoid(m, c, r, **kw):
    """prims.ellipsoid sarmalayicisi: prims flip=True ile alt kutup ucgenlerini ters uretiyor (her elipsoidde nu adet).
    Disbukey govde icin normal merkezden disa bakmali -> ters olanlar cevrilir."""
    sub = WMesh('e'); _E0(sub, c, r, **kw)
    P = np.asarray(sub.p, float).reshape(-1, 3, 3)
    n = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); cen = P.mean(1) - np.asarray(c, float)
    bad = np.einsum('ij,ij->i', n, cen) < 0
    if bad.any():
        _flip_mask(sub, bad)
    _merge_into(m, sub, False)


def lathe_at(m, profile, M, cx=0.0, cz=0.0, y0=0.0, **kw):
    """statues._lathe_at esdegeri; once disa yonlendir, sonra matrise tasi."""
    sub = WMesh('l'); _L0(sub, profile, cx, cz, y0, **kw); _flip_mask(sub, _comp_flip_mask(sub))
    _st._merge(m, _st._xf(sub, M))
