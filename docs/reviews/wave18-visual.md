# Dalga 18 — gölgelendirme ve ambiyans: SSAO (dolaylı ışık), gölge haritası, hava perspektifi, ıslak taş tepkisi
Önceki tur: Dalga 17 (`ffb7de4`). Ölçüm dosyaları: `docs/reviews/wave18-visual/olcum/olcum-meas6.txt` (tam kare 160×90: medyan / p90 / koyu), `olcum-mhud.txt` (HUD maskeli: >220, mid40, doygunluk, sıcak/soğuk), `olcum-renk.txt` (D17 → D18 doygunluk, mavi/turuncu piksel payı), **`olcum-ao.txt`** (SSAO açık/kapalı kontrollü A/B + gürültü tabanı). Kareler `docs/reviews/wave18-visual/` altında (15 oda + eller + savaş + kinds + boss).
**LUT durumu:** Syntax'ın LUT revizyonu bu turda da gelmedi; ölçümler Dalga 15'teki LUT v2 ile alındı. Bu tur ışık rengi/LUT ayarı değil, gölge–AO–derinlik–malzeme turu.

## Hangi işlem hattı kullanılıyor (doğrulandı)

- `ProjectSettings/QualitySettings.asset`: `m_CurrentQuality: 1` = **PC**. Platform varsayılanları: Standalone → 1 (PC), Android → 0 (Mobile), WebGL/iPhone → 0.
- PC kalitesi: `PC_RPAsset` (guid 4b83569d…) + `PC_Renderer` (f288ae1f…). **Linux player kareleri ve bu rapordaki tüm ölçümler PC hattından.**
- Android: `Mobile_RPAsset` (5e6cbd92…) + `Mobile_Renderer` (65bc7dbf…) — `m_RendererFeatures: []` (AO yok), 1024 gölge haritası, 28 m gölge mesafesi, 2 kademe, yumuşak gölge kapalı, RenderScale 0,8.
- **Karar:** SSAO yalnız PC hattına eklendi. POCO X8 Pro / Mali'de (yarım çözünürlük + 12 örnek + DepthNormals ön geçişi) kare bütçesini buradan doğrulayamıyorum; mobilde açmadan önce cihazda ölçüm gerekir. Raporda dürüst sınır olarak duruyor.

## Ne değişti

1. **SSAO artık gerçekten çalışıyor — ve yalnız dolaylı ışıkta, yarım çözünürlükte (madde 2).**
   - Önce yanlış yer denendi: `PC_Renderer.asset` içindeki SSAO `m_Settings` bloğu (Intensity 0,4→0,9 ve →2,5, Radius 0,3→0,9, Downsample 0→1, NormalSamples 1→2, Samples Medium→High, AfterOpaque 0→1, DirectLightingStrength 0,25→0/1). Ölçüm: AO açık/kapalı farkı ortalama −0,5…−1,4 luma, p5 −3,7…−10; aynı binary'nin iki çalıştırması arasındaki gürültü tabanı ise ortalama ±0,05…0,97, p5 −1,0…−7,0 → **etki yok**.
   - **Kök neden:** URP 17.4 (Unity 6000.7) kaynağı `ScreenSpaceAmbientOcclusion.AddRenderPasses`: *"SSAO is driven exclusively by the volume stack; the feature settings are an inert data reference."* Etkin değerler `DefaultVolumeProfile.asset` içindeki `ScreenSpaceAmbientOcclusionVolumeOverride`'tan geliyordu: intensity 0,4 · radius 0,3 · direct 0,25 · downsample kapalı · Medium. Renderer asset'indeki `m_Settings` sadece veri.
   - **Çözüm:** `ArenaVisuals.HookPostProcessing` içinde bu bileşen post profiline eklenip açıkça eziliyor: mode SSAO · quality Custom · **intensity 1,6** · **radius 0,85** · **directLightingStrength 0** (yalnız dolaylı ışığa) · falloffDistance 100 · **sampleCount High (12)** · **downsample true (yarım çözünürlük)** · afterOpaque false · depthSource DepthNormals · normalQuality High · blurQuality High (iki taraflı) · method BlueNoise · compute kapalı; tüm parametrelerde `overrideState = true`. `PC_Renderer.asset` `m_Settings` aynı değerlere çekildi, `m_Active: 1`.
   - **Ölçüm (A/B, `olcum-ao.txt`):** AO açık − kapalı, HUD maskeli: ortalama **−0,50 (court) … −4,05 (cross)** luma; p5 −3,7…−22,7; p1 **−9,3…−45,7** (köşe/dirsekler). Gürültü tabanının 2–5 katı. Kare istatistiğine etkisi: medyan ~−2,5…−4 luma, koyu ~+1…+4 puan (ör. lshape 53,1→50,2 medyan, koyu %6,7→%10,6; cross 55,7→52,1). En güçlü etki lshape/cross/terraces/pit/service/bridge'de (duvar–zemin birleşimi yoğun), en zayıf açık avluda (court, ışık ölçeği 0,42).
   - **Dürüst sınır:** Etki ölçülebilir ama gösterişsiz; D17/D18 yan yana karelerde fark en çok kemer ayakları, sütun dibi ve duvar–zemin dirseklerinde seçiliyor (`room_lshape_1.png`, `room_gallery_1.png`, `room_octagon_1.png`). Açık avluda neredeyse yok.

