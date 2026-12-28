# Hexwrath — Görsel Stil Rehberi (taslak v0.1)

Yön (Arda, 07:51): **Borderlands'ın çizgi roman dili + şimdiki grimdark.** Yani: kalın mürekkep konturu, posterize/cel ışık basamakları, halftone gölgeler, el çizimi fırça dokusu; renk ve ışık ise mevcut karanlık palet. Bu belge Unity tarafı için konsept ve ölçü verir; uygulama Unity'de yapılacak.

Mockup'lar: `docs/art/style-prototype/` — `compare_combat.png` (88 savaş odası eski↔yeni), `compare_hub.png` (87 ÇEMBER eski↔yeni). Bu görseller bir 2D filtre + çizim prototipidir, gerçek shader değil; amaç hedefi göstermek ve ölçüleri sabitlemek.

## 1. İki katmanlı kural

- **3D dünya (ortam, düşman, silah, eller):** cel gölgeli, mürekkepli, dokulu. Işık basamaklı, kenarlar çizgili.
- **2D arayüz:** çizgi roman paneli — kalın mürekkep konturu, düz koyu dolgu, 4–5 px kaydırılmış sert gölge, köşelerde halftone, başlıklar mürekkepli çizgi roman fontu.
- Renk paleti **değişmiyor**: `docs/ui-mockups/palette.json`. Stil palet dışı renk getirmez; yalnız iki yeni "malzeme" eklenir: mürekkep `#0b090e` (zaten bg) ve gölge lekesi olarak `#050406` (bgDeep).

## 2. Kontur (mürekkep) — renk ve kalınlık

- **Renk:** `#0b090e` (bg), opaklık %90–100. Sıcak kahve-siyah, soğuk mavi-siyah değil; paletin koyu mor-siyah tonuyla uyumlu.
- **Dünya konturu (3D):** kamera mesafesine göre ters oran (inverted hull ya da ekran-uzayı Sobel). 1280×720'de hedef ekran kalınlığı: yakın kahraman/düşman **2,5–3 px**, orta oda propu **2 px**, uzak duvar/kenar **1–1,5 px**. 844×390'da bu yarıya iner: **1,5–2 px** yakın, **1 px** uzak; 1 px'in altına inme, yoksa çizgi kaybolur.
- **İç çizgiler:** silüetten ince — derz, çatlak, zırh kenarı, kas hattı. Kalınlık dış konturun ~%60'ı, opaklık %60–75 (daha yumuşak).
- **Kural:** kontur her yüzeye değil; **form kırılan yerlere** (silüet, eklem, malzeme değişimi). Düz duvarın ortasına çizgi çekilmez.
- **Emissive yüzeyler** (kor, rün, ateş, büyü) kontur çizmez ya da çok ince ve öz renginin koyu tonuyla çizer — ışık kaynağının etrafına siyah çizgi çekilince "delik" gibi durur.
- **UI konturu:** panel 4 px (844×390'da 3 px), buton/çip 3 px, ince ayırıcı 2 px. Sert gölge: 4–5 px sağ-alt (küçük ekranda 3 px), bulanıklık yok.

## 3. Işık basamakları (cel shading)

- **Gövde/düşman:** 3 basamak + 1 rim — gölge, orta, ışık, ve ışığa bakan kenarda 1–2 px kalınlığında açık rim (öz rengi ya da `bronzeLight #d8b184`). Basamak geçişi sert (yumuşak gradyan yok, geçiş genişliği 0,03–0,05).
- **Ortam (duvar/zemin):** 4–5 basamak — büyük düz yüzeylerde 3 basamak "çizgi film" gibi ucuz durur; 4–5 basamak grimdark derinliği korur. Mockup'ta kullanılan eşikler (L, 0–1): 0,07 · 0,15 · 0,28 · 0,46 · 0,70.
- **Rim ışık:** yalnız güçlü ışık kaynağı olan yerde (meşale, kor, büyü) ve yalnız silüet kenarında; genişliği 2–3 px.
- **Grimdark koruma:** gölge basamağı asla `#0b090e`'den açık yapılmaz; en koyu iki basamak arasındaki fark düşük tutulur (0,07–0,15) ki karanlık "boğulsun" değil, "derinleşsin". Aydınlatma için tüm kareye lift uygulanmaz; gerekiyorsa tek ışık kaynağı güçlendirilir (mockup'ta 88 karesi için 0,74 gamma sadece gösterim amaçlıydı, oyunda olmamalı).
- **Emissive:** basamak yok, düz parlak + 2 kademeli sert hale (iç halka %50, dış halka %20, opaklık yarı yarıya, blur sadece 10–14 px). Işık geçişi "adım adım" görünür.

