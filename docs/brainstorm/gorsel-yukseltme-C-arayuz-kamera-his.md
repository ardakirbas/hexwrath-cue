# Hexwrath görsel yükseltme — C: Arayüz, kamera, his

Kanıt: `wave32/` ve `wave25/` kareleri, `phase2-visual-review.md` §2.6, `why-ai.md`, aşağıdaki kod satırları. `style-bible.md` v0.1 (çizgi roman yönü) Arda'nın bugünkü "oyma bronz + Metamorphous + Alegreya" tercihiyle çelişir; bu dosya `UiKit`/`UiTheme` dilini esas alır.

## 1. Safe-area ve dokunma hedefleri (mobil)
**Ne:** HUD çentikten kaçar; 44 px duraklat ikonu ~120 canvas px (≈7 mm) oyma taşa döner; 20:9'da sol üst blok sıkışmaz.
**Neden şimdi:** `TouchControls.cs:489-493` mobilde yalnız 44 px ikon; 844×390'da ölçek 0,361 → ~3 mm. `Screen.safeArea` hiç yok; CanvasScaler dört yerde Expand (TouchControls:395-398, MenuScreens:60-63, CraftWheelUi:98-101, HubScreen:137-138). Phase 2 V-07.
**Nasıl:** `BuildUi`'ye tam ekran `SafeRoot`; `Screen.safeArea` → `anchorMin/Max`, resize'da yeniden (game-ui-ux §3); üst-sağ küme buraya taşınır. Narrow'da KOR/ESER HP'nin altına, minimap 300×196.
**Maliyet/risk:** S; kod, varlık yok, FPS etkisi yok.
**Kanıt:** AutoShot'a 20:9 + `-hexsafe <px>`; karede düğme ≥42 fiziksel px.

## 2. Can göstergeleri ailesi
**Ne:** Can kızıl-kor şerit + 0,35 sn geriden gelen kül "hayalet"; düşman barı ince oyma çerçeve, ~2,5 sn hasar sonrası kısa şerit; boss üst-ortada, ad Metamorphous, 3 faz elması.
**Neden şimdi:** `hands_1_idle`'da bar pembe-şeftali (`HudController.cs:198-199` hpShine, `:872` lerp). `combat_*` karelerinde düşman barları düz kırmızı dikdörtgen (`WorldHealthBar.cs:17-18, 30-31`); boss adı dünya-uzayında (:129).
**Nasıl:** hpShine 0,24→0,10; hpFill `#8E1F1A → #C8462F`; hayalet ikinci `Cut(8)` Image, `MoveTowards(..., udt*0,9)`; düşük canda 1,1 Hz nabız. WorldHealthBar: koyu taş + bronz kenar, `lastDamageTime` görünürlüğü; boss barı HUD'a (y≈96), dünya barı kapanır.
**Maliyet/risk:** S/M; prosedürel, varlık yok; başlıkla çakışma.
**Kanıt:** ROI R>G+40, hue 6–10°; bar 3 sn sonra yok; `-hexmode boss`'ta üst-orta bar.

## 3. El taşı ikonları (madalyon dili)
**Ne:** Sağ elde krem "kaşık/keser" yerine kavisli Kör Pala madalyonu; solda "C" artefaktlı damla yerine sade öz mührü; form/mühür rozetleri aynı ailede.
**Neden şimdi:** Phase 2 V-06; `hands_1_idle`'da HUD'ın en büyük iki öğesi bunlar (why-ai.md §6).
**Nasıl:** `Resources/Icons/` 96² kaynak (ekranda ~40 px): tek renk silüet + 2–3 px mürekkep kontur, 24–28 px ızgara; 12 öz + 6 form + 8 mühür aynı kalınlıkta, prosedürel SVG→PNG. Tek vurgu öz rengi.
**Maliyet/risk:** S; ~26 küçük PNG (kendi çizimi); 40 px'te okunmazsa 64 px kontak sayfası.
**Kanıt:** `hands_1_idle` alt-sağ kırpımı önce/sonra + ikon sayfası.

