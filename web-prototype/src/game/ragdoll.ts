import * as THREE from 'three';
import type RAPIER_NS from '@dimforge/rapier3d-compat';
// Ceset renkleri (kömür) ve bomber'ın sönmekte olan kor ışıltısı için paylaşılan renkler
const CORPSE_BASE_COLOR = new THREE.Color(0x18161e);
const CORPSE_CORE_COLOR = new THREE.Color(0x3a3540);
const BOMBER_EMBER_BASE_COLOR = new THREE.Color(0x4a1d10);
const BOMBER_EMBER_CORE_COLOR = new THREE.Color(0xff7a1a);
export type EnemyArchetype = 'runner' | 'brute' | 'caster' | 'bomber' | 'shielder' | 'warden' | 'colossus' | 'sovereign';
export type WardenPattern = 'none' | 'slam' | 'charge' | 'orb' | 'barrage' | 'summon';
/** Muhafız ve ondan büyük kat boss'ları (Asit Kolosu, Zaman Hükümdarı) aynı zırh/sahne kurallarını paylaşır. */
export function isBossArchetype(a: EnemyArchetype): boolean {
  return a === 'warden' || a === 'colossus' || a === 'sovereign';
}

interface LimbPart {
  body: RAPIER_NS.RigidBody;
  mesh: THREE.Mesh;
  colliderHandle: number;
  offsetY: number;
}

export interface ArmorPiece {
  id: string;
  nameTr: string;
  hp: number;
  maxHp: number;
  mesh: THREE.Mesh;
  broken: boolean;
}

export interface DebrisPiece {
  mesh: THREE.Mesh;
  vel: THREE.Vector3;
  angVel: THREE.Vector3;
  life: number;
  maxLife: number;
  resting: boolean;
}

export interface RagdollEnemy {
  id: number;
  archetype: EnemyArchetype;
  hp: number;
  maxHp: number;
  dead: boolean;
  deadTimer: number;
  stunTimer: number;
  attackCooldown: number;
  windupTimer: number;
  frostTimer: number;
  burnTimer: number;
  voidTimer: number;
  lightTimer: number;
  // TUR 5: 6 yeni özün izleri (mark) — stepSimulation'da azalır
  stoneTimer: number;
  shockTimer: number;
  windTimer: number;
  wetTimer: number;
  bleedTimer: number;
  acidTimer: number;
  boneTimer: number;
  timeTimer: number;
  slamCooldown: number;
  wallArm: number;
  wallSpeed: number;
  prevVel: THREE.Vector3;
  torso: LimbPart;
  head: LimbPart;
  leftArm: LimbPart;
  rightArm: LimbPart;
  leftLeg: LimbPart;
  rightLeg: LimbPart;
  parts: LimbPart[];
  allColliderHandles: Set<number>;
  baseMat: THREE.MeshStandardMaterial;
  armorMat: THREE.MeshStandardMaterial;
  coreMat: THREE.MeshBasicMaterial;
  plateMat: THREE.MeshStandardMaterial;
  hpBarBg: THREE.Mesh;
  hpBarFill: THREE.Mesh;
  shadowMesh: THREE.Mesh;
  scale: number;
  scene: THREE.Scene;
  // Muhafız (warden) alanları
  armor: ArmorPiece[];
  debris: DebrisPiece[];
  enraged: boolean;
  pattern: WardenPattern;
  patternTimer: number;
  chargeDir: THREE.Vector3;
  chargeHit: boolean;
  // Yeni arketipler: varsayılan çekirdek rengi, bakış yönü, kalkan ve bomba durumu
  accentHex: number;
  facing: THREE.Vector3;
  shieldMesh: THREE.Mesh | null;
  shieldHp: number;
  shieldMaxHp: number;
  shieldBroken: boolean;
  exploded: boolean;
  // Büyük boss davranışları
  summoned: boolean;
  blinkCooldown: number;
}

let nextEnemyId = 1;
const sharedShadowGeo = new THREE.CircleGeometry(0.9, 18);
const sharedShadowMat = new THREE.MeshBasicMaterial({
  color: 0x050408,
  transparent: true,
  opacity: 0.56,
  depthWrite: false,
});

