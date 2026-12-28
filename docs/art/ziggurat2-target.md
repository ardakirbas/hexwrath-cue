# Hexwrath görsel hedefi: grimdark Ziggurat 2

**Karar:** Milkstone Studios'un Ziggurat 2'sindeki çevre, ışık, atmosfer, modeller, doku, silah ve büyü VFX kalitesi çıta. Palet ve atmosferik ışıklandırma grimdark tona çekilir; fakat parlaklık ve doygunluk Ziggurat 2'ye yakın kalır, grimdark yalnız ton ve palet olarak kullanılır. Düşmanların Ziggurat'taki tasarımı referans alınmaz. Bu belge uygulama değildir. Proje içindeki mevcut `visual-quality-plan.md` (`670bfff`; §0 güncellemesi 28 Aralık 2026) ile birlikte okunur; aşağıda yalnız gerçekten gereken hedef düzeltmesi belirtilir.

## Gözlemin özeti

S05'teki buz-mavi duvar ile sıcak ocak, S12'deki mavi-gri avlu ile sıcak kapı ışıkları ve S22'deki kum rengi salon, tek baskın renk alanının küçük, ayrışan vurgularla okunmasına iyi örnek. İncelenen 22 karenin kare medyanlarının ortancası **60,25/255**, aralığı **30,0–100,4**; p90 değerlerinin ortancası **113,0**; kare başına ortalama HSV doygunluğunun ortancası **0,617**. Ortak `byte_visual_metrics.py` ile 22 karede koyu piksel ortancası **%0,73** (en yüksek %10,1), kare başına doygun renk ortancası **3** (aralık 2–5). Bu değerler plan §0'daki 21 resmî karenin özetiyle (medyan 59,9; p90 112,6; koyu %0,8; 3 renk) aynı banttadır. Kareler seçilmiş tanıtım ve inceleme kareleridir; gerçek oynanış dağılımı veya yapımcı ayarları değildir.

