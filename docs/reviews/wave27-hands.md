# Dalga 27 — Sanatçı yapımı rigli birinci şahıs eller

Arda, Dalga 26'da kodla üretilen prosedürel eklemli eli reddetti ("olm kol ve el aşırı kötü"). Bu turda `HandGeometry.cs` ve onu kuran prosedürel yol tamamen kaldırıldı; eller artık gerçek, sanatçı yapımı, parmak kemikleri ayrı bir FBX rig'inden geliyor.

## Seçilen model ve lisans

| | |
|---|---|
| Model | **Drillimpact — PSX First Person Arms (Free)** |
| Kaynak | https://drillimpact.itch.io/psx-first-person-arms-free |
| Lisans | **CC0** (ticari kullanım dahil, kredi zorunlu değil; yine de kredilendi) |
| Kredi | "PSX First Person Arms Free" by Drillimpact — https://drillimpact.itch.io/psx-first-person-arms-free — CC0 |
| Projedeki dosyalar | `unity/Assets/Resources/Hands/Drillimpact/arms_rig.fbx`, `arms_gloves_01.png`, `ATTRIBUTION.txt` |
| Üçgen / kemik | **1.176 üçgen**, **52 eklem**, parmak başına 3 kemik (`f_index.01–03.L` vb.), iki el + ön kol |
| Hazır klipler | 18: `relax`, `rest`, `knife_idle/draw/hit_01/hit_02`, `guard_idle/draw`, `jab.L/R`, `push.L/R`, `grab.L/R`, `finger_gun_*` |
| Doku | Elle boyanmış 512×512 atlas; projede yalnız koyu kömür eldiven / soluk deri tonuna renk düzeltmesi yapıldı (UV ve boyut aynı) |

Atlas notu: `arms_gloves_01.png` 512×512 kalıyor; koyulaştırma grimdark ışık dengesini korumak için (medyan ~43, koyu ~%46). Modelin üretici sayfası modeli ve dokuyu üretken AI kullanmadan yaptığını belirtiyor.

### Diğer adaylar neden elendi

| Aday | Lisans | Eleme nedeni |
|---|---|---|
| heyheythere "PSX FPS Arms Free" | CC BY 4.0 | Eller kodla (script) üretilmiş; prosedürel el yasağını aynı şekilde ihlal ediyor. |
| WRAD ARMS (`wriks.itch.io/wrad-arms`) | CC0 | Rig var, hazır klip yok; tüm animasyonlar sıfırdan kemik döndürmeyle yazılacaktı, D26'daki "manken gibi" hissini tekrarlama riski yüksek. |
| BlendSwap "Hands Rigged" (SparrowHawk) | CC0 | `.blend`; sayfa erişimi/indirme engelli (403), Blender kurulumu disk bütçesini aşıyor. |
| Sketchfab CC0 aramaları | değişken | İndirilebilir CC0 FPS kol rigi bulunamadı (çoğu lisanslı/indirme kapalı). |
| Quaternius / KayKit / Poly Pizza | CC0 | Birinci şahıs kol + parmak rigi olan paket yok (karakterler üçüncü şahıs). |

## Entegrasyon

- **`HandsModel.cs`** Drillimpact rig'iyle yeniden yazıldı. FBX Legacy animasyonla import edilir (`DrillimpactHandsImporter.cs`, batchmode `Reimport()` metodu ile); `isReadable = false` ve meta'da `isReadable: 0`.
- **`ViewmodelRig.cs`** eski prosedürel fallback'i çağırmıyor; model yoksa `built = false`. `Jolt()` → `model.PlayJolt()`.
- **`HandGeometry.cs` + `.meta`** silindi; kalan tüm referanslar temizlendi.
- **Korunan API:** `Attach(parent, palette)`, `Ready`, `leftCastColor`, `RestartOneShot()`, `DebugPose(clip, progress, heavy, blocking, speed)`, `DebugClear()`, `PoseInfo()`, `Tick(...)`; mantıksal klipler `Sword_Idle/Walk/Slash1/Block`, `Fists_Idle/Block`, `Lefthand_Spell1`. `PlayOneShot` aynı klibi her karede uzatmıyor.
- **Ölçek ve kadraj:** FBX instance `localScale = 100`; `MakeMeterAnchor` (`localScale = 0.01`) pala ve küre kemiklerine bağlı. `AlignCameraAnchor` model kamerasını gerçek kamera konumuna hizalar; Tick'te `swayX*0.006 + castLift*0.03`, `-swayY*0.005 + breath*0.3 + bob + castLift*0.04`.

