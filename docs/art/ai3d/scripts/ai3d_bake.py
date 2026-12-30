import sys, os, time, warnings
warnings.filterwarnings('ignore')
import numpy as np, trimesh, xatlas, fast_simplification as fs
from PIL import Image
from scipy import ndimage as ndi
sys.path.insert(0, '/tmp')
from render_mesh import load_glb, contact

BASE = '/workspace/hexwrath-web/docs/art/ai3d'

def decimate(mesh, target_faces):
    V = np.asarray(mesh.vertices, np.float32); F = np.asarray(mesh.faces, np.int32)
    if len(F) <= target_faces:
        return trimesh.Trimesh(vertices=V, faces=F, process=False)
    v, f = fs.simplify(V, F, target_reduction=1.0 - target_faces / len(F))
    return trimesh.Trimesh(vertices=v, faces=f, process=False)

def unwrap(mesh):
    V = np.asarray(mesh.vertices, np.float32); F = np.asarray(mesh.faces, np.uint32)
    atlas = xatlas.Atlas(); atlas.add_mesh(V, F); atlas.generate()
    vmapping, indices, uvs = atlas.get_mesh(0)
    Vn = V[vmapping]
    m = trimesh.Trimesh(vertices=Vn, faces=np.asarray(indices, np.int64), process=False)
    m.visual = trimesh.visual.TextureVisuals(uv=np.asarray(uvs, np.float32))
    return m

def bake(mesh, shade_fn, size=1024):
    """Rasterize mesh into UV space; shade_fn(pos3d, normal3d, face_idx) -> rgb array (N,3) 0..255."""
    uv = np.asarray(mesh.visual.uv, np.float64)
    V = np.asarray(mesh.vertices, np.float64)
    F = np.asarray(mesh.faces, np.int32)
    # per-face normals
    tri = V[F]; fn = np.cross(tri[:,1]-tri[:,0], tri[:,2]-tri[:,0])
    fl = np.linalg.norm(fn, axis=1); fl[fl == 0] = 1; fn = fn / fl[:, None]
    tex = np.zeros((size, size, 3), np.float32); filled = np.zeros((size, size), bool)
    t0 = time.time()
    for fi in range(len(F)):
        i0, i1, i2 = F[fi]
        u0, v0 = uv[i0, 0]*size, uv[i0, 1]*size
        u1, v1 = uv[i1, 0]*size, uv[i1, 1]*size
        u2, v2 = uv[i2, 0]*size, uv[i2, 1]*size
        minx = max(int(np.floor(min(u0, u1, u2))), 0); maxx = min(int(np.ceil(max(u0, u1, u2))), size-1)
        miny = max(int(np.floor(min(v0, v1, v2))), 0); maxy = min(int(np.ceil(max(v0, v1, v2))), size-1)
        if minx > maxx or miny > maxy: continue
        den = (v1-v2)*(u0-u2) + (u2-u1)*(v0-v2)
        if abs(den) < 1e-9: continue
        xs = np.arange(minx, maxx+1) + 0.5; ys = np.arange(miny, maxy+1) + 0.5
        X, Y = np.meshgrid(xs, ys)
        w0 = ((v1-v2)*(X-u2) + (u2-u1)*(Y-v2)) / den
        w1 = ((v2-v0)*(X-u2) + (u0-u2)*(Y-v2)) / den
        w2 = 1 - w0 - w1
        inside = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
        if not inside.any(): continue
        P = (w0[inside, None]*V[i0] + w1[inside, None]*V[i1] + w2[inside, None]*V[i2])
        col = shade_fn(P, fn[fi], fi)
        block = tex[miny:maxy+1, minx:maxx+1]
        block[inside] = col
        fb = filled[miny:maxy+1, minx:maxx+1]
        fb[inside] = True
    # dilate seams: fill empty texels with nearest filled color
    if (~filled).any() and filled.any():
        ind = ndi.distance_transform_edt(~filled, return_distances=False, return_indices=True)
        tex = tex[ind[0], ind[1]]
    print('  bake', size, 'filled %.1f%%' % (filled.mean()*100), 'in', round(time.time()-t0, 1), 's', flush=True)
    return np.clip(tex, 0, 255).astype(np.uint8)

# ---------- PALA ----------
def ref_info(path):
    a = np.asarray(Image.open(path).convert('RGB'), dtype=np.float32)
    bg = np.median(np.concatenate([a[:16].reshape(-1, 3), a[-16:].reshape(-1, 3), a[:, :16].reshape(-1, 3), a[:, -16:].reshape(-1, 3)]), axis=0)
    m = np.abs(a - bg).max(2) > 80
    m = ndi.binary_opening(m, iterations=2); m = ndi.binary_closing(m, iterations=4)
    lab, n = ndi.label(m)
    if n > 0:
        sizes = ndi.sum(m, lab, range(1, n + 1)); m = lab == (1 + int(np.argmax(sizes)))
    ys, xs = np.where(m)
    return a, m, (xs.min(), ys.min(), xs.max(), ys.max())

