# D41-C — Fırlatılabilir taşlar ("kara küre"): neden ve yeni görünüm

## 1. Wave37'de taşların zifiri siyah çıkmasının kanıtlanan nedeni

Taşların hepsi **tek paylaşılan materyali** kullanıyordu (`ThrowableStone.cs` @ 62e8f79 / 43337cd: satır 37 `static Material stoneMat`, 54-55 `mr.sharedMaterial = stoneMat`). Aynı materyal bir yerde kahve-turuncu (ocak ışığındaki taş), başka yerde 0-3/255 (gölgede kalan taş) görünüyordu; taşın zemine düşen kendi gölgesi de 0'dı. Yani albedo/materyal rengi değil, **ışıklandırma** sorunuydu. Dört ayrı kod yolu bunu üst üste bastırıyordu:

1. **Ambient dolgusu pratikte yok.** ACES siyah kırpma eşiği ~0,0195 girdi değeri (`docs/art/lighting-wave3-notes.md:9`); ocaklardan uzak yüzeylerde gelen ışık bu eşiğin altında kalıp 0'a kırpılıyor. Bu yüzden bir "dolgu" terimi şart.
2. **Bent normal gölge düşürücüyü taşın içine sokuyordu.** Eski kod normali yukarı büküyordu (`ThrowableStone.cs` @ HEAD satır 34 `NormalBend = 1.0`, 230-232 `sn = fn + up * (NormalBend * clamp(1 - fn.y, 0, 2))`) → yüzey normali gerçek fasetten 90-180° sapıyor. URP bu normali gölge düşürücüde kullanır: `ShadowCasterPass.hlsl:43` `ApplyShadowBias(positionWS, normalWS, lightDirectionWS)` → `Shadows.hlsl:767-768` `invNdotL = 1 - saturate(dot(L, N))`, `scale = invNdotL * _ShadowBias.y`, `positionWS += normalWS * scale`. Bükülmüş normallerde `invNdotL ≈ 1` → gölge düşürücü derinliği taşın yüzeyinden kopuyor, taş kendi gölgesine gömülüyor. Aynı normaller SSAO'nun derinlik-normal kaynağına da gidiyor (`ArenaVisuals.cs` SSAO `DepthNormals`, intensity 1.6, DirectLightingStrength 0, Radius 0.85).
3. **Emission güvenlik ağı derlemede yoktu.** `_EMISSION` URP Lit'te `shader_feature_local_fragment` (`Lit.shader:131`), `_NORMALMAP` `shader_feature_local` (`Lit.shader:124`) — ikisi de varyant ayıklamalı yerel anahtar kelime (bu URP sürümünde dynamic-branch yalnızca `#pragma dynamic_branch` ile açılıyor; Lit.shader `_EMISSION` için kullanmıyor). Derlemeye `{_NORMALMAP, _EMISSION}` kombinasyonunu kullanan bir materyal girmediği için Unity bu varyantı atıyor; çalışma anında `EnableKeyword("_EMISSION")` hiçbir şey yapmıyor, `Shaders/Utils/Emission.hlsl` `SampleEmission(uv)` → `UseEmission()` false → siyah. Ayrıca wave37 karelerinin çoğu 43337cd'den önce üretildi; o sürümde emission açıkça kapatılmıştı (62e8f79 satır 120 `m.DisableKeyword("_EMISSION")`). 43337cd sonrası karelerde de (ör. `docs/reviews/wave37-cloud/start/start_3_played.png`, 22:45) taş bölgesi hâlâ ≤3/255 → 0,06'lık emission kareye hiç yansımadı.
4. **Normal dokusu hiç işlemiyordu.** Eski mesh yalnız `SetVertices/SetNormals/SetUVs/triangles` yazıyordu, tangent yok → `LitForwardPass.hlsl:102-109` `input.tangentWS` sıfır → bitangent 0 → `TransformTangentToWorld` normalTS.z × N üretir, yani `_NORMALMAP` etkisiz. (Normal dokusunun sıfır normal üretmediği ölçüldü: `rock_normal` x²+y² max < 0,8, z min 0,47 → NaN/zero-normal teorisi elendi.)

Ek olarak `ArenaVisuals.BuildSlots` isim listesine uymayan ("ThrowableStone") renderer'ları atlıyor; taş materyaline dışarıdan dokunulmuyor. Albedo-0 ve AO teorileri de ölçümle elendi.

## 2. Yapılan değişiklikler