2. **AO'nun bantlara bedelini geri almak için kalibrasyon (ışık rengi değil, ölçek).** `ArenaVisuals.cs`: `CalGround 7,0→8,2` (gölge tabanı), `CalExp −0,12→−0,14`, `CalContrast 0,85→0,90`, `CalAccent 2,30→2,55`; `RoomShapes.cs` açık avlu `lightScale 0,44→0,42`. `CalAmb 1,16` değişmedi. Ara denemeler (1,24 / 1,18 / 1,06 / zemin 10,0) medyanı 56–60'a itti ya da p90'ı düşürdü; seçilen birleşim hem medyanı hem p90'ı aynı anda banda oturtan tek nokta oldu.

3. **Gölge haritası (madde 1).** `PC_RPAsset.asset`: `m_MainLightShadowmapResolution` **2048→4096**, `m_ShadowDistance` **50→40** (daha yakın keskin, uzak yumuşak; 4 kademe, cascade split {0,123, 0,2926, 0,536}, border 0,1078, depthBias 0,1, normalBias 0,5, soft shadows açık, softShadowQuality 3 korundu). Bias ayarlarına dokunulmadı: mevcut normalBias/depthBias karelerde çizgi-çizgi leke ya da gölge kopması göstermiyordu. Ocak nokta ışıkları zaten `LightShadows.Soft` (1. ve 3. ocak, güç 0,6) — yeni bir şey eklenmedi. **Karelerde gölge kenarı belirgin şekilde daha temiz değil**; fark ölçülemedi (AO ve kalibrasyon değişimiyle iç içe). Değişiklik gerçek (PC hattında etkin) ama kazanç küçük; dürüstçe "ölçülebilir kazanç yok" olarak not ediliyor.

4. **Hava perspektifi / derinlik atmosferi (madde 3).** `ArenaBuilder.FogDensityForShape`: `Clamp(Min(themeDensity, 0,9/diag), 0,010, 1)` → **`Clamp(Min(themeDensity, 1,15/diag), 0,011, 1)`** (ExponentialSquared, katedral sis rengi 0x2A1E1A korundu). Uzak duvarlar artık ~%28 daha yoğun sis alıyor, yani derinlik arttıkça kontrast düşüyor; kare istatistiklerinde ortalama ~−0,5 luma, p90'a etkisi yok.

5. **Malzeme tepkisi — ıslak taş parlaklığı (madde 4).** `ArenaVisuals.cs` zemin smoothness **0,30/0,34 → 0,34/0,40** (kaide / zemin). Ocak ve pencere ışıklarının zemin üstündeki havuzu biraz daha parlak okunuyor (`room_longhall_1.png`, `room_pit_1.png`). Metal ayrımı (kafes/mangal için ayrı `KitMat.Iron`) **yapılmadı**; mevcut `p3_brazier_*`, `p3_cage_hanging` vertex-renkli prop materyalinde kalıyor — gerekçe aşağıda.

