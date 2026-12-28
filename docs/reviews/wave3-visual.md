# Dalga 3 — ışık reçetesi (6 biyom) + görünür ışık kaynağı ve sahte hacim

Tarih: 29 Aralık 2026, 00:50. Önceki tur: `0541c40`. Kaynak: Syntax `8999c66` — `docs/art/lighting-recipe.md`, `docs/art/lighting-preview/_contact_sheet.png`, `Resources/Art/Light/` (11 PNG).

## Ne değişti (`ArenaVisuals.cs`, `ArenaBuilder.cs`, `RoomShapes.cs`)

**Biyom ışık reçetesi.** `ApplyTheme` artık her biyom için tek hâkim ton kullanıyor: ana ışık `theme.key` (soğuk mavi lerp kaldırıldı), sis doğrudan `theme.fog` (mor-gri harman yok), ortam `AmbientMode.Trilight` (gök / ekvator / zemin) — eski `Flat × 0,30` gitti. Bloom, pozlama, kontrast, beyaz dengesi ve vinyet tema değerlerinden geliyor. `ArenaBuilder.ApplyTheme` de aynı Trilight şemasına geçti.

**Şekil ışık ölçeği.** `RoomShapeDef.lightScale` → `ArenaBuilder.LightScale` → `ls`: ana ışık, dolgu, ortam, ocaklar, huzmeler, okulus ve ışık havuzu tek katsayıyla ölçekleniyor. Muhafız Avlusu 1,15 → 0,72 (reçetedeki "Muhafız ×0,75"). Diğer odalar 0,72–1,12 arası.

**Görünür ışık kaynağı + sahte hacim (mobil-dostu, oda başına):**
- 1 büyük emissive okulus halkası (`oculus_ring`) + hale,
- 2 eklemeli huzme konisi: dikey `shaft_cone` (alfa 0,15) + 28° eğik `godray` (alfa 0,10), ikisi de Y ekseninde kameraya döner,
- 2 düşük şiddetli Spot (cookie denendi, kareler arasında tutarsız çıktığı için kaldırıldı — not kodda duruyor),
- 1 eklemeli `pool_radial` ışık havuzu (zeminde, oda çapına göre 8–20 m, alfa 0,042 × ls),
- toz (200 parçacık) + kor (160 parçacık) alanı oda ölçüsüne yayıldı.
Yerleşim oda şeklinden geliyor (okulus merkezde, huzmeler okulusun altında).

**Ocak ışığı.** 22 / 11 m → 16 / 10 m + hafif titreme (reçete §2), tema aksan rengiyle.

## Ölçüm (PIL, 160×90; Dalga 2 → bu tur)

| Kare | Medyan | p90 | %koyu | %kırmızı |
|---|---|---|---|---|
| `combat_1_approach` | 49,9 → **48,8** | 119,7 → **110,0** | 12,1 → **3,4** | 10,8 → — |
| `kinds_4_lineup` | 69,7 → **55,8** | 144,1 → **135,4** | 9,0 → **3,1** | 10,4 → — |
| `boss_1_warden_ash_ring` | 65,5 → **57,9** | 124,6 → **124,0** | 1,4 → **0,5** | 22,5 → **0,4** (yeşil kanal baskın; sıcaklık %99,4 ama kırmızı ton eşiği altında) |
| `hands_1_idle` | 43,6 → **65,0** | 159,0 → **139,0** | 11,0 → **0,8** | 14,4 → — |
| `hud_2_hit_spark` | 56,6 → **52,2** | 176,0 → **126,6** | 8,5 → **1,7** | 15,0 → — |
| `room_square_1` | — → **52,8** | — → **130,7** | — → **2,1** | — |
| `room_start_1` / `room_service_1` | — → **50,8 / 49,5** | — → **130,9 / 121,7** | — → **6,0 / 1,7** | — |
| `biome_1..6` | — → **46,3–55,8** | — → **105–120** | — → **2,7–4,7** | — |

Hedef bant: medyan 40–55 (nihai 45–55), p90 ≥110, koyu ≤%10.

**Boss karesi neden 84'tü?** İki sebep bulundu: (1) Muhafız Avlusu'nun `lightScale` değeri 1,15'ti (diğer odalar 0,72–0,92) ve oda büyük olduğu için karede zemin oranı yüksek; (2) zemin ışık havuzu (eklemeli `pool_radial`) alfa 0,06 ile zemini süt beyazına çekiyordu. `lightScale` 0,72 + havuz alfası 0,042 → boss kareleri 84–92'den **55–61**'e indi, boss ve telegraf halkası net okunuyor. Cookie'nin kareler arası zıplaması (84 ↔ 54) bu turda tamamen kapandı: aynı kare üst üste üç ölçümde 87,7 / 87,8 / 86,0 (önceki 84 ↔ 37).

## Kareler
`docs/reviews/wave3/`: `combat_1_approach.png`, `kinds_4_lineup.png`, `boss_1_warden_ash_ring.png`, `hands_1_idle.png`, `hud_2_hit_spark.png`, `room_square_1.png`, `biome_1.png`, `biome_3.png`.

## Açık kalanlar
- `hands_1_idle` 65: kadrajı dolduran saman kukla (düz kahve kutu) yüzünden bant üstü; oda değil, kukla. Kukla ileride düzgün bir modelle değişmeli.
- `boss_2_colossus` 61,3 (asit biyomu yeşil ana ışığı en parlak tema) — bant üstü, biyom reçetesi kendi değerinden.
- Huzme/havuz eklemeli quadları mobilde ek 5–7 draw call; POCO X8 Pro'da ölçülmedi (emülatör yok).
- Syntax VFX paketi (§5–§6) bu tura girmedi — sıradaki tur (`docs/reviews/wave4`).