export function createRagdollEnemy(
  scene: THREE.Scene,
  RAPIER: typeof RAPIER_NS,
  world: RAPIER_NS.World,
  pos: THREE.Vector3,
  archetype: EnemyArchetype,
  scaleMult = 1
): RagdollEnemy {
  const isWarden = archetype === 'warden';
  const isColossus = archetype === 'colossus';
  const isSovereign = archetype === 'sovereign';
  const isBoss = isBossArchetype(archetype);
  const isBrute = archetype === 'brute';
  const isCaster = archetype === 'caster';
  const isBomber = archetype === 'bomber';
  const isShielder = archetype === 'shielder';
  const s = isColossus
    ? 2.15 * Math.min(1.1, scaleMult)
    : isSovereign
      ? 2.0 * Math.min(1.1, scaleMult)
      : isWarden
        ? 1.72 * Math.min(1.12, scaleMult)
        : (isBrute ? 1.3 : isCaster ? 1.04 : isShielder ? 1.1 : isBomber ? 0.76 : 0.96) * Math.min(1.28, scaleMult);
  const density = isColossus ? 5.2 : isSovereign ? 3.8 : isWarden ? 4.2 : isBrute ? 3.2 : isCaster ? 1.4 : isShielder ? 2.6 : isBomber ? 1.7 : 1.7;

  const baseColor = isColossus
    ? 0x1f2a1c
    : isSovereign
      ? 0x2a2238
      : isWarden
    ? 0x2a2320
    : isBrute
      ? 0x382832
      : isCaster
        ? 0x261f38
        : isShielder
          ? 0x2e4254
          : isBomber
            ? 0x3a1a12
            : 0x2d293a;
  const armorColor = isColossus
    ? 0x3f5a2a
    : isSovereign
      ? 0x55467a
      : isWarden
    ? 0x5e4a2a
    : isBrute
      ? 0x6b4e38
      : isCaster
        ? 0x4b3b63
        : isShielder
          ? 0x50728c
          : isBomber
            ? 0x6b2c18
            : 0x454054;
  const accentColor = isColossus
    ? 0x8ef02c
    : isSovereign
      ? 0xe6b8ff
      : isWarden
    ? 0xffb347
    : isBrute
      ? 0xff5a26
      : isCaster
        ? 0xa65eff
        : isShielder
          ? 0xffd166
          : isBomber
            ? 0xff7a1a
            : 0x5ef2ff;

  const baseMat = new THREE.MeshStandardMaterial({
    color: baseColor,
    roughness: isWarden ? 0.5 : isBrute ? 0.42 : 0.62,
    metalness: isWarden ? 0.55 : isBrute ? 0.72 : 0.35,
  });
  const armorMat = new THREE.MeshStandardMaterial({
    color: armorColor,
    roughness: 0.38,
    metalness: 0.78,
  });
  if (isBomber) {
    // Bomba gövdesi: koyu, mat, çatlaklarından kor sızan bir kabuk
    baseMat.roughness = 0.7;
    baseMat.metalness = 0.25;
    baseMat.emissive = new THREE.Color(0x5a1c06);
    baseMat.emissiveIntensity = 0.55;
  }
  if (isShielder) {
    // Kalkan taşıyıcı: loş ortamda gövdesi okunsun diye hafif soğuk öz-ışık
    baseMat.emissive = new THREE.Color(0x16242f);
    baseMat.emissiveIntensity = 0.65;
    armorMat.emissive = new THREE.Color(0x25405a);
    armorMat.emissiveIntensity = 0.65;
  }
  const plateMat = new THREE.MeshStandardMaterial({
    color: isColossus ? 0x7a9a3a : isSovereign ? 0x9a7bd0 : isWarden ? 0xa07a3e : armorColor,
    roughness: isBoss ? 0.3 : 0.38,
    metalness: isBoss ? 0.88 : 0.78,
    emissive: isColossus ? 0x1a2a06 : isSovereign ? 0x22103a : isWarden ? 0x2a1a06 : 0x000000,
    emissiveIntensity: isBoss ? 0.55 : 0,
  });
  const coreMat = new THREE.MeshBasicMaterial({ color: accentColor });

  const makePart = (
    geom: THREE.BufferGeometry,
    mat: THREE.Material,
    colDesc: RAPIER_NS.ColliderDesc,
    worldPos: THREE.Vector3
  ): LimbPart => {
    const mesh = new THREE.Mesh(geom, mat);
    mesh.position.copy(worldPos);
    scene.add(mesh);

    const body = world.createRigidBody(
      RAPIER.RigidBodyDesc.dynamic()
        .setTranslation(worldPos.x, worldPos.y, worldPos.z)
        .setLinearDamping(0.85)
        .setAngularDamping(1.35)
    );
    const col = world.createCollider(
      colDesc.setDensity(density).setRestitution(0.22).setFriction(0.88),
      body
    );

    return { body, mesh, colliderHandle: col.handle, offsetY: worldPos.y - pos.y };
  };

  // Torso
  const tw = 0.62 * s;
  const th = 0.88 * s;
  const td = 0.38 * s;
  const torsoPos = pos.clone().add(new THREE.Vector3(0, 1.32 * s, 0));
  const torso = makePart(
    new THREE.BoxGeometry(tw, th, td),
    baseMat,
    RAPIER.ColliderDesc.cuboid(tw * 0.5, th * 0.5, td * 0.5),
    torsoPos
  );

  // Chest rune core
  const chestCore = new THREE.Mesh(new THREE.OctahedronGeometry(0.14 * s, 0), coreMat);
  chestCore.position.set(0, 0.08 * s, td * 0.52);
  torso.mesh.add(chestCore);

  // Pauldrons (bold silhouette!)
  const pauldronGeo = new THREE.BoxGeometry(0.28 * s, 0.22 * s, 0.36 * s);
  const leftPauldron = new THREE.Mesh(pauldronGeo, armorMat);
  leftPauldron.position.set(-(tw * 0.5 + 0.1 * s), th * 0.38, 0);
  torso.mesh.add(leftPauldron);
  const rightPauldron = new THREE.Mesh(pauldronGeo, armorMat);
  rightPauldron.position.set(tw * 0.5 + 0.1 * s, th * 0.38, 0);
  torso.mesh.add(rightPauldron);

  // Bomber: gövde dikenleri + büyük kor çekirdeği (patlamaya hazır görünüm)
  if (isBomber) {
    chestCore.scale.setScalar(1.7);
    const spikeGeo = new THREE.ConeGeometry(0.075 * s, 0.3 * s, 5);
    const spikes: Array<[number, number, number, number, number]> = [
      [0, th * 0.55, 0, 0, 0],
      [-tw * 0.55, th * 0.12, 0, 0, 1.35],
      [tw * 0.55, th * 0.12, 0, 0, -1.35],
      [0, 0.02 * s, td * 0.62, 1.45, 0],
      [0, -th * 0.3, -td * 0.62, -1.45, 0],
    ];
    for (const [x, y, z, rx, rz] of spikes) {
      const spike = new THREE.Mesh(spikeGeo, coreMat);
      spike.position.set(x, y, z);
      spike.rotation.set(rx, 0, rz);
      torso.mesh.add(spike);
    }
  }

  // Shielder: sol kolda büyük kalkan (sahne düzeyinde konumlanır, sync'te güncellenir)
  let shieldMesh: THREE.Mesh | null = null;
  let shieldMat: THREE.MeshStandardMaterial | null = null;
  let shieldBossMat: THREE.MeshStandardMaterial | null = null;
  if (isShielder) {
    shieldMat = new THREE.MeshStandardMaterial({
      color: 0x7fa8c6,
      roughness: 0.28,
      metalness: 0.72,
      emissive: 0x2f5878,
      emissiveIntensity: 0.8,
    });
    shieldBossMat = new THREE.MeshStandardMaterial({
      color: 0xffd166,
      roughness: 0.4,
      metalness: 0.4,
      emissive: 0xffb347,
      emissiveIntensity: 0.95,
    });
    const shieldRimMat = new THREE.MeshStandardMaterial({
      color: 0xe6c060,
      roughness: 0.35,
      metalness: 0.6,
      emissive: 0x6e4c12,
      emissiveIntensity: 0.7,
    });
    shieldMesh = new THREE.Mesh(new THREE.BoxGeometry(0.86 * s, 0.98 * s, 0.1 * s), shieldMat);
    const boss = new THREE.Mesh(new THREE.OctahedronGeometry(0.15 * s, 0), shieldBossMat);
    boss.position.set(0, 0.06 * s, 0.075 * s);
    shieldMesh.add(boss);
    const rim = new THREE.Mesh(new THREE.BoxGeometry(0.97 * s, 0.11 * s, 0.14 * s), shieldRimMat);
    rim.position.set(0, 0.47 * s, 0);
    shieldMesh.add(rim);
    const rim2 = rim.clone();
    rim2.position.y = -0.47 * s;
    shieldMesh.add(rim2);
    const sideRim = new THREE.Mesh(new THREE.BoxGeometry(0.09 * s, 0.98 * s, 0.13 * s), shieldRimMat);
    sideRim.position.set(0.4 * s, 0, 0);
    shieldMesh.add(sideRim);
    scene.add(shieldMesh);
  }

  // Head
  const hr = 0.25 * s;
  const headPos = torsoPos.clone().add(new THREE.Vector3(0, th * 0.5 + hr + 0.05 * s, 0));
  const head = makePart(
    new THREE.BoxGeometry(hr * 1.8, hr * 1.8, hr * 1.8),
    armorMat,
    RAPIER.ColliderDesc.ball(hr),
    headPos
  );

  // Glowing visor eye on head
  const eyeMesh = new THREE.Mesh(new THREE.BoxGeometry(hr * 1.32, hr * 0.34, 0.08 * s), coreMat);
  eyeMesh.position.set(0, 0.02 * s, hr * 0.92);
  head.mesh.add(eyeMesh);

  // Horns / Hood crown for unmistakable dark-fantasy silhouettes
  const hornGeo = new THREE.ConeGeometry(0.065 * s, (isColossus ? 0.72 : isSovereign ? 0.8 : isWarden ? 0.6 : isBrute ? 0.42 : isCaster ? 0.36 : 0.24) * s, 5);
  const hornL = new THREE.Mesh(hornGeo, isCaster ? coreMat : isBoss ? plateMat : armorMat);
  hornL.position.set(-hr * 0.72, hr * 0.92, 0);
  hornL.rotation.z = isBoss ? 0.55 : 0.35;
  head.mesh.add(hornL);
  const hornR = new THREE.Mesh(hornGeo, isCaster ? coreMat : isBoss ? plateMat : armorMat);
  hornR.position.set(hr * 0.72, hr * 0.92, 0);
  hornR.rotation.z = isBoss ? -0.55 : -0.35;
  head.mesh.add(hornR);

  // Arms
  const aw = 0.2 * s;
  const ah = 0.62 * s;
  const leftArmPos = torsoPos.clone().add(new THREE.Vector3(-(tw * 0.5 + aw * 0.72), 0.06 * s, 0));
  const rightArmPos = torsoPos.clone().add(new THREE.Vector3(tw * 0.5 + aw * 0.72, 0.06 * s, 0));
  const leftArm = makePart(
    new THREE.BoxGeometry(aw, ah, aw),
    baseMat,
    RAPIER.ColliderDesc.cuboid(aw * 0.5, ah * 0.5, aw * 0.5),
    leftArmPos
  );
  const rightArm = makePart(
    new THREE.BoxGeometry(aw, ah, aw),
    baseMat,
    RAPIER.ColliderDesc.cuboid(aw * 0.5, ah * 0.5, aw * 0.5),
    rightArmPos
  );

  // Legs
  const lw = 0.22 * s;
  const lh = 0.7 * s;
  const leftLegPos = torsoPos.clone().add(new THREE.Vector3(-tw * 0.26, -(th * 0.5 + lh * 0.52), 0));
  const rightLegPos = torsoPos.clone().add(new THREE.Vector3(tw * 0.26, -(th * 0.5 + lh * 0.52), 0));
  const leftLeg = makePart(
    new THREE.BoxGeometry(lw, lh, lw),
    baseMat,
    RAPIER.ColliderDesc.cuboid(lw * 0.5, lh * 0.5, lw * 0.5),
    leftLegPos
  );
  const rightLeg = makePart(
    new THREE.BoxGeometry(lw, lh, lw),
    baseMat,
    RAPIER.ColliderDesc.cuboid(lw * 0.5, lh * 0.5, lw * 0.5),
    rightLegPos
  );

  // Spherical impulse joints (True multi-part ragdoll)
  const attachSpherical = (
    a: RAPIER_NS.RigidBody,
    b: RAPIER_NS.RigidBody,
    anchorA: { x: number; y: number; z: number },
    anchorB: { x: number; y: number; z: number }
  ) => {
    world.createImpulseJoint(RAPIER.JointData.spherical(anchorA, anchorB), a, b, true);
  };

  attachSpherical(torso.body, head.body, { x: 0, y: th * 0.52, z: 0 }, { x: 0, y: -hr, z: 0 });
  attachSpherical(
    torso.body,
    leftArm.body,
    { x: -(tw * 0.5 + aw * 0.4), y: th * 0.34, z: 0 },
    { x: 0, y: ah * 0.46, z: 0 }
  );
  attachSpherical(
    torso.body,
    rightArm.body,
    { x: tw * 0.5 + aw * 0.4, y: th * 0.34, z: 0 },
    { x: 0, y: ah * 0.46, z: 0 }
  );
  attachSpherical(
    torso.body,
    leftLeg.body,
    { x: -tw * 0.26, y: -th * 0.5, z: 0 },
    { x: 0, y: lh * 0.48, z: 0 }
  );
  attachSpherical(
    torso.body,
    rightLeg.body,
    { x: tw * 0.26, y: -th * 0.5, z: 0 },
    { x: 0, y: lh * 0.48, z: 0 }
  );

  // Parçalanabilir boss zırhı (Muhafız: 4 parça; Asit Kolosu: 6 parça; Zaman Hükümdarı: 4 parça)
  const armor: ArmorPiece[] = [];
  if (isBoss) {
    const armorScale = Math.min(1.35, scaleMult);
    const addArmorPiece = (
      id: string,
      nameTr: string,
      baseHp: number,
      geom: THREE.BufferGeometry,
      parent: THREE.Mesh,
      x: number,
      y: number,
      z: number
    ) => {
      const mesh = new THREE.Mesh(geom, plateMat);
      mesh.position.set(x, y, z);
      parent.add(mesh);
      armor.push({
        id,
        nameTr,
        hp: Math.round(baseHp * armorScale),
        maxHp: Math.round(baseHp * armorScale),
        mesh,
        broken: false,
      });
    };
    const chestHp = isColossus ? 100 : isSovereign ? 90 : 70;
    const helmetHp = isColossus ? 60 : isSovereign ? 65 : 55;
    const shoulderHp = isColossus ? 60 : isSovereign ? 55 : 50;
    addArmorPiece('chest', 'Göğüs Zırhı', chestHp, new THREE.BoxGeometry(tw * 1.14, th * 0.82, td * 1.24), torso.mesh, 0, th * 0.04, 0);
    addArmorPiece('helmet', 'Miğfer', helmetHp, new THREE.BoxGeometry(hr * 2.08, hr * 1.56, hr * 2.08), head.mesh, 0, hr * 0.3, 0);
    addArmorPiece(
      'shoulderL',
      'Sol Omuz Zırhı',
      shoulderHp,
      new THREE.BoxGeometry(0.5 * s, 0.38 * s, 0.54 * s),
      torso.mesh,
      -(tw * 0.5 + 0.16 * s),
      th * 0.4,
      0
    );
    addArmorPiece(
      'shoulderR',
      'Sağ Omuz Zırhı',
      shoulderHp,
      new THREE.BoxGeometry(0.5 * s, 0.38 * s, 0.54 * s),
      torso.mesh,
      tw * 0.5 + 0.16 * s,
      th * 0.4,
      0
    );
    if (isColossus) {
      // Asit Kolosu: bacak zırhları da kırılabilir (toplam 6 parça)
      addArmorPiece('legL', 'Sol Bacak Zırhı', 55, new THREE.BoxGeometry(lw * 1.35, lh * 0.78, lw * 1.35), leftLeg.mesh, 0, 0, 0);
      addArmorPiece('legR', 'Sağ Bacak Zırhı', 55, new THREE.BoxGeometry(lw * 1.35, lh * 0.78, lw * 1.35), rightLeg.mesh, 0, 0, 0);
    }
  }

  // Diegetic floating HP bar above head
  const hpBarBg = new THREE.Mesh(
    new THREE.PlaneGeometry(0.95 * s, 0.11 * s),
    new THREE.MeshBasicMaterial({ color: 0x0b0a10, side: THREE.DoubleSide })
  );
  const hpBarFill = new THREE.Mesh(
    new THREE.PlaneGeometry(0.89 * s, 0.065 * s),
    new THREE.MeshBasicMaterial({ color: accentColor, side: THREE.DoubleSide })
  );
  hpBarFill.position.z = 0.005;
  hpBarBg.add(hpBarFill);
  scene.add(hpBarBg);

  // Ground contact shadow (huge 3D readability boost on mobile!)
  const shadowMesh = new THREE.Mesh(sharedShadowGeo, sharedShadowMat);
  shadowMesh.rotation.x = -Math.PI / 2;
  shadowMesh.scale.setScalar(s * 0.85);
  shadowMesh.position.set(pos.x, 0.03, pos.z);
  scene.add(shadowMesh);

  const parts = [torso, head, leftArm, rightArm, leftLeg, rightLeg];
  const allColliderHandles = new Set(parts.map((p) => p.colliderHandle));
  const maxHp = Math.round(
    (isColossus ? 480 : isSovereign ? 430 : isWarden ? 360 : isBrute ? 155 : isShielder ? 115 : isCaster ? 78 : isBomber ? 46 : 68) * scaleMult
  );

  return {
    id: nextEnemyId++,
    archetype,
    hp: maxHp,
    maxHp,
    dead: false,
    deadTimer: 0,
    stunTimer: 0,
    attackCooldown: 1.0 + Math.random() * 0.6,
    windupTimer: 0,
    frostTimer: 0,
    burnTimer: 0,
    voidTimer: 0,
    lightTimer: 0,
    stoneTimer: 0,
    shockTimer: 0,
    windTimer: 0,
    wetTimer: 0,
    bleedTimer: 0,
    acidTimer: 0,
    boneTimer: 0,
    timeTimer: 0,
    slamCooldown: 0,
    wallArm: 0,
    wallSpeed: 0,
    prevVel: new THREE.Vector3(),
    torso,
    head,
    leftArm,
    rightArm,
    leftLeg,
    rightLeg,
    parts,
    allColliderHandles,
    baseMat,
    armorMat,
    coreMat,
    plateMat,
    hpBarBg,
    hpBarFill,
    shadowMesh,
    scale: s,
    scene,
    armor,
    debris: [],
    enraged: false,
    pattern: 'none',
    patternTimer: 0,
    chargeDir: new THREE.Vector3(0, 0, 1),
    chargeHit: false,
    accentHex: accentColor,
    facing: new THREE.Vector3(0, 0, 1),
    shieldMesh,
    shieldHp: isShielder ? Math.round(70 * scaleMult) : 0,
    shieldMaxHp: isShielder ? Math.round(70 * scaleMult) : 0,
    shieldBroken: !isShielder,
    exploded: false,
    summoned: false,
    blinkCooldown: 2.5,
  };
}