### Kritik ders: skinned mesh'te vertex ölçekleme

Eski `AssignHandMaterial` içindeki "kopyada tepe noktaları ×0,01" ölçeklemesi kaldırıldı. FBX ağı `isReadable = false` iken bu kod hiç çalışmıyordu; okunabilir yapınca çalışıp kemik bind uzayını bozdu ve eller dev siyah dikenlere dönüştü. Artık ağ olduğu gibi kullanılıyor, ölçek düğüm dönüşümünden geliyor.

### Animasyon eşlemesi

| Oyun durumu | Klip | Not |
|---|---|---|
| Bekleme (pala) | `knife_idle` | Pala ölçeği 0.70 |
| Yürüme | `relax` (yumrukta `Fists_Idle`) | Pala 0.70 |
| Blok | `guard_idle` | Pala 0.60, geniş yüz kameraya döner |
| Hafif savurma | `knife_hit_01` | 0–0.42 dilimi; sonrası kolları kadraj dışına indiriyor |
| Ağır savurma | `knife_hit_02` | Pala 0.60, iz vurgusu |
| Hasar sarsıntısı | `jab.R` | `PlayJolt()` |
| Sol büyü | `jab.L` | `push.L`/`grab.L` denendi, `jab.L` tüm parmak kemiklerini animliyor |

### Pala yönü ve ölçek

`OrientSwordForIdle` artık `swordIdleTarget` / `swordBlockTarget` alanlarını saklıyor; `SolveSwordLocalRotation(state, progress, targetInRoot)` bunları el kemiğine göre çözüyor. Yön, animasyon örneklemesinden **sonra** uygulanıyor; aksi halde Tick sonunda değerlenen Legacy Animation palayı geri kaydırıyordu (bu yüzden Tick sonuna `legacyAnimation.Sample()` eklendi).

- Idle hedefi: `LookRotation((-0.12, 0.92, -0.34), (0.04, 0.12, -1))` — pala sağ elin üstünde dikey bronz şerit, BLOK düğmesinin solunda; ucu düğmeye girmiyor.
- Blok hedefi: `LookRotation((0.40, 0.70, -0.32), (0.02, 0.10, -1))` — geniş altın yüz görünür, düğmelerin üstünde kalır.
- Savurmada (`Sword_Slash1`, `Sword_Slash1_Heavy` veya gerçek `swing01 >= 0`) pala el kemiğini takip eder (`swordIdleRotation`).
- `swordRoot.localScale`: idle/walk 0.70, blok/cast/savurma 0.60.

### Malzemeler

- Eldiven: `arms_gloves_01.png` + `glove_leather` normal/AO, smoothness 0.18 (boğumlarda ışık kırılsın diye düşük).
- Pala: `CreatePalaMesh` (0→0.42 m, `D27ShortPala`), `blade_pala` doku/normal/ORM, metallic 0.26–0.28, smoothness 0.42–0.46, emission (0.10, 0.075, 0.05).
- `plate_hammered` bu turda bağlanmadı (bkz. Açıklar).

### AutoShot düzeltmesi

`AutoShot.cs` `HandsShots`: `DebugTimeScale = 0.2` sonrası iki kare bekleme, tap bitmesini bekleme (`WeaponSwing01 < 0`) + 0.5 sn, iki kare, ardından `WeaponHeavy()`. Son log: `AutoShot hands tap: swing01=0.67`, `heavy: ok=True swing01=0.48 heavy=True`, `hands done. clip=Lefthand_Spell1 norm=0.33 rig=DrillimpactLegacy`. Bu düzeltme olmadan ağır savurma karesi idle pozuna düşüyordu; `AutoShot.cs` bu nedenle commit kapsamına dahil.

## Doğrulama

### Kareler

