# Dalga 20 — Sıcak ışığı nötrleştirme, boss ocağı, mobil ışık bütçesi ve Android APK

Önceki tur: Dalga 19 (`ca24aca`). Arda'nın sözü: "aynen, aklında önemli bişiler kaldıysa onları da yap bi apk çıkar."
Kareler: `docs/reviews/wave20-visual/` (41 PNG: 15 oda, 4 el, 4 savaş, 4 kinds, 14 boss). Ölçümler: `docs/reviews/wave20-visual/olcum/`.
Değişen dosyalar: `unity/Assets/Scripts/Rendering/ArenaVisuals.cs`, `unity/Assets/Scripts/Gameplay/RoomShapes.cs`. Renderer/volume/LUT/materyal asset'lerine dokunulmadı.

## 1. Ne yapıldı

**Sıcak ışık turuncudan sıcak beyaza çekildi.** `WarmNeutral = (1, 0.90, 0.80)` eklendi. Meşale rengi `Lerp(Lerp(theme.brazier, theme.rune, 0.20), WarmNeutral, 0.40)`, ocak ışığı `Lerp(theme.brazier, WarmNeutral, 0.30)`, şamdan `(1, 0.85, 0.68)`. Alev/hale dokuları tema turuncusunda kaldı; yalnız taşa düşen ışık nötrleşti.

**Desatürasyon luma'yı yükselttiği için şiddetler telafi edildi.** Meşale 54 → 46 cd (menzil 6,5 m aynı), şamdan 11 → 10 cd, tüm 6 temada aksan (ocak) 42 → 36 cd (menzil 10,0 m), meşale hale alfası 0,60 → 0,50, şamdan halesi 0,55 → 0,46, avlu sıcak ışığı 56 → 68 cd. `CalAmb 1,62 · CalKey 0,68 · CalFill 0,95 · CalGround 8,6 · CalSpot 0,28 · CalContrast 1,06 · CalExp −0,10` (D19 değerleri korundu; CalAmb yalnız D20b/C denemelerinde oynatıldı, geri alındı).

**Boss ocağı kısıldı.** `BossBrazierMul 1,10 → 0,78`.

**Oda parametreleri (RoomShapes.cs):**
| Oda | Değişiklik |
|---|---|
| Sekizgen | `viewAccent 3,5 → 3,8` · `viewContrast 1,60 → 1,72` · `ambScale 0,92 → 0,97` |
| Galeri | `viewAccent 3,9 → 4,2` · `viewContrast 1,16 → 1,30` |
| Açık Avlu | `viewAccent 3,6 → 4,2` · `viewContrast 1,30` (yeni) |
| Muhafız Avlusu | `lightScale 0,97 → 0,93` · `viewAccent 3,3 → 3,2` · `viewContrast 1,70 → 1,64` · `viewWindow 1,90 → 1,74` |
| Servis Hücresi | `lightScale 0,86 → 0,80` · `ambScale 0,66 → 0,70` |

