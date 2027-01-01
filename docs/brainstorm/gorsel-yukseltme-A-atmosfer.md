# Görsel Yükseltme A — Atmosfer, Ortam, Işık, Materyal, Geometri, Shader, Performans

Kanıt: `wave32/combat_*.png`, `wave25/room_*.png`, `phase2-visual-review.md`, `ziggurat-farklar.md` §5 (D18), `lighting-recipe-wave3.md`, `ArenaVisuals.cs`, `GeometryKit.cs`. Kareler bulut Linux oyuncusundan (`-hexshot`). † = kareyle/ölçümle doğrulanamayacak kısım.

## 1. Tonoz kaburgası: bej boynuzdan taş kemere
**Ne:** Üst yarıyı dolduran açık bej, çatal "geyik boynuzu" kaburgalar gider; duvardan koyu, derzli, oyulmuş sivri taş kemer gelir.
**Neden şimdi:** `combat_1_approach.png` ve `room_nave_1.png`'de tonoz karenin en parlak, tek renkli kütlesi. `CeilingVault` (`GeometryKit.cs:387–429`) 4 m'lik `wb:p3_vault_rib`'i `sy = ceil/2,41` (≈4–5,6×) gerip `KitMat.Vault` ile koyuyor; derz, oyma, gölge yok (V-02).
**Nasıl:** `docs/art/geometry/wallgen/props_v3.py` (saf Python→OBJ) içine 12–16 voussoir + kilit taşı + konsol üreten `vault_arch_stone`; vertex-color AO (shader zaten `input.color` okuyor, `WallBayForwardPass.hlsl:201`); `Kit_Vault` tinti duvarın ~0,75'i, bazalt normal; germe yok. Skill: create-game-assets 3B doğrulama, game-visuals.
**Maliyet/risk:** ~600 üçgen/kemer, ≤24 kemer ≈ 15k, tek materyal (SRP batcher); düşük risk, 1–2 saat + CI.
**Kanıt:** aynı oda karesi; üst bant luma düşer, tavan |R−B| ≤ 15, kaburga kırpımı.

## 2. Portal/vitray: turuncu dikdörtgen → kurşun çizgili sivri cam
**Ne:** Başlangıç odasının en parlak "yapışkan not" dikdörtgeni gider; sivri kemer siluetli, taş kayıtları seçilen mozaik cam kalır.
**Neden şimdi:** V-01 (P0). `ArenaVisuals.cs:1102–1118` additive `accentMat` + `WindowGradTex` (`:286`) amber lerpi koyu kurşun çizgileri siliyor; quad'ın kemeri yok.
**Nasıl:** `WallRun` zaten `wb:bay3_window_*` üretiyor (`GeometryKit.cs:294`); cam hücresine ayrı emissive materyal (atlas hücresi `_EmissionMap`, kurşun ızgara emissive dışı), quad `Blend SrcAlpha OneMinusSrcAlpha` α≈0,85 + sivri kemer alfa maskesi, amber lerp kaldırılır. Skill: game-visuals ("hale kapalıyken zemin yine ışık almalı"), shader-programming.
**Maliyet/risk:** S; tek materyal + maske; düşük risk.
**Kanıt:** pencere ROI'si >220 <%0,5, tepe luma 160–180, kayıt çizgileri kırpımda.

## 3. Soğuk ikinci yön + soğuk gölge tabanı
**Ne:** Oda tek sıcak turuncuya yıkanmaz; okulus/ay soğuk, yönlü karşı ışık olur, en karanlık köşe siyah değil ~15–20 luma taşır.
**Neden şimdi:** D18: p5 4,75 (hedef 12–25), koyu %27,5 (19–24), orta ton %59,4 (64–70), kayma 0,76 birim (Zig 1,73); D32 koyu ≈%45–50. `CalAmb 0.40 / CalFill 0.09` (`ArenaVisuals.cs:64`) soğuk tabanı kesmiş.
**Nasıl:** Trilight'ı soğuk taban + sıcak key olarak ayır: ambient soğuk CCT ile ~+%25, `CalGround` düşer (tavan sıcak dolgudan kurtulur), vitray konisi 60°/40°'ye daralır, oculus spotu soğuk ikinci yön olur (reçete §4, §8). Skill: game-visuals, performance-optimization.
**Maliyet/risk:** M, orta risk: fazla taban "eşit ışık"ı geri getirir.
**Kanıt:** `light_wave3_metrics.py` + `isik_dagilimi.py`: p5 12–18, koyu %19–24, orta ton ≥64, medyan 45–55, kayma ≥1,4.

