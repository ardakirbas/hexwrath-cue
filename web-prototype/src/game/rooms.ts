import {
  SPELL_FORM_MAP,
  SPELL_SEAL_MAP,
  type SpellFormId,
  type SpellSealId,
} from './data';

export type RoomKind = 'combat' | 'altar' | 'deal' | 'forge' | 'secret' | 'boss';

export interface RoomKindInfo {
  label: string;
  short: string;
  eyebrow: string;
  hint: string;
  accent: string;
}

export const ROOM_KINDS: Record<RoomKind, RoomKindInfo> = {
  combat: {
    label: 'SAVAŞ ODASI',
    short: 'SAVAŞ',
    eyebrow: 'ODA TEMİZLENDİ',
    hint: 'Düşmanları devir — kapı açılır.',
    accent: '#ff6429',
  },
  altar: {
    label: 'RİTÜEL SUNAĞI',
    short: 'SUNAK',
    eyebrow: 'RİTÜEL SUNAĞI',
    hint: 'Bir Öz, Form ya da Mühür seç.',
    accent: '#ffd97d',
  },
  deal: {
    label: 'BEDEL ODASI',
    short: 'BEDEL',
    eyebrow: 'BEDEL ODASI',
    hint: 'Lanetli bir anlaşma yap ya da reddet.',
    accent: '#d92638',
  },
  forge: {
    label: 'ZANAAT OCAĞI',
    short: 'OCAK',
    eyebrow: 'ZANAAT OCAĞI',
    hint: 'Kor ile parçalarını yükselt.',
    accent: '#ff9b38',
  },
  secret: {
    label: 'GİZLİ ODA',
    short: 'GİZLİ',
    eyebrow: 'GİZLİ ODA',
    hint: 'Kadim bir eser seni bekliyor.',
    accent: '#a65eff',
  },
  boss: {
    label: 'MUHAFIZ ODASI',
    short: 'MUHAFIZ',
    eyebrow: 'MUHAFIZ DEVRİLDİ',
    hint: 'Zırhını kır, kat geçidini aç.',
    accent: '#ffb347',
  },
};

export interface FloorTheme {
  id: string;
  nameTr: string;
  tagline: string;
  wardenName: string;
  bg: number;
  fog: number;
  fogDensity: number;
  floorBase: string;
  floorMortar: string;
  wallBase: string;
  wallMortar: string;
  pillarBase: string;
  pillarMortar: string;
  trim: number;
  runeA: number;
  runeB: number;
  braziers: [number, number, number, number];
  hemiSky: number;
  hemiGround: number;
  hemiIntensity: number;
  dirColor: number;
  dirIntensity: number;
  ringA: number;
  ringB: number;
  gateColor: number;
  enemyWeights: { runner: number; brute: number; caster: number; bomber: number; shielder: number };
}

