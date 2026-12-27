import * as THREE from 'three';
import type RAPIER_NS from '@dimforge/rapier3d-compat';
import type { FloorTheme } from './rooms';

export interface ThrowableProp {
  id: number;
  mesh: THREE.Mesh;
  body: RAPIER_NS.RigidBody;
  colliderHandle: number;
  radius: number;
  thrownTimer: number;
  held: boolean;
  kind: 'stone' | 'rune';
  homePos: THREE.Vector3;
}

export interface GateController {
  group: THREE.Group;
  isOpen: boolean;
  openRatio: number;
  setOpen: (open: boolean, instant?: boolean) => void;
  setColor: (color: number) => void;
  update: (dt: number, elapsed: number) => void;
}

export interface ArenaContext {
  group: THREE.Group;
  halfSize: number;
  wallHeight: number;
  throwables: ThrowableProp[];
  wallHandles: Set<number>;
  pillarPositions: THREE.Vector2[];
  brazierLights: THREE.PointLight[];
  spawnThrowable: (pos: THREE.Vector3, kind?: 'stone' | 'rune') => ThrowableProp;
  applyTheme: (theme: FloorTheme, fogMult?: number) => void;
  gate: GateController;
  update: (dt: number, elapsed: number) => void;
  resetThrowables: () => void;
  theme: FloorTheme | null;
}

// ─────────────────────────── PROSEDÜREL BOYA YARDIMCILARI ───────────────────────────