6. **12-prompt fikirlerinden alınanlar / reddedilenler:**
   - **Alındı:** gölge haritası boyu + gölge uzaklığı dengesi (4096/40), bias mantığı (mevcut değerler doğrulandı, değiştirilmedi), ortam tıkanıklığı (AO, yarım çözünürlük, yalnız dolaylı), derinlik atmosferi (in-room fog / hava perspektifi), ıslak taş tepkisi (zemin smoothness), ince ayarlı kalibrasyon.
   - **Zaten vardı, dokunulmadı:** 4 kademeli cascaded shadow map (`m_ShadowCascadeCount` 4), yumuşak gölge kalitesi 3, parçacıkların tek çekim olması, bloom'un yalnız emissive'de çalışması (threshold 1,15), PBR metal/roughness (URP Lit kullanılıyor).
   - **Reddedildi / ertelendi (gerekçeli):**
     - **Split toning (ShadowsMidtonesHighlights):** Dalga 17'de yeni temizlenen turuncu-mavi ayrışmayı geri getirme riski yüksek. Ölçüm (`olcum-renk.txt`) odaların zaten %85–100 sıcak, yalnız açık avlunun %57 mavi (gece göğü) olduğunu gösteriyor; gölgelere soğuk ton eklemek mavi payı yeniden yükseltir. Alınmadı, mevcut LUT v2 + nötr dolgu korunuyor.
     - **İnce parçaların (sancak) iki yüzden gölge düşürmesi:** sancaklar `Cull` ayarlı tek yüz quad; gölge düşürmeleri için iki yüz materyali gerekiyor, bu turda kare bütçesi ve zaman nedeniyle girilmedi.
     - **Demir/metal ayrı materyali (`KitMat.Iron`):** yalnız 3 prop (mangal ayağı/kase, asılı kafes) etkilenirdi; kare başına 2–3 küçük parça. Kalibrasyon döngüsü (4 derleme) maliyetine değmedi; metal okunurluğu düşük öncelikli açık madde.
     - **Tutarlı gökyüzü/ortam/yansıma sistemi, katmanlı silüetler:** geometri/ışık reçetesi işi, bu turun kapsamı dışında.
     - **Mobil SSAO:** cihazda kare ölçümü olmadan Mali'de açmak riskli; Mobile_Renderer'da AO yok.

## Ölçüm — odalar (meas6 tam kare; hedef medyan 45–55 · p90 ≥110 · koyu ≤%10)

| Oda | Medyan (D17 → D18) | p90 | %koyu |
|---|---|---|---|
| bridge | 51.0 → 50.9 | 110.7 → 111.3 | 4.0 → 5.1 |
| court | 55.1 → 54.7 | 126.4 → 127.1 | 5.4 → 5.7 |
| cross | 54.7 → 53.3 | 106.3 → **110.3** | 5.6 → 8.1 |
| gallery | 54.3 → 55.6 | 113.4 → 115.4 | 2.4 → 2.6 |
| longhall | 52.1 → 52.9 | 115.0 → 118.3 | 3.9 → 4.3 |
| lshape | 52.2 → 50.8 | 113.9 → 115.8 | 7.3 → **10.1** |
| nave | 53.0 → 54.8 | 116.2 → 124.3 | 5.3 → 5.9 |
| octagon | 51.3 → 50.5 | 109.3 → **110.4** | 6.1 → 6.9 |
| pillarforest | 54.1 → 53.7 | 113.2 → 115.1 | 4.5 → 5.3 |
| pit | 54.8 → 53.9 | 110.9 → 113.5 | 4.3 → 5.8 |
| service | 54.2 → 53.7 | 121.3 → 123.0 | 4.3 → 5.3 |
| square | 53.5 → 53.9 | 112.0 → 114.3 | 5.8 → 6.7 |
| start | 54.5 → 54.3 | 120.5 → 120.3 | 7.6 → 8.5 |
| terraces | 55.1 → 54.0 | 113.6 → 114.6 | 3.4 → 5.0 |
| warden | 51.6 → 52.3 | 111.0 → 113.1 | 4.6 → 5.0 |