## 4. Kaynak parlasın, lekesi daralsın
**Ne:** Ocak/meşale görünür alev gövdesiyle keskin parlar; duvara yaydığı geniş turuncu yıkama küçülür.
**Neden şimdi:** Tepe luma 143 (Zig 176); sıcak leke gallery %5,07 (hedef %1–4); `wave32`'de duvar baştan başa turuncu. Reçete §1.4: alev kuadı kapalı, ışık görünmeyen toptan geliyor.
**Nasıl:** 2 çapraz emissive alev kuadı (HDR 1,6–1,8) + dar halo; ocak 12–14 cd, range 6,5 m; emissive ve `intensity`'ye ortak 0,7 Hz ±%10 titreme; `BuildViewWarmLamps` görünmez noktaları kaldırılır. Skill: game-visuals.
**Maliyet/risk:** S; ışık sayısı azalır. Risk: p90 düşebilir → tepe emissive dengeler.
**Kanıt:** tepe luma 160–180, sıcak leke %1–4, p90 ≥110.

## 5. Hacimsel huzme: kart değil konik gövde
**Ne:** Okulus huzmesi kamera dönünce kaybolmaz, duvarı kesen sert dikdörtgen olmaz; içinde toz parlar.
**Neden şimdi:** `MakeShaft` (`ArenaVisuals.cs:898, 935`) iki düz additive kuad; yandan kart gibi okunuyor, huzme zayıf okulus halkasından parlak.
**Nasıl:** Halkadan zemindeki havuza açılan 12 kenarlı kesik koni; fragment `alpha *= saturate(dot(N,V))`, yükseklik gradyanı + `shaft_cone` dokusu, mesafeye fade (`_CameraDepthTexture` mobilde kapalı). Toz yalnız koni hacmine. Skill: shader-programming, game-visuals ("kamera dönünce").
**Maliyet/risk:** S–M; 1 draw call, ~150 üçgen. Derinlik yumuşatması mobilde †.
**Kanıt:** aynı odada 3 yaw karesi; huzme dışı piksel değişimi ≈0.

## 6. Zemin dili: gömülü rün çemberi, yosun sticker'ı yok
**Ne:** Yerdeki çember boyanmış değil taşa oyulmuş ve içinden ışık sızan halka olur; merkez disk taş çerçeveye oturur; sarı-yeşil yosun dikdörtgeni kaybolur.
**Neden şimdi:** V-03, V-11. 256² `ProceduralTextures.RuneCircle` 15 m'ye açılıp additive `glow*2.2` basılıyor; `GeometryKit.cs:369` yosunu tam döşemeyle değiştiriyor; hazır 512² `Resources/Art/Env/RuneCircles/` hiç kullanılmıyor.
**Nasıl:** 512² rün dokusu; `wallgen` ile 3–4 cm gömülü taş halka + kabartma kenar; emissive yalnız oyuk SDF bandında (kenar 0,22 `smoothstep`), altına 0,15–0,25 alfalı nefes alan hale. Yosun 2×2 düşük kontrastlı küme ya da duvar dibi lekesi. Skill: shader-programming, create-game-assets (3×3 tekrar testi).
**Maliyet/risk:** S; düşük risk.
**Kanıt:** rün kırpımı; yerel std ≤12.

