export type EssenceId =
  | 'light'
  | 'fire'
  | 'stone'
  | 'lightning'
  | 'wind'
  | 'water'
  | 'blood'
  | 'acid'
  | 'bone'
  | 'void'
  | 'frost'
  | 'time';

export type SpellFormId =
  | 'heavyOrb'
  | 'thinSpear'
  | 'shockwave'
  | 'heavyFist'
  | 'cleaveScythe'
  | 'totem'
  | 'vortex'
  | 'chain'
  | 'groundSlam'
  | 'flail';

export type SpellSealId =
  | 'heavyMass'
  | 'gravityPull'
  | 'ricochet'
  | 'echoDelay'
  | 'split'
  | 'linkChain';

export type ExceptionReactionId =
  | 'none'
  | 'thermalShock'
  | 'eclipse'
  | 'temporalBleed'
  | 'quakeTide'
  | 'soulShock'
  | 'plagueTempest';

export interface EssenceDef {
  id: EssenceId;
  index: number; // 0..11 clock position
  hour: string;
  nameTr: string;
  color: string;
  emissive: number;
  glow: number;
  verticalSlice: boolean;
}

export interface SpellFormDef {
  id: SpellFormId;
  nameTr: string;
  shortTr: string;
  kind: 'ranged' | 'melee' | 'area' | 'summon';
  cooldown: number;
  baseDamage: number;
  baseForce: number; // desired knockback speed in m/s (mass-independent!)
}

export interface SpellSealDef {
  id: SpellSealId;
  nameTr: string;
  shortTr: string;
}

export interface CraftedSpell {
  essence: EssenceId;
  form: SpellFormId;
  seal: SpellSealId;
}

export interface RunSaveData {
  version: number;
  floor: number;
  room: number;
  loopCount: number;
  floorSeed: number;
  roomCleared: boolean;
  hp: number;
  maxHp: number;
  kills: number;
  embers: number;
  damageMult: number;
  forceMult: number;
  cooldownMult: number;
  damageTakenMult: number;
  enemySpeedMult: number;
  wheelBroken: boolean;
  unlockedEssences: EssenceId[];
  formBoons: Record<SpellFormId, number>;
  sealBoons: Record<SpellSealId, number>;
  relics: string[];
  deals: string[];
  spellSizeMult: number;
  leftHand: CraftedSpell;
  rightHand: CraftedSpell;
  savedAt: number;
}

export function createDefaultFormBoons(): Record<SpellFormId, number> {
  return {
    heavyOrb: 0,
    thinSpear: 0,
    shockwave: 0,
    heavyFist: 0,
    cleaveScythe: 0,
    totem: 0,
    vortex: 0,
    chain: 0,
    groundSlam: 0,
    flail: 0,
  };
}

export function createDefaultSealBoons(): Record<SpellSealId, number> {
  return { heavyMass: 0, gravityPull: 0, ricochet: 0, echoDelay: 0, split: 0, linkChain: 0 };
}

export const DEFAULT_UNLOCKED_ESSENCES: EssenceId[] = ['fire', 'frost', 'void'];
export const LOCKED_ESSENCE_POOL: EssenceId[] = ['light', 'stone', 'lightning', 'wind', 'water', 'blood', 'acid', 'bone', 'time'];

/** Form ustalığı: her seviye +%18 hasar, -%10 bekleme. */
export function formBoonPower(level: number): number {
  return 1 + 0.18 * Math.max(0, level);
}
export function formBoonCooldownMult(level: number): number {
  return Math.max(0.4, 1 - 0.1 * Math.max(0, level));
}
/** Mühür ustalığı: her seviye +%12 mühür gücü (ek etkiler). */
export function sealBoonPower(level: number): number {
  return 1 + 0.12 * Math.max(0, level);
}

/** Döngü (Loop 2+) ölçekleme: her döngü +%25 düşman canı, +%15 düşman hasarı, +%20 kor. */
export function loopHpMult(loop: number): number {
  return 1 + 0.25 * Math.max(0, loop);
}
export function loopDmgMult(loop: number): number {
  return 1 + 0.15 * Math.max(0, loop);
}
export function loopEmberMult(loop: number): number {
  return 1 + 0.2 * Math.max(0, loop);
}
/** Kat başına 6 tema; bir döngü 6 kat. */
export const FLOORS_PER_LOOP = 6;