## 4. Savaş HUD'ını sadeleştir
**Ne:** "(E)" yalnız düşman yokken ve ~2 m yaklaşınca; mobilde "(E)" yok, taş düğmesi nabız atar. Minimap: ziyaret=dolu, mevcut=altın çerçeve, gidilebilir=oyuk elmas, tür glifi. Başlık 42→34 px.
**Neden şimdi:** `combat_2_windup`'ta savaş ortasında (E) alt ortada; `HudController.cs:1018-1028` her `LateUpdate` kuruyor. Minimap jenerik "×" (V-17).
**Nasıl:** Koşula canlı düşman sayısı sıfır; metin `isMobilePlatform` dalıyla; `SetPrompt` yalnız değişimde. Minimap dolu/oyuk iki elmas + `RoomIconId` (:283-295); seçim altın kenar + çentikle.
**Maliyet/risk:** S; kod + 2 sprite; düğüm 38 px kalmalı.
**Kanıt:** `combat_*`'ta ipucu yok, `hands_1_idle`'da var; minimap kırpımı.

## 5. Geri bildirim katmanları + erişilebilirlik
**Ne:** Her vuruş tek `Feedback(tier, pos)`'dan: trauma 0,1–0,2 / 0,3–0,5 / 0,7–1,0; hit-stop 0 / 0,04–0,06 / 0,10–0,15 sn. Duraklatmaya "Sarsıntı %", "Flaş azalt".
**Neden şimdi:** Hit-stop sayıları dağınık (`EnemyBody.cs:1078,1551`; `PlayerCombat.Weapon.cs:481`; `SpellProjectile.cs:473,555`); `CameraShake`'te pratikte yalnız `Punch(px)` (`GameFeel.cs:114-124`); ayar yok.
**Nasıl:** Tiers tablosu `GameFeel`'de tek yerde; `CameraShake.Add(trauma)` + mevcut tek-son-tarih hit-stop (:47-55); `Settings.ShakeScale/FlashScale` PlayerPrefs; vinyet/hitmarker/flash bu çarpanla (game-feel workflow 4).
**Maliyet/risk:** S; FPS maliyeti yok; eski sayılar birebir eşlenir.
**Kanıt:** PlayMode: 30 ms arayla iki vuruş → timeScale 1, trauma `1/decay` sn'de 0; duraklatma + `-hexmode parry` kareleri.

## 6. Nişangâh, isabet ve yanki okunabilirliği
**Ne:** İsabet işareti öz renginde 4 çapraz çentik, 60→90 px yay; kritik altın-kalın, öldürmede kısa elmas kırılması. Blokta nişangâh çevresinde yanki penceresini gösteren sönen altın halka.
**Neden şimdi:** Hitmarker nişangâhın aynı sprite'ı, 34→60 px, sabit altın (`HudController.cs:231-232, 905-912`). `ParryWindow = 0,32 sn`, `IsParryWindow` (`PlayerCombat.cs:48,70`), perfect %50 (:524) var ama okunmuyor.
**Nasıl:** `UiKit.HitTickSprite` (4 çentik, 128²); `PulseHitmarker(Color, crit)`; `IsParryWindow` iken `RingSprite` halka `parryWindow/ParryWindow` oranıyla daralır, ≤0,15 sn.
**Maliyet/risk:** S; 2 prosedürel sprite; nişangâh kalabalığı.
**Kanıt:** `combat_4_impact`'te öz renginde çentik; `parry` karesinde halka.

## 7. Ölüm anı ve run sonu
**Ne:** Ölümcül hasarda 0,55 sn yavaş çekim (0,3→0,05), kamera öne eğilip alçalır, vinyet kırmızı-siyaha kapanır; run-end 0,35 sn fade, başlık 1,12→1, istatistik sayacı 60 ms arayla; "ÖLDÜN" kırmızı, "ZAFER" altın.
**Neden şimdi:** `OnPlayerDied → ShowRunEnd` (RunManager.cs:1207-1225) ve `RunEndRoot.SetActive(over)` (`HudController.cs:980-989`): geçiş/sayaç yok, başlık altın (:512). Oyuncu ölümü karesi yok (`wave25/death_*` düşman ölümü).
**Nasıl:** `GameFeel.DeathSlow()` aynı zaman sahibinde; `PlayerController` dip yayı (:296-298) ölü yöne; RunEndRoot'a CanvasGroup + `runEndAge` (unscaled), sayılar `EaseOut`; başlık `victory ? Gold : Red`.
**Maliyet/risk:** M; yavaş çekimde girdiye tampon; pause/hit-stop testi; varlık yok.
**Kanıt:** `-hexmode playerdeath` (t0, +0,25, +0,6, run-end); run-end açıkken timeScale 1.

