import * as THREE from 'three';
import RAPIER from '@dimforge/rapier3d-compat';
import {
  ESSENCE_MAP,
  SPELL_FORM_MAP,
  SPELL_FORMS,
  SPELL_SEAL_MAP,
  SPELL_SEALS,
  canPairEssences,
  createDefaultSave,
  formBoonCooldownMult,
  formBoonPower,
  loadRunSave,
  saveRunSave,
  clearRunSave,
  sealBoonPower,
  LOCKED_ESSENCE_POOL,
  type CraftedSpell,
  type EssenceId,
  type RunSaveData,
  type SpellFormId,
  type SpellSealId,
} from './data';
import { buildArena, type ArenaContext, type ThrowableProp } from './arena';
import {
  applyKnockbackToRagdoll,
  createRagdollEnemy,
  damageWardenArmor,
  disposeRagdollEnemy,
  getWardenArmorRatio,
  syncRagdollVisuals,
  type EnemyArchetype,
  type RagdollEnemy,
} from './ragdoll';
import {
  ROOM_KINDS,
  buildFloorPlan,
  formBoonDesc,
  getFloorName,
  getFloorTheme,
  getLoopCount,
  hashSeed,
  mulberry32,
  sealBoonDesc,
  type FloorTheme,
  type RoomKind,
} from './rooms';
import { SoundEngine } from './sound';

const r2 = (n: number) => Number(n.toFixed(2));

export interface FloatingTextEvent {
  x: number;
  y: number;
  text: string;
  color: string;
  big?: boolean;
}

export interface RewardOption {
  id: string;
  title: string;
  desc: string;
  accent: string;
  tag?: string;
  apply: () => void;
}

export interface ForgeOffer {
  id: string;
  title: string;
  desc: string;
  cost: number;
  accent: string;
  affordable: boolean;
}

export interface BossHud {
  name: string;
  hpRatio: number;
  armorRatio: number;
  enraged: boolean;
}

export interface HudSnapshot {
  hp: number;
  maxHp: number;
  floor: number;
  room: number;
  loopCount: number;
  enemiesAlive: number;
  kills: number;
  leftCooldownRatio: number;
  rightCooldownRatio: number;
  defenseCooldownRatio: number;
  blocking: boolean;
  canGrab: boolean;
  isHolding: boolean;
  bannerText: string;
  damageFlash: number;
  hitMarker: number;
  gameOver: boolean;
  rewardChoices: RewardOption[] | null;
  leftHand: CraftedSpell;
  rightHand: CraftedSpell;
  wheelBroken: boolean;
  floorName: string;
  roomKind: RoomKind;
  roomLabel: string;
  roomIndex: number;
  roomCount: number;
  embers: number;
  gateOpen: boolean;
  doorPrompt: string;
  fade: number;
  rewardEyebrow: string;
  rewardTitle: string;
  forgeOpen: boolean;
  forgeOffers: ForgeOffer[] | null;
  forgeEmbers: number;
  boss: BossHud | null;
}

interface Projectile {
  mesh: THREE.Mesh;
  pos: THREE.Vector3;
  vel: THREE.Vector3;
  radius: number;
  spell: CraftedSpell;
  life: number;
  bouncesLeft: number;
  canSplit: boolean;
  hitEnemyIds: Set<number>;
}

interface EnemyOrb {
  mesh: THREE.Mesh;
  pos: THREE.Vector3;
  vel: THREE.Vector3;
  life: number;
  reflected: boolean;
  radius: number;
  damage: number;
  reflectDmg: number;
  color: number;
}

interface TotemEntity {
  mesh: THREE.Group;
  pos: THREE.Vector3;
  spell: CraftedSpell;
  life: number;
  pulseTimer: number;
}

interface BeamVfx {
  line: THREE.Line;
  life: number;
  maxLife: number;
}

interface DelayedPulse {
  pos: THREE.Vector3;
  timer: number;
  maxTimer: number;
  radius: number;
  spell: CraftedSpell;
  mesh: THREE.Mesh;
}

interface Particle {
  mesh: THREE.Mesh;
  vel: THREE.Vector3;
  life: number;
}

interface RingVfx {
  mesh: THREE.Mesh;
  life: number;
  maxLife: number;
  maxScale: number;
}

export class HexwrathEngine {
  private container: HTMLElement;
  private onHud: (snap: HudSnapshot) => void;
  private onFloatText: (evt: FloatingTextEvent) => void;
  private sound = new SoundEngine();

  private scene = new THREE.Scene();
  private camera = new THREE.PerspectiveCamera(74, 16 / 9, 0.1, 90);
  private renderer!: THREE.WebGLRenderer;
  private world!: RAPIER.World;
  private arena!: ArenaContext;

  private enemies: RagdollEnemy[] = [];
  private projectiles: Projectile[] = [];
  private enemyOrbs: EnemyOrb[] = [];
  private totems: TotemEntity[] = [];
  private beams: BeamVfx[] = [];
  private pulses: DelayedPulse[] = [];
  private particles: Particle[] = [];
  private rings: RingVfx[] = [];

  // Viewmodel hands & shield
  private leftHandGroup = new THREE.Group();
  private rightHandGroup = new THREE.Group();
  private leftGlowMat = new THREE.MeshBasicMaterial({ color: 0x5ef2ff });
  private rightGlowMat = new THREE.MeshBasicMaterial({ color: 0xff6429 });
  private leftRuneOrb!: THREE.Mesh;
  private rightRuneOrb!: THREE.Mesh;
  private blockShieldMesh!: THREE.Mesh;
  private flashLight!: THREE.PointLight;
  private flashLightTimer = 0;

  private leftRecoil = 0;
  private rightRecoil = 0;
  private blockVisual = 0;

  // Player state
  private playerPos = new THREE.Vector3(0, 1.72, 9.5);
  private playerVel = new THREE.Vector3();
  private yaw = 0;
  private pitch = 0;
  private moveX = 0;
  private moveY = 0;
  private bobPhase = 0;

  // Combat & juice state
  private leftCd = 0;
  private leftCdMax = 0.45;
  private rightCd = 0;
  private rightCdMax = 0.56;
  private bashCd = 0;
  private bashTimer = 0;
  private bashDir = new THREE.Vector3();
  private blocking = false;
  private parryWindow = 0;
  private heldProp: ThrowableProp | null = null;

  private hitstopTimer = 0;
  private shakeIntensity = 0;
  private damageFlash = 0;
  private hitMarker = 0;
  private bannerText = '';
  private bannerTimer = 0;

  private save: RunSaveData = createDefaultSave();
  private rewardChoices: RewardOption[] | null = null;
  private roomClearDelay = 0;
  private running = false;
  private paused = false;
  private gameOver = false;
  private rafId = 0;
  private lastTime = 0;
  private hudThrottle = 0;

  // Oda-floor durumu
  private floorTheme: FloorTheme = getFloorTheme(1);
  private roomPlan: RoomKind[] = ['combat', 'altar', 'secret', 'boss'];
  private roomKind: RoomKind = 'combat';
  private roomHadEnemies = false;
  private roomPropGroup = new THREE.Group();
  private roomPropPos: THREE.Vector3 | null = null;
  private roomPropLight: THREE.PointLight | null = null;
  private roomPropBaseLight = 0;
  private roomPropSpinner: THREE.Object3D | null = null;
  private roomPropSpinBaseY = 0;
  private gateOpen = false;
  private transitionPhase: 'none' | 'out' | 'in' = 'none';
  private transitionTimer = 0;
  private fadeAlpha = 0;
  private rewardEyebrow = 'ODA TEMİZLENDİ';
  private rewardTitle = 'SUNAK SEÇİMİ';
  private forgeOpen = false;
  private forgeOffers: ForgeOffer[] | null = null;
  private warden: RagdollEnemy | null = null;
  private bossTelegraph: THREE.Mesh | null = null;
  private playerKnockTimer = 0;
  private elapsed = 0;

  // Vuruş hissi: kamera tepmesi, FOV yumruğu, sarsıntı rulosu
  private camKick = 0;
  private camKickYaw = 0;
  private fovPunch = 0;
  private shakeRoll = 0;

  // Performans: adaptif çözünürlük + FPS takibi + parçacık ölçeği
  private baseDpr = 1;
  private renderScale = 1;
  private fpsEma = 60;
  private perfTimer = 0;
  private perfGoodTime = 0;
  private perfLocked = false;
  private particleMult = 1;
  private particleMats = new Map<number, THREE.MeshBasicMaterial>();

  private sharedParticleGeo = new THREE.BoxGeometry(0.14, 0.14, 0.14);
  private sharedRingGeo = new THREE.RingGeometry(0.62, 1.0, 28);

  constructor(
    container: HTMLElement,
    onHud: (snap: HudSnapshot) => void,
    onFloatText: (evt: FloatingTextEvent) => void
  ) {
    this.container = container;
    this.onHud = onHud;
    this.onFloatText = onFloatText;
  }

  async init(): Promise<void> {
    await RAPIER.init();

    const dpr = window.devicePixelRatio || 1;
    this.baseDpr = Math.min(dpr, 2);
    this.renderScale = 1;
    this.renderer = new THREE.WebGLRenderer({
      antialias: dpr < 1.5,
      powerPreference: 'high-performance',
    });
    this.renderer.setPixelRatio(this.baseDpr * this.renderScale);
    this.renderer.setSize(
      this.container.clientWidth || window.innerWidth,
      this.container.clientHeight || window.innerHeight
    );
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.2;
    this.container.appendChild(this.renderer.domElement);

    this.camera.aspect = (this.container.clientWidth || 16) / (this.container.clientHeight || 9);
    this.camera.updateProjectionMatrix();
    this.scene.add(this.camera);

    this.flashLight = new THREE.PointLight(0xff9b38, 0, 18, 1.5);
    this.scene.add(this.flashLight);

    this.buildHandViewmodels();

    this.world = new RAPIER.World({ x: 0, y: -19.5, z: 0 });
    this.arena = buildArena(this.scene, RAPIER, this.world);
    this.scene.add(this.roomPropGroup);
    this.arena.applyTheme(this.floorTheme);

    window.addEventListener('resize', this.handleResize);
    this.lastTime = performance.now();
    this.loop(this.lastTime);
  }

  private buildHandViewmodels(): void {
    const gauntletMat = new THREE.MeshStandardMaterial({
      color: 0x2a2533,
      roughness: 0.42,
      metalness: 0.78,
    });
    const bronzeMat = new THREE.MeshStandardMaterial({
      color: 0x80603b,
      roughness: 0.36,
      metalness: 0.85,
    });

    const createGauntlet = (glowMat: THREE.MeshBasicMaterial, side: number): { group: THREE.Group; orb: THREE.Mesh } => {
      const g = new THREE.Group();
      const forearm = new THREE.Mesh(new THREE.BoxGeometry(0.19, 0.16, 0.56), gauntletMat);
      forearm.position.set(0, 0, -0.1);
      g.add(forearm);

      const cuff = new THREE.Mesh(new THREE.BoxGeometry(0.23, 0.19, 0.1), bronzeMat);
      cuff.position.set(0, 0, -0.02);
      g.add(cuff);

      const knuckle = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.19, 0.15), bronzeMat);
      knuckle.position.set(0, 0.01, -0.39);
      g.add(knuckle);

