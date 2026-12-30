import numpy as np, trimesh, warnings
warnings.filterwarnings('ignore')

def load_glb(path):
    m = trimesh.load(path, force='mesh')
    if isinstance(m, trimesh.Scene):
        m = m.dump(concatenate=True)
    return m

def view_matrix(yaw_deg=0, pitch_deg=0):
    """Return 3x3 rotation that maps model coords to view coords (camera looks along -Z, up +Y)."""
    yaw = np.radians(yaw_deg); pitch = np.radians(pitch_deg)
    Ry = np.array([[np.cos(yaw),0,np.sin(yaw)],[0,1,0],[-np.sin(yaw),0,np.cos(yaw)]])
    Rx = np.array([[1,0,0],[0,np.cos(pitch),-np.sin(pitch)],[0,np.sin(pitch),np.cos(pitch)]])
    return Rx @ Ry

def render(mesh, size=384, yaw=0, pitch=0, texture=None, bg=(24,22,26), light=(-0.35,0.6,0.72)):
    V = np.asarray(mesh.vertices, dtype=np.float64)
    F = np.asarray(mesh.faces, dtype=np.int32)
    R = view_matrix(yaw, pitch)
    P = V @ R.T
    # normalize to fit frame keeping aspect
    mn, mx = P.min(0), P.max(0)
    c = (mn + mx) / 2
    ext = max(mx[0]-mn[0], mx[1]-mn[1]) * 1.12
    scale = (size - 1) / ext
    sx = (P[:,0]-c[0]) * scale + size/2
    sy = size/2 - (P[:,1]-c[1]) * scale
    sz = P[:,2]
    img = np.zeros((size,size,3), dtype=np.float32); img[:] = bg
    zb = np.full((size,size), -1e9, dtype=np.float32)
    L = np.array(light, dtype=np.float64); L /= np.linalg.norm(L)
    tri = P[F]
    n = np.cross(tri[:,1]-tri[:,0], tri[:,2]-tri[:,0])
    nl = np.linalg.norm(n, axis=1); nl[nl==0] = 1; n = n / nl[:,None]
    # face normals in view space, flip toward camera (+Z)
    flip = n[:,2] < 0; n[flip] *= -1
    shade = np.clip(n @ L, 0.12, 1.0) * 0.85 + 0.15
    uv = None
    if texture is not None:
        vis = mesh.visual
        if hasattr(vis, 'uv') and vis.uv is not None:
            uv = np.asarray(vis.uv)
    for fi in range(len(F)):
        i0,i1,i2 = F[fi]
        x0,y0 = sx[i0],sy[i0]; x1,y1 = sx[i1],sy[i1]; x2,y2 = sx[i2],sy[i2]
        minx = max(int(np.floor(min(x0,x1,x2))), 0); maxx = min(int(np.ceil(max(x0,x1,x2))), size-1)
        miny = max(int(np.floor(min(y0,y1,y2))), 0); maxy = min(int(np.ceil(max(y0,y1,y2))), size-1)
        if minx > maxx or miny > maxy: continue
        den = (y1-y2)*(x0-x2) + (x2-x1)*(y0-y2)
        if abs(den) < 1e-9: continue
        xs = np.arange(minx, maxx+1); ys = np.arange(miny, maxy+1)
        X, Y = np.meshgrid(xs, ys)
        w0 = ((y1-y2)*(X-x2) + (x2-x1)*(Y-y2)) / den
        w1 = ((y2-y0)*(X-x2) + (x0-x2)*(Y-y2)) / den
        w2 = 1 - w0 - w1
        inside = (w0 >= -1e-4) & (w1 >= -1e-4) & (w2 >= -1e-4)
        if not inside.any(): continue
        Z = w0*sz[i0] + w1*sz[i1] + w2*sz[i2]
        sub = zb[miny:maxy+1, minx:maxx+1]
        upd = inside & (Z > sub)
        if not upd.any(): continue
        sub[upd] = Z[upd]
        if uv is not None and texture is not None:
            H,W = texture.shape[:2]
            u = w0*uv[i0,0] + w1*uv[i1,0] + w2*uv[i2,0]
            v = w0*uv[i0,1] + w1*uv[i1,1] + w2*uv[i2,1]
            px = np.clip((u[upd] % 1.0) * (W-1), 0, W-1).astype(np.int32)
            py = np.clip(((1-(v[upd] % 1.0)) * (H-1)), 0, H-1).astype(np.int32)
            col = texture[py, px, :3].astype(np.float32)
            if texture.shape[2] == 4:
                a = texture[py, px, 3:4].astype(np.float32)/255.0
                col = col * a + bg * (1-a)
            col = col * (0.45 + 0.55*shade[fi])
        else:
            col = np.array([170,170,175], dtype=np.float32) * shade[fi]
        block = img[miny:maxy+1, minx:maxx+1]
        block[upd] = np.clip(col, 0, 255)
    return np.clip(img, 0, 255).astype(np.uint8)

def contact(mesh, path, size=320, views=None, texture=None, cols=4):
    from PIL import Image
    if views is None: views = [(0,0),(90,0),(180,0),(270,0)]
    ims = [Image.fromarray(render(mesh, size, y, p, texture)) for y,p in views]
    rows = (len(ims)+cols-1)//cols
    sheet = Image.new('RGB', (size*cols, size*rows), (0,0,0))
    for i,im in enumerate(ims): sheet.paste(im, ((i%cols)*size, (i//cols)*size))
    sheet.save(path)
    return sheet