## 8. Kat geçişi ve boss girişi
**Ne:** Kat geçişi: 0,45 sn taş-rün perdesi (ortadan dışa koyu iris + bronz çizgi), kat kartı ("II. KAT · MAHZEN", soldan çizilen altın çizgi, 1,2 sn). Boss girişi: 0,9 sn kamera, FOV 74→62, bakış kapıdan boss'a, ad sol altta damga, 0,25 sn'de kontrole dönüş.
**Neden şimdi:** `NextFloor` yalnız Floor++, `Sfx.FloorTransition`, `ShowBanner` (RunManager.cs:1146-1157): sert kesme. Boss giriş koreografisi yok; `boss_*` karesinde aniden kadrajda.
**Nasıl:** Perde: HUD canvas'ında tam ekran Image, unscaled ease-in-out; kat kartı sol hizalı `UiKit.Head` + `GradientSprite` çizgi. Boss: `CameraPivot`'a dokunmadan `PlayerController`'da additive `introBlend` (yaw/pitch); bakış sarsıntıdan ayrı (camera-systems), sonda smoothing sıfırlanır; girdi kilitli + tamponlu; ayarda "Sinematik kamera".
**Maliyet/risk:** M; hareket rahatsızlığına ≤1 sn, dokunuşla atlanır, kapatılabilir; 1 prosedürel perde.
**Kanıt:** `boss_intro_0..3` (FOV logu), `floor_wipe_0..2`; FOV 74'e döner, inputLocked false.

## 9. Menüler: önce kare, sonra tek baskın öğe ve hareket
**Ne:** Duraklatma, Çember, Hub, run sonu kareye alınır; tek baskın öğe (başlık sol-alt büyük, seçenekler sağda dikey), seçili satırda altın kenar + çentik oku; açılış 0,18 sn ease-out, basış 0,94 ölçek.
**Neden şimdi:** why-ai.md §1–§10 eski karelere (`unity/Docs/overnight/91–97`) göre; Dalga 32/25'te pause/craft/hub/end karesi **yok**. AutoShot'ta `-hexmode pause|craft|hub|end|start` var (AutoShot.cs:96-157).
**Nasıl:** İlk iş CI'da 5 kare (ek kod gerekmez). Sonra `UiKit.SelectedMark` (3 px altın kenar + 8 px elmas), `TapButtonWidget`'a basış squash'ı; açılış `CanvasGroup.alpha` + `anchoredPosition.x` 24→0 px, unscaled.
**Maliyet/risk:** S (kareler) + M (dil); HubScreen 1249 satır, neyin kaldığı kareyle netleşir. **Bugünkü menü kareyle doğrulanmadı.**
**Kanıt:** 5 ekran karesi + why-ai.md 11 maddesinin tiklenmesi.

## Önerilen 3 dalga (1 = en yüksek etki / en düşük risk)
1. **Kareyi kurtaran HUD:** 1 → 2 → 3 → 4. Kod/prosedürel, tek karede ölçülür; 9'un ilk adımı (5 kare) bedava.
2. **His ve okunurluk:** 5 → 6 → 7.
3. **Sinematik ve menü:** 8 → 9.

**Kareyle doğrulanamayanlar:** #9'un bugünkü menü hali (kare yok); #5–#7'nin his kalitesi tek kareden ölçülemez (test + Arda'nın oynaması gerekir); tüm kareler 1280×720 Linux AutoShot — çentik, gerçek dokunma hissi ve 844×390 yerleşim 20:9'da veya cihazda doğrulanır.