[Resmî Steam mağazası](https://store.steampowered.com/app/1159560/Ziggurat_2/), [SteamDB kare sayfası](https://steamdb.info/app/1159560/screenshots/), [Milkstone resmî oyun sayfası](https://www.milkstonestudios.com/ziggurat-2/). SteamDB sayfası açıldı ancak metin çıkarımında karelerin kendisi görünmüyor; yerel S01–S21 Steam mağazasının CDN asıllarından indirildi, SteamDB'den ayrı kare indirildiği iddia edilmiyor. [Xbox Tavern](https://www.xboxtavern.com/ziggurat-ii-review/) renk canlılığını ve ayrıntıyı övüyor; [Big Boss Battle](https://bigbossbattle.com/ziggurat-2-review/) görselleri iyi bulurken aynı ortamlarla sık karşılaşmayı eleştiriyor. Bu son iki değerlendirme inceleme yazarlarının görüşleridir.

[Juan Fernández — Castle](https://www.artstation.com/artwork/AqJ2yX) ve [Ice Cave](https://animastur.artstation.com/projects/5XJ5Kz) portfolyo sayfaları ilgili ortam projeleri için bağlamdır; görselleri bu erişimde incelenemedi, teknik iddia için kullanılmadı. [Miguel Herrero — Noise blending](https://www.artstation.com/artwork/xYEARX) yazısı ise Ziggurat 2'de ortam varyasyonu için 3B noise ile grunge doku karıştırıldığını açıkça söylüyor; frekans, katsayı ve shader uygulaması belirtilmiyor.

## Ölçüm ve kaynaklar

**Bir kare nasıl ölçüldü:** Her indirilen görsel 1920×1080 asıldan kırpılmadan PIL Lanczos ile 1280×720, JPEG kalite 84'e dönüştürüldü. Ölçüm aynı JPEG'in BOX ile **160×90** küçültülmüş kopyasında, tüm karede yapıldı; HUD, el ve efektler dahil. Bu yöntem `docs/reviews/byte_visual_metrics.py:44–68` ile aynıdır. Renkler sRGB baytlarıdır. Parlaklık `Y' = 0.2126 R + 0.7152 G + 0.0722 B` (0–255; gamma-kodlu luma, fiziksel lineer ışık veya WCAG luminansı değil); medyan ve 90. yüzdelik her pikselin Y' dağılımından. HSV doygunluk, Pillow `RGB→HSV` S kanalının ortalaması / 255. Koyu piksel `Y'<12`; ortak betikteki doygun renk `S>0,5`, `V>0,30` ve 30°'lik hue kovası ≥%0,8. Eski planda 'lum' katsayıları açık yazılmadığı için 3–5 gibi eski sayılarla bire bir denk olduğu varsayılmasın; karşılaştırma için eski ve yeni kareler bu formülle yeniden ölçülsün.

**8 renk:** her kanal 16 değerlik hücreye bölünür (`R//16`, `G//16`, `B//16`), hücreler piksel sayısına göre sıralanır; tabloda hücredeki gerçek RGB'lerin ortalaması hex, parantezde toplam kare yüzdesi. **3 doygun aday:** aynı hücrelerden en az 15/14400 pikseli (%0,104) olan ve temsilci HSV `V≥0,35` hücreleri temsilci S'sine göre sırala; ilk üçü yaz. Dolayısıyla aynı renge yakın tonlar yan yana gelebilir; otomatik hücreler gerçek görsel vurgu veya malzeme olarak etiketlenmemiştir. Özellikle S04/S05/S08 gibi az sayıdaki küçük hücre, büyük kristal/ocak vurgusunu kaçırabilir; aşağıdaki görsel yorumlar ayrıca kare kontrolüne dayanır. Yüzdeler yuvarlatılmıştır.

| Kare | Görülen ortam | Medyan Y′ | p90 Y′ | Ort. HSV S | En sık 8 renk (kare payı) | En doygun 3 aday (kare payı) |
|---|---|---:|---:|---:|---|---|
| [S01](references/ziggurat2/steam_01.jpg) | Mısır esintili sıcak salon | 42.3 | 126.0 | 0.845 | #471607 (14.1%), #572518 (8.0%), #571905 (6.8%), #380C04 (6.4%), #3A1307 (4.2%), #E57703 (3.8%), #290904 (3.4%), #180504 (2.6%) | #F96702 (2.0%), #F95902 (1.2%), #E96A02 (1.2%) |
| [S02](references/ziggurat2/steam_02.jpg) | Taş salon, çatışma | 63.0 | 123.6 | 0.490 | #372925 (4.8%), #271A16 (4.2%), #593836 (4.1%), #38241C (2.7%), #472A27 (2.7%), #361D18 (2.6%), #160B06 (1.9%), #1A130C (1.8%) | #880B04 (0.1%), #C53906 (0.1%), #A82706 (0.2%) |
| [S03](references/ziggurat2/steam_03.jpg) | Yeşil tonlu taş oda, sandık | 64.4 | 113.5 | 0.578 | #264618 (10.1%), #1C3616 (8.4%), #284827 (7.2%), #223C17 (5.0%), #3B6636 (4.4%), #28460B (3.9%), #162B15 (3.5%), #32592A (3.4%) | #757906 (0.1%), #3B7519 (0.2%), #386618 (0.7%) |
| [S04](references/ziggurat2/steam_04.jpg) | Yeşil maden / kristaller | 60.6 | 112.6 | 0.432 | #23193C (4.5%), #3B5748 (3.8%), #384947 (3.6%), #2A2544 (3.0%), #060406 (2.6%), #466857 (2.4%), #364739 (2.4%), #455657 (2.4%) | #744A06 (0.1%), #785409 (0.1%), #775A16 (0.2%) |
| [S05](references/ziggurat2/steam_05.jpg) | Buz mağarası, ocak | 86.0 | 126.0 | 0.343 | #485479 (4.3%), #474868 (4.0%), #565978 (3.3%), #666988 (2.9%), #586588 (2.9%), #3C4568 (2.6%), #485A85 (2.4%), #483637 (2.3%) | #864527 (0.1%), #763D25 (0.2%), #78432A (0.1%) |
| [S06](references/ziggurat2/steam_06.jpg) | Mısır esintili sıcak salon | 84.8 | 127.2 | 0.662 | #784A38 (13.0%), #683826 (6.2%), #84523C (3.7%), #753B28 (3.6%), #77432C (3.3%), #6B4535 (3.2%), #824C39 (2.8%), #845744 (2.7%) | #994304 (0.1%), #953C06 (0.1%), #863B06 (0.3%) |
| [S07](references/ziggurat2/steam_07.jpg) | Mısır esintili su salonu | 58.3 | 85.8 | 0.626 | #174858 (5.8%), #163946 (5.4%), #06262A (4.9%), #071925 (4.4%), #0A3639 (4.1%), #285767 (3.6%), #16454A (3.6%), #185766 (3.5%) | #0C4966 (0.2%), #0E525A (0.1%), #1A5974 (0.3%) |
| [S08](references/ziggurat2/steam_08.jpg) | Taş salon, büyü | 67.9 | 106.3 | 0.466 | #4A2925 (9.4%), #59332B (9.2%), #653B35 (7.9%), #6A4339 (6.3%), #532D27 (5.5%), #5A3734 (5.3%), #764A44 (4.8%), #75473B (4.0%) | #19789A (0.2%), #277A98 (0.1%), #642929 (0.1%) |
| [S09](references/ziggurat2/steam_09.jpg) | Şehir / yeşil kanal | 48.7 | 87.4 | 0.580 | #3A2726 (6.6%), #271A18 (5.3%), #271508 (4.9%), #674B57 (4.5%), #583836 (4.4%), #442B2A (4.2%), #180B04 (4.0%), #17261A (3.0%) | #2C7705 (0.3%), #96CA09 (0.2%), #388406 (0.4%) |
| [S10](references/ziggurat2/steam_10.jpg) | Mor ışıklı taş salon | 65.3 | 108.2 | 0.695 | #573996 (9.2%), #53348C (5.5%), #6A49B7 (2.9%), #4A2A85 (2.2%), #380C66 (2.1%), #080609 (1.8%), #460A69 (1.8%), #481678 (1.7%) | #9809B7 (0.2%), #A809B6 (0.2%), #A50AC9 (0.1%) |
| [S11](references/ziggurat2/steam_11.jpg) | Şehir içi, altın ışık | 53.6 | 98.8 | 0.717 | #070703 (6.9%), #181706 (6.1%), #373816 (5.3%), #29250B (5.1%), #36280B (4.6%), #394419 (3.8%), #474718 (3.1%), #2A3616 (2.9%) | #F6A704 (0.1%), #FCD705 (0.3%), #F9B805 (0.1%) |
| [S12](references/ziggurat2/steam_12.jpg) | Kale avlusu, mavi-gri taş | 49.9 | 92.2 | 0.427 | #273847 (9.7%), #1A2936 (9.6%), #17242A (6.5%), #354957 (4.5%), #0B1619 (4.5%), #131C26 (4.4%), #27343A (4.0%), #242C37 (3.3%) | #665628 (0.1%), #654928 (0.1%), #3B6989 (0.3%) |
| [S13](references/ziggurat2/steam_13.jpg) | Şehir dışı, kızıl sis | 57.6 | 99.3 | 0.730 | #571A16 (7.2%), #85363A (5.3%), #772718 (4.9%), #9C4B54 (4.9%), #481616 (4.5%), #652829 (3.7%), #A4515A (3.3%), #692418 (3.1%) | #F29502 (0.1%), #E27B03 (0.2%), #E88704 (0.5%) |
| [S14](references/ziggurat2/steam_14.jpg) | Şehir içi, sıcak/soğuk ışık | 44.7 | 113.6 | 0.633 | #090403 (7.8%), #281917 (5.3%), #160906 (5.2%), #26150A (4.3%), #47251B (4.1%), #1A130A (4.0%), #361C18 (3.3%), #39231B (2.8%) | #E38D01 (0.2%), #F3A903 (0.2%), #E89803 (0.4%) |
| [S15](references/ziggurat2/steam_15.jpg) | Şehir içi, karanlık | 30.0 | 59.8 | 0.757 | #270B08 (10.4%), #38140C (10.0%), #371A13 (7.8%), #190908 (6.2%), #45170C (6.0%), #291713 (4.8%), #29120D (4.5%), #472417 (4.2%) | #C706B8 (0.1%), #A50797 (0.1%), #85067B (0.1%) |
| [S16](references/ziggurat2/steam_16.jpg) | Mor-mavi taş salon, büyü | 57.5 | 142.3 | 0.649 | #372A97 (8.2%), #33278A (7.2%), #231A6A (7.0%), #2D2485 (6.1%), #4535A7 (5.1%), #2A2379 (4.4%), #281E75 (4.2%), #493AB6 (3.8%) | #1B145B (1.2%), #1E1763 (1.3%), #271F83 (0.2%) |
| [S17](references/ziggurat2/steam_17.jpg) | Şehir dışı, altın ışık | 68.6 | 110.7 | 0.558 | #452C27 (8.5%), #573829 (7.2%), #75575A (6.0%), #4B3429 (4.4%), #5A434A (3.1%), #57371A (3.1%), #5A3B34 (2.9%), #684337 (2.9%) | #662D06 (0.2%), #73350A (0.1%), #68360A (0.5%) |
| [S18](references/ziggurat2/steam_18.jpg) | Kale koridoru, mavi büyü | 57.2 | 111.9 | 0.310 | #272429 (6.4%), #272B37 (6.1%), #2A3646 (5.7%), #353947 (4.2%), #191518 (3.6%), #372926 (3.3%), #37343A (3.2%), #1A1C25 (3.1%) | #76452A (0.1%), #643A2A (0.2%), #66472B (0.3%) |
| [S19](references/ziggurat2/steam_19.jpg) | Yeşil taş oda | 59.9 | 116.3 | 0.588 | #143A19 (15.7%), #17431D (9.1%), #1A4823 (7.9%), #355938 (7.8%), #25482A (5.9%), #0E3514 (3.2%), #2C5434 (3.0%), #0A280C (2.0%) | #01CED2 (0.1%), #01C8C9 (0.3%), #01B9B7 (0.1%) |
| [S20](references/ziggurat2/steam_20.jpg) | Katedral / lav | 64.9 | 151.2 | 0.898 | #583608 (17.2%), #4A2905 (11.4%), #663907 (7.7%), #542B04 (5.9%), #684409 (4.6%), #763905 (2.9%), #764609 (2.7%), #664614 (2.2%) | #E7E402 (0.4%), #E3DB03 (0.3%), #F95804 (0.2%) |
| [S21](references/ziggurat2/steam_21.jpg) | Yeşil taş koridor | 95.2 | 152.8 | 0.608 | #284725 (4.4%), #375728 (4.0%), #354A27 (2.5%), #284819 (2.4%), #2B5426 (1.9%), #386627 (1.8%), #375937 (1.7%), #375719 (1.6%) | #46860C (0.2%), #3A760B (0.2%), #38670C (0.2%) |
| [S22](references/ziggurat2/review_22.jpg) | Mısır esintili kum salonu, HUD | 100.4 | 146.4 | 0.695 | #AA7537 (3.7%), #885805 (3.5%), #B98436 (3.2%), #986605 (2.9%), #996636 (2.8%), #874A39 (2.3%), #B98429 (2.0%), #B47B35 (2.0%) | #BD9201 (0.2%), #FEE602 (0.2%), #D89702 (0.4%) |

### Tek tek görsel kaynakları

Her bağlantı indirilen yerel JPEG dosyasının aslıdır; telif ilgili hak sahiplerinindir. Bu klasörde 22 JPEG, 1280×720, toplam 3.148.026 bayt (~3,0 MiB) bulunur.
- [S01](references/ziggurat2/steam_01.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_3eb396cf1c32cc13554a0f11d0fbaf1e3b2b7e3e.1920x1080.jpg?t=1791995272).
- [S02](references/ziggurat2/steam_02.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_996c90ab629aa816880c956ef350efc2f4c4c3fe.1920x1080.jpg?t=1791995272).
- [S03](references/ziggurat2/steam_03.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_b43ea7969b047da42064d9d4e4738479a747580c.1920x1080.jpg?t=1791995272).
- [S04](references/ziggurat2/steam_04.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_d7ef53f40f5daa5fa552cb9b61a95b61aa898ac9.1920x1080.jpg?t=1791995272).
- [S05](references/ziggurat2/steam_05.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_c945000450b0afad4efe6c97ba2847ca8a6e4db2.1920x1080.jpg?t=1791995272).
- [S06](references/ziggurat2/steam_06.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_4efd245ac204e06b1b8a390e687ecf795b213c82.1920x1080.jpg?t=1791995272).
- [S07](references/ziggurat2/steam_07.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_82cfc6f942f8c3b32eb30330e4e8a40a6aa1bf6c.1920x1080.jpg?t=1791995272).
- [S08](references/ziggurat2/steam_08.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_f52539adbc96ed0566159ad81b36a52f90ed5be6.1920x1080.jpg?t=1791995272).
- [S09](references/ziggurat2/steam_09.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_a841148f7dec1511723da02274df219a81c97eb6.1920x1080.jpg?t=1791995272).
- [S10](references/ziggurat2/steam_10.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_34f45db265314a189267a5c78dc8e3d57fd4fb52.1920x1080.jpg?t=1791995272).
- [S11](references/ziggurat2/steam_11.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_c32adbe80e0d380c02eae195c69ec988301787fc.1920x1080.jpg?t=1791995272).
- [S12](references/ziggurat2/steam_12.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_4923ffa99bc775c6f3f3226a5cb65fc4d7957132.1920x1080.jpg?t=1791995272).
- [S13](references/ziggurat2/steam_13.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_746bf77dca2244e81f4756cad1ce01e5aa3d9f4d.1920x1080.jpg?t=1791995272).
- [S14](references/ziggurat2/steam_14.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_ad5eb1bdeb351cd404c47131d70945c66be45b9c.1920x1080.jpg?t=1791995272).
- [S15](references/ziggurat2/steam_15.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_53c6686835051229c71195ee1b84184d883462de.1920x1080.jpg?t=1791995272).
- [S16](references/ziggurat2/steam_16.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_6a090789aa98b232c71c95514bccc3963ef0fc1b.1920x1080.jpg?t=1791995272).
- [S17](references/ziggurat2/steam_17.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_0de73e282721bbe04555bc2c7edf398472069dc9.1920x1080.jpg?t=1791995272).
- [S18](references/ziggurat2/steam_18.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_5d08986f1d3738efb3c83c3f1b7657367b53847b.1920x1080.jpg?t=1791995272).
- [S19](references/ziggurat2/steam_19.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_95e1bc7bbacf54e86de577c8307e3ba573ab41e3.1920x1080.jpg?t=1791995272).
- [S20](references/ziggurat2/steam_20.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_a88630e018b899281137caa5666202154c0b49b4.1920x1080.jpg?t=1791995272).
- [S21](references/ziggurat2/steam_21.jpg) — [Steam CDN aslı](https://shared.akamai.steamstatic.com/store_item_assets/steam/apps/1159560/ss_48eef27ac67d304d3e70bfd7e1bb97941d11a63c.1920x1080.jpg?t=1791995272).
- [S22](references/ziggurat2/review_22.jpg) — [Big Boss Battle incelemesindeki PNG aslı](https://s3-b3bucket.s3.eu-west-2.amazonaws.com/wp-content/uploads/2022/03/02195600/Ziggurat-2-4.png); [inceleme sayfası](https://bigbossbattle.com/ziggurat-2-review/).

## Ziggurat 2: karelerden görülen görsel dil

**Ortam paleti — gözlenen baskın ve karşıt vurgu:**

| Görsel ortam | Ölçülen baskın örnek | Karedeki görsel vurgu | Kanıt |
|---|---|---|---|
| Kale/koridor | Mavi-gri `#273847` | Sıcak ocak/kapı noktaları, yer yer camgöbeği çember | S12 medyan 49,9, p90 92,2; S18 57,2/111,9 |
| Katedral / lav | Koyu altın-kahve `#583608` | Kor turuncusu ve elde küçük camgöbeği taş; sıcak kaynak alanı geniş, zıt vurgu küçük | S20 64,9/151,2, ort. S 0,898 |
| Mısır esintili taş / kum | Kahve `#784A38`, kum-altın `#AA7537` | S06 merkezde camgöbeği parlama; S22'de mor-mavi yerdeki parçacıklar / turkuaz HUD | S06 84,8/127,2; S22 100,4/146,4 |
| Buz mağarası | Mavi `#485479` | Ortadaki ocakta sıcak turuncu; tablo adayında `#864527` | S05 86,0/126,0, S 0,343 |
| Yeşil maden / taş | Yeşil `#264618` veya `#143A19` | S04'te parlak yeşil kristal ve zeminde mor; S19'da küçük camgöbeği `#01CED2` | S03 64,4/113,5; S04 60,6/112,6; S19 59,9/116,3 |
| Şehir | Kızıl-kahve `#571A16`; sisli kahve `#452C27` | S13 fener `#F29502`; S09 yeşil kanal `#96CA09`; her karede renk tekerleğinde tam tamamlayıcı olması zorunlu değil | S13 57,6/99,3; S09 48,7/87,4; S17 68,6/110,7 |
| Mor büyü sahnesi | Mor `#573996` / mavi-mor `#372A97` | Açık mavi-beyaz efekt çekirdeği; karenin tamamı VFX ile renklenmiş | S10 65,3/108,2; S16 57,5/142,3 |

**Işık:** S05'te ortadaki sıcak ocak, S12'de iki yandaki sıcak kaynak ve S13'te sağ üstteki fener açıkça yerel kaynak gibi okunur. S05 buzunda üstten/yanlardan gelen soğuk genel aydınlık görülür; gerçek yönlü ışık vektörü, ışık sayısı ve gölge haritası kareden kesin belirlenemez. S04'te yeşil hacim ve kristal çevresinde parlama, S13'te uzakta kızıl atmosfer katmanı, S20'de lavın sıcak hâlesi var. S12'de uzaktaki taş detayları tamamen kaybolmuyor; gölgeler karede genel olarak yumuşak geçişli görünüyor, bu gerçek shadow setting kanıtı değil. S05/S20 p90'larının 126,0/151,2 olması, parlak bölgelerin yalnız birkaç beyaz piksel olmadığını gösterir; gerçek HDR/bloom ayarı çıkarılamaz.

**Yüzey ve doku:** S05'te büyük, açılı buz taşları ve ince kırıklar; S12'de blok aralıkları ve taşların ton farkı; S20'de taş döşemelerde geniş yüzey, kenar çizgisi ve yerel kir bir arada. Görsel olarak stilize, boyanmış hissi vardır; elle boyanıp boyanmadığı bu karelerden doğrulanmaz. S05 en sık hücre yalnız %4,3 iken S20'nin ilk hücresi %17,2: malzeme tekrarının tek bir renge indirgenmemesi örneklenir, fakat bu ölçü UV tekrarını ölçmez. Herrero'nun 3B noise + grunge açıklaması doğrulanmış teknik kanıttır; normal map, fiziksel PBR, roughness/metallic haritası **karelerden doğrulanamaz**. Hexwrath için normal/PBR önerisi aşağıda, kaynak oyunun iç yapısı iddiası değildir.

**Eller ve silahlar:** S04 ve S20'de sol alt açık kitap, sağ altta el/taş; S05'te sağda dar, uzun asâ/alet. Her karede sol kitap ve sağ silah birlikte var denemez. 1280×720 S04'te kitabın yaklaşık sınır kutusu x=0–490, y=475–720: kare genişliğinin ~%38'i, yüksekliğinin ~%34'ü; S05 sağdaki asâ+el yaklaşık x=930–1279, y=280–719: ~%27 genişlik, ~%61 yükseklik; kutu alanı dolu piksel alanı değildir. Merkezde aksiyon için boşluk bırakılmış. S05'te uzun siluet, koyu sap, sıcak metal ve yerel ışıma; S04'te kağıt, kenar ve renkli amblem ayrılıyor. Bunlar görsel gözlemdir; bire bir model/animasyon kopyası hedef değildir.

**Büyü VFX:** S08'de ince renkli izler ve açık mavi darbe, S10/S16'da mor-mavi geniş alan ile parlak merkez, S18'de sağda camgöbeği kaynak ve ışın, S17'de altın iz kümeleri görülüyor. S16 p90 142,3 iken medyan 57,5: geniş, parlak bir etki mevcut, ancak bir durağan kare süresini veya vuruş anının animasyonunu kanıtlamaz. Renk tek başına yeterli değildir; şekil, uçuş yönü ve darbe konturu da okunmalıdır. İncelenen görsellerden her element için eksiksiz kodlama veya hasar davranışı çıkarılmaz.

**Arayüz:** S01–S21'de oynanış HUD'ı görünmüyor; S22 bir inceleme karesinde üstte merkez boss çubuğu, sol altta portre/can, ortada üç yetenek simgesi, sağ altta kaynak çubuğu ve sağda üç dikey göstergeyi açıkça gösterir. Kontrollerin metin boyutu ve mobil dokunmatik düzen bu kareden doğrulanamaz. Hexwrath bunu yerleşim yoğunluğu açısından inceler; kendi taş/oyma çerçevesini, runik yazı karakterini ve mobil erişilebilirliğini korur.

## Odalar ve harita

### Resmî kaynak ne doğruluyor?

[Road to Ziggurat 2 – Dungeons](https://www.milkstonestudios.com/2020/10/road-to-ziggurat-2-dungeons/) (Milkstone Studios, 13 Ekim 2020) şunları açıkça söylüyor: zindanların uzunluk ve zorlukları farklıdır ve oyuncu göreve başlamadan hangisini seçeceğine karar verir; her katta anahtarı bulup o katın muhafızını yenmek gerekir; son katta son muhafız yenilir. Oda türleri arasında Sunak (tek Sunak), Dükkân, tuzaklı oda/koridor ve ödüllü, daha zor isteğe bağlı odalar anlatılıyor. Tuzak odaları önceki oyuna göre daha küçük ve genellikle hızlı geçilir. Yazının “Room size” bölümü küçük odaların kullanılabilir alanının artırıldığını, büyük odaların küçültüldüğünü ve boş hissettirmemeleri için ilginç düzenler eklendiğini söylüyor. “Jump pads!” bölümü ise dikeyliği açıkça doğruluyor: kenarlara tutunup yükseğe çıkmak, kapıları farklı yüksekliklere yerleştirebilen yeniden tasarlanmış zindan üretimi ve bazı odalarda zıplama pedleri; düşmanlar da bu pedleri kullanabiliyor.

Gizli oda konusunda geliştirici WaaghMan'ın [Steam tartışmasındaki yanıtı](https://steamcommunity.com/app/1159560/discussions/0/3004423845030564522/) nettir: Ziggurat 2'de gizli oda yoktur; bunların yerine keşifle bulunan anahtarla açılan kilitli odalar vardır. Bağımsız bir rehber olan [PSNProfiles rehberi](https://psnprofiles.com/guide/13855-ziggurat-2-trophy-guide) her çift numaralı katta üç parçalı mavi Master Key ve anahtarla açılan bir bonus oda bulunduğunu, bu odada örs gibi ödüller olabildiğini yazıyor; bu ikinci bilgi resmî yazıda değil, rehberde geçiyor.

Bu kaynaklarla **kat başına 6–12 oda**, “odaların yarısı savaş” veya belirli bir dallanma grafiği doğrulanmıyor. Resmî yazı yalnızca farklı uzunluklar, oda türleri ve ilerleme kuralını veriyor; oyuncuya açık bir harita gösterildiğine dair bir ifade de yok. `docs/gameplay/room-plan.md:446–455` içindeki “harita baştan görünür / 7–15 oda” ifadeleri bu erişimde Ziggurat kanıtıyla doğrulanmadı; Hexwrath tasarım gerekçesi sayılmalı.

### Karelerde oda biçimi, oran ve ölçek sınırı

Kareler 1280×720 tek bakışlı ekran görüntüleridir. Ziggurat 2'nin o karedeki FOV'u, kamera eğimi, göz yüksekliği ve odanın planı bilinmiyor; bu nedenle aşağıdaki piksel oranları **ölçüm**, metre değerleri ise **tasarım tahmini**dir. Hexwrath'in kendi göz yüksekliği 1,66 m, dikey FOV'u 74° (`PlayerController.cs:39,64`) olduğundan kendi karelerimizde kalibrasyon yapılabilir; Ziggurat karesinde yapılamaz.

| Kare | Doğrudan görülen | Piksel ölçüsü / oranı | Metreye çevrilemeyen sınır |
|---|---|---|---|
| [S05](references/ziggurat2/steam_05.jpg) | Yuvarlak/oval izlenimli buz odası; ortada ocak/ritüel kaide, arkasında sivri niş, tavanda zincirler | Merkez niş yaklaşık 91×121 px; genişlik/yükseklik ≈0,75 | Nişin gerçek yüksekliği ve odanın çapı bilinmiyor |
| [S07](references/ziggurat2/steam_07.jpg) | Ön planda su havuzu, sağda kaide üstünde sfenks, arkada taş duvar/kolon | Havuz ve kaide öne çıkıyor; ölçülecek açıklık seçilemedi | Su yüzeyinin derinliği ve oda yüksekliği kestirilemez |
| [S10](references/ziggurat2/steam_10.jpg) | Geniş taş salon; sol ön planda basamaklar, merkezde dikey mor kristal/pilastır, zeminde halka | Basamaklar ve merkez eleman ölçek farkı veriyor; yükseklik değeri okunamıyor | Basamak sayısı/kot farkı ve tavan yüksekliği bilinmiyor |
| [S12](references/ziggurat2/steam_12.jpg) | Avlu; iki yanda yükseltilmiş teras, ortada basamak ve arka kapı, üstte açık gökyüzü | Sol/sağ teras kenarı yaklaşık 302/305 px genişlikte; kenar kalınlığı ~25–32 px; arka kapı ~64×59 px ve kısmen örtülü | Teras yüksekliği, kapı yüksekliği ve avlu boyu güvenilir çıkmaz |
| [S18](references/ziggurat2/steam_18.jpg) | Dar taş koridor; yanlarda yüksek duvar, ortada alçak taş bloklar, sağda mavi ışın | Koridor genişliği ölçülemiyor; bloklar zemin kotunu kırıyor | Gerçek genişlik ve tavan yüksekliği bilinmiyor |
| [S20](references/ziggurat2/steam_20.jpg) | Katedral ölçeğinde salon; merkezde yuvarlak kemer, iki yanda lav kanalı, ortada yükseltilmiş taş geçit, arka ada, yan kapılar | Merkez yuvarlak kemer iç açıklığı ~239×221 px; sol sivri kapı ~79×130 px (≈0,61), arka kapı ~74×87 px (≈0,85) | Kemer/kapı yüksekliği ve lav çukurunun derinliği perspektifsiz çıkarılamaz |
| [S22](references/ziggurat2/review_22.jpg) | Mısır esintili geniş salon; büyük dikey taşıyıcılar, ortada kaide üstünde heykel, sağda/önde HUD | Taşıyıcı örnekleri ~75 ve ~66 px genişlikte; heykel/kaide ~228×181 px | Üstte yürünebilir kat görünmüyor; sütun yüksekliği ve salon boyu ölçülemez |
| [S09](references/ziggurat2/steam_09.jpg) | Şehir dışı kanal; su/yeşil sıvı, taş köprü ve yükseltilmiş yürüyüş yolu, arka planda yapılar | Su seviyesi ile köprü kotu arasında belirgin fark var; sayısal açıklık seçilemedi | Kanal genişliği, su derinliği ve köprü yüksekliği bilinmiyor |

Görsel olarak S12, S20 ve S22 büyük ve yüksek hacimleri; S05, S07 ve S18 daha küçük/kapalı odaları; S10 ve S20 ise kot değişimini gösteriyor. Bu, resmî yazının “küçükleri büyüt, büyükleri küçült, dikeylik ekle” anlatısıyla uyumludur; ancak tek kareden oda sayısı, katman sayısı veya oda planı çıkarılamaz. Tasarım ölçüsü olarak 1,66 m göz yüksekliği alındığında Hexwrath'te 4,2 m kapı ≈2,53× göz yüksekliği, 10–12 m tavan ≈6,0–7,2× göz yüksekliği ve 3,4 m üst galeri ≈2,05× göz yüksekliğidir; bunlar Ziggurat'tan ölçülmüş değil, aşağıdaki Hexwrath önerisinin oranlarıdır.

### Ziggurat haritası ile Hexwrath `room-plan.md` / `FloorMap.cs` karşılaştırması

| Konu | Ziggurat 2'de doğrulanan | Hexwrath mevcut | Karar |
|---|---|---|---|
| Kat hedefi | Her katta anahtarı bul, muhafızı yen, ilerle; sonda son muhafız | Başlangıç → katmanlı savaş odaları → Muhafız; kapılar oda temizlenince açılıyor, anahtar envanteri yok (`FloorMap.cs:174–232`; `ArenaBuilder.cs:414–446`) | Mevcut boss akışı korunur. Ziggurat'ın anahtar + kilitli ödül odası mantığı ileride isteğe bağlı bir yan dal olarak eklenebilir; ilk görsel dalganın şartı değil |
| Oda sayısı | Zindan uzunlukları farklı; sayısal aralık resmî yazıda yok | K1 toplam 7 (başlangıç + 4 savaş + 1 özel + boss); K9 toplam 15; her kat +1 (`FloorMap.cs:79–90,126–138`; `room-plan.md:13–21`) | Korunur. İlk kat 6 savaş dışı oda + 1 Muhafız kuralı sağlanıyor |
| Dallanma | Resmî yazıda grafik/çıkmaz ayrıntısı yok | Katmanlı dallanıp birleşen graf; özel odalar savaş odasının yan dalı; geri dönüş serbest (`FloorMap.cs:174–224,277–323,386–392`) | Korunur; Ziggurat'tan kopyalanmış kesin bir grafik iddiası yok |
| Oda ölçüsü ve biçimi | Küçükler büyütüldü, büyükler küçültüldü, ilginç düzenler eklendi | Tek tip 30×30 m iç alan; 9,5 m duvar; dört sütun ±6,8 m; tip başına ayrı geometri yok (`ArenaBuilder.cs:14–23,150–177`) | Aşağıdaki sekiz biçimli set uygulanır; en dar oda bile mevcut odaya göre ferah tutulur |
| Dikeylik | Kenara tutunma, farklı yükseklikte kapılar, zıplama pedleri; düşmanlar da kullanıyor | Tek zemin kotu; oyuncu kontrolcüsünde zıplama/tırmanma yok (`PlayerController.cs:20–22,159–208`) | Önce rampalı platform/çukur ve iç galeri; farklı kotlu kapılar ancak hareket ve harita kenar kotu eklenince |
| Ödül/özel oda | Sunak, dükkân, isteğe bağlı zorlu oda | Sunak, Ocak, Gizli, Bedel yan dalları; ödüller odada 2–4 pedestal üzerinde (`room-plan.md:488–530`) | Korunur; pedestal yerleşimi oda biçimine göre aşağıda tanımlanır |
| Kilit/anahtar | Gizli oda yok; anahtarla açılan kilitli oda var (geliştirici); çift katlarda 3 parça (rehber) | Yalnız “oda temizlenince açılan” kapı kilidi var; anahtar sistemi yok | Ziggurat kilitli oda fikri K2+ için isteğe bağlı öneri; mevcut `room-plan` kurallarını bozmaz |

### Önerilen oda seti

Ölçüler **iç hacim**tir; duvar kalınlığı dışarıdadır. Bunlar kareden çıkarılmış ölçümler değil, Ziggurat'ın çeşitlilik ve dikeylik dersini mevcut 30×30 m kareden daha ferah tutacak Hexwrath tasarım önerileridir. Tüm odalarda göz yüksekliği 1,66 m, ana kapı boşluğu 3,8×4,2 m kabul edilir; tavan yüksekliği oda tipine göre değişir.

| Oda biçimi | Taban / iç ölçü (öneri) | Yükseklik öğeleri | Çıkacağı katlar | Ziggurat karşılığı / kaynak |
|---|---|---|---|---|
| Dikdörtgen | 38×28 m; orta alan ≈24×18 m | Tavan 10,5 m; iki uzun duvarda 1,0 m derinlikte pilastır; merkezde sütun yok; iki yanda 2 ocak | K1–K3, K7–K9 | S12/S20'deki eksenli salon oranı; resmî yazının büyük odayı boş bırakmama ilkesi |
| Kare | 34×34 m; net orta alan ≈25×25 m | Tavan 11 m; dört köşe ayağı ±12,5 m'de 1,8×1,8 m; mevcut ±6,8 m sütunlar kaldırılır | K1–K4, K7–K9 | Mevcut 30×30 m oda iyileştirilir; S22'deki tekrarlı dikey taşıyıcılar |
| Haç | 40×36 m dış sınır; kollar 14 m geniş; göbek 16×16 m | Tavan göbekte 12 m, kollarda 9 m; dört köşe ayağı; dört yan niş/şapel; merkezde ocak | K2–K5, K8–K9 | S10/S20'deki kemerli ve yüksek göbek; resmî yazının “ilginç düzen” hedefi |
| Sekizgen | Düz kenarlar arası 36 m; çevre yarıçapı ≈19,5 m | Tavan 12 m; 8 ayağın merkeze uzaklığı ≈15,5 m; ayağın kendisi 1,6×1,6 m; çevre nişlerinde 4 ocak | K3–K6, K9 | S05'in yuvarlak izlenimi ve S20'nin kubbeli hacmi; sekizgen plan kareden uzaklaşır |
| L planlı | 38×34 m dış sınır; kuzeydoğu 14×12 m oyuk | Tavan 10,5 m; iç köşede 2,2×2,2 m tek ağır ayak; dış kolu boyunca 2 ocak | K2–K5, K8–K9 | S12/S18'deki görüş kesilmesi; Ziggurat'ın düz olmayan düzen ihtiyacı |
| İki katlı | 40×32 m; zemin alanı ≈1.280 m² | Alt tavan 11 m; doğu ve güney kenarında +3,4 m kotunda 3,2 m geniş üst galeri (taban alanının ≈%35'i); üst tavan 13,5 m; iki 16 m rampa | K4–K6, K10+ | S12'deki yükseltilmiş teraslar, S20'deki üst geçit; resmî yazının tutunma/ped dikeyliği |
| Çukur merkezli | 36×36 m; merkezde 16×16 m çukur | Çukur tabanı −2,0 m; çevrede 4 m geniş yürüyüş yolu; iki 3 m geniş rampa (1:4); çukur riminde 0,9 m alçak taş korkuluk; tavan 11 m | K3–K6, K10+ | S07'deki su havuzu, S20'deki lav kanalları; ilk sürümde ani ölüm çukuru değil |
| Platformlu | 40×34 m; merkez net alanı ≥18×18 m | Tavan 12,5 m; çevrede 6×4×1,2 m, 5×4×2,4 m ve 4×4×3,2 m üç taş platform; toplam yükseltilmiş alan ≤%25; rampalı erişim | K2–K6, K8+ | S20'deki adalar ve S12'deki yan teraslar; dikey hedef ama ilk sürümde zıplama gerektirmez |

**İlk kat ve artan oda sayısı:** K1'de toplam 7 oda vardır: başlangıç + 4 savaş + 1 Sunak + Muhafız. Savaşların dördü 2 Dikdörtgen + 2 Kare olur; böylece ilk kat dikey mekanik istemeden mevcut akışı ve pedestal düzenini korur. K2'de 5 savaş (Dikdörtgen, Kare, Haç, L, Platformlu), K3'te 6 savaş (Dikdörtgen, Kare, Haç, L, Sekizgen, Platformlu), K4'te 7 savaş (Kare, Haç, L, Sekizgen, Platformlu, Çukur, İki katlı) kullanılır. K5'ten sonra savaş sayısı ve iki özel oda kuralı `FloorMap` şablonunu izler; yeni biçim eklemek gerekmez, dağılım tohumla karışır. K1 dışında bir odada en fazla bir yeni biçim ilk kez tanıtılır. Her katın toplamı K1 7, K2 8, K3 9, K4 10, K5 11… K9 15 olarak artmaya devam eder.

**Pedestal kuralı:** Sunak/Ocak/Gizli/Bedel odaları yan dalda kalır; seçenekler panelde değil, odanın ana zemininde yan yana 2–4 taş kaide üzerinde durur (`room-plan.md:488–502`). Kaideler kapı önünü kapatmaz, 2,2 m etkileşim menziline girer; iki katlı, çukur ve platformlu odalarda kaideler giriş kotundaki ana zeminde olur, ulaşılamayan üst galeriye veya çukur tabanına konmaz. Boss ödül kaideleri savaş bittikten sonra ana zeminde açılır. Bu, Ziggurat'ın Sunak/ödül odası fikrinin Hexwrath'ın oda içi kaide diline uyarlanmasıdır; Ziggurat'ta pedestal olduğu iddia edilmiyor.

### Uygulama yerleri

| Karar | Dosya / satır | Uygulama notu |
|---|---|---|
| Oda biçimi seçimi | `unity/Assets/Scripts/Gameplay/FloorMap.cs:11–26,174–232,240–244` | `MapRoom`'a biçim alanı eklenir veya `seed + floor + layer + row` ile deterministik `ShapeOf` üretilir; aynı tohum aynı biçimi vermeli. Türetilirse `ToSave/FromSave` (`:451–503`) şeması değişmez |
| Oda sayısı ve dallar | `FloorMap.cs:79–91,126–138,277–323` | K1 7 oda, K9 15 oda ve özel oda yan dalı korunur; biçim seçimi sayıyı değiştirmez. Kilitli oda sonraya bırakılır |
| Sabit kare geometrisi | `unity/Assets/Scripts/Gameplay/ArenaBuilder.cs:14–23,150–177` | `HalfSize`, `WallHeight`, `PillarPositions` tek sabit olmaktan çıkar; oda başına ölçü, sütun ve tavan profili kullanılır |
| Kapı ve duvar | `ArenaBuilder.cs:45–48,322–335,414–446` | Dört yönün kapı merkezi korunur; L/sekizgen/haçta duvar parçaları ve lento oda biçimine göre üretilir. Üst galeriye harita kapısı bağlanmazsa kapılar zemin kotunda kalır |
| Yükseklik erişimi | `unity/Assets/Scripts/Gameplay/PlayerController.cs:20–22,39,64,159–208` | Şu an zıplama/tırmanma yok; ilk sürümde rampa kullanılır. Farklı kotlu kapı ve zıplama pedi ancak hareket eklenince, kenar kotu harita kaydıyla birlikte gelir |
| Pedestal yerleşimi | `docs/gameplay/room-plan.md:488–530`; `unity/Assets/Scripts/Gameplay/Pedestal.cs:10–31` | Kaide kotu oda ana zemini; yan dal odasında girişe göre yerleşim oda biçimine göre hesaplanır |

## Hexwrath'a uyarlama — grimdark Ziggurat

**Ödünç alınacaklar:** sahne başına bir baskın renk ailesi, ayrışan az sayıda ışık/vurgu, okunur orta ton, hacimli görünüm, büyük–orta–küçük yüzey detayları, el/silah silueti ve formu belirgin VFX. **Değişecekler:** Ziggurat'ın parlaklığı ve doygunluğu büyük ölçüde korunur; grimdark tonu kirli kül/taş, soğuk dolgu ile kontrollü kor ve daha seçilebilir gölgelerle verilir. **Alınmayacaklar:** Ziggurat düşman tasarımları, oranları veya kimliği; mizahi/şakacı ton. Düşman üretimi bu belgenin kapsamı dışında; aşağıdaki kontrast yalnız mevcut düşmanların oynanış okunurluğu için ölçü eşiğidir.

### Ölçülebilir hedefler ve mevcut planla ilişkisi

| Ölçü | İlk geçiş: planla uyum | Nihai grimdark görsel kalite hedefi | Ölçüm / not |
|---|---|---|---|
| Oyun içi medyan Y′ | **14–22**: `visual-quality-plan.md:12` | **45–60** tipik savaş karesi; biyom ve efekt anı ayrı raporlanır | 22 karede medyan 30,0–100,4, ortanca 60,25. Nihai hedef Ziggurat seviyesine yakın; grimdark yalnız ton/palet. Her kare otomatik pozlamayla zorlanmaz. |
| p90 Y′ | **≥95** (`:14`) | **≥110** tipik kare; doygun çekirdek korunurken taş detayı kaybolmayacak | S05 126,0; S12 92,2; S20 151,2; kare ortancası 113,0. Bunlar otomatik render ayarı değil. |
| Y′<12 payı | **≤%35** (`:13`) | **≤%8**, tipik savaş karesi | Tüm kare 160×90; HUD/eller dahil. 22 karede ortanca %0,73. |
| Gövde ↔ zemin | **≥2,0:1** (`:15`) | **≥2,5:1** | 6 m'de gövde ve hemen bitişik zemin ROI'leri; her piksel sRGB'yi lineere çevrilir, ortalama WCAG göreli luminans `L`, oran `(Lmax+0,05)/(Lmin+0,05)`; VFX/HUD ROI dışında. Bu Ziggurat ölçümü değil, Hexwrath erişilebilirlik hedefidir. |
| Doygunluk | İzle | Tipik kare ortalama HSV S **0,55–0,65**; tek kare üst sınırı **0,90** (Ziggurat'ın en yüksek karesi S20 0,898) | Tüm 160×90 kare, piksel S ortalaması; kaynak kare ortancası 0,617. VFX/ateş gibi doygun alanlar bu bandın üstünü kullanabilir, F5 renk bütçesine girer. |
| Çok parlak alan | F3 korunur | Y′>220 payı **<%0,5**, en parlak 10 piksel hariç; L6/F3 birlikte | Tüm 1280×720 karede ölç; 160×90 küçültme parlak uçları yok edebilir. |
| Renk yoğunluğu | F5: **≤2** (Dalga 1) | Bir karede **2–3 dengeli doygun renk ailesi** (Ziggurat ortancası 3) | HSV S≥0,5, V≥0,30; 30° hue diliminde ≥%0,8 toplam piksel olan dilimler; ortak `byte_visual_metrics.py:50–56`. UI dahil. Az sayıdaki farklı öz aynı anda bu bütçeyi paylaşır. |

**Açık plan değişikliği:** `visual-quality-plan.md:8–17` §0 zaten ilk aşama/nihai ayrımını yapıyor: nihai medyan 45–60, p90 ≥110, koyu ≤%8, kontrast ≥2,5:1, 2–3 dengeli doygun renk. Buna karşılık F5 satırı (`:113`) hâlâ kabulü “Karede doygun renk sayısı ≤ 2” diye yazıyor. F5 kabulü **“Dalga 1: ≤2; nihai: 2–3 (30° hue dilimi ≥%0,8, S≥0,5, V≥0,30)”** olarak değiştirilmelidir. Ayrıca §10 ölçüm protokolü (`:148–152`) burada yazılı Y′, HSV ve WCAG yöntemine bağlanmalı; plan dosyası bu görevde değiştirilmedi. L1–L7, T1–T5, M1–M9, V1–V6, A1–A5, F1–F5 ve U1–U10 silinmez; düşman uygulaması ayrıca kapsam dışıdır.

### Altı mevcut biyom için önerilen palet

Bunlar Ziggurat'tan ölçülmüş değerler değil, yukarıdaki görsel ilişkilerden türetilmiş Hexwrath başlangıç **sRGB renk örnekleri**dir. Hâkim = albedo ton ailesi, aksan = küçük alanlı rune/ödül/ışık, sis ve ortam = renk parametreleri; ekrandaki çıktı ve gerçek aydınlık post/exposure ile ayrıca kalibre edilir. Kimlikler `ArenaBuilder.cs:51–59`, `GameArt.cs:29–30`.

| Biyom / kimlik | Hâkim | Aksan | Sis | Ortam ışığı | Referans ilişkisi |
|---|---|---|---|---|---|
| Küllü Katedral `cathedral` | `#706266` kül taşı | `#DF8B49` kor | `#2B2430` | `#6B5C75` | S12 soğuk taş/sıcak nokta + S20 lav |
| Zincirli Mahzen `crypt` | `#6E5759` paslı kül | `#D17A55` kor | `#302426` | `#705960` | S13 kızıl-kahve / sıcak fener |
| Donmuş Çan Kulesi `belltower` | `#596A83` arduvaz buz | `#DD995B` sıcak ocak | `#283648` | `#64758F` | S05 mavi / turuncu; buz rünleri `#6BD6EA` ikincil, F5 bütçesine uy |
| Yüzen Kemik Köprüleri `bonebridges` | `#80766A` soluk taş-kemik | `#B78954` eskitilmiş altın | `#302D3B` | `#746D78` | S12 soğuk mesafe / sıcak nokta; özgün biyom yorumu |
| Asit Kuyusu `acidpit` | `#59644C` zeytin | `#A8D54A` asit yeşili | `#2D3828` | `#65715A` | S03/S19 yeşil taş; sahnede turuncu ocaklar ikinci aile olabilir |
| Zaman Çöküğü `timefracture` | `#635A73` mor-gri | `#C49CDE` soluk mor | `#302A3D` | `#716A84` | S10/S16 morun daha az doygun yorumu |

### 12 öz: görünüm ve parlama başlangıçları

Mevcut öz isimleri ve renk kimlikleri `unity/Assets/Scripts/Magic/SpellDataTables.cs:83–98`'den; burada bir renk **türetilmiş öneri değil, mevcut öz `color` değeridir**, renk kimliğini korur. Aşağıdaki biçimler görsel öneridir; oynanış davranışı değiştirmez. Tek bir ortak form her öz için aynı siluetle kalmaz: şekil/iz dokusu da ayrılır. F3 parlak piksel ve F5 renk ailesi bütçesi bunların hepsinden üstündür.

| Öz | VFX ana renk | Çekirdek/iz ve parlama kuralı |
|---|---|---|
| Işık | `#FFD97D` | İnce altın ışın; küçük krem çekirdek, hale kısa ve dar. |
| Ateş | `#FF6429` | Turuncu çekirdek + kor kırıntıları; etki sonunda dağılır, oda boyası olmaz. |
| Kaya | `#C48F5A` | Opak taş parçaları ve toz; yalnız çatlaklarda küçük ışıma. |
| Yıldırım | `#78D5FF` | Keskin dallı beyaz-mavi ince iz; kısa flaş, kalıcı geniş halo yok. |
| Rüzgar | `#A8F0C6` | Soluk kıvrımlı şeritler; düşük alfa, opak beyaz kütle yok. |
| Su | `#3B9EFF` | Mavi yarı saydam damla / akış; küçük açık kenar, kısa yansıma. |
| Kan | `#D92638` | Koyu kırmızı yoğun damla izi; az ışıma, tam ekran kırmızı örtü yok. |
| Asit | `#8EF02C` | Yeşil damla ve kabarcık kenarı; gövde alfası sınırlı, zemin okunur. |
| Kemik | `#D4CCB8` | Opak fildişi kıymıklar; beyaz emisif patlama yerine mat kırıklar. |
| Boşluk | `#A65EFF` | Koyu iç çekirdek / mor kenar, içe kıvrılan iz; merkez boşluğu korunur. |
| Buz | `#5EF2FF` | Keskin camgöbeği kristal kırıkları; küçük parlak kenarlar. |
| Zaman | `#E6B8FF` | Açık lila kesik halka ve iz kopyaları; zemin saydamlığını korur. |

**Ortak parlama kuralı:** S08/S18'deki gibi çekirdek/iz/çevre ayrımı; sıradan iz için alfa ≤0,60 ve etki alanı zemin detayını örtemeyecek; oyun kamerasında tek etki halosu ≤60 px (`L6`), telegraph ve isabet silueti renk dışında şekille ayrılacak. Rün ≤1,7×, pedestal ≤1,2×, kemer ≤4× (`F3`); bunlar malzeme lineer HDR çarpanlarıdır, çıktı RGB hex değildir. F1/F2/F5'in örtü ve eşzamanlılık sınırları korunur.

### Işık ve doku için ilk kalibrasyon reçetesi

**Işık başlangıçları (Unity/URP sahne değerleri, fiziksel ölçüm iddiası değil):** L1 tavan gölgesi testinden sonra: ana yönlü `ArenaVisuals` teması için şiddet 1,0–1,15 (katedralde mevcut 1,15), renk `#FFDBBD`; soğuk dolgu/rim `Color(0.40,0.48,0.78)` / yaklaşık `#667AC7`, şiddet **0,9** ve `Euler(35,150,0)` (L3); ocak `Color(1,0.55,0.26)` / yaklaşık `#FF8C42`, şiddet **16**, menzil **10**, merkeze 1,6 m, ±%12 titreme (L4). Mobilde ocak gölgeleri kapalı, PC'de en çok karşılıklı iki ocak soft. L5 katedral ortam `Color(0.42,0.36,0.46) ×1,45`, sis `#2B2430`, yoğunluk 0,020–0,026. Katedral dışındaki biyomlarda yukarıdaki tonları kullan; ışık sayısı ve maruziyet performans/çıktı ile doğrulanır. `Color` bileşenleri Unity'de kaydedilen değerlerdir; hex'ler görsel renk hedefidir, sRGB/lineer dönüşümü T3 yardımcısında tek biçimde yapılmalıdır. V1 el ışıkları sahne ışıklarından ayrı render katmanında kalır. S05/S12 ışık dağılımına görsel benzerlik kontrol edilir; S05'in özgün şiddet değerleri bilinmez.

**Doku:** T1'e sadık: 12 duvar + 12 zemin, 1024², sRGB medyan **100±10**, p5 **55**, p95 **185**; T1 satırındaki ortalama 100±10 kabulünü ayrıca koru (medyan ve ortalama ayrı ölçülerdir). Geniş taş/derz silueti → orta ölçekli aşınma/renk farkı → az ince çatlak: testte her 2 m yüzeyde en az 3 ayırt edilir taş/derz tonu, aynı desen tekrar sınırı 1 m mesafeden görünmez. Herrero'nun 3D-noise/grunge yaklaşımından esinlenen **öneri**: dünya uzayında 2 ve 0,5 m dalga boyunda 3D noise ile iki kir maskesini karıştır, maskeyi albedo RGB'ye ±%8–12 ile sınırla; duvar–zemin birleşiminde kesintiyi kontrol et. Bu katsayılar sanatçının verdiği değerler değildir. Normal `_n.png`, Sobel türevi ve Unity yeşil-yukarı; T2 `_BumpScale=0,8`, duvar smoothness 0,28 / zemin 0,34, metallic 0. Görüntü normal/PBR'yi kanıtlamaz; bunlar Hexwrath uygulama tercihidir. T3 renk uzayı dönüşümü zorunlu, mobilde 3D noise'un maliyeti ölçülür; hedef cihazda bütçeyi aşarsa noise'u dokuya pişir.

## Ölçümü yeniden üret

Depo kökünde `python3 -` ile çalıştırın (Pillow ve NumPy gerekir). Çıktıdaki S22 `review_22.jpg` dosyasıdır. Renk hücresi eşit frekanslıysa NumPy sıralaması eşitler arasında farklı sıralama verebilir. Kod, `byte_visual_metrics.py` ile aynı 160×90 BOX ölçeğini ve aynı Y′/HSV tanımını kullanır; yalnız tablodaki 8 renk ve 3 aday için 16 değerlik hücreleri ekler.

```python
from PIL import Image
import numpy as np, colorsys
from pathlib import Path

p = Path('docs/art/references/ziggurat2')
rows = []
for f in sorted(p.glob('steam_*.jpg')) + sorted(p.glob('review_*.jpg')):
    im = Image.open(f).convert('RGB').resize((160, 90), Image.Resampling.BOX)
    x = np.asarray(im, dtype=np.uint8).reshape(-1, 3)
    lum = x.astype(float) @ np.array([.2126, .7152, .0722])
    hsv = np.asarray(im.convert('HSV'), dtype=np.uint8).reshape(-1, 3)
    vals = (x // 16).astype(int)
    ids = vals[:, 0] * 256 + vals[:, 1] * 16 + vals[:, 2]
    counts = np.bincount(ids, minlength=4096)
    summed = np.array([np.bincount(ids, weights=x[:, c], minlength=4096) for c in range(3)])
    bins = []
    for n in np.argsort(counts)[::-1]:
        if not counts[n]:
            continue
        rgb = tuple(np.rint(summed[:, n] / counts[n]).astype(int))
        sat = colorsys.rgb_to_hsv(*(v / 255 for v in rgb))
        bins.append((n, counts[n], rgb, sat))
    top = [('#%02X%02X%02X' % r, c / len(x) * 100) for _, c, r, _ in bins[:8]]
    # En az 15 piksel (%0,104) ve V >= 0,35; temsilci S değerine göre ilk üç.
    candidates = [b for b in bins if b[1] >= 15 and b[3][2] >= .35]
    candidates.sort(key=lambda b: (-b[3][1], -b[1]))
    accents = []
    for n, c, r, hsv_c in candidates:
        accents.append(('#%02X%02X%02X' % r, c / len(x) * 100, hsv_c[0], hsv_c[1]))
        if len(accents) == 3:
            break
    rows.append({'id': f.stem[-2:], 'median': round(float(np.median(lum)), 1), 'p90': round(float(np.percentile(lum, 90)), 1), 'sat': round(float(hsv[:, 1].mean() / 255), 3), 'top': top, 'acc': accents, 'dark_pct': round(float(np.mean(lum < 12) * 100), 1)})

for r in rows:
    print('| S%s | %.1f | %.1f | %.3f | %s | %s |' % (r['id'], r['median'], r['p90'], r['sat'], ', '.join('%s (%.1f%%)' % (c, q) for c, q in r['top']), ', '.join('%s (%.1f%%)' % (c, q) for c, q, _, _ in r['acc']) or '—'))
print('\nÖzet med medyan', np.median([r['median'] for r in rows]), 'aralık', min(r['median'] for r in rows), max(r['median'] for r in rows), 'p90 medyan', np.median([r['p90'] for r in rows]), 'S medyan', np.median([r['sat'] for r in rows]))
```

## İlk 10 iş

Kaynak yolları bu belge yazılırken çalışma ağacında doğrulandı (HEAD `7d145bc`; başka ajanların değişiklikleri dahil). Uygulama başlamadan önce satırlar yeniden kontrol edilir. Bu işler görsel ve oda hedefleridir, düşman tasarımı işi içermez.

| # / plan maddesi | İş | Dayanak kare + ölçü | Dosya / satır | Kabul ölçütü |
|---|---|---|---|---|
| 1 / L1 | Tavan gölge testini çalıştır, ana ışığın erişimini aç. | S12 49,9/92,2; S05 86,0/126,0 | `unity/Assets/Scripts/Gameplay/ArenaBuilder.cs:156–159,502–506`; plan `:38` | Aynı savaş karesinde Y′ medyan ≥12 ve p90 ≥80; önce/sonra kaydı. Nihai kabulde iş 2 hedefi geçerli. |
| 2 / L2,L5 | Biyom albedo, ortam ve sisini grimdark tonda ayrışacak şekilde ayarla. | S12 ilk renk `#273847`; S20 `#583608`, 64,9/151,2 | `unity/Assets/Scripts/Rendering/ArenaVisuals.cs:36–98,726–743`; `ArenaBuilder.cs:519–528` | İlk dalga medyan 14–22, p90 ≥95, koyu ≤%35; nihai medyan 45–60, p90 ≥110, koyu ≤%8, 2–3 doygun renk. |
| 3 / L3,L4 | Soğuk dolgu, sıcak ocak; mobilde ilave ışık gölgesi kapalı. | S05 mavi `#485479` / sıcak `#864527`, 86,0/126,0 | `ArenaBuilder.cs:202–227`; `ArenaVisuals.cs:738–743` | Kaynak yakını sıcak/uzak soğuk ayrımı; 14 m duvar sRGB ≥30; L3/L4 eşikleri korunur. |
| 4 / L6,F3 | Bloom ve emisif bütçesini birlikte kalibre et. | S16 57,5/142,3; S20 64,9/151,2 | `ArenaVisuals.cs:521–535`; `ArenaBuilder.cs:561–576` | Haleler ≤60 px; Y′>220 oranı <%0,5 (en parlak 10 piksel hariç). |
| 5 / T1,T2,T3 | Altı biyomun duvar/zemin dokularını ve normal bağını yenile; 12 tema dokusu çifti planına uy. | S05 ilk hücre %4,3; S20 %17,2; Herrero 3D grunge kaynağı | `docs/art/surface-textures/make_textures.py`; `unity/Assets/Scripts/Rendering/GameArt.cs:41–57`; `ArenaVisuals.cs:539–563` | T1 medyan/ortalama 100±10, p5=55, p95=185; 1024² `_n.png`; T2 malzeme değerleri. |
| 6 / R1,R2 | Oda biçimlerini `FloorMap` tohumuna bağla; K1'de 4 savaş odasını 2 Dikdörtgen + 2 Kare ile kur. | Resmî Dungeons yazısı (oda boyutu/çeşitlilik); S12 terasları, S20 geçidi | `FloorMap.cs:11–26,174–232,240–244`; `ArenaBuilder.cs:14–23,150–177`; `RunManager.cs:311–318` | K1 toplam 7, 6 savaş dışı oda + 1 boss; her kat +1; aynı tohum aynı biçim; en az 2 biçim/kat; tüm kapılar erişilebilir. |
| 7 / R3,R4,T4,A1,A3,A4 | Rampalı bir platformlu ve bir çukur merkezli odayı prototiple; mimariyi ve düz kapı panelini katmanla. | S12 49,9/92,2; S20 64,9/151,2; S07 havuzu; resmî tutunma/ped notu | `ArenaBuilder.cs:150–177,322–345,414–446`; `PlayerController.cs:39,159–208`; `room-plan.md:488–530`; plan `:51,93–96` | İki oda rampayla dolaşılır, merkez ≥18×18 m; pedestal ana zeminde; T4'ten ≥4 klasör görünür; kapıda ≥3 ton/hareket. |
| 8 / V1–V5 | Birinci şahıs elleri, eldiveni ve silahları ayrı ana/rim ile okunur yap; pala ve yedi silueti geliştir. | S04 kitap kutusu ~%38×%34; S05 sağ el/asâ ~%27×%61; S05 86,0/126,0 | `HandsModel.cs:66–79,112,218–283`; `ViewmodelRig.cs:58–92,200–227,278`; plan `:40,80–84` | Sol el ≥(110,86,68), pala ≥(120,95,70); boğum farkı ≥%25; 7 siluet; mobil render yolu ve FPS geçer. |
| 9 / F1,F2,F3,F5 | Öz renk kimliğini ve şekil/izleri koruyarak örtü/parlamayı sınırla. | S08 67,9/106,3; S18 57,2/111,9; S16 57,5/142,3 | `SpellDataTables.cs:83–98`; `SpellFxLibrary.cs:23–175`; `SpellProjectile.cs:127–155,302–310` | 12 renk kimliği + ayırt edici şekil; F1 kırmızı ≤%20; F3 geçer; F5 Dalga 1 ≤2, nihai 2–3. |
| 10 / U1–U8 | Mobil HUD hiyerarşisi ve oyma dilini iyileştir; gösterge/ikon alanlarını dar tut. | S22 100,4/146,4; sol/orta/sağ HUD bölgeleri gözlenir | `HudController.cs:127–168,856–868`; `TouchControls.cs:575–590,805–807` | 1280'de gövde yazısı ≥12 px, başlık ≥22 px, SOL EL/SAĞ EL alt yazısı yok; U1–U8 eşikleri korunur. |
