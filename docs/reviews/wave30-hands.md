# Dalga 30 — AI 3B adaylarını kaldır, Dalga 27 elleriyle devam

Arda'nın 30 Aralık 22:59 kararı: AI eldiveni/şövalyesi kullanılmayacak; eller Dalga 27'deki
rigli **Drillimpact — PSX First Person Arms (CC0)** hâliyle kalacak. Bu turda AI 3B adayları
projeden tamamen çıkarıldı, ellere yalnız +3 cm kadraj yükseltmesi yapıldı.

## 1. AI 3B adayları kaldırıldı
- `unity/Assets/Resources/AI3D/` silindi: `gauntlet_ai3d`, `pala_ai3d`, `skeleton_knight_ai3d`
  GLB'leri + 3 albedo PNG'si + 6 `.meta` + klasör `.meta` (toplam **7,0 MB**, 7.209.106 bayt).
- `unity/Assets/Scripts/Gameplay/AutoShot.cs` — 119 satır kaldırıldı: `case "ai3d"`,
  `SpawnAI3D`, `AI3DKeyLight`, `AI3DShots`. `Assets/Scripts`, `Assets/Tests`, `Assets/Editor`
  altında `ai3d` referansı kalmadı.
- `docs/reviews/how-to-play.md` notunda `ai3d` modunun artık olmadığı yazıldı (tabloda satırı yoktu).
- `docs/reviews/wave28-ai3d.md` sonuna ve `docs/art/ai3d/README.md` başına “oyuna bağlanmadı,
  kullanılmıyor; Dalga 30'da kaldırıldı, tarihsel kayıt” notu düşüldü. `docs/art/ai3d/` ham
  kayıtları ve `docs/reviews/wave28/` kareleri tarihsel olarak duruyor.

## 2. Eller: D27 modeli korunuyor, kadraj +3 cm
Model, rig, klipler, pala mesh'i ve materyaller değişmedi. `HandsModel.AlignCameraAnchor`
içindeki taban çapa `(-0.055, 0.015, 0.18)` → `(-0.055, 0.045, 0.18)`; yani tüm pozlara
**+0.030 m (3 cm)** yükseklik. 1280×720'de sol ön kol yaklaşık 18 px yukarı geldi, sağ palanın
ucu artık KÖR PALA düğmesinin arkasında kaybolmuyor; bekleme, blok, savurma ve büyü kadrajı
D27'deki “gideri vardı” görünümünü koruyor.

Doğrulama:
- AutoShot `hands` (hexquick): `hands_1_idle` → `hands_walk` → `hands_2_tap` (`swing01=0.67`)
  → `hands_3_heavy` (`ok=True swing01=0.48 heavy=True`) → `hands_5_left_cast`; log
  `rig=DrillimpactLegacy`, istisna yok.
- Gerçek girdi (Xvfb + xdotool, 10 fps kayıt, 30 kare): `W` basılıyken `F` iki kez; kare 5–11'de
  pala kalkıp yürüme sırasında ekranı boydan boya kesiyor (`GİRİŞ` yazısı ve hareket kadrajda),
  ardından idle'a dönüyor. Takılma yok, log'da istisna yok.

## 3. AI pala denemesi: yapılmadı
AI pala 8.000 yüzlü statik GLB; normal/AO yok, doku ön projeksiyon ve balçak dibinde dikiş/paralaks
izi var. Dalga 28'in yan yana karesinde (`docs/reviews/wave28/ai3d_4_pala_vs_pala.png`) ince tahta
gibi düz duruyor. Dikişi temizlemek dokuyu yeniden pişirmek demek; hızlı ve risksiz iş olmadığı
için mevcut D27 palası (`CreatePalaMesh`, `blade_pala` dokusu) bırakıldı.

## 4. Testler ve Linux build
| Kontrol | Sonuç |
| --- | --- |
| EditMode | **64/64 geçti** |
| PlayMode | **57/57 geçti** |
| Linux release | `Succeeded`, 24,98 sn, 0 hata, 14 uyarı |
| Build boyutu | **383.601.632 → 363.661.296 bayt** (−19.940.336 bayt, −%5,2) |
| Build içi AI3D | `Hexwrath_Data` içinde `AI3D`/`gauntlet_ai3d`/`pala_ai3d` metni yok |

Yeni boyut Dalga 27'nin 363.661.296 baytıyla aynı; kaldırılan 7 MB kaynak, build'de sıkıştırılmamış
mesh/doku olarak ~19,9 MB tutuyordu. Build `BuildLinuxRelease`, `BuildOptions.None`.

## 5. Kareler (`docs/reviews/wave30/`)
- `hands_1_idle.png`, `hands_walk.png`, `hands_block.png`, `hands_2_tap.png`,
  `hands_3_heavy.png`, `hands_4_heavy_late.png`, `hands_5_left_cast.png`
- `combat_1_approach.png` … `combat_6_after.png`
- `real_1_walk.png`, `real_2_walk_swing.png`, `real_3_walk_swing2.png`, `real_4_after.png`

## Açıklar
- Pala hâlâ D27'nin kısa prosedürel `CreatePalaMesh` mesh'i; AI pala alınmadı.
- `docs/art/ai3d/` altındaki ham GLB/önizlemeler tarihsel kayıt olarak duruyor (build'e girmez).
- Push ve APK bu turda yapılmadı.
