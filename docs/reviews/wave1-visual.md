# Dalga 1 — ışık, atmosfer ve HUD (kod turu)

**Durum:** uygulandı, Linux player derlendi, kareler alındı ve ölçüldü. PlayMode testleri: 48/48 geçti. Aşağıdaki tablo `30d43f5` (öncesi) → bu tur (sonrası).
**Kareler:** `docs/reviews/wave1/` (combat_1_approach, kinds_4_lineup, boss_1_warden_ash_ring, hands_1_idle, hud_2_hit_spark).

## Ne değişti (özet)

**Işık ve atmosfer**
- **L1 tavan gölgesi:** tavan artık gölge atmıyor; ana yönlü ışık sahaya ulaşıyor (şiddet ×1,5).
- **L3/L5 soğuk–sıcak ayrımı:** ana ışık soğuk mavi-griye çekildi (0,60 / 0,70 / 0,95'e %72), dolgu ışığı mavi-gri 0,9; ortam ışığı mor-gri tonun %30'u; sis yoğunluğu tema değerinin ×0,72'si, rengi #2b2430'a %60 yakın.
- **L4 ocak:** ışık 22 şiddet / 11 m menzil (planda 16/10 yazıyordu; 16/10'da p90 54'te kalıyordu), renk (1 / 0,55 / 0,26), ocak içe 1,6 m; PC'de karşılıklı iki ocak yumuşak gölge atıyor, mobilde gölgesiz. Titreme: ±%12 sinüs + ±%6 Perlin.
- **L2 duvar/zemin:** duvar tint 2,8; zemin parlaklığı 1,55 (sunak adası 0,85).
- **L6 post:** bloom 0,55 / 1,15 / 0,50, vinyet 0,22, kromatik 0,05, pozlama 0,14, kontrast 20, doygunluk 4.
- **L7 mobil:** `Mobile_Renderer` Forward+ (m_RenderingMode 2), gölge mesafesi 28, 2 kademe.
- **F3 parlayan yüzeyler:** boss kemeri _BaseColor (4 / 3,65 / 3,3); rün kuşağı emission ×2,2; sunak rünü ×1,2.
- **F1 Kül Yağmuru:** 3,2 m / 0,9 sn / 14 hasar / 2,4 m iz; uyarı halkasının altında alfa karışımlı #c8531f dolgu (%30) ve yükselen kor kıvılcımları; yanma alanı artık toplamalı değil, alfa karışımlı. Hasar vinyeti (0,54 / 0,12 / 0,08), en çok %30; can %30'un altına inince kendiliğinden beliriyor.
- **F4 hasar sayısı:** 2 px sağ-alt gölge (0,05 / 0,04 / 0,05) eklendi. Tan plaka (#fec67e) Dalga 2'de (A1 kapı paneliyle birlikte).

**HUD**
- **U2:** "SOL EL · BÜYÜ / SAĞ EL · SİLAH" alt satırları kaldırıldı; elde yalnız 20 px ad var.
- **U3:** üst sağ kompakt ikon düğmelere indi: ♪ SES AÇIK · ◆ ÇEMBER · ❚❚ DURAKLAT (masaüstü), mobilde yalnız 44 px duraklat.
- **U4:** hale 0,62 → 0,35 ve 0,34 → 0,20; dış hale ×1,34, iç hale ×1,12; disk #141018 %90; bronzeLight çerçeve + 6 tırnağı; 3 px'lik bekleme yayı eklendi.
- **U5:** ilk 3 koşuda 3 sn "Sağ el: Kör Pala" ipucu, sonraki ipucu 0,5 sn gecikmeli (`Tips.RunCount`, `Tips.FirstRuns`).
- **U6:** oda afişi 30 px, y −108, sönümlü alfa + %5 açılış; başlangıç ve kat geçişi afişi artık kat adı değil oda türünü yazıyor.

**Diğer:** düşman öz ışıma katsayısı 0,45 → 0,35 (`RecolorTable`, `EnemyModelRig`).

## Ölçüm (160×90 BOX, tüm kare)

| Kare | Medyan | p90 | %koyu (<12) | Kırmızı % |
|---|---|---|---|---|
| combat_1_approach | 3,4 → **18,0** | 42,0 → 60,7 | 69,8 → **32,1** | 5,6 → **17,4** |
| kinds_4_lineup | 4,8 → 27,2 | 55,5 → 84,4 | 62,9 → 24,1 | 12,7 → 32,2 |
| boss_1_warden_ash_ring | 31,1 → 35,3 | 68,3 → 69,2 | 16,2 → 4,9 | 73,2 → 62,2 |
| hands_1_idle | 3,5 → 20,7 | 44,3 → 72,2 | 64,9 → 30,1 | 5,7 → 28,3 |
| hud_2_hit_spark | 3,6 → 25,0 | 51,0 → 82,4 | 67,3 → 26,5 | 8,0 → 35,1 |

Dalga 1 hedefi: medyan 14–22, p90 ≥ 95, koyu ≤ %35, kırmızı ≤ %20.
**Tutturan:** combat karesi medyan 18,0 · koyu %32,1 · kırmızı %17,4; bütün karelerde koyu ≤ %32.
**Tutmayan:** p90 61–84 (hedef 95); kinds/hands/hud medyanı 21–27 (bandın 5 puan üstü); boss karesi kırmızı %62.

## Açık kalanlar

1. **p90 neden düşük:** tema dokularının albedosu hâlâ kömür seviyesinde (medyan 32–45 sRGB). Parse'ın yeni albedoları (`af6deb9`, medyan 100) `Resources/Art/Env/Themes/` içine kopyalanıp normal haritası bağlanınca (T1/T2) ışık havuzları yükselecek; o turda pozlama bir kez daha kalibre edilecek (şu an medyan bandın üst sınırında).
2. **Boss karesi kırmızı:** Kül Halkası 6 m'ye genişleyip ekranın çoğunu kaplıyor, bir de ocak ışığı var. Halka genişliği/alfası ve dolgu alfası kısılacak ama telegraf okunur kalacak.
3. **F4 tan plaka** (#fec67e) ve **boss kemeri** A1 ile Dalga 2'de.
4. **Ziggurat hedef dosyası** (`docs/art/ziggurat2-target.md`, 207 satır) geldi: palet satırı (duvar/zemin önerileri) T1/T2 turunda uygulanacak.

## Sıradaki iş (22:30 notu)

1. **T1/T2:** Parse'ın `docs/art/surface-textures/out/themes/<id>_{wall,floor}.png` dosyalarını `Resources/Art/Env/Themes/` üzerine kopyala (12 albedo), `_BumpMap` = `<id>_wall_n | _floor_n`, `_BumpScale` 0,8, duvar smoothness 0,28 / zemin 0,34, metallic 0. Grunge (`grunge_blend.png`) Dalga 2.
2. **Syntax büyü VFX paketi** (`7d145bc`, reçete `docs/vfx/spell-vfx-package.md`): `SpellFxLibrary` öz başına materyaller, flaş 10–12 → 5–9, toplamalı bütçe (§6 sırası).
