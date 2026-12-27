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
  applyTheme: (theme: FloorTheme) => void;
  gate: GateController;
  update: (dt: number, elapsed: number) => void;
  resetThrowables: () => void;
  theme: FloorTheme | null;
}

function makeStoneTexture(baseHex: string, mortarHex: string, tiles = 6): THREE.CanvasTexture {
  const size = 256;
  const canvas = document.createElement('canvas');
  canvas.width = size;
  canvas.height = size;
  const ctx = canvas.getContext('2d')!;

  ctx.fillStyle = mortarHex;
  ctx.fillRect(0, 0, size, size);

  const cell = size / tiles;
  for (let y = 0; y < tiles; y++) {
    const offset = y % 2 === 0 ? 0 : cell * 0.5;
    for (let x = -1; x <= tiles; x++) {
      const shade = (Math.random() - 0.5) * 18;
      const col = new THREE.Color(baseHex);
      col.offsetHSL(0, 0, shade / 255);
      ctx.fillStyle = `#${col.getHexString()}`;
      ctx.fillRect(x * cell + offset + 2, y * cell + 2, cell - 4, cell - 4);
      // Subtle highlight bevel
      ctx.fillStyle = 'rgba(255,255,255,0.04)';
      ctx.fillRect(x * cell + offset + 2, y * cell + 2, cell - 4, 3);
      ctx.fillStyle = 'rgba(0,0,0,0.16)';
      ctx.fillRect(x * cell + offset + 2, y * cell + cell - 5, cell - 4, 3);
    }
  }

  // Stylized painterly grain
  for (let i = 0; i < 650; i++) {
    const gx = Math.random() * size;
    const gy = Math.random() * size;
    const gs = 1 + Math.random() * 2.4;
    ctx.fillStyle = Math.random() > 0.5 ? 'rgba(255,240,220,0.035)' : 'rgba(0,0,0,0.09)';
    ctx.fillRect(gx, gy, gs, gs);
  }

  const tex = new THREE.CanvasTexture(canvas);
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

/** Temaya özel dekor: katın kimliğini uzaktan okunur kılan basit, hafif geometriler. */
function buildThemeDecor(theme: FloorTheme): THREE.Group {
  const g = new THREE.Group();
  const trimMat = new THREE.MeshStandardMaterial({ color: theme.trim, roughness: 0.5, metalness: 0.62 });
  const glowA = new THREE.MeshBasicMaterial({ color: theme.runeA });
  const glowB = new THREE.MeshBasicMaterial({ color: theme.runeB });
  const darkMat = new THREE.MeshStandardMaterial({ color: 0x1b1720, roughness: 0.8, metalness: 0.3 });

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
        const banner = new THREE.Mesh(new THREE.BoxGeometry(0.06, 1.9, 0.85), glowB);
        banner.position.set(side * 14.25, 5.75, z + 0.9);
        g.add(banner);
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

function createGate(initialColor: number): GateController {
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
  });
  const ringA = new THREE.Mesh(new THREE.RingGeometry(1.25, 1.42, 36), ringMat);
  ringA.position.set(0, 3.0, -0.35);
  group.add(ringA);
  const ringB = new THREE.Mesh(new THREE.RingGeometry(0.72, 0.8, 28), ringMat);
  ringB.position.set(0, 3.0, -0.3);
  group.add(ringB);

  // Parmaklık: kapalıyken kapıyı kapatır, açılınca zemine gömülür
  const bars = new THREE.Group();
  const barMat = new THREE.MeshStandardMaterial({ color: 0x3b3444, roughness: 0.36, metalness: 0.82 });
  const tipMat = new THREE.MeshBasicMaterial({ color: initialColor });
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

  // Dark atmospheric stylized mood
  scene.background = new THREE.Color(0x0b0a10);
  scene.fog = new THREE.FogExp2(0x100e18, 0.032);

  // Lighting: cool moonlight key + subtle warm/violet rim
  const hemi = new THREE.HemisphereLight(0x6e7da6, 0x1a141c, 0.78);
  scene.add(hemi);

  const dir = new THREE.DirectionalLight(0xcdd6f5, 0.9);
  dir.position.set(10, 22, 8);
  scene.add(dir);

  // Textures
  const floorTex = makeStoneTexture('#24222c', '#121018', 4);
  floorTex.repeat.set(6, 6);
  const wallTex = makeStoneTexture('#2c2833', '#15121c', 4);
  wallTex.repeat.set(5, 2);
  const pillarTex = makeStoneTexture('#383340', '#191521', 3);
  pillarTex.repeat.set(1, 3);

  const floorMat = new THREE.MeshStandardMaterial({
    map: floorTex,
    roughness: 0.78,
    metalness: 0.14,
  });
  const wallMat = new THREE.MeshStandardMaterial({
    map: wallTex,
    roughness: 0.85,
    metalness: 0.1,
  });
  const pillarMat = new THREE.MeshStandardMaterial({
    map: pillarTex,
    roughness: 0.72,
    metalness: 0.22,
  });
  const bronzeMat = new THREE.MeshStandardMaterial({
    color: 0x6b5134,
    roughness: 0.45,
    metalness: 0.75,
  });

  // Floor
  const floorGeo = new THREE.BoxGeometry(halfSize * 2 + 2, 1, halfSize * 2 + 2);
  const floorMesh = new THREE.Mesh(floorGeo, floorMat);
  floorMesh.position.y = -0.5;
  group.add(floorMesh);

  const floorBody = world.createRigidBody(RAPIER.RigidBodyDesc.fixed().setTranslation(0, -0.5, 0));
  world.createCollider(RAPIER.ColliderDesc.cuboid(halfSize + 1, 0.5, halfSize + 1).setFriction(0.9), floorBody);

  // Invisible ceiling collider so nothing ever escapes upward
  const ceilBody = world.createRigidBody(RAPIER.RigidBodyDesc.fixed().setTranslation(0, wallHeight + 0.5, 0));
  world.createCollider(RAPIER.ColliderDesc.cuboid(halfSize + 1, 0.5, halfSize + 1).setRestitution(0.2), ceilBody);

  // Center ritual floor ring (visual anchor)
  const ritualRingMat = new THREE.MeshBasicMaterial({ color: 0xff6429, transparent: true, opacity: 0.22, side: THREE.DoubleSide });
  const ritualRing = new THREE.Mesh(new THREE.RingGeometry(3.2, 3.6, 36), ritualRingMat);
  ritualRing.rotation.x = -Math.PI / 2;
  ritualRing.position.y = 0.02;
  group.add(ritualRing);

  const outerRingMat = new THREE.MeshBasicMaterial({ color: 0x5ef2ff, transparent: true, opacity: 0.14, side: THREE.DoubleSide });
  const outerRing = new THREE.Mesh(new THREE.RingGeometry(6.8, 7.05, 48), outerRingMat);
  outerRing.rotation.x = -Math.PI / 2;
  outerRing.position.y = 0.015;
  group.add(outerRing);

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

  // Heavy bronze cornice trim along wall tops
  const trimMat = bronzeMat;
  [-halfSize, halfSize].forEach((z) => {
    const trim = new THREE.Mesh(new THREE.BoxGeometry(halfSize * 2, 0.35, 0.4), trimMat);
    trim.position.set(0, wallHeight - 1.2, z);
    group.add(trim);
  });
  [-halfSize, halfSize].forEach((x) => {
    const trim = new THREE.Mesh(new THREE.BoxGeometry(0.4, 0.35, halfSize * 2), trimMat);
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

    // Emissive rune band (contrasts dark stone!)
    const runeColor = idx % 2 === 0 ? 0xff6429 : 0x5ef2ff;
    const bandMat = new THREE.MeshBasicMaterial({ color: runeColor });
    runeBandMats.push(bandMat);
    const band = new THREE.Mesh(new THREE.BoxGeometry(pw + 0.08, 0.18, pw + 0.08), bandMat);
    band.position.set(p.x, 2.7, p.y);
    group.add(band);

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

  corners.forEach(([x, z, color]) => {
    const stand = new THREE.Mesh(new THREE.CylinderGeometry(0.42, 0.56, 2.1, 8), bronzeMat);
    stand.position.set(x, 1.05, z);
    group.add(stand);

    const orbMat = new THREE.MeshBasicMaterial({ color });
    brazierOrbMats.push(orbMat);
    const orb = new THREE.Mesh(new THREE.OctahedronGeometry(0.38, 1), orbMat);
    orb.position.set(x, 2.48, z);
    group.add(orb);

    const light = new THREE.PointLight(color, 18, 22, 1.4);
    light.position.set(x, 3.0, z);
    group.add(light);
    brazierLights.push(light);
  });

  // North gate (floor exit)
  const gate = createGate(initialTheme?.gateColor ?? 0xffb066);
  group.add(gate.group);

  // Theme decor + drifting dust
  let decor: THREE.Group | null = null;
  const dustCount = 170;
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

  const applyTheme = (theme: FloorTheme) => {
    scene.background = new THREE.Color(theme.bg);
    if (scene.fog instanceof THREE.FogExp2) {
      scene.fog.color.setHex(theme.fog);
      scene.fog.density = theme.fogDensity;
    }
    hemi.color.setHex(theme.hemiSky);
    hemi.groundColor.setHex(theme.hemiGround);
    hemi.intensity = theme.hemiIntensity;
    dir.color.setHex(theme.dirColor);
    dir.intensity = theme.dirIntensity;

    const newFloor = makeStoneTexture(theme.floorBase, theme.floorMortar, 4);
    newFloor.repeat.set(6, 6);
    const newWall = makeStoneTexture(theme.wallBase, theme.wallMortar, 4);
    newWall.repeat.set(5, 2);
    const newPillar = makeStoneTexture(theme.pillarBase, theme.pillarMortar, 3);
    newPillar.repeat.set(1, 3);
    floorMat.map?.dispose();
    wallMat.map?.dispose();
    pillarMat.map?.dispose();
    floorMat.map = newFloor;
    wallMat.map = newWall;
    pillarMat.map = newPillar;
    floorMat.needsUpdate = true;
    wallMat.needsUpdate = true;
    pillarMat.needsUpdate = true;

    bronzeMat.color.setHex(theme.trim);
    ritualRingMat.color.setHex(theme.ringA);
    outerRingMat.color.setHex(theme.ringB);
    runeBandMats.forEach((m, i) => m.color.setHex(i % 2 === 0 ? theme.runeA : theme.runeB));
    brazierOrbMats.forEach((m, i) => m.color.setHex(theme.braziers[i % 4]));
    brazierLights.forEach((l, i) => l.color.setHex(theme.braziers[i % 4]));
    gate.setColor(theme.gateColor);
    dustMat.color.setHex(theme.runeA);

    if (decor) {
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
    }
    decor = buildThemeDecor(theme);
    group.add(decor);
    context.theme = theme;
  };

  const update = (dt: number, elapsed: number) => {
    gate.update(dt, elapsed);
    // Dust drift
    const pos = dustGeo.getAttribute('position') as THREE.BufferAttribute;
    for (let i = 0; i < dustCount; i++) {
      let y = pos.getY(i) - dustSpeeds[i] * dt;
      if (y < 0.15) y = 8.4 + Math.random() * 0.6;
      pos.setY(i, y);
      const x = pos.getX(i) + Math.sin(elapsed * 0.7 + i) * dt * 0.22;
      pos.setX(i, x);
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