export const FLOOR_THEMES: FloorTheme[] = [
  {
    id: 'cathedral',
    nameTr: 'KÜLLÜ KATEDRAL',
    tagline: 'Kor yağmuru altında yıkılmış nefler',
    wardenName: 'KÜL MUHAFIZI',
    bg: 0x0d090b,
    fog: 0x1a1113,
    fogDensity: 0.034,
    floorBase: '#2d2326',
    floorMortar: '#150e10',
    wallBase: '#35272a',
    wallMortar: '#1b1114',
    pillarBase: '#423134',
    pillarMortar: '#1f1417',
    trim: 0x6b5134,
    runeA: 0xff6429,
    runeB: 0xffc46b,
    braziers: [0xff7a2e, 0xffc46b, 0xff5a26, 0xffa040],
    hemiSky: 0x9a7d86,
    hemiGround: 0x1c1216,
    hemiIntensity: 0.78,
    dirColor: 0xffd9c2,
    dirIntensity: 0.85,
    ringA: 0xff6429,
    ringB: 0xffd97d,
    gateColor: 0xffb066,
    enemyWeights: { runner: 0.34, brute: 0.2, caster: 0.24, bomber: 0.14, shielder: 0.08 },
  },
  {
    id: 'crypt',
    nameTr: 'ZİNCİRLİ MAHZEN',
    tagline: 'Paslı zincirlerin ve fısıltıların katı',
    wardenName: 'ZİNCİR MUHAFIZI',
    bg: 0x0a0708,
    fog: 0x1a0d0d,
    fogDensity: 0.038,
    floorBase: '#2c2528',
    floorMortar: '#120c0e',
    wallBase: '#33282b',
    wallMortar: '#170f11',
    pillarBase: '#3e2f30',
    pillarMortar: '#1c1214',
    trim: 0x6b4634,
    runeA: 0xff3b3b,
    runeB: 0xff9a4a,
    braziers: [0xff3b3b, 0xff8a3c, 0xff5560, 0xffb060],
    hemiSky: 0x93707a,
    hemiGround: 0x150e10,
    hemiIntensity: 0.74,
    dirColor: 0xffcdb8,
    dirIntensity: 0.78,
    ringA: 0xff3b3b,
    ringB: 0xff9a4a,
    gateColor: 0xff6a5a,
    enemyWeights: { runner: 0.26, brute: 0.3, caster: 0.2, bomber: 0.12, shielder: 0.12 },
  },
  {
    id: 'belltower',
    nameTr: 'DONMUŞ ÇAN KULESİ',
    tagline: 'Buz tutmuş çanların çaldığı zirve',
    wardenName: 'DONMUŞ MUHAFIZ',
    bg: 0x080b12,
    fog: 0x0f1828,
    fogDensity: 0.036,
    floorBase: '#232d3e',
    floorMortar: '#0f1624',
    wallBase: '#2a374c',
    wallMortar: '#121b2c',
    pillarBase: '#374863',
    pillarMortar: '#182437',
    trim: 0x5a6b86,
    runeA: 0x5ef2ff,
    runeB: 0xd6f6ff,
    braziers: [0x5ef2ff, 0x9bd7ff, 0xd6f6ff, 0x4fb7ff],
    hemiSky: 0x8fa8d6,
    hemiGround: 0x101726,
    hemiIntensity: 0.8,
    dirColor: 0xdcecff,
    dirIntensity: 0.88,
    ringA: 0x5ef2ff,
    ringB: 0xbdefff,
    gateColor: 0x8fe9ff,
    enemyWeights: { runner: 0.24, brute: 0.18, caster: 0.34, bomber: 0.14, shielder: 0.1 },
  },
  {
    id: 'bonebridges',
    nameTr: 'YÜZEN KEMİK KÖPRÜLERİ',
    tagline: 'Boşlukta asılı kemik kemerler',
    wardenName: 'KEMİK MUHAFIZ',
    bg: 0x0a090e,
    fog: 0x161320,
    fogDensity: 0.04,
    floorBase: '#2f2b2b',
    floorMortar: '#141116',
    wallBase: '#353130',
    wallMortar: '#18141a',
    pillarBase: '#48413a',
    pillarMortar: '#201b1f',
    trim: 0x8a7550,
    runeA: 0xe6d9a8,
    runeB: 0xa65eff,
    braziers: [0xe6d9a8, 0xa65eff, 0xd4c58c, 0x8f5cff],
    hemiSky: 0xa79bb5,
    hemiGround: 0x15121a,
    hemiIntensity: 0.78,
    dirColor: 0xf2e6c8,
    dirIntensity: 0.84,
    ringA: 0xe6d9a8,
    ringB: 0xa65eff,
    gateColor: 0xc9b6ff,
    enemyWeights: { runner: 0.28, brute: 0.24, caster: 0.2, bomber: 0.16, shielder: 0.12 },
  },
  {
    id: 'acidpit',
    nameTr: 'ASİT KUYUSU',
    tagline: 'Yeşil buharın ve eriyen taşların dibi',
    wardenName: 'ASİT KOLOSU',
    bg: 0x080c07,
    fog: 0x121c0c,
    fogDensity: 0.042,
    floorBase: '#252d22',
    floorMortar: '#0e140c',
    wallBase: '#2b3426',
    wallMortar: '#11180f',
    pillarBase: '#39452f',
    pillarMortar: '#172012',
    trim: 0x6f7d3a,
    runeA: 0x8ef02c,
    runeB: 0xd8ff7a,
    braziers: [0x8ef02c, 0xc3ff6b, 0x5cbf08, 0xb6f542],
    hemiSky: 0x9db58a,
    hemiGround: 0x0f150c,
    hemiIntensity: 0.76,
    dirColor: 0xe2ffc4,
    dirIntensity: 0.8,
    ringA: 0x8ef02c,
    ringB: 0xd8ff7a,
    gateColor: 0xb9ff5e,
    enemyWeights: { runner: 0.22, brute: 0.2, caster: 0.18, bomber: 0.26, shielder: 0.14 },
  },
  {
    id: 'timefracture',
    nameTr: 'ZAMAN ÇÖKÜĞÜ',
    tagline: 'Kum saatinin kırıldığı son kat',
    wardenName: 'ZAMAN HÜKÜMDARI',
    bg: 0x0b0810,
    fog: 0x1a1426,
    fogDensity: 0.044,
    floorBase: '#2b2733',
    floorMortar: '#120f1a',
    wallBase: '#322d3c',
    wallMortar: '#15111e',
    pillarBase: '#443c54',
    pillarMortar: '#1d1729',
    trim: 0x7a6a94,
    runeA: 0xe6b8ff,
    runeB: 0x9a7bff,
    braziers: [0xe6b8ff, 0xa25ad9, 0xc9a3ff, 0x7d5cff],
    hemiSky: 0xae9fc9,
    hemiGround: 0x13101b,
    hemiIntensity: 0.8,
    dirColor: 0xf0e2ff,
    dirIntensity: 0.84,
    ringA: 0xe6b8ff,
    ringB: 0x9a7bff,
    gateColor: 0xd7b8ff,
    enemyWeights: { runner: 0.26, brute: 0.2, caster: 0.3, bomber: 0.14, shielder: 0.1 },
  },
];