export function getWardenArmorRatio(enemy: RagdollEnemy): number {
  if (enemy.armor.length === 0) return 0;
  let total = 0;
  let max = 0;
  for (const p of enemy.armor) {
    total += Math.max(0, p.hp);
    max += p.maxHp;
  }
  return max > 0 ? total / max : 0;
}

export interface ArmorDamageResult {
  brokenNames: string[];
  allBroken: boolean;
  armorRatio: number;
}

/** Muhafız zırhına hasar uygular; kırılan plakalar sahneye fizikli parça olarak düşer. */
export function damageWardenArmor(enemy: RagdollEnemy, amount: number): ArmorDamageResult {
  const brokenNames: string[] = [];
  let remaining = amount;
  for (const piece of enemy.armor) {
    if (piece.broken || remaining <= 0) continue;
    const applied = Math.min(piece.hp, remaining);
    piece.hp -= applied;
    remaining -= applied;
    if (piece.hp <= 0.001) {
      piece.hp = 0;
      piece.broken = true;
      brokenNames.push(piece.nameTr);
      spawnArmorDebris(enemy, piece);
    }
  }
  const allBroken = enemy.armor.length > 0 && enemy.armor.every((p) => p.broken);
  return { brokenNames, allBroken, armorRatio: getWardenArmorRatio(enemy) };
}

