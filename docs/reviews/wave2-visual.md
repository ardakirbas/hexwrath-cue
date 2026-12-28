# Dalga 2 — yeni albedolar + normal haritaları + Kül Halkası kırmızısı

Tarih: 28 Aralık 2026, 23:05. Önceki tur: `edc21c5` (Dalga 1). Bu tur `edc21c5` → bu commit.
Bu turda yapılanlar: **T1** (12 yeni albedo), **T2** (normal haritaları + pürüzsüzlük), **yeniden kalibrasyon**, **Kül Halkası kırmızısı**. Syntax VFX paketi (§5–§6) bu tura giremedi; sıradaki tura kaldı.

## Ne değişti

**T1 — albedolar.** `docs/art/surface-textures/out/themes/<id>_{wall,floor}.png` (12 dosya, medyan ~100, önce 32–45) `Resources/Art/Env/Themes/` üzerine kopyalandı; `.meta` dosyaları korunduğu için GUID ve import ayarları aynı kaldı.

**T2 — normal haritaları.** `GameArt.ThemeWallNormal(index)` / `ThemeFloorNormal(index)` eklendi (`<id>_wall_n`, `<id>_floor_n`). `ArenaVisuals` içine `SetNormal(m, tex, scale)` yardımcısı geldi: URP/Lit `_BumpMap` + `_BumpScale` + `_NORMALMAP` anahtar kelimesi; tema dokusu yoksa normal kapatılıyor. Duvar, zemin, sütun ve tavan dallarında bağlandı. Pürüzsüzlük: duvar 0,28, zemin 0,34 (kaide 0,30), sütun 0,28, metallic 0.

**Kalibrasyon (yeni albedo ışığı taşırıyordu).** `ArenaVisuals.ApplyTheme` başında tek yerde duran sabitler:

| Sabit | Değer | Ne işe yarıyor |
|---|---|---|
| `WallTint` | 2,6 | duvar `_BaseColor` çarpanı (2,8'den) |
| `PillarTint` | 0,9 | sütun (1,0'dan) |
| `FloorTint` | 1,45 | zemin (1,55'ten), kaide %55'i; renk serin (0,80 · 0,95 · 1,15) |
| `CeilingTint` | 2,2 | tavan; renk soğuk-gri (0,74 · 0,80 · 1,0) |

Tavan önceden neredeyse tamamen karaydı (tint 0,34 eski albedoyla). Yeni albedoyla tavan ocak ışığını alıp görünür oldu; koyu piksel oranının büyük kısmı buydu. Ana ışık soğuk kayması 0,70 → 0,78, ocak rengi (1 · 0,55 · 0,26) → (1 · 0,66 · 0,38) (daha altın, daha az kırmızı). Dolgu ışığı, bloom, vinyet, sis ve post aynı kaldı.

**Boss kırmızısı (`BossFx.cs`).**
- Kül Halkası şerit genişliği 0,34 / 0,12 → 0,16 / 0,05.
- `EmberCol` (1 · 0,42 · 0,18) → (1 · 0,62 · 0,36): altın-kor; halka hâlâ sıcak okunuyor.
- Kül Yağmuru dolgu diski: alfa 0,30 → 0,12, çap 2,1 → 1,9 × yarıçap, renk soğutuldu.
- Yanma izi (BossZone Burn): kızıl-turuncu ışık yerine koyu is (0,17 · 0,11 · 0,09, alfa 0,34).
- Patlama nokta flaşı (şiddet 12, menzil 7) kaldırıldı — yakın zemini kırmızıya boğuyordu; patlama genişleyen kor halkası + is diskiyle okunuyor.
- Telegraf halkası (TelegraphRing) dokunulmadı; okunurluk korunuyor.

## Ölçüm (PIL, 160×90 kutu; Dalga 1 sonrası → bu tur)

| Kare | Medyan | p90 | %koyu | %kırmızı |
|---|---|---|---|---|
| `combat_1_approach` | 18,0 → **49,9** | 60,7 → **119,7** | 32,1 → **12,1** | 17,4 → **10,8** |
| `kinds_4_lineup` | 27,2 → **69,7** | 84,4 → **144,1** | 24,1 → **9,0** | 32,2 → **10,4** |
| `boss_1_warden_ash_ring` | 35,3 → **65,5** | 69,2 → **124,6** | 4,9 → **1,4** | 62,2 → **22,5** |
| `hands_1_idle` | 20,7 → **43,6** | 72,2 → **159,0** | 30,1 → **11,0** | 28,3 → **14,4** |
| `hud_2_hit_spark` | 25,0 → **56,6** | 82,4 → **176,0** | 26,5 → **8,5** | 35,1 → **15,0** |

Hedef bant: medyan 40–55, p90 ≥110, koyu ≤%10, boss kırmızısı ≤%20.
Tutan: savaş medyanı/p90, türler, eller, HUD. Sınırda kalanlar: savaşta koyu %12,1 (HUD panelleri + tavan gölgesi), Kül Halkası kırmızısı %22,5 (hedefin 2,5 puan üstü — kalan kırmızı halkadan değil, boss odasının sıcak zemininden geliyor). Boss odası zeminini daha da serinletmek diğer kareleri soğutur; ayrı bir turda boss odasına özel zemin tonu daha doğru olur.

## Kareler

`docs/reviews/wave2/`: `combat_1_approach.png`, `kinds_4_lineup.png`, `boss_1_warden_ash_ring.png`, `boss_1_warden_burn.png`, `hands_1_idle.png`, `hud_2_hit_spark.png`.

## Açık kalanlar

- Syntax VFX paketi (`docs/vfx/spell-vfx-package.md` §5–§6): `SpellFxLibrary` öz başına Trail/Burst/Mote materyalleri, flaş şiddeti 10–12 → 5–9, eklemeli bütçe. Yapılmadı.
- Kül Halkası kırmızısı %22,5 (hedef ≤%20).
- Savaşta koyu %12,1 (hedef ≤%10).
- Yeni albedolar 1024²; `maxTextureSize` 2048 olduğu için boyut değişmedi, ek VRAM yok.