def process_pala():
    print('PALA', flush=True)
    raw = load_glb(f'{BASE}/raw/pala_shape_s10_o128.glb')
    m = decimate(raw, 8000)
    m = unwrap(m)
    print('  faces', len(m.faces), 'verts', len(m.vertices), flush=True)
    ref, mask, (x0, y0, x1, y1) = ref_info(f'{BASE}/refs/ref_pala.png')
    H, W = mask.shape
    # nearest-foreground indices so background samples don't bleed gray
    ind = ndi.distance_transform_edt(~mask, return_distances=False, return_indices=True)
    V = np.asarray(m.vertices, np.float64)
    mn, mx = V.min(0), V.max(0)
    def shade(P, n, fi):
        fx = (P[:, 0]-mn[0])/(mx[0]-mn[0])
        fy = (P[:, 1]-mn[1])/(mx[1]-mn[1])
        ix = np.clip((x0 + fx*(x1-x0)).astype(np.int32), 0, W-1)
        iy = np.clip((y1 - fy*(y1-y0)).astype(np.int32), 0, H-1)
        ix = ind[1][iy, ix]; iy = ind[0][iy, ix]
        col = ref[iy, ix].copy()
        # darken side-facing texels slightly to suggest forged thickness
        side = 1.0 - np.clip(np.abs(n[2]), 0, 1)
        col *= (1.0 - 0.28*side)
        return col
    tex = bake(m, shade, 1024)
    Image.fromarray(tex).save(f'{BASE}/pala_ai3d_albedo.png')
    mat = trimesh.visual.material.PBRMaterial(baseColorTexture=Image.fromarray(tex), metallicFactor=0.55, roughnessFactor=0.55)
    m.visual = trimesh.visual.TextureVisuals(uv=m.visual.uv, material=mat)
    m.export(f'{BASE}/pala_ai3d.glb')
    contact(m, f'{BASE}/preview/pala_ai3d.png', size=320, views=[(0, 0), (90, 0), (180, 0), (270, 0)], texture=tex, cols=4)
    return m, tex

# ---------- GAUNTLET ----------
def process_gauntlet():
    print('GAUNTLET', flush=True)
    raw = load_glb(f'{BASE}/raw/gauntlet_s12_o160.glb')
    m = decimate(raw, 12000)
    # curvature (cavity) from vertex neighbors
    V = np.asarray(m.vertices, np.float64); F = np.asarray(m.faces, np.int32)
    vn = m.vertex_normals
    # average neighbor position via edges
    edges = m.edges_unique
    acc = np.zeros_like(V); cnt = np.zeros(len(V))
    np.add.at(acc, edges[:, 0], V[edges[:, 1]]); np.add.at(acc, edges[:, 1], V[edges[:, 0]])
    np.add.at(cnt, edges[:, 0], 1); np.add.at(cnt, edges[:, 1], 1)
    cnt[cnt == 0] = 1
    avg = acc / cnt[:, None]
    cav = np.einsum('ij,ij->i', (avg - V) / np.maximum(np.linalg.norm(avg - V, axis=1, keepdims=True), 1e-9), vn)
    cav = np.clip(cav, -1, 1)
    # principal axis
    c = V.mean(0); Vc = V - c
    w, vec = np.linalg.eigh(Vc.T @ Vc)
    axis = vec[:, -1]
    if axis[1] < 0: axis = -axis   # point roughly upward (cuff likely top in mesh)
    t = (V - c) @ axis
    t = (t - t.min()) / max(t.max() - t.min(), 1e-9)
    m = unwrap(m)
    Vn = np.asarray(m.vertices, np.float64)
    tn = (Vn - c) @ axis
    tn = (tn - t.min()) / max(t.max() - t.min(), 1e-9)
    from scipy.spatial import cKDTree
    tree = cKDTree(V)
    def tn_from_pos(P):
        x = (P - c) @ axis
        return (x - t.min()) / max(t.max() - t.min(), 1e-9)
    def shade(P, n, fi):
        d, idx = tree.query(P)
        cv = cav[idx]; tt = tn_from_pos(P)
        # base dark forged steel
        steel_d = np.array([52, 55, 62], np.float64)
        steel_l = np.array([120, 124, 132], np.float64)
        brass = np.array([150, 112, 56], np.float64)
        leather = np.array([48, 36, 28], np.float64)
        edge = np.clip(-cv*1.6, 0, 1)   # convex = worn edge
        # smooth curvature so the decimated mesh does not bake into camo blotches
        cv_s = np.clip(cv, -0.25, 0.25)
        edge = np.clip(-cv_s*0.9, 0, 0.35)
        col = steel_d + (steel_l - steel_d) * (edge*0.45 + 0.05 + 0.10*tt)[:, None]
        # leather underlayer: back of the hand + inner cuff
        lm = np.clip((tt - 0.165)/0.02, 0, 1) * np.clip((0.43 - tt)/0.02, 0, 1)
        col = col*(1-lm[:, None]*0.92) + leather*lm[:, None]*0.92
        # articulated plate grooves (dark seams across the arm)
        gm = np.zeros(len(P))
        for gc in (0.205, 0.315, 0.425, 0.565, 0.735, 0.875):
            gm = np.maximum(gm, np.clip(1 - np.abs(tt - gc)/0.006, 0, 1))
        col *= (1 - 0.55*gm)[:, None]
        # crisp brass rings: knuckle, wrist, forearm and cuff rim
        bands = [(0.115, 0.014), (0.455, 0.016), (0.665, 0.012), (0.935, 0.022)]
        bm = np.zeros(len(P))
        for bc, bw in bands:
            bm = np.maximum(bm, np.clip((bw - np.abs(tt - bc)) / (bw*0.30), 0, 1))
        col = col*(1-bm[:, None]*0.92) + brass*bm[:, None]*0.92
        # gentle cavity AO (smoothed, never blotchy)
        ao = np.clip(1 - np.clip(cv_s, 0, 0.25)*1.2, 0.72, 1.0)
        col *= ao[:, None]
        # fine forged-steel grain + a few long scratches
        h = (np.sin(P[:, 0]*73.0 + P[:, 1]*31.0) * np.sin(P[:, 2]*47.0 + P[:, 0]*19.0))
        scr = np.clip(np.sin((P[:, 0]*0.8 + P[:, 1]*1.7) * 120.0) - 0.93, 0, 0.07) / 0.07
        col *= (0.97 + 0.05*h + 0.12*scr)[:, None]
        return np.clip(col, 0, 255)
    tex = bake(m, shade, 1024)
    Image.fromarray(tex).save(f'{BASE}/gauntlet_ai3d_albedo.png')
    mat = trimesh.visual.material.PBRMaterial(baseColorTexture=Image.fromarray(tex), metallicFactor=0.75, roughnessFactor=0.45)
    m.visual = trimesh.visual.TextureVisuals(uv=m.visual.uv, material=mat)
    m.export(f'{BASE}/gauntlet_ai3d.glb')
    contact(m, f'{BASE}/preview/gauntlet_ai3d.png', size=320, views=[(0, 0), (90, 0), (180, 0), (270, 0)], texture=tex, cols=4)
    return m, tex