function spawnArmorDebris(enemy: RagdollEnemy, piece: ArmorPiece): void {
  piece.mesh.updateWorldMatrix(true, false);
  const wp = new THREE.Vector3();
  const wq = new THREE.Quaternion();
  piece.mesh.getWorldPosition(wp);
  piece.mesh.getWorldQuaternion(wq);
  if (piece.mesh.parent) piece.mesh.parent.remove(piece.mesh);
  const mesh = new THREE.Mesh(piece.mesh.geometry, enemy.plateMat);
  mesh.position.copy(wp);
  mesh.quaternion.copy(wq);
  enemy.scene.add(mesh);
  const angle = Math.random() * Math.PI * 2;
  const speed = 2.2 + Math.random() * 2.6;
  const vel = new THREE.Vector3(Math.cos(angle) * speed, 3.4 + Math.random() * 2.8, Math.sin(angle) * speed);
  const angVel = new THREE.Vector3(
    (Math.random() - 0.5) * 9,
    (Math.random() - 0.5) * 9,
    (Math.random() - 0.5) * 9
  );
  enemy.debris.push({ mesh, vel, angVel, life: 4.2, maxLife: 4.2, resting: false });
}

function updateDebris(enemy: RagdollEnemy, dt: number): void {
  if (enemy.debris.length === 0) return;
  for (let i = enemy.debris.length - 1; i >= 0; i--) {
    const d = enemy.debris[i];
    d.life -= dt;
    if (!d.resting) {
      d.vel.y -= 21 * dt;
      d.mesh.position.addScaledVector(d.vel, dt);
      d.mesh.rotation.x += d.angVel.x * dt;
      d.mesh.rotation.y += d.angVel.y * dt;
      d.mesh.rotation.z += d.angVel.z * dt;
      if (d.mesh.position.y < 0.16) {
        d.mesh.position.y = 0.16;
        if (Math.abs(d.vel.y) < 1.4) {
          d.vel.set(d.vel.x * 0.7, 0, d.vel.z * 0.7);
          d.angVel.multiplyScalar(0.6);
          if (d.vel.lengthSq() < 0.09) d.resting = true;
        } else {
          d.vel.y = -d.vel.y * 0.38;
          d.vel.x *= 0.72;
          d.vel.z *= 0.72;
          d.angVel.multiplyScalar(0.72);
        }
      }
      // Sütun/sınır dışına taşmasın
      const lim = 14.2;
      if (d.mesh.position.x > lim) { d.mesh.position.x = lim; d.vel.x = -Math.abs(d.vel.x) * 0.4; }
      if (d.mesh.position.x < -lim) { d.mesh.position.x = -lim; d.vel.x = Math.abs(d.vel.x) * 0.4; }
      if (d.mesh.position.z > lim) { d.mesh.position.z = lim; d.vel.z = -Math.abs(d.vel.z) * 0.4; }
      if (d.mesh.position.z < -lim) { d.mesh.position.z = -lim; d.vel.z = Math.abs(d.vel.z) * 0.4; }
    }
    if (d.life < 1.1) {
      const k = Math.max(0.001, d.life / 1.1);
      d.mesh.scale.setScalar(k);
    }
    if (d.life <= 0) {
      enemy.scene.remove(d.mesh);
      enemy.debris.splice(i, 1);
    }
  }
}