/** 12'li Büyük Öz Dairesi (saat kadranı sırası 0..11 — EssenceWheel.cs ile birebir aynı). */
export const ESSENCES: EssenceDef[] = [
  { id: 'light', index: 0, hour: '12:00', nameTr: 'Işık', color: '#ffd97d', emissive: 0xffc84a, glow: 0xffe8a3, verticalSlice: true },
  { id: 'fire', index: 1, hour: '01:00', nameTr: 'Ateş', color: '#ff6429', emissive: 0xff4500, glow: 0xff9b38, verticalSlice: true },
  { id: 'stone', index: 2, hour: '02:00', nameTr: 'Kaya', color: '#c48f5a', emissive: 0x9c6734, glow: 0xdcb482, verticalSlice: true },
  { id: 'lightning', index: 3, hour: '03:00', nameTr: 'Yıldırım', color: '#78d5ff', emissive: 0x2fb3ff, glow: 0xb7ebff, verticalSlice: true },
  { id: 'wind', index: 4, hour: '04:00', nameTr: 'Rüzgar', color: '#a8f0c6', emissive: 0x4fd18e, glow: 0xc9fae0, verticalSlice: true },
  { id: 'water', index: 5, hour: '05:00', nameTr: 'Su', color: '#3b9eff', emissive: 0x1669d9, glow: 0x7cbfff, verticalSlice: true },
  { id: 'blood', index: 6, hour: '06:00', nameTr: 'Kan', color: '#d92638', emissive: 0x9e0c1d, glow: 0xff5465, verticalSlice: true },
  { id: 'acid', index: 7, hour: '07:00', nameTr: 'Asit', color: '#8ef02c', emissive: 0x5cbf08, glow: 0xc3ff6b, verticalSlice: true },
  { id: 'bone', index: 8, hour: '08:00', nameTr: 'Kemik', color: '#d4ccb8', emissive: 0x968c76, glow: 0xede6d5, verticalSlice: true },
  { id: 'void', index: 9, hour: '09:00', nameTr: 'Boşluk', color: '#a65eff', emissive: 0x6f22d9, glow: 0xd0a3ff, verticalSlice: true },
  { id: 'frost', index: 10, hour: '10:00', nameTr: 'Buz', color: '#5ef2ff', emissive: 0x0eb8d4, glow: 0xb8f9ff, verticalSlice: true },
  { id: 'time', index: 11, hour: '11:00', nameTr: 'Zaman', color: '#e6b8ff', emissive: 0xa25ad9, glow: 0xf4dcff, verticalSlice: true },
];

export const ESSENCE_MAP: Record<EssenceId, EssenceDef> = Object.fromEntries(
  ESSENCES.map((e) => [e.id, e])
) as Record<EssenceId, EssenceDef>;

/** TÜM 12 Öz oynanabilir (6 tam İstisna çifti: Ateş↔Buz, Işık↔Boşluk, Kan↔Zaman, Kaya↔Su, Yıldırım↔Kemik, Rüzgar↔Asit). */
export const VERTICAL_SLICE_ESSENCES: EssenceId[] = ['light', 'fire', 'stone', 'lightning', 'wind', 'water', 'blood', 'acid', 'bone', 'void', 'frost', 'time'];

