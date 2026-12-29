# Dalga 17 — düzeltici tur: turuncu-mavi ayrışma, portal parlaması, sol el, HUD ve açık avuç
Önceki tur: Dalga 16 (`c033b93`). Ölçüm dosyaları: `docs/reviews/wave17-visual/olcum/olcum-meas6.txt` (tam kare 160×90: medyan / p90 / koyu), `olcum-mhud.txt` (HUD maskeli: >220, mid40, doygunluk, sıcak/soğuk) ve `olcum-renk.txt` (D16 → D17 doygunluk ve sıcak/soğuk piksel payı). Kareler `docs/reviews/wave17-visual/` altında (15 oda + eller + savaş + kinds + boss).
**LUT durumu:** Syntax'ın LUT revizyonu bu turda da gelmedi; ölçümler Dalga 15'teki LUT v2 ile alındı.

## Ne değişti

1. **Turuncu-mavi ayrışma (madde 1).** Dört ayrı yerden kısıldı:
   - `RoomShapes.cs`: 9 odanın `viewContrast` değeri 1–2 kademe yumuşatıldı (Sütun Ormanı 2,00→1,55 · Çukur 1,74→1,45 · Teraslar 1,98→1,55 · Sekizgen 2,40→1,85 · Muhafız 2,30→1,70 · Uzun Salon 1,20→1,10 · Galeri 1,30→1,16 · Haç 1,25→1,12 · Köprü 1,25→1,12). Sekizgenin vurgu kazancı `viewBoost` 3,30→2,55, `viewWindow` 2,10→1,75, `viewAccent` 2,7→2,9; Çukur `viewWindow` 1,45→1,60; Teraslar 1,90→1,95; Başlangıç `lightScale` 0,88→0,66; Avlu 0,495→0,44.
   - `ArenaVisuals.cs` sıcak vurgu lambaları (`BuildViewWarmLamps`): renk (1, 0,60, 0,32) → **(1, 0,80, 0,62)** (mandalina → sıcak amber-beyaz), şiddet `34+120k+90e` → `20+70k+54k²`, menzil `9+4k+3e` → `8,5+3,5k+2,5k²`. Vurgu (pencere/kemer) rengi `Lerp(key, rune, 0,25–0,30)` → **`Lerp(key, rune, 0,12–0,15)`** (mor-kırmızı rün tonu azaltıldı, sıcak ana renge yaklaştı); vurgu spotu 150→148, `CalSpot` 0,12→0,15.
   - Kemer/tonoz tonu: `GeometryKit.cs`'e `KitMat.Vault = 11` eklendi (`Kit_Vault`); `p3_vault_rib` ve `p3_vault_keystone` artık duvar prop materyali yerine Vault materyalini kullanıyor (vertex renkli, ton `Lerp(white, tone, 0,16)`), `Carved` parlaklığı 1,55→1,22, carved ton karışımı 0,20→0,14. Katedral tavanı zaten nötr soğuk `(0,94, 1,02, 1,09)`.
   - Dolgu ışığı (`theme.fill`) katedralde `#8E92A2` (mavi) → **`#969298`** (hafif soğuk nötr). Ara denemeler: `#9C958C` (sıcak nötr) doygunluğu fazla kıstı (midS 0,34–0,62), `NeutralLut` denemesi Dalga 16'da geri alındığı gibi bu turda da tutulmadı. Kalibrasyon: `CalFill` 1,00→0,93, `CalAmb` 1,20→1,16, `CalExp` −0,20→−0,12, `CalSpot` 0,12→0,15; renk düzenleme doygunluğu `0,80` → `0,84` (boss 0,95).
   - Sonuç (`olcum-renk.txt`, tam kare): mavi piksel payı (B−R>25) 14 odada **%24–31'den %0,3–9,8'e** düştü (bridge %28,3→3,2 · octagon %24,1→5,8 · gallery %24,6→5,6 · warden %29,4→8,6 · cross %31,5→8,6). Sert turuncu (R−B>90) payı sekizgende %16,0→7,1, galeride %17,3→12,1, teraslarda %17,4→10,7. Ortalama doygunluk S 0,55–0,58'den **0,40–0,57**'ye indi (hedef 0,45–0,55; `midS` ölçümü aşağıda).
   - **Açık Avlu istisnası:** `room_court_1` mavi payı %57,6→57,0 (değişmedi) — kadrajın üst yarısı gece göğü ve ay ışığı; bu oda açık gökyüzü temasını kullanıyor, dolgu ışığı oradaki zeminin baskın rengini değiştirmiyor.