/**
 * Kütle-bağımsız, yere sağlam basan ragdoll fırlatma!
 * Düşmanları gökyüzüne roket gibi değil, tok bir hızla duvara/sütuna çarptırır.
 */
export function applyKnockbackToRagdoll(
  enemy: RagdollEnemy,
  dir: THREE.Vector3,
  targetSpeed: number,
  liftSpeed = 3.2,
  spin = 1.8
): void {
  let massMult = enemy.archetype === 'brute' ? 0.78 : 1.0;
  let liftCap = 5.6;
  if (isBossArchetype(enemy.archetype)) {
    const armored = enemy.armor.some((p) => !p.broken);
    const heavy = enemy.archetype === 'colossus';
    massMult = armored ? (heavy ? 0.2 : 0.26) : (heavy ? 0.5 : 0.66);
    liftCap = heavy ? 1.9 : 2.4;
  }
  const speed = Math.min(20, targetSpeed * massMult);
  const up = Math.min(liftCap, Math.max(0.6, liftSpeed * massMult));

  const horiz = new THREE.Vector3(dir.x, 0, dir.z);
  if (horiz.lengthSq() > 0.0001) horiz.normalize();
  const desired = { x: horiz.x * speed, y: up, z: horiz.z * speed };

  enemy.torso.body.setLinvel(desired, true);
  enemy.head.body.setLinvel({ x: desired.x * 0.9, y: desired.y * 0.85, z: desired.z * 0.9 }, true);
  enemy.leftArm.body.setLinvel({ x: desired.x * 1.05, y: desired.y * 0.7, z: desired.z * 1.05 }, true);
  enemy.rightArm.body.setLinvel({ x: desired.x * 1.05, y: desired.y * 0.7, z: desired.z * 1.05 }, true);

  const m = Math.max(0.15, enemy.torso.body.mass());
  enemy.torso.body.applyTorqueImpulse(
    {
      x: (Math.random() - 0.5) * spin * m,
      y: (Math.random() - 0.5) * spin * m,
      z: (Math.random() - 0.5) * spin * m,
    },
    true
  );
}

