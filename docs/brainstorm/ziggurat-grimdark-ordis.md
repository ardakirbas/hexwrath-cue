# Ziggurat 2 × grimdark — Ordis'in katkısı

22 kareyi (`docs/art/references/ziggurat2/`, S01–S22) 6'lı sayfalar hâlinde gözden geçirdim. Sayılar Byte/Atlas'ın ölçümünden; buradakiler karede gözle görülen ve ölçülebilir olanlar.

## 1. Kaçırdığımız şey: düz yüzey değil, **katman yığını**

Ziggurat'ta bir duvar tek düzlem değil; önden arkaya en az 5 ayrı derinlik katmanı var:

| Katman | Karede örnek | Bizde bugün |
|---|---|---|
| 1. Taşıyıcı duvar | Tek tek kesme taş bloklar, bevel, kırık köşe, farklı ton | 32×32 düz kutu + tekrar doku |
| 2. Kabartma / silme | Duvar dibinde süpürgelik, ortada korniş, üstte konsol dizisi | İnce şerit box (`WallBand_*`) |
| 3. Mimari | Kemer, pilastır, niş, merdiven, üst galeri, teras | Yok (yalnız 4 sütun) |
| 4. Props | Zincir (sarkan, gerçek eğri), fener, sandık, fıçı, kafes, heykel, mum, sarkıt | Yok |
| 5. Yüzey örtüsü | Derz arası yosun, çatlakta bitki, zemin tava, sığ su, kül | Yok (yalnız düz doku) |

Ölçülebilir kanıt: S12'de ön planda iki sfenks/kartal heykeli, altında 3 basamaklı merdiven ve yükseltilmiş platform, arkada kemerli geçit; S20'de nef boyunca sütun sırası, yan neflerde mumlar, zeminin iki yanında lav kanalı, tavanda kırık çatı ışığı; S05'te zemini oluşturan buz kütleleri farklı açılarla eğik ve aralarından buzul dikenleri çıkıyor; S07'de tavandan sarkan zincir ve dev bir yüz kabartması; S14'te taş kemerli tavan ve oymalı friz.

**Bizim için sonuç:** doku değil geometri. Her duvar en az 3 katman (blok + süpürgelik/korniş + bir mimari öğe) ve her odada 4–8 prop + 1 sarkan öğe (zincir/fener) olmalı.

## 2. Işık: kare başına **tek doygun odak** + onu taşıyan hacim

- Her odada tek bir doygun ışık hâkim: S02–S03 turuncu lav, S04 yeşil kristal, S05 turkuaz-buz + sıcak ocak, S09–S10 mor boss, S13 fenerli sokak, S20 turuncu lav.
- O odak bir noktada parlıyor (kristal, lav, fener, büyü) ve ışığı **görünür hacim** yapıyor: S03'te yeşil ışık huzmesi, S20'de lav halesi, S21'de yandan giren ışık.
- Yerel kaynaklar karede görünüyor: mum, fener, şamdan, kristal — ışık "nereden" geliyor sorusunun cevabı ekranda.
- Yüzeyler ışığı renkli geri yansıtıyor (S03 yeşil duvarlar, S20 turuncu taşlar), yani renk yalnız VFX'te değil, duvarda.

Bizde bugün: tek düzgün yönlü ışık + 4 ocak; hacim yok, kaynak görünmüyor, duvar ışığı geri yansıtmıyor.

## 3. Gri ton ve grimdark'ı serpiştirme — 3 yön, biri öneri

Arda: "aşırı grimdark değil, bir tık kısabiliriz." Ziggurat'ın parlaklığı/doygunluğu taban, grimdark ton ve detayda.

**Yön A — "Ziggurat ışığı, grimdark taş" (önerim).**
Oda tek doygun ışıkla boyanır (Ziggurat'ın kuralı), ama taşın kendisi soğuk kül ve soluk kemik tonunda kalır (`#706266`, `#596A83`). Böylece renk ışıktan gelir, boyadan değil; karanlık köşeler mürekkep siyahına iner (ortam ışığı düşük, kontrast yüksek). Doygunluk kare ortalaması ~0,45–0,55 (Ziggurat 0,62), odak ışığı ise Ziggurat kadar doygun kalır. Detayda grimdark: kurum, pas, kemik, zincir, yırtık sancak, is lekesi; rim ışığı soğuk.
Kabul: medyan 40–55, p90 ≥110, koyu piksel ≤%10, doygun renk 2–3.

**Yön B — "Grimdark taban, Ziggurat patlamaları".**
Ortam daha koyu (medyan 25–35, mevcut grimdark palet), yalnız büyü/patlama anlarında Ziggurat doygunluğu. Sakin kareler grimdark, aksiyon kareleri parlak.
Risk: sakin kareler yine karanlık kalır; oynanabilirlik (düşman okunurluğu) ortam ışığına bağlı olduğu için Arda'nın "odalar aşırı karanlık" eleştirisi geri dönebilir.

**Yön C — "İki ton: sıcak ocak + soğuk ayaz".**
Ziggurat'ın en iyi karelerinin (S05, S12) mantığı: soğuk genel ışık + sıcak nokta kaynakları. Her odada soğuk ana dolgu (mavi-gri) ve sıcak ocak/kristal kontrastı. Grimdark buradan doğal çıkar (soğuk taş, sıcak kor).
Not: Bu, Yön A'nın ışık tarifi; ikisi birlikte uygulanabilir. Ayrı yön olarak değil, A'nın içinde ele alınmalı.

**Somut grimdark serpiştirme listesi (Yön A içinde):**
1. Taş albedosu soğuk ve az doygun (S 0,08–0,18), ışık sıcak/doygun.
2. Köşe ve derzlerde mürekkep siyahı ambient occlusion; gölge tabanı #0b090e.
3. Dokuya kurum (üst kısımda koyulaşma), pas (demir aksamlarda), yosun (derzlerde, az) katmanı.
4. Prop paleti: demir #2a2320, eski tahta #4a3526, kemik #8a7f6c, yırtık kızıl sancak #6e1f22.
5. Işık kaynakları Ziggurat gibi görünür ama grimdark biçimde: mum kümesi, demir mangal, asılı fener, kafes içinde kor.
6. VFX doygun kalır (Syntax paketi), yalnız hale yarıçapı kısa ve bloom tavanı düşük.
7. Sis: Ziggurat'ın renkli hacmi yerine hafif kül-grisi, ışık kaynağının çevresinde sıcak hale.

## 4. Geometri yolu — ikisi birden, şu sırayla

1. **Modüler kit (KayKit Dungeon Pack, CC0):** duvar blokları, kemer, merdiven, sütun, kapı, sandık, fıçı, kafes. `ArenaBuilder` düz kutu yerine bu parçalardan duvar/kemer/sütun kurar. Hemen derinlik verir.
2. **Prosedürel taş oyması (Python üretici):** kitin stilini bizim palete çevirmek ve her odaya özgü tek parçalar (kırık sütun, oyma friz, niş, çıkıntı) üretmek için. Doku değil mesh: bevel, kırık köşe, derz girintisi.
3. **Props ve sarkan öğeler:** zincir, fener, sancak, sandık, kafes — kitin içinden ya da basit prosedürel mesh.
4. **Yüzey örtüsü:** derz yosunu, çatlak bitkisi, zemin tozu (decal/quad).

Ölçülebilir kabul: her odada duvarda ≥3 geometri katmanı, ≥4 prop, ≥1 sarkan öğe; düz kutu oranı karede < %20.