function makeRng(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function roundRectPath(ctx: CanvasRenderingContext2D, x: number, y: number, w: number, h: number, r: number): void {
  const rr = Math.max(0, Math.min(r, w * 0.5, h * 0.5));
  ctx.beginPath();
  ctx.moveTo(x + rr, y);
  ctx.lineTo(x + w - rr, y);
  ctx.quadraticCurveTo(x + w, y, x + w, y + rr);
  ctx.lineTo(x + w, y + h - rr);
  ctx.quadraticCurveTo(x + w, y + h, x + w - rr, y + h);
  ctx.lineTo(x + rr, y + h);
  ctx.quadraticCurveTo(x, y + h, x, y + h - rr);
  ctx.lineTo(x, y + rr);
  ctx.quadraticCurveTo(x, y, x + rr, y);
  ctx.closePath();
}

/**
 * "Karanlık Stilize" taş dokusu: gerçekçi çamur değil, el boyaması hissi.
 * Her taşta üst-sol ışık / alt-sağ gölge gradyanı, keskin fırça kenarları,
 * kırık köşeler, çatlaklar, is/pas lekeleri ve kısa fırça darbeleri.
 */
function paintStoneCanvas(baseHex: string, mortarHex: string, tiles: number, seed: number, accentHex?: string): HTMLCanvasElement {
  const size = 256;
  const rnd = makeRng(seed);
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d')!;

  ctx.fillStyle = mortarHex;
  ctx.fillRect(0, 0, size, size);
  // Harç içinde kum dokusu
  for (let i = 0; i < 150; i++) {
    ctx.fillStyle = rnd() > 0.5 ? 'rgba(255,232,204,0.05)' : 'rgba(0,0,0,0.2)';
    ctx.fillRect(rnd() * size, rnd() * size, 1 + rnd() * 2, 1 + rnd() * 1.4);
  }

  const cell = size / tiles;
  const base = new THREE.Color(baseHex);
  const hsl = { h: 0, s: 0, l: 0 };
  base.getHSL(hsl);
  const tmp = new THREE.Color();
  ctx.lineCap = 'round';

  for (let row = 0; row < tiles; row++) {
    const offset = row % 2 === 0 ? 0 : cell * 0.5;
    for (let col = -1; col <= tiles; col++) {
      const x = col * cell + offset;
      const y = row * cell;
      const padX = 2.0 + rnd() * 1.8;
      const padY = 2.0 + rnd() * 1.8;
      const jx = (rnd() - 0.5) * 2.6;
      const jy = (rnd() - 0.5) * 2.2;
      const rx = x + padX + jx;
      const ry = y + padY + jy;
      const rw = cell - padX * 2 - Math.abs(jx) * 0.5;
      const rh = cell - padY * 2 - Math.abs(jy) * 0.5;
      if (rw <= 5 || rh <= 5) continue;

      const dl = (rnd() - 0.5) * 0.11;
      const dh = (rnd() - 0.5) * 0.03;
      const ds = (rnd() - 0.5) * 0.14;
      tmp.setHSL((hsl.h + dh + 1) % 1, THREE.MathUtils.clamp(hsl.s + ds, 0, 1), THREE.MathUtils.clamp(hsl.l + dl, 0.03, 0.92));
      const rad = Math.min(rw, rh) * (0.07 + rnd() * 0.09);
      ctx.fillStyle = `#${tmp.getHexString()}`;
      roundRectPath(ctx, rx, ry, rw, rh, rad);
      ctx.fill();

      // Üst-sol ışık, alt-sağ gölge: el boyaması hacim hissi
      const g = ctx.createLinearGradient(rx, ry, rx + rw * 0.3, ry + rh);
      g.addColorStop(0, 'rgba(255,244,224,0.15)');
      g.addColorStop(0.4, 'rgba(255,244,224,0)');
      g.addColorStop(1, 'rgba(0,0,0,0.36)');
      ctx.fillStyle = g;
      roundRectPath(ctx, rx, ry, rw, rh, rad);
      ctx.fill();

      // Keskin fırça kenarları
      ctx.lineWidth = 1.5;
      ctx.strokeStyle = 'rgba(255,240,218,0.2)';
      ctx.beginPath();
      ctx.moveTo(rx + rad, ry + 1.2);
      ctx.lineTo(rx + rw - rad, ry + 1.2);
      ctx.stroke();
      ctx.beginPath();
      ctx.moveTo(rx + 1.2, ry + rad);
      ctx.lineTo(rx + 1.2, ry + rh - rad);
      ctx.stroke();
      ctx.strokeStyle = 'rgba(0,0,0,0.44)';
      ctx.beginPath();
      ctx.moveTo(rx + rad, ry + rh - 1.2);
      ctx.lineTo(rx + rw - rad, ry + rh - 1.2);
      ctx.stroke();
      ctx.beginPath();
      ctx.moveTo(rx + rw - 1.2, ry + rad);
      ctx.lineTo(rx + rw - 1.2, ry + rh - rad);
      ctx.stroke();

      // Kırık köşe
      if (rnd() < 0.32) {
        const rightSide = rnd() > 0.5;
        const bottomSide = rnd() > 0.5;
        const cx = rightSide ? rx + rw : rx;
        const cy = bottomSide ? ry + rh : ry;
        const cs = 4 + rnd() * 4;
        ctx.fillStyle = mortarHex;
        ctx.beginPath();
        ctx.moveTo(cx, cy);
        ctx.lineTo(cx + (rightSide ? -cs : cs), cy);
        ctx.lineTo(cx, cy + (bottomSide ? -cs : cs));
        ctx.closePath();
        ctx.fill();
      }

      // Çatlak
      if (rnd() < 0.3) {
        let px = rx + rw * (0.2 + rnd() * 0.6);
        let py = ry + rh * (0.05 + rnd() * 0.2);
        ctx.beginPath();
        ctx.moveTo(px, py);
        const segs = 2 + Math.floor(rnd() * 3);
        for (let s = 0; s < segs; s++) {
          px += (rnd() - 0.5) * rw * 0.45;
          py += rh * (0.16 + rnd() * 0.2);
          ctx.lineTo(px, py);
        }
        ctx.strokeStyle = 'rgba(0,0,0,0.5)';
        ctx.lineWidth = 1.1;
        ctx.stroke();
        ctx.strokeStyle = 'rgba(255,240,220,0.08)';
        ctx.lineWidth = 0.7;
        ctx.stroke();
      }
    }
  }

  // Yumuşak renk lekeleri (temaya özel: is, pas, don, boşluk)
  if (accentHex) {
    const acc = new THREE.Color(accentHex);
    const rgb = `${Math.round(acc.r * 255)},${Math.round(acc.g * 255)},${Math.round(acc.b * 255)}`;
    const blobs = 3 + Math.floor(rnd() * 3);
    for (let i = 0; i < blobs; i++) {
      const br = 22 + rnd() * 44;
      const bx = br + rnd() * (size - br * 2);
      const by = br + rnd() * (size - br * 2);
      const g = ctx.createRadialGradient(bx, by, 0, bx, by, br);
      g.addColorStop(0, `rgba(${rgb},${0.1 + rnd() * 0.08})`);
      g.addColorStop(1, `rgba(${rgb},0)`);
      ctx.fillStyle = g;
      ctx.fillRect(bx - br, by - br, br * 2, br * 2);
    }
  }
  for (let i = 0; i < 4; i++) {
    const br = 26 + rnd() * 40;
    const bx = br + rnd() * (size - br * 2);
    const by = br + rnd() * (size - br * 2);
    const g = ctx.createRadialGradient(bx, by, 0, bx, by, br);
    g.addColorStop(0, `rgba(0,0,0,${0.14 + rnd() * 0.1})`);
    g.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = g;
    ctx.fillRect(bx - br, by - br, br * 2, br * 2);
  }

  // Kısa fırça darbeleri (kenarlara taşmadan)
  for (let i = 0; i < 90; i++) {
    const bx = 22 + rnd() * (size - 44);
    const by = 22 + rnd() * (size - 44);
    const len = 6 + rnd() * 14;
    const ang = (rnd() - 0.5) * 0.5 + (rnd() > 0.75 ? Math.PI / 2 : 0);
    const light = rnd() > 0.45;
    ctx.strokeStyle = light ? `rgba(255,242,220,${0.03 + rnd() * 0.05})` : `rgba(0,0,0,${0.05 + rnd() * 0.08})`;
    ctx.lineWidth = 1.2 + rnd() * 2.2;
    ctx.beginPath();
    ctx.moveTo(bx, by);
    ctx.lineTo(bx + Math.cos(ang) * len, by + Math.sin(ang) * len);
    ctx.stroke();
  }
  return canvas;
}

const stoneCache = new Map<string, THREE.CanvasTexture>();

function getStoneTexture(key: string, baseHex: string, mortarHex: string, tiles: number, seed: number, accentHex?: string): THREE.CanvasTexture {
  const hit = stoneCache.get(key);
  if (hit) return hit;
  const tex = new THREE.CanvasTexture(paintStoneCanvas(baseHex, mortarHex, tiles, seed, accentHex));
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = 1;
  stoneCache.set(key, tex);
  return tex;
}

/** Paslı bronz / dövme demir dokusu: açık gri tonlarda üretilir, malzeme rengiyle çarpılır. */
function makeMetalTexture(): THREE.CanvasTexture {
  const size = 64;
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d')!;
  const rnd = makeRng(404);
  ctx.fillStyle = '#cfcac2';
  ctx.fillRect(0, 0, size, size);
  // Dikey dövme çizgileri
  for (let i = 0; i < 26; i++) {
    const x = rnd() * size;
    ctx.strokeStyle = rnd() > 0.5 ? `rgba(255,250,240,${0.05 + rnd() * 0.08})` : `rgba(0,0,0,${0.06 + rnd() * 0.1})`;
    ctx.lineWidth = 1 + rnd() * 2;
    ctx.beginPath();
    ctx.moveTo(x, 0);
    ctx.lineTo(x + (rnd() - 0.5) * 4, size);
    ctx.stroke();
  }
  // Yatay kaynak izi + perçinler
  ctx.fillStyle = 'rgba(0,0,0,0.16)';
  ctx.fillRect(0, size * 0.5 - 1.5, size, 3);
  for (let i = 0; i < 6; i++) {
    const x = 6 + i * 10.5;
    for (const y of [size * 0.5 - 7, size * 0.5 + 7]) {
      ctx.fillStyle = 'rgba(255,248,232,0.35)';
      ctx.beginPath();
      ctx.arc(x, y, 1.7, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = 'rgba(0,0,0,0.35)';
      ctx.beginPath();
      ctx.arc(x + 0.7, y + 0.7, 1.1, 0, Math.PI * 2);
      ctx.fill();
    }
  }
  const tex = new THREE.CanvasTexture(canvas);
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

let cachedGlowTex: THREE.CanvasTexture | null = null;
/** Yumuşak radyal parıltı: bloom olmadan yüksek kontrastlı rün ışığı için (additive sprite/plane). */
function getGlowTexture(): THREE.CanvasTexture {
  if (cachedGlowTex) return cachedGlowTex;
  const size = 128;
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d')!;
  const g = ctx.createRadialGradient(size / 2, size / 2, 0, size / 2, size / 2, size / 2);
  g.addColorStop(0, 'rgba(255,255,255,1)');
  g.addColorStop(0.22, 'rgba(255,255,255,0.55)');
  g.addColorStop(0.55, 'rgba(255,255,255,0.16)');
  g.addColorStop(1, 'rgba(255,255,255,0)');
  ctx.fillStyle = g;
  ctx.fillRect(0, 0, size, size);
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  cachedGlowTex = tex;
  return tex;
}

let cachedRuneStrip: THREE.CanvasTexture | null = null;
/** Yatay rün şeridi: beyaz glifler (malzeme rengiyle boyanır, additive kullanılır). */
function getRuneStripTexture(): THREE.CanvasTexture {
  if (cachedRuneStrip) return cachedRuneStrip;
  const w = 256;
  const h = 64;
  const canvas = document.createElement('canvas');
  canvas.width = w;
  canvas.height = h;
  const ctx = canvas.getContext('2d')!;
  const rnd = makeRng(91);
  ctx.lineCap = 'round';
  ctx.lineJoin = 'round';
  const glyphs = 6;
  const gw = w / glyphs;
  for (let i = 0; i < glyphs; i++) {
    const cx = i * gw + gw / 2;
    const cy = h / 2;
    const s = h * 0.3;
    ctx.strokeStyle = 'rgba(255,255,255,0.95)';
    ctx.shadowColor = 'rgba(255,255,255,0.9)';
    ctx.shadowBlur = 6;
    ctx.lineWidth = 3;
    const vx = cx + (rnd() - 0.5) * s * 0.3;
    ctx.beginPath();
    ctx.moveTo(vx, cy - s);
    ctx.lineTo(vx + (rnd() - 0.5) * s * 0.4, cy + s);
    ctx.stroke();
    const strokes = 3 + Math.floor(rnd() * 2);
    for (let k = 0; k < strokes; k++) {
      const y0 = cy - s + rnd() * s * 2;
      const dir = rnd() > 0.5 ? 1 : -1;
      ctx.beginPath();
      ctx.moveTo(vx, y0);
      ctx.lineTo(vx + dir * s * (0.5 + rnd() * 0.6), y0 + (rnd() - 0.5) * s * 0.8);
      ctx.stroke();
    }
    if (rnd() < 0.5) {
      ctx.beginPath();
      ctx.arc(cx + (rnd() - 0.5) * s * 0.4, cy + (rnd() > 0.5 ? -1 : 1) * s * 0.75, s * 0.28, 0, Math.PI * 2);
      ctx.stroke();
    }
  }
  const tex = new THREE.CanvasTexture(canvas);
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.ClampToEdgeWrapping;
  tex.colorSpace = THREE.SRGBColorSpace;
  cachedRuneStrip = tex;
  return tex;
}

let cachedSigil: THREE.CanvasTexture | null = null;
/** Tekil mühür glifi (zemindeki rün çemberi için). */
function getSigilTexture(): THREE.CanvasTexture {
  if (cachedSigil) return cachedSigil;
  const s = 96;
  const canvas = document.createElement('canvas');
  canvas.width = s;
  canvas.height = s;
  const ctx = canvas.getContext('2d')!;
  const rnd = makeRng(17);
  ctx.strokeStyle = 'rgba(255,255,255,0.95)';
  ctx.shadowColor = 'rgba(255,255,255,0.9)';
  ctx.shadowBlur = 5;
  ctx.lineWidth = 3;
  ctx.lineCap = 'round';
  ctx.beginPath();
  ctx.arc(s / 2, s / 2, s * 0.36, 0, Math.PI * 2);
  ctx.stroke();
  const pts: Array<[number, number]> = [];
  for (let i = 0; i < 4; i++) {
    const a = (i / 4) * Math.PI * 2 + rnd() * 0.5;
    pts.push([s / 2 + Math.cos(a) * s * 0.34, s / 2 + Math.sin(a) * s * 0.34]);
  }
  ctx.lineWidth = 2.4;
  for (let i = 0; i < 4; i++) {
    const a = pts[i];
    const b = pts[(i + 1 + (rnd() > 0.5 ? 0 : 1)) % 4];
    ctx.beginPath();
    ctx.moveTo(a[0], a[1]);
    ctx.lineTo(b[0], b[1]);
    ctx.stroke();
  }
  ctx.beginPath();
  ctx.arc(s / 2, s / 2, s * 0.1, 0, Math.PI * 2);
  ctx.stroke();
  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  cachedSigil = tex;
  return tex;
}

/** Temaya özel dekor: katın kimliğini uzaktan okunur kılan basit, hafif geometriler. */
function buildThemeDecor(theme: FloorTheme): THREE.Group {
  const g = new THREE.Group();
  const trimMat = new THREE.MeshStandardMaterial({ color: theme.trim, roughness: 0.5, metalness: 0.62 });
  const glowA = new THREE.MeshBasicMaterial({ color: theme.runeA, fog: false });
  const glowB = new THREE.MeshBasicMaterial({ color: theme.runeB, fog: false });
  const darkMat = new THREE.MeshStandardMaterial({ color: 0x1b1720, roughness: 0.8, metalness: 0.3 });
  const bannerMat = new THREE.MeshStandardMaterial({
    color: 0x2b1b16,
    roughness: 0.92,
    metalness: 0.04,
    emissive: theme.runeB,
    emissiveIntensity: 0.18,
  });
  const bannerSigilMat = new THREE.MeshBasicMaterial({
    map: getSigilTexture(),
    color: theme.runeA,
    transparent: true,
    opacity: 0.9,
    blending: THREE.AdditiveBlending,
    depthWrite: false,
    fog: false,
    side: THREE.DoubleSide,
  });

  if (theme.id === 'cathedral') {
    // Yan duvarlarda kül sütunları ve asılı sunak flamaları
    for (let i = 0; i < 4; i++) {
      const z = -9 + i * 6;
      for (const side of [-1, 1]) {
        const col = new THREE.Mesh(new THREE.BoxGeometry(0.8, 5.2, 0.8), trimMat);
        col.position.set(side * 13.9, 2.6, z);
        g.add(col);
        const cap = new THREE.Mesh(new THREE.BoxGeometry(1.15, 0.3, 1.15), trimMat);
        cap.position.set(side * 13.9, 5.3, z);
        g.add(cap);
        const flame = new THREE.Mesh(new THREE.OctahedronGeometry(0.28, 0), glowA);
        flame.position.set(side * 13.9, 5.85, z);
        g.add(flame);
        // Koyu kumaş flama + üstünde parlayan mühür (eskiden düz açık renk kutu gibi duruyordu)
        const banner = new THREE.Mesh(new THREE.BoxGeometry(0.06, 1.9, 0.85), bannerMat);
        banner.position.set(side * 14.25, 5.75, z + 0.9);
        g.add(banner);
        const bannerSigil = new THREE.Mesh(new THREE.PlaneGeometry(0.66, 0.66), bannerSigilMat);
        bannerSigil.position.set(side * 14.2, 5.9, z + 0.9);
        bannerSigil.rotation.y = -side * (Math.PI / 2);
        g.add(bannerSigil);
        const hem = new THREE.Mesh(new THREE.BoxGeometry(0.09, 0.12, 0.95), trimMat);
        hem.position.set(side * 14.25, 4.82, z + 0.9);
        g.add(hem);
      }
    }
  } else if (theme.id === 'crypt') {
    // Tavandan sarkan zincirler ve paslı kafesler
    for (let i = 0; i < 10; i++) {
      const x = (i % 5 - 2) * 5.2 + (i % 2 ? 1.3 : -1.1);
      const z = i < 5 ? -11.2 : 11.2;
      const len = 2.4 + (i % 3) * 0.9;
      const chain = new THREE.Mesh(new THREE.BoxGeometry(0.12, len, 0.12), trimMat);
      chain.position.set(x, 9.5 - len * 0.5, z);
      g.add(chain);
      const cage = new THREE.Mesh(new THREE.TorusGeometry(0.36, 0.07, 6, 10), trimMat);
      cage.position.set(x, 9.5 - len - 0.3, z);
      g.add(cage);
      const ember = new THREE.Mesh(new THREE.OctahedronGeometry(0.16, 0), i % 2 ? glowA : glowB);
      ember.position.set(x, 9.5 - len - 0.3, z);
      g.add(ember);
    }
  } else if (theme.id === 'belltower') {
    // Asılı dev çanlar ve buz sarkıtları
    for (let i = 0; i < 6; i++) {
      const x = (i % 3 - 1) * 8.2 + (i % 2 ? 1.4 : -0.6);
      const z = i < 3 ? -10.6 : 10.6;
      const bell = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.85, 1.25, 10), trimMat);
      bell.position.set(x, 7.6, z);
      g.add(bell);
      const clapper = new THREE.Mesh(new THREE.OctahedronGeometry(0.22, 0), glowA);
      clapper.position.set(x, 6.85, z);
      g.add(clapper);
      const rod = new THREE.Mesh(new THREE.BoxGeometry(0.1, 1.3, 0.1), darkMat);
      rod.position.set(x, 8.85, z);
      g.add(rod);
      for (let k = 0; k < 3; k++) {
        const ice = new THREE.Mesh(new THREE.ConeGeometry(0.13, 0.9 + k * 0.35, 5), glowB);
        ice.rotation.x = Math.PI;
        ice.position.set(x - 1.3 + k * 1.3, 9.1 - k * 0.2, z + 0.6);
        g.add(ice);
      }
    }
  } else {
    // Yüzen Kemik Köprüleri: kemik kemerleri ve boşluk kristalleri
    for (let i = 0; i < 6; i++) {
      const side = i % 2 === 0 ? -1 : 1;
      const z = -10 + Math.floor(i / 2) * 9.5;
      const arch = new THREE.Mesh(new THREE.TorusGeometry(2.1, 0.16, 6, 18, Math.PI), trimMat);
      arch.position.set(side * 13.4, 4.2, z);
      arch.rotation.y = Math.PI / 2;
      g.add(arch);
      const shard = new THREE.Mesh(new THREE.ConeGeometry(0.34, 2.2, 5), i % 2 ? glowB : glowA);
      shard.position.set(side * 13.6, 7.4, z + 1.5);
      shard.rotation.z = side * 0.4;
      g.add(shard);
    }
  }
  return g;
}

function createGate(initialColor: number, glowTex: THREE.Texture): GateController {
  const group = new THREE.Group();
  group.position.set(0, 0, -14.62);

  const frameMat = new THREE.MeshStandardMaterial({ color: 0x241f2a, roughness: 0.72, metalness: 0.32 });
  const postGeo = new THREE.BoxGeometry(1.05, 6.4, 1.35);
  for (const x of [-2.62, 2.62]) {
    const post = new THREE.Mesh(postGeo, frameMat);
    post.position.set(x, 3.2, 0);
    group.add(post);
    const cap = new THREE.Mesh(new THREE.BoxGeometry(1.35, 0.45, 1.6), frameMat);
    cap.position.set(x, 6.55, 0);
    group.add(cap);
  }
  const lintel = new THREE.Mesh(new THREE.BoxGeometry(6.6, 1.05, 1.6), frameMat);
  lintel.position.set(0, 6.95, 0);
  group.add(lintel);

  // Portal enerjisi
  const portalMat = new THREE.MeshBasicMaterial({
    color: initialColor,
    transparent: true,
    opacity: 0,
    side: THREE.DoubleSide,
    depthWrite: false,
    fog: false,
  });
  const portal = new THREE.Mesh(new THREE.PlaneGeometry(4.15, 6.4), portalMat);
  portal.position.set(0, 3.2, -0.5);
  group.add(portal);

  const ringMat = new THREE.MeshBasicMaterial({
    color: initialColor,
    transparent: true,
    opacity: 0,
    side: THREE.DoubleSide,
    depthWrite: false,
    fog: false,
  });
  const ringA = new THREE.Mesh(new THREE.RingGeometry(1.25, 1.42, 36), ringMat);
  ringA.position.set(0, 3.0, -0.35);
  group.add(ringA);
  const ringB = new THREE.Mesh(new THREE.RingGeometry(0.72, 0.8, 28), ringMat);
  ringB.position.set(0, 3.0, -0.3);
  group.add(ringB);

  // Kapı parıltısı (additive halo — bloom yok, ucuz)
  const haloMat = new THREE.SpriteMaterial({
    map: glowTex,
    color: initialColor,
    transparent: true,
    opacity: 0,
    blending: THREE.AdditiveBlending,
    depthWrite: false,
    fog: false,
  });
  const halo = new THREE.Sprite(haloMat);
  halo.position.set(0, 3.1, -0.2);
  halo.scale.set(4.4, 5.4, 1);
  group.add(halo);

  // Parmaklık: kapalıyken kapıyı kapatır, açılınca zemine gömülür
  const bars = new THREE.Group();
  const barMat = new THREE.MeshStandardMaterial({ color: 0x3b3444, roughness: 0.36, metalness: 0.82 });
  const tipMat = new THREE.MeshBasicMaterial({ color: initialColor, fog: false });
  const barGeo = new THREE.BoxGeometry(0.17, 6.0, 0.17);
  for (let i = 0; i < 7; i++) {
    const x = -1.8 + i * 0.6;
    const bar = new THREE.Mesh(barGeo, barMat);
    bar.position.set(x, 3.0, 0.18);
    bars.add(bar);
    const tip = new THREE.Mesh(new THREE.OctahedronGeometry(0.13, 0), tipMat);
    tip.position.set(x, 5.75, 0.18);
    bars.add(tip);
  }
  for (const y of [1.15, 4.6]) {
    const cross = new THREE.Mesh(new THREE.BoxGeometry(4.2, 0.16, 0.2), barMat);
    cross.position.set(0, y, 0.18);
    bars.add(cross);
  }
  group.add(bars);

  const light = new THREE.PointLight(initialColor, 0, 18, 1.6);
  light.position.set(0, 3.4, 1.2);
  group.add(light);

  let targetOpen = false;
  const gate: GateController = {
    group,
    isOpen: false,
    openRatio: 0,
    setOpen(open: boolean, instant = false) {
      gate.isOpen = open;
      targetOpen = open;
      if (instant) {
        gate.openRatio = open ? 1 : 0;
        gate.update(0, 0);
      }
    },
    setColor(color: number) {
      portalMat.color.setHex(color);
      ringMat.color.setHex(color);
      tipMat.color.setHex(color);
      light.color.setHex(color);
      haloMat.color.setHex(color);
    },
    update(dt: number, elapsed: number) {
      const target = targetOpen ? 1 : 0;
      if (gate.openRatio !== target) {
        const step = dt * 1.15;
        if (gate.openRatio < target) gate.openRatio = Math.min(target, gate.openRatio + step);
        else gate.openRatio = Math.max(target, gate.openRatio - step);
      }
      const r = gate.openRatio;
      bars.position.y = -r * 5.95;
      bars.visible = r < 0.985;
      const pulse = 0.82 + 0.18 * Math.sin(elapsed * 3.1);
      portalMat.opacity = r * 0.46 * pulse;
      ringMat.opacity = r * 0.75 * pulse;
      haloMat.opacity = r * 0.5 * pulse;
      ringA.rotation.z = elapsed * 0.6;
      ringB.rotation.z = -elapsed * 1.1;
      const s = 0.9 + r * 0.12 * pulse;
      ringA.scale.setScalar(s);
      ringB.scale.setScalar(s);
      light.intensity = r * 20 * pulse;
    },
  };
  return gate;
}

export function buildArena(
  scene: THREE.Scene,
  RAPIER: typeof RAPIER_NS,
  world: RAPIER_NS.World,
  initialTheme?: FloorTheme
): ArenaContext {
  const halfSize = 15;
  const wallHeight = 9.5;
  const group = new THREE.Group();
  const wallHandles = new Set<number>();
  const throwables: ThrowableProp[] = [];
  const brazierLights: THREE.PointLight[] = [];
  const glowTex = getGlowTexture();
  const runeStripTex = getRuneStripTexture();
  const sigilTex = getSigilTexture();
  const metalTex = makeMetalTexture();

  // Dark atmospheric stylized mood
  scene.background = new THREE.Color(0x0b0a10);
  scene.fog = new THREE.FogExp2(0x100e18, 0.032);

  // Lighting: cool moonlight key + subtle warm/violet rim
  const hemi = new THREE.HemisphereLight(0x6e7da6, 0x1a141c, 0.78);
  scene.add(hemi);

  const dir = new THREE.DirectionalLight(0xcdd6f5, 0.9);
  dir.position.set(10, 22, 8);
  scene.add(dir);

  // Textures (tema renkleriyle ilk dolgu; applyTheme önbellekten doğru dokuyu bağlar)
  const floorTex = getStoneTexture('init:floor', '#24222c', '#121018', 4, 11);
  floorTex.repeat.set(6, 6);
  const wallTex = getStoneTexture('init:wall', '#2c2833', '#15121c', 4, 23);
  wallTex.repeat.set(5, 2);
  const pillarTex = getStoneTexture('init:pillar', '#383340', '#191521', 3, 37);
  pillarTex.repeat.set(1, 3);
  const ceilTex = getStoneTexture('init:ceil', '#19161f', '#0a080d', 4, 51);
  ceilTex.repeat.set(5, 5);

  const floorMat = new THREE.MeshStandardMaterial({
    map: floorTex,
    roughness: 0.74,
    metalness: 0.16,
  });
  const wallMat = new THREE.MeshStandardMaterial({
    map: wallTex,
    roughness: 0.86,
    metalness: 0.12,
  });
  const pillarMat = new THREE.MeshStandardMaterial({
    map: pillarTex,
    roughness: 0.7,
    metalness: 0.24,
  });
  // Tavan ışıksız (basic) materyal: koyu taş tonu + sis; 4 nokta ışığıyla aydınlatmak mobilde pahalı
  const ceilMat = new THREE.MeshBasicMaterial({ map: ceilTex, color: 0xb9b2c0 });
  const bronzeMat = new THREE.MeshStandardMaterial({
    color: 0x6b5134,
    map: metalTex,
    roughness: 0.46,
    metalness: 0.72,
  });
  // Tavan kirişleri de ışıksız: tavana yakın 4 nokta ışıklı standart materyal SwiftShader/mobilde pahalı
  const ironMat = new THREE.MeshBasicMaterial({ color: 0x4a3c34, map: metalTex });

  // Floor
  const floorGeo = new THREE.BoxGeometry(halfSize * 2 + 2, 1, halfSize * 2 + 2);
  const floorMesh = new THREE.Mesh(floorGeo, floorMat);
  floorMesh.position.y = -0.5;
  group.add(floorMesh);

  const floorBody = world.createRigidBody(RAPIER.RigidBodyDesc.fixed().setTranslation(0, -0.5, 0));
  world.createCollider(RAPIER.ColliderDesc.cuboid(halfSize + 1, 0.5, halfSize + 1).setFriction(0.9), floorBody);

  // Ceiling (görsel): loş, ağır taş tavan + kirişler
  const ceilMesh = new THREE.Mesh(new THREE.PlaneGeometry(halfSize * 2 + 2, halfSize * 2 + 2), ceilMat);
  ceilMesh.rotation.x = Math.PI / 2;
  ceilMesh.position.y = wallHeight - 0.04;
  group.add(ceilMesh);
  for (let i = 0; i < 5; i++) {
    const beam = new THREE.Mesh(new THREE.BoxGeometry(halfSize * 2, 0.5, 0.62), ironMat);
    beam.position.set(0, wallHeight - 0.32, -12 + i * 6);
    group.add(beam);
  }

  // Invisible ceiling collider so nothing ever escapes upward
  const ceilBody = world.createRigidBody(RAPIER.RigidBodyDesc.fixed().setTranslation(0, wallHeight + 0.5, 0));
  world.createCollider(RAPIER.ColliderDesc.cuboid(halfSize + 1, 0.5, halfSize + 1).setRestitution(0.2), ceilBody);

  // Center ritual floor ring (visual anchor) + yumuşak ışık havuzu
  const ritualRingMat = new THREE.MeshBasicMaterial({ color: 0xff6429, transparent: true, opacity: 0.22, side: THREE.DoubleSide, fog: false });
  const ritualRing = new THREE.Mesh(new THREE.RingGeometry(3.2, 3.6, 36), ritualRingMat);
  ritualRing.rotation.x = -Math.PI / 2;
  ritualRing.position.y = 0.02;
  group.add(ritualRing);

  const outerRingMat = new THREE.MeshBasicMaterial({ color: 0x5ef2ff, transparent: true, opacity: 0.14, side: THREE.DoubleSide, fog: false });
  const outerRing = new THREE.Mesh(new THREE.RingGeometry(6.8, 7.05, 48), outerRingMat);
  outerRing.rotation.x = -Math.PI / 2;
  outerRing.position.y = 0.015;
  group.add(outerRing);

  const floorGlowMat = new THREE.MeshBasicMaterial({
    map: glowTex,
    color: 0xff6429,
    transparent: true,
    opacity: 0.36,
    blending: THREE.AdditiveBlending,
    depthWrite: false,
    fog: false,
  });
  // Küçük tutuldu: additive dolgu maliyeti mobilde tek ekran kaplamasın
  const floorGlow = new THREE.Mesh(new THREE.PlaneGeometry(8.4, 8.4), floorGlowMat);
  floorGlow.rotation.x = -Math.PI / 2;
  floorGlow.position.y = 0.03;
  group.add(floorGlow);

  // Zemin rün çemberi: 12 küçük mühür glifi (yüksek kontrastlı rün ışığı)
  const sigilGroup = new THREE.Group();
  sigilGroup.position.y = 0.045;
  const sigilMats: THREE.MeshBasicMaterial[] = [];
  const sigilGeo = new THREE.PlaneGeometry(0.62, 0.62);
  for (let i = 0; i < 12; i++) {
    const mat = new THREE.MeshBasicMaterial({
      map: sigilTex,
      color: i % 2 === 0 ? 0xff6429 : 0x5ef2ff,
      transparent: true,
      opacity: 0.85,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      fog: false,
      side: THREE.DoubleSide,
    });
    sigilMats.push(mat);
    const sig = new THREE.Mesh(sigilGeo, mat);
    const a = (i / 12) * Math.PI * 2;
    sig.position.set(Math.cos(a) * 3.42, 0, Math.sin(a) * 3.42);
    sig.rotation.x = -Math.PI / 2;
    sig.rotation.z = -a;
    sigilGroup.add(sig);
  }
  group.add(sigilGroup);

  // Walls (N, S, E, W)
  const wallThickness = 1.4;
  const wallDefs: Array<[number, number, number, number]> = [
    [0, -halfSize - wallThickness * 0.5, halfSize * 2 + wallThickness * 2, wallThickness],
    [0, halfSize + wallThickness * 0.5, halfSize * 2 + wallThickness * 2, wallThickness],
    [-halfSize - wallThickness * 0.5, 0, wallThickness, halfSize * 2],
    [halfSize + wallThickness * 0.5, 0, wallThickness, halfSize * 2],
  ];

  wallDefs.forEach(([x, z, w, d]) => {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, wallHeight, d), wallMat);
    mesh.position.set(x, wallHeight * 0.5, z);
    group.add(mesh);

    const body = world.createRigidBody(RAPIER.RigidBodyDesc.fixed().setTranslation(x, wallHeight * 0.5, z));
    const col = world.createCollider(
      RAPIER.ColliderDesc.cuboid(w * 0.5, wallHeight * 0.5, d * 0.5).setRestitution(0.35),
      body
    );
    wallHandles.add(col.handle);
  });

  // Duvar diplerinde bronz süpürgelik (mimari çerçeve)
  const skirtDefs: Array<[number, number, number, number]> = [
    [0, -halfSize + 0.2, halfSize * 2, 0.4],
    [0, halfSize - 0.2, halfSize * 2, 0.4],
    [-halfSize + 0.2, 0, 0.4, halfSize * 2],
    [halfSize - 0.2, 0, 0.4, halfSize * 2],
  ];
  skirtDefs.forEach(([x, z, w, d]) => {
    const skirt = new THREE.Mesh(new THREE.BoxGeometry(w, 0.75, d), bronzeMat);
    skirt.position.set(x, 0.375, z);
    group.add(skirt);
  });

  // Duvar üstlerinde parlayan rün frizi (additive şerit)
  const friezeMats: THREE.MeshBasicMaterial[] = [];
  const friezeGeo = new THREE.PlaneGeometry(halfSize * 2, 0.9);
  const friezeDefs: Array<{ x: number; z: number; ry: number; colorIdx: number }> = [
    { x: 0, z: -halfSize + 0.04, ry: 0, colorIdx: 0 },
    { x: 0, z: halfSize - 0.04, ry: Math.PI, colorIdx: 0 },
    { x: -halfSize + 0.04, z: 0, ry: Math.PI / 2, colorIdx: 1 },
    { x: halfSize - 0.04, z: 0, ry: -Math.PI / 2, colorIdx: 1 },
  ];
  for (const fd of friezeDefs) {
    const fTex = runeStripTex.clone();
    fTex.needsUpdate = true;
    fTex.wrapS = THREE.RepeatWrapping;
    fTex.repeat.set(9, 1);
    const mat = new THREE.MeshBasicMaterial({
      map: fTex,
      color: fd.colorIdx === 0 ? 0xff6429 : 0x5ef2ff,
      transparent: true,
      opacity: 0.8,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      fog: false,
      side: THREE.DoubleSide,
    });
    friezeMats.push(mat);
    const frieze = new THREE.Mesh(friezeGeo, mat);
    frieze.position.set(fd.x, 6.7, fd.z);
    frieze.rotation.y = fd.ry;
    group.add(frieze);
  }

  // Heavy bronze cornice trim along wall tops
  [-halfSize, halfSize].forEach((z) => {
    const trim = new THREE.Mesh(new THREE.BoxGeometry(halfSize * 2, 0.35, 0.4), bronzeMat);
    trim.position.set(0, wallHeight - 1.2, z);
    group.add(trim);
  });
  [-halfSize, halfSize].forEach((x) => {
    const trim = new THREE.Mesh(new THREE.BoxGeometry(0.4, 0.35, halfSize * 2), bronzeMat);
    trim.position.set(x, wallHeight - 1.2, 0);
    group.add(trim);
  });

  // Pillars (for slamming enemies into!)
  const pillarPositions = [
    new THREE.Vector2(-6.8, -6.8),
    new THREE.Vector2(6.8, -6.8),
    new THREE.Vector2(-6.8, 6.8),
    new THREE.Vector2(6.8, 6.8),
  ];
  const runeBandMats: THREE.MeshBasicMaterial[] = [];

  pillarPositions.forEach((p, idx) => {
    const pw = 1.65;
    const ph = wallHeight;
    const pillar = new THREE.Mesh(new THREE.BoxGeometry(pw, ph, pw), pillarMat);
    pillar.position.set(p.x, ph * 0.5, p.y);
    group.add(pillar);

    // Pedestal & capital
    const base = new THREE.Mesh(new THREE.BoxGeometry(pw + 0.42, 0.55, pw + 0.42), bronzeMat);
    base.position.set(p.x, 0.275, p.y);
    group.add(base);
    const capital = new THREE.Mesh(new THREE.BoxGeometry(pw + 0.5, 0.5, pw + 0.5), bronzeMat);
    capital.position.set(p.x, ph - 0.5, p.y);
    group.add(capital);

    // Parlayan rün bantları (koyu taş üzerinde yüksek kontrast)
    const runeColor = idx % 2 === 0 ? 0xff6429 : 0x5ef2ff;
    for (const bandY of [2.7, 6.3]) {
      const bandMat = new THREE.MeshBasicMaterial({
        map: runeStripTex,
        color: runeColor,
        transparent: true,
        opacity: 0.95,
        blending: THREE.AdditiveBlending,
        depthWrite: false,
        fog: false,
      });
      if (bandY === 2.7) runeBandMats.push(bandMat);
      else runeBandMats.push(bandMat);
      const band = new THREE.Mesh(new THREE.BoxGeometry(pw + 0.1, 0.52, pw + 0.1), bandMat);
      band.position.set(p.x, bandY, p.y);
      group.add(band);
    }

    const pBody = world.createRigidBody(RAPIER.RigidBodyDesc.fixed().setTranslation(p.x, ph * 0.5, p.y));
    const pCol = world.createCollider(
      RAPIER.ColliderDesc.cuboid(pw * 0.5, ph * 0.5, pw * 0.5).setRestitution(0.45),
      pBody
    );
    wallHandles.add(pCol.handle);
  });

  // Corner Braziers with glowing embers and point lights (light budget friendly: 4 lights)
  const corners: Array<[number, number, number]> = [
    [-11.8, -11.8, 0xff6429],
    [11.8, -11.8, 0x5ef2ff],
    [-11.8, 11.8, 0xa65eff],
    [11.8, 11.8, 0xff6429],
  ];
  const brazierOrbMats: THREE.MeshBasicMaterial[] = [];
  const brazierOrbs: THREE.Mesh[] = [];
  const brazierHalos: THREE.Sprite[] = [];
  const brazierPhases: number[] = [];

  corners.forEach(([x, z, color], i) => {
    const stand = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.56, 2.1, 8), bronzeMat);
    stand.position.set(x, 1.05, z);
    group.add(stand);
    const bowl = new THREE.Mesh(new THREE.CylinderGeometry(0.62, 0.36, 0.36, 8), bronzeMat);
    bowl.position.set(x, 2.2, z);
    group.add(bowl);

    const orbMat = new THREE.MeshBasicMaterial({ color, fog: false });
    brazierOrbMats.push(orbMat);
    const orb = new THREE.Mesh(new THREE.OctahedronGeometry(0.38, 1), orbMat);
    orb.position.set(x, 2.62, z);
    group.add(orb);
    brazierOrbs.push(orb);

    const haloMat = new THREE.SpriteMaterial({
      map: glowTex,
      color,
      transparent: true,
      opacity: 0.6,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
      fog: false,
    });
    const halo = new THREE.Sprite(haloMat);
    halo.position.set(x, 2.66, z);
    halo.scale.set(2.3, 2.3, 1);
    group.add(halo);
    brazierHalos.push(halo);
    brazierPhases.push(i * 1.7 + 0.4);

    const light = new THREE.PointLight(color, 18, 22, 1.4);
    light.position.set(x, 3.0, z);
    group.add(light);
    brazierLights.push(light);
  });

  // North gate (floor exit)
  const gate = createGate(initialTheme?.gateColor ?? 0xffb066, glowTex);
  group.add(gate.group);

  // Theme decor + drifting particles (tema başına farklı davranış: kor, kül, kar, boşluk zerreleri)
  let decor: THREE.Group | null = null;
  let decorThemeId = '';
  let particleMode: 'ember' | 'ash' | 'snow' | 'mote' = 'ash';
  const dustCount = 120;
  const dustPositions = new Float32Array(dustCount * 3);
  const dustSpeeds = new Float32Array(dustCount);
  for (let i = 0; i < dustCount; i++) {
    dustPositions[i * 3] = (Math.random() - 0.5) * 28;
    dustPositions[i * 3 + 1] = 0.3 + Math.random() * 8;
    dustPositions[i * 3 + 2] = (Math.random() - 0.5) * 28;
    dustSpeeds[i] = 0.25 + Math.random() * 0.65;
  }
  const dustGeo = new THREE.BufferGeometry();
  dustGeo.setAttribute('position', new THREE.BufferAttribute(dustPositions, 3));
  const dustMat = new THREE.PointsMaterial({
    color: 0xff6429,
    size: 0.11,
    transparent: true,
    opacity: 0.55,
    depthWrite: false,
  });
  const dust = new THREE.Points(dustGeo, dustMat);
  dust.frustumCulled = false;
  group.add(dust);

  let nextPropId = 1;
  const stonePropMat = new THREE.MeshStandardMaterial({
    color: 0x625a6b,
    roughness: 0.72,
    metalness: 0.18,
  });
  const runePropMat = new THREE.MeshStandardMaterial({
    color: 0x3b2c4d,
    emissive: 0xa65eff,
    emissiveIntensity: 0.85,
    roughness: 0.4,
    metalness: 0.5,
  });

  const spawnThrowable = (pos: THREE.Vector3, kind: 'stone' | 'rune' = 'stone'): ThrowableProp => {
    const radius = kind === 'rune' ? 0.46 : 0.44;
    const geo = kind === 'rune' ? new THREE.DodecahedronGeometry(radius, 0) : new THREE.BoxGeometry(radius * 1.65, radius * 1.45, radius * 1.65);
    const mesh = new THREE.Mesh(geo, kind === 'rune' ? runePropMat : stonePropMat);
    mesh.position.copy(pos);
    group.add(mesh);

    const body = world.createRigidBody(
      RAPIER.RigidBodyDesc.dynamic()
        .setTranslation(pos.x, pos.y, pos.z)
        .setLinearDamping(0.25)
        .setAngularDamping(0.35)
    );
    const col = world.createCollider(
      kind === 'rune'
        ? RAPIER.ColliderDesc.ball(radius).setDensity(2.2).setRestitution(0.45)
        : RAPIER.ColliderDesc.cuboid(radius * 0.82, radius * 0.72, radius * 0.82).setDensity(2.5).setRestitution(0.32),
      body
    );

    const prop: ThrowableProp = {
      id: nextPropId++,
      mesh,
      body,
      colliderHandle: col.handle,
      radius,
      thrownTimer: 0,
      held: false,
      kind,
      homePos: pos.clone(),
    };
    throwables.push(prop);
    return prop;
  };

  // Spawn 5 initial throwable arena props
  spawnThrowable(new THREE.Vector3(-3.8, 0.9, -4.5), 'stone');
  spawnThrowable(new THREE.Vector3(3.8, 0.9, -4.5), 'rune');
  spawnThrowable(new THREE.Vector3(0, 0.9, -8.5), 'stone');
  spawnThrowable(new THREE.Vector3(-9.5, 0.9, 1.5), 'rune');
  spawnThrowable(new THREE.Vector3(9.5, 0.9, 1.5), 'stone');

  const resetThrowables = () => {
    for (const prop of throwables) {
      prop.held = false;
      prop.thrownTimer = 0;
      prop.body.setTranslation({ x: prop.homePos.x, y: prop.homePos.y, z: prop.homePos.z }, true);
      prop.body.setRotation({ x: 0, y: 0, z: 0, w: 1 }, true);
      prop.body.setLinvel({ x: 0, y: 0, z: 0 }, true);
      prop.body.setAngvel({ x: 0, y: 0, z: 0 }, true);
      prop.mesh.position.copy(prop.homePos);
      prop.mesh.quaternion.identity();
    }
  };

  const applyTheme = (theme: FloorTheme, fogMult = 1) => {
    scene.background = new THREE.Color(theme.bg);
    if (scene.fog instanceof THREE.FogExp2) {
      scene.fog.color.setHex(theme.fog);
      scene.fog.density = theme.fogDensity * fogMult;
    }
    const dim = fogMult > 1 ? Math.max(0.78, 1 - (fogMult - 1) * 0.35) : 1;
    hemi.color.setHex(theme.hemiSky);
    hemi.groundColor.setHex(theme.hemiGround);
    hemi.intensity = theme.hemiIntensity * dim;
    dir.color.setHex(theme.dirColor);
    dir.intensity = theme.dirIntensity * dim;

    const runeAHex = `#${theme.runeA.toString(16).padStart(6, '0')}`;
    const runeBHex = `#${theme.runeB.toString(16).padStart(6, '0')}`;
    const ceilColor = new THREE.Color(theme.floorBase).multiplyScalar(0.42);
    const ceilMortar = new THREE.Color(theme.floorMortar).multiplyScalar(0.5);

    // Dokular tema başına önbellekte: oda geçişlerinde yeniden çizim (takılma) yok
    const newFloor = getStoneTexture(`${theme.id}:floor`, theme.floorBase, theme.floorMortar, 4, 11, runeAHex);
    newFloor.repeat.set(6, 6);
    const newWall = getStoneTexture(`${theme.id}:wall`, theme.wallBase, theme.wallMortar, 4, 23, runeBHex);
    newWall.repeat.set(5, 2);
    const newPillar = getStoneTexture(`${theme.id}:pillar`, theme.pillarBase, theme.pillarMortar, 3, 37, runeAHex);
    newPillar.repeat.set(1, 3);
    const newCeil = getStoneTexture(
      `${theme.id}:ceil`,
      `#${ceilColor.getHexString()}`,
      `#${ceilMortar.getHexString()}`,
      4,
      51
    );
    newCeil.repeat.set(5, 5);
    floorMat.map = newFloor;
    wallMat.map = newWall;
    pillarMat.map = newPillar;
    ceilMat.map = newCeil;
    floorMat.needsUpdate = true;
    wallMat.needsUpdate = true;
    pillarMat.needsUpdate = true;
    ceilMat.needsUpdate = true;

    bronzeMat.color.setHex(theme.trim);
    ritualRingMat.color.setHex(theme.ringA);
    outerRingMat.color.setHex(theme.ringB);
    floorGlowMat.color.setHex(theme.ringA);
    runeBandMats.forEach((m, i) => m.color.setHex(i % 2 === 0 ? theme.runeA : theme.runeB));
    friezeMats.forEach((m, i) => m.color.setHex(i % 2 === 0 ? theme.runeA : theme.runeB));
    sigilMats.forEach((m, i) => m.color.setHex(i % 2 === 0 ? theme.runeA : theme.runeB));
    brazierOrbMats.forEach((m, i) => m.color.setHex(theme.braziers[i % 4]));
    brazierHalos.forEach((s, i) => (s.material as THREE.SpriteMaterial).color.setHex(theme.braziers[i % 4]));
    brazierLights.forEach((l, i) => l.color.setHex(theme.braziers[i % 4]));
    gate.setColor(theme.gateColor);
    dustMat.color.setHex(theme.runeA);

    // Tema başına partikül davranışı: katedralde yükselen korlar, mahzende kül, kule'de kar, köprülerde boşluk zerreleri
    particleMode = theme.id === 'cathedral' ? 'ember' : theme.id === 'belltower' ? 'snow' : theme.id === 'bonebridges' ? 'mote' : 'ash';
    dustMat.size = particleMode === 'ember' ? 0.13 : particleMode === 'snow' ? 0.085 : particleMode === 'mote' ? 0.12 : 0.1;

    if (decor && decorThemeId !== theme.id) {
      group.remove(decor);
      decor.traverse((obj) => {
        const mesh = obj as THREE.Mesh;
        if (mesh.isMesh) {
          mesh.geometry.dispose();
          const mat = mesh.material;
          if (Array.isArray(mat)) mat.forEach((m) => m.dispose());
          else mat.dispose();
        }
      });
      decor = null;
    }
    if (!decor) {
      decor = buildThemeDecor(theme);
      decorThemeId = theme.id;
      group.add(decor);
    }
    context.theme = theme;
  };

  const update = (dt: number, elapsed: number) => {
    gate.update(dt, elapsed);
    // Rün ışığı nabzı: frieze + zemin mührü + ışık havuzu
    for (let i = 0; i < friezeMats.length; i++) {
      friezeMats[i].opacity = 0.72 + 0.16 * Math.sin(elapsed * 1.5 + i * 1.3);
    }
    sigilGroup.rotation.y = elapsed * 0.08;
    const sigPulse = 0.72 + 0.22 * Math.sin(elapsed * 2.3);
    for (let i = 0; i < sigilMats.length; i++) {
      sigilMats[i].opacity = sigPulse * (i % 2 === 0 ? 1 : 0.82);
    }
    floorGlowMat.opacity = 0.3 + 0.1 * Math.sin(elapsed * 1.9);
    // Brazier alevi titremesi
    for (let i = 0; i < brazierLights.length; i++) {
      const ph = brazierPhases[i];
      const flick = 0.86 + 0.11 * Math.sin(elapsed * 5.3 + ph) * Math.sin(elapsed * 2.1 + ph * 0.6) + 0.05 * Math.sin(elapsed * 13.1 + ph);
      brazierLights[i].intensity = 18 * flick;
      brazierOrbs[i].scale.setScalar(1 + 0.07 * Math.sin(elapsed * 4.7 + ph));
      (brazierHalos[i].material as THREE.SpriteMaterial).opacity = 0.62 * flick;
    }
    // Dust drift (tema davranışına göre)
    const pos = dustGeo.getAttribute('position') as THREE.BufferAttribute;
    for (let i = 0; i < dustCount; i++) {
      let x = pos.getX(i);
      let y = pos.getY(i);
      let z = pos.getZ(i);
      const sp = dustSpeeds[i];
      if (particleMode === 'ember') {
        y += sp * 1.7 * dt;
        x += Math.sin(elapsed * 1.3 + i) * dt * 0.55;
        if (y > 9.2) {
          y = 0.2;
          x = (Math.random() - 0.5) * 28;
          z = (Math.random() - 0.5) * 28;
        }
      } else if (particleMode === 'snow') {
        y -= sp * 0.95 * dt;
        x += (0.55 + Math.sin(elapsed * 0.8 + i * 0.7) * 0.6) * dt;
        if (x > 14) x -= 28;
        if (y < 0.15) {
          y = 9.0;
          x = (Math.random() - 0.5) * 28;
          z = (Math.random() - 0.5) * 28;
        }
      } else if (particleMode === 'mote') {
        y += Math.sin(elapsed * 0.9 + i * 0.5) * dt * 0.45;
        x += Math.sin(elapsed * 0.6 + i) * dt * 0.4;
        if (y < 0.4) y = 0.5;
        if (y > 8.8) y = 8.6;
      } else {
        y -= sp * dt;
        x += Math.sin(elapsed * 0.7 + i) * dt * 0.22;
        if (y < 0.15) y = 8.4 + Math.random() * 0.6;
      }
      pos.setXYZ(i, x, y, z);
    }
    pos.needsUpdate = true;
    dustMat.opacity = 0.42 + 0.14 * Math.sin(elapsed * 1.7);
  };

  scene.add(group);

  const context: ArenaContext = {
    group,
    halfSize,
    wallHeight,
    throwables,
    wallHandles,
    pillarPositions,
    brazierLights,
    spawnThrowable,
    applyTheme,
    gate,
    update,
    resetThrowables,
    theme: null,
  };

  if (initialTheme) {
    applyTheme(initialTheme);
  }

  return context;
}