- **`unity/Assets/Scripts/Gameplay/ThrowableStone.cs`**
  - Materyal artık `Resources/Art/Env/Stones/StoneThrowable.mat` varlığından gelir (`Resources.Load<Material>`); varlık yoksa palet taşından klonlayan aynı değerli yedek yol duruyor.
  - Bent normal kaldırıldı; düz faset normali kullanılıyor (gölge sapması ve SSAO normalleri doğru).
  - `RockMesh`: ikosahedron **iki kez** alt bölünür (20 → 80 → 320 üçgen, 162 tekil köşe), varyant başına farklı gürültü ağırlıkları ve hash kıpırtısı, yarıçap 0,495'e kırpılıyor (collider r = 0,5 içinde kalır), y 0,88 / z 0,96 basıklık korundu.
  - Her üçgen için kutu projeksiyonu UV (varyant başına ölçek 1,30/1,46/1,62/1,78, kayma, 90°'lik doku dönüşü) ve **TANGENT** yazılıyor (w işareti `cross(fn, T)·B` ile).
  - Görünüm değerleri: tint `(0.82, 0.88, 1.00)` soğuk-kömür; dolgu emission `(0.022, 0.023, 0.026)`; `_Smoothness 0.17`; `_BumpScale 1.0`.
  - Ölçek, `SphereCollider` (0.5), Rigidbody (kütle 9, damping 0.15/0.4, Interpolate, ContinuousDynamic), tutma/fırlatma/sıfırlama/çarpma mantığı değişmedi.
- **`unity/Assets/Resources/Art/Env/Stones/StoneThrowable.mat`** (+ meta): Greybox_Stone.mat şablonundan, URP Lit; `m_ValidKeywords: [_NORMALMAP, _EMISSION]`, `_BaseMap` → `basalt_albedo`, `_BumpMap` → `basalt_normal`, `_EmissionMap` boş (URP varsayılanı "white"). Resources altında olduğu için `{_NORMALMAP, _EMISSION}` varyantı her derlemeye girer.
- **Yeni dokular**: `basalt_albedo.png` + `basalt_normal.png` (512², sRGB albedo / doğrusal normal, mipmap açık, tileable; üretim betiği `docs/art/make_basalt_stones_d41c.py`, tohum 4103).
- `GreyboxPalette.cs`, `Pedestal.cs`, `ArenaBuilder.cs` ve `Greybox_Stone.mat` değiştirilmedi.

## 3. Yeni doku ölçümü

| | albedo | normal |
|---|---|---|
| boyut | 512×512 RGB, 321 892 B | 512×512 RGB, 610 600 B |
| ortalama RGB | (103,1 · 106,7 · 111,5) | (127,8 · 127,4 · 223,0) |
| parlaklık | medyan 106,5 · p5 71,9 · p95 139,4 | x²+y² max 0,628 · z min 0,616 |
| renk | doygunluk 0,075 · R−B −8,4 (soğuk) | — |
| dikiş | kenar farkı x 3,2 / y 4,6 (iç 3,7 / 3,6) | 19,8 / 19,2 (iç 18,4 / 18,3) |

Efektif albedo: doku medyanı 0,42 sRGB ≈ 0,148 lineer × tint 0,82–1,0 ≈ **0,12–0,15 lineer**; zeminin (~0,20) bir tık altı.

## 4. Emission kalibrasyonu

ACES + `lut_cathedral.png` simülasyonu: 0,06 → ~100/255, 0,03 → ~60, 0,02 → ~43, 0,015 → ~34, 0,01 → ~25; 0,10–0,12 → ~130–140. Brief'teki 0,10–0,12 bu yüzden fazla parlak kalıyordu; seçilen **0,022–0,026** karanlıkta ~45–55/255 okunur (kara delik değil, parlamıyor). Renk soğuk-nötr (0,022 · 0,023 · 0,026), sıcak ocak ışığında turuncuya kaymasın diye.

## 5. Doğrulama ve riskler

- Derleme: `dotnet build` (Unity 6000.7.1f1 referanslarıyla, tüm `Assets/Scripts/**/*.cs`) → **0 hata, 0 uyarı**.
- Mesh simülasyonu (Python'da aynı formüller): 162 köşe / 320 üçgen, dışa dönük sarım hatası 0, yarıçap 0,28–0,48, sıfır alanlı UV üçgeni 0, tangent w işareti tutarlı.
- Riskler: (a) `StoneThrowable.mat` ilk kez Unity'de içe aktarılacak — GUID'ler elle yazıldı, çakışma yok; (b) emission ilk kez gerçekten çalışan varyantla gelecek, karanlıkta ~45–55/255 bekleniyor; (c) tangent w işareti yanlışsa kabartma ters okunur; (d) taş silueti 320 düz fasetle daha köşeli — 0,68×0,60×0,66 ölçek ve collider aynı.

## 6. Wave38'de neye bakılmalı

1. `room_start_1` sol/sağ ve `room_nave_1` taşları aynı soğuk-kömür kaya tonunda mı; zifiri siyah "kara delik" kaldı mı?
2. Ocak yakınındaki taş turuncuya boğulmamış mı, sadece kenarlarda hafif sıcak ton var mı?
3. Faset, iri tane ve çatlaklar okunuyor mu; normal kabartması doğru yönde (çukur değil çıkıntı) mı?
4. 4 varyant yan yana aynı görünmüyor mu; taş zemine oturuyor, kendi gölgesini doğru düşürüyor mu?
5. Kaide (Pedestal) ve palet taşı görünümü değişmemiş mi?