2. **Portal/geçiş parlaması (madde 2).** `viewBoost` pencere emisyonunu artık `min(2,60)` ile sınırlı ve `winW` çarpanı 0,84, `winH` 0,88 ile küçültülüyor; pencere genişliği `clamp(duvar·0,52, 5,0–10,5 m)`, yüksekliği `clamp(H·0,49, 3,2–7,0 m)`. `WindowGradTex` üst/alt koyulaşan gradyan `fv·fu·0,78`; pencere kazancı `wg = max(1, mul·0,42)·min(AccentBoostNow, 1,45)·0,94`; hale alfası `0,10·ls·mul·bf·min(AccentBoostNow,1,2)`, hale ölçeği `winW·1,9 × winH·1,8`; rün çemberi nabzı 0,95+0,24 → **0,80+0,18** (+0,05 kıpırtı). Nef ve Sekizgen karelerinde pencere artık düz dikdörtgen değil, kenarlara doğru sönümlenen amber gradyan + geniş hale + zemin havuzu (kare: `room_nave_1.png`, `room_octagon_1.png`).
   - **Dürüst sınır:** Nef'te pencere hâlâ kadrajın merkezinde büyük (≈240×200 px) ve sıcak; kısılması p90'ı doğrudan düşürdüğü için (pencere p90'ı taşıyan kaynak) daha ileri kısılamadı. Bu turda cross p90 110,9→106,3 ve octagon 119,5→109,3 oldu.

3. **Sol el (madde 3).** `HandsModel.cs`: eldiven `(0,32, 0,305, 0,285)` + emission `(0,88, 0,80, 0,72)·0,040`, plaka `(0,20, 0,195, 0,185)`, kol `(0,15, 0,145, 0,135)` (mavi ton gitti, nötr sıcak-gri); boğum çeliği `(0,50, 0,49, 0,46)` metallic 0,55 emission `(0,90, 0,84, 0,76)·0,055`; oluk rengi `(0,022, 0,021, 0,020)`. Geometri: parmak eklemi bantları (`Eklem_<Parmak><j><yüz>` j=2,3), oluklar `gout·0,031` ölçek (0,016, 0,040, 0,022), boğum kubbeleri 0,030. Sol kol konumu `pLOffX/Y/Z` −0,05 / −0,115 / −0,115 (el kadrajda biraz geride/küçük), sol parmak açıklığı `pFingerOpenL` 52.

4. **Açık avuç parmakları (madde 5).** `SpreadHand(chains, deg)` eklendi: beş parmağa yan açılma `{−1,55, −0,95, −0,30, 0,30, 0,95}·deg` (işaret `fingerSign`), `pFingerSpread = 19°`, sol `Clamp01(openL/46)` ile, sağ (silahsızken) 0,8× ile çağrılıyor. `hands_5_left_cast` karesinde parmaklar artık yelpaze gibi ayrık (24° denendi, fazla "yıldız" duruyordu → 19°). `hands_1_idle` yumruğunda da dört parmak ayrı okunuyor (kare: `hands_1_idle.png`, `hands_5_left_cast.png`).

5. **HUD (madde 4).** `HudController.cs`: altın "GİRİŞ" yazısı `BannerText` artık başlığın `-(decY+112)` konumunda (oda etiketinin altına inmiyor); oda satırı `"KAT f · ODA r/n"` biçiminde ve `BronzeLight` renginde (önce `Muted` + küçük puntoydu, koyu kemerin üstünde okunmuyordu). PlayMode testi 182. satır yeni metne göre güncellendi (`BannerVisible` assert'i korunuyor).
   - **Dürüst sınır:** "GİRİŞ" bandı oda karelerinin çekildiği ana kadar sönümleniyor (`UpdateBanner` süreli), bu yüzden 15 oda karesinde görünmüyor; çakışmanın bittiği kare üst bölgesinden doğrulandı ("KÜLLÜ KATEDRAL" / "KAT 1 · ODA 1/7" temiz, üst üste binen ikinci satır yok). Bandın kendisi PlayMode testinde (`BannerVisible`) doğrulanıyor.

6. **Vitray dokuları.** `Resources/Art/Light/vitrail_*.png.meta` (7 dosya) `isReadable` 0→1; pencere gradyanı için okunabilir doku gerekiyordu.

## Ölçüm — odalar (meas6 tam kare; hedef medyan 45–55 · p90 ≥110 · koyu ≤%10)

| Oda | Medyan (D16 → D17) | p90 | %koyu |
|---|---|---|---|
| bridge | 53.0 → 51.0 | 111.3 → 110.7 | 3.4 → 4.0 |
| court | 54.7 → 55.1 | 127.8 → 126.4 | 3.7 → 5.4 |
| cross | 52.9 → 54.7 | 110.9 → **106.3** | 5.2 → 5.6 |
| gallery | 54.0 → 54.3 | 117.8 → 113.4 | 2.2 → 2.4 |
| longhall | 54.1 → 52.1 | 122.2 → 115.0 | 3.7 → 3.9 |
| lshape | 54.9 → 52.2 | 124.7 → 113.9 | 4.8 → 7.3 |
| nave | 53.7 → 53.0 | 113.2 → 116.2 | 4.3 → 5.3 |
| octagon | 52.5 → 51.3 | 119.5 → **109.3** | 5.6 → 6.1 |
| pillarforest | 54.8 → 54.1 | 119.9 → 113.2 | 4.2 → 4.5 |
| pit | 53.5 → 54.8 | 116.3 → 110.9 | 5.0 → 4.3 |
| service | 54.5 → 54.2 | 123.7 → 121.3 | 4.5 → 4.3 |
| square | 53.8 → 53.5 | 114.7 → 112.0 | 5.5 → 5.8 |
| start | 54.3 → 54.5 | 111.0 → 120.5 | 4.4 → 7.6 |
| terraces | 53.5 → 55.1 | 118.0 → 113.6 | 3.4 → 3.4 |
| warden | 49.8 → 51.6 | 113.2 → 111.0 | 5.7 → 4.6 |

- **Medyan 15/15 bantta** (51,0–55,1). **p90 13/15** (110,7–126,4); cross 106,3 ve octagon 109,3 hedefin 0,7–3,7 puan altında (D16'da ikisi 110,9 / 119,5 idi — kontrast ve pencere kazancı yumuşatılınca düştüler). **Koyu ≤%7,6** (hedef ≤%10).
- **HUD maskeli `midS` 0,38–0,62** (hedef 0,45–0,55): longhall 0,53 · service 0,49 · square 0,54 · start 0,48 bantta; court 0,62 (açık avlu, mavi gök), lshape 0,61 ve nave 0,58 (sıcak oda); bridge 0,40 · cross 0,41 · gallery 0,41 · octagon 0,40 · pillarforest 0,43 · pit 0,41 · terraces 0,40 · warden 0,38 bandın altında — yani odalar artık aşırı doygun değil, tersine neredeyse tek ton sıcak-gri. D16'da aynı ölçüm 0,41–0,62 idi; dolguyu nötrleştirmek 7 odayı 0,45'in altına indirdi. Daha yukarı çekmek için mavi dolguyu geri açmak gerekiyor, bu da kullanıcının istediği ayrışmayı geri getirir; bu yüzden bant dışı bırakıldı.
- **>220 (HUD maskeli):** octagon %1,00, warden %0,89, pit %0,52, pillarforest %0,32, terraces %0,14, diğer 10 oda ≤%0,06. Octagon ve warden'ın >220'si pencerenin kendisi (beyaza kaçan çekirdek); Dalga 15'te octagon %0,84, warden %0,90 idi.

## Boss (meas6 medyan / mhud >220)

| Kare | Medyan | p90 | >220 |
|---|---|---|---|
| warden ash_ring | 50.9 | 92.9 | %0,29 |
| warden ash_telegraph | 50.9 | 109.9 | %0,53 |
| warden burn | 50.2 | 85.7 | %0,27 |
| warden phase1 | 49.5 | 92.0 | %0,52 |
| warden phase2 | 49.1 | 88.6 | %0,52 |
| colossus acid_pools | 49.9 | 88.8 | %0,33 |
| colossus core_open | 49.9 | 104.8 | %0,33 |
| colossus phase1 | 53.0 | 96.9 | %0,25 |
| colossus phase2 | 50.1 | 104.6 | %0,46 |
| sovereign clock_hands | 50.0 | 115.0 | %0,04 |
| sovereign frozen | 48.0 | 96.8 | %0,03 |
| sovereign phase1 | 47.6 | 93.0 | %0,02 |
| sovereign phase2 | 47.5 | 89.0 | %0,03 |
| sovereign time_zone | 48.1 | 116.5 | %0,03 |

Medyanlar **47,5–53,0 → 14/14 bantta** (D16: 48,4–54,7; clock_hands 54,7 → **50,0**). >220 hedefi (≤%0,5): **11/14 karede**; Warden'ın üç karesi %0,52–0,53'te (D16: %0,51 sınırdaydı), Colossus phase2 %0,46. Sovereign koyu payı %7,3–7,6 (HUD maskeli %11,1–11,6; D16 sınırdaydı, ışık kısılınca gölge büyüdü).

## Vitrin (kinds), eller, savaş (meas6 medyan/p90 → mhud medyan/p90)

| Kare | Medyan | p90 | mhud medyan / p90 |
|---|---|---|---|
| kinds_1_all | 55.6 | 172.1 | 52.0 / 173.8 |
| kinds_2_all | 55.8 | 171.4 | 52.5 / 173.4 |
| kinds_3_elites | 57.4 | 172.3 | 55.1 / 174.3 |
| kinds_4_lineup | 53.5 | 115.8 | 50.3 / 123.5 |
| kinds_5_mold_chain | 49.1 | 103.1 | 48.8 / 112.1 |
| kinds_6_arbalest_aim | 48.1 | 97.0 | 48.5 / 102.8 |
| hands_1_idle | 50.6 | 119.4 | 50.4 / 127.4 |
| hands_2_tap | 50.6 | 122.1 | 50.4 / 126.7 |
| hands_3_heavy | 51.0 | 124.5 | 50.1 / 127.1 |
| hands_5_left_cast | 51.8 | 129.2 | 50.3 / 130.6 |
| hands_block | 49.8 | 111.2 | 49.5 / 124.3 |
| combat_1_approach | 53.4 | 114.7 | 55.1 / 126.9 |
| combat_2_windup | 52.5 | 111.1 | 52.7 / 124.5 |
| combat_3_cast | 54.4 | 120.7 | 57.1 / 129.7 |
| combat_4_impact | 53.8 | 113.8 | 55.3 / 126.9 |
| combat_5_spear | 55.7 | 126.3 | 57.3 / 134.2 |
| combat_6_after | 55.4 | 126.3 | 57.3 / 134.0 |

Eller medyanı D16 52,4–53,9'dan **49,8–51,8**'e indi (hepsi bantta), tam kare p90 111,2–129,2 (hepsi ≥110). HUD maskeli eller koyu payı %10,9–11,5 (hedef ≤%10, sınırın 1 puan üstü; D16'da da benzerdi). Savaş 6/6 medyan 52,5–55,7, p90 111,1–126,3 — D16'da iki kare (combat_2 108,4, combat_6 108,8) hedefin altındaydı, artık 6/6 geçiyor. kinds_1/2/3 medyanı 55,6–57,4 (vitrin kadrajı, oyun karesi değil), p90 171–174 (vitrin spotu).

## Testler ve build

- EditMode **59/59**, PlayMode **52/52** geçti.
- Linux player yeniden derlendi: `unity/Builds/Linux/Hexwrath.x86_64` (`LINUX_RELEASE_RESULT Succeeded errors=0`, 335.730.816 bayt). Kareler bu derlemeden alındı.

## Açık kalanlar

- **cross p90 106,3 · octagon p90 109,3** (hedef ≥110); kontrast yumuşatmanın bedeli. Octagon'da ayrıca >220 %1,00 (pencere çekirdeği) ve koyu %6,1.
- **midS 0,38–0,62** — 4 oda bantta, 11 oda bandın altında (aşırı nötr), court 0,62 (açık avlu göğü). Doygunluğu 0,45'e çekmek için mavi dolguyu geri açmak gerekiyor; o zaman turuncu-mavi ayrışma geri gelir. Bilinçli tercih: nötr taş.
- **Açık Avlu** hâlâ %57 mavi (gece göğü + ay ışığı); ayrı gökyüzü paleti işi.
- **Warden >220 %0,52–0,53** (hedef ≤%0,5), **Sovereign koyu %11,1–11,6** (hedef ≤%10).
- **"GİRİŞ" bandı** oda karelerinde görünmüyor (süreli sönümleme); çakışma bitti, bant PlayMode testinde doğrulanıyor. Bandın karede yakalanması için AutoShot'ta erken kare alınması gerekir.
- **kinds_1/2/3** medyan 55,6–57,4 ve p90 171–174 (vitrin spotu; D16 ile aynı).
- **Eller:** koyu payı %10,9–11,5; sol el nötr sıcak-gri okunuyor, parmaklar açık avuçta ayrık (19°), yumrukta dört parmak ayrı; boğum çentiği hâlâ yüzeysel (normal/AO yok).
- **LUT revizyonu** (Syntax) hâlâ gelmedi; gelince bu ayarlar bir kez daha çekilmeli.