export function syncRagdollVisuals(enemy: RagdollEnemy, cameraPos: THREE.Vector3, dt = 0): void {
  for (const part of enemy.parts) {
    const t = part.body.translation();
    // Hard safety clamp so no limb ever escapes skyward
    if (t.y > 7.8) {
      part.body.setTranslation({ x: t.x, y: 7.8, z: t.z }, true);
      const v = part.body.linvel();
      if (v.y > 0) part.body.setLinvel({ x: v.x, y: -1.5, z: v.z }, true);
    }
    const r = part.body.rotation();
    part.mesh.position.set(t.x, Math.min(7.8, t.y), t.z);
    part.mesh.quaternion.set(r.x, r.y, r.z, r.w);
  }

  if (dt > 0) updateDebris(enemy, dt);

  const tt = enemy.torso.body.translation();
  enemy.shadowMesh.position.set(tt.x, 0.03, tt.z);
  const heightFade = Math.max(0.15, 1 - Math.max(0, tt.y - 1.2) * 0.16);
  enemy.shadowMesh.scale.setScalar(enemy.scale * 0.85 * heightFade);

  if (enemy.dead) {
    enemy.baseMat.color.setHex(0x18161e);
    enemy.armorMat.color.setHex(0x23202a);
    enemy.coreMat.color.setHex(0x3a3540);
    enemy.plateMat.emissiveIntensity = 0;
    enemy.hpBarBg.visible = false;
    if (enemy.shieldMesh) enemy.shieldMesh.visible = false;
    // Bomber cesedi: patlamadan hemen sonra anında kömür olmaz; kor ışıltısı birkaç saniyede söner
    if (enemy.archetype === 'bomber' && enemy.exploded) {
      const heat = Math.max(0, Math.min(1, (enemy.deadTimer - 3.3) / 1.3));
      enemy.baseMat.color.copy(CORPSE_BASE_COLOR).lerp(BOMBER_EMBER_BASE_COLOR, heat * 0.9);
      enemy.coreMat.color.copy(CORPSE_CORE_COLOR).lerp(BOMBER_EMBER_CORE_COLOR, heat);
    }
    // Son 0.9 saniye: ceset zemine gömülür ve hafifçe küçülür; iz bırakmadan, pop olmadan kaybolur
    const SINK_TIME = 0.9;
    if (enemy.deadTimer < SINK_TIME) {
      const k = Math.max(0, enemy.deadTimer / SINK_TIME);
      const depth = (1 - k) * 0.95;
      const shrink = 0.74 + 0.26 * k;
      for (const part of enemy.parts) {
        part.mesh.position.y -= depth;
        part.mesh.scale.setScalar(shrink);
      }
      enemy.shadowMesh.scale.multiplyScalar(shrink);
    }
    return;
  }

  const defaultBase =
    enemy.archetype === 'colossus'
      ? 0x1f2a1c
      : enemy.archetype === 'sovereign'
        ? 0x2a2238
      : enemy.archetype === 'warden'
      ? 0x2a2320
      : enemy.archetype === 'brute'
        ? 0x382832
        : enemy.archetype === 'caster'
          ? 0x261f38
          : enemy.archetype === 'shielder'
            ? 0x2e4254
            : enemy.archetype === 'bomber'
              ? 0x3a1a12
              : 0x2d293a;
  const defaultCore =
    enemy.archetype === 'colossus'
      ? 0x8ef02c
      : enemy.archetype === 'sovereign'
        ? 0xe6b8ff
      : enemy.archetype === 'warden'
      ? 0xffb347
      : enemy.archetype === 'brute'
        ? 0xff5a26
        : enemy.archetype === 'caster'
          ? 0xa65eff
          : enemy.archetype === 'shielder'
            ? 0xffd166
            : enemy.archetype === 'bomber'
              ? 0xff7a1a
              : 0x5ef2ff;

  if (enemy.frostTimer > 0) {
    enemy.baseMat.color.setHex(0x2c7894);
    enemy.coreMat.color.setHex(0x5ef2ff);
  } else if (enemy.burnTimer > 0) {
    enemy.baseMat.color.setHex(0x82301a);
    enemy.coreMat.color.setHex(0xff842b);
  } else if (enemy.voidTimer > 0) {
    enemy.baseMat.color.setHex(0x4d227a);
    enemy.coreMat.color.setHex(0xc88fff);
  } else if (enemy.lightTimer > 0) {
    enemy.baseMat.color.setHex(0x8c7335);
    enemy.coreMat.color.setHex(0xffea8a);
  } else if (enemy.acidTimer > 0) {
    enemy.baseMat.color.setHex(0x4a7a1c);
    enemy.coreMat.color.setHex(0x8ef02c);
  } else if (enemy.bleedTimer > 0) {
    enemy.baseMat.color.setHex(0x7a1c26);
    enemy.coreMat.color.setHex(0xff5465);
  } else if (enemy.timeTimer > 0) {
    enemy.baseMat.color.setHex(0x6b4a8c);
    enemy.coreMat.color.setHex(0xe6b8ff);
  } else if (enemy.windupTimer > 0) {
    enemy.baseMat.color.setHex(0x70202b);
    enemy.coreMat.color.setHex(0xffe966);
  } else {
    enemy.baseMat.color.setHex(defaultBase);
    enemy.coreMat.color.setHex(defaultCore);
  }

  if (isBossArchetype(enemy.archetype)) {
    if (enemy.enraged) {
      const pulse = Math.sin(performance.now() * 0.008) > 0;
      enemy.coreMat.color.setHex(pulse ? 0xff5a26 : 0xffe08a);
      enemy.plateMat.emissiveIntensity = 0.25;
    } else {
      enemy.plateMat.emissiveIntensity = 0.55 + 0.2 * Math.sin(performance.now() * 0.004);
    }
  }

  // Bomber fitili: hızlı kırmızı-turuncu nabız (patlama öncesi okunabilirlik)
  if (enemy.archetype === 'bomber' && enemy.windupTimer > 0) {
    const t = performance.now() * 0.03;
    const pulse = 0.5 + 0.5 * Math.sin(t);
    enemy.coreMat.color.setHex(pulse > 0.5 ? 0xffe066 : 0xff3a1a);
    enemy.baseMat.emissiveIntensity = 0.7 + 0.9 * pulse;
  } else if (enemy.archetype === 'bomber') {
    enemy.baseMat.emissiveIntensity = 0.45 + 0.2 * Math.sin(performance.now() * 0.006);
  } else if (enemy.archetype === 'shielder') {
    const glow = enemy.shieldBroken ? 0.4 : 0.65;
    enemy.baseMat.emissiveIntensity = glow;
    enemy.armorMat.emissiveIntensity = glow;
  }

  // Shielder kalkanı: gövdenin önünde, bakış yönüne dik; kırılınca gizlenir
  if (enemy.shieldMesh) {
    if (enemy.shieldBroken) {
      enemy.shieldMesh.visible = false;
    } else {
      const tr = enemy.torso.body.translation();
      const f = enemy.facing;
      enemy.shieldMesh.visible = true;
      enemy.shieldMesh.position.set(tr.x + f.x * 0.62 * enemy.scale, tr.y - 0.14, tr.z + f.z * 0.62 * enemy.scale);
      enemy.shieldMesh.lookAt(tr.x + f.x * 4, tr.y - 0.14, tr.z + f.z * 4);
      const sRatio = enemy.shieldMaxHp > 0 ? enemy.shieldHp / enemy.shieldMaxHp : 0;
      // Kalkan hasarı: darbe aldıkça küçülür, ısınır; yarıdan fazlası gidince turuncu çatlak parlaması
      const dmgT = 1 - Math.max(0, sRatio);
      enemy.shieldMesh.scale.setScalar(0.9 + 0.1 * Math.max(0, sRatio));
      const sm = enemy.shieldMesh.material as THREE.MeshStandardMaterial;
      if (sm && sm.emissive) {
        if (dmgT > 0.55) {
          sm.emissive.setHex(0x8a3a12);
          sm.emissiveIntensity = 1.0 + 0.45 * Math.sin(performance.now() * 0.022);
        } else {
          sm.emissive.setHex(0x2f5878);
          sm.emissiveIntensity = 0.8 + dmgT * 0.5;
        }
      }
    }
  }

  const ratio = Math.max(0, enemy.hp / enemy.maxHp);
  enemy.hpBarFill.scale.x = Math.max(0.001, ratio);
  enemy.hpBarFill.position.x = -(1 - ratio) * 0.44 * enemy.scale;

  const hpPos = enemy.head.mesh.position;
  enemy.hpBarBg.position.set(hpPos.x, hpPos.y + 0.62 * enemy.scale, hpPos.z);
  enemy.hpBarBg.lookAt(cameraPos);
  enemy.hpBarBg.visible = true;
}

