# Dalga 3 — HUD dışı arayüz ekranları (C-07, C-08, C-09)

Kapsam: `unity/Assets/Scripts/UI/{UiKit,MenuScreens,HubScreen,CraftWheelUi}.cs` ve `HudController.cs` içinde yalnız ölüm anı, run sonu, kat geçişi ve boss girişi katmanları. Yeni PNG/meta eklenmedi; palet (BgDeep/Panel/Bronze/Gold/Ink) ve Metamorphous + Alegreya korundu. Kareler bulut hattından (unity-shots.yml) alınır; bu notun bulguları kod okumasına dayanır.

## Denetimde bulunan zayıflıklar

- **MenuScreens (başlangıç/duraklatma):** açılışta hareket yoktu (ekran anında beliriyordu), düğmeler yuvarlak-hap dilinde düz renk kutulardı, seçili/odak öğesi yoktu, dokunma alanları görsel düğme boyutuna eşitti (≈48–56 px), kapanışta sert `SetActive(false)` vardı.
- **HudController (C-07/C-08):** ölüm anında yalnız metin beliriyordu — vinyet, karartma, yavaş çekim ve sayı sayacı yoktu; kat geçişi sadece ince bir yazı bandıydı (perde/iris/kart yok); boss girişinde bar anında doluyordu, boss kartı yoktu.
- **HubScreen (ÇEMBER):** açılışta paneller hep birlikte anında geliyordu; seçili dilim ve kuşanılmış satır için işaret yoktu (yalnız renk); satır/dilim dokunma alanları 124 px'in altındaydı; basış geri bildirimi yoktu.
- **CraftWheelUi (büyü çarkı):** paneller ve çipler yuvarlak hap dilindeydi (kesik köşe yoktu), seçili çip/düğüm yalnız renkle ayrışıyordu, `MakeRound/chipSprite/panelSprite` ölü kod kalmıştı, açılış hareketi ve basış geri bildirimi yoktu.

## Yapılan değişiklikler

### UiKit.cs (ortak araçlar)
- `UiKit.Cut/CutRing`: 96×96 9-slice kesik köşe sprite'ı; `UiKit.Panel(...)` kesik köşeli panel; `DiamondFill`; `UiTheme.C/TL/TLT/TopCenterText` yardımcıları.
- `UiKit.SelectedMark`: altın kenar + krem iç çizgi + sönen altın hale + elmas çentikli seçim işareti.
- `UiKit.Reveal` / `UiReveal`: unscaled ease-out giriş (alpha + offset, `Finish()` ile anında tamamlanır).
- `UiKit.Press` / `UiPress`: basışta yaylanarak küçülen dokunma geri bildirimi.
- `UiFactory.MakeText`: 22 pt ve üstü Metamorphous, kalın gövde Alegreya Bold, boyut katsayısı 1.12.

### MenuScreens.cs (başlangıç, duraklatma)
- CanvasGroup fade (açılış 0.12 / kapanış 0.10 sn) + `UiReveal` ile kademeli giriş; kapanışta `Finish()`.
- OYNA/DEVAM ET/Hub/Resume/Craft/Menu satırlarına `SelectedMark` + `UiPress`; `Hit124` yardımcısıyla 124 px raycast alanı (satır aralığı 60, görsel yükseklik 56).
- Nefes alan play glow/ember/sigil (unscaled); Esc/C/Tab kısayolları ve tüm PlayMode adları/metinleri korundu.

