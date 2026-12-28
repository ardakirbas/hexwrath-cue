# Hexwrath prosedürel oyma kiti
**Kim:** Parse · **Üretici:** `../tools/make_carved.py` (Python, numpy) · **Çıktı:** `out/` — 18 `.obj` + `kaykit_themed.mtl` (1,3 MB) · **Önizleme:** `preview_carved.png` · **Unity kopyası:** `unity/Assets/ArtGenerated/Models/Carved/` (`Carved_Themed.mat`)

KayKit Dungeon Remastered'da olmayan silüetler için: sivri gotik geçiş/niş, korniş, friz, sütun başlığı/kaidesi, korkuluk, heykel kaidesi, kırık blok/moloz, buz, zincir, sarmaşık. Hepsi **KayKit atlasının hücrelerini** kullanır (aynı 1024² `kaykit_atlas_themed.png`, aynı UV hücre sabitleri) → KayKit parçalarıyla yan yana aynı materyalde durur.

## Kurallar
- Ölçü: metre, Y yukarı, OBJ `v` + `vt` + `vn`; `mtllib kaykit_themed.mtl`, `usemtl texture`.
- Modül: 4 m genişlik (x −2..2), duvara yapışanların ön yüzü **+z** (KayKit `wall` gibi), taban y=0. KayKit ölçüsü: duvar 4×4×1, sütun 1,5×4×1,5, zemin 4×4.
- Bütçe: parça başına **≤ 3.000 üçgen** (istenen); gerçekleşen en yüksek 860 (sarmaşık), toplam 5.030.
- Deterministik: sabit seed'ler → her çalıştırmada aynı mesh.

## Parçalar
| Parça | Üçgen | Boyut G×Y×D (m) | Ne işe yarar | Atlas hücreleri |
|---|---|---|---|---|
| `arch_pointed_gothic` | 232 | 4,00 × 4,00 × 1,11 | Sivri gotik geçiş: 2,4 m açıklık, 2,2 m'de başlayan sivri kemer, tepe 4 m; 1 m derinlik (KayKit duvar kalınlığı), ön yüz +0,61'de kemer taşları, bronz kilit taşı. `wall`/`wall_half` kanatlarının arasına girer (4 m modül) | STONE_L/M/D, BRONZE_L/D |
| `arch_rib` | 68 | 2,84 × 1,90 × 0,46 | Askıda sivri kemer payandası (tonoz kaburgası): açıklık 2,4 m, yükseliş 1,9 m, 0,36 m kesit, bronz kilit. Tavan/nef kemerleri için | STONE_L/M, BRONZE_L/D |
| `niche_pointed` | 152 | 2,52 × 3,58 × 0,56 | Duvara oyulmuş sivri niş: 2,2 m açıklık, 3,4 m yükseklik, 0,42 m içe giren koyu iç yüzey, bronz kilit. Duvar ön yüzüne z=0 hizasından yerleştir (gövde z −0,42..+0,14) | STONE_L/M/D/XD, BRONZE_D |
| `cornice` | 82 | 4,00 × 0,36 × 0,34 | Duvar üstü silme/korniş: 3 kademeli taşkın profil + 2 konsol dişi. 4 m'de bir, y=3,64 (4 m duvarın üstü) | STONE_L/M/D |
| `relief_frieze_skull` | 198 | 4,09 × 0,90 × 0,18 | Duvar kabartma frizi: 5 kurukafa + çerçeve, 10–12 cm çıkıntı. Mahzen/kemik biyom | STONE_M/D/XD, BONE |
| `relief_frieze_rune` | 332 | 4,09 × 0,90 × 0,16 | Rün frizi: 7 dikili rün taşı (çentikli), katedral/kule | STONE_M/D, BRONZE_D |
| `relief_frieze_chain` | 248 | 4,09 × 0,90 × 0,17 | Zincir halkası frizi (5 bakla), mahzen/kolos | STONE_M/D, IRON_D/STEEL |
| `column_capital` | 416 | 1,86 × 0,62 × 1,86 | Kare sütun başlığı: boyun silmesi, konik ekinezyon (4 yüze 3 yaprak + bronz volüt), abakus 1,7 m. `pillar` (1,5×4×1,5) üstüne; kaide/başlık 0,86–0,9 ölçekle oturur | STONE_L/M/D, BRONZE_L/D |
| `column_plinth` | 36 | 1,90 × 0,55 × 1,90 | Kare sütun kaidesi: 2 kademeli plinth + gönye. `pillar` altına | STONE_L/M/D |
| `balustrade` | 264 | 4,54 × 1,47 × 0,62 | Taş korkuluk: 4 m, 1,05 m küpeşte + 2 baba (1,47 m), 6 kısa baluster; galeri/katmanlı oda kenarları | STONE_L/M/D, BRONZE_D |
| `statue_plinth` | 164 | 2,13 × 1,50 × 1,59 | Heykel/sunak kaidesi: 1,5 m yüksek, gönyeli gövde, altın-bronz köşe kapakları, üstte yuva. Üstüne kırık blok / billboard heykel / sunak objesi | STONE_L/M/D, BRONZE_L/D |
| `broken_block` | 106 | 2,38 × 1,19 × 0,95 | Kırık duvar bloğu (düzensiz 7 parça, devrik). Moloz arası, sütun dibi, engel | STONE_L/M/D, RUBBLE |
| `rubble_pile` | 168 | 3,22 × 1,09 × 2,07 | Moloz kümesi: 14 kırık taş, 1,6 m yarıçap, 0,9 m yükseklik. Yıkık duvar dibi | RUBBLE_L, RUBBLE, STONE_D |
| `ice_stalactite` | 120 | 0,60 × 1,85 × 0,52 | Buz sarkıtı: 6 kenarlı, 1,8 m, tavandan aşağı (y 0 → −1,8; bağlantı noktası y=0). Buz/kule biyom | ICE_L, ICE_D |
| `ice_stalagmite` | 120 | 0,55 × 1,53 × 0,53 | Buz dikiti: 1,5 m, zeminden yukarı | ICE_L, ICE_D |
| `ice_outcrop` | 744 | 3,69 × 2,85 × 0,87 | Buz çıkıntısı kümesi: 1 büyük + 2 orta + 5 küçük sivri kristal, 3,7 m genişlik. Duvar dibi/köşe | ICE_L, ICE_D, STONE_L |
| `chain` | 720 | 0,26 × 2,37 × 0,26 | 3D zincir: 9 halka (0,34 m halka, 5 kenarlı tel), yukarıdan aşağı sarkar (y 0..−2,17). `y` konumu ile tavana as | STEEL, IRON_D |
| `ivy` | 860 | 2,81 × 3,51 × 0,25 | Duvar sarmaşığı: 5 gövde + ~110 3D yaprak (iki yüzlü), 3,2 m yükseklik. Duvar ön yüzüne z≈0'dan | LEAF, LEAF_D, MOSS_D |

