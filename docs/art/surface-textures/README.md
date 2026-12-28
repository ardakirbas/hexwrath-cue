# Yüzey dokuları — el/silah viewmodel + düşman yüzeyleri (28.12)

Kaynak betik: `make_textures.py` (numpy + Pillow; `python3 make_textures.py out preview` ile yeniden üretilir). PNG'ler `out/` altında; Unity kopyası `unity/Assets/Resources/Art/Surfaces/` (`Resources.Load<Texture2D>("Art/Surfaces/<ad>")`). Mevcut `ViewmodelRig`/`EnemyModelRig`/`ProceduralTextures` koduna dokunulmadı; bağlama Unity tarafında.

Önizlemeler: `preview_hands.png`, `preview_enemies.png` (küre testi: doku × hedef _BaseColor tonu). Gri dokuların ortalaması ~0.80–0.86 → mevcut düz ton korunur, doku yalnız yüzeyde ışık kırılması ekler.

## A. Viewmodel (model C eli + Kör Pala) — `ViewmodelRig.cs`
| Dosya | Boyut | Renk | Nerede kullanılır |
|---|---|---|---|
| `glove_leather.png` | 512² tile | gri çarpan | Eldiven/ön kol (`ViewmodelGlove`, _BaseColor 0.23,0.195,0.29 kalır). `GrainTexture()` yerine |
| `plate_hammered.png` | 512² tile | sıcak bronz renkli | Bilek/knuckle plakaları (`ViewmodelPlate`, _BaseColor **beyaz**). `HammeredTexture()` yerine |
| `blade_pala.png` | 256×1024, Clamp | bronz-çelik renkli | Kör Pala bıçağı. Sol=sırt (koyu), sağ=keskin ağız (parlak çizgi + çentikler), üst=kabza, alt=uç. `BladeTexture()` yerine; `_BaseColor` beyaz, `_Smoothness` 0.45–0.55, emission mevcut ×0.12 kalabilir |

Import: sRGB açık, mipmap açık, `glove_leather`/`plate_hammered` → Repeat, `blade_pala` → Clamp. Kodda `tex.wrapMode = TextureWrapMode.Repeat` ayarlanır. `_BaseMap` üzerine yalnız bu doku gelir; prosedürel `GrainTexture/HammeredTexture/BladeTexture` fonksiyonları yedek olarak kalır.

## B. Düşman yüzeyleri — `EnemyModelRig.cs` / `RecolorTable.cs`
| Dosya | Boyut | Rol | _BaseMap olarak takılacak materyal |
|---|---|---|---|
| `enemy_basalt.png` | 512² tile | gövde | Bazalt gövde (Mushnub, Muhafız, Kolos, Küf Anası gövdesi, iskelet bazaltı): gözenekli kaya, geniş ton bulutları, seyrek kılcal çatlak |
| `enemy_armor.png` | 512² tile | zırh/kenar | Bronz zırh, kalkan, plaka, Yüzbaşı zırhı: yatay fırçalanmış metal, patina adaları, çizikler, 2 sıra perçin |
| `enemy_bone.png` | 512² tile | kemik | Kemik/kafatası/kaburga, omurga ve rün plakaları: dikey lifler, gözenek, kılcal çatlak |
| `enemy_mushroom.png` | 512² tile | mantar/küf | Küf Anası, MushroomKing, spor keseleri: açık mantar adacıkları, gözenek delikleri, damar ağı |

Kural: gri doku **çarpandır** — `_BaseColor` recolor tablosundaki hedef renk (hex→linear) olarak kalır, emission/darkLift aynen korunur. Örn. `enemy_basalt` × `#141018`, `enemy_armor` × `#a47c53`, `enemy_mushroom` × `#6b4a33`.

**Önemli — UV notu:** Quaternius FBX'lerinde UV açılımı yok (Ordis'in albedo kararının nedeni). `_BaseMap` düz takılırsa her köşe (0,0) örnekler ve doku görünmez. Doku görünsün diye materyalin shader'ında **nesne-uzayı üç düzlemli (triplanar) örnekleme** gerekir: URP/Lit yerine küçük bir URP/Unlit ya da Shader Graph — `positionOS * tiling` ile üç eksende örnekle, ağırlık `abs(normalOS)`, sonuç × `_BaseColor` × mevcut emission/darkLift. Tiling önerisi: gövde ~1.2–1.6 (1 m'de bir tekrar), küçük yaratıkta 1.8–2.2. Shader Graph'a girmeden hızlı yol: `EnemyModelRig` materyal oluştururken `_BaseMap` + `_MainTex` aynı dokuya set edilir ve yeni bir `SurfaceTriplanar` shader'ı kullanılır (Unity yazar). Alternatif: UV yoksa bu dokuları `RecolorTable` yerine yalnız boss ve büyük gövdelerde kullanmak.

## Palet uyumu
Tüm tonlar mevcut `palette.json` ve `recolor-table.md` hedeflerinden türetildi; yeni renk yok. Dokular yalnızca mevcut tonun açık/koyu varyasyonunu üretir (kontrast ±%15).