const ROMAN = ['', 'I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X'];
export const FLOORS_PER_LOOP = 6;

/** Kat 5 → Asit Kolosu, Kat 6 → Zaman Hükümdarı; diğer katlarda Muhafız (döngülerde de aynı sıra). */
export type BossKind = 'warden' | 'colossus' | 'sovereign';
export function getBossKind(floor: number): BossKind {
  const idx = ((Math.max(1, floor) - 1) % FLOORS_PER_LOOP + FLOORS_PER_LOOP) % FLOORS_PER_LOOP;
  if (idx === 4) return 'colossus';
  if (idx === 5) return 'sovereign';
  return 'warden';
}

export function getFloorTheme(floor: number): FloorTheme {
  const idx = ((Math.max(1, floor) - 1) % FLOOR_THEMES.length + FLOOR_THEMES.length) % FLOOR_THEMES.length;
  return FLOOR_THEMES[idx];
}

export function getFloorName(floor: number): string {
  const theme = getFloorTheme(floor);
  const cycle = Math.floor((Math.max(1, floor) - 1) / FLOOR_THEMES.length);
  return cycle > 0 ? `${theme.nameTr} ${ROMAN[Math.min(ROMAN.length - 1, cycle)]}` : theme.nameTr;
}

export function getLoopCount(floor: number): number {
  return Math.floor((Math.max(1, floor) - 1) / FLOORS_PER_LOOP);
}

export function mulberry32(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function hashSeed(...nums: number[]): number {
  let h = 2166136261;
  for (const n of nums) {
    h ^= Math.floor(n) + 0x9e3779b9;
    h = Math.imul(h, 16777619);
    h ^= h >>> 13;
  }
  return h >>> 0;
}

/**
 * Kat planı: 4 oda (döngüde 5).
 * [Savaş, Sunak/Etkinlik, Etkinlik/Sunak, Muhafız] — etkinlik odası katlara göre döner:
 * Gizli Oda → Bedel Odası → Zanaat Ocağı.
 */
export function buildFloorPlan(seed: number, floor: number, loop: number): RoomKind[] {
  const rng = mulberry32(hashSeed(seed, floor, loop, 77));
  const eventCycle: RoomKind[] = ['secret', 'deal', 'forge'];
  const event = eventCycle[(Math.max(1, floor) - 1) % eventCycle.length];
  const plan: RoomKind[] = ['combat', 'altar', event, 'boss'];
  if (rng() < 0.45) {
    plan[1] = event;
    plan[2] = 'altar';
  }
  if (loop > 0) plan.splice(1, 0, 'combat');
  return plan;
}

export function formBoonDesc(formId: SpellFormId): string {
  const f = SPELL_FORM_MAP[formId];
  return `${f.nameTr}: hasar +%18, bekleme -%10`;
}

export function sealBoonDesc(sealId: SpellSealId): string {
  const s = SPELL_SEAL_MAP[sealId];
  switch (sealId) {
    case 'heavyMass':
      return `${s.nameTr}: ağır vuruş gücü +%12`;
    case 'gravityPull':
      return `${s.nameTr}: çekim alanı +1.2m`;
    case 'ricochet':
      return `${s.nameTr}: +1 sekme`;
    case 'echoDelay':
      return `${s.nameTr}: yankı hasarı +%12`;
    case 'split':
      return `${s.nameTr}: çarpınca 3 parça; ustalık +2 yan parça, hasar +%12`;
    case 'linkChain':
      return `${s.nameTr}: +1 bağ, paylaşılan hasar +%8`;
  }
}

export const ROMAN_NUMERALS = ROMAN;
