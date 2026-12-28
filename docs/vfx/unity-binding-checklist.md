# Hexwrath — büyü VFX paketi bağlama kontrol listesi (Unity için)

Kaynak: `docs/vfx/spell-vfx-package.md` (§1 renk/ışıma, §2 form, §4 bütçe). 36 doku `unity/Assets/Resources/Art/Vfx/ess_<id>_{trail,burst,mote}.png` olarak duruyor (commit `7d145bc`), kodda henüz kullanılmıyor. Satırlar `16e20d9` itibarıyla doğrulandı; Unity o sırada bazı dosyaları düzenlediği için kaymış olabilir — işlev adına göre bulun.

**Kural:** Form silueti sabit, öz malzeme + doku verir. Yeni mesh yok: mevcut primitif + billboard quad + `TrailRenderer`/`LineRenderer`.
**Öz kimlikleri (dosya adı için):** `light fire stone lightning wind water blood acid bone void frost time` (sıra = `EssenceType` 0–11, `Magic/SpellCraftTypes.cs:10–22`; `enum.ToString().ToLowerInvariant()`).
**Tonlar (paket §1):** gövde `def.color` (mid) · çekirdek `core` · kuyruk `edge` · ışık `def.emissive`. `core` ve `edge` `EssenceDef`'te yok; `SpellFxLibrary` içine 12'lik iki dizi eklenir:

| id | core (çekirdek) | edge (kuyruk) | gövde ışıma × (yeni) | nokta ışık şiddet / menzil |
|---|---|---|---|---|
| light | `#fff6d8` | `#7a4a12` | 2,2 | 7 / 5 |
| fire | `#ffe0a8` | `#5a1406` | 3,0 | 8 / 5 |
| stone | `#f0d2a8` | `#3a2616` | 1,6 | 5 / 4 |
| lightning | `#e8f8ff` | `#10386a` | 3,2 | 9 / 6 |
| wind | `#f0fff6` | `#1e5a42` | 1,9 | 5 / 4 |
| water | `#d6ecff` | `#0a2a66` | 2,2 | 6 / 5 |
| blood | `#ffb0a8` | `#3a0610` | 2,2 | 6 / 4 |
| acid | `#f0ffc8` | `#1e4a08` | 2,4 | 6 / 4 |
| bone | `#fffaf0` | `#4a4236` | 1,6 | 5 / 4 |
| void | `#e8ccff` | `#1a0630` | 3,0 | 7 / 4 |
| frost | `#f2fdff` | `#0a3a55` | 2,6 | 7 / 5 |
| time | `#fbf0ff` | `#3a1a55` | 2,0 | 6 / 5 |

---

## Adım 1 — `SpellFxLibrary.cs`: tek `GlowMaterial` yerine üç materyal (en yüksek getiri)

Dosya: `unity/Assets/Scripts/Spells/SpellFxLibrary.cs` (198 satır).

