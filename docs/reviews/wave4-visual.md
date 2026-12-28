# Dalga 4 — büyü VFX paketi (Syntax `7d145bc`) bağlandı

Tarih: 29 Aralık 2026, 01:05. Önceki tur: `7a8c735` (ışık). Bu tur ayrı commit.
Kaynak: `docs/vfx/unity-binding-checklist.md` (6 adım), `docs/vfx/spell-vfx-package.md` §1–§6.

## Ne değişti

**Adım 1 — `SpellFxLibrary`: tek parlama materyali yerine üç materyal.** `trailCache` / `burstCache` / `moteCache`; `FxMaterial(palette, es, kind)` eklemeli VFX materyalinin kopyası + `ess_<id>_<kind>` dokusu (36 PNG zaten `Resources/Art/Vfx/` altındaydı) + ton tablosu. Yeni `FxBillboard` bileşeni (`Spells/FxBillboard.cs`): kameraya dönen (veya yatay) eklemeli quad, `MaterialPropertyBlock` ile renk, ömürlüyse 0,6→1,0 ölçek + alfa → 0.
- §1 ton tablosu kodda: `core` (çekirdek), `edge` (kuyruk), gövde ışıma çarpanı (1,6–3,2; eski 1,6–4,2) ve öz başına nokta ışık şiddeti/menzili (5–9 / 4–6).
- `AttachTrail`: `trail` materyali, başlangıç `core` α 0,92 → son `edge` α 0.
- `AttachParticles`: `mote` materyali, `core` renk, boyut ×1,15, **2×2 atlas** (`TextureSheetAnimation`, hücre: 0 kıvılcım · 1 damla · 2 halka · 3 küme).

**Adım 2 — mermiler (`SpellProjectile.cs`).** İz genişliği `radius×1,6 → ×2,1`; mızrak 6r → 9r uzunluk, iz ömrü 0,14 → 0,30 sn; gülle/girdap/zincir başına **hale quad'ı** (`AttachHalo`, `radius×4.5`, α 0,55, 30°/sn — Işık ve Kemik'te ×0,72); zincir hattı `trail` materyali, genişlik 0,08 → 0,14, renk `core`; mermi ışığı öz tablosundan (burgaç ×1,3).

**Adım 3 — patlamalar (`SpellEffects.cs`, `GameFeel.cs`).** Atış flaşları 10–12 → öz tablosu (5–9); gülle patlaması 18 → 14, halka genişliği 0,16 → 0,20 + `SpawnBurst(radius×2)`; mızrak 8 → 7 + `SpawnBurst(0,6)`; şok dalgası 14 → 12 + yerde yatay çakma (α 0,35); yumruk 9 → 8 + 1,2 m çakma; çekiç 18 → 14 + dikey 1,4 m ve yatay `radius×1,4`; zincir 12 → 9 + 0,9 m; `RingVfx.Spawn` varsayılan genişlik 0,14 → 0,20.

**Adım 4 — totem / gecikmeli darbe (`TotemEntity.cs`, `DelayedPulse.cs`).** Halka genişlikleri 0,20 / 0,18; gecikmeli darbe ışığı 30 → 18 + `radius×1,8` çakma.

**Adım 5 — F5 (rün 0,6×, ikinci el soluk, biyom çakışması):** uygulanmadı (aşağıda açık).

**Ek düzeltme (`AutoShot.cs`).** Otomatik kareler eski `EnemyArchetype` yolundan (kutu gövde) düşman doğuruyordu; `SpawnEnemyKind(EnemyKind.Runner|Brute|Caster)` yoluna çevrildi. Artık `combat_*` karelerinde gerçek iskelet/şövalye modelleri görünüyor (öncesi: kutu gövde + küre kafa).

## Ölçüm (PIL, 160×90)

| Kare | Medyan | p90 | %koyu | Işıma% | Hale% | >220% |
|---|---|---|---|---|---|---|
| `combat_1_approach` | 48,7 → **49,2** | 109,7 → **108,5** | 3,7 → **2,1** | 2,2 → **2,1** | 19,4 → **19,2** | 0,43 → **0,25** |
| `combat_3_cast` | 47,4 → **48,5** | 116,0 → **113,2** | 4,8 → **2,2** | 2,6 → **3,6** | 20,5 → **18,6** | 0,30 → **0,26** |
| `combat_4_impact` | 49,2 → **46,9** | 110,1 → **108,6** | 2,5 → **2,1** | 2,3 → **2,3** | 19,4 → **18,4** | 0,29 → **0,27** |
| `kinds_4_lineup` | 55,8 → **55,9** | 135,4 → **135,7** | 3,1 → **3,1** | 3,6 → **3,6** | 31,3 → **31,4** | 0,26 → **0,25** |
| `boss_1_warden_ash_ring` | 57,9 → **52,5** | 124,0 → **117,7** | 0,5 → **0,5** | 2,5 → **2,2** | 25,7 → **21,8** | 0,32 → **0,30** |

`ziggurat-vfx-metrics-syntax.py combat_4_impact.png`: glow 2,5 (hedef %2–4), halo 25,2 (≥%18), bright 0,4 (<%1,5), mid_s 0,62 (hedef 0,45–0,55 — bant üstü), med 59,6, p90 114,7.
Boss karesi ışık turundan (57,9) VFX turunda 52,5'e indi (mermi/patlama ışıkları kısıldığı için) — hedef bandın içinde.

## Kareler
`docs/reviews/wave4/`: `combat_1_approach.png`, `combat_3_cast.png`, `combat_4_impact.png`, `essences_1_orbs.png`, `essences_5_flight.png`, `boss_1_warden_ash_ring.png`, `kinds_4_lineup.png`.

## Test
- EditMode 59/59, PlayMode 48/48 geçti (`AmbientMode.Flat` bekleyen sahne testi Trilight'a güncellendi).
- Not: `RoomClear_OpensLinkedDoors_AndDoorZoneEntersNeighbor` bir koşuda düştü, tek başına ve sonraki tam koşuda geçti — kat haritası seed'ine bağlı dalgalanma; bu turun değişiklikleriyle ilgisi yok.

## Açık kalanlar
- **Adım 5 (F5)** uygulanmadı: mermi uçarken rün 0,6× (`ArenaVisuals.RuneBoost`), ikinci el soluk (aynı karede 2 farklı öz), biyom rengi çakışınca ana ışık ×0,85.
- **Adım 3'ün bir kısmı:** tırpan yayı `trail` şeridi, `SpellCombat.ExecuteReaction` 34 → 16 ve çakması, `ChainFlail` çakması yapılmadı (aynı desenle 3–4 satır).
- **Adım 4'ün bir kısmı:** totem tepe halesi + ışık sütunu (`TrailRenderer`), `DelayedPulse` halesi + 1,5 Hz nabız yapılmadı.
- `mid_s` 0,62 (hedef 0,45–0,55): savaş karelerinde doygunluk bir tık yüksek.
- `essences_*` vitrin karelerinde zemin hâlâ açık gri (ritüel odası ışık ölçeği); bu turun konusu değil.
