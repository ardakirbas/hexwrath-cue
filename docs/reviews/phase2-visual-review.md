# Hexwrath — Faz 2 Görsel İnceleme

**Neye bakıldı:** En güncel oyun içi kanıt `docs/reviews/wave32/` (32 kare), son tam oda/boss/düşman seti `docs/reviews/wave25/` (97 kare). Commit edilmemiş Dalga 33 işleri (48 büyü gövde dokusu, mesh'ler, yeni yay/iz VFX materyali, `HandsModel` prosedürel katmanı) **oyun içi karesi olmadığı için önizleme ve koddan** değerlendirildi ve "oyun içi doğrulanmadı" diye işaretlendi. Byte'ın D18 ölçümleriyle çelişilmedi; yeni sayılar kendi kaba ROI/maskemle alındı.

---

## 1. Tek sayfa özet — en yüksek etkili 8 öneri

1. **Portal/vitray penceresi düz turuncu bir dikdörtgen gibi görünüyor** ve karenin en parlak noktası. Kaynak doku (`Resources/Art/Light/vitrail_cathedral.png`) mozaik cam + gül pencere taşıyor; ekranda hiçbiri kalmıyor. Additive karışım koyu kayıt çizgilerini siliyor, `WindowGradTex` renkleri %40 ambere çekiyor, quad'ın sivri kemer silueti yok. Başlangıç odasının odak noktası "yapışkan not" gibi duruyor.
2. **Kaburga kemerleri taş değil, düz bej boynuz/dal gibi.** `Kit_Vault` ("nötr taş") olarak tanımlı ama karede derz, oyma, gölge yok; çatal çatal ayrılan organik antler silueti tuğla duvarla çarpışıyor.
3. **Zemindeki rün çemberi merdiven basamaklı, boyanmış gibi.** 256² doku 15 m quad'a geriliyor (~17 texel/m); hazır 512² rün assetleri (`Resources/Art/Env/RuneCircles/`) kodda hiç kullanılmıyor.
4. **Kör Pala'nın bıçağı neredeyse siyah bir siluet, balçak ise patlamış sarı.** Aydınlık odada bıçak "kesik" gibi duruyor; çelik gradyanı, dolgu (fuller) ve kenar ışığı okunmuyor.
5. **Eldeki büyü küresi düz açık mavi bir daire.** Gölge, hale, doku yok; parmakların önüne yapıştırılmış sticker gibi. Yeni su topu dokusu ve hale bunu tek hamlede çözer.
6. **HUD:** can barı pembe-şeftali bir gradyan; yetenek ikonları (düz krem `weapon_korPala.png`, damlada "C" kavisi) düğme yüzeyiyle uyumsuz; sağ üstteki "♪ SES AÇIK / ◈ ÇEMBER / || DURAKLAT" düğmeleri ~40–50 px (telefonda ~3 mm) ve `Screen.safeArea` hiç kullanılmıyor.
7. **Düşmanlar oyuncak gibi:** doygun turuncu/parlak kırmızı-cyan renkler, düz albedo, koyu rim ışığı yok, can barları düz kırmızı dikdörtgen. Grimdark hedefin en uzağındaki varlık grubu.
8. **Işık dengesi:** sahneler sıcak turuncuya yıkanmış, tavanla duvar arasında sert siyah/parlak ayrım var, soğuk dolgu yok. Byte'ın D18 ölçümü (p5 4.75 / hedef 25.2; mid-tone %59.4 / hedef %71) bunu doğruluyor.

---

## 2. Alan alan değerlendirme

### 2.1 Işık ve atmosfer
**Şu an:** `hands_1_idle` ve `combat_*` karelerinde ocak/turuncu ağırlıklı palet, pencereden düşen belirgin ışık huzmesi (güzel), tavanda neredeyse siyah bant, duvarlarda parlak turuncu tuğla. Işık görünür kaynaklardan geliyor ve uzaklaştıkça kararıyor — yön doğru. `ArenaVisuals.cs:64–69` (`CalKey 0.96, CalFill 0.09, CalAmb 0.40, CalSpot 0.42`) dolguyu kasten kısıyor; sonuç: tek sıcak yön ve derin siyahlar.
**Hedefe açık:** (a) D32 için yeni istatistik yok; son tam ölçüm D25'te koyu piksel (<40) ≈ %45–50 (hedef %19–24), orta ton (%40–120) %42.6 (hedef %64–70). (b) Işık yönü tek: soğuk ikinci yön (ay/okulus) yok; Byte'ın "shift" metriği 0.76'ya karşı 1.73. (c) `CalFill 0.09` çok düşük; hafif soğuk dolgu (`CalFill → 0.14`, renk 0.62,0.70,0.85) siyahları açmadan kontrastı korur.
**Kanıt:** `docs/reviews/wave32/hands_1_idle.png`, `combat_2_windup.png`; `ArenaVisuals.cs:64–69, 184`; `wave25-visual.md` D25 tablosu.

### 2.2 Mimari ve çevre modelleri
**Şu an:** Katedral büyük ve katmanlı: iki katlı galeri (`wave25/room_gallery_1.png`), ocaklar, vitray pencereler, sütunlar, asma zincirler. İki büyük biçim sorunu var: (1) **kaburgalar** `GeometryKit.cs:387–408` `CeilingVault` içinde `wb:p3_vault_rib` / `wb:p3_vault_keystone` olarak `Kit_Vault` materyaliyle ekleniyor; karede pürüzsüz, açık bej, çatallı "geyik boynuzu" gibi — taş blok, derz veya oyma yok. (2) **Portal** sivri kemerli bir pencere değil, dikdörtgen bir quad.
**Hedefe açık:** Ziggurat 2'deki taş derinliği ve siluet netliği yok. `Kit_Vault` için bazalt normal + AO + daha koyu ton (duvar tint 1.35 iken vault ~1.0), kaburgayı `arch_pointed_gothic` sivri kemer profiline oturtmak, aralara taş konsol/başlık.
**Ayrıca:** `wave25/room_court_1.png` (avlu) hâlâ greybox: düz turuncu sütun/altar blokları, kırmızı-siyah çizgili varil, dokusuz kutu enkaz.
**Kanıt:** `wave32/hands_1_idle.png`, `wave25/room_nave_1.png`, `room_gallery_1.png`, `room_court_1.png`; `GeometryKit.cs:22, 387–408`; `ArenaVisuals.cs:1711–1714`.

### 2.3 Dokular
**Şu an:** Duvarlar güzel (tuğla + harç, sıcak ışıkta derinlik). Zemin ikiye ayrılmış: mavi-gri slab'lar ince derzli ama merkezde bulanık; kırmızı-kahve poligonal "mozaik" disk ise yakından yumuşak, lekeli, düşük çözünürlüklü. **Yosun** `GeometryKit.cs:369` `wb:p3_tile_floor_moss` ile tam bir döşemeyi değiştiriyor: karede keskin dikdörtgen, parlak sarı-yeşil bir "sticker" gibi (`hands_1_idle`, üst-sağ). **Rün çemberi** `ProceduralTextures.cs:239–287`, 256², bilinear+mip; `ArenaVisuals.cs:541, 587, 1883–1897` quad'ı 15 m'ye açıyor; `glow * 2.2` (`:283`) additive ile birleşince kenarlar tırtıklı turuncu boya gibi.
**Hedefe açık:** Hazır `rune_circle_wheel/binding/fracture.png` (512², RGBA) assetleri var, kod hiç yüklemiyor → doğrudan kullan ya da `RuneCircle`'ı 1024² üret, kenar bandını genişlet (SDF smoothstep), parlaklığı 2.2 → 1.4'e çek ve altına geniş, düşük alfalı hale ekle. Yosun döşemesi 2×2 kümelenmiş ve düşük kontrastlı olmalı ya da kaldırılmalı.

### 2.4 Büyü görselleri (VFX + gövde dokuları) — **oyun içi doğrulanmadı**
**Şu an (oyun içi, D32):** Elde tutulan küre düz disk. Kılıç yayı (`combat_3_cast`, `combat_5_spear`) ekranı kesen düz, doygun mavi bir şerit — eski `FxGlow`. Yeni `SpellFxLibrary.ArcMaterial` (`SpellFxLibrary.cs:179–193`) `ess_<essence>_trail` maskesini `LineRenderer`'a (ArcVfx, `SpellEffects.cs:10–100`, varsayılan Stretch) ve `RingVfx`'e (`GameFeel.cs:254–305`, 48 nokta döngü) bağlıyor. İz maskeleri (256², beyaz RGB + alfa; render edilip kontrol edildi) uzunluk boyunca akış için tasarlanmış: su yatay kesikli bantlar, void içi boş elips, frost kar tanesi — halka etrafına gerilince yanlış okunabilir; su/void/frost için ayrı halka varyantı gerekir. **Oyun içi doğrulanmadı.**
**Gövde dokuları (48 adet, commit'siz):** `spell_bodies_contact.png` zengin ve ayırt edici (su halkaları, taş çatlakları, asit, kan, buz, void, zaman). Sorunlar: `spell_bodies_metrics.txt`'e göre **void** medyan parlaklığı 6.3–7.6 (karanlık odada kaybolur), **bone.orb** 67.3 (düz açık gri); **>220 patlama** acid.orb %5.83, blood.vortex %5.07, fire.spear %3.71, acid.vortex %3.47, blood.spear %3.28, time.vortex %2.99. 64 px'te (`spell_bodies_scale64.png`) taş/ateş/ışık birbirine yaklaşıyor; `bone.chain`/`blood.chain` uzakta okunmaz.
**Mesh'ler (`spell_bodies_mesh_preview.png`):** Void mızrağı yüzgeçli, void girdabı üç kalın halka + iç pençeler + çekirdek dikenleri, taş mızrağı bilezik + kıymıklar, frost girdabı üç halka + buz dikenleri — siluetler belirgin şekilde daha okunur. Ama önizleme düz tek renk; gerçek emissive/PBR davranışı **oyun içi doğrulanmadı**.
**VFX sayfası (`_contact_sheet_spellfx.png`):** 3. satırdaki "impact orb" sprite'ları düz renkli elipsler, 4. satırdaki halkalar düz renkli daireler — sayfanın en zayıf öğeleri; yeni taş/su/kemik burst'leri (kıymık, sıçrama, parça) daha iyi ama doğrulanmadı.

### 2.5 Eller ve Kör Pala viewmodel
**Şu an (D32):** Büyük ilerleme — `compare_d27_d32.png` sağ kolonunda gerçek parmak boğumları, eldiven kıvrımları, sıcak rim var; "mitten" şikâyeti büyük ölçüde kapanmış. Kalanlar: (1) her iki ön kolda mor-mavi **leopar lekesi** deseni (`hands_block.png`, `hands_1_idle.png`); D32 tint'i (0.80, 0.68, 0.58), normal 0.45 (`wave32-hands.md`). (2) **Kör Pala:** gövde neredeyse siyah, sadece ince parlak bir kenar çizgisi; balçak aşırı parlak sarı ve patlamış; çelik gradyanı/dolgu yok, sadece benek gürültüsü. Ağır vuruş ve blokta pala karanlığa gömülüyor (D32 raporu da kabul ediyor: steel 0.46/0.48/0.53, metallic 0.38, smoothness 0.55). (3) Bıçak idle pozda yatay, sol-el büyüsünde dik — iyi.
**Yeni (commit'siz, oyun içi doğrulanmadı):** `HandsModel.cs` (+517 satır, "Dalga 33 prosedürel viewmodel katmanı") parmak kıvrımı (`OpenCurl {58,50,40}`, `FingerStagger {-3,-0.6,1.6,4.2}`, `ThumbOpen`), bilek `castSettle`, `swingSettle`, `blockSpring`, `blockHit`, `PlayBash()`; `ViewmodelRig` swing yönü. Kağıt üzerinde tam doğru yön (sabit poz yerine yaşayan eller); oyun içi kare yok.

### 2.6 HUD ve arayüz
**Şu an:** Sol üst "CAN 100/100" beyaz serif + **pembe-şeftali gradyan can barı** — grimdark palete yabancı. **Minimap** (~240×210 px) gri yuvarlak kare düğümler ve jenerik "×" glifleri; placeholder gibi (`HudController.cs:406`). Sağ üst üç metin düğmesi `TouchControls.cs:493–502` genişlik 150/122/132, yükseklik `40*nf` (`:762`), `Narrow`'da `NK = 1.26` (`UiKit.cs:17–20`) → ~50 px / 1080 ≈ 3 mm; `Screen.safeArea` hiçbir yerde yok, `CanvasScaler` Expand (`TouchControls.cs:394–395`) → çentikli telefonda üst düğmeler çentiğe yapışır. Ses ikonu düz "♪" (`:775–778`). **Sağ alt:** iki büyük düğme (`HandD 228`, `:375`); sol = `sigils/su.png` madalyonu iyi ama parlak mavi damlada koyu "C" kavisi var; sağ = `weapon_korPala.png` düz krem kürek/keser çizimi — D32'nin kavisli bıçağıyla uyuşmuyor. Alt ortada "Taşı almak için AL'a bas **(E)**" (`HudController.cs:1025`) — mobil oyunda PC tuşu.
**Hedefe açık:** can barı kızıl-kor tonu (ör. `#8E1F1A → #C8462F`); yetenek ikonları madalyon dilinde yeniden çizim (kavisli pala, sade damla); ikon düğmeleri ≥ 96 px + `Screen.safeArea`; "(E)" yalnız klavye/gamepad'de; minimap düğümleri rün/oda glifiyle.
**Kanıt:** `wave32/hands_1_idle.png`, `combat_2_windup.png`, `wave25/kinds_4_lineup.png`; `TouchControls.cs:375, 394–395, 493–502, 757–790`; `HudController.cs:406, 1025`.

### 2.7 Düşmanlar ve boss
**Şu an (`kinds_4_lineup.png`, `combat_2_windup.png`):** Çeşitlilik bol ve isimler iyi (Küf Anası, Zincir Yüzbaşısı, Kül Yarasası, Mezar Muhafızı, Kemik Arbaletçisi, Süzülen Kâhin, Mushnub) ama görünüm çizgi film: parlak kırmızı mantar şapkası, bembeyaz kafatası + cyan gözler + altın diş, düz turuncu zırh, mor kristal kılıçlar. Doku az, albedo tek düze; sıcak turuncu arka planda siluet eriyor. Can barları düz doygun kırmızı dikdörtgen. `kinds_4_lineup`'ta adlar turuncu sans yazıyla havada (rünik HUD fontuyla çelişiyor; D32 savaş karelerinde yok).
**Boss'lar (`wave25/boss_*`):** Colossus karesi kırmızı bir yıkamaya ve yeşil sise boğulmuş; Sovereign mor/mavi odada güzel (saat çarkı silueti okunur, duvar aplikleri etkileyici) ama ortada yeşil bir asit havuzu var; Warden koyu. `boss_2_colossus_phase1.png`'deki kırmızı yıkama düz renk tabakası gibi, vinyet gibi kararmıyor.
**Hedefe açık:** ortak koyu zırh paleti + 1 vurgu rengi, soğuk rim ışığı (arka ışıktan), yüzeyde taş/kemik/kumaş normal dokusu, daha küçük ve koyu can barı (ince çerçeve + kızıl), ad yazısını rünik fonta çevirme.

### 2.8 Byte'ın açık kalan maddeleri — güncel durum

| Madde (Byte, D14/D18) | Dalga 32'de durum | Kanıt |
|---|---|---|
| El/ön kol tonu eldivenle aynı, lekesiz | **Kısmen açık.** Eldivenler iyi ama her iki ön kolda mor-mavi leopar lekesi sürüyor. | `wave32/hands_block.png`, `hands_1_idle.png` (kırpım) |
| Pala soğuk bronz / karanlıkta seçilir | **Açık.** Bıçak siyah siluet, balçak patlamış sarı; blok/ağır vuruşta kayboluyor. | `wave32/hands_1_idle.png`, `hands_3_heavy.png`, `wave32-hands.md` |
| Tavan tonu nötr (R−B farkı ≤ 15) | **Kısmen kapalı.** D32 savaş karelerinde tavan neredeyse siyah (medL ≈ 0, R−B farkı ≈ 12–13); başlangıç odası üst bandı kaba ölçüm (48,33,22), fark ≈ 26 (duvar üstü karışıyor). Sert siyah/parlak ayrım sürüyor; Byte'ın kendi ölçümü yenilenmedi. | `wave32/combat_2_windup.png`, `hands_1_idle.png` |
| Kara taşlar (zemin L<8 < %0.3) | **İyileşmiş, ölçülmemiş.** Zemin bandında L<8: D25 `room_nave_1` %28.5 → D32 %5.5–10.9 (kaba, farklı ROI). Ama p5 ≈ 0–3 → hâlâ ezilmiş siyahlar var. D25'te iri kara kayalar vardı, D32 kadrajında yok. | `wave25/room_nave_1.png`, `boss_3_sovereign_phase1.png`; `wave32/combat_*.png` |
| Sovereign/boss bloom (>220 < %0.5) | **Açık görünüyor, D32'de boss karesi yok.** D25 Sovereign karelerinde kaba maskeyle >220 ≈ %0.84–0.91 (Warden %1.17, Colossus %0.62); parlak kaynak duvar aplikleri (beyaz-pembe çekirdek). | `wave25/boss_3_sovereign_*.png` |

---

## 3. Bulgular

| ID | Önem | Sorun | Kanıt | Düzeltme | Efor | Risk |
|---|---|---|---|---|---|---|
| V-01 | P0 | Portal/vitray düz turuncu dikdörtgen; iz yok, en parlak nokta | `wave32/hands_1_idle.png`; `ArenaVisuals.cs:233–296, 1104, 1568–1573` | Sivri kemer alfa maskesi + taş iz geometrisi; additive yerine alfa karışım (`alpha ~0.85`); `WindowGradTex`'teki %40 amber lerp'i kaldır; `accentBaseAlpha` 1.00 → 0.78 | M | Düşük |
| V-02 | P0 | Kaburgalar düz bej antler gibi | `wave32/hands_1_idle.png`; `GeometryKit.cs:22, 387–408`; `ArenaVisuals.cs:1711–1714` | `Kit_Vault`'a bazalt normal+AO, tint'i duvardan koyu (1.0); `wb:p3_vault_rib` yerine sivri kemer profili + konsol başlığı | M | Düşük |
| V-03 | P1 | Rün çemberi tırtıklı, boyalı | `wave32/hands_1_idle.png`; `ProceduralTextures.cs:239–287`; `ArenaVisuals.cs:541, 587, 1883–1897` | `Resources/Art/Env/RuneCircles/rune_circle_wheel.png` (512²) kullan ya da 1024² üret; kenar bandı 0.14 → 0.22 smoothstep; `glow*2.2` → 1.4; altına geniş düşük alfalı hale | S | Düşük |
| V-04 | P1 | Pala bıçağı siyah siluet, balçak patlamış | `wave32/hands_1_idle.png`, `hands_3_heavy.png`; `wave32-hands.md` | `d32_pala_steel` albedo 0.46→0.58, metallic 0.38→0.25, smoothness 0.55→0.62, kenar çizgisine emissive 0.15; `d32_pala_brass` parlaklık ×0.6, koyu bronz | S | Düşük |
| V-05 | P1 | Elde büyü küresi düz disk | `wave32/hands_5_left_cast.png`; `SpellProjectile.cs` (Dalga 33, doğrulanmadı) | `spell_<essence>_orb` dokusunu kameraya dönük quada + additive hale + avuca hafif ışık sıçraması; ölçek 0.06 → 0.085 | S | Düşük |
| V-06 | P1 | Can barı pembe, düğme ikonları uyumsuz | `wave32/hands_1_idle.png`; `HudController.cs:181–186`; `Resources/Icons/weapon_korPala.png` | Bar `#8E1F1A→#C8462F`; ikonları madalyon dilinde yeniden çiz (kavisli pala, sade damla); damlada "C" artefaktını kaldır | S | Düşük |
| V-07 | P1 | Sağ üst düğmeler ~40–50 px, safeArea yok | `TouchControls.cs:493–502, 762`; `UiKit.cs:17–20` | Yükseklik ≥ 96 px (düğme boyutunu Narrow'dan bağımsız sabit tut), `Screen.safeArea` ile üst/yan inset | S | Düşük |
| V-08 | P1 | Düşmanlar oyuncak gibi | `wave25/kinds_4_lineup.png`; `wave32/combat_2_windup.png` | Ortak koyu palet + tek vurgu; soğuk rim ışığı; taş/kemik normal; can barı koyu ince çerçeve + kızıl | L | Orta |
| V-09 | P1 | Işık dengesi: aşırı sıcak, soğuk dolgu yok, derin siyahlar | `ArenaVisuals.cs:64–69`; `wave25-visual.md` | `CalFill 0.09→0.14` (soğuk ton), `CalAmb 0.40→0.44`; oculus/ay spotunu soğuk ikinci yön yap | M | Orta (ölçüm gerekir) |
| V-10 | P1 | Sovereign/boss bloom >220 hedefin üstünde; Colossus kırmızı yıkama | `wave25/boss_3_sovereign_*.png`, `boss_2_colossus_phase1.png`; `ArenaVisuals.cs:1739–1754` | Aplik emissive ×0.8; Sovereign bloom ×0.38 → 0.30, threshold 1.45 → 1.55; Colossus vinyetini kenara doğru kararan gradyana çevir | S | Düşük |
| V-11 | P2 | Yosun döşemeleri parlak dikdörtgen | `wave32/hands_1_idle.png`; `GeometryKit.cs:369` | `p3_tile_floor_moss` kontrastını düşür, 2×2 küme + koyu kenar; ya da kaldır | S | Düşük |
| V-12 | P2 | Ön kol leopar lekeleri | `wave32/hands_block.png`; `wave32-hands.md` | Albedo düşük frekanslı varyasyonu azalt (doku üretici), tint (0.80,0.68,0.58) → (0.72,0.60,0.50) | S | Düşük |
| V-13 | P2 | Void/bone gövde parlaklığı; asit/kan >220 | `spell_bodies_metrics.txt`, `spell_bodies_scale64.png` (doğrulanmadı) | void medLum 6.3–7.6 → 18–24 (taban emissive ekle); bone.orb 67 → 45; acid/blood tepe parlaklığını %25 kıs | S | Düşük |
| V-14 | P2 | Impact orb ve halka sprite'ları düz renk | `_contact_sheet_spellfx.png` | Radial gradyan + gürültü maskesi + kenar yumuşatma | S | Düşük |
| V-15 | P2 | Su/void/frost iz maskeleri halkada yanlış okunabilir | `SpellFxLibrary.cs:179–193`; `GameFeel.cs:254–305` (doğrulanmadı) | Halka için ayrı "ring" maskesi ya da Stretch yerine Tile modu | S | Orta |
| V-16 | P2 | Avlu greybox | `wave25/room_court_1.png` | Düz turuncu bloklara doku + normal; varil çizgilerini kaldır | M | Düşük |
| V-17 | P2 | Mobilde "(E)" ipucu; minimap "×" düğümleri; düşman adları sans | `HudController.cs:406, 1025`; `kinds_4_lineup.png` | Girdi türüne göre ipucu; düğümlere rün/oda glifi; ad yazısı rünik font veya kaldır | S | Düşük |
| V-18 | P2 | Sovereign odasında yeşil asit havuzu | `wave25/boss_3_sovereign_phase1.png` | Biyom temasına bağla (mor zaman havuzu) | S | Düşük |

---

## 4. Daha ne yapabiliriz

- **Işık huzmesine toz zerreleri:** `ArenaVisuals.BuildParticles` zaten `dust_speck` kullanıyor; yoğunluğu huzme içinde 3× artır → katedral havası.
- **Meşale/ocak ışığına hafif titreme:** 0.8–1.1 Hz düşük genlikli `intensity` gürültüsü (kaynak görünür olduğu için ucuz ve etkili).
- **Rün çemberine ikinci "hale" katmanı:** çizgi sabit, altındaki geniş hale 0.15–0.25 alfa ile nefes alır → oyma/ışıma hissi.
- **Yerleştirilmiş kurum/is ve yosun decal'ları:** duvar dibi ve sütun diplerine → katedralin "yaşanmış" hissi.
- **Düşmanlara arka ışıktan soğuk rim:** siluetleri turuncu zeminden ayırır.
- **Vuruşta kısa vinyet darbesi + 1–2 kare hitstop:** `game-feel` tarafı; pala isabetini ağırlaştırır.
- **Biyom başına LUT:** `ArenaVisuals.cs:2016` `colorLookup` altyapısı hazır → sıcak katedral, soğuk mahzen, mor zaman.
- **Vitray penceresinden renkli zemin lekesi:** `vitrail_pool` zaten var, düşük alfa ile pencere önüne.
- **Kör Pala'ya deri kayış/perçin ve boss faz geçişinde kül patlaması:** mevcut dokular yeniden kullanılır.

---

## 5. Sonraki 3 sprint için sıralama

**Sprint 1 — "Kareyi kurtaranlar" (S/M, düşük risk):** V-01 portal, V-02 kaburgalar, V-03 rün çemberi, V-04 pala, V-05 eldeki küre. Beşi de başlangıç odasının ilk izlenimini değiştirir; her biri tek dosya/tek materyal işi.

**Sprint 2 — HUD ve okunurluk:** V-06 can barı + ikonlar, V-07 dokunma hedefi + safeArea, V-17 "(E)"/minimap/ad yazıları, V-10 boss bloom, V-11 yosun. Ardından Dalga 33 işlerinin (rün, yay, gövde) oyun içi kareleri alınıp V-13/V-14/V-15 doğrulanır.

**Sprint 3 — Atmosfer ve düşmanlar:** V-09 ışık dengesi (soğuk dolgu + ikinci yön), V-08 düşman paleti + rim, V-12 ön kol, V-16 avlu, V-18 asit havuzu; yanında titreyen ışık, huzme tozu ve LUT.

**Her sprint sonunda:** Byte'ın D18 ROI'leriyle ölçüm (p5, medyan, %<40, %40–120, >220) tekrarlanmalı; V-09 ve V-10 ancak sayıyla kapanır.