export const SPELL_FORMS: SpellFormDef[] = [
  { id: 'heavyOrb', nameTr: 'Ağır Gülle', shortTr: 'Gülle', kind: 'ranged', cooldown: 0.56, baseDamage: 34, baseForce: 13.5 },
  { id: 'thinSpear', nameTr: 'İnce Mızrak', shortTr: 'Mızrak', kind: 'ranged', cooldown: 0.36, baseDamage: 22, baseForce: 8.5 },
  { id: 'shockwave', nameTr: 'Şok Dalgası', shortTr: 'Dalga', kind: 'area', cooldown: 0.82, baseDamage: 22, baseForce: 15.5 },
  { id: 'heavyFist', nameTr: 'Ağır Yumruk', shortTr: 'Yumruk', kind: 'melee', cooldown: 0.34, baseDamage: 42, baseForce: 16.5 },
  { id: 'cleaveScythe', nameTr: 'Ruh Tırpanı', shortTr: 'Tırpan', kind: 'melee', cooldown: 0.48, baseDamage: 36, baseForce: 13.0 },
  { id: 'totem', nameTr: 'Rün Totemi', shortTr: 'Totem', kind: 'summon', cooldown: 1.45, baseDamage: 16, baseForce: 9.0 },
  { id: 'vortex', nameTr: 'Girdap Küresi', shortTr: 'Girdap', kind: 'area', cooldown: 0.95, baseDamage: 14, baseForce: 7.5 },
  { id: 'chain', nameTr: 'Zincir', shortTr: 'Zincir', kind: 'ranged', cooldown: 0.62, baseDamage: 26, baseForce: 10.5 },
  { id: 'groundSlam', nameTr: 'Yere Çakılan Çekiç', shortTr: 'Çekiç', kind: 'melee', cooldown: 0.72, baseDamage: 48, baseForce: 15.0 },
  { id: 'flail', nameTr: 'Zincirli Gürz', shortTr: 'Gürz', kind: 'melee', cooldown: 0.58, baseDamage: 30, baseForce: 17.0 },
];

export const SPELL_FORM_MAP: Record<SpellFormId, SpellFormDef> = Object.fromEntries(
  SPELL_FORMS.map((f) => [f.id, f])
) as Record<SpellFormId, SpellFormDef>;

export const SPELL_SEALS: SpellSealDef[] = [
  { id: 'heavyMass', nameTr: 'Ağır Kütle', shortTr: 'Kütle' },
  { id: 'gravityPull', nameTr: 'Çekim', shortTr: 'Çekim' },
  { id: 'ricochet', nameTr: 'Sekme', shortTr: 'Sekme' },
  { id: 'echoDelay', nameTr: 'Gecikme', shortTr: 'Yankı' },
  { id: 'split', nameTr: 'Bölünme', shortTr: '3x' },
  { id: 'linkChain', nameTr: 'Zincirleme', shortTr: 'Zincir' },
];

export const SPELL_SEAL_MAP: Record<SpellSealId, SpellSealDef> = Object.fromEntries(
  SPELL_SEALS.map((s) => [s.id, s])
) as Record<SpellSealId, SpellSealDef>;

const EXCEPTION_PAIRS: Array<[EssenceId, EssenceId, ExceptionReactionId, string]> = [
  ['fire', 'frost', 'thermalShock', 'Termal Şok'],
  ['light', 'void', 'eclipse', 'Tutulma'],
  ['blood', 'time', 'temporalBleed', 'Zaman Kanaması'],
  ['stone', 'water', 'quakeTide', 'Deprem Akıntısı'],
  ['lightning', 'bone', 'soulShock', 'Ruh Şoku'],
  ['wind', 'acid', 'plagueTempest', 'Zehir Fırtınası'],
];

export function areNeighbors(a: EssenceId, b: EssenceId): boolean {
  if (a === b) return false;
  const ia = ESSENCE_MAP[a].index;
  const ib = ESSENCE_MAP[b].index;
  const diff = Math.abs(ia - ib);
  return diff === 1 || diff === ESSENCES.length - 1;
}

export function getExceptionPair(a: EssenceId, b: EssenceId): { id: ExceptionReactionId; nameTr: string } | null {
  for (const [x, y, id, nameTr] of EXCEPTION_PAIRS) {
    if ((a === x && b === y) || (a === y && b === x)) {
      return { id, nameTr };
    }
  }
  return null;
}

export function getExceptionPartner(a: EssenceId): { partner: EssenceId; nameTr: string } | null {
  for (const [x, y, , nameTr] of EXCEPTION_PAIRS) {
    if (a === x) return { partner: y, nameTr };
    if (a === y) return { partner: x, nameTr };
  }
  return null;
}

