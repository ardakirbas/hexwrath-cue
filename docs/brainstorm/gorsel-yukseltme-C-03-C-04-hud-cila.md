# C-03 / C-04 · Oyun içi HUD ve dokunmatik kontroller — görsel cila

Dalga 2, C-03 (HUD: başlık + mini harita) ve C-04 (dokunmatik kontroller) alt görevleri. Yalnız sunum değişti: oyun mantığı, dokunma davranışı, hit alanı işlevi ve PlayMode sözleşmeleri aynı kaldı. Commit/push yapılmadı; değişiklikler çalışma ağacında.

## Denetim bulguları (değişiklik öncesi)

1. **HUD "kutu" hissi.** Mini harita düz bir dikdörtgen panel + tek çizgi çerçeveydi; kesik köşe, iç oyma, başlık şeridi ve zemin dokusu yoktu. Üst-orta başlık bloğu (biyom adı + oda adı) düz metin olarak gökyüzüne biniyordu; "KÜLLÜ KATEDRAL" ile "KAT 1 · ODA 1/7" satırı arasında boyut/renk farkı zayıftı.
2. **Mini harita düğümleri okunaksızdı.** Ziyaret edilmiş oda (gri %60), kilitli oda (gri %55) ve açık komşu birbirine çok yakın tonlardaydı; bağlantı çizgileri tek renk bronz %30'du, hangi kapının açık olduğu haritadan okunmuyordu. İkonlar eski `Resources/Icons/room_*.png` setinden geliyordu; ince çizgileri 25–32 px'te kayboluyordu.
3. **Dokunmatik kontroller ağır duruyordu.** Joystick'te iç içe dört dolu halka + güçlü hale (0.35 + 0.20) vardı; el taşlarının halesi 0.35'ti ve taşların içi düz dolguydu. Savunma taşı yazıları ("BLOK / ATILMA") ikonsuz, iki satır düz metindi. Butonlar sağ-alt köşede çok yukarıdaydı.
4. **Sağ üst düğmeler (SES / ÇEMBER / DURAKLAT).** Zeminsiz, çerçevesiz, ikonsuz düz metinlerdi; parlak sahnede kayboluyor, tıklanabilir oldukları okunmuyordu.
5. **Dünya can barı.** 128×16 prosedürel çerçevede oyuk taşa gömük görünmüyordu; barın doluluk oranı için hiçbir referans işareti yoktu.

## Yapılanlar

### Yeni ikon seti — `unity/Assets/Resources/Art/UI/` (12 PNG + 12 .meta)
PIL ile üretildi (4× supersample → LANCZOS, 96×96, beyaz RGB + alfa maskesi; renk kodda tintlenir). Meta'lar mevcut ikon şablonundan benzersiz guid ile: `enableMipMap: 0`, `alphaIsTransparency: 1`, `textureCompression: 0`.

- Harita: `map_combat`, `map_boss`, `map_start`, `map_altar`, `map_deal`, `map_forge`, `map_secret`
- Arayüz: `ui_sound`, `ui_sound_off`, `ui_wheel`, `ui_pause`, `ui_guard`

### `UiTheme.cs`
`VerticalFadeSprite` (dikey sönümlü ışık şeridi), `DiscFadeSprite` (merkezi dolu, kenarı yumuşak sönen disk — taş/knob zeminleri), `SlateSprite` (Perlin dokulu arduvaz), `ArtIcon(name)` (Resources `Art/UI/` → Sprite, sözlük önbellekli; bulunamazsa null → eski ikonlara düşülür).

### `UiKit.cs`
- `GlassPanel(...)`: dumanlı koyu cam panel — BgDeep zemin + yarı saydam cam + ince arduvaz doku + üstten bronz ışık şeridi + içeride ikinci oyma kesim (`CutRing`) + kesilebilir köşeler (asimetrik).
- `ArtIcon(parent, name, cx, cy, size, tint)`: yeni ikon setinden tintli görsel; yoksa eski `Icon`'a, o da yoksa elmasa düşer.

