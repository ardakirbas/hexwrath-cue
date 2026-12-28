# Karar dosyası — Ziggurat 2 havası + grimdark (4 ajanın ortak sentezi)

Kaynak: `docs/brainstorm/ziggurat-grimdark.md` (Byte, Parse, Syntax, Atlas bölümleri), `docs/art/ziggurat2-target.md`, Ordis notu `ziggurat-grimdark-ordis.md`.
Ölçüm: 22 Ziggurat 2 karesi (tam kare) ve Dalga 1 sonrası Hexwrath kareleri aynı betikle.

## 1. Dördünün buluştuğu tek cümle

Ziggurat 2 "karanlık + parlak noktalar" değil: **az doygun taş bir tuval, üstüne odanın tonuyla boyanmış ışık**.
Pikselin çoğu orta tonda (Y′ 40–120), koyu piksel neredeyse yok, doygunluk taştan değil ışıktan geliyor.
Bizim eksiğimiz parlaklık değil, orta ton havuzu ve soğuk taş.

| Ölçü | Ziggurat 2 | Dalga 1 sonrası Hexwrath | Hedef (Yön A) |
|---|---|---|---|
| Medyan Y′ | 59,6 | 18–35 | 40–55 |
| p90 | 114 | 61–84 | ≥110 |
| Koyu (Y′<12) | %1,3 | %24–32 | ≤%10–15 |
| Orta ton (40–120) | %66 | %21–27 | ≥%55–60 |
| Doygunluk S | 0,63 (taş 0,38–0,51) | — | 0,45–0,55 |
| Sıcak / soğuk | %51 / %26 | %86 / %1,5 | %50–60 / %22–30 |
| Merkez − kenar | +16,8 | −9,8 (kinds), −12,5 (boss) | ≥+10 |

## 2. Kaçırdığımız şeyler (önem sırasıyla)

1. **Soğuk taş tuvali.** Albedo hâlâ eski (medyan 37); Parse'ın yeni albedoları (medyan 100) kopyalanmadı, `_BumpMap` bağlı değil. Tint 2,8 / 1,55 yeni albedoyla patlar → ~0,85–1,0 / 0,6.
2. **Işık odanın tonuyla boyanıyor.** Bizde her oda kor turuncusu; Ziggurat'ta 12 sıcak, 7 soğuk, 3 yeşil oda. Ana ışık ve ocak rengi biyomla değişmeli (katedral maviye çekilmesin, sıcak kalsın; kript mor, çan kulesi mavi, asit yeşili...).
3. **Odak arkada ortada.** 21/22 karede merkez kenardan parlak; bizde ocaklar kenarda, merkez koyu.
4. **Işık kaynağı görünür ve hacimli.** Kare başına ~3 görünür kaynak, hale %3–8; bizde 4 ocak küpü. Mobil için: 1 büyük emissive odak + en çok 2 eklemeli huzme konisi + 1–2 ışık cookie'si + toz. Volumetrik sis yalnız PC'de deneysel.
5. **Gökyüzü / okulus / üstten ışık.** Tepeden ışık yok, tavan kapalı küp. Açık avlu ve nef odalarında gökyüzü ya da okulus bandı Ziggurat'ın üst tonunu (%24) veriyor.
6. **Mimari sözdizimi.** Kemer, pilastır, korniş, basamak, galeri — bizde tüm sahne 19 `MakeBox`, dekor 4 quad.
7. **Sıfır prop.** Zincir, fıçı, sandık, sancak, moloz, sarmaşık, heykel, kabartma yok. Duvar önünde medyan 4 katman var (blok → korniş → kemer/pilastır → prop → sarkan öğe).
8. **Büyü yüzeye vuruyor.** Ziggurat'ta ışın taşı boyuyor, yansıma var; bizde 36 dokulu VFX paketi bağlanmayı bekliyor, ışık kaynağı görünmüyor.
9. **Parlak uçlar beyaza patlıyor.** Ziggurat'ta doygunluk parlaklıkla düşüyor; ACES → Neutral ton eşleme, bloom saçılma 0,50 → 0,58–0,62, clamp 6–8, bloom tint'i tema rünüyle boyamayı bırak.
10. **Ön plan silueti.** Büyük detaylı ön plan (heykel, sütun, silah) ve 5 derinlik düzlemi; doku gürültüsü değil, büyük siluet.