## 4. Halftone (nokta gölge)

- **Nerede:** yalnız gölge ve ara ton bölgelerinde (L 0,12–0,62), ışıkta ve en koyu siyahta yok.
- **Ölçü:** 1280×720'de nokta periyodu **5,5–6 px**, açı **27°**; 844×390'da periyot **4 px** (ekran DPI'ına sabitlenir, mesafeye değil). Nokta yarıçapı gölgede 0,5–0,6 periyot, ara tonda 0,1–0,2.
- **Yoğunluk:** opaklık %35–55 (mürekkep rengi). %60 üstü "çamur" olur; mockup'ta 0,42–0,55 kullanıldı.
- **Nerede yoğun:** zeminin uzak yarısı, duvar gölge bandı, karakter gölge tarafı, UI panel köşeleri.
- **Screen-space:** dünya halftone'u ekran uzayında sabit kalır (Borderlands'da olduğu gibi); kamera dönerken noktalar kaymaz.

## 5. Fırça / kâğıt dokusu

- **Dünya:** hafif boya dokusu — yatay fırça izi (streak), genlik ±%5–8. 512² tileable gri bir doku, iki eksende ~0,6 m'de tekrarlanır, multiply. Pürüzlü çamur değil, kuru fırça.
- **UI:** panel dolgusuna çok hafif kâğıt greni (%4–6) ya da hiç; asıl doku panelin **köşesindeki halftone** ve **sert gölge**.
- **Yazı:** başlık fontunda mürekkep taşması hissi için 2–3 px dış kontur (mürekkep) + 1 px iç açık kenar (opsiyonel).

## 6. Emissive ve VFX dili