# ---------- KNIGHT ----------
def process_knight():
    print('KNIGHT', flush=True)
    raw = load_glb(f'{BASE}/raw/skeleton_knight_s10_o128.glb')
    # Hunyuan çıktısında 2x2'lik düz taban plakası ayrı bileşen: yüksekliği olan bileşenleri tut
    comps = [c for c in raw.split(only_watertight=False) if (c.bounds[1][1]-c.bounds[0][1]) > 0.15]
    m = trimesh.util.concatenate(comps)
    m = decimate(m, 10000)
    m = unwrap(m)
    ref, mask, (x0, y0, x1, y1) = ref_info(f'{BASE}/refs/ref_skeleton_knight.png')
    H, W = mask.shape
    ind = ndi.distance_transform_edt(~mask, return_distances=False, return_indices=True)
    V = np.asarray(m.vertices, np.float64)
    mn, mx = V.min(0), V.max(0)
    def shade(P, n, fi):
        fx = (P[:, 0]-mn[0])/(mx[0]-mn[0])
        fy = (P[:, 1]-mn[1])/(mx[1]-mn[1])
        ix = np.clip((x0 + fx*(x1-x0)).astype(np.int32), 0, W-1)
        iy = np.clip((y1 - fy*(y1-y0)).astype(np.int32), 0, H-1)
        ix = ind[1][iy, ix]; iy = ind[0][iy, ix]
        col = ref[iy, ix].copy()
        side = 1.0 - np.clip(np.abs(n[2]), 0, 1)
        col *= (1.0 - 0.42*side)
        return col
    tex = bake(m, shade, 1024)
    Image.fromarray(tex).save(f'{BASE}/skeleton_knight_ai3d_albedo.png')
    mat = trimesh.visual.material.PBRMaterial(baseColorTexture=Image.fromarray(tex), metallicFactor=0.35, roughnessFactor=0.55)
    m.visual = trimesh.visual.TextureVisuals(uv=m.visual.uv, material=mat)
    m.export(f'{BASE}/skeleton_knight_ai3d.glb')
    contact(m, f'{BASE}/preview/skeleton_knight_ai3d.png', size=420, views=[(0, 0), (45, 0), (180, 0)], texture=tex, cols=3)
    return m, tex

if __name__ == '__main__':
    which = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if which in ('pala', 'all'): process_pala()
    if which in ('gauntlet', 'all'): process_gauntlet()
    if which in ('knight', 'all'): process_knight()