export function canPairEssences(a: EssenceId, b: EssenceId, wheelBroken = false): boolean {
  if (wheelBroken) return true;
  if (a === b) return true;
  if (areNeighbors(a, b)) return true;
  return getExceptionPair(a, b) !== null;
}

export const SAVE_VERSION = 4;
export const SAVE_KEY = 'hexwrath_run_save_v2';

export function createDefaultSave(): RunSaveData {
  return {
    version: SAVE_VERSION,
    floor: 1,
    room: 1,
    loopCount: 0,
    floorSeed: 20261227,
    roomCleared: false,
    hp: 100,
    maxHp: 100,
    kills: 0,
    embers: 0,
    damageMult: 1,
    forceMult: 1,
    cooldownMult: 1,
    damageTakenMult: 1,
    enemySpeedMult: 1,
    wheelBroken: false,
    unlockedEssences: [...DEFAULT_UNLOCKED_ESSENCES],
    formBoons: createDefaultFormBoons(),
    sealBoons: createDefaultSealBoons(),
    relics: [],
    deals: [],
    spellSizeMult: 1,
    leftHand: { essence: 'frost', form: 'thinSpear', seal: 'gravityPull' },
    rightHand: { essence: 'fire', form: 'heavyOrb', seal: 'heavyMass' },
    savedAt: Date.now(),
  };
}

export function loadRunSave(): RunSaveData | null {
  try {
    const raw = localStorage.getItem(SAVE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as Partial<RunSaveData>;
    if (!parsed || !parsed.leftHand || !parsed.rightHand) return null;
    const base = createDefaultSave();
    const merged: RunSaveData = {
      ...base,
      ...parsed,
      version: SAVE_VERSION,
      unlockedEssences: Array.isArray(parsed.unlockedEssences)
        ? (parsed.unlockedEssences as EssenceId[])
        : [...base.unlockedEssences],
      formBoons: { ...base.formBoons, ...(parsed.formBoons ?? {}) },
      sealBoons: { ...base.sealBoons, ...(parsed.sealBoons ?? {}) },
      relics: Array.isArray(parsed.relics) ? parsed.relics : [],
      deals: Array.isArray(parsed.deals) ? parsed.deals : [],
      spellSizeMult: typeof parsed.spellSizeMult === 'number' && Number.isFinite(parsed.spellSizeMult) && parsed.spellSizeMult > 0 ? parsed.spellSizeMult : 1,
    };
    // Eski kayıtlardan geçiş: ellerdeki özler açılmış sayılır, döngü kat sayısından türetilir.
    for (const hand of [merged.leftHand, merged.rightHand]) {
      if (hand?.essence && !merged.unlockedEssences.includes(hand.essence)) {
        merged.unlockedEssences.push(hand.essence);
      }
    }
    if (typeof parsed.floorSeed !== 'number' || !Number.isFinite(parsed.floorSeed)) {
      merged.floorSeed = base.floorSeed;
    }
    if (typeof parsed.loopCount !== 'number') {
      merged.loopCount = Math.floor((Math.max(1, merged.floor) - 1) / 6);
    }
    if (!Number.isFinite(merged.floor) || merged.floor < 1) merged.floor = 1;
    if (!Number.isFinite(merged.room) || merged.room < 1) merged.room = 1;
    if (!Number.isFinite(merged.cooldownMult) || merged.cooldownMult <= 0) merged.cooldownMult = 1;
    if (!Number.isFinite(merged.damageTakenMult) || merged.damageTakenMult <= 0) merged.damageTakenMult = 1;
    if (!Number.isFinite(merged.enemySpeedMult) || merged.enemySpeedMult <= 0) merged.enemySpeedMult = 1;
    if (!Number.isFinite(merged.embers)) merged.embers = 0;
    merged.roomCleared = Boolean(merged.roomCleared);
    return merged;
  } catch {
    return null;
  }
}

export function saveRunSave(data: RunSaveData): void {
  try {
    data.savedAt = Date.now();
    localStorage.setItem(SAVE_KEY, JSON.stringify(data));
  } catch {
    // ignore storage quota errors
  }
}

export function clearRunSave(): void {
  try {
    localStorage.removeItem(SAVE_KEY);
  } catch {
    // ignore
  }
}