## 7. Kurum ve rutubet: geometriye gömülü decal
**Ne:** Duvar dibi, korniş altı, niş içi, ocak arkası isli/rutubetli kararır; katedral "yaşanmış" görünür.
**Neden şimdi:** Kodda hiç `Decal` yok; `bay3` duvarları tek atlas + düz tint; karelerde duvar dipleri ocakla aynı parlaklıkta.
**Nasıl:** URP Decal Projector mobilde pahalı → `make_wall_v3.py` vertex-color'a yükseklik gradyanı (0–1,2 m kurum, korniş altı, niş ×0,7) + atlasa düşük kontrast is lekesi; isteğe bağlı birkaç alpha-blend grime kuadı. Skill: create-game-assets, game-visuals.
**Maliyet/risk:** S; sıfır runtime maliyeti.
**Kanıt:** duvar alt/üst band oranı düşer; yerel std artmaz.

## 8. Materyal çeşitliliği: taş ailesi + 3B gürültü
**Ne:** Komşu iki duvar bölmesi aynı "turuncu tuğla" gibi durmaz; ton, nem, is bölgeden bölgeye değişir.
**Neden şimdi:** Karelerde tüm duvarlar tek aile; Ziggurat 2'nin 3B noise + grunge notu `ziggurat2-target.md:11`'de. Triplanar gereksiz, duvarlar UV'li.
**Nasıl:** `WallBayForwardPass.hlsl`'de dünya pozisyonundan analitik 2 oktav gürültü (doku örneği yok) → albedo ±%12 ve pürüz kayması; atlasa ikinci taş satırı (kara bazalt / soğuk kireç), duvar dibi ve üst sıralarda karışır; biyom başına 2 aile, seçimi vertex color yapar. Skill: shader-programming, game-visuals.
**Maliyet/risk:** M; ~10 ALU/px †; düşük-orta risk.
**Kanıt:** komşu iki bölme kırpımı; yerel std 10–12, medyan sabit.

## 9. Gölge bütçesi: ocak gölgesi yerine kontak karartma
**Ne:** Sütun ve heykel ışığı keser; ocak arkası ve sütun dibi kararır, ışık sütun arkasından sızmaz.
**Neden şimdi:** `Mobile_RPAsset`: `AdditionalLightShadowsSupported: 0`, ana gölge 1024/2 cascade → mobilde nokta ışık gölgesi yok (reçete §6.1, ölçülmedi).
**Nasıl:** Vertex-color AO'yu sütun dibi/duvar arkası için güçlendir; büyük prop altına multiply "blob" kuad, ocak arkasına koyu gradyan kuad. PC'de 2 ocak gölgesi (512) kalır, mobilde 0. Skill: game-visuals, performance-optimization.
**Maliyet/risk:** S; 0 ek gölge haritası. † Mobil etkisi ölçülmedi.
**Kanıt:** sütun önü/arkası luma oranı; kare karşılaştırması.

## 10. Ölçüm altyapısı: telefondan kare süresi günlüğü
**Ne:** Görsel değişikliklerin 60 FPS'e mal olup olmadığı ilk kez sayıyla görülür.
**Neden şimdi:** `FrameTimingManager`, `ProfilerRecorder`, draw call sayacı yok; turlar yalnız kareyle doğrulanıyor, maliyet tahminle kalıyor.
**Nasıl:** `Phase1Bootstrap`'a `-hexperf`: `FrameTimingManager` CPU/GPU ms, p95, `ProfilerRecorder` ("Draw Calls Count", "Triangles Count"), 60 sn'lik oda turunda CSV; AutoShot `perf` modu bulutta da yazar (GPU ms orada kısmi †). Bütçe 16,67 ms, %20–30 headroom, kabul p95 ≤13 ms. Skill: performance-optimization.
**Maliyet/risk:** S; yalnız geliştirme bayrağı.
**Kanıt:** POCO X8 Pro'da 10 dk termal sonrası p95; CI regresyon eşiği.

## Önerilen 3 dalga
1. **A1 — Kareyi kurtaranlar:** 1, 2, 6, 4. Başlangıç odasının ilk izlenimini değiştirir; her biri tek tek CI'da kareyle kapanır.
2. **A2 — Işık ve atmosfer (ölçüm şart):** 3, 5, 9. 3 ancak ışık metrikleri bantlarıyla kabul.
3. **A3 — Doku derinliği ve kanıt:** 7, 8, 10 (10 A1'de başlatılabilir; telefon ölçümü olmadan A2'nin maliyeti doğrulanamaz).