- `docs/reviews/wave27/hands_*` (25 kare): `hands_1_idle`, `hands_walk`, `hands_slash1_10..90`, `hands_slash2_10..90`, `hands_block`, `hands_2_tap`, `hands_3_heavy`, `hands_4_heavy_late`, `hands_5_left_cast`.
- `docs/reviews/wave27/combat_*` (6 kare): `combat_1_approach`, `combat_2_windup`, `combat_3_cast`, `combat_4_impact`, `combat_5_spear`, `combat_6_after`.
- `docs/reviews/wave27/real_*`: Xvfb + xdotool gerçek girdi turu (`real_1_start`, `real_2_walk` 1280×720, `real_3_tap`, `real_4_heavy`, `real_5_cast` açık avuçta beyaz küre + mor büyü diski, `real_6_cast_pala`, `real_contact_sheet`). 640×360 kareler son Linux build'inden alınmış 15 fps video kareleridir.
- `docs/art/hands/compare27.png`: D25 / D26 / D27 × Bekleme / Blok / Sol el büyü / Savurma %50 büyütme.

### Işık dengesi (HUD maskeli, w3s.py)

| Grup | D26 medyan | D27 medyan | D26 koyu<40 | D27 koyu<40 | D26 p90 | D27 p90 |
|---|---|---|---|---|---|---|
| hands (25 kare) | 42.4–44.7 | 41.0–44.0 | %42.9–46.9 | %44.8–48.2 | 127.4–130.5 | 123.8–130.9 |
| combat (6 kare) | 33.8–42.3 | 27.7–33.4 | %48.1–54.4 | %53.4–56.8 | 86.6–145.8 | 89.9–136.9 |

Aydınlatmaya dokunulmadı; ellerin daha koyu eldiven atlası medyanı ~1 puan aşağı çekti, denge korundu. Combat aralığındaki kayma kadraj/savaş anı farkından.

### Gerçek girdi turu

Xvfb `:79` + `xdotool` (640×360, yazılım GL ~2.5 fps, 15 fps video): başlangıç tıklaması (320, 202), `W` yürüme, `F` hafif, `G` ağır, `Q` sol büyü, `Space` blok. Yazılım GL'de kısa `xdotool key` basımları kaçtığı için tuşlar `keydown … sleep 0.35; keyup` ile basılı tutuldu. Loglarda `[Hands]` hatası/exception yok.

### Testler

Son kodla: **EditMode 64/64, PlayMode 57/57** (`bash /tmp/w20test.sh`). Skinned parmak rigi (en az bir parmak kemiği) ve cast'te kemik hareketi testi, ayrıca yürürken saldırı takılması testi yeşil.

### Derleme

`/tmp/w27_build26.log`: `LINUX_RELEASE_RESULT Succeeded size=363661296 bytes errors=0 warnings=13 time≈23s`.

## Açıklar (dürüst)

1. **PSX düşük poligon:** Model 1.176 üçgen; parmaklar gerçek kemiklerle ayrı ve kıvrılıyor ama silüet düşük poligonlu, parmak eklem çizgileri dokudan geliyor, geometrik olarak çok keskin değil.
2. **Idle'da pala:** Dikey ve görece ince/koyu; BLOK düğmesinin solunda kalıyor ama blok ve cast pozlarındaki kadar geniş okunmuyor.
3. **Sol büyü pozu:** `jab.L` yakalanan karede avuç küre etrafında yarı kapalı; parmaklar tamamen açık değil. Parmak kemiklerinin hareket ettiği testte doğrulandı, açık avuç istendiğinde ek kemik poz klibi gerekir.
4. **`plate_hammered`** yeni rigde bağlanmadı; eldiven atlası + deri normal/AO kullanılıyor.
5. **Pala normal/AO** sınırlı; gövde dokusu ve emission var, keskin ağız geometrisi yok.
6. **Sol cast VFX'i** bazı karelerde ekranı yıkıyor (`real_5_cast` mor büyü diski, eski turlarda turuncu flaş); viewmodel'i değil büyü VFX'ini ilgilendiriyor.
7. **Gerçek saldırı kareleri** yazılım GL ~2.5 fps nedeniyle 640×360 video karelerinden; 1280×720 sadece `real_2_walk`.