### HudController.cs (yalnız C-07/C-08)
- `BuildFxLayers`: DeathVignette, DeathBlack (#090708), FloorBlack (#07060a), FloorIris (DiscFade), FxStage; RunEndScreen'in altında çizilir.
- **Ölüm anı:** `BeginRunEnd(false)` → `GameFeel.ParrySlow(0.55)` yavaş çekim, vinyet 0.34 sn'de 0.46α kırmızıya, karartma 0.10→0.52, run-end paneli 0.40 sn gecikmeyle 0.34 sn fade, başlık 1.12→1 ölçek. Sayılar `PrepareTileCounters/ApplyTileCounts` ile 0'dan hedefe sütun sütun (0.055 sn gecikme, 0.12 sn) sayılır; binlik ayraç korunur.
- **Zafer:** aynı sayaçlar, fade 0.02 / başlık 0.06 sn.
- **Kat geçişi:** `ShowBanner` oda türü etiketiyle çağrıldığında ve kat değiştiğinde `StartFloorTransition`: iris perdesi (320→3200, 0.24 sn), altın çizgi, "KAT GEÇİŞİ / KAT N / Tema" kartı, çizgi dolgusu ve elmas; t≥1.20'de normal banner duyurusu, 1.46'da biter. `ApplySave`/`JumpToRoom` ve "ANAHTAR PARÇASI BURADA" bu geçişi tetiklemez. `CancelFloorTransition` ile run sonu/oda kapanışında iptal.
- **Boss girişi:** `BuildBossBar`'a `bossBarCg` CanvasGroup eklendi; `StartBossIntro` boss kartını (MUHAFIZ + ad + map_boss ikonu, kırmızı dikey şerit) 28 px kaydırarak 0.9 sn gösterir, kapanırken bar `bossBarCg` 0.25 sn'de belirir ve dolgu 0.35 sn'de `EaseOutCubic` ile dolar; `HideBossCard` boss ölünce/bar kapanınca temizler. "… UYANDI" banner'ı yutulur (çift duyuru olmasın).
- `RefreshRunEnd` sonunda sayaç hazırlığı; `LateUpdate` sırası: FxStage → kat geçişi → boss girişi → run-end animasyonu → banner.

### HubScreen.cs (ÇEMBER)
- `RevealHub`: LeftPanel/GoalStrip/slice/forge/rack panelleri ve başlık/GERİ kademeli (0.03–0.26 sn) giriş.
- Dilim: seçili dilimde altın `SliceHalo` (oyulmuş dilimde 0.26, diğerinde 0.15α); dilim taşına `UiPress(0.92)`.
- Satır: önerilen/kuşanılmış satırda `SelectedMark`; 124 × satır yüksekliğinde Hit child + `UiPress(0.92)`; `ApplyPulse` artık `btnStone` ölçekler (UiPress ile çakışmaz).
- Raf: seçili raf kartında `SelectedMark`, `UiPress(0.95)`; GERİ düğmesi 230×124 + `UiPress`.
- o7Hit 120→124. Tüm PlayMode adları (HubRoot, LeftPanel, GoalStrip, SlicePanel, ForgePanel, RackPanel, BackButton, Slice0..11, Loop2Hit, HubNotif, RackStamp, Debug* API'leri) korundu.

### CraftWheelUi.cs (büyü çarkı)
- Ölü `chipSprite/panelSprite/MakeRound` silindi; `Panel()`, top pill, çipler, el kartları, silah kartları, düğmeler kesik köşe (Cut 14/13, 12/11, 9/8, 8/7, 6/5) yüzeylere geçti.
- `RevealCraft`: Brand, LeftPanel, HandBar, ControlPanel kademeli giriş (0.04–0.24 sn).
- Seçim: aktif düğümde altın hale; seçili çipte hale + sağ üstte elmas; aktif el kartında `SelectedMark`; `UiPress` tüm düğüm/çip/kart/düğmelerde.
- Hit alanları: düğüm 80×80, çip 169×50, el kartı, Unequip 124×48, Swap 124×26, Close 130×48. Tüm adlar/API'ler (CraftWheelCanvas order 40, Node_*, Form_*, Seal_*, Hand_*, Tab_*, Open/Close/Toggle/Select*) korundu.

## Korunan PlayMode sözleşmeleri
- HudController: `BannerTextValue`, `FloorLabel` ("KAT n · ODA x/y", harf aralığı 5), `ShowBanner/EnqueueBanner/EmberVignette/PulseHitmarker/SetStage`, `RunEndScreen` adı ve içindeki düğme adları/metinleri, boss bar adları.
- MenuScreens: `PlayButton, ContinueButton, HubButton, ResumeButton, CraftButton, MenuButton, CornerSoundToggle`, metinler (OYNA, DEVAM ET, DURAKLATILDI, BÜYÜ ÇEMBERİ, ANA MENÜYE DÖN, SESSİZ, ESC: devam et…).
- HubScreen ve CraftWheelUi: yukarıda listelenen tüm nesne adları ve Debug/Open/Close/Select API'leri.

## Riskler
1. Ölüm geçişi AutoShot'un 0.90 sn'lik karesine göre sıkıştırıldı (vinyet 0.34, fade 0.40→0.74, sayaç 0.42→0.815). Cihazda kare gecikirse son sütun sayaçta eksik yakalanabilir.
2. Kat geçişi `ShowBanner`'ın oda türü etiketiyle çağrılmasına bağlı; farklı metinle duyuru yapılırsa perde çıkmaz (ApplySave'in "ANAHTAR PARÇASI BURADA" duyurusu bilinçli olarak tetiklemez).
3. Hub satır düğmeleri satır aralığına bağlı: görsel 96×38 / 92×36, Hit 124×satır (62/48) — 124 yükseklik için düzen değişir. Dilim taşları halkada 30° aralıkla (kord ≈98 px) → 80×96 görsel; 124'e çıkamaz.
4. CraftWheelUi çipleri 44/42 yüksek, pitch 50 → Hit 169×50; düğümler 72 → Hit 80 (kord 82.8). 124 px'e ulaşmaz.
5. HubScreen/CraftWheelUi Reveal'leri CanvasGroup ekler; kapatma anında fade yok (anında `SetActive(false)`).
6. `UiReveal` taban pozisyonu Setup anında yakalanır; Hub'da rackFirstOpenT/rackSlideT yalnız raf karolarını, stamp yalnız stampRect'i oynatır (paneller güvenli).

## Bulut karesinde ilk bakılacaklar
- `start_1_menu` / `start_2_nosave`: OYNA ile DEVAM ET arasındaki seçim işareti, nefes alan glow, satır aralığı; kayıt yokken DEVAM ET gizli mi.
- `start_3_played`: geçiş sonrası fade bitti mi, ekran temiz mi.
- `pause_1_menu`: düğme aralıkları, SESSİZ/ESC satırı, seçim işareti; `pause_3_muted`: ses düğmesi durumu.
- `hub`: panel sırası ve girişleri, seçili dilim halesi, önerilen satırda SelectedMark, GERİ 124 px alanı, raf seçimi.
- `end_1_death`: vinyet + karartma yoğunluğu, başlık ölçeği, sayaçların son değerleri (eksik sütun var mı); `end_3_victory`: zafer başlığı ve sayaçlar.
- `craft_1`: kesik köşe paneller, seçili çip halesi + elmas, el kartı SelectedMark, HandBar.
- `boss_1`: boss kartı 0.9 sn'de kapanmış olmalı, bar dolu ve doğru oranda görünmeli.
- `floors`: kat geçişi perdesi yalnız gerçek `NextFloor` duyurusunda çıkmalı; JumpToRoom karesinde çıkmamalı.