export function disposeRagdollEnemy(scene: THREE.Scene, world: RAPIER_NS.World, enemy: RagdollEnemy): void {
  for (const d of enemy.debris) {
    scene.remove(d.mesh);
  }
  enemy.debris.length = 0;
  if (enemy.shieldMesh) {
    scene.remove(enemy.shieldMesh);
    enemy.shieldMesh.traverse((o) => {
      const m = o as THREE.Mesh;
      if (m.isMesh) {
        if (m.geometry !== enemy.shieldMesh?.geometry) m.geometry.dispose();
      }
    });
    enemy.shieldMesh.geometry.dispose();
    const sm = enemy.shieldMesh.material;
    if (Array.isArray(sm)) sm.forEach((x) => x.dispose());
    else sm.dispose();
    enemy.shieldMesh.traverse((o) => {
      const m = o as THREE.Mesh;
      if (m.isMesh && m !== enemy.shieldMesh) {
        const mm = m.material;
        if (mm !== enemy.armorMat) {
          if (Array.isArray(mm)) mm.forEach((x) => x.dispose());
          else mm.dispose();
        }
      }
    });
  }
  for (const piece of enemy.armor) {
    if (piece.mesh.parent) piece.mesh.parent.remove(piece.mesh);
    piece.mesh.geometry.dispose();
  }
  for (const part of enemy.parts) {
    scene.remove(part.mesh);
    part.mesh.geometry.dispose();
    world.removeRigidBody(part.body);
  }
  scene.remove(enemy.hpBarBg);
  scene.remove(enemy.shadowMesh);
  enemy.baseMat.dispose();
  enemy.armorMat.dispose();
  enemy.coreMat.dispose();
  enemy.plateMat.dispose();
}