- **p90 15/15 ≥110** (110,3–127,1) — D17'de 13/15'ti; cross 106,3→110,3 ve octagon 109,3→110,4 bandın içine girdi.
- **Medyan 14/15 ≤55** (50,5–55,6); gallery 55,6 sınırın 0,6 üstünde (D17: 54,3). D17'de 15/15 idi.
- **Koyu 14/15 ≤%10** (2,6–10,1); lshape %10,1 sınırda (D17: %7,3). AO'nun en çok zorladığı oda (duvar–zemin birleşimi yoğun).
- **HUD maskeli `midS` 0,38–0,62** (D17 ile aynı aralık): longhall 0,55 · service 0,50 · square 0,55 · start 0,48; court 0,62; lshape 0,62; diğerleri 0,38–0,44. Yeni bir doygunluk bozulması yok.
- **>220 (HUD maskeli):** octagon %1,02 · warden %0,95 · pit %0,54 · pillarforest %0,36 · terraces %0,16 · diğer 10 oda ≤%0,06 (D17: %1,00 / %0,89 / %0,52 / %0,32 / %0,14). Kontrast 0,90'a çıkması tepe parlaklığını çok az artırdı.
- **Renk ayrışması (`olcum-renk.txt`, D17→D18):** mavi piksel payı (B−R>25) 14 odada ±0…+3,8 puan (pit %9,8→%13,6, octagon %5,8→%8,1, gallery %5,6→%7,2, warden %8,6→%9,8; geri kalanı ≤+0,6); turuncu (R−B>90) ±0…+3,8 puan (nave %21,1→%24,9, longhall %18,0→%20,3). Ortalama S 0,40–0,59 (D17 0,40–0,58). Dalga 17'de temizlenen ayrışma geri gelmedi; açık avlu yine %57 mavi (gece göğü).

## Boss (meas6 medyan / p90 / mhud >220; D17 >220 parantezde)

| Kare | Medyan | p90 | >220 |
|---|---|---|---|
| warden ash_ring | 51.1 | 98.9 | %0,33 (0,29) |
| warden ash_telegraph | 53.3 | 108.7 | %0,61 (0,53) |
| warden burn | 50.5 | 91.5 | %0,36 (0,27) |
| warden phase1 | 50.8 | 103.8 | %0,66 (0,52) |
| warden phase2 | 50.5 | 98.0 | %0,61 (0,52) |
| colossus acid_pools | 49.6 | 91.1 | %0,50 (0,33) |
| colossus core_open | 49.4 | 91.7 | %0,50 (0,33) |
| colossus phase1 | 51.2 | 95.5 | %0,30 (0,25) |
| colossus phase2 | 49.7 | 102.2 | %0,62 (0,46) |
| sovereign clock_hands | 51.7 | 133.6 | %0,13 (0,04) |
| sovereign frozen | 50.0 | 106.8 | %0,07 (0,03) |
| sovereign phase1 | 48.1 | 109.5 | %0,14 (0,02) |
| sovereign phase2 | 47.7 | 96.6 | %0,11 (0,03) |
| sovereign time_zone | 51.4 | 121.7 | %0,08 (0,03) |

Medyanlar 47,7–53,3 → 14/14 bantta (D17: 47,5–53,0). **>220: 8/14 kare ≤%0,5** (D17: 11/14); Warden phase1 %0,66, phase2 %0,61, telegraph %0,61, Colossus phase2 %0,62, acid_pools/core_open %0,50 sınırda. Artışın kaynağı kontrast 0,85→0,90 ve pozlama −0,12→−0,14. Colossus core_open p90 104,8→91,7 (AO asit havuzunun parlak alanını kıstı) — bu turun en belirgin ikincil gerilemesi.

## Vitrin (kinds), eller, savaş (meas6 medyan/p90 → mhud medyan/p90; koyu mhud)