- **Büyü/efektler** çizgi roman efekti gibi: düz parlak çekirdek + mürekkepli dış hat + halftone hale + **hız çizgileri** (impact burst, mockup'taki altın ışınlar). Parçacıklar yumuşak daire değil, küçük sert üçgen/kırık parçalar.
- **Vuruş kıvılcımı:** beyaz-sıcak çekirdek, öz renginde ışınlar, mürekkep kenar; 4–6 karelik patlama.
- **Parry halkası:** altın `#ffd97d` kalın çember (6–8 px), dışına 2–3 px mürekkep, içine ince rün çentikleri; halka genişlerken noktalar halftone gibi açılır.
- **Zayıflık çatlağı:** altın-beyaz çizgi + mürekkep dış kenar, ekran-uzayı değil düşman yüzeyinde.
- **Telegraf halkası:** düşman renginde kalın çizgi + mürekkep kontur; dolum yüzdesi halftone noktalarıyla artar.
- **Öz Yükü / el mührü:** halka rünleri parlak çizgi, halkanın içi koyu; dolumda halka kalınlaşır.
- **Duman:** yumuşak gri bulut değil, 2–3 düz gri basamak + mürekkep kenar (mockup'taki duman hissi).
- **Eski VFX'lerin uyumu:** mevcut beyaz/tint'lenebilir PNG'ler (hit_spark_sheet, parry_ring_gold, weakness_crack, charge_ring, pedestal_beam, damage_vignette_arrow) bu dile zaten yakın; Unity'de kontur eklemek için tek yön: her VFX sprite'ının arkasına 2 px koyu kopya (outline shader). Yeniden üretim gerekmiyor.

## 7. Arayüz (panel, çerçeve, ikon, düğme)

- **Panel:** `panel #141018` dolgu, `#0b090e` 4 px kontur, köşe 10–12 px, sağ-alt 4–5 px sert gölge. İkincil panel `panel2 #1b1520`.
- **Seçili öğe:** `chipSelBg #3a2a14` dolgu + `bronzeLight #d8b184` kontur + altın `#ffd97d` başlık. Mockup'ta seçili satır böyle.
- **Başlık:** çizgi roman fontu (aşağıda), `gold` ya da `ink`, mürekkepli dış kontur. Küçük başlık ve etiketler aynı fontun küçük boyu.
- **Gövde:** dar, nötr sans (Barlow Condensed); 844×390'da 13–15 px, 1280×720'de 18–22 px. Renk `ink #f0e9dd`, ikincil `muted #a79a9d`.
- **İkonlar:** tek renk silüet + mürekkep kontur, köşeli; yumuşak gradyan yok. Yeni ikonlar 24–28 px ızgarada, 3 px konturla çizilir.
- **Düğmeler (dokunmatik):** daire, `panel2` dolgu, `bronzeLight` 4 px halka, dışta 5 px mürekkep; üstte beyaz %22 hilal parlama (mockup'taki BLOK/atış düğmeleri).
- **Barlar:** dış mürekkep 4 px, iç 2 px boşluk, dolgu düz renk + sol üstte %13 eğik beyaz parlama. Can `hpHigh #e04945`, boss `bossHigh #ff7a33`.
- **Harita düğümleri:** köşeli kareler (6 px yarıçap), bağlantı çizgileri `bronze` 4 px, aktif düğüm altın kontur.
- **◆ (dirilme elması):** fontlarda olmayabilir — ikon olarak çizilir (10–12 px elmas, `gold` dolgu + mürekkep kontur). Mockup'ta böyle.

## 8. Eller ve silah (model C)

Model C'nin düz karton ten rengi bu stile iyi uyar: düz renk + kontur = çizgi roman. Öneri:
- **Ten:** düz `bronzeLight #d8b184` (koyu gölge `bronze #a47c53`), yüzeyde halftone gölge; kol içi/avuç `#8a5f3e`.
- **Eldiven/bilek:** `chipSelBg #3a2a14` deri, `#0b090e` kontur, dikişler 2 px açık çizgi.
- **Silah (Kör Pala):** çelik gövde `armorHigh #c9d7df`, gölge yüzü `armorLow #5f6d78`, kabza `hpLow #8c1f2b`, balçak `bronze #a47c53`, rün `gold #ffd97d` (emission). Kontur 3 px ekran.
- **Viewmodel konturu** ekran-uzayı sabit (kamera çok yakın olduğu için dünya konturundan kalın): 2,5–3 px 1280'de.
- **Animasyon:** model C'nin `Sword_Slash1/2` klipleri; hız çizgisi VFX'i savurma anına eşlik eder.

## 9. Font — yeni yön için yeniden değerlendirme

Önceki A/B/C (Cinzel+Alegreya, Cormorant+Spectral, EB Garamond+Ibarra) **ince, kitap gibi, klasik fantezi** — Borderlands'ın kalın çizgi roman başlığıyla uyuşmuyor. A/B/C bu yönde elenmeli (ileride sakin/kitabe bir ekran gerekirse B yedekte).

Yeni adaylar (hepsi OFL 1.1, Türkçe tam; dosyalar `docs/ui-mockups/fonts/comic/`, önizlemeler `docs/ui-mockups/fonts/previews/D_*, E_*, F_*`):
1. **Bangers (başlık) + Barlow Condensed SemiBold/Medium (gövde)** — önerim. Bangers gerçek çizgi roman başlığı: eğik, kalın, el çizimi; mürekkep konturuyla çok iyi. Barlow Condensed dar ve tok, 844×390'da 13 px'te bile okunur. ◆ Bangers'ta yok (Anton'da var, yedek) → ◆ ikon olarak çizilir.
2. **Anton (başlık) + Archivo Narrow (gövde)** — yedek. Anton düz, çok kalın, poster gibi; daha ağırbaşlı/grimdark, Bangers'tan daha az "çizgi roman" ama daha ciddi. Archivo Narrow 500/600 statik kesitleri `comic/static/` altında.
- **Alfa Slab One** (slab serif, western/afiş) denendi: sıcak ve ağır, çizgi roman değil daha çok "saloon" hissi — elerim.

## 10. Uygulama yol haritası (Unity, öneri)
1. URP Renderer Feature: tam ekran geçiş — posterize + Sobel mürekkep + halftone + kâğıt dokusu (mockup'taki filtre mantığının shader hâli). En hızlı yol; tüm sahneye tek seferde uygular.
2. Sonra düşman/silah/eller için ayrı cel shader (basamak + rim) ve ters-hull kontur; böylece kontur kalınlığı mesafeye göre ayarlanır.
3. Arayüz: `ViewmodelRig` / UI prefab'larında panel sprite'ları 9-slice mürekkepli çerçeve + sert gölge; font asset'leri Bangers + Barlow Condensed (TextMeshPro).
4. VFX: mevcut sprite'lara outline shader, hız çizgisi ve halftone hale ekleri.

## 11. Bilinen sınırlar / kararlar senin
- Mockup'taki dünya filtresi gerçek shader değil; Unity'de URP Renderer Feature ile yeniden yazılacak. Mockup'ta aydınlatma için 88 karesine gamma lift uygulandı (0,74); oyunda bu yapılmamalı.
- Bangers yalnız tek ağırlık (Regular) sunar — başlıkta kalınlık konturla ayarlanır; gövdede Barlow Condensed SemiBold/Medium.
- Halftone ve kontur kalınlıkları 844×390 referans alınarak verildi; 1280×720 değerleri parantezde.