Toplam: **18 parça, 5.030 üçgen** (ort. 279).

## Kullanım (Unity)
- Klasör: `unity/Assets/ArtGenerated/Models/Carved/` → 18 `.obj`, `kaykit_themed.mtl`, `kaykit_atlas_themed.png` (+meta), `Carved_Themed.mat` (+meta). Materyal: URP Lit, atlas guid `324add282dad9f3eafc176835092bf46`, `_Smoothness` 0,22, instancing açık.
- KayKit ile aynı düzen: prefab + basit kutu collider (duvar benzeri: `arch_pointed_gothic` 4×4×1; `balustrade` 4×1,4×0,6; prop'lar sınır kutusu). `chain`, `ivy` iki yüzlü ince yüzeyler → collider gerekmez.
- Sütun reçetesi: `Carved/column_plinth` (y=0, ölçek 0,86) → `KayKit/pillar` (y=0,55, dikey 0,72) → `Carved/column_capital` (y=3,43, ölçek 0,9) = 4,05 m. Sütun başlığı 4,55 yerine 3,43'te: pillar 4 m, dikey 0,72 ile 2,88 m.
- Geçiş reçetesi: `wall_half` (sol kanat, x −2..0) + `arch_pointed_gothic` (x 0, duvar merkez hattına z+0,5) + `wall_half_endcap`/`wall_half` (sağ kanat) → 4 m'lik duvarın ortasında 2,4 m sivri geçiş.
- Niş: duvar ön yüzüne (z duvar önü − 0,14) yerleştir; iç yüzey koyu taş hücreleriyle zaten okunur.

## Yeniden üretme
```bash
cd docs/art/geometry/tools
python3 make_carved.py                      # 18 parça → carved/out/
python3 make_carved.py --only ivy,chain     # seçili parçalar
python3 make_previews.py carved             # carved/preview_carved.png
cp ../carved/out/*.obj ../carved/out/*.mtl ../../../../unity/Assets/ArtGenerated/Models/Carved/
```
Atlas hücre sabitleri `tools/meshlib.py` başında (STONE_L, WOOD_L, BRONZE_L, ICE_L, …); atlası `make_kaykit_atlas.py` ile değiştirirsen renkler oyunda otomatik güncellenir (aynı hücreler).
