# Hexwrath — Arayüz Referansları (karanlık fantastik / grimdark roguelite)

Arda'nın geri bildirimi: "arayüz çok AI duruyo ve iyi değil, internette bizim temaya uyan referanslar samplelar bul."
Bu klasör 15 somut oyun ekranı toplar. Her görsel 900 px genişliğe küçültülmüş JPEG'dir (hepsi ≤ 140 KB).

**Kaynaklar ve telif notu**
- Ekranların çoğu [Interface In Game](https://interfaceingame.com/) ekran sayfalarından; kalanı Steam mağaza sayfalarının resmi basın görsellerinden ve [Game UI Database](https://www.gameuidatabase.com/)'ten alındı. Tüm bağlantılar açılıp 200 döndüğü doğrulandı (28.12.2026).
- Game UI Database sayfası içeriğin "AI varlık üretimi, makine öğrenmesi" için kullanılmasını yasaklıyor. 13–15 numaralı görseller bu siteden indirildi; yalnızca **insan gözüyle bakılacak referans** olarak dursun, model eğitimi/üretimi için kullanılmasın.
- Görseller yalnızca inceleme amaçlı; oyunların kendi telifindedir, oyun içine kopyalanmayacak.

---

## 01. Hades — Boon seçimi (Boon of Aphrodite)
- Kaynak: https://interfaceingame.com/screenshots/hades-boons-of-aphrodite/ · oyun sayfası: https://interfaceingame.com/games/hades/
- Görsel: `01_hades_boon_secimi.jpg`
- Ne iyi: Ekranı ikiye böler — solda tanrıça illüstrasyonu, sağda koyu bir listede el çizimi ikon + isim + kısa açıklama. Her boon kendi renginde bir elmas ikonla gelir; başlık şerit halinde, buton değil.
- Ne öğrenilir: Ödül/seçim ekranı "kutu kartlar" değil, **illüstrasyon + renk kodlu ikon + kısa metin** ile kurulur. İkon rengi anlam taşır (nadirlik/tanrı), süs değil. Bizim oda içi pedestal seçimleri için doğrudan model.

## 02. Hades — Keepsakes (eşya dolabı)
- Kaynak: https://interfaceingame.com/screenshots/hades-keepsakes/
- Görsel: `02_hades_keepsakes_envanter.jpg`
- Ne iyi: Altın işlemeli, kıvrımlı, asimetrik bir çerçeve; içinde eşya ikonları eşit olmayan renkli hücrelerde, boş hücreler "kilitli" hissi veren koyu oyuklar. Sağda seçili eşyanın adı ve tek cümlelik tarifi.
- Ne öğrenilir: Panel bir "kutu" değil, **oyulmuş bir nesne**: kalın dış çerçeve, ince iç çizgi, köşe süsleri, üstte kurdele/başlık. Kartlar eşit renkte değil; dolu/boş/seçili farkı hemen okunuyor.

## 03. Hades — Oyun içi HUD
- Kaynak: https://interfaceingame.com/screenshots/hades-in-game/
- Görsel: `03_hades_oyun_ici_hud.jpg`
- Ne iyi: HUD yalnızca köşelerde: sol üstte can barı (elmas çerçeveli), sol altta yetenek elmasları, sağ altta para. Ortada hiçbir kutu yok, ekranın %80'i oyuna kalıyor.
- Ne öğrenilir: Savaş HUD'u **ekranı doldurmaz, kenara yaslanır**; göstergeler kutu değil elmas/mühür şeklinde. Bizim 91'deki gibi üstte yan yana üç hap buton yerine köşe göstergeleri.

## 04. Hades — Mirror of Night (yetenek ağacı)
- Kaynak: https://interfaceingame.com/screenshots/hades-mirror-of-night/
- Görsel: `04_hades_mirror_of_night.jpg`
- Ne iyi: Satır satır yükseltmeler: solda ikon, ortada ad + mevcut değer (yeşil) + kırmızı küçük işaret, sağda "MAX" çubuğu ve mor kristal fiyatı. Seçili satırda sağ altta ayrı bir bilgi kutusu açılır; çerçevenin iki yanında mor kristal sütunları var.
- Ne öğrenilir: İlerleme ekranı bir tablo gibi okunur (ikon → ad → değer → maliyet → durum). Bizim "Daireyi Sen Çiz" gibi uzun listelerde her satırın aynı ızgaraya oturması, seçili satırın ayrı bir detay kutusu açması gerekir. Renk yalnızca durum için (yeşil = alınmış, mor = para).

## 05. Slay the Spire — Ödül ekranı
- Kaynak: https://interfaceingame.com/screenshots/slay-the-spire-rewards/
- Görsel: `05_slay_the_spire_odul_ekrani.jpg`
- Ne iyi: Başlık "The City" bir **kurdele/afiş** üstünde; panel koyu ahşap dokulu; her ödül satırı ikon + yazı + altın madeni para, seçili olan kırmızı çerçeveyle işaretli; "Proceed" düğmesi ayrı bir taş düğme.
- Ne öğrenilir: Aynı işlevi gören düğmeler bile **farklı biçimde** olabilir: başlık afiş, seçim satırı, onay taş düğme. Bu çeşitlilik "AI paneli" hissini kırar.

## 06. Blasphemous — Dualar (Prayers) menüsü
- Kaynak: https://interfaceingame.com/screenshots/blasphemous-prayers/
- Görsel: `06_blasphemous_dualar.jpg`
- Ne iyi: Solda koyu bir liste, sağda büyük, detaylı bir dua illüstrasyonu; ince altın çizgiler, köşe filigranları, üstte gotik sekme başlığı ("Prayers"), altta tuş ipuçları. Zemin düz siyah değil, hafif dokulu ve vinyetli.
- Ne öğrenir: "Eşit kutulu kart" yerine **tek bir odak nesnesi + çevresinde ince çizgiler**. Süsleme (filigran/köşe) ince ve az; kalınlık farkı (kalın dış, ince iç) derinlik veriyor.

## 07. Bloodborne — Envanter
- Kaynak: https://interfaceingame.com/screenshots/bloodborne-inventory/
- Görsel: `07_bloodborne_envanter.jpg`
- Ne iyi: Tam ekran, yarı saydam koyu zemin; solda kategori listesi, ortada büyük eşya görseli, sağda istatistik satırları. Çerçeveler ince çizgi, tipografi küçük ve ölçülü; altın yok, vurgu yalnızca seçili satırda.
- Ne öğrenir: **Koyu + ince çizgi + tek vurgu** da yeterince "pahalı" duruyor. Her yazıyı altın yapmak gerekmiyor; hiyerarşi boyut ve boşlukla kuruluyor.

## 08. Bloodborne — "YOU DIED"
- Kaynak: https://interfaceingame.com/screenshots/bloodborne-you-died/
- Görsel: `08_bloodborne_you_died.jpg`
- Ne iyi: Ekranın tamamı karartılıp vinyetleniyor, ortada tek satır, harf aralığı açık, kan kırmızısı büyük bir başlık. Başka hiçbir öğe yok.
- Ne öğrenir: Ölüm ekranı **tek bir vuruş** olabilir. Bizim 97'deki "ÖLDÜN" başlığının altında hemen 6 kutulu istatistik ve 3 buton var; önce başlık tek başına nefes almalı, istatistikler sonra (veya ayrı bir dokunuşla) gelmeli.

## 09. Lies of P — Silah montajı
- Kaynak: https://interfaceingame.com/screenshots/lies-of-p-weapon/
- Görsel: `09_lies_of_p_silah_montaji.jpg`
- Ne iyi: Ekran ikiye bölünmüş: solda parça listesi (başlık, tür, istatistik), sağda silahın büyük, döner görseli ve parçaların yuvaları; altta seçili parçanın tarifi. Butonlar düz metin + ince çizgi.
- Ne öğrenir: "Silah Rafı" için doğrudan şablon: **büyük silah görseli + yuva + liste**. Bizim 93'teki 7 eşit kartlık ızgara yerine seçili silahın büyük durduğu bir düzen.

## 10. Darkest Dungeon — Savaş HUD'u
- Kaynak: https://store.steampowered.com/app/262060/ (resmi Steam basın görselleri)
- Görsel: `10_darkest_dungeon_savas_hud.jpg`
- Ne iyi: Karakterler kalın siluetli ve illüstrasyon gibi; HUD kaba demir/taş çubuklar, perçinler, köşe süsleri; yetenekler küçük kare ikonlar; sayılar büyük ve okunur. Palet siyah + kan kırmızısı + kirli sarı.
- Ne öğrenir: Grimdark'ta **doku ve sertlik** (perçin, çentik, eğik kenar) "AI yumuşaklığını" kırar. Yuvarlak köşe ve pürüzsüz gradyan yerine aşınmış yüzey.

## 11. Monster Train — Savaş ekranı
- Kaynak: https://store.steampowered.com/app/1102190/
- Görsel: `11_monster_train_savas.jpg`
- Ne iyi: Elindeki kartlar alt kenarda yelpaze gibi, her kartın kendi çerçevesi ve üstte maliyet mücevheri var; birimlerin altında renkli istatistik rozetleri (mor/sarı); sağ altta "End Turn" yuvarlak bir madeni para/mühür gibi.
- Ne öğrenir: Yuvarlak buton **ancak fiziksel bir nesneye benziyorsa** (mühür, madeni para, rozet) iyi durur. Bizdeki yuvarlak BLOK/saldırı/büyü düğmeleri düz daire + düz ikon olduğu için jenerik duruyor.

## 12. Inscryption — Orman haritası
- Kaynak: https://store.steampowered.com/app/1092790/
- Görsel: `12_inscryption_harita.jpg`
- Ne iyi: Arayüz yok gibi: harita masanın üstünde duran bir maket, yollar kesik siyah çizgiler, düğümler taş/ahşap damgalar, ışık mumlardan geliyor. Yazı yalnızca üstte tek satır.
- Ne öğrenir: En güçlü "AI değil" dersi: **arayüz dünyanın içinde bir nesne** olarak düşünülebilir. Bizim çember/hub ekranı da masaya serilmiş bir mührün/oyulmuş taşın üstünde olabilir; düz koyu zemin + panel yerine.

## 13. Curse of the Dead Gods — Envanter / kuşanma
- Kaynak: https://www.gameuidatabase.com/gameData.php?id=729 (ekran: Equipping: Overview & Loadout)
- Görsel: `13_curse_of_the_dead_gods_envanter.jpg`
- Ne iyi: İki sayfa açık bir defter gibi: solda ızgaraya dizilmiş taş tablet gibi eşya kartları (her biri kendi ikonu ve çerçevesiyle), sağda büyük seçili eşya + istatistik. Zemin koyu, vurgu sıcak amber; kartlar dikdörtgen ama köşeleri oyulmuş, üstlerinde küçük süs var.
- Ne öğrenir: Kart dediğin şey **hepsi aynı şablon** olmak zorunda değil: ikon büyük, yazı az, çerçeve eşyanın türüne göre değişir. Seçili eşya büyük gösterilir; ızgara tek başına bırakılmaz.

## 14. Curse of the Dead Gods — Yenilgi ekranı
- Kaynak: https://www.gameuidatabase.com/gameData.php?id=729 (ekran: Failure & Game Over)
- Görsel: `14_curse_of_the_dead_gods_yenilgi.jpg`
- Ne iyi: Tam ekran kan kırmızısı, fırça dokulu zemin; başlık büyük, harf aralığı geniş; karakter solda, sayılar sağda asimetrik dizilmiş; altın yok, sadece kırmızı-beyaz-siyah.
 - Ne öğrenir: Bir ekran **tek bir renge teslim olabilir**. Bizim 97'de kırmızı başlık + altın butonlar + mor panel karışıyor; ölüm ekranı tamamen kızıl olup istatistikler beyaz/krem olabilir.

## 15. Loop Hero — Deste kurma
- Kaynak: https://www.gameuidatabase.com/gameData.php?id=698 (ekran: Loadout)
- Görsel: `15_loop_hero_deste_kurma.jpg`
- Ne iyi: El yapımı görünümlü kartlar tek sıra halinde, her kartın üstünde illüstrasyon ve altında küçük maliyet/sayı; arka plan ahşap dokusu; başlık küçük, süslü bir çerçeve içinde. Palet sınırlı (kahve, krem, siyah, tek vurgu).
- Ne öğrenir: Sınırlı palet + **doku** + illüstrasyonlu kart yüzü. Eşit kutuları "kart" hissi verecek şekilde (illüstrasyon, oyulmuş çerçeve, maliyet mührü) zenginleştirmek.

---

## Ek bağlantılar (indirilmedi, sadece bakmak için)
- Hollow Knight — Charms (tılsım yuvaları, siyah zemin üzerinde beyaz filigran): https://interfaceingame.com/screenshots/hollow-knight-charms/ — süsleme ile çerçeve kurmanın en sade örneği.
- Diablo III — Transmogrify (koyu kırmızı/altın ağır çerçeve): https://interfaceingame.com/screenshots/diablo-iii-transmogrify/
- Hades II — Game UI Database sayfası (Hades'in daha rafine devamı): https://www.gameuidatabase.com/gameData.php?id=2192
- Blasphemous — Relics ekranı (aynı dil, ikinci örnek): https://interfaceingame.com/screenshots/blasphemous-relics/

## Öne çıkan 5 ders
1. **Çerçeve = oyulmuş nesne.** Kalın dış + ince iç çizgi + köşe süsü (02, 06, 13, 15). Tek tip ince yuvarlak çerçeve bırakılmalı.
2. **Vurgu rengi az ve anlamlı.** Altın sadece seçili/ödül için; durum için ikinci bir renk (Hades'te yeşil/mor, Slay'de kırmızı seçim) (01, 04, 05).
3. **Tek odak + büyük görsel.** Seçili eşya/silah büyük durur, liste çevresindedir (06, 09, 13).
4. **Butonlar tek biçimde olmak zorunda değil.** Başlık afiş, satır, taş düğme, mühür; yuvarlak buton ancak madeni para/mühür gibi görünürse (05, 11).
5. **Ekranın karakteri var: doku, vinyet, tek renkli teslimiyet.** Düz koyu zemin + eşit paneller yerine ahşap/taş/kâğıt dokusu, ekranın ortasını karartan vinyet, ölümde tam kırmızı (08, 12, 14, 15).