1. **`glowCache` (`:47`) yerine üç önbellek:** `trailCache`, `burstCache`, `moteCache` (`Dictionary<(GreyboxPalette, EssenceType), Material>`).
2. **Yeni yardımcı `FxMaterial(GreyboxPalette palette, EssenceType es, string kind, Color color, float alpha)`** — `palette.vfxAdditive` (`GreyboxVfxAdditive.mat`: URP Particles/Unlit, `_Surface 1`, `_SrcBlend 5 / _DstBlend 1` = additive, `_Cull 0`, `_ZWrite 0`) kopyası:
   - `m.SetTexture("_BaseMap", GameArt.VfxTexture($"ess_{id}_{kind}"))` — `GameArt.VfxTexture` (`Rendering/GameArt.cs:91`) `Art/Vfx/<ad>` yükler, önbellekli. **Not:** `GameArt.VfxTexture` önce `vfxTexCache`'e bakıyor; ad çakışması yok.
   - `m.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha))`.
   - `kind` ∈ `trail` | `burst` | `mote`. Renk: `trail` için `core` (α 0,92) → çağıran `TrailRenderer.startColor` ile sönümler; `burst` için `core` (void'de `mid`); `mote` için `core` (α 0,9).
   - Doku yoksa (`null`) mevcut `ProceduralTextures.Spark()`'a düş.
3. **`GlowMaterial(palette, es)` (`:96–110`)** yalnız `SpellProjectile.cs:150` (zincir hattı) için kalıyor → aşağıda Adım 2'de `trail` materyaline çevrilecek. `AttachTrail` (`:122`) ve `AttachParticles` (`:191`) artık onu çağırmamalı.
4. **`AttachTrail` (`:114–132`):**
   - `:122` `trail.material = trail` materyali (yukarıdaki yardımcı, `kind="trail"`, renk `core`, alfa 0,92).
   - `:123–124` başlangıç rengi `core` (`start.a = 0.92f`), bitiş rengi `edge` (`TrailEnd` yerine §1 `edge`; `a = 0`). `TrailEnd` (`:134–146`) kaldırılabilir ya da `edge` döndürür.
   - `:130` `LineTextureMode.Stretch` kalır (doku: U iz boyunca döngülü, V enine; doğrulandı: kenar sütunları α 1,0, üst/alt satır α 0,01 — yön doğru).
   - Çağıranlarda genişlik ×1,3: `SpellProjectile.cs:140` `radius * 1.6f` → `radius * 2.1f` (gülle ≈ 0,34 m); `AutoShot.cs:425` aynı (`radius * 2.1f`).
5. **`AttachParticles` (`:153–196`):**
   - `:170` `startColor` = `core`, α 0,9.
   - `:169` boyut ×1,15 (`st.sizeMin*1.15f, st.sizeMax*1.15f`).
   - `:172` `maxParticles = 48` kalır.
   - `:191` `pr.sharedMaterial` = `mote` materyali (`kind="mote"`).
   - **Atlas:** `:174` civarı, `emission`'dan önce ekle:
     ```csharp
     var tsa = psys.textureSheetAnimation;
     tsa.enabled = true;
     tsa.mode = ParticleSystemAnimationMode.Grid;
     tsa.numTilesX = 2; tsa.numTilesY = 2;      // hücre: TL=0, TR=1, BL=2, BR=3
     tsa.animation = ParticleSystemAnimationType.WholeSheet;
     tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 3f)));
     tsa.startFrame = new ParticleSystem.MinMaxCurve(MoteCell(es));
     ```
     `MoteCell(es)` → 0: Ateş, Işık, Yıldırım · 1: Su, Kan, Kaya, Kemik, Buz · 2: Asit, Rüzgar, Zaman · 3: Boşluk, Kemik (Kemik hem 1 hem 3'te kullanılıyorsa 1 kalır; 3 yalnız Boşluk). `UnityEngine.ParticleSystemAnimationMode/Type` ad alanı `UnityEngine` (dosyada mevcut).
   - Dikkat: atlas 256², hücre 128 px, tile 2×2 → `TextureSheetAnimation` doku boyutundan bağımsız UV böler, ek ayar gerekmez.

## Adım 2 — Mermiler: hale quad'ı, uç, zincir hattı

Dosya: `unity/Assets/Scripts/Spells/SpellProjectile.cs`.

1. **Zincir hattı (`:150`):** `lr.material = SpellFxLibrary.GlowMaterial(...)` → `trail` materyali (renk `core` α 0,9); `:149` `widthMultiplier` 0,08 → **0,14**; `:151–152` `startColor/endColor` = `core` (veya `def.color` gülle; `core` önerilir).
2. **Gülle / girdap / zincir başına hale quad'ı** (`Create`, `:140–143` bloğunun yanına): yeni `SpellFxLibrary.AttachHalo(GameObject go, GreyboxPalette palette, EssenceType es, float size, float alpha = 0.55f, float spinDeg = 30f)`:
   - `PrimitiveType.Quad`, `Destroy(collider)`, `sharedMaterial` = `burst` materyali (`kind="burst"`, renk `mid` = `def.color`, alfa 0,55); çocuk olarak parent'a eklenir; her karede kameraya döner (mevcut `Billboard`/`LateUpdate` deseni; `ArenaVisuals` hale quad'larındaki gibi) ve `spinDeg`/sn döner. `shadowCastingMode = Off`.
   - Çağrı: `isOrb || kind == Vortex || kind == Chain` → `size = radius * 4.5f` (gülle r 0,17 → ~0,77 m; paket: 0,9 m). Işık ve Kemik gibi düşük ışımalı özlerde `alpha = 0.40f`.
3. **Mızrak (`:90–92`):** ölçek `(2r, 2r, 6r)` → `(2r, 2r, 9r)`. Uç: `AttachTip(GameObject go, GreyboxPalette, EssenceType, float size)` — `mote` dokusunun **hücre 1**'ini (damla/kırık/kristal) gösteren küçük quad; hücre UV'si: TL(0)= (0, 0,5..1), TR(1) = (0,5..1, 0,5..1) → Unity doku koordinatı sol-alt orijinli olduğundan **hücre 1 = u 0,5–1, v 0,5–1**. Bunun için `mote` materyalinin bir kopyasında `_BaseMapScale`/`_BaseMapOffset` yoksa (Particles/Unlit'te `_BaseMap_ST` vardır: `_BaseMap_ST = (0.5, 0.5, 0.5, 0.5)`) kullanılır; yoksa ayrı küçük doku üretilir. Alternatif (daha basit, önerilir): uç için `burst` materyali 0,22 m quad, `core` α 0,9 — 1 satır, UV derdi yok. Mızrak izi: `:140` `time` 0,14 → **0,30**, genişlik `radius * 0.8f` (≈0,10 m).
4. **Gülle izi:** `:140` `time` 0,22 kalır; genişlik Adım 1'deki ×1,3.

## Adım 3 — `SpellEffects.cs`: patlama çakması, ışık şiddeti, halka kalınlığı

Dosya: `unity/Assets/Scripts/Spells/SpellEffects.cs`. Yeni yardımcı `SpellFxLibrary.SpawnBurst(GreyboxPalette palette, Vector3 pos, EssenceType es, float size, float duration = 0.18f, bool flat = false, float alpha = 1f)`: `burst` materyaliyle quad (kameraya döner; `flat` ise XZ yatay), 0,6→1,0 ölçek ve alfa 1→0 (küçük bir `MonoBehaviour` ya da mevcut `RingVfx` gibi geçici nesne), `size` = nihai çap.

| Yer | Bugün | Olacak |
|---|---|---|
| `CastProjectile` `:132` | `FlashLightVfx.Spawn(spawn, emissive, 10f, 6f, 0.1f)` | şiddet/menzil/süre: `EssenceLight(es)` tablosundan (ör. Ateş 8/5/0,12 · Kaya 5/4/0,10 · Yıldırım 9/6/0,10) — §1 son iki sütun |
| `CastVortex` `:145` | 12 / 6 / 0,14 | 9 / 5 / 0,14 |
| `CastChain` `:156` | 10 / 5 / 0,1 | 7 / 4 / 0,10 |
| `Explode` gülle `:232–233` | `RingVfx` 0,35→radius, genişlik 0,16; ışık 18 / radius×2,4 / 0,2 | `SpawnBurst(palette, center, es, radius*2.0f, 0.18f)` + `RingVfx` `mid` (genişlik **0,20**) + ışık 14 / radius×2,0 / 0,16; Boşluk'ta halka rengi `core` |
| `Explode` mızrak/diğer `:238–239` | `RingVfx` 0,15→0,9, genişlik 0,08; ışık 8/5/0,12 | `SpawnBurst(..., 0.6f, 0.16f)` + `RingVfx` genişlik 0,12 + ışık 7/4/0,10 |
| `Shockwave` `:303–305` | 2 `RingVfx` 0,18 / 0,10; ışık 14 / r×2 / 0,18 | ana halka `mid` genişlik 0,22; ikinci halka 0,08 sn gecikmeli `core` α 0,7 genişlik 0,10; yerde `SpawnBurst(..., radius*1.6f, 0.25f, flat:true, alpha:0.35f)`; ışık 12 / r×1,8 / 0,16 |
| `MeleeStrike` yumruk `:365` | ışık 9/5,5/0,12 | vuruş noktasında `SpawnBurst(..., 1.2f, 0.18f)` (`core` merkez); ışık 8/5/0,12 |
| `MeleeStrike` tırpan `scythe` | yay `LineRenderer` + `RingVfx` | yay şeridi `trail` materyali, genişlik 0,28, ömür 0,22 sn, baş `core` α 0,95 → son `mid` α 0,5; yay ucunda `SpawnBurst(..., 0.8f)` |
| `HammerSlam` `:413–415` | 2 `RingVfx` 0,22 / 0,12; ışık 18 / r×2 / 0,2 | `SpawnBurst` dikey 1,4 m + yatay (flat) `radius*1.4f`; halkalar genişlik 0,22 / 0,12; ışık 14 / r×1,8 / 0,18 |
| `ChainFlail` `:500–501` | `RingVfx` 0,14; ışık 12/7/0,14 | `RingVfx` genişlik 0,18 + `SpawnBurst(..., 0.9f)`; ışık 9/5/0,12 |
| `RingVfx.Spawn` varsayılanı (`Gameplay/GameFeel.cs:228`) | `width = 0.14f` | varsayılan **0,20f** (çağıranların çoğu zaten genişlik veriyor; vermeyenler kalınlaşır) |

**Işık tavanı notu:** `FlashLightVfx.Spawn` çağrıları arasında büyü dışı (parry 16, koşu olayları 14–16, boss slam 14–16, DelayedPulse 30, `SpellCombat.ExecuteReaction:320` 34) vardır — bunlara dokunma; yalnız büyü atış/patlama çağrıları (§ yukarıdaki tablo) ve `DelayedPulse.cs:164` 30 → **18** (gülle patlaması sınıfı) düşürülür.

## Adım 4 — Totem, DelayedPulse, vitrin

| Yer | Değişiklik |
|---|---|
| `TotemEntity.cs:62–63` sonrası | Tepe halesi: `AttachHalo(crystal, palette, es, 0.9f, 0.5f, 12f)` (`mid`). Işık sütunu: `crystal`'a `TrailRenderer` — `trail` materyali, `time = 0.6f`, `startWidth = 0.5f`, `endWidth = 0.15f`, `startColor = core` α 0,55, `endColor = edge` α 0; `emitting = true`, `autodestruct = false` (kristalin altından aşağı 1,4 m görünür: `trail.transform.position = crystal.position + Vector3.down * 1.4f` ya da `TrailRenderer` çocuğu aşağı kaydırılır). |
| `TotemEntity.cs:73–74` | Işık 14/8 → **10 / 7** |
| `TotemEntity.cs:78, 108` | Halka genişlikleri 0,16 / 0,14 → **0,20 / 0,18**; nabızda tepe `SpawnBurst(..., 1.4f, 0.2f)` |
| `DelayedPulse.cs:101–102` | `AttachParticles` yeni sürümle otomatik yeni atlası kullanır; ek: `AttachHalo(sphere, palette, es, 1.2f, 0.4f, 0f)` ve 1,5 Hz nabız (alfa 0,25–0,45 arası sinüs) — `Update` içinde hale materyalinin alfası |
| `DelayedPulse.cs:162–164` | Halkalar genişlik 0,20 / 0,14; ışık 30 → **18**, menzil `radius * 1.5f` kalır |
| `AutoShot.cs:420–426` | `AttachTrail` genişliği `radius * 2.1f`; `AttachParticles` otomatik yeni atlas. Vitrin karesinde hale eklenmez (vitrin sadeliği). |
| `SpellCombat.cs:320` (`ExecuteReaction`) | büyü tepkimesi patlamasıysa `SpawnBurst(..., radius * 1.8f, 0.2f)` + ışık 34 → **16** (patlama karesi >220 tavanı için) |

## Adım 5 — F5 kuralları (aynı karede en fazla 2 doygun renk)

1. **Mermi uçarken tema rünü 0,6×:** `ArenaVisuals` içinde `public static float RuneBoost = 1f;` — `runeAdditiveMat`, `runeCircleMat` (`ArenaVisuals.cs:758–784` kullanım), `runeBandMaterials` (`:930–932`) `_BaseColor/_EmissionColor` çarpımına `RuneBoost`. `SpellProjectile` ilk karede `RuneBoost = 0.6f` yapar, son mermi öldüğünde 0,3 sn'de 1'e döner (mermi sayacı `SpellProjectile.ActiveCount` benzeri statik sayaç).
2. **İki el farklı öz:** `SpellFxLibrary` materyalleri önbellekli; ikinci el için ayrı "soluk" materyal üretmek yerine `TrailRenderer`/`ParticleSystem` `startColor` alfa ×0,7 ve `emission.rateOverTime` ×0,6 (çağıran `PlayerCombat` hangi elin aktif olduğunu `SpellProjectile.Create`'e geçirir; şu an imzada el bilgisi yok — en basit: aynı karede 2 farklı özün mermisi varsa ikinci `AttachParticles` çağrısına `rateScale 0.6f` ve `AttachTrail` genişlik ×0,8).
3. **Biyom rengi büyüyle çakışırsa:** katedralde Ateş, çan kulesinde Yıldırım, asit kuyusunda Asit, zaman çöküğünde Zaman → `burst` `mid` tonunda, çakma anında (0,25 sn) `ArenaVisuals` ana ışık şiddeti ×0,85. Basit uygulama: `SpellFxLibrary` içinde `(EssenceType, int themeIndex)` çakışma tablosu; `SpawnBurst` çağrısı `ArenaVisuals.CurrentThemeIndex`'e bakar.

## Adım 6 — Doğrulama (plan §10 protokolü)

1. `essences` vitrin karesi: 12 özün izi yönü doğru mu (kuyruk mermiden arkaya, `core` baştan `edge` sonda), `mote` hücreleri doğru mu (Ateş'te kıvılcım, Su'da damla, Asit'te halka, Boşluk'ta küme).
2. `combat` karesi (Ateş + Buz, bir gülle + bir mızrak uçarken): doygun renk ailesi ≤ 2 (+ tehdit turuncusu), eklemeli alan ≤ %18, tek etki halosu ≤ 60 px.
3. `boss` karesi: >220 % < %1,5; kırmızı piksel ≤ %20 (F1).
4. Ölçüm: `python3 docs/brainstorm/ziggurat-vfx-metrics-syntax.py <kare>` — ışıma %2–4, hale bandı ≥ %18, orta S 0,45–0,55.
5. Geri alma: tüm adımlar `SpellFxLibrary` içindeki üç materyal + çağrı sabitleridir; eski `GlowMaterial` yolu `kind` parametresi boş bırakılarak 1 satırda geri gelir.

**Bilinmeyen / doğrulanmamış:** (a) `Particles/Unlit`'te `_BaseMap_ST` kullanılabilirliği denenmedi — mızrak ucu için `burst` alternatifi önerildi; (b) atlas hücrelerinin Unity'deki tile sırası (satır 0 üstten mi) `TextureSheetAnimation` varsayılanında soldan sağa, üstten alta; görsel doğrulama Adım 6.1'de; (c) `AutoShot` vitrin kamerası hale quad'ının billboard eksenini etkileyebilir; (d) FPS ölçülmedi — eklemeli alan %18 tavanı korunduğu sürece maliyet önceki paketle aynı sınıf.