| Kare | Medyan | p90 | mhud medyan / p90 | mhud koyu |
|---|---|---|---|---|
| kinds_1_all | 56.9 | 172.1 | 54.3 / 173.9 | 11.1% |
| kinds_2_all | 57.2 | 171.7 | 54.7 / 173.9 | 11.1% |
| kinds_3_elites | 58.2 | 171.2 | 56.2 / 173.0 | 10.2% |
| kinds_4_lineup | 54.8 | 117.3 | 51.1 / 125.0 | 8.0% |
| kinds_5_mold_chain | 49.4 | 102.7 | 48.9 / 112.5 | 11.9% |
| kinds_6_arbalest_aim | 48.8 | 100.3 | 49.1 / 108.7 | 13.6% |
| hands_1_idle | 51.1 | 119.3 | 51.7 / 128.0 | 12.2% |
| hands_3_heavy | 51.3 | 122.7 | 50.5 / 126.1 | 12.1% |
| hands_5_left_cast | 51.8 | 123.7 | 50.5 / 126.3 | 11.7% |
| hands_block | 49.7 | 111.5 | 49.5 / 124.8 | 12.6% |
| combat_1_approach | 53.2 | 117.9 | 55.7 / 128.2 | 10.3% |
| combat_2_windup | 52.6 | 113.9 | 54.1 / 126.4 | 11.1% |
| combat_4_impact | 53.8 | 118.5 | 56.3 / 128.1 | 10.6% |
| combat_5_spear | 54.8 | 115.4 | 55.6 / 126.4 | 10.3% |
| combat_6_after | 54.0 | 115.5 | 54.7 / 126.7 | 10.6% |

Eller: medyan 49,7–51,8 (D17: 49,8–51,8), p90 111,5–123,7 (D17: 111,2–129,2) — bantta. **Eller HUD maskeli koyu payı %11,7–12,6** (D17: %10,9–11,5, hedef ≤%10) — AO el/kol gölgelerini koyulaştırdı, sınırın ~2 puan üstünde. Savaş 6/6 medyan 52,6–55,3, p90 113,9–122,9; koyu %10,3–11,1 (hedef ≤%10, ~1 puan üstü). kinds_1/2/3 medyanı 56,9–58,2 (vitrin kadrajı, oyun karesi değil), D17: 55,6–57,4; kinds_6 koyu %13,6, kinds_5 %11,9 (vitrin ışığı, oyun karesi değil).

## Testler ve build

- EditMode **59/59**, PlayMode **52/52** geçti.
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` (`LINUX_RELEASE_RESULT Succeeded errors=0`, 335.732.352 bayt). Kareler bu derlemeden alındı.
- Değişen dosyalar: `unity/Assets/Settings/PC_RPAsset.asset`, `unity/Assets/Settings/PC_Renderer.asset`, `unity/Assets/Scripts/Rendering/ArenaVisuals.cs` (SSAO override + kalibrasyon + zemin smoothness), `unity/Assets/Scripts/Gameplay/ArenaBuilder.cs` (sis), `unity/Assets/Scripts/Gameplay/RoomShapes.cs` (avlu lightScale), `unity/Assets/Scenes/Phase1Arena.unity` (build'in sahne yeniden serileştirmesi).

## Açık kalanlar

- **SSAO yalnız PC hattında**; Android/Mali'de açık değil ve cihazda kare ölçümü yapılmadı. PC'de etki ölçülebilir (ort −0,5…−4 luma, köşelerde p1 −25…−46) ama gösterişsiz; açık avluda neredeyse yok.
- **Gölge haritası 4096 / 40 m** gerçek ama karelerde ölçülebilir kazanç gösterilemedi.
- **lshape koyu %10,1** (sınır), **gallery medyan 55,6** (sınırın 0,6 üstü).
- **Boss >220:** 5 kare %0,50–0,66 (hedef ≤%0,5); kontrast 0,90'ın bedeli. **Colossus core_open p90 104,8→91,7.**
- **Eller/savaş HUD maskeli koyu %10,3–12,6** (hedef ≤%10, 1–2,6 puan üstü) — AO'nun gölge maliyeti.
- **Split toning, sancak iki yüz gölgesi, demir materyali** bu turda alınmadı (gerekçeler yukarıda).
- **LUT revizyonu** (Syntax) hâlâ gelmedi; gelince bu ayarlar bir kez daha çekilmeli.
- **kinds_1/2/3** medyan 56,9–58,2 ve p90 171–174 (vitrin spotu; D17 ile aynı sınıf).
