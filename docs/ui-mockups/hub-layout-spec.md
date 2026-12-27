# Çember (hub) ve silah kuşanmış craft ekranı — uGUI yerleşim ölçüleri
Kaynak: `hexwrath-ui.html` (`#hubView`, `#craftView` silah modu), headless Chromium ile ölçüldü. Değerler üç görünüm alanında okundu: 1600×900 referans, 1280×800 (16:10, stage 1280×720) ve 844×390 (telefon yatay, stage 693×390). Tümü `palette.json` renkleriyle; taş panel + paslı bronz çerçeve + rün çizgisi dili. CanvasScaler önerisi: Scale With Screen Size, referans 1600×900, Match 0.5. Güvenli alan: yan 14 px / üst 10 px (1600), 14 / 10 px (1280), 9 / 6 px (844).
Kaynak belgeler: `docs/gameplay/expansion-spec.md` §6g (silah kuşanma), §7c (hub, oyma 2/4/7, Eldiven Ocağı 3/5/8/12 = 28 kırık, Silah Rafı 7 silah), §7e (görsel ihtiyaçlar), `docs/gameplay/roguelite-progression.md` §B.
## 1. Çember (hub) — genel ızgara
Sekme: üst çubukta en sağda "ÇEMBER" (`data-view="hubView"`, hash `#hub`). İki sütun: solda taş çember paneli (%38), sağda üç yığın panel (dilim + oyma, Eldiven Ocağı, Silah Rafı).
| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Sol panel (`.hub-left`) | 597 × 795 px | 476 × 630 px | 243 × 332 px |
| Çember alanı (kare, `.hubwheel`) | 470 × 475 px | 397 × 402 px | 158 × 163 px |
| Sağ sütun (`.hub-right`) | 961 × 795 px | 762 × 630 px | 425 × 332 px, taşma yok (scroll 332/332) |
| Sağ panel aralığı | 10 px | 10 px | 5 px |
| Sol panel iç boşluk / eyebrow | 12 / 14 px; eyebrow 11 px | 12 / 14 px; 9 px | 6 / 7 px; 6.5 px |
## 2. Çember — 12 dilimli taş çember (SVG 320×320)
- Halka: dış yarıçap 140, dilim dış yarıçapı 128, dilim iç yarıçapı 70 (kalınlık 58), merkez taşı r = 67; 12 dilim × 30°, aralarında ~1.7° boşluk.
- **Kilitli dilim:** koyu taş `#0b090e`, ince `#a47c53` kenar (%20 opak), merkezde `icons/map/mark_lock.png` (asma kilit) `#4f485c`; seçili kilitli dilimde kenar `#d8b184` ve kilit `#d8b184` (açık ölçek ~.25 × 128 px ≈ 32 px; 844'te aynı oran).
- **Oyulmuş dilim (1+ oyma):** öz rengi `palette.essences[id]` dolgu (opaklık %30, seçiliyken %92) + aynı renk kenar + glow; öz adı `#f0e9dd`, seçiliyken `#0b090e`. Dilim içi kenarda 3 küçük oyma noktası (r 2.3): oyulmuş olan `#ffd97d` dolu, boş olan `#4f485c` halka.
- **Seçili dilim:** kenar 2.2 px + dış glow; merkez taşta "DAİREYİ SEN ÇİZ", "N / 36 OYMA" (`#a79a9d`), "12 DİLİM · DÖNGÜ 1" (`#d8b184`).
- Altında lejant (seçili `#ffd97d` · oyulmuş öz rengi · kilitli `#4f485c`) ve tek satır durum notu (ör. "**Ateş** dilimi öz rengiyle yanıyor · 2/3 oyma.").
- **Canlı dilim (spec §9d):** 3/3 oyması tamamlanan dilim merkez taşta küçük bir alev yakar — `#ffb36e` gövde, öz renginde çekirdek ve hale (SVG birim 18 px yükseklik; 1600×900'da ~27 px, 844×390'da ~9 px). Birden çok tam dilimde en fazla 3 alev yan yana (16 birim aralık); merkez taşın iç halkası `#ffb36e` (tam dilim varken) ya da `#ffd97d` + glow (12/12) olur. Merkez yazıları: "DAİREYİ SEN ÇİZ" → 12/12'de "DÖNGÜ 2 AÇILDI", alt satır "N / 36 OYMA · K ALEV", en alt "12 DİLİM · DÖNGÜ 1" → "ALTIN ÇEMBER". Lejantta dördüncü madde: "Canlı dilim (3/3)" `#ffb36e`.
- Dokunma: her dilim ayrı buton (30°'lik yay); 844×390'da dilim genişliği ~40 px, parmak için yeterli.
## 3. Sağ sütun — 1. panel: seçili dilim ve 3 oyma
| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Panel iç boşluk | 11 / 14 px | 11 / 14 px | 4 / 7 px |
| Dilim başlığı "ATEŞ DİLİMİ" (h3) | 20 px, öz rengi | 17.3 px | 11 px |
| Alt satır "Oyma 2/3 · …" | 10.9 px, `#a79a9d` | 8.7 px | gizli (yer kazanmak için) |
| Kor Kırığı sayacı (`.krik`) | 137 × 36 px; etiket 10 px `#d8b184`, sayı 22 px `#ffd97d` | 120 × 33 px; 19.2 px | 73 × 19 px; 11 px |
| Oyma satırı (`.crow`) | 931 × 50 px, köşe 10 px | 732 × 43 px | 409 × 21 px, köşe 6 px |
| Oyma numarası (daire) | 30 px, yazı 12.8 px | 26 px, 10.2 px | 15 px, 6.5 px |
| Oyma başlığı / açıklaması | 12.8 px `#fff` / 10.9 px `#a79a9d` | 10.2 / 8.7 px | 6.8 px / gizli |
| Bedel "◆ 2 kırık" | 12 px `#d8b184` | 9.7 px | 6.5 px |
| OY düğmesi (`.obtn`) | 86 × 31 px, yazı 12 px | 70 × 25 px, 9.7 px | 40 × 15 px, 6.2 px |
Satır durumları: **oyuldu** — kutu altın kenar + altın numara `#0b090e` üzerine, sağda "OYULDU" soluk buton; **sıradaki ve kırık yeterli** — altın "OY" düğmesi; **kırık yetmiyor / sıra dışı** — bedel `#a79a9d`, "KİLİTLİ" `#4f485c` kenar. Üç satır (bedel 2 / 4 / 7):
1. Havuza yeni seçenek — "Ateş özüne ait bir form ya da eser havuza girer." — 2 kırık
2. Başlangıç havuzuna sabit — "Ateş başlangıç havuzuna sabitlenir; run'a bu özle açmayı seçersin." — 4 kırık
3. Kuralı değiştir — "Ateş: Seni de yakar; hasarı ×2." — 7 kırık
Her satırın altında aynı tek cümle: "Uyandırır: Ateş düşmanı ya da elit sıfatı havuza girer." (kural §7c: her oyma kendi bedelini uyandırır).
## 4. Sağ sütun — 2. panel: Eldiven Ocağı (4 katman, sırayla)
Panel başlığı "ELDİVEN OCAĞI", alt satır "Silahın büyüyle bağı · 4 katman sırayla açılır · toplam 28 kırık", sağda etiket "2 / 4 AÇIK". Satır ölçüleri §3 ile aynı (`.crow` / `.obtn`).
| Katman | Bedel | Açıklama satırı | Durum örneği (mockup) |
|---|---:|---|---|
| Aşılama | 3 kırık | Sol el özü silahın vuruşuna işler (12 öz) | AÇIK |
| Mühür Taşıma | 5 kırık | Sol el mührü ağır vuruşa biner (6 mühür) | AÇIK |
| Öz Yükü | 8 kırık | Vuruşlar sol el büyüsünü şarj eder (3 yük) | sıradaki → OY |
| Fırlatma | 12 kırık | Silah çark olup uçar, ele döner (1,5 sn) | KİLİTLİ |
Katmanlar sırayla açılır: yalnız bir sonraki kilitli katman OY düğmesi gösterir; kırık yetmezse `#a79a9d` bedel + KİLİTLİ. Açık katmanlar altın kenarlı kutu + altın numara ile işaretlenir.
## 5. Sağ sütun — 3. panel: Silah Rafı (7 silah)
| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Panel | 931 × 113 px | 732 × 96 px | 409 × 57 px |
| Yuva (`.rtile`), 7 eşit sütun | 126 × 113 px, köşe 11 px | 98 × 96 px | 55 × 57 px, köşe 7 px |
| Silah ikonu (`icons/weapons/weapon_<id>.png`) | 62 px | 51 px | 30 px |
| Silah adı | 10.5 px `#f0e9dd` | 8.4 px | 5.6 px |
| Fiyat "◆ 4" / "AÇIK" | 10.5 px, `#ffd97d` / `#d8b184` | 8.4 px | 5.6 px |
Sıra ve örnek fiyatlar (spec §7c: 4–10 arası): Kör Pala (AÇIK, baştan) · Paslı Pala 4 · Kırık Mızrak 5 · Savaş Baltası 6 · Zincirli Topuz 7 · Kemik Orak 8 · Taş Çekiç 10. Renk kodu: açık silah `#ffd97d` (altın, kutu altın kenar), kırıkla alınabilir `#d8b184` (bronz açık, dokunulabilir), kırık yetmiyor `#4f485c` (kilitli, soluk). Tümü 128 px şeffaf tek renk ikon; Unity'de `Image.color` ile boyanır (detay `icons/weapons/README.md`).
## 6. Craft — sağ el silah kuşanmış hâli
Mevcut craft ekranının (`craft-layout-spec.md`) sağ sütununda yalnız el çubuğu değişir; sol panel, öz dairesi, form/mühür seçim satırları, özet ve canlı önizleme aynen kalır.
| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| El çubuğu (`.handbar`) | 961 × 162 px | 762 × 140 px | 425 × 88 px |
| Mod anahtarı (`.armtoggle`: "SAĞ EL \| BÜYÜ \| SİLAH") | 156 × 24 px, buton yazısı 10 px | 130 × 21 px | 60 × 15 px, yazı 6 px; "SAĞ EL" etiketi gizli |
| Sol el kartı (`#handLeft`) | 305 × 144 px | 237 × 122 px | 138 × 78 px |
| Sağ el silah kartı (`#weaponCard`) | 462 × 144 px, köşe 10 px | 357 × 122 px | 207 × 78 px, köşe 7 px |
| Silah ikonu (`.wicon`) | 54 px, `#d8b184` | 44 px | 24 px |
| "SAĞ EL · KUŞANILMIŞ" / silah adı / alt satır | 10 / 14 px `#ffd97d` / 10.5 px | 8.4 / 11.5 / 8.4 px | 6 / 8 / 6 px |
| "BIRAK" düğmesi | 59 × 25 px, yazı 10.5 px, `#ffad6a` yazı `#ff7f3f` kenar | 50 × 22 px, 8.7 px | 31 × 14 px, 6 px |
| Katman listesi (`.wlayers`, üstte ince çizgi) | 442 × 71 px, 4 satır | 337 × 59 px | 193 × 39 px |
| Katman satırı (`.wlayer`) | 14 px | 11 px | 8 px |
Kart içeriği (Kör Pala örneği): ikon · "SAĞ EL · KUŞANILMIŞ" · **Kör Pala** · "Ham pala · 3'lü seri · taban hasar 10" · BIRAK. Altında 4 katman satırı, üstte 1 px `#a47c53` ayırıcı:
- Açık katman (ör. Aşılama): "ÖZ AŞILAMA Buz · Yavaşlatır · %30" — sol elin o anki özü ve etkisi (spec §6g tablosu); sol el özü değişince satır anında değişir.
- Kapalı katmanlar: "MÜHÜR TAŞIMA kilitli — Eldiven Ocağı", "ÖZ YÜKÜ kilitli — Eldiven Ocağı", "FIRLATMA kilitli — Eldiven Ocağı" (`#a79a9d` + `#4f485c` kenar).
- Silah kuşanmışken sağ el büyü kartı gizlenir, yerine silah kartı gelir; mod anahtarı "SİLAH" seçili, aktif el sol eldir. "BIRAK" sağ eli yedekteki büyüye döndürür (oda dışında, ücretsiz — spec §6g).
- El mühürleri (HUD'daki `sigils/<essenceId>.png`) ve sol el kartı bu değişiklikten etkilenmez.
## 7. 844×390 için pratik notlar
- Mockup ölçeğiyle oyma başlığı 6.8 px, silah adı 5.6 px kalıyor; gerçek telefonda kritik etiketler için taban **11–12 px TMP** önerilir (önceki craft notundaki gibi). Sığmazsa: oyma satırında açıklama ve "Uyandırır" cümlesi gizlenir (mockup'ta zaten gizli), yalnız başlık + bedel + OY kalır.
- Dokunma hedefleri: OY düğmesi en az 36–40 px yükseklik, silah yuvası en az 44 × 44 px görünmez dokunma alanı (görsel 55 × 57 px kalabilir).
- Sağ sütun 844×390'da tek ekrana sığıyor (scroll yok); yazı büyütülürse `.hub-right` dikey kaydırma ile aynı düzeni korur.
- 1600×900 ve 1280×800'de taşma yok.
## 8. Referans dosyalar
`preview-cember.png` (Çember, 1600×900; Ateş 2/3, Buz 1/3), `preview-cember-canli.png` (Ateş 3/3 — merkezde alev), `preview-cember-dongu2.png` (12/12 — altın çember, Döngü 2) ve `preview-craft-silah.png` (craft · Kör Pala kuşanmış, 1600×900). Renkler `palette.json`; ikonlar `icons/weapons/weapon_*.png` (7) ve `icons/map/mark_lock.png`. Mockup'taki örnek durum: Kor Kırığı 9, Ateş dilimi 2/3, Buz dilimi 1/3, Eldiven Ocağı 2/4 açık (Aşılama, Mühür Taşıma), Silah Rafı 1/7 açık.

## 9. İlk 10 dakika öğeleri (spec §12; mockup `OYAMALI / İLK AÇILIŞ` anahtarı `#hubToggle`)
| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| "Bu koşu hedefi" şeridi (`#hubGoal`, sağ sütunun en üstü) | 961 × 32 px, köşe 11, `panel` zemin, `bronze` %30 kenar | 762 × 24 px | 425 × 18 px (rekor gizli) |
| — başlık "BU KOŞU HEDEFİ" | 10 px `#d8b184`, harf aralığı .16em | 7.9 px | 5.8 px |
| — hedef "K4'ü gör" / kırık "◆ 8 kırık" | 13 px `#f0e9dd` / 13 px `#ffd97d` kalın | 10.5 px | 7.2 px |
| — öneri "◆ önerilen: …" (sağa yaslı) | 11 px `#ffd97d` | 8.7 px | 6 px |
| — rekor "en iyi: K3 · Döngü 1" | 10 px `#a79a9d` | 7.9 px | gizli |
| Öneri işareti ◆ (satır/silah yuvası) | `#ffd97d`, 6 px glow; satır/yuvanın kenarı `gold` %72 | aynı oran | aynı oran |
| Önizleme anahtarı (`#hubToggle`, sol panel sağ üst) | 154 × 24 px; düğme 69 × 18 px, 10 px | 128 × 21 px; düğme 56 × 15 px, 8.2 px | 90 × 15 px; düğme 39 × 11 px, 6 px |
| İlk açılışta dilim işareti (◆ dış r 4,2 birim) | dilim kenarı `gold` 2,2 + glow; ◆ ≈ 12 px | ≈ 10 px | ≈ 4 px |
| Lejant "Başlangıç işareti" (yalnız 0/36 oyma) | 9.9 px, ◆ dönük kare | 7.9 px | 6 px |
| Sağ sütun toplam / görünen (taşma) | 795 / 795 | 630 / 630 (≤830 yükseklikte sıkıştırma: boşluk 6, panel iç boşluk 8/12, satır 5/10) | 332 / 332 (boşluk 4) |
- İlk açılış durumu: 0 oyma, 4 kırık, 0/4 Eldiven Ocağı, yalnız Kör Pala açık; Ateş dilimi ◆ ile seçili (son run'da sol eldeydi). Oyamalı örnek durum (Ateş 2/3, Buz 1/3, 9 kırık, Aşılama + Mühür Taşıma açık) `preview-cember.png`; ilk açılış `preview-cember-ilk.png`.
- 1280×800'de sığması için yeni `@media (max-height:830px) and (min-height:521px)` kuralı: `.hub-right` boşluk 6, `.hp-panel` 8/12, `.crow` 5/10 (oyma satırı 43 → 39 px), `.carve` 5. Diğer ölçüler (çember 397, sayaç 120×33, silah yuvası 98×96) değişmedi.

## 10. İlk silah değişimi — satın alma = kuşanma (spec §14c; mockup güncel)
| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Silah yuvası (7 eşit) | 126 × 113 px | 98 × 96 px | 55 × 57 px |
| Durum yazısı (KUŞANILDI / SEÇ / ◆ fiyat) | 8.5 px kalın, harf aralığı .12em | 6.8 px | 5.8 px |
| Kuşanılan yuva | `gold` #ffd97d kenar + `gold` %35 iç çizgi + altın zemin; ikon `gold` | aynı | aynı |
| Alınmış (rafta) yuva | `bronzeLight` #d8b184 kenar + ikon; "SEÇ" `bronzeLight`; dokunulabilir | aynı | aynı |
| Kilitli yuva | `locked` #4f485c ikon; fiyat `muted` (kırık yetmiyor) ya da `gold` (alınabilir, ◆ + `bronzeLight` ikon) | aynı | aynı |
| Damga "Paslı Pala kuşandı" (`#rackStamp`) | raf paneli ortası, 14 px `gold`, `panel` %92 zemin, `gold` kenar, 1,2 sn | 11 px | 7 px |
| Panel alt başlığı | "7 silah · satın alınca kuşanılır · altın çerçeve: kuşanılan · bronz: rafta (seçmek için dokun)" | aynı | gizli (`.hp-sub` kapalı) |
| Oyma satırı "Uyandırır" metni | Ateş 1/3: "Uyandırır: Hızlı Koşucu"; 2/3: "Uyandırır: Kül Yarasası"; 3/3: "Uyandırır: Kemik Avcı · Kırık İzi" | aynı | gizli (`.cinfo small` kapalı) |
| Sağ sütun toplam / görünen | 795 / 795 | 630 / 630 | 332 / 332 |
- Önizlemeler: `preview-cember.png` (Paslı Pala kuşanılmış, Kör Pala rafta "SEÇ"), `preview-cember-kusan.png` (Kırık Mızrak alınırken damga), `preview-cember-ilk.png` (ilk açılış: yalnız Kör Pala, kırık 4, 0/4 ocak).
- `AWAKEN` tablosu (12 öz × 3 oyma) mockup JS'inde; ad havuzu öneridir, Unity `docs/models/enemy-roster.md` adlarını kullanır (Kül Yarasası, Süzülen Kâhin, Kemik Arbaletçisi, Kemik Çağırıcı, Kemik Sürüsü, Küf Anası, Sessiz Suikastçı, Mezar Muhafızı, Kırağı Kristali, Rün Fıçısı + sıfatlar Hızlı Koşucu, Kırık İzi, Kalkanlı, Kan Emen, Zehirli, Donan, Solan, Geciken, Kör Eden, Sıçrayan, Savrulan, Boğulan).