### `HudController.cs` (C-03)
- **Başlık bloğu:** üstte yumuşak koyu şerit (`TitleScrim`, BgDeep %46) — başlık gökyüzüne binmiyor; biyom adı Metamorphous 42, sıcak krem (0.94, 0.90, 0.83) ve altına BgDeep gölge kopyası (2 px sağ-alt) — taş oyma hissi; oda adı satırı 18 pt bronz-açık %86, araya bronz ince ayraç çizgisi + elmas. Hiyerarşi: 42 pt parlak başlık → 18 pt soluk alt satır. `FloorLabel` metin biçimi **aynen** korundu (PlayMode 182).
- **Mini harita paneli:** 300×~208 (dar 252×~172) — eski 300×~262'den kompakt. Dumanlı cam `GlassPanel`, asimetrik kesik köşeler (sol-üst + sağ-alt), iç oyma çerçeve, sağ üst köşe süsü. Üstte "HARİTA" başlık şeridi: kor elması + harf aralıklı Alegreya kalın başlık + sağa sönen bronz çizgi. Altında bir ton koyu "harita oluğu" (`MapWell`, Cut 8) — düğümler net okunuyor. İçerik 336×204 mantıksal uzayı ve yerleşim matematiği değişmedi (`k = (pw − 24) / 336`).
- **Mini harita düğümleri ve hatları (RefreshMinimap):**
  - Bağlantı hatları 2 px ve duruma göre: mevcut odaya bağlı hat bronz-açık %55, iki ucu da ziyaret edilmiş hat bronz %42, kilitli hat bronz %20.
  - Düğümler kesik köşe taş plaka (`Cut 7`): kilitli = soluk koyu taş + %20 gri kenar + soluk glif; ziyaret = koyu taş + %42 bronz kenar + krem glif; açık komşu = koyu taş + %85 bronz-açık kenar + bronz-açık glif; mevcut oda = altın elmas plaka + altın ince halka + altın hale (glif koyu mürekkep).
  - Boss: ember (#ff7a33) ince halka + ember kenarlı koyu taş + ember glif. Özel odalar: koyu ◆ plaka + tür rengi elmas çerçeve + küçük ◆ nokta (tür rengi korunur).
  - Anahtar parçası işareti: altın ◆ + hale + koyu elmas zemin (20/12 px, daha ince).
  - İkonlar `UiTheme.ArtIcon(map_*)` → yoksa eski `GameArt.Icon` (geri uyum). Boyut 25–28 px (önce 32–36), plakalar 34–38 px (önce 40–46): daha kompakt ama glifler kalın olduğu için daha okunur.

### `TouchControls.cs` (C-04)
- **Joystick:** dış halka bronz %34; zemin `DiscFadeSprite` koyu panel %88 (260 px sabit — **hit alanı aynı**); iç oyma halka bronz %26; dört yönde küçük elmas işaretler; knob 114 px bronz halka + 100 px `DiscFade` taş + 70 px bronz-açık hale %32 + 11 px altın merkez nokta. Dolgu ağırlığı ve hale belirgin azaldı.
- **El taşları:** hale 0.35 → 0.26, aura 0.20 → 0.11; konumlar Left (−436, 196), Right (−196, 196) — buton kümesi biraz aşağı ve sağa; isimler 19 pt %88 krem, x kaydırıldı; `GrabRoot` yeni konuma göre (x −196, y 418). `BuildSealStone`: ince bronz halka, koyu `DiscFade` taş, iç oyma halka bronz %22, dış dişler (tick) 2.5×(max 7, d×0.045), üstte ince cam parlaması. `BuildHandButton`: aura 1.20×, silah zemini %74, `DiscFade` taş %82, iç oyma %24, dış ince bronz-açık halka (D×1.06 %38), üstte küçük çentik, form rozeti D×0.30, sigil rozeti 0.92/0.82. Savunma boşta renkler bronz %18 / %9 (çok daha sakin). **`LeftHandButton`/`RightHandButton` altına hiç TMP/Text eklenmedi (PlayMode 147–148); `LeftSigilDisc` sprite'ı ve `Color.white` rengi değişmedi (152–153).**
- **Savunma taşı:** konum (−426, 430); `ui_guard` ikonu 40 px (üstte), altında "BLOK" 17 pt krem %92, en altta "ATILMA" 13 pt bronz-açık %82. Yazı yerine artık ikon + kısa etiket.
- **Sağ üst düğmeler (`BuildIconButton`):** koyu cam plaka (`Panel` #120e16 %72, bronz %42 kenar, kesik köşe 7), solda 21 px ikon (SES → `ui_sound`/`ui_sound_off`, ÇEMBER → `ui_wheel`, DURAKLAT → `ui_pause` 17 px), sağda 17 pt krem %95 etiket. İkon yüklenemezse eski elmasa düşer. `RefreshSoundButton()` eklendi: ses durumu değişince (düğme veya M kısayolu) hem yazı hem ikon güncellenir. Düğme genişlikleri/konumları değişmedi → 124 px duraklat taşı ve C-01 güvenli alan korunur (`safe` üstüne eklenen `CornerScrim` yalnız görsel, raycast yok: 900×520 BgDeep %55, sağ üst köşede).

### `WorldHealthBar.cs` (ölçülü)
`BuildFrameTexture` (128×16) içinde: üst bronz kenar daha parlak (Lerp 0.85 → 0.95); üst kenarda %25 / %50 / %75 çentikleri (bronz → koyu bronz %60); dolgu oyuğunun çevresine 1 px koyu oyma çizgisi (oyuk taşa gömük). Davranış, sabitler, API, `SetRatio`/`Face` aynı.

## Doğrulama

- **Derleme:** tüm `Scripts/` kopyası izole derlendi (Unity Editor Data referansıyla, `dotnet build -v q`) → **0 hata, 0 uyarı**. Not: aynı anda `Gameplay/ArenaBuilder.cs` üzerinde başka bir alt görev çalıştığı için o dosyanın anlık (yarım) hali 5 geçici hata verdi; kendi dosyalarımızı izole doğrulamak için `ArenaBuilder.cs`'in HEAD sürümüyle derlendi. `ArenaBuilder.cs`'e dokunulmadı.
- **PlayMode sözleşmeleri:** `FloorLabel` metni değişmedi (182); el butonlarında TMP/Text yok (147–148); `LeftSigilDisc` sprite adı/rengi aynı (152–153); `MinimapRoot`, `MinimapNodeCount`, `GameObject.Find` adları korundu (186–187).
- **Meta:** 12 yeni `.meta`, benzersiz guid (çakışma 0), mipmap kapalı, alfa şeffaflık açık, sıkıştırma yok.
- **Doğrulanamayanlar:** Kare/parlaklık ölçümü (45–55 medyan, >220 parlak leke yok) ve 20:9 telefon yerleşimi bu ortamda render edilemedi — Unity ARM'da çalışmıyor; kare doğrulaması kullanıcının bulut hattında (GitHub Actions WebGL) yapılmalı. 20:9'da `UiKit.Narrow` yolu (dar mini harita 252 px, başlık şeridi 20 px) kod olarak derleniyor ama görsel olarak ölçülmedi.

## Riskler / notlar

- Yeni ikonlar `Resources/Art/UI/` altında; `Resources/Icons/` klasörüne dokunulmadı. Eski ikonlar yedek olarak duruyor (geri düşüş yolu).
- `ArtIcon` önbelleği statik; Editor'de domain reload kapalıysa oyun içi oturumlar arasında sprite önbelleği kalır — sprite'lar Resources varlığına bağlı olduğu için geçersizleşmez.
- Mini harita paneli 54 px kısaldı; oda adı/kat satırı ve üst başlık yerleşimi değişmedi.
- Görsel kararlar (ikon çizim dili, panel kesimleri, alfa değerleri) kullanıcının "görselde inisiyatif kullan" talimatıyla alındı.