**Mobil ışık bütçesi.** `mobileBudget = Application.isMobilePlatform` (Editor ve Linux player'da false). Mobilde: meşale sayısı en çok 2 (`Clamp(Round(alan/160), 2, 2)`), şamdan **ışığı hiç eklenmiyor** (`wantCandle = 0`; şamdan gövdesi+halesi yine konuyor, `Light` bileşeni eklenmiyor). Masaüstünde davranış D19 ile aynı (2–4 meşale, 2–4 şamdan). Mobil RP asset zaten Forward+ (`Mobile_Renderer.asset m_RenderingMode: 2`), HDR 1, MSAA 1, RenderScale 0,8, ek ışık gölgesi 0; çok ışıklı odalar Forward+ ile karo başına sınırsız ek ışıkla çalışıyor. POCO X8 Pro'da kare süresi ölçülmedi.

## 2. Ölçüm: Dalga 19 → Dalga 20 (w3s.py, HUD maskeli, 15 oda `_1`)

| Oda | medyan | p90 | d<40 % | >220 % | eşit±15 döşeme % | sıcak−soğuk |
|---|---|---|---|---|---|---|
| bridge_1 | 50.4 → **50.2** | 126 → **126** | 29.1 → 29.4 | 0.12 → 0.13 | 16.6 → 16.8 | +45.3 → **+46.8** |
| court_1 | 51.4 → **50.4** | 111 → **119** | 27.1 → 29.3 | 0.00 → 0.02 | 27.2 → 23.5 | +18.8 → **+22.9** |
| cross_1 | 51.2 → **50.9** | 122 → **123** | 28.1 → 28.4 | 0.01 → 0.03 | 23.6 → 23.2 | +36.5 → **+36.6** |
| gallery_1 | 49.1 → **47.4** | 114 → **115** | 29.8 → 31.6 | 0.09 → 0.10 | 30.4 → 29.2 | +41.3 → **+42.4** |
| longhall_1 | 53.5 → **55.0** | 118 → **124** | 24.1 → 23.5 | 0.22 → 0.26 | 27.2 → 26.3 | +31.0 → **+35.1** |
| lshape_1 | 52.0 → **53.3** | 125 → **128** | 30.4 → 29.9 | 0.18 → 0.20 | 24.5 → 23.3 | +37.5 → **+40.8** |
| nave_1 | 53.9 → **55.0** | 124 → **128** | 24.6 → 24.3 | 0.14 → 0.15 | 25.8 → 24.7 | +19.5 → **+23.8** |
| octagon_1 | 50.7 → **52.7** | 108 → **119** | 33.3 → 33.2 | 0.21 → 0.26 | 23.8 → 21.8 | +34.8 → **+37.6** |
| pillarforest_1 | 52.5 → **52.7** | 123 → **124** | 27.6 → 27.6 | 0.49 → 0.62 | 21.1 → 21.1 | +38.4 → **+39.8** |
| pit_1 | 53.7 → **53.4** | 119 → **120** | 26.5 → 26.9 | 0.21 → 0.23 | 21.1 → 20.6 | +38.2 → **+39.4** |
| service_1 | 50.6 → **48.9** | 136 → **130** | 29.5 → 31.5 | 0.70 → 0.68 | 16.1 → 17.3 | +46.0 → **+39.9** |
| square_1 | 53.0 → **54.2** | 124 → **126** | 24.6 → 24.4 | 0.28 → 0.29 | 26.4 → 26.3 | +31.0 → **+34.2** |
| start_1 | 50.3 → **50.3** | 119 → **121** | 25.6 → 25.7 | 0.28 → 0.28 | 31.7 → 30.3 | +34.2 → **+35.7** |
| terraces_1 | 50.9 → **50.7** | 119 → **120** | 27.7 → 28.0 | 0.27 → 0.29 | 20.1 → 20.2 | +40.8 → **+42.3** |
| warden_1 | 54.7 → **51.8** | 128 → **125** | 28.8 → 30.1 | 0.61 → 0.62 | 17.9 → 18.0 | +48.1 → **+47.3** |

**Özet:** medyan 49,1–54,7 → **47,4–55,0 (15/15 bantta)** · p90 108–136 → **114,7–130,1 (14/15 ≥115; Galeri 114,7 sınırda)** · d<40 %24,1–33,3 → **%23,5–33,2 (1/15 bantta)** · >220 %0,00–0,70 → **%0,02–0,68 (12/15 ≤0,5)** · sıcak−soğuk +18,8…+48,1 → **+22,9…+47,3 (2/15 bantta)**.

## 3. Olan / olmayan

**Olan:**
- **p90 açığı büyük ölçüde kapandı:** D19'da 12/15'ti; Sekizgen 108,0 → **119,2**, Avlu 111,0 → **118,9**, Galeri 113,7 → **114,7** (115 sınırının 0,3 altında; önceki D20d denemesinde 120,0 ölçülmüştü, seed/yerleşim oynaklığı). 14/15 ≥115.
- **Sıcak ışık nötrleşti:** doygunluk düştü (eller S 53,5 → 50,9 · savaş 59,4 → 55,2 · kinds 61,0 → 56,8 · odalar 42–59 → 41–59). `turuncu>60%` (ton 10–50°, S>0,6) ellerde 32 → 30, kinds 44 → 40, savaş 44 → 40. `S>0,9` aşırı doygun piksel ellerde %13,2 → %7,9, kinds %15,0 → %6,2, savaş %10 → %6. Karelerde kemerler/duvarlar artık mandalina değil, sıcak beyaz-amber (`olcum-renk.txt`).
- **Servis** sıcak−soğuk 46,0 → 39,9 ve >220 0,70 → 0,68 (lightScale 0,80 + ambScale 0,70).
- **Boss >220 bir miktar geriledi:** en kötü kare 0,91 → 0,80 (Colossus phase1); 7/14 ≤0,5 (D19 ile aynı sayı). Boss ocağı 0,78 ile kısıldı ama patlayan pikseller ocağın arkasındaki taş sütun ve VFX çekirdekleri; ışık şiddetini daha da kısmak boss p90'ını (Colossus phase1 89,9) bozuyor.
- **Mobil bütçe** kodda: mobilde en çok 2 meşale ışığı, şamdan ışığı yok, yerel kaynaklarda gölge yok.

**Olmayan (dürüstçe):**
- **Işık dağılımı metriği neredeyse hiç değişmedi:** ışık haritası eşit±15% **52,1 → 51,4** (ort), std 16,5 → 16,6, kaynak tepe→2 birim düşüş 0,6 → 0,6, döşeme eşit±15% 23,6 → 22,8. Yani "odanın her tarafı eşit ışık" şikâyeti sayısal olarak açık; sorun yapısal (çok sayıda orta güçlü yerel kaynak + geniş menzil 6,5–10 m). D20a'da menzil kısma denendi (meşale 4,6 m, aksan 7,6 m): p90 düştü (Sekizgen 99,9), d<40 %37'ye çıktı, geri alındı.
- **Koyu<40 hedefi (%19–24):** %23,5–33,2, yalnız Uzun Salon 23,5 bantta; Sekizgen 33,2 · Servis 31,5 · Galeri 31,6 en yüksek. Genel ışığı kısmak medyanı bandın altına itiyor.
- **Sıcak−soğuk farkı iyileşmedi:** +22,9…+47,3 (hedef +15…+30; D19 +18,8…+48,1). Avlu 22,9 ve Nef 23,8 bantta. Yapısal neden: sıcak seçilen piksel payı %21–26 iken soğuk (B−R>25) yalnız %2–3,7 ve o da mavi zemin döşemeleri (Y≈42–46). Işığı nötrleştirmek oranı 2–3 puan oynatıyor; kök neden biyom paletinde soğuk taş/zeminin koyu ve az doygun olması.
- **Boss >220 ≤%0,5:** 7/14 (Warden 3/5, Colossus 0/4, Sovereign 5/5). Reçete sınırı <%1,0 sağlanıyor.
- **POCO X8 Pro'da FPS/kare süresi ölçülmedi** (emülatör yok, cihaz erişimi yok).
- SSAO/renderer/post değişmedi (`olcum-ao.txt`: yerel std 16,2 → 16,2, |∇| p90 28,2 → 28,3).
- Tavan mor-lavanta tonu (malzeme/atlas kaynaklı) bu turda ele alınmadı.

## 4. Test, build ve APK

- EditMode 59/59, PlayMode 52/52.
- Linux release: `unity/Builds/Linux/Hexwrath.x86_64` (bu turda yeniden derlendi).
- Android release APK: `unity/Builds/Android/Hexwrath-D20.apk` — **95.126.247 bayt** (23:14), sha256 `d108e6bab8b19e5903d61620dc0f17598a621b0b28d1a5e4775d751fc00f3293`. IL2CPP, ARM64 (`lib/arm64-v8a`: libil2cpp 24,9 MB + libunity 23,7 MB), `BuildOptions.None`, Development Build kapalı (libunity.so ve globalgamemanagers'da "Development Build" 0), Android Debug sertifikasıyla imzalı, APK Signature Scheme v2 doğrulandı (`apksigner verify`: Verifies), `unzip -t`: hata yok.
  - Disk notu: 48 GB disk 4 denemede doldu (boş alan 1,6 GB → 0,6 → 0,3 → 0,55 → 0,16 GB). IL2CPP link'i `libil2cpp.so` (232,4 MB) tamamlandıktan sonra Unity'nin `libil2cpp.dbg.so` kopyaları (2×232 MB) ve gradle adımı sığmadı. Çözüm: `Phase1SceneBuilder.BuildAndroid` içinde `UserBuildSettings.DebugSymbols.level = None` (gradle.properties'te `unity.debugSymbolLevel=none`, sembol dosyası yazılmadı) ve son gradle `assembleRelease` adımı Unity'nin ürettiği proje üzerinde elle çalıştırıldı (`gradle 9.3.1`, 33 sn, `BUILD SUCCESSFUL`); çıktı `launcher/build/outputs/apk/release/launcher-release.apk` → `Builds/Android/Hexwrath-D20.apk`. Diskte yer açmak için silinenler: `Library/Bee` (1,1 GB, derleme çıktıları), `Library/Bee/Android/Prj/IL2CPP/Il2CppBackup` (250 MB), `Assets/ArtGenerated/Models/_raw` (171 MB, untracked ham model paketleri), `/var/log/journal` (135 MB), `/tmp` eski ajan scratch'i (~196 MB), `Library/PlayerDataCache`, `BurstCache`, `ShaderCache`.
- Kareler 41 PNG, `olcum/` 9 dosya: `olcum-meas6.txt`, `olcum-mhud.txt`, `olcum-renk.txt`, `olcum-ao.txt`, `olcum-isik.txt`, `olcum-isik-d19.txt`, `olcum-isik-karsilastirma.txt`, `olcum-isik-ozet.txt`, `olcum-w3s-odalar.txt`.