      const plate = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.04, 0.32), glowMat);
      plate.position.set(0, 0.088, -0.2);
      g.add(plate);

      const orb = new THREE.Mesh(new THREE.OctahedronGeometry(0.085, 0), glowMat);
      orb.position.set(0, 0.18, -0.32);
      g.add(orb);

      g.position.set(side * 0.48, -0.36, -0.68);
      return { group: g, orb };
    };

    const left = createGauntlet(this.leftGlowMat, -1);
    const right = createGauntlet(this.rightGlowMat, 1);
    this.leftHandGroup = left.group;
    this.rightHandGroup = right.group;
    this.leftRuneOrb = left.orb;
    this.rightRuneOrb = right.orb;

    // Glowing arcane ward shield on block/parry
    this.blockShieldMesh = new THREE.Mesh(
      new THREE.RingGeometry(0.18, 0.34, 6),
      new THREE.MeshBasicMaterial({
        color: 0xffd97d,
        transparent: true,
        opacity: 0,
        side: THREE.DoubleSide,
      })
    );
    this.blockShieldMesh.position.set(-0.08, -0.06, -0.78);
    this.camera.add(this.blockShieldMesh);

    this.camera.add(this.leftHandGroup);
    this.camera.add(this.rightHandGroup);
  }

  private syncHandColors(): void {
    this.leftGlowMat.color.set(ESSENCE_MAP[this.save.leftHand.essence].color);
    this.rightGlowMat.color.set(ESSENCE_MAP[this.save.rightHand.essence].color);
  }

  startNewRun(): void {
    this.sound.unlock();
    clearRunSave();
    this.save = createDefaultSave();
    this.save.floorSeed = Math.floor(Math.random() * 0x7fffffff);
    this.beginRunState();
  }

  resumeRun(): boolean {
    this.sound.unlock();
    const saved = loadRunSave();
    if (!saved) {
      this.startNewRun();
      return false;
    }
    this.save = saved;
    this.beginRunState();
    const cnt = this.roomPlan.length;
    this.showBanner(`DEVAM · ${getFloorName(this.save.floor)} · ${this.save.room}/${cnt} · ${ROOM_KINDS[this.roomKind].label}`, 2.4);
    return true;
  }

  private beginRunState(): void {
    this.running = true;
    this.paused = false;
    this.gameOver = false;
    this.rewardChoices = null;
    this.forgeOpen = false;
    this.forgeOffers = null;
    this.transitionPhase = 'none';
    this.fadeAlpha = 0;
    this.playerKnockTimer = 0;
    this.bannerText = '';
    this.bannerTimer = 0;
    this.syncHandColors();
    this.enterRoom(this.save.roomCleared);
  }

  setPaused(paused: boolean): void {
    this.paused = paused;
  }

  getSaveSnapshot(): RunSaveData {
    return structuredClone(this.save);
  }

  pickReward(id: string): void {
    if (!this.rewardChoices) return;
    const found = this.rewardChoices.find((r) => r.id === id);
    if (!found) return;
    found.apply();
    if (this.roomKind === 'secret') this.save.embers += 15;
    this.rewardChoices = null;
    this.paused = false;
    this.sound.playEmber();
    this.markRoomCleared();
  }

  closeForge(): void {
    if (!this.forgeOpen) return;
    this.forgeOpen = false;
    this.forgeOffers = null;
    this.paused = false;
    if (!this.save.roomCleared) this.markRoomCleared();
  }

  buyForgeOffer(id: string): boolean {
    if (!this.forgeOpen || !this.forgeOffers) return false;
    const offer = this.forgeOffers.find((o) => o.id === id);
    if (!offer || this.save.embers < offer.cost) return false;
    this.save.embers -= offer.cost;
    const formIds = SPELL_FORMS.map((f) => f.id);
    const sealIds = SPELL_SEALS.map((s) => s.id);
    if (id === 'forge-form') {
      const fId = formIds[Math.floor(Math.random() * formIds.length)];
      this.save.formBoons[fId] = (this.save.formBoons[fId] ?? 0) + 1;
    } else if (id === 'forge-seal') {
      const sId = sealIds[Math.floor(Math.random() * sealIds.length)];
      this.save.sealBoons[sId] = (this.save.sealBoons[sId] ?? 0) + 1;
    } else if (id === 'forge-heal') {
      this.save.hp = Math.min(this.save.maxHp, this.save.hp + 35);
    } else if (id === 'forge-dmg') {
      this.save.damageMult = r2(this.save.damageMult + 0.1);
    }
    this.sound.playEmber();
    this.forgeOffers = this.buildForgeOffers();
    saveRunSave(this.save);
    return true;
  }

  tryEquipSpell(hand: 'left' | 'right', next: CraftedSpell): { ok: boolean; reason?: string } {
    if (!this.save.unlockedEssences.includes(next.essence)) {
      return {
        ok: false,
        reason: `${ESSENCE_MAP[next.essence].nameTr} özü henüz kilitli — Sunakta aç!`,
      };
    }
    const other = hand === 'left' ? this.save.rightHand : this.save.leftHand;
    if (!canPairEssences(next.essence, other.essence, this.save.wheelBroken)) {
      return {
        ok: false,
        reason: `${ESSENCE_MAP[next.essence].nameTr} ile ${ESSENCE_MAP[other.essence].nameTr} dairede uyumsuz!`,
      };
    }
    if (hand === 'left') {
      this.save.leftHand = { ...next };
    } else {
      this.save.rightHand = { ...next };
    }
    this.syncHandColors();
    saveRunSave(this.save);
    return { ok: true };
  }

  toggleBreakWheel(): void {
    this.save.wheelBroken = !this.save.wheelBroken;
    this.showBanner(this.save.wheelBroken ? 'LANET: DAİRE KIRILDI' : 'DAİRE YENİDEN MÜHÜRLENDİ', 1.6);
    saveRunSave(this.save);
  }

  setMoveInput(x: number, y: number): void {
    this.moveX = Math.max(-1, Math.min(1, x));
    this.moveY = Math.max(-1, Math.min(1, y));
  }

  addLookDelta(dx: number, dy: number): void {
    if (!this.running || this.paused || this.gameOver) return;
    this.yaw -= dx * 0.0046;
    this.pitch = Math.max(-0.82, Math.min(0.75, this.pitch - dy * 0.0038));
  }

  triggerDefenseDown(): void {
    this.sound.unlock();
    if (!this.running || this.paused || this.gameOver) return;
    if (this.moveY > 0.35 && this.bashCd <= 0) {
      this.bashTimer = 0.22;
      this.bashCd = 1.15;
      this.bashDir.copy(this.getForwardXZ());
      this.sound.playBash();
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.22);
      this.showBanner('AĞIR ATILMA!', 0.6);
    } else {
      this.blocking = true;
      this.parryWindow = 0.32;
    }
  }

  triggerDefenseUp(): void {
    this.blocking = false;
  }

  interactThrowable(): void {
    this.sound.unlock();
    if (!this.running || this.paused || this.gameOver) return;

    if (this.heldProp) {
      const p = this.heldProp;
      p.held = false;
      p.thrownTimer = 2.4;
      const dir = this.getAimDirection(true);
      p.body.setGravityScale(1, true);
      p.body.setLinvel({ x: dir.x * 24, y: dir.y * 20 + 2.5, z: dir.z * 24 }, true);
      p.body.setAngvel({ x: 7, y: 4, z: 3 }, true);
      this.heldProp = null;
      this.sound.playThrow();
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.14);
      return;
    }

    const target = this.findNearestGrabbable();
    if (target) {
      target.held = true;
      target.body.setGravityScale(0, true);
      this.heldProp = target;
      this.sound.playGrab();
    }
  }

  private findNearestGrabbable(): ThrowableProp | null {
    let best: ThrowableProp | null = null;
    let bestDist = 4.8;
    for (const p of this.arena.throwables) {
      if (p.held) continue;
      const t = p.body.translation();
      const d = Math.hypot(t.x - this.playerPos.x, t.y - this.playerPos.y, t.z - this.playerPos.z);
      if (d < bestDist) {
        bestDist = d;
        best = p;
      }
    }
    return best;
  }

  castHand(hand: 'left' | 'right'): void {
    this.sound.unlock();
    if (!this.running || this.paused || this.gameOver) return;
    if (hand === 'left' && this.leftCd > 0) return;
    if (hand === 'right' && this.rightCd > 0) return;

    const spell = hand === 'left' ? this.save.leftHand : this.save.rightHand;
    const form = SPELL_FORM_MAP[spell.form];
    const cd = form.cooldown * this.formCdMult(form.id) * (spell.seal === 'heavyMass' ? 1.15 : 1);

    if (hand === 'left') {
      this.leftCd = cd;
      this.leftCdMax = cd;
      this.leftRecoil = 1;
    } else {
      this.rightCd = cd;
      this.rightCdMax = cd;
      this.rightRecoil = 1;
    }

    this.sound.playCast(spell.essence, spell.form);
    const dir = this.getAimDirection(true);
    const sideOffset = hand === 'left' ? -0.34 : 0.34;
    const rightVec = new THREE.Vector3(-dir.z, 0, dir.x).normalize();
    const spawnPos = this.playerPos
      .clone()
      .addScaledVector(rightVec, sideOffset)
      .addScaledVector(dir, 0.95)
      .add(new THREE.Vector3(0, -0.14, 0));

    this.triggerFlashLight(spawnPos, ESSENCE_MAP[spell.essence].emissive, 14, 0.11);

    if (form.id === 'heavyFist') {
      this.performMeleeStrike(spell, dir, false);
      return;
    }
    if (form.id === 'cleaveScythe') {
      this.performMeleeStrike(spell, dir, true);
      return;
    }
    if (form.id === 'shockwave') {
      this.performShockwave(spell, this.playerPos.clone().add(new THREE.Vector3(0, -0.95, 0)), dir);
      return;
    }
    if (form.id === 'totem') {
      this.plantTotem(spell, dir);
      return;
    }

    this.spawnProjectile(spell, spawnPos, dir, spell.seal === 'split');
  }

  private spawnProjectile(spell: CraftedSpell, spawnPos: THREE.Vector3, dir: THREE.Vector3, canSplit: boolean): void {
    const form = SPELL_FORM_MAP[spell.form];
    const isOrb = form.id === 'heavyOrb';
    const isHeavy = spell.seal === 'heavyMass';
    const radius = isOrb ? (isHeavy ? 0.44 : 0.3) : 0.16;
    const speed = isOrb ? (isHeavy ? 22 : 28) : 44;
    const essenceDef = ESSENCE_MAP[spell.essence];

    const geo = isOrb ? new THREE.IcosahedronGeometry(radius, 1) : new THREE.ConeGeometry(radius * 0.9, 1.5, 7);
    const mat = new THREE.MeshBasicMaterial({ color: essenceDef.emissive });
    const mesh = new THREE.Mesh(geo, mat);
    mesh.position.copy(spawnPos);
    if (!isOrb) {
      mesh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir);
    }
    this.scene.add(mesh);

    this.projectiles.push({
      mesh,
      pos: spawnPos.clone(),
      vel: dir.clone().multiplyScalar(speed),
      radius,
      spell: { ...spell },
      life: 2.6,
      bouncesLeft: spell.seal === 'ricochet' ? 3 + (this.save.sealBoons['ricochet'] ?? 0) : 0,
      canSplit,
      hitEnemyIds: new Set(),
    });
    this.shakeIntensity = Math.max(this.shakeIntensity, isOrb ? 0.13 : 0.05);
    this.punchCamera(isOrb ? 0.38 : 0.12, 0);
  }

  private plantTotem(spell: CraftedSpell, dir: THREE.Vector3): void {
    const target = this.playerPos.clone().addScaledVector(new THREE.Vector3(dir.x, 0, dir.z).normalize(), 4.2);
    const bound = this.arena.halfSize - 1.5;
    target.x = Math.max(-bound, Math.min(bound, target.x));
    target.z = Math.max(-bound, Math.min(bound, target.z));
    target.y = 0;

    const g = new THREE.Group();
    const color = ESSENCE_MAP[spell.essence].emissive;
    const pillar = new THREE.Mesh(
      new THREE.CylinderGeometry(0.18, 0.32, 2.2, 6),
      new THREE.MeshStandardMaterial({ color: 0x262030, roughness: 0.45, metalness: 0.72 })
    );
    pillar.position.y = 1.1;
    g.add(pillar);

    const crystal = new THREE.Mesh(
      new THREE.OctahedronGeometry(0.32, 0),
      new THREE.MeshBasicMaterial({ color })
    );
    crystal.position.y = 2.45;
    g.add(crystal);

    g.position.copy(target);
    this.scene.add(g);
    this.totems.push({ mesh: g, pos: target, spell: { ...spell }, life: 5.8, pulseTimer: 0.25 });
    this.spawnRing(target.clone().add(new THREE.Vector3(0, 0.12, 0)), color, 4.0, 0.32);
    this.showBanner('RÜN TOTEMİ', 0.7);
  }

  private performMeleeStrike(spell: CraftedSpell, dir: THREE.Vector3, isScythe: boolean): void {
    const form = SPELL_FORM_MAP[spell.form];
    const isHeavy = spell.seal === 'heavyMass';
    const range = isScythe ? 5.6 : isHeavy ? 4.8 : 4.2;
    const minDot = isScythe ? -0.15 : 0.28;
    const origin = this.playerPos.clone();
    const essenceColor = ESSENCE_MAP[spell.essence].emissive;

    this.spawnRing(
      origin.clone().addScaledVector(dir, isScythe ? 2.6 : 2.1),
      essenceColor,
      isScythe ? 4.2 : isHeavy ? 3.2 : 2.4,
      isScythe ? 0.3 : 0.22,
      isScythe ? undefined : dir
    );
    this.triggerFlashLight(origin.clone().addScaledVector(dir, 2.2), essenceColor, 20, 0.14);
    this.shakeIntensity = Math.max(this.shakeIntensity, isScythe ? 0.2 : 0.26);

    let hitAny = false;
    for (const enemy of this.enemies) {
      if (enemy.dead) continue;
      const t = enemy.torso.body.translation();
      const toEnemy = new THREE.Vector3(t.x - origin.x, t.y - origin.y, t.z - origin.z);
      const dist = toEnemy.length();
      if (dist > range) continue;
      const n = toEnemy.clone().normalize();
      if (n.dot(dir) < minDot) continue;

      hitAny = true;
      const sp = this.sealPower('heavyMass');
      const speed = form.baseForce * this.save.forceMult * (isHeavy ? 1.35 * sp : 1.0);
      const pushDir = spell.seal === 'gravityPull' ? n.multiplyScalar(-1) : n;
      this.applySpellHit(
        enemy,
        spell,
        form.baseDamage * this.save.damageMult * this.formPower(form.id) * (isHeavy ? 1.3 * sp : 1),
        pushDir,
        speed
      );
    }

    if (hitAny) {
      this.hitstopTimer = Math.max(this.hitstopTimer, isScythe ? 0.05 : isHeavy ? 0.062 : 0.046);
      this.sound.playImpact(1.4);
      this.punchCamera(isScythe ? 0.6 : isHeavy ? 0.95 : 0.75, (Math.random() - 0.5) * 1.4);
    }
  }

  private performShockwave(spell: CraftedSpell, origin: THREE.Vector3, dir: THREE.Vector3): void {
    const isHeavy = spell.seal === 'heavyMass';
    const isPull = spell.seal === 'gravityPull';
    const radius = isHeavy ? 9.8 : 8.0;
    const essenceColor = ESSENCE_MAP[spell.essence].emissive;

    this.spawnRing(origin.clone().add(new THREE.Vector3(0, 0.15, 0)), essenceColor, radius, 0.42);
    this.spawnParticles(origin.clone().addScaledVector(dir, 1.4), essenceColor, 18, 9);
    this.triggerFlashLight(origin.clone().add(new THREE.Vector3(0, 1.5, 0)), essenceColor, 26, 0.18);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.28);
    this.punchCamera(isHeavy ? 0.9 : 0.6, 0);

    if (spell.seal === 'echoDelay') {
      this.schedulePulse(origin.clone().addScaledVector(dir, 2.2), radius * 0.9, spell, 0.85);
    }

    let hitAny = false;
    for (const enemy of this.enemies) {
      if (enemy.dead) continue;
      const t = enemy.torso.body.translation();
      const delta = new THREE.Vector3(t.x - origin.x, 0, t.z - origin.z);
      const dist = delta.length();
      if (dist > radius || dist < 0.05) continue;
      hitAny = true;
      const pushDir = delta.normalize();
      if (isPull) pushDir.multiplyScalar(-1);
      const swSp = this.sealPower('heavyMass');
      this.applySpellHit(
        enemy,
        spell,
        24 * this.save.damageMult * this.formPower('shockwave') * (isHeavy ? 1.25 * swSp : 1),
        pushDir,
        (isHeavy ? 16.5 * swSp : 12.5) * this.save.forceMult
      );
    }

    if (hitAny) {
      this.hitstopTimer = Math.max(this.hitstopTimer, isHeavy ? 0.06 : 0.044);
      this.sound.playImpact(1.25);
      this.punchCamera(0.85, 0);
    }
  }

  private schedulePulse(pos: THREE.Vector3, radius: number, spell: CraftedSpell, delay: number): void {
    const col = ESSENCE_MAP[spell.essence].emissive;
    const mesh = new THREE.Mesh(
      new THREE.SphereGeometry(0.42, 12, 12),
      new THREE.MeshBasicMaterial({ color: col, wireframe: true, transparent: true, opacity: 0.9 })
    );
    mesh.position.copy(pos);
    this.scene.add(mesh);
    this.pulses.push({ pos: pos.clone(), timer: delay, maxTimer: delay, radius, spell: { ...spell }, mesh });
  }

  private spawnBeam(a: THREE.Vector3, b: THREE.Vector3, colorHex: number): void {
    const geo = new THREE.BufferGeometry().setFromPoints([a, b]);
    const mat = new THREE.LineBasicMaterial({ color: colorHex, transparent: true, opacity: 1 });
    const line = new THREE.Line(geo, mat);
    this.scene.add(line);
    this.beams.push({ line, life: 0.22, maxLife: 0.22 });
  }

  private applySpellHit(
    enemy: RagdollEnemy,
    spell: CraftedSpell,
    damage: number,
    dir: THREE.Vector3,
    knockbackSpeed: number,
    allowChain = true
  ): void {
    if (enemy.dead) return;
    const t = enemy.torso.body.translation();
    const hitPos = new THREE.Vector3(t.x, t.y, t.z);
    const essDef = ESSENCE_MAP[spell.essence];
    const isWarden = enemy.archetype === 'warden';

    // Shielder kalkanı: önden gelen vuruşu büyük ölçüde emer (stun'lıysa veya arkadan gelirse tam hasar)
    if (enemy.archetype === 'shielder' && !enemy.shieldBroken && enemy.stunTimer <= 0) {
      const frontDot = enemy.facing.x * -dir.x + enemy.facing.z * -dir.z;
      if (frontDot > 0.3) {
        const absorbed = Math.max(1, Math.round(damage * 0.2));
        enemy.shieldHp = Math.max(0, enemy.shieldHp - Math.max(1, Math.round(damage * 0.75)));
        enemy.hp -= absorbed;
        enemy.stunTimer = Math.max(enemy.stunTimer, 0.22);
        enemy.windupTimer = 0;
        this.hitMarker = 1;
        const shieldPos = hitPos.clone().add(new THREE.Vector3(enemy.facing.x * 0.6, 0.05, enemy.facing.z * 0.6));
        this.emitFloatText(hitPos.clone().add(new THREE.Vector3(0, 0.95, 0)), `BLOK ${absorbed}`, '#9fd8ff', false);
        this.sound.playShieldClank();
        this.spawnParticles(shieldPos, 0xbfe4ff, 7, 6.0);
        this.spawnRing(shieldPos, 0x9fd8ff, 1.8, 0.16, enemy.facing.clone());
        applyKnockbackToRagdoll(enemy, dir, knockbackSpeed * 0.3, 1.2, 0.8);
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.13);
        this.hitstopTimer = Math.max(this.hitstopTimer, 0.016);
        if (enemy.shieldHp <= 0) this.breakShield(enemy, shieldPos, dir);
        if (enemy.hp <= 0 && !enemy.dead) this.killEnemy(enemy);
        return;
      }
    }

    // Check 2 full Exception Reactions: Thermal Shock (Ateş<->Buz) & Eclipse (Işık<->Boşluk)!
    let triggerThermal = false;
    let triggerEclipse = false;

    if (spell.essence === 'fire') {
      if (enemy.frostTimer > 0) {
        triggerThermal = true;
        enemy.frostTimer = 0;
      }
      enemy.burnTimer = 3.2;
    } else if (spell.essence === 'frost') {
      if (enemy.burnTimer > 0) {
        triggerThermal = true;
        enemy.burnTimer = 0;
      }
      enemy.frostTimer = 3.8;
    } else if (spell.essence === 'void') {
      if (enemy.lightTimer > 0) {
        triggerEclipse = true;
        enemy.lightTimer = 0;
      }
      enemy.voidTimer = 3.4;
    } else if (spell.essence === 'light') {
      if (enemy.voidTimer > 0) {
        triggerEclipse = true;
        enemy.voidTimer = 0;
      }
      enemy.lightTimer = 3.4;
    }

    // Boşluk işareti: işaretli düşman her vuruşta %20 fazla hasar alır
    // Işık işareti: işaretli düşman %15 fazla hasar alır, ölünce kutsal patlama yapar
    let markMult = 1;
    if (enemy.voidTimer > 0 && spell.essence !== 'void') markMult *= 1.2;
    if (enemy.lightTimer > 0 && spell.essence !== 'light') markMult *= 1.15;
    const dmg = Math.round(damage * markMult);

    this.dealDamageToEnemy(enemy, dmg, hitPos);
    let stunAmt = isWarden
      ? (spell.essence === 'frost' ? 1.0 : enemy.enraged ? 0.55 : 0.12)
      : (spell.essence === 'frost' ? 1.85 : 1.0);
    if (spell.essence === 'stone') stunAmt += isWarden ? 0.25 : 0.6;
    enemy.stunTimer = Math.max(enemy.stunTimer, stunAmt);
    if (!isWarden && enemy.archetype !== 'bomber') enemy.windupTimer = 0;
    this.hitMarker = 1;

    const heavy = spell.seal === 'heavyMass';
    this.emitFloatText(hitPos.clone().add(new THREE.Vector3(0, 0.9, 0)), `${dmg}`, essDef.color, dmg >= 40);
    // Kaya özü: ağır, yıkıcı geri itme
    const knock = knockbackSpeed * (spell.essence === 'stone' ? 1.4 : 1);
    applyKnockbackToRagdoll(enemy, dir, knock, heavy ? 4.4 : spell.essence === 'stone' ? 3.4 : 2.8, heavy ? 3.2 : 1.6);
    this.spawnParticles(hitPos, essDef.emissive, 10, 7.5);
    this.sound.playEssenceHit(spell.essence, dmg >= 40 ? 1.3 : 1);
    // Öz başına imza parçacıkları
    if (spell.essence === 'fire') this.spawnParticles(hitPos, 0xff8a2b, 7, 5.5);
    else if (spell.essence === 'frost') this.spawnParticles(hitPos, 0xbfefff, 7, 4.4);
    else if (spell.essence === 'void') this.spawnParticles(hitPos, 0xc88fff, 7, 4.0);
    else if (spell.essence === 'light') this.spawnParticles(hitPos, 0xffea8a, 7, 4.8);
    else if (spell.essence === 'stone') {
      this.spawnParticles(hitPos, 0xc48f5a, 9, 5.2);
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.24);
    } else if (spell.essence === 'lightning') this.spawnParticles(hitPos, 0x9fe4ff, 8, 8.6);

    // Vuruş hissi: güçlü vuruşta kısa donma + kamera tepmesi
    this.hitstopTimer = Math.max(this.hitstopTimer, heavy || dmg >= 40 ? 0.034 : 0.016);
    this.punchCamera(0.28 + Math.min(0.4, dmg / 140), (Math.random() - 0.5) * 0.8);

    // Yıldırım özü: yakındaki en yakın düşmana şimşek atlar (%35 hasar)
    if (spell.essence === 'lightning' && allowChain) {
      let best: RagdollEnemy | null = null;
      let bestPos: THREE.Vector3 | null = null;
      let bestD = 6.5;
      for (const other of this.enemies) {
        if (other.dead || other.id === enemy.id) continue;
        const ot = other.torso.body.translation();
        const oPos = new THREE.Vector3(ot.x, ot.y, ot.z);
        const d = oPos.distanceTo(hitPos);
        if (d < bestD) {
          bestD = d;
          best = other;
          bestPos = oPos;
        }
      }
      if (best && bestPos) {
        this.spawnBeam(hitPos, bestPos, 0x9fe4ff);
        this.spawnBeam(
          hitPos.clone().add(new THREE.Vector3((Math.random() - 0.5) * 0.8, (Math.random() - 0.5) * 0.8, (Math.random() - 0.5) * 0.8)),
          bestPos,
          0xffffff
        );
        this.sound.playZap();
        this.triggerFlashLight(bestPos, 0x9fe4ff, 24, 0.12);
        this.applySpellHit(best, spell, damage * 0.35, bestPos.clone().sub(hitPos).normalize(), knockbackSpeed * 0.4, false);
      }
    }

    // Link Chain seal jumps to nearby enemies (1 + seviye hedef)!
    if (allowChain && spell.seal === 'linkChain') {
      const maxTargets = 1 + (this.save.sealBoons['linkChain'] ?? 0);
      const cands: { other: RagdollEnemy; pos: THREE.Vector3; d: number }[] = [];
      for (const other of this.enemies) {
        if (other.dead || other.id === enemy.id) continue;
        const ot = other.torso.body.translation();
        const oPos = new THREE.Vector3(ot.x, ot.y, ot.z);
        const d = oPos.distanceTo(hitPos);
        if (d < 7.5) cands.push({ other, pos: oPos, d });
      }
      cands.sort((a, b) => a.d - b.d);
      for (const c of cands.slice(0, maxTargets)) {
        this.spawnBeam(hitPos, c.pos, essDef.emissive);
        this.applySpellHit(c.other, spell, damage * 0.65, c.pos.clone().sub(hitPos).normalize(), knockbackSpeed * 0.7, false);
      }
    }

    if (triggerThermal) this.executeThermalShock(hitPos);
    if (triggerEclipse) this.executeEclipse(hitPos);

    if (enemy.hp <= 0 && !enemy.dead) this.killEnemy(enemy);
  }

  private executeThermalShock(center: THREE.Vector3): void {
    this.sound.playThermalShock();
    this.showBanner('TERMAL ŞOK!', 1.25);
    this.emitFloatText(center.clone().add(new THREE.Vector3(0, 1.4, 0)), 'TERMAL ŞOK!', '#5ef2ff', true);
    this.hitstopTimer = Math.max(this.hitstopTimer, 0.08);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.42);
    this.triggerFlashLight(center, 0x5ef2ff, 34, 0.25);

    this.spawnRing(center, 0x5ef2ff, 8.2, 0.44);
    this.spawnRing(center.clone().add(new THREE.Vector3(0, 0.2, 0)), 0xff6429, 7.2, 0.35);
    this.spawnParticles(center, 0xffffff, 22, 11);
    this.spawnParticles(center, 0xff6429, 16, 10);

    for (const other of this.enemies) {
      if (other.dead) continue;
      const ot = other.torso.body.translation();
      const dVec = new THREE.Vector3(ot.x - center.x, 0, ot.z - center.z);
      if (dVec.length() > 8.5) continue;
      const out = dVec.length() > 0.05 ? dVec.normalize() : new THREE.Vector3(1, 0, 0);
      this.dealDamageToEnemy(other, 55, new THREE.Vector3(ot.x, ot.y, ot.z));
      other.stunTimer = 2.1;
      applyKnockbackToRagdoll(other, out, 18.5, 4.8, 3.6);
      if (other.hp <= 0 && !other.dead) this.killEnemy(other);
    }
  }

  private executeEclipse(center: THREE.Vector3): void {
    this.sound.playThermalShock();
    this.showBanner('TUTULMA!', 1.25);
    this.emitFloatText(center.clone().add(new THREE.Vector3(0, 1.4, 0)), 'TUTULMA!', '#ffd97d', true);
    this.hitstopTimer = Math.max(this.hitstopTimer, 0.08);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.4);
    this.triggerFlashLight(center, 0xa65eff, 36, 0.28);

    this.spawnRing(center, 0xa65eff, 8.5, 0.45);
    this.spawnRing(center.clone().add(new THREE.Vector3(0, 0.25, 0)), 0xffd97d, 6.2, 0.32);

    for (const other of this.enemies) {
      if (other.dead) continue;
      const ot = other.torso.body.translation();
      const dVec = new THREE.Vector3(center.x - ot.x, 0, center.z - ot.z);
      if (dVec.length() > 9.5) continue;
      const pull = dVec.length() > 0.05 ? dVec.normalize() : new THREE.Vector3(0, 0, 1);
      this.dealDamageToEnemy(other, 52, new THREE.Vector3(ot.x, ot.y, ot.z));
      other.stunTimer = 2.0;
      applyKnockbackToRagdoll(other, pull, 15.0, 3.6, 2.8);
      if (other.hp <= 0 && !other.dead) this.killEnemy(other);
    }
  }

  private killEnemy(enemy: RagdollEnemy): void {
    if (enemy.dead) return;
    enemy.dead = true;
    this.save.kills += 1;
    const t = enemy.torso.body.translation();
    const pos = new THREE.Vector3(t.x, t.y, t.z);
    if (enemy.archetype === 'warden') {
      enemy.deadTimer = 4.6;
      this.save.embers += 25;
      this.warden = null;
      if (this.bossTelegraph) this.bossTelegraph.visible = false;
      this.sound.playBossSlam(1.5);
      this.sound.playKill();
      this.showBanner(`${this.floorTheme.wardenName} DEVRİLDİ!`, 2.2);
      this.spawnParticles(pos, 0xffd97d, 26, 11);
      this.spawnRing(new THREE.Vector3(t.x, 0.15, t.z), 0xffd97d, 9, 0.55);
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.6);
      this.hitstopTimer = Math.max(this.hitstopTimer, 0.12);
      this.punchCamera(1.1, 0);
      return;
    }

    // Işık işaretli düşman ölünce kutsal patlama (4m içinde 22 hasar)
    if (enemy.lightTimer > 0) {
      this.sound.playLightBurst();
      this.spawnRing(new THREE.Vector3(t.x, 0.2, t.z), 0xffea8a, 8.2, 0.36);
      this.spawnParticles(pos, 0xffea8a, 16, 9);
      this.triggerFlashLight(pos, 0xffea8a, 30, 0.22);
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.26);
      for (const other of this.enemies) {
        if (other.dead || other.id === enemy.id) continue;
        const ot = other.torso.body.translation();
        const dVec = new THREE.Vector3(ot.x - t.x, 0, ot.z - t.z);
        const d = dVec.length();
        if (d > 4.0) continue;
        const out = d > 0.05 ? dVec.normalize() : new THREE.Vector3(1, 0, 0);
        this.dealDamageToEnemy(other, 22, new THREE.Vector3(ot.x, ot.y, ot.z));
        other.stunTimer = Math.max(other.stunTimer, 0.9);
        applyKnockbackToRagdoll(other, out, 11, 3.0, 2.0);
        this.emitFloatText(new THREE.Vector3(ot.x, ot.y + 0.8, ot.z), '22', '#ffea8a', false);
        if (other.hp <= 0 && !other.dead) this.killEnemy(other);
      }
    }

    // Bomber ölünce fitili ateşlenir: gecikmesiz patlar (menzildeyse oyuncuyu da yakar)
    if (enemy.archetype === 'bomber') {
      enemy.deadTimer = 3.2;
      this.save.embers += 2;
      this.explodeBomber(enemy);
      return;
    }

    enemy.deadTimer = 3.6;
    this.save.embers += 3;
    this.spawnParticles(pos, 0xff4500, 12, 6.5);
    this.spawnParticles(pos, enemy.accentHex, 6, 8.5);
    this.sound.playKill();
    // Ölüm hissi: kısa donma, hafif geri itme, kamera tepmesi
    this.hitstopTimer = Math.max(this.hitstopTimer, 0.05);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.16);
    this.punchCamera(0.55, 0);
    const away = new THREE.Vector3(t.x - this.playerPos.x, 0, t.z - this.playerPos.z);
    if (away.lengthSq() < 0.01) away.set(0, 0, 1);
    away.normalize();
    applyKnockbackToRagdoll(enemy, away, 9.5, 4.2, 3.4);
  }

  /** Shielder kalkanını kırar: metalik şangırtı, parçalar, sersemletme. */
  private breakShield(enemy: RagdollEnemy, pos: THREE.Vector3, dir: THREE.Vector3): void {
    enemy.shieldBroken = true;
    enemy.shieldHp = 0;
    enemy.stunTimer = Math.max(enemy.stunTimer, 1.4);
    this.sound.playShieldBreak();
    this.showBanner('KALKAN KIRILDI!', 1.1);
    this.emitFloatText(pos.clone().add(new THREE.Vector3(0, 0.7, 0)), 'KALKAN KIRILDI!', '#ffd166', true);
    this.spawnParticles(pos, 0x9fd8ff, 20, 9.5);
    this.spawnParticles(pos, 0xffd166, 10, 7.5);
    this.spawnRing(pos, 0xffd166, 4.2, 0.3);
    this.triggerFlashLight(pos, 0xffd166, 26, 0.18);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.34);
    this.hitstopTimer = Math.max(this.hitstopTimer, 0.07);
    this.punchCamera(0.8, 0);
    applyKnockbackToRagdoll(enemy, dir, 12, 3.0, 2.6);
  }

  /**
   * Bomber patlaması: 3.5m yarıçapta oyuncuya ve diğer düşmanlara hasar verir.
   * Mükemmel zamanlı blok (parry penceresi) patlamayı savuşturur ve bomber'ı sersemletir.
   * @returns patlama gerçekleştiyse true (parry ile iptal edildiyse false)
   */
  private explodeBomber(enemy: RagdollEnemy): boolean {
    if (enemy.exploded) return false;
    const t = enemy.torso.body.translation();
    const pos = new THREE.Vector3(t.x, t.y, t.z);
    const RADIUS = 3.5;
    const toPlayer = new THREE.Vector3(this.playerPos.x - pos.x, 0, this.playerPos.z - pos.z);
    const pd = toPlayer.length();

    // Parry: canlı bomber'ın patlaması mükemmel blokla savuşturulabilir
    if (!enemy.dead && pd < RADIUS && this.blocking && this.parryWindow > 0) {
      enemy.stunTimer = Math.max(enemy.stunTimer, 2.5);
      enemy.attackCooldown = 2.0;
      enemy.windupTimer = 0;
      const away = pd > 0.1 ? toPlayer.clone().multiplyScalar(-1).normalize() : new THREE.Vector3(0, 0, -1);
      applyKnockbackToRagdoll(enemy, away, 17, 3.6, 2.8);
      this.sound.playParry();
      this.showBanner('PATLAMA SAVUŞTURULDU!', 1.2);
      this.emitFloatText(pos.clone().add(new THREE.Vector3(0, 1.2, 0)), 'PARRY!', '#ffd97d', true);
      this.hitstopTimer = Math.max(this.hitstopTimer, 0.085);
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.32);
      this.spawnRing(this.playerPos.clone().add(new THREE.Vector3(0, -1.2, 0)).addScaledVector(away, -1.4), 0xffd97d, 5.5, 0.32);
      this.dealDamageToEnemy(enemy, 30, pos);
      if (enemy.hp <= 0 && !enemy.dead) this.killEnemy(enemy);
      return false;
    }

    enemy.exploded = true;
    this.sound.playBomberExplode();
    this.spawnRing(new THREE.Vector3(t.x, 0.2, t.z), 0xff7a1a, RADIUS * 2.1, 0.34);
    this.spawnRing(new THREE.Vector3(t.x, 0.26, t.z), 0xffe066, RADIUS * 1.3, 0.24);
    this.spawnParticles(pos, 0xff7a1a, 22, 11);
    this.spawnParticles(pos, 0x2a1a14, 12, 7);
    this.triggerFlashLight(pos, 0xff8a2b, 40, 0.24);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.5);
    this.hitstopTimer = Math.max(this.hitstopTimer, 0.06);
    this.punchCamera(0.95, 0);

    if (pd < RADIUS) {
      const falloff = 1 - (pd / RADIUS) * 0.45;
      this.damagePlayer(Math.round(16 * falloff), this.blocking);
      this.damageFlash = Math.max(this.damageFlash, 0.55);
      if (pd > 0.1) this.knockPlayer(toPlayer.clone().normalize(), 10);
      this.punchCamera(1.0, (Math.random() - 0.5) * 2);
    }

    // Zincirleme: menzildeki diğer düşmanlar da hasar alır (bomber'ların fitilini hızlandırır)
    for (const other of this.enemies) {
      if (other.dead || other.id === enemy.id) continue;
      const ot = other.torso.body.translation();
      const dVec = new THREE.Vector3(ot.x - t.x, 0, ot.z - t.z);
      const d = dVec.length();
      if (d > RADIUS) continue;
      const out = d > 0.05 ? dVec.normalize() : new THREE.Vector3(1, 0, 0);
      this.dealDamageToEnemy(other, 34, new THREE.Vector3(ot.x, ot.y, ot.z));
      other.stunTimer = Math.max(other.stunTimer, 1.2);
      applyKnockbackToRagdoll(other, out, 14, 3.4, 2.4);
      this.emitFloatText(new THREE.Vector3(ot.x, ot.y + 0.8, ot.z), '34', '#ff9a4a', false);
      if (other.hp <= 0 && !other.dead) this.killEnemy(other);
      else if (other.archetype === 'bomber' && !other.exploded && other.windupTimer <= 0) {
        other.windupTimer = 0.14;
        other.attackCooldown = 0;
      }
    }
    return true;
  }

  // ───────────────────────── ODA / KAT SİSTEMİ ─────────────────────────

  private formPower(formId: SpellFormId): number {
    return formBoonPower(this.save.formBoons[formId] ?? 0);
  }

  private formCdMult(formId: SpellFormId): number {
    return formBoonCooldownMult(this.save.formBoons[formId] ?? 0) * (this.save.cooldownMult || 1);
  }

  private sealPower(sealId: SpellSealId): number {
    return sealBoonPower(this.save.sealBoons[sealId] ?? 0);
  }

  private enterRoom(cleared: boolean): void {
    this.clearCombatEntities();
    this.clearRoomProps();
    this.rewardChoices = null;
    this.forgeOpen = false;
    this.forgeOffers = null;
    this.paused = false;
    this.roomClearDelay = 0;
    this.roomHadEnemies = false;
    this.playerPos.set(0, 1.72, 9.5);
    this.playerVel.set(0, 0, 0);
    this.playerKnockTimer = 0;
    this.bashTimer = 0;
    this.blocking = false;
    this.yaw = 0;
    this.pitch = 0;
    if (this.heldProp) {
      this.heldProp.held = false;
      this.heldProp.body.setGravityScale(1, true);
      this.heldProp = null;
    }
    this.arena.resetThrowables();
    this.roomPlan = buildFloorPlan(this.save.floorSeed, this.save.floor, this.save.loopCount);
    this.save.room = Math.max(1, Math.min(this.roomPlan.length, this.save.room));
    this.roomKind = this.roomPlan[this.save.room - 1];
    this.floorTheme = getFloorTheme(this.save.floor);
    this.arena.applyTheme(this.floorTheme);
    this.gateOpen = false;
    this.arena.gate.setOpen(false, true);
    this.save.roomCleared = cleared;
    this.setupRoom(cleared);
    if (cleared) {
      this.gateOpen = true;
      this.save.roomCleared = true;
      this.arena.gate.setOpen(true, true);
    }
    saveRunSave(this.save);
    const info = ROOM_KINDS[this.roomKind];
    this.showBanner(`${getFloorName(this.save.floor)} · ${this.save.room}/${this.roomPlan.length} · ${info.label}`, 2.3);
  }

  private setupRoom(cleared: boolean): void {
    switch (this.roomKind) {
      case 'combat':
        if (!cleared) this.spawnCombatWave();
        break;
      case 'boss':
        if (!cleared) this.spawnWarden();
        break;
      case 'altar':
        this.buildRoomProp('altar', cleared, 0, -3.2);
        break;
      case 'deal':
        this.buildRoomProp('deal', cleared, 0, -3.2);
        break;
      case 'forge':
        this.buildRoomProp('forge', cleared, 0, -3.2);
        break;
      case 'secret':
        this.buildRoomProp('secret', cleared, 0, -3.2);
        break;
    }
  }

  private spawnCombatWave(): void {
    const floor = this.save.floor;
    const room = this.save.room;
    const total = Math.min(7, 3 + Math.floor((floor - 1) * 0.6 + room * 0.4) + this.save.loopCount);
    const scaleMult = this.enemyScaleMult();
    const weights = this.floorTheme.enemyWeights;
    const totalW = weights.runner + weights.brute + weights.caster + weights.bomber + weights.shielder;
    const rng = mulberry32(hashSeed(this.save.floorSeed, floor, room, 9));
    const pick = (): EnemyArchetype => {
      const x = rng() * totalW;
      if (x < weights.runner) return 'runner';
      if (x < weights.runner + weights.brute) return 'brute';
      if (x < weights.runner + weights.brute + weights.caster) return 'caster';
      if (x < weights.runner + weights.brute + weights.caster + weights.bomber) return 'bomber';
      return 'shielder';
    };
    const kinds: EnemyArchetype[] = [];
    for (let i = 0; i < total; i++) kinds.push(pick());
    // Uzman garantisi: ilk odalardan sonra en az bir kalkanlı ve bir bombacı bulunur
    if (total >= 4 && floor + room >= 3) {
      if (!kinds.includes('shielder')) kinds[total - 1] = 'shielder';
      if (!kinds.includes('bomber')) kinds[0] = 'bomber';
    }
    for (let i = 0; i < total; i++) {
      const angle = (i / total) * Math.PI * 1.35 - Math.PI * 0.675;
      const radius = 5.6 + (i % 2) * 3.4;
      const pos = new THREE.Vector3(Math.sin(angle) * radius, 0.1, -Math.cos(angle) * radius * 0.85 - 2.0);
      this.enemies.push(createRagdollEnemy(this.scene, RAPIER, this.world, pos, kinds[i], scaleMult));
    }
    this.roomHadEnemies = true;
  }

  private enemyScaleMult(): number {
    return 1 + (this.save.floor - 1) * 0.14 + this.save.loopCount * 0.3;
  }

  private spawnWarden(): void {
    const floor = this.save.floor;
    const scaleMult = 1 + (floor - 1) * 0.12 + this.save.loopCount * 0.35;
    const pos = new THREE.Vector3(0, 0.1, -6.2);
    const w = createRagdollEnemy(this.scene, RAPIER, this.world, pos, 'warden', scaleMult);
    w.attackCooldown = 1.8;
    this.enemies.push(w);
    this.warden = w;
    this.roomHadEnemies = true;
    this.ensureBossTelegraph();
  }

  private buildAltarChoices(): RewardOption[] {
    const choices: RewardOption[] = [];
    const locked = LOCKED_ESSENCE_POOL.filter((e) => !this.save.unlockedEssences.includes(e));
    if (locked.length > 0) {
      const next = locked[0];
      const def = ESSENCE_MAP[next];
      choices.push({
        id: 'altar-essence',
        tag: 'ÖZ',
        title: `YENİ ÖZ: ${def.nameTr}`,
        desc: `${def.hour} dilimi açılır — Craft'ta kullanılabilir`,
        accent: def.color,
        apply: () => {
          if (!this.save.unlockedEssences.includes(next)) this.save.unlockedEssences.push(next);
        },
      });
    } else {
      choices.push({
        id: 'altar-dmg',
        tag: 'ÖZ',
        title: 'ÖZ AŞISI',
        desc: '+%15 tüm büyü ve melee hasarı',
        accent: '#ffd97d',
        apply: () => {
          this.save.damageMult = r2(this.save.damageMult + 0.15);
        },
      });
    }
    const formIds = SPELL_FORMS.map((f) => f.id);
    const fId = formIds[Math.floor(Math.random() * formIds.length)];
    choices.push({
      id: 'altar-form',
      tag: 'FORM',
      title: `USTALIK: ${SPELL_FORM_MAP[fId].nameTr}`,
      desc: formBoonDesc(fId),
      accent: '#5ef2ff',
      apply: () => {
        this.save.formBoons[fId] = (this.save.formBoons[fId] ?? 0) + 1;
      },
    });
    const sealIds = SPELL_SEALS.map((s) => s.id);
    const sId = sealIds[Math.floor(Math.random() * sealIds.length)];
    choices.push({
      id: 'altar-seal',
      tag: 'MÜHÜR',
      title: `USTALIK: ${SPELL_SEAL_MAP[sId].nameTr}`,
      desc: sealBoonDesc(sId),
      accent: '#a65eff',
      apply: () => {
        this.save.sealBoons[sId] = (this.save.sealBoons[sId] ?? 0) + 1;
      },
    });
    return choices;
  }

  private buildDealChoices(): RewardOption[] {
    const brokenNow = this.save.wheelBroken;
    return [
      {
        id: 'deal-blood',
        tag: 'BEDEL',
        title: 'KAN BEDELİ',
        desc: '+%35 hasar · −25 maksimum can',
        accent: '#d92638',
        apply: () => {
          this.save.damageMult = r2(this.save.damageMult + 0.35);
          this.save.maxHp = Math.max(40, this.save.maxHp - 25);
          this.save.hp = Math.min(this.save.hp, this.save.maxHp);
        },
      },
      {
        id: 'deal-wheel',
        tag: 'BEDEL',
        title: brokenNow ? 'KIRIK DAİRE' : 'DAİREYİ KIR',
        desc: brokenNow ? '+%20 savurma gücü' : 'Tüm öz çiftleri serbest · +%15 hasar',
        accent: '#a65eff',
        apply: () => {
          if (brokenNow) this.save.forceMult = r2(this.save.forceMult + 0.2);
          else {
            this.save.wheelBroken = true;
            this.save.damageMult = r2(this.save.damageMult + 0.15);
          }
        },
      },
      {
        id: 'deal-oath',
        tag: 'BEDEL',
        title: 'AVCI YEMİNİ',
        desc: 'Düşmanlar +%15 hız · sana +%25 savurma, +%15 hasar',
        accent: '#ff9b38',
        apply: () => {
          this.save.enemySpeedMult = r2(this.save.enemySpeedMult + 0.15);
          this.save.forceMult = r2(this.save.forceMult + 0.25);
          this.save.damageMult = r2(this.save.damageMult + 0.15);
        },
      },
      {
        id: 'deal-refuse',
        tag: 'RED',
        title: 'REDDET',
        desc: '+15 can kazan, hiçbir bedel ödeme',
        accent: '#9e95ad',
        apply: () => {
          this.save.hp = Math.min(this.save.maxHp, this.save.hp + 15);
        },
      },
    ];
  }

  private buildSecretChoices(): RewardOption[] {
    const pool: RewardOption[] = [
      {
        id: 'relic-time',
        tag: 'ESER',
        title: 'ZAMAN KIYMIĞI',
        desc: 'Tüm bekleme süreleri −%20',
        accent: '#5ef2ff',
        apply: () => {
          this.save.cooldownMult = r2(this.save.cooldownMult * 0.8);
          this.save.relics.push('timeShard');
        },
      },
      {
        id: 'relic-ember',
        tag: 'ESER',
        title: 'KADİM KOR',
        desc: '+%25 tüm büyü ve melee hasarı',
        accent: '#ff6429',
        apply: () => {
          this.save.damageMult = r2(this.save.damageMult + 0.25);
          this.save.relics.push('ancientEmber');
        },
      },
      {
        id: 'relic-bone',
        tag: 'ESER',
        title: 'KEMİK ZIRH',
        desc: 'Alınan hasar −%20',
        accent: '#d4ccb8',
        apply: () => {
          this.save.damageTakenMult = r2(this.save.damageTakenMult * 0.8);
          this.save.relics.push('boneArmor');
        },
      },
    ];
    const shuffled = pool.sort(() => Math.random() - 0.5);
    return shuffled.slice(0, this.save.loopCount > 0 ? 3 : 2);
  }

  private buildBossRewards(): RewardOption[] {
    const formIds = SPELL_FORMS.map((f) => f.id);
    const sealIds = SPELL_SEALS.map((s) => s.id);
    return [
      {
        id: 'boss-fury',
        tag: 'MUHAFIZ ÖDÜLÜ',
        title: 'KADİM ÖFKE',
        desc: '+%30 hasar · +%15 savurma gücü',
        accent: '#ff6429',
        apply: () => {
          this.save.damageMult = r2(this.save.damageMult + 0.3);
          this.save.forceMult = r2(this.save.forceMult + 0.15);
        },
      },
      {
        id: 'boss-heart',
        tag: 'MUHAFIZ ÖDÜLÜ',
        title: 'MUHAFIZ KALBİ',
        desc: '+30 maks can · tam iyileşme · −%15 alınan hasar',
        accent: '#ffd97d',
        apply: () => {
          this.save.maxHp += 30;
          this.save.hp = this.save.maxHp;
          this.save.damageTakenMult = r2(this.save.damageTakenMult * 0.85);
        },
      },
      {
        id: 'boss-mastery',
        tag: 'MUHAFIZ ÖDÜLÜ',
        title: 'USTALIK',
        desc: 'Rastgele bir Form ve bir Mühür +1 seviye',
        accent: '#a65eff',
        apply: () => {
          const fId = formIds[Math.floor(Math.random() * formIds.length)];
          const sId = sealIds[Math.floor(Math.random() * sealIds.length)];
          this.save.formBoons[fId] = (this.save.formBoons[fId] ?? 0) + 1;
          this.save.sealBoons[sId] = (this.save.sealBoons[sId] ?? 0) + 1;
        },
      },
    ];
  }

  private buildForgeOffers(): ForgeOffer[] {
    const embers = this.save.embers;
    const mk = (id: string, title: string, desc: string, cost: number, accent: string): ForgeOffer => ({
      id,
      title,
      desc,
      cost,
      accent,
      affordable: embers >= cost,
    });
    return [
      mk('forge-form', 'FORM DÖVME', 'Rastgele bir Form ustalığı +1', 12, '#5ef2ff'),
      mk('forge-seal', 'MÜHÜR DÖVME', 'Rastgele bir Mühür ustalığı +1', 12, '#a65eff'),
      mk('forge-heal', 'KIZIL SU', '+35 can yeniler', 8, '#ffd97d'),
      mk('forge-dmg', 'KOR AŞILAMA', '+%10 tüm hasar', 15, '#ff6429'),
    ];
  }

  private buildRoomProp(kind: RoomKind, used: boolean, x: number, z: number): void {
    this.roomPropPos = new THREE.Vector3(x, 0, z);
    const accentHex = kind === 'altar' ? 0xffd97d : kind === 'deal' ? 0xd92638 : kind === 'forge' ? 0xff9b38 : 0xa65eff;
    const stoneMat = new THREE.MeshStandardMaterial({ color: used ? 0x2a2630 : 0x3a3444, roughness: 0.72, metalness: 0.28 });
    const glowMat = new THREE.MeshBasicMaterial({ color: used ? 0x3a3444 : accentHex });
    const g = this.roomPropGroup;

    const base = new THREE.Mesh(new THREE.CylinderGeometry(1.05, 1.35, 0.9, 8), stoneMat);
    base.position.set(x, 0.45, z);
    g.add(base);
    const top = new THREE.Mesh(new THREE.CylinderGeometry(0.85, 1.05, 0.28, 8), stoneMat);
    top.position.set(x, 1.02, z);
    g.add(top);

    if (kind === 'deal') {
      const obelisk = new THREE.Mesh(new THREE.BoxGeometry(0.62, 2.3, 0.62), stoneMat);
      obelisk.position.set(x, 2.25, z);
      g.add(obelisk);
      const crack = new THREE.Mesh(new THREE.BoxGeometry(0.14, 1.9, 0.66), glowMat);
      crack.position.set(x, 2.25, z);
      g.add(crack);
    } else if (kind === 'forge') {
      const anvil = new THREE.Mesh(new THREE.BoxGeometry(1.5, 0.4, 0.85), stoneMat);
      anvil.position.set(x, 1.55, z);
      g.add(anvil);
      const ember = new THREE.Mesh(new THREE.OctahedronGeometry(0.34, 0), glowMat);
      ember.position.set(x, 1.25, z + 0.02);
      g.add(ember);
      this.roomPropSpinner = ember;
      this.roomPropSpinBaseY = 1.25;
    } else if (kind === 'secret') {
      const crystal = new THREE.Mesh(new THREE.DodecahedronGeometry(0.46, 0), glowMat);
      crystal.position.set(x, 2.0, z);
      g.add(crystal);
      this.roomPropSpinner = crystal;
      this.roomPropSpinBaseY = 2.0;
    } else {
      const orb = new THREE.Mesh(new THREE.OctahedronGeometry(0.44, 1), glowMat);
      orb.position.set(x, 1.95, z);
      g.add(orb);
      this.roomPropSpinner = orb;
      this.roomPropSpinBaseY = 1.95;
    }

    if (kind === 'altar' || kind === 'secret') {
      for (let i = 0; i < 3; i++) {
        const a = (i / 3) * Math.PI * 2;
        const shard = new THREE.Mesh(new THREE.OctahedronGeometry(0.14, 0), glowMat);
        shard.position.set(x + Math.cos(a) * 1.15, 1.55 + i * 0.22, z + Math.sin(a) * 1.15);
        g.add(shard);
      }
    }

    const ringMat = new THREE.MeshBasicMaterial({
      color: accentHex,
      transparent: true,
      opacity: used ? 0.08 : 0.28,
      side: THREE.DoubleSide,
    });
    const ring = new THREE.Mesh(new THREE.RingGeometry(2.5, 2.85, 44), ringMat);
    ring.rotation.x = -Math.PI / 2;
    ring.position.set(x, 0.03, z);
    g.add(ring);

    if (!used) {
      const light = new THREE.PointLight(accentHex, 13, 15, 1.6);
      light.position.set(x, 2.6, z);
      g.add(light);
      this.roomPropLight = light;
      this.roomPropBaseLight = 13;
    }
  }

  private clearRoomProps(): void {
    for (const child of [...this.roomPropGroup.children]) {
      child.traverse((obj) => {
        const mesh = obj as THREE.Mesh;
        if (mesh.isMesh) {
          mesh.geometry.dispose();
          const mat = mesh.material;
          if (Array.isArray(mat)) mat.forEach((m) => m.dispose());
          else mat.dispose();
        }
      });
      this.roomPropGroup.remove(child);
    }
    this.roomPropPos = null;
    this.roomPropLight = null;
    this.roomPropSpinner = null;
    this.roomPropBaseLight = 0;
  }

  private updateRoomPropsAnim(dt: number, elapsed: number): void {
    if (this.roomPropSpinner) {
      this.roomPropSpinner.rotation.y += dt * 1.3;
      this.roomPropSpinner.position.y = this.roomPropSpinBaseY + Math.sin(elapsed * 2.0) * 0.12;
    }
    if (this.roomPropLight) {
      this.roomPropLight.intensity = this.roomPropBaseLight * (0.82 + 0.18 * Math.sin(elapsed * 4.1));
    }
  }

  private markRoomCleared(): void {
    this.save.roomCleared = true;
    if (!this.gateOpen) {
      this.gateOpen = true;
      this.arena.gate.setOpen(true, false);
      this.sound.playDoorOpen();
      this.showBanner(this.roomKind === 'boss' ? 'KAT GEÇİDİ AÇILDI!' : 'KAPI AÇILDI', 1.5);
    }
    saveRunSave(this.save);
  }

  private onRoomCleared(): void {
    this.roomClearDelay = 0;
    if (this.roomKind === 'boss') {
      this.rewardEyebrow = ROOM_KINDS.boss.eyebrow;
      this.rewardTitle = `${this.floorTheme.wardenName} DÜŞTÜ`;
      this.rewardChoices = this.buildBossRewards();
      this.paused = true;
      this.sound.playRoomClear();
      saveRunSave(this.save);
      return;
    }
    this.save.embers += 6;
    this.sound.playEmber();
    this.markRoomCleared();
  }

  private openRoomReward(): void {
    if (this.rewardChoices || this.gameOver) return;
    if (this.roomKind === 'altar') {
      this.rewardEyebrow = ROOM_KINDS.altar.eyebrow;
      this.rewardTitle = 'SUNAK SEÇİMİ';
      this.rewardChoices = this.buildAltarChoices();
    } else if (this.roomKind === 'deal') {
      this.rewardEyebrow = ROOM_KINDS.deal.eyebrow;
      this.rewardTitle = 'LANETLİ ANLAŞMA';
      this.rewardChoices = this.buildDealChoices();
    } else if (this.roomKind === 'secret') {
      this.rewardEyebrow = ROOM_KINDS.secret.eyebrow;
      this.rewardTitle = 'KADİM ESER';
      this.rewardChoices = this.buildSecretChoices();
    } else {
      return;
    }
    this.paused = true;
    this.sound.playAltar();
  }

  private openForge(): void {
    if (this.forgeOpen || this.gameOver) return;
    this.forgeOpen = true;
    this.forgeOffers = this.buildForgeOffers();
    this.paused = true;
    this.sound.playAltar();
  }

  private updateRoomInteraction(): void {
    if (this.roomKind === 'combat' || this.roomKind === 'boss') return;
    if (this.save.roomCleared || this.rewardChoices || this.forgeOpen || this.gameOver) return;
    if (!this.roomPropPos) return;
    const d = Math.hypot(this.playerPos.x - this.roomPropPos.x, this.playerPos.z - this.roomPropPos.z);
    if (d > 3.5) return;
    if (this.roomKind === 'forge') this.openForge();
    else this.openRoomReward();
  }

  private startRoomTransition(): void {
    if (this.transitionPhase !== 'none') return;
    this.transitionPhase = 'out';
    this.transitionTimer = 0.42;
    this.blocking = false;
    this.bashTimer = 0;
    this.sound.playDoorOpen();
  }

  private advanceRoom(): void {
    if (this.roomKind === 'boss') {
      this.save.floor += 1;
      this.save.room = 1;
      this.save.loopCount = getLoopCount(this.save.floor);
      const heal = Math.round(this.save.maxHp * 0.15);
      this.save.hp = Math.min(this.save.maxHp, this.save.hp + heal);
    } else {
      this.save.room += 1;
    }
    this.save.roomCleared = false;
    this.enterRoom(false);
  }

  private computeDoorPrompt(): string {
    if (this.gameOver || this.transitionPhase !== 'none' || this.rewardChoices || this.forgeOpen) return '';
    if (this.gateOpen) {
      if (this.playerPos.z < -(this.arena.halfSize - 6.5) && Math.abs(this.playerPos.x) < 4.6) {
        return this.roomKind === 'boss' ? 'KAT GEÇİDİ — İLERLE' : 'KAPIYA GİR — İLERLE';
      }
      return this.roomKind === 'boss' ? 'KAT GEÇİDİ AÇIK — KUZEY KAPISINA GİT' : 'KAPI AÇIK — KUZEY KAPISINA GİT';
    }
    if (this.roomKind === 'altar') return 'SUNAK — YAKLAŞ';
    if (this.roomKind === 'deal') return 'BEDEL — YAKLAŞ';
    if (this.roomKind === 'forge') return 'OCAK — YAKLAŞ';
    if (this.roomKind === 'secret') return 'ESER — YAKLAŞ';
    return '';
  }

  // ───────────────────────── MUHAFIZ (MİNİ-BOSS) ─────────────────────────

  private ensureBossTelegraph(): THREE.Mesh {
    if (!this.bossTelegraph) {
      const mesh = new THREE.Mesh(
        new THREE.RingGeometry(0.9, 1.0, 48),
        new THREE.MeshBasicMaterial({ color: 0xff3b2f, transparent: true, opacity: 0.5, side: THREE.DoubleSide, depthWrite: false })
      );
      mesh.rotation.x = -Math.PI / 2;
      mesh.visible = false;
      this.scene.add(mesh);
      this.bossTelegraph = mesh;
    }
    return this.bossTelegraph;
  }

  private updateBossTelegraph(): void {
    const mesh = this.bossTelegraph;
    if (!mesh) return;
    const w = this.warden;
    if (!w || w.dead) {
      mesh.visible = false;
      return;
    }
    const t = w.torso.body.translation();
    const mat = mesh.material as THREE.MeshBasicMaterial;
    if (w.pattern === 'slam' && w.patternTimer > 0) {
      const radius = w.enraged ? 6.3 : 5.4;
      mesh.visible = true;
      mesh.position.set(t.x, 0.07, t.z);
      mesh.scale.setScalar(radius * (0.98 + 0.02 * Math.sin(this.elapsed * 18)));
      mat.opacity = 0.32 + 0.22 * Math.abs(Math.sin(this.elapsed * 9));
      mat.color.setHex(0xff3b2f);
    } else if (w.pattern === 'charge' && w.patternTimer > 0) {
      mesh.visible = true;
      mesh.position.set(t.x, 0.07, t.z);
      mesh.scale.setScalar(1.7 + 0.2 * Math.sin(this.elapsed * 22));
      mat.opacity = 0.55;
      mat.color.setHex(0xffe066);
    } else if (w.pattern === 'orb' && w.patternTimer > 0) {
      mesh.visible = true;
      mesh.position.set(t.x, 0.07, t.z);
      mesh.scale.setScalar(2.1);
      mat.opacity = 0.4;
      mat.color.setHex(0xa65eff);
    } else {
      mesh.visible = false;
    }
  }

  private updateWarden(e: RagdollEnemy, dt: number): void {
    const t = e.torso.body.translation();
    const v = e.torso.body.linvel();
    const toPlayer = new THREE.Vector3(this.playerPos.x - t.x, 0, this.playerPos.z - t.z);
    const dist = toPlayer.length();
    const esm = this.save.enemySpeedMult;
    const targetY = 1.32 * e.scale;
    const desiredVy = THREE.MathUtils.clamp((targetY - t.y) * 7.5, -5.5, 4.2);
    const slow = e.frostTimer > 0 ? 0.5 : 1;

    if (e.stunTimer > 0) {
      e.torso.body.setLinvel({ x: v.x * 0.9, y: THREE.MathUtils.lerp(v.y, desiredVy, dt * 6), z: v.z * 0.9 }, true);
      return;
    }

    if (e.pattern === 'slam' || e.pattern === 'orb') {
      e.windupTimer = 0.12;
      e.patternTimer -= dt * slow;
      e.torso.body.setLinvel({ x: v.x * 0.8, y: THREE.MathUtils.lerp(v.y, desiredVy, dt * 8), z: v.z * 0.8 }, true);
      const av0 = e.torso.body.angvel();
      e.torso.body.setAngvel({ x: av0.x * 0.78, y: av0.y * 0.78, z: av0.z * 0.78 }, true);
      if (e.patternTimer <= 0) {
        if (e.pattern === 'slam') this.executeWardenSlam(e, dist, toPlayer);
        else this.executeWardenOrbs(e, t);
      }
      return;
    }

    if (e.pattern === 'charge') {
      if (e.patternTimer > 0) {
        e.windupTimer = 0.12;
        e.patternTimer -= dt * slow;
        e.torso.body.setLinvel({ x: v.x * 0.8, y: THREE.MathUtils.lerp(v.y, desiredVy, dt * 8), z: v.z * 0.8 }, true);
        if (e.patternTimer <= 0) {
          const dir = new THREE.Vector3(this.playerPos.x - t.x, 0, this.playerPos.z - t.z);
          if (dir.lengthSq() < 0.01) dir.set(0, 0, 1);
          dir.normalize();
          e.chargeDir.copy(dir);
          e.chargeHit = false;
          e.patternTimer = -0.62;
          e.windupTimer = 0;
          this.sound.playBash();
          this.showBanner('HÜCUM!', 0.55);
        }
        return;
      }
      // Hücum aktif
      e.patternTimer += dt;
      const dashSpeed = (e.enraged ? 21 : 17) * esm;
      e.torso.body.setLinvel(
        { x: e.chargeDir.x * dashSpeed, y: THREE.MathUtils.lerp(v.y, desiredVy, dt * 8), z: e.chargeDir.z * dashSpeed },
        true
      );
      const av = e.torso.body.angvel();
      e.torso.body.setAngvel({ x: av.x * 0.7, y: av.y * 0.7, z: av.z * 0.7 }, true);

      if (!e.chargeHit && dist < 2.5) {
        e.chargeHit = true;
        const dmg = e.enraged ? 22 : 16;
        this.damagePlayer(dmg, this.blocking);
        this.knockPlayer(e.chargeDir, e.enraged ? 15 : 13);
        this.sound.playBossSlam(0.9);
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.4);
        e.pattern = 'none';
        e.patternTimer = 0;
        e.attackCooldown = e.enraged ? 1.0 : 1.35;
        return;
      }

      let crash = Math.abs(t.x) > this.arena.halfSize - 2.3 || Math.abs(t.z) > this.arena.halfSize - 2.3;
      if (!crash) {
        for (const p of this.arena.pillarPositions) {
          if (Math.hypot(t.x - p.x, t.z - p.y) < 2.55) {
            crash = true;
            break;
          }
        }
      }
      if (crash) {
        e.pattern = 'none';
        e.patternTimer = 0;
        e.attackCooldown = 1.5;
        e.stunTimer = 1.9;
        e.torso.body.setLinvel({ x: 0, y: 1.2, z: 0 }, true);
        this.dealDamageToEnemy(e, 42, new THREE.Vector3(t.x, t.y, t.z));
        this.sound.playWallSlam(1.6);
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.5);
        this.showBanner('MUHAFIZ DUVARA ÇARPTI!', 1.6);
        this.emitFloatText(new THREE.Vector3(t.x, t.y + 1.4, t.z), 'DUVAR +42', '#ffd97d', true);
        this.spawnParticles(new THREE.Vector3(t.x, t.y, t.z), 0xc9b5a0, 18, 9);
        if (e.hp <= 0) this.killEnemy(e);
        return;
      }
      if (e.patternTimer >= 0) {
        e.pattern = 'none';
        e.patternTimer = 0;
        e.attackCooldown = 1.3;
        if (dist < 4.4) {
          // Hücum ıskaladı: Muhafız oyuncunun içine gömülmesin, kısa bir geri savrulma
          e.torso.body.setLinvel({ x: -e.chargeDir.x * 6.5, y: 1.0, z: -e.chargeDir.z * 6.5 }, true);
        }
      }
      return;
    }

    // Boşta: oyuncuya doğru ağır adımlarla yaklaş
    e.windupTimer = 0;
    const chaseSpeed = (e.enraged ? 2.6 : 1.9) * slow * esm;
    let desiredVx = v.x * 0.85;
    let desiredVz = v.z * 0.85;
    // 4.8: ragdoll öne eğildiğinde kameranın içine girmesin, slam menzili (5.4) hâlâ kapsar
    if (dist > 4.8) {
      const n = toPlayer.clone().normalize();
      desiredVx = n.x * chaseSpeed;
      desiredVz = n.z * chaseSpeed;
    }
    e.torso.body.setLinvel(
      {
        x: THREE.MathUtils.lerp(v.x, desiredVx, dt * 6),
        y: THREE.MathUtils.lerp(v.y, desiredVy, dt * 9),
        z: THREE.MathUtils.lerp(v.z, desiredVz, dt * 6),
      },
      true
    );
    const av2 = e.torso.body.angvel();
    e.torso.body.setAngvel({ x: av2.x * 0.78, y: av2.y * 0.78, z: av2.z * 0.78 }, true);

    if (e.attackCooldown <= 0) {
      const roll = Math.random();
      if (dist <= 5.2) {
        e.pattern = 'slam';
        e.patternTimer = e.enraged ? 0.68 : 0.9;
        this.sound.playBossSlam(0.45);
      } else if (e.enraged && (dist > 9 || roll < 0.35)) {
        e.pattern = 'orb';
        e.patternTimer = 0.6;
      } else if (dist <= 13 || roll < 0.6) {
        e.pattern = 'charge';
        e.patternTimer = e.enraged ? 0.58 : 0.72;
        this.sound.playBossSlam(0.35);
      } else {
        e.pattern = 'orb';
        e.patternTimer = 0.6;
      }
    }
  }

  private executeWardenSlam(e: RagdollEnemy, dist: number, toPlayer: THREE.Vector3): void {
    e.pattern = 'none';
    e.patternTimer = 0;
    e.windupTimer = 0;
    e.attackCooldown = e.enraged ? 1.15 : 1.55;
    const radius = e.enraged ? 6.3 : 5.4;
    const t = e.torso.body.translation();
    const center = new THREE.Vector3(t.x, 0.1, t.z);
    this.sound.playBossSlam(e.enraged ? 1.3 : 1.0);
    this.shakeIntensity = Math.max(this.shakeIntensity, 0.45);
    this.punchCamera(e.enraged ? 0.9 : 0.7, 0);
    this.spawnRing(center, 0xff5a26, radius, 0.4);
    this.spawnRing(center.clone().add(new THREE.Vector3(0, 0.1, 0)), 0xffd97d, radius * 0.7, 0.3);
    this.spawnParticles(center.clone().add(new THREE.Vector3(0, 0.3, 0)), 0xc9b5a0, 20, 10);
    this.triggerFlashLight(center.clone().add(new THREE.Vector3(0, 1.5, 0)), 0xff5a26, 28, 0.2);
    if (dist < radius) {
      const away = toPlayer.lengthSq() > 0.01 ? toPlayer.clone().normalize() : new THREE.Vector3(0, 0, 1);
      if (this.blocking && this.parryWindow > 0) {
        this.sound.playParry();
        this.hitstopTimer = Math.max(this.hitstopTimer, 0.09);
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.4);
        this.showBanner('PARRY!', 1.0);
        e.stunTimer = 2.2;
        e.attackCooldown = 1.2;
        this.dealDamageToEnemy(e, 34, new THREE.Vector3(t.x, t.y, t.z));
        applyKnockbackToRagdoll(e, away, 18, 3.2, 3.0);
        this.spawnRing(this.playerPos.clone().addScaledVector(away, 1.3), 0xffd97d, 5.5, 0.32, away);
        if (e.hp <= 0 && !e.dead) this.killEnemy(e);
      } else {
        this.damagePlayer(e.enraged ? 26 : 20, this.blocking);
        this.knockPlayer(away, 9);
      }
    }
  }

  private executeWardenOrbs(e: RagdollEnemy, t: { x: number; y: number; z: number }): void {
    e.pattern = 'none';
    e.patternTimer = 0;
    e.windupTimer = 0;
    e.attackCooldown = e.enraged ? 1.35 : 1.6;
    const start = new THREE.Vector3(t.x, t.y + 0.9, t.z);
    const aim = this.playerPos.clone().sub(start).normalize();
    for (const off of [-0.22, 0.22]) {
      const dir = aim.clone().applyAxisAngle(new THREE.Vector3(0, 1, 0), off);
      const orbMesh = new THREE.Mesh(
        new THREE.SphereGeometry(0.42, 12, 12),
        new THREE.MeshBasicMaterial({ color: 0xff5a26 })
      );
      orbMesh.position.copy(start);
      this.scene.add(orbMesh);
      this.enemyOrbs.push({
        mesh: orbMesh,
        pos: start.clone(),
        vel: dir.multiplyScalar(13),
        life: 4.5,
        reflected: false,
        radius: 0.42,
        damage: 16,
        reflectDmg: 90,
        color: 0xff5a26,
      });
    }
    this.sound.playCast('fire', 'heavyOrb');
  }

  /** Düşmana hasar verir; Muhafız'da hasarın %75'i önce zırha gider. */
  private dealDamageToEnemy(enemy: RagdollEnemy, rawAmount: number, hitPos?: THREE.Vector3): number {
    if (enemy.dead || rawAmount <= 0) return 0;
    let hpDmg = rawAmount;
    if (enemy.archetype === 'warden' && enemy.armor.some((p) => !p.broken)) {
      const armorDmg = rawAmount * 0.75;
      hpDmg = rawAmount * 0.25;
      const res = damageWardenArmor(enemy, armorDmg);
      if (res.brokenNames.length > 0) {
        const t = enemy.torso.body.translation();
        const pos = hitPos ?? new THREE.Vector3(t.x, t.y, t.z);
        this.sound.playArmorBreak();
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.34);
        this.hitstopTimer = Math.max(this.hitstopTimer, 0.05);
        this.spawnParticles(pos, 0xffd97d, 16, 9);
        this.spawnRing(pos, 0xffd97d, 3.2, 0.28);
        this.emitFloatText(pos.clone().add(new THREE.Vector3(0, 1.1, 0)), `ZIRH KIRILDI: ${res.brokenNames.join(' + ')}`, '#ffd97d', true);
        this.showBanner(`ZIRH KIRILDI: ${res.brokenNames.join(' · ')}`, 1.5);
      }
      if (res.allBroken && !enemy.enraged) {
        enemy.enraged = true;
        enemy.stunTimer = Math.max(enemy.stunTimer, 2.2);
        enemy.pattern = 'none';
        enemy.patternTimer = 0;
        const tt = enemy.torso.body.translation();
        this.showBanner(`${this.floorTheme.wardenName} ÖFKELENDİ!`, 2.0);
        this.sound.playBossSlam(1.4);
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.5);
        this.triggerFlashLight(new THREE.Vector3(tt.x, 3, tt.z), 0xff5a26, 36, 0.4);
      }
    }
    enemy.hp -= hpDmg;
    return hpDmg;
  }

  private damagePlayer(raw: number, blocked = false): void {
    if (this.gameOver) return;
    let dmg = blocked ? Math.round(raw * 0.25) : raw;
    dmg = Math.max(1, Math.round(dmg * (this.save.damageTakenMult || 1)));
    this.save.hp = Math.max(0, this.save.hp - dmg);
    if (!blocked) {
      this.damageFlash = 1;
      this.shakeIntensity = Math.max(this.shakeIntensity, 0.24);
      this.punchCamera(0.85, (Math.random() - 0.5) * 2);
    } else {
      this.sound.playImpact(0.7);
      this.damageFlash = Math.max(this.damageFlash, 0.35);
    }
    if (this.save.hp <= 0) {
      this.gameOver = true;
      this.showBanner('YENİLDİN', 3);
    }
  }

  private knockPlayer(dir: THREE.Vector3, speed: number): void {
    const d = new THREE.Vector3(dir.x, 0, dir.z);
    if (d.lengthSq() < 0.0001) return;
    d.normalize();
    this.playerKnockTimer = 0.3;
    this.playerVel.set(d.x * speed, 0, d.z * speed);
  }

  private clearCombatEntities(): void {
    // Muhafız referansı burada bırakılırsa silinmiş Rapier gövdesine erişilip wasm panic olur.
    this.warden = null;
    if (this.bossTelegraph) this.bossTelegraph.visible = false;
    for (const e of this.enemies) disposeRagdollEnemy(this.scene, this.world, e);
    this.enemies = [];
    for (const p of this.projectiles) this.scene.remove(p.mesh);
    this.projectiles = [];
    for (const o of this.enemyOrbs) this.scene.remove(o.mesh);
    this.enemyOrbs = [];
    for (const to of this.totems) this.scene.remove(to.mesh);
    this.totems = [];
    for (const b of this.beams) this.scene.remove(b.line);
    this.beams = [];
    for (const pu of this.pulses) this.scene.remove(pu.mesh);
    this.pulses = [];
  }

  private getForwardXZ(): THREE.Vector3 {
    return new THREE.Vector3(-Math.sin(this.yaw), 0, -Math.cos(this.yaw)).normalize();
  }

  private getAimDirection(useAssist: boolean): THREE.Vector3 {
    const forward = new THREE.Vector3(0, 0, -1).applyEuler(new THREE.Euler(this.pitch, this.yaw, 0, 'YXZ')).normalize();
    if (!useAssist) return forward;

    let bestDir: THREE.Vector3 | null = null;
    let bestDot = 0.9;
    for (const enemy of this.enemies) {
      if (enemy.dead) continue;
      const t = enemy.torso.body.translation();
      const to = new THREE.Vector3(t.x - this.playerPos.x, t.y - this.playerPos.y, t.z - this.playerPos.z);
      if (to.length() > 24) continue;
      const n = to.normalize();
      const dot = n.dot(forward);
      if (dot > bestDot) {
        bestDot = dot;
        bestDir = n;
      }
    }
    return bestDir ? forward.lerp(bestDir, 0.58).normalize() : forward;
  }

  private emitFloatText(worldPos: THREE.Vector3, text: string, color: string, big = false): void {
    const v = worldPos.clone().project(this.camera);
    if (v.z > 1) return;
    const x = (v.x * 0.5 + 0.5) * (this.container.clientWidth || window.innerWidth);
    const y = (-v.y * 0.5 + 0.5) * (this.container.clientHeight || window.innerHeight);
    this.onFloatText({ x, y, text, color, big });
  }

  private triggerFlashLight(pos: THREE.Vector3, colorHex: number, intensity: number, duration: number): void {
    this.flashLight.position.copy(pos);
    this.flashLight.color.setHex(colorHex);
    this.flashLight.intensity = intensity;
    this.flashLightTimer = duration;
  }

  private spawnParticles(pos: THREE.Vector3, colorHex: number, count: number, speed: number): void {
    // Renk başına tek materyal (her patlamada yeni materyal yaratmak yerine önbellekten al)
    let mat = this.particleMats.get(colorHex);
    if (!mat) {
      mat = new THREE.MeshBasicMaterial({ color: colorHex });
      this.particleMats.set(colorHex, mat);
    }
    const n = Math.max(1, Math.round(count * this.particleMult));
    for (let i = 0; i < n; i++) {
      const mesh = new THREE.Mesh(this.sharedParticleGeo, mat);
      mesh.position.copy(pos);
      mesh.scale.setScalar(0.5 + Math.random() * 0.9);
      this.scene.add(mesh);
      const vel = new THREE.Vector3(
        (Math.random() - 0.5) * speed * 1.4,
        Math.random() * speed * 0.7 + 1.2,
        (Math.random() - 0.5) * speed * 1.4
      );
      this.particles.push({ mesh, vel, life: 0.4 + Math.random() * 0.35 });
    }
  }

  private spawnRing(pos: THREE.Vector3, colorHex: number, maxScale: number, maxLife: number, normal?: THREE.Vector3): void {
    const mat = new THREE.MeshBasicMaterial({
      color: colorHex,
      transparent: true,
      opacity: 0.85,
      side: THREE.DoubleSide,
    });
    const mesh = new THREE.Mesh(this.sharedRingGeo, mat);
    mesh.position.copy(pos);
    if (normal) mesh.lookAt(pos.clone().add(normal));
    else mesh.rotation.x = -Math.PI / 2;
    mesh.scale.setScalar(0.35);
    this.scene.add(mesh);
    this.rings.push({ mesh, life: maxLife, maxLife, maxScale });
  }

  private showBanner(text: string, duration = 1.4): void {
    this.bannerText = text;
    this.bannerTimer = duration;
  }

  private stepSimulation(dt: number): void {
    if (this.hitstopTimer > 0) {
      this.hitstopTimer -= dt;
      return;
    }

    this.leftCd = Math.max(0, this.leftCd - dt);
    this.rightCd = Math.max(0, this.rightCd - dt);
    this.bashCd = Math.max(0, this.bashCd - dt);
    this.parryWindow = Math.max(0, this.parryWindow - dt);
    this.damageFlash = Math.max(0, this.damageFlash - dt * 2.2);
    this.hitMarker = Math.max(0, this.hitMarker - dt * 4.5);
    this.leftRecoil = Math.max(0, this.leftRecoil - dt * 5.2);
    this.rightRecoil = Math.max(0, this.rightRecoil - dt * 4.8);
    this.blockVisual = THREE.MathUtils.lerp(this.blockVisual, this.blocking ? 1 : 0, dt * 15);
    if (this.flashLightTimer > 0) {
      this.flashLightTimer -= dt;
      if (this.flashLightTimer <= 0) this.flashLight.intensity = 0;
    }
    if (this.bannerTimer > 0) {
      this.bannerTimer -= dt;
      if (this.bannerTimer <= 0) this.bannerText = '';
    }

    // Player movement
    const forward = this.getForwardXZ();
    const right = new THREE.Vector3(-forward.z, 0, forward.x).normalize();

    if (this.playerKnockTimer > 0) {
      this.playerKnockTimer -= dt;
      const wish = new THREE.Vector3().addScaledVector(right, this.moveX).addScaledVector(forward, this.moveY);
      if (wish.lengthSq() > 1) wish.normalize();
      this.playerVel.lerp(wish.multiplyScalar(4.0), dt * 2.0);
    } else if (this.bashTimer > 0) {
      this.bashTimer -= dt;
      this.playerVel.copy(this.bashDir).multiplyScalar(19);
      for (const enemy of this.enemies) {
        if (enemy.dead) continue;
        const t = enemy.torso.body.translation();
        if (Math.hypot(t.x - this.playerPos.x, t.z - this.playerPos.z) < 2.25) {
          this.dealDamageToEnemy(enemy, Math.round(24 * this.save.damageMult), new THREE.Vector3(t.x, t.y, t.z));
          enemy.stunTimer = Math.max(enemy.stunTimer, 1.4);
          applyKnockbackToRagdoll(enemy, this.bashDir, 16 * this.save.forceMult, 3.6, 2.8);
          this.sound.playImpact(1.3);
          this.hitstopTimer = Math.max(this.hitstopTimer, 0.04);
          this.punchCamera(0.7, 0);
          if (enemy.hp <= 0 && !enemy.dead) this.killEnemy(enemy);
        }
      }
    } else {
      const moveSpeed = this.blocking ? 4.2 : 7.8;
      const wish = new THREE.Vector3().addScaledVector(right, this.moveX).addScaledVector(forward, this.moveY);
      if (wish.lengthSq() > 1) wish.normalize();
      this.playerVel.lerp(wish.multiplyScalar(moveSpeed), dt * 11);
    }

    this.playerPos.addScaledVector(this.playerVel, dt);
    const bound = this.arena.halfSize - 1.1;
    this.playerPos.x = Math.max(-bound, Math.min(bound, this.playerPos.x));
    this.playerPos.z = Math.max(-bound, Math.min(bound, this.playerPos.z));

    for (const p of this.arena.pillarPositions) {
      const dx = this.playerPos.x - p.x;
      const dz = this.playerPos.z - p.y;
      const minR = 1.45;
      if (Math.abs(dx) < minR && Math.abs(dz) < minR) {
        if (Math.abs(dx) > Math.abs(dz)) this.playerPos.x = p.x + Math.sign(dx || 1) * minR;
        else this.playerPos.z = p.y + Math.sign(dz || 1) * minR;
      }
    }

    // Kapı geçişi
    if (
      this.gateOpen &&
      this.transitionPhase === 'none' &&
      !this.rewardChoices &&
      !this.forgeOpen &&
      !this.gameOver &&
      this.playerPos.z < -(this.arena.halfSize - 2.6) &&
      Math.abs(this.playerPos.x) < 2.35
    ) {
      this.startRoomTransition();
    }
    this.updateRoomInteraction();

    if (this.heldProp) {
      const holdPos = this.playerPos.clone().addScaledVector(this.getAimDirection(false), 2.35).add(new THREE.Vector3(0, -0.2, 0));
      const t = this.heldProp.body.translation();
      this.heldProp.body.setLinvel({ x: (holdPos.x - t.x) * 18, y: (holdPos.y - t.y) * 18, z: (holdPos.z - t.z) * 18 }, true);
    }

    this.world.timestep = Math.min(0.033, dt);
    this.world.step();

    // Sync throwables
    for (const prop of this.arena.throwables) {
      const t = prop.body.translation();
      const r = prop.body.rotation();
      prop.mesh.position.set(t.x, Math.min(7.5, t.y), t.z);
      prop.mesh.quaternion.set(r.x, r.y, r.z, r.w);

      if (prop.thrownTimer > 0) {
        prop.thrownTimer -= dt;
        const v = prop.body.linvel();
        if (Math.hypot(v.x, v.y, v.z) > 6.5) {
          for (const enemy of this.enemies) {
            if (enemy.dead) continue;
            const et = enemy.torso.body.translation();
            if (Math.hypot(et.x - t.x, et.y - t.y, et.z - t.z) < 1.35) {
              const dmg = Math.round(48 * this.save.damageMult);
              this.dealDamageToEnemy(enemy, dmg, new THREE.Vector3(t.x, t.y, t.z));
              enemy.stunTimer = 1.9;
              applyKnockbackToRagdoll(enemy, new THREE.Vector3(v.x, 0, v.z).normalize(), 16.5, 3.8, 3.4);
              this.emitFloatText(new THREE.Vector3(t.x, t.y + 0.9, t.z), `FIRLAT +${dmg}`, '#a65eff', true);
              this.spawnParticles(new THREE.Vector3(t.x, t.y, t.z), 0xa65eff, 14, 9);
              this.sound.playWallSlam(1.3);
              this.shakeIntensity = Math.max(this.shakeIntensity, 0.25);
              prop.thrownTimer = 0;
              if (enemy.hp <= 0 && !enemy.dead) this.killEnemy(enemy);
              break;
            }
          }
        }
      }
    }

    // Update projectiles
    for (let i = this.projectiles.length - 1; i >= 0; i--) {
      const proj = this.projectiles[i];
      proj.life -= dt;
      proj.pos.addScaledVector(proj.vel, dt);
      proj.mesh.position.copy(proj.pos);

      let remove = proj.life <= 0;
      const wallLimit = this.arena.halfSize - proj.radius;
      let hitWall = false;
      if (Math.abs(proj.pos.x) > wallLimit) {
        proj.pos.x = Math.sign(proj.pos.x) * wallLimit;
        proj.vel.x *= -0.88;
        hitWall = true;
      }
      if (Math.abs(proj.pos.z) > wallLimit) {
        proj.pos.z = Math.sign(proj.pos.z) * wallLimit;
        proj.vel.z *= -0.88;
        hitWall = true;
      }
      if (proj.pos.y < proj.radius + 0.05) {
        proj.pos.y = proj.radius + 0.05;
        proj.vel.y = Math.abs(proj.vel.y) * 0.72;
        hitWall = true;
      }

      if (hitWall) {
        if (proj.bouncesLeft > 0) {
          proj.bouncesLeft -= 1;
          this.spawnParticles(proj.pos, ESSENCE_MAP[proj.spell.essence].emissive, 5, 5);
        } else {
          this.onProjectileDetonate(proj);
          remove = true;
        }
      }

      if (!remove) {
        for (const enemy of this.enemies) {
          if (enemy.dead || proj.hitEnemyIds.has(enemy.id)) continue;
          const et = enemy.torso.body.translation();
          const dist = Math.hypot(et.x - proj.pos.x, et.y - proj.pos.y, et.z - proj.pos.z);
          const hitR =
            enemy.archetype === 'brute'
              ? 1.1
              : enemy.archetype === 'warden'
                ? 1.75
                : enemy.archetype === 'shielder'
                  ? 1.2
                  : enemy.archetype === 'bomber'
                    ? 0.78
                    : 0.88;
          if (dist < proj.radius + hitR) {
            proj.hitEnemyIds.add(enemy.id);
            const form = SPELL_FORM_MAP[proj.spell.form];
            const isHeavy = proj.spell.seal === 'heavyMass';
            const dir = proj.vel.clone().normalize();
            if (proj.spell.seal === 'gravityPull') dir.multiplyScalar(-1);
            const hmSp = this.sealPower('heavyMass');
            const splitMult = proj.spell.seal === 'split' ? this.sealPower('split') : 1;
            this.applySpellHit(
              enemy,
              proj.spell,
              form.baseDamage * this.save.damageMult * this.formPower(form.id) * splitMult * (isHeavy ? 1.28 * hmSp : 1),
              dir,
              form.baseForce * this.save.forceMult * (isHeavy ? 1.35 * hmSp : 1)
            );
            this.sound.playImpact(isHeavy ? 1.35 : 0.9);
            this.hitstopTimer = Math.max(this.hitstopTimer, isHeavy ? 0.042 : 0.02);
            this.punchCamera(isHeavy ? 0.6 : 0.3, 0);

            if (proj.canSplit) {
              proj.canSplit = false;
              const baseDir = proj.vel.clone().normalize();
              const lvl = this.save.sealBoons['split'] ?? 0;
              const angles = [-0.36, 0.36];
              if (lvl >= 1) angles.push(-0.72, 0.72);
              if (lvl >= 2) angles.push(-1.08, 1.08);
              angles.forEach((ang) => {
                const fanned = baseDir.clone().applyAxisAngle(new THREE.Vector3(0, 1, 0), ang);
                this.spawnProjectile(proj.spell, proj.pos.clone().addScaledVector(fanned, 0.7), fanned, false);
              });
            }

            if (proj.spell.seal === 'gravityPull' || proj.spell.seal === 'echoDelay') {
              this.onProjectileDetonate(proj);
              remove = true;
              break;
            }
            if (proj.bouncesLeft > 0) {
              proj.bouncesLeft -= 1;
              proj.vel.reflect(dir);
            } else {
              this.onProjectileDetonate(proj);
              remove = true;
              break;
            }
          }
        }
      }

      if (remove) {
        this.scene.remove(proj.mesh);
        proj.mesh.geometry.dispose();
        (proj.mesh.material as THREE.Material).dispose();
        this.projectiles.splice(i, 1);
      }
    }

    // Update enemy caster orbs (Parry-reflectable!)
    for (let i = this.enemyOrbs.length - 1; i >= 0; i--) {
      const orb = this.enemyOrbs[i];
      orb.life -= dt;
      orb.pos.addScaledVector(orb.vel, dt);
      orb.mesh.position.copy(orb.pos);

      let remove = orb.life <= 0 || Math.abs(orb.pos.x) > this.arena.halfSize || Math.abs(orb.pos.z) > this.arena.halfSize;

      if (!remove && !orb.reflected) {
        const distPlayer = orb.pos.distanceTo(this.playerPos);
        if (distPlayer < orb.radius + 1.0) {
          if (this.blocking && this.parryWindow > 0) {
            orb.reflected = true;
            orb.life = 3.0;
            const aim = this.getAimDirection(true);
            orb.vel.copy(aim).multiplyScalar(32);
            (orb.mesh.material as THREE.MeshBasicMaterial).color.setHex(0xffd97d);
            this.sound.playParry();
            this.hitstopTimer = Math.max(this.hitstopTimer, 0.06);
            this.shakeIntensity = Math.max(this.shakeIntensity, 0.3);
            this.punchCamera(0.65, 0);
            this.showBanner('YANSITILDI!', 0.85);
          } else {
            this.damagePlayer(orb.damage, this.blocking);
            remove = true;
          }
        }
      } else if (!remove && orb.reflected) {
        for (const e of this.enemies) {
          if (e.dead) continue;
          const et = e.torso.body.translation();
          if (Math.hypot(et.x - orb.pos.x, et.y - orb.pos.y, et.z - orb.pos.z) < orb.radius + 0.95) {
            this.dealDamageToEnemy(e, orb.reflectDmg, orb.pos.clone());
            e.stunTimer = 2.0;
            applyKnockbackToRagdoll(e, orb.vel.clone().normalize(), 17, 4.0, 3.0);
            this.emitFloatText(orb.pos.clone(), `PARRY +${orb.reflectDmg}`, '#ffd97d', true);
            this.spawnParticles(orb.pos, 0xffd97d, 16, 10);
            this.sound.playImpact(1.4);
            this.hitstopTimer = Math.max(this.hitstopTimer, 0.05);
            this.punchCamera(0.75, 0);
            if (e.hp <= 0 && !e.dead) this.killEnemy(e);
            remove = true;
            break;
          }
        }
      }

      if (remove) {
        this.scene.remove(orb.mesh);
        orb.mesh.geometry.dispose();
        (orb.mesh.material as THREE.Material).dispose();
        this.enemyOrbs.splice(i, 1);
      }
    }

    // Update planted Totems
    for (let i = this.totems.length - 1; i >= 0; i--) {
      const to = this.totems[i];
      to.life -= dt;
      to.pulseTimer -= dt;
      to.mesh.children[1].rotation.y += dt * 3.5;

      if (to.pulseTimer <= 0) {
        to.pulseTimer = 0.95;
        const col = ESSENCE_MAP[to.spell.essence].emissive;
        this.spawnRing(to.pos.clone().add(new THREE.Vector3(0, 0.2, 0)), col, 6.2, 0.34);
        for (const e of this.enemies) {
          if (e.dead) continue;
          const et = e.torso.body.translation();
          const dVec = new THREE.Vector3(et.x - to.pos.x, 0, et.z - to.pos.z);
          if (dVec.length() > 6.2) continue;
          const dir = to.spell.seal === 'gravityPull' ? dVec.normalize().multiplyScalar(-1) : dVec.normalize();
          this.spawnBeam(to.pos.clone().add(new THREE.Vector3(0, 2.4, 0)), new THREE.Vector3(et.x, et.y, et.z), col);
          this.applySpellHit(e, to.spell, 16 * this.save.damageMult * this.formPower('totem'), dir, 8.5, false);
        }
      }

      if (to.life <= 0) {
        this.scene.remove(to.mesh);
        this.totems.splice(i, 1);
      }
    }

    // Update delayed Echo pulses
    for (let i = this.pulses.length - 1; i >= 0; i--) {
      const pu = this.pulses[i];
      pu.timer -= dt;
      pu.mesh.rotation.y += dt * 4.5;
      const tNorm = 1 - Math.max(0, pu.timer / pu.maxTimer);
      pu.mesh.scale.setScalar(0.8 + tNorm * 1.15);

      if (pu.spell.essence === 'void' || pu.spell.seal === 'gravityPull') {
        for (const enemy of this.enemies) {
          if (enemy.dead) continue;
          const et = enemy.torso.body.translation();
          const delta = new THREE.Vector3(pu.pos.x - et.x, 0, pu.pos.z - et.z);
          if (delta.length() < pu.radius && delta.length() > 0.7) {
            const v = enemy.torso.body.linvel();
            const pull = delta.normalize().multiplyScalar(6.5);
            enemy.torso.body.setLinvel({ x: THREE.MathUtils.lerp(v.x, pull.x, dt * 5), y: v.y, z: THREE.MathUtils.lerp(v.z, pull.z, dt * 5) }, true);
          }
        }
      }

      if (pu.timer <= 0) {
        this.scene.remove(pu.mesh);
        pu.mesh.geometry.dispose();
        const col = ESSENCE_MAP[pu.spell.essence].emissive;
        this.spawnRing(pu.pos, col, pu.radius, 0.36);
        this.spawnParticles(pu.pos, col, 18, 10);
        this.sound.playImpact(1.4);
        this.shakeIntensity = Math.max(this.shakeIntensity, 0.28);
        this.triggerFlashLight(pu.pos, col, 24, 0.16);

        for (const enemy of this.enemies) {
          if (enemy.dead) continue;
          const et = enemy.torso.body.translation();
          const dVec = new THREE.Vector3(et.x - pu.pos.x, 0, et.z - pu.pos.z);
          if (dVec.length() > pu.radius) continue;
          const pushDir = dVec.length() > 0.05 ? dVec.normalize() : new THREE.Vector3(1, 0, 0);
          const pForm = SPELL_FORM_MAP[pu.spell.form];
          this.applySpellHit(enemy, pu.spell, 38 * this.save.damageMult * this.formPower(pForm.id) * this.sealPower(pu.spell.seal === 'gravityPull' ? 'gravityPull' : 'echoDelay'), pushDir, 15.0 * this.save.forceMult);
        }
        this.pulses.splice(i, 1);
      }
    }

    // Update Active Ragdoll Enemies (GROUNDED, WEIGHTY PHYSICS!)
    let aliveCount = 0;
    for (let i = this.enemies.length - 1; i >= 0; i--) {
      const e = this.enemies[i];
      if (e.dead) {
        e.deadTimer -= dt;
        syncRagdollVisuals(e, this.playerPos, dt);
        if (e.deadTimer <= 0) {
          disposeRagdollEnemy(this.scene, this.world, e);
          this.enemies.splice(i, 1);
        }
        continue;
      }

      aliveCount += 1;
      e.stunTimer = Math.max(0, e.stunTimer - dt);
      e.frostTimer = Math.max(0, e.frostTimer - dt);
      e.burnTimer = Math.max(0, e.burnTimer - dt);
      e.voidTimer = Math.max(0, e.voidTimer - dt);
      e.lightTimer = Math.max(0, e.lightTimer - dt);
      e.slamCooldown = Math.max(0, e.slamCooldown - dt);
      e.attackCooldown = Math.max(0, e.attackCooldown - dt);

      if (e.burnTimer > 0) {
        e.hp -= 5.5 * dt;
        if (e.hp <= 0) {
          this.killEnemy(e);
          continue;
        }
      }

      // Öz işaretlerinin görsel nabzı (küçük, seyrek parçacıklar)
      if (e.burnTimer > 0 && Math.random() < dt * 7) {
        const bt = e.torso.body.translation();
        this.spawnParticles(new THREE.Vector3(bt.x + (Math.random() - 0.5) * 0.5, bt.y + 0.35, bt.z + (Math.random() - 0.5) * 0.5), 0xff8a2b, 2, 3.2);
      } else if (e.frostTimer > 0 && Math.random() < dt * 5) {
        const bt = e.torso.body.translation();
        this.spawnParticles(new THREE.Vector3(bt.x + (Math.random() - 0.5) * 0.4, bt.y + 0.3, bt.z + (Math.random() - 0.5) * 0.4), 0xbfefff, 2, 2.4);
      } else if (e.voidTimer > 0 && Math.random() < dt * 5) {
        const bt = e.torso.body.translation();
        this.spawnParticles(new THREE.Vector3(bt.x + (Math.random() - 0.5) * 0.4, bt.y + 0.3, bt.z + (Math.random() - 0.5) * 0.4), 0xc88fff, 2, 2.0);
      } else if (e.lightTimer > 0 && Math.random() < dt * 5) {
        const bt = e.torso.body.translation();
        this.spawnParticles(new THREE.Vector3(bt.x + (Math.random() - 0.5) * 0.4, bt.y + 0.3, bt.z + (Math.random() - 0.5) * 0.4), 0xffea8a, 2, 2.4);
      }

      if (e.archetype === 'warden') {
        this.updateWarden(e, dt);
        syncRagdollVisuals(e, this.playerPos, dt);
        continue;
      }

      const t = e.torso.body.translation();
      const v = e.torso.body.linvel();
      const curVel = new THREE.Vector3(v.x, v.y, v.z);

      // Wall & Pillar Slam Damage
      const speedDrop = e.prevVel.length() - curVel.length();
      if (speedDrop > 5.8 && e.slamCooldown <= 0 && e.prevVel.length() > 7.5) {
        const nearWall = Math.abs(t.x) > this.arena.halfSize - 1.75 || Math.abs(t.z) > this.arena.halfSize - 1.75;
        let nearPillar = false;
        for (const p of this.arena.pillarPositions) {
          if (Math.hypot(t.x - p.x, t.z - p.y) < 2.0) {
            nearPillar = true;
            break;
          }
        }
        if (nearWall || nearPillar) {
          e.slamCooldown = 0.5;
          const slamDmg = Math.round(speedDrop * 3.0);
          this.dealDamageToEnemy(e, slamDmg, new THREE.Vector3(t.x, t.y, t.z));
          e.stunTimer = Math.max(e.stunTimer, 1.15);
          this.sound.playWallSlam(speedDrop / 8);
          this.emitFloatText(new THREE.Vector3(t.x, t.y + 1.0, t.z), `DUVAR +${slamDmg}`, '#ffd97d', true);
          this.spawnParticles(new THREE.Vector3(t.x, t.y, t.z), 0xc9b5a0, 12, 7);
          this.shakeIntensity = Math.max(this.shakeIntensity, 0.22);
          if (e.hp <= 0) {
            this.killEnemy(e);
            continue;
          }
        }
      }
      e.prevVel.copy(curVel);

      // Grounded upright balance & AI (ZERO sky-rocketing!)
      if (e.stunTimer <= 0) {
        const targetY =
          e.archetype === 'brute'
            ? 1.66
            : e.archetype === 'caster'
              ? 1.48
              : e.archetype === 'shielder'
                ? 1.45
                : e.archetype === 'bomber'
                  ? 1.02
                  : 1.3;
        const heightErr = targetY - t.y;
        const desiredVy = THREE.MathUtils.clamp(heightErr * 7.5, -5.5, 4.2);

        const toPlayer = new THREE.Vector3(this.playerPos.x - t.x, 0, this.playerPos.z - t.z);
        const dist = toPlayer.length();
        const slow = e.frostTimer > 0 ? 0.35 : 1;
        const nDir = toPlayer.clone().normalize();

        let desiredVx = v.x * 0.85;
        let desiredVz = v.z * 0.85;

        if (e.archetype === 'caster') {
          if (dist > 11) {
            const sp = 3.2 * slow;
            const n = toPlayer.clone().normalize();
            desiredVx = n.x * sp;
            desiredVz = n.z * sp;
          } else if (dist < 6) {
            const sp = -2.4 * slow;
            const n = toPlayer.clone().normalize();
            desiredVx = n.x * sp;
            desiredVz = n.z * sp;
          }
          if (e.attackCooldown <= 0 && e.windupTimer <= 0) {
            e.windupTimer = 0.72;
          }
        } else if (e.archetype === 'bomber') {
          // Bomber: hızlı yaklaşır, menzile girince fitili yakar ve son bir atılım yapar
          const sp = (e.windupTimer > 0 ? 5.4 : 4.7) * slow;
          if (dist > 1.0) {
            desiredVx = nDir.x * sp;
            desiredVz = nDir.z * sp;
          }
          if (e.attackCooldown <= 0 && e.windupTimer <= 0 && dist <= 3.1) {
            e.windupTimer = 0.62;
            e.attackCooldown = 2.4;
            this.sound.playFuseTick();
            this.spawnRing(new THREE.Vector3(t.x, 0.18, t.z), 0xff5a26, 7.4, 0.62);
            this.emitFloatText(new THREE.Vector3(t.x, t.y + 1.1, t.z), 'FİTİL!', '#ff9a4a', false);
          }
        } else if (e.archetype === 'shielder') {
          // Shielder: kalkanı önde ağır ilerler; kalkan kırılınca hızlanır
          e.facing.set(nDir.x, 0, nDir.z);
          const shieldUp = !e.shieldBroken;
          const sp = (shieldUp ? 3.3 : 4.9) * slow;
          if (dist > 1.7 && e.windupTimer <= 0) {
            desiredVx = nDir.x * sp;
            desiredVz = nDir.z * sp;
          } else if (dist <= 2.5 && e.attackCooldown <= 0 && e.windupTimer <= 0) {
            e.windupTimer = shieldUp ? 0.78 : 0.6;
          }
        } else {
          if (dist > 1.9 && e.windupTimer <= 0) {
            const sp = (e.archetype === 'brute' ? 3.2 : 5.0) * slow;
            const n = toPlayer.clone().normalize();
            desiredVx = n.x * sp;
            desiredVz = n.z * sp;
          } else if (dist <= 2.4 && e.attackCooldown <= 0 && e.windupTimer <= 0) {
            e.windupTimer = e.archetype === 'brute' ? 0.68 : 0.48;
          }
        }

        e.torso.body.setLinvel(
          {
            x: THREE.MathUtils.lerp(v.x, desiredVx, dt * 8),
            y: THREE.MathUtils.lerp(v.y, desiredVy, dt * 9),
            z: THREE.MathUtils.lerp(v.z, desiredVz, dt * 8),
          },
          true
        );

        // Dampen wild spinning while upright + aktif denge: gövdeyi dik tut (öne yığılmayı önler)
        const av = e.torso.body.angvel();
        const q = e.torso.body.rotation();
        // Gövdenin dünya yukarısına göre eğimi: up = R * (0,1,0)
        const ux = 2 * (q.x * q.y - q.w * q.z);
        const uz = 2 * (q.y * q.z + q.w * q.x);
        const uprightK = e.archetype === 'bomber' ? 5.0 : 7.5;
        e.torso.body.setAngvel(
          {
            x: av.x * 0.78 - uz * uprightK,
            y: av.y * 0.78,
            z: av.z * 0.78 + ux * uprightK,
          },
          true
        );

        if (e.windupTimer > 0) {
          if (e.archetype === 'bomber' && Math.random() < dt * 8) this.sound.playFuseTick();
          e.windupTimer -= dt;
          if (e.windupTimer <= 0) {
            if (e.archetype === 'caster') {
              e.attackCooldown = 2.6;
              const orbStart = new THREE.Vector3(t.x, t.y + 0.6, t.z);
              const aim = this.playerPos.clone().sub(orbStart).normalize();
              const orbMesh = new THREE.Mesh(
                new THREE.SphereGeometry(0.28, 12, 12),
                new THREE.MeshBasicMaterial({ color: 0xd936ff })
              );
              orbMesh.position.copy(orbStart);
              this.scene.add(orbMesh);
              this.enemyOrbs.push({ mesh: orbMesh, pos: orbStart, vel: aim.multiplyScalar(11.5), life: 4.5, reflected: false, radius: 0.28, damage: 12, reflectDmg: 65, color: 0xd936ff });
            } else if (e.archetype === 'bomber') {
              if (this.explodeBomber(e)) {
                e.hp = 0;
                this.killEnemy(e);
              }
            } else {
              e.attackCooldown = e.archetype === 'brute' ? 1.85 : e.archetype === 'shielder' ? 1.7 : 1.3;
              if (dist < 2.95) {
                if (this.blocking && this.parryWindow > 0) {
                  this.sound.playParry();
                  this.hitstopTimer = 0.085;
                  this.shakeIntensity = Math.max(this.shakeIntensity, 0.36);
                  this.showBanner('PARRY!', 0.9);
                  e.stunTimer = 2.4;
                  this.dealDamageToEnemy(e, 24, new THREE.Vector3(t.x, t.y, t.z));
                  applyKnockbackToRagdoll(e, toPlayer.normalize().multiplyScalar(-1), 17.5, 3.8, 3.2);
                  this.spawnRing(this.playerPos.clone().addScaledVector(forward, 1.3), 0xffd97d, 5.5, 0.32, forward);
                  this.punchCamera(0.75, 0);
                  if (e.hp <= 0 && !e.dead) this.killEnemy(e);
                } else {
                  const rawDmg = e.archetype === 'brute' ? 16 : e.archetype === 'shielder' ? 13 : 9;
                  this.damagePlayer(rawDmg, this.blocking);
                  this.punchCamera(0.5, 0);
                }
              }
            }
          }
        }
      }

      syncRagdollVisuals(e, this.playerPos, dt);
    }

    // Oda temizliği
    if (
      this.roomHadEnemies &&
      aliveCount === 0 &&
      !this.gameOver &&
      !this.rewardChoices &&
      !this.save.roomCleared &&
      this.transitionPhase === 'none'
    ) {
      if (this.roomClearDelay <= 0) {
        this.roomClearDelay = 1.1;
        this.sound.playRoomClear();
        this.showBanner(this.roomKind === 'boss' ? 'MUHAFIZ DEVRİLDİ!' : 'ODA TEMİZLENDİ!', 1.2);
      } else {
        this.roomClearDelay -= dt;
        if (this.roomClearDelay <= 0) this.onRoomCleared();
      }
    }

    // Update particles, rings, beams
    for (let i = this.particles.length - 1; i >= 0; i--) {
      const p = this.particles[i];
      p.life -= dt;
      p.vel.y -= 16 * dt;
      p.mesh.position.addScaledVector(p.vel, dt);
      p.mesh.scale.multiplyScalar(0.95);
      if (p.life <= 0) {
        this.scene.remove(p.mesh);
        this.particles.splice(i, 1);
      }
    }

    for (let i = this.rings.length - 1; i >= 0; i--) {
      const r = this.rings[i];
      r.life -= dt;
      const tNorm = 1 - Math.max(0, r.life / r.maxLife);
      r.mesh.scale.setScalar(0.35 + tNorm * r.maxScale);
      (r.mesh.material as THREE.MeshBasicMaterial).opacity = (1 - tNorm) * 0.85;
      if (r.life <= 0) {
        this.scene.remove(r.mesh);
        (r.mesh.material as THREE.Material).dispose();
        this.rings.splice(i, 1);
      }
    }

    for (let i = this.beams.length - 1; i >= 0; i--) {
      const b = this.beams[i];
      b.life -= dt;
      (b.line.material as THREE.LineBasicMaterial).opacity = Math.max(0, b.life / b.maxLife);
      if (b.life <= 0) {
        this.scene.remove(b.line);
        b.line.geometry.dispose();
        (b.line.material as THREE.Material).dispose();
        this.beams.splice(i, 1);
      }
    }
  }

  private onProjectileDetonate(proj: Projectile): void {
    const col = ESSENCE_MAP[proj.spell.essence].emissive;
    if (proj.spell.seal === 'gravityPull') {
      this.schedulePulse(proj.pos, 7.2 + 1.2 * (this.save.sealBoons['gravityPull'] ?? 0), proj.spell, 0.85);
      return;
    }
    if (proj.spell.seal === 'echoDelay') {
      this.schedulePulse(proj.pos, 6.8 + 1.2 * (this.save.sealBoons['echoDelay'] ?? 0), proj.spell, 0.9);
      return;
    }

    this.spawnRing(proj.pos, col, 4.4, 0.3);
    this.spawnParticles(proj.pos, col, 14, 8.5);
    this.triggerFlashLight(proj.pos, col, 18, 0.12);

    if (proj.spell.form === 'heavyOrb') {
      for (const e of this.enemies) {
        if (e.dead) continue;
        const et = e.torso.body.translation();
        const dVec = new THREE.Vector3(et.x - proj.pos.x, 0, et.z - proj.pos.z);
        if (dVec.length() < 4.5 && dVec.length() > 0.05) {
          applyKnockbackToRagdoll(e, dVec.normalize(), 11.5, 2.8, 2.0);
        }
      }
    }
  }

  private updateCameraAndHands(dt: number): void {
    const speedMag = Math.hypot(this.playerVel.x, this.playerVel.z);
    if (speedMag > 0.4) this.bobPhase += dt * (4 + speedMag * 0.7);
    const bobY = Math.sin(this.bobPhase) * 0.045 * Math.min(1, speedMag / 6);

    this.shakeIntensity = Math.max(0, this.shakeIntensity - dt * 1.45);
    const sx = (Math.random() - 0.5) * this.shakeIntensity * 0.42;
    const sy = (Math.random() - 0.5) * this.shakeIntensity * 0.42;
    const sr = (Math.random() - 0.5) * this.shakeIntensity * 0.055;

    // Kamera tepmesi ve FOV yumruğu hızlı söner (vuruş anında patlar, hemen toparlar)
    this.camKick *= Math.exp(-dt * 13);
    if (this.camKick < 0.001) this.camKick = 0;
    this.fovPunch *= Math.exp(-dt * 11);
    if (this.fovPunch < 0.01) this.fovPunch = 0;

    this.camera.position.set(this.playerPos.x + sx, this.playerPos.y + bobY + sy, this.playerPos.z);
    this.camera.rotation.order = 'YXZ';
    this.camera.rotation.y = this.yaw + this.camKick * this.camKickYaw * 0.022;
    this.camera.rotation.x = this.pitch + this.camKick * 0.03;
    this.camera.rotation.z = sr + this.camKick * this.camKickYaw * 0.02;

    const targetFov = 74 - this.fovPunch;
    if (Math.abs(this.camera.fov - targetFov) > 0.02) {
      this.camera.fov = targetFov;
      this.camera.updateProjectionMatrix();
    }

    this.leftRuneOrb.rotation.y += dt * 3.0;
    this.rightRuneOrb.rotation.y -= dt * 3.0;

    this.leftHandGroup.position.set(
      -0.48 + this.blockVisual * 0.28,
      -0.36 + this.blockVisual * 0.16 + Math.cos(this.bobPhase) * 0.015,
      -0.68 + this.leftRecoil * 0.18 + this.blockVisual * 0.12
    );
    this.leftHandGroup.rotation.set(this.leftRecoil * 0.35, this.blockVisual * 0.5, 0);

    this.rightHandGroup.position.set(
      0.48,
      -0.36 + Math.sin(this.bobPhase) * 0.015,
      -0.68 + this.rightRecoil * 0.22
    );
    this.rightHandGroup.rotation.set(this.rightRecoil * 0.44, 0, 0);

    (this.blockShieldMesh.material as THREE.MeshBasicMaterial).opacity = this.blockVisual * 0.62;
    this.blockShieldMesh.rotation.z += dt * (this.blocking ? 2.4 : 0.2);
  }

  private loop = (now: number): void => {
    this.rafId = requestAnimationFrame(this.loop);
    const rawDt = Math.max(0.001, (now - this.lastTime) / 1000);
    const dt = Math.min(0.05, rawDt);
    this.lastTime = now;
    this.elapsed += dt;

    // FPS ölçümü + adaptif çözünürlük (mobilde ısınma/düşük güçlü GPU telafisi)
    const instFps = 1 / Math.min(0.25, rawDt);
    this.fpsEma += (instFps - this.fpsEma) * 0.08;
    this.perfTimer += rawDt;
    if (this.perfTimer >= 1.5 && !this.perfLocked) {
      this.perfTimer = 0;
      if (this.fpsEma < 42 && this.renderScale > 0.62) {
        this.renderScale = Math.max(0.62, this.renderScale * 0.82);
        this.perfGoodTime = 0;
        this.applyRenderScale();
      } else if (this.fpsEma > 56 && this.renderScale < 0.995) {
        this.perfGoodTime += 1.5;
        if (this.perfGoodTime >= 6) {
          this.renderScale = Math.min(1, this.renderScale * 1.08);
          this.perfGoodTime = 0;
          this.applyRenderScale();
        }
      } else {
        this.perfGoodTime = 0;
      }
    }

    // Oda geçişi (fade) yönetimi
    if (this.transitionPhase === 'out') {
      this.transitionTimer -= dt;
      this.fadeAlpha = Math.min(1, Math.max(0, 1 - this.transitionTimer / 0.42));
      if (this.transitionTimer <= 0) {
        this.fadeAlpha = 1;
        this.advanceRoom();
        this.transitionPhase = 'in';
        this.transitionTimer = 0.4;
      }
    } else if (this.transitionPhase === 'in') {
      this.transitionTimer -= dt;
      this.fadeAlpha = Math.min(1, Math.max(0, this.transitionTimer / 0.4));
      if (this.transitionTimer <= 0) {
        this.fadeAlpha = 0;
        this.transitionPhase = 'none';
      }
    }

    if (this.running && !this.paused && this.transitionPhase === 'none') {
      this.stepSimulation(dt);
    }

    const flicker = Math.sin(now * 0.006) * 2.2;
    this.arena.brazierLights.forEach((l, i) => {
      l.intensity = 17 + (i % 2 === 0 ? flicker : -flicker * 0.7);
    });
    this.arena.update(dt, this.elapsed);
    this.updateRoomPropsAnim(dt, this.elapsed);
    this.updateBossTelegraph();

    this.updateCameraAndHands(dt);
    this.renderer.render(this.scene, this.camera);

    this.hudThrottle += dt;
    if (this.hudThrottle >= 0.066) {
      this.hudThrottle = 0;
      const alive = this.enemies.filter((e) => !e.dead).length;
      const w = this.warden;
      this.onHud({
        hp: Math.round(this.save.hp),
        maxHp: this.save.maxHp,
        floor: this.save.floor,
        room: this.save.room,
        loopCount: this.save.loopCount,
        enemiesAlive: alive,
        kills: this.save.kills,
        leftCooldownRatio: this.leftCdMax > 0 ? this.leftCd / this.leftCdMax : 0,
        rightCooldownRatio: this.rightCdMax > 0 ? this.rightCd / this.rightCdMax : 0,
        defenseCooldownRatio: this.bashCd / 1.15,
        blocking: this.blocking,
        canGrab: Boolean(!this.heldProp && this.findNearestGrabbable()),
        isHolding: Boolean(this.heldProp),
        bannerText: this.bannerText,
        damageFlash: this.damageFlash,
        hitMarker: this.hitMarker,
        gameOver: this.gameOver,
        rewardChoices: this.rewardChoices,
        leftHand: this.save.leftHand,
        rightHand: this.save.rightHand,
        wheelBroken: this.save.wheelBroken,
        floorName: getFloorName(this.save.floor),
        roomKind: this.roomKind,
        roomLabel: ROOM_KINDS[this.roomKind].label,
        roomIndex: this.save.room,
        roomCount: this.roomPlan.length,
        embers: this.save.embers,
        gateOpen: this.gateOpen,
        doorPrompt: this.computeDoorPrompt(),
        fade: this.fadeAlpha,
        rewardEyebrow: this.rewardEyebrow,
        rewardTitle: this.rewardTitle,
        forgeOpen: this.forgeOpen,
        forgeOffers: this.forgeOffers,
        forgeEmbers: this.save.embers,
        boss:
          w && !w.dead
            ? {
                name: this.floorTheme.wardenName,
                hpRatio: Math.max(0, Math.min(1, w.hp / w.maxHp)),
                armorRatio: getWardenArmorRatio(w),
                enraged: w.enraged,
              }
            : null,
      });
    }
  };

  // ───────────────────────── TEST / DEBUG ─────────────────────────
  debugState(): Record<string, unknown> {
    const w = this.warden;
    return {
      floor: this.save.floor,
      room: this.save.room,
      loopCount: this.save.loopCount,
      roomKind: this.roomKind,
      roomPlan: [...this.roomPlan],
      roomCleared: this.save.roomCleared,
      gateOpen: this.gateOpen,
      transitionPhase: this.transitionPhase,
      fadeAlpha: r2(this.fadeAlpha),
      hp: this.save.hp,
      maxHp: this.save.maxHp,
      embers: this.save.embers,
      kills: this.save.kills,
      enemiesAlive: this.enemies.filter((e) => !e.dead).length,
      warden: w
        ? {
            hp: Math.round(w.hp),
            maxHp: w.maxHp,
            armor: getWardenArmorRatio(w),
            enraged: w.enraged,
            pattern: w.pattern,
          }
        : null,
      rewardChoices: this.rewardChoices ? this.rewardChoices.map((r) => r.id) : null,
      rewardTitle: this.rewardTitle,
      forgeOpen: this.forgeOpen,
      forgeOffers: this.forgeOffers
        ? this.forgeOffers.map((o) => ({ id: o.id, cost: o.cost, affordable: o.affordable }))
        : null,
      playerPos: { x: r2(this.playerPos.x), z: r2(this.playerPos.z) },
      paused: this.paused,
      gameOver: this.gameOver,
      running: this.running,
      unlockedEssences: [...this.save.unlockedEssences],
      banner: this.bannerText,
      fps: r2(this.fpsEma),
      renderScale: r2(this.renderScale),
      particleMult: r2(this.particleMult),
      camKick: r2(this.camKick),
      fovPunch: r2(this.fovPunch),
      hitstop: r2(this.hitstopTimer),
      shake: r2(this.shakeIntensity),
      enemyTypes: this.enemies.filter((e) => !e.dead).map((e) => e.archetype),
    };
  }

  debugKillAll(): void {
    for (const e of [...this.enemies]) {
      if (e.dead) continue;
      this.dealDamageToEnemy(e, e.hp + 500);
      this.killEnemy(e);
    }
  }

  debugSetPlayerPos(x: number, z: number): void {
    this.playerPos.x = x;
    this.playerPos.z = z;
  }

  debugDamageWarden(amount: number): void {
    const w = this.warden;
    if (!w || w.dead) return;
    this.dealDamageToEnemy(w, amount);
    if (w.hp <= 0) this.killEnemy(w);
  }

  debugBuyForge(id: string): boolean {
    return this.buyForgeOffer(id);
  }

  debugCloseForge(): void {
    this.closeForge();
  }

  debugPickReward(id: string): void {
    this.pickReward(id);
  }

  debugSetEmbers(n: number): void {
    this.save.embers = n;
    saveRunSave(this.save);
  }

  debugGoToRoom(room: number, cleared = false): void {
    this.save.room = room;
    this.save.roomCleared = cleared;
    this.enterRoom(cleared);
  }

  debugGoToFloor(floor: number, room = 1, cleared = false): void {
    this.save.floor = floor;
    this.save.room = room;
    this.save.loopCount = getLoopCount(floor);
    this.save.roomCleared = cleared;
    this.enterRoom(cleared);
  }

  debugSkipRoom(): void {
    if (this.transitionPhase !== 'none') return;
    this.advanceRoom();
  }

  debugHealFull(): void {
    this.save.hp = this.save.maxHp;
  }

  debugSpawnEnemy(kind: 'runner' | 'brute' | 'caster' | 'bomber' | 'shielder', x = 0, z = -4): RagdollEnemy {
    const enemy = createRagdollEnemy(
      this.scene,
      RAPIER,
      this.world,
      new THREE.Vector3(x, 0.1, z),
      kind,
      this.enemyScaleMult()
    );
    this.enemies.push(enemy);
    this.roomHadEnemies = true;
    return enemy;
  }

  debugUnlockAll(): void {
    this.save.unlockedEssences = ['light', 'fire', 'stone', 'lightning', 'void', 'frost'];
  }

  debugSetSpell(hand: 'left' | 'right', essence: EssenceId, form: SpellFormId, seal: SpellSealId = 'heavyMass'): void {
    const spell: CraftedSpell = { essence, form, seal };
    this.save[hand === 'left' ? 'leftHand' : 'rightHand'] = spell;
    this.syncHandColors();
  }

  debugSetYaw(y: number): void {
    this.yaw = y;
  }

  debugGetEnemies(): Array<Record<string, unknown>> {
    return this.enemies
      .filter((e) => !e.dead)
      .map((e) => {
        const t = e.torso.body.translation();
        return {
          id: e.id,
          kind: e.archetype,
          hp: Math.round(e.hp),
          maxHp: e.maxHp,
          shield: Math.round(e.shieldHp),
          shieldBroken: e.shieldBroken,
          fuse: r2(e.windupTimer),
          stun: r2(e.stunTimer),
          frost: r2(e.frostTimer),
          burn: r2(e.burnTimer),
          void: r2(e.voidTimer),
          light: r2(e.lightTimer),
          exploded: e.exploded,
          x: r2(t.x),
          z: r2(t.z),
        };
      });
  }

  /** Test için: render ölçeğini elle sabitle (0.62–1). */
  debugSetRenderScale(s: number, lock = true): void {
    this.renderScale = Math.min(1, Math.max(0.5, s));
    this.perfLocked = lock;
    this.applyRenderScale();
  }

  private applyRenderScale(): void {
    const w = this.container.clientWidth || window.innerWidth;
    const h = this.container.clientHeight || window.innerHeight;
    this.renderer.setPixelRatio(this.baseDpr * this.renderScale);
    this.renderer.setSize(w, h);
    this.particleMult = this.renderScale < 0.85 ? 0.55 : 1;
  }

  /** Vuruş hissi: kamera tepmesi (pitch/yaw) + FOV yumruğu. */
  private punchCamera(strength: number, yawDir = 0): void {
    this.camKick = Math.max(this.camKick, strength);
    if (Math.abs(yawDir) > 0.01) this.camKickYaw = yawDir;
    this.fovPunch = Math.max(this.fovPunch, strength * 3.4);
  }

  private handleResize = (): void => {
    const w = this.container.clientWidth || window.innerWidth;
    const h = this.container.clientHeight || window.innerHeight;
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setPixelRatio(this.baseDpr * this.renderScale);
    this.renderer.setSize(w, h);
  };

  dispose(): void {
    cancelAnimationFrame(this.rafId);
    window.removeEventListener('resize', this.handleResize);
    this.renderer.dispose();
  }
}