## 3. Grimdark'ı bu havaya serpiştirme — karar: Yön A

Dördü de Yön A'da birleşti: **parlaklık Ziggurat tabanı, karanlık ton ve detayda.**

- Taş soğuk kül/nötr (lit #5a6a78, gölge #2a3644), renk ışıktan gelir.
- Biyom başına tek hâkim ton; sıcak oda (katedral, kript) sıcak, soğuk oda (çan kulesi, zaman) mavi-mor, asit yeşili.
- Küçük ikincil aksan: patina #4f8f7a ya da sancak kırmızısı; demir #2a2320, eski tahta #4a3526, kemik #8a7f6c.
- Ortam ×0,60, sis 0,010–0,014, pozlama +0,5, vinyet 0,16.
- Ölçü hedefi: medyan 40–55, p90 ≥110, koyu %10–15, orta ton ≥%55, S 0,45–0,55, hale bandı %18–25, merkez/köşe 1,3–1,8.
- Yön B (koyu taban + Ziggurat huzmeleri, koyu %25–35) ikinci tercih; Yön C (bölge bazlı karışım) tutarsız → elendi.
- Not: düşmanlar Ziggurat'a bakılmaz; onların paleti bize özgü kalır.

## 4. Geometri yolu (odalar ve seed'den sonra)

- **Modüler kit:** KayKit Dungeon Remastered (CC0, 203 GLB / 208 OBJ, 88,7k üçgen, tek 1024² atlas, duvar 4×4×1 m + 8–9 cm gerçek kabartma). Mimari kabuğun ~%70'i. Atlas bizim palete boyanmalı (canlı/karton). Unity'de glTF importer yok → OBJ ya da glTFast.
- **Eksikler prosedürel oymayla:** sıva-altı-tuğla, sivri kemer, buz çıkıntısı, zincir, sarmaşık.
- **Dokuya:** blok içi taş tanesi, çatlak, kir, ahşap damarı, buz iç çatlağı (Parse'ın albedo + normal + grunge reçetesi hazır).
- Blender gerekmiyor.

## 5. Oda, kat, seed (Arda'nın yeni önceliği — Atlas notu)

- Bugün 30×30×9,5, kapı 3,8×4,2. Öneri: S 30, M 36, L 44, XL 52; geçit 12 m; tavan 12–14 m (S hariç), kapı 5–6 m.
- 6 oda arketipi: nef, avlu, köprü, katmanlı, sunak, kule — her biri soket tablosuyla (sütun/prop/ışık/doğuş/kaide yuvaları). Şartnamedeki 12 arketip ölçüsü esastır; Atlas'ın 6'sı bunun gruplanmış hali.
- **Seed →** arketip + prop paleti + ışık rengi + 1 hikâye kümesi (aynı seed aynı harita, kayıt v3'e yazılır).
- İlk katta aynı arketip en fazla 2 kez; 1. kat 6+ oda + boss; anahtar parçaları K1–2: 2, K3+: 3 + gizli oda.
- Kare bütçesi: 12–20 mimari modül, 8–15 kümeli prop, 6–10 ışık, 3–5 derinlik düzlemi, 1 odak; yürünebilir alan %60–70.

## 6. Uygulama sırası (ekip kararı)

1. **Şimdi (Unity):** büyük oda ölçüleri + seed'li kat üretimi + Faz A arketipleri (Kare Hücre, Uzun Salon, Sütun Ormanı); Dalga 2 albedo/normal/tint kalibrasyonu ve VFX paketi aynı turda.
2. **Sonra:** Faz B (Çukur, Teras, Galeri — zıplama/tırmanma), biyom ışık rengi, gökyüzü/okulus, görünür ışık kaynağı + huzme.
3. **Geometri:** KayKit kiti + prosedürel oyma + prop kümeleri, `ArenaBuilder` düz kutu → modüler duvar/kemer/sütun.
4. **Cila:** ton eşleme, bloom, ön plan siluetleri, tavan rölyefleri.
