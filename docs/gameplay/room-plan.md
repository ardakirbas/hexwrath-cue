# Hexwrath — Kat ve oda planı (dallanan harita)

Her kat bir **düğüm grafiğidir**: başlangıç odası → birkaç katman savaş odası (dallanır, birleşir) → Muhafız (boss).
Oyuncu her odada **2–3 kapıdan** birini seçer; kapılar hedef odanın türünü (ikonuyla) gösterir. Geri dönüş serbesttir:
ziyaret edilmiş odaya geri yürüyüp başka dalı seçebilir. Özel odalar (Sunak, Ocak, Bedel, Gizli) **yan dalda,
çıkmaz sokakta** durur: girip almak 1 oda zaman kaybettirir, ama ödülü kaçırmak istemezsin.

Kaynak: Arda'nın yönü (22:42) — kat başına oda sayısı artsın (K1 ≈ 7, sonra her kat +1), tek yönlü sıra olmasın,
Isaac/Ziggurat tarzı dallanan harita. Bu dosya örnek şablonlardır; Unity tarafı aynı kurallarla tohumlu (seeded) üretir.

## 1. Kurallar

| Kural | Değer |
|---|---|
| Kat başına oda | K1: 7, sonra her kat +1 → K9: 15 (başlangıç ve boss dahil) |
| Savaş odası oranı | Toplamın **%57–73'ü** (K1 4/7, K9 11/15); her zaman çoğunluk |
| Özel oda sayısı | K1–K4: **1**, K5–K9: **2**; asla iki özel oda yan yana / aynı dalda |
| Özel oda yeri | Her zaman savaş odasının **yan dalı (çıkmaz)**; ana yolda özel oda yok |
| Özel oda sırası | Sunak → Ocak → Gizli → Bedel → (Sunak + Gizli) → (Bedel + Ocak) → … döngüsü; K5'ten sonra her katta bir "armağan" (Sunak/Gizli) + bir "bedel" (Ocak/Bedel) çifti |
| Katman sayısı | Savaş katmanı sayısı: K1 3, K2 3, K3 3, K4 4, K5 4, K6 4, K7 4, K8 5, K9 5 (+ başlangıç ve boss katmanı) |
| Katman genişliği | 1 → 3 düğüm; katman ortasına doğru genişler (elmas/soğan biçimi) |
| Kapı sayısı | Bir odadan **en fazla 3** ileri kapı + geri dönüş kapısı (hepsi değil, komşu düğümler) |
| Bağlantı kuralı | Her düğüm sonraki katmandaki 1–2 komşuya bağlanır; her düğümün en az 1 öncülü olur (çıkmaz sadece özel odalar) |
| Katman atlama | Yok: kapı yalnız bir sonraki katmana açılır. Özel odadan dönüş, bağlı olduğu savaş odasına olur |
| Boss | Son katman tek düğüm (Muhafız); son savaş katmanındaki tüm düğümler boss'a bağlanır |
| Döngü (loop 2+) | Her katmanın genişliği +1 (en fazla 4), özel oda sayısı aynı kalır; kapı sayısı yine en fazla 3 |
| Tohum | Kat tohumu (`floorSeed`) grafiği belirler: şablonlardan biri seçilir, katman içi sıra ve özel oda tipi karıştırılır; aynı tohum aynı haritayı verir |

### Kapı yönleri ve işaretler

- **Yön ataması:** odanın kuzey duvarı ileriki katmanın "orta" hedefine, batı duvarı sol hedefe, doğu duvarı sağ hedefe
  gider. Yan dal (özel oda) her zaman doğu ya da batı duvarında, ayrı bir kapı olarak durur. Güney duvarı = geri dönüş kapısı
  (ziyaret edilmiş komşuya açılır; kilitlenmez, kapanmaz).
- **Kapı işareti:** kapı çerçevesinin üstündeki bronz plakada hedef odanın ikonu (aşağıdaki mini harita ikonlarıyla aynı çizim),
  altında hedefin öz rengi ince bir rün çizgisi. Özel oda kapıları ek olarak kenarında küçük bir ◆ taşır.
- **Kilitli kapı:** yalnız henüz açılmamış hedef (savaş odası temizlenmeden sonraki kapılar kilitlidir); kilitli kapıda ikon
  `states.locked` #4f485c tonunda, açıldığında `bronzeLight` #d8b184'e döner.

## 2. Kat özeti

| Kat | Tema | Oda | Savaş | Özel | Özel odalar | Katman genişlikleri (savaş) |
|---|---|---:|---:|---:|---|---|
| 1 | KÜLLÜ KATEDRAL | 7 | 4 | 1 | Sunak | 1-2-1 |
| 2 | ZİNCİRLİ MAHZEN | 8 | 5 | 1 | Ocak | 2-2-1 |
| 3 | DONMUŞ ÇAN KULESİ | 9 | 6 | 1 | Gizli | 2-2-2 |
| 4 | YÜZEN KEMİK KÖPRÜLERİ | 10 | 7 | 1 | Bedel | 2-3-2 |
| 5 | ASİT KUYUSU | 11 | 7 | 2 | Sunak, Gizli | 2-3-2 |
| 6 | ZAMAN ÇÖKÜĞÜ | 12 | 8 | 2 | Ocak, Bedel | 3-3-2 |
| 7 | KÜLLÜ KATEDRAL II | 13 | 9 | 2 | Sunak, Gizli | 3-3-3 |
| 8 | ZİNCİRLİ MAHZEN II | 14 | 10 | 2 | Ocak, Bedel | 3-3-3-1 |
| 9 | DONMUŞ ÇAN KULESİ II | 15 | 11 | 2 | Sunak, Gizli | 3-3-3-2 |

Not: K7–K9 temaları döngü adıyla ("II") aynı biyomu tekrar kullanır; boss türü kat numarasına göre belirlenir
(K1–K4, K7–K10 → Kül Muhafızı; K5 → Asit Kolosu; K6 → Zaman Hükümdarı; K11+ döngüde aynı sıra).

## 3. Kat düğüm grafikleri (K1–K9)

Ok: `-->` ileri kapı, `-.->` yan dal (özel oda, çıkmaz). `S` = Savaş, `A` = Sunak, `D` = Bedel, `O` = Ocak, `G` = Gizli,
`B` = Başlangıç, `M` = Muhafız. Düğüm adının yanındaki sayı yalnız okumayı kolaylaştırır (aynı katman içindeki sıra).
Soldan sağa sütunlar katmanlardır; aynı sütundaki düğümler aynı katmandadır.

### Kat 1

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  M["Muhafız (boss)"]
  A1["Sunak 1"]
  B --> S1
  S1 --> S2
  S1 --> S3
  S2 --> S4
  S3 --> S4
  S2 -.-> A1
  S4 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş |
| S1 Savaş | S2 Savaş, S3 Savaş |
| S2 Savaş | S4 Savaş, A1 Sunak |
| S3 Savaş | S4 Savaş |
| S4 Savaş | M Muhafız |

### Kat 2

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  M["Muhafız (boss)"]
  O1["Ocak 1"]
  B --> S1
  B --> S2
  S1 --> S3
  S1 --> S4
  S2 --> S4
  S3 --> S5
  S4 --> S5
  S4 -.-> O1
  S5 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş |
| S1 Savaş | S3 Savaş, S4 Savaş |
| S2 Savaş | S4 Savaş |
| S3 Savaş | S5 Savaş |
| S4 Savaş | S5 Savaş, O1 Ocak |
| S5 Savaş | M Muhafız |

### Kat 3

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  M["Muhafız (boss)"]
  G1["Gizli 1"]
  B --> S1
  B --> S2
  S1 --> S3
  S1 --> S4
  S2 --> S4
  S3 --> S5
  S4 --> S5
  S4 --> S6
  S3 -.-> G1
  S5 --> M
  S6 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş |
| S1 Savaş | S3 Savaş, S4 Savaş |
| S2 Savaş | S4 Savaş |
| S3 Savaş | S5 Savaş, G1 Gizli |
| S4 Savaş | S5 Savaş, S6 Savaş |
| S5 Savaş | M Muhafız |
| S6 Savaş | M Muhafız |

### Kat 4

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  S7["Savaş 7"]
  M["Muhafız (boss)"]
  D1["Bedel 1"]
  B --> S1
  B --> S2
  S1 --> S3
  S1 --> S4
  S2 --> S4
  S2 --> S5
  S3 --> S6
  S4 --> S6
  S4 --> S7
  S5 --> S7
  S7 -.-> D1
  S6 --> M
  S7 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş |
| S1 Savaş | S3 Savaş, S4 Savaş |
| S2 Savaş | S4 Savaş, S5 Savaş |
| S3 Savaş | S6 Savaş |
| S4 Savaş | S6 Savaş, S7 Savaş |
| S5 Savaş | S7 Savaş |
| S6 Savaş | M Muhafız |
| S7 Savaş | D1 Bedel, M Muhafız |

### Kat 5

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  S7["Savaş 7"]
  M["Muhafız (boss)"]
  A1["Sunak 1"]
  G1["Gizli 1"]
  B --> S1
  B --> S2
  S1 --> S3
  S1 --> S4
  S2 --> S4
  S2 --> S5
  S3 --> S6
  S4 --> S6
  S4 --> S7
  S5 --> S7
  S3 -.-> A1
  S7 -.-> G1
  S6 --> M
  S7 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş |
| S1 Savaş | S3 Savaş, S4 Savaş |
| S2 Savaş | S4 Savaş, S5 Savaş |
| S3 Savaş | S6 Savaş, A1 Sunak |
| S4 Savaş | S6 Savaş, S7 Savaş |
| S5 Savaş | S7 Savaş |
| S6 Savaş | M Muhafız |
| S7 Savaş | G1 Gizli, M Muhafız |

### Kat 6

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  S7["Savaş 7"]
  S8["Savaş 8"]
  M["Muhafız (boss)"]
  O1["Ocak 1"]
  D1["Bedel 1"]
  B --> S1
  B --> S2
  B --> S3
  S1 --> S4
  S2 --> S4
  S2 --> S5
  S3 --> S5
  S3 --> S6
  S4 --> S7
  S5 --> S7
  S5 --> S8
  S6 --> S8
  S6 -.-> O1
  S8 -.-> D1
  S7 --> M
  S8 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş, S3 Savaş |
| S1 Savaş | S4 Savaş |
| S2 Savaş | S4 Savaş, S5 Savaş |
| S3 Savaş | S5 Savaş, S6 Savaş |
| S4 Savaş | S7 Savaş |
| S5 Savaş | S7 Savaş, S8 Savaş |
| S6 Savaş | S8 Savaş, O1 Ocak |
| S7 Savaş | M Muhafız |
| S8 Savaş | D1 Bedel, M Muhafız |

### Kat 7

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  S7["Savaş 7"]
  S8["Savaş 8"]
  S9["Savaş 9"]
  M["Muhafız (boss)"]
  A1["Sunak 1"]
  G1["Gizli 1"]
  B --> S1
  B --> S2
  B --> S3
  S1 --> S4
  S2 --> S4
  S2 --> S5
  S3 --> S5
  S3 --> S6
  S4 --> S7
  S5 --> S7
  S5 --> S8
  S6 --> S8
  S6 --> S9
  S5 -.-> A1
  S9 -.-> G1
  S7 --> M
  S8 --> M
  S9 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş, S3 Savaş |
| S1 Savaş | S4 Savaş |
| S2 Savaş | S4 Savaş, S5 Savaş |
| S3 Savaş | S5 Savaş, S6 Savaş |
| S4 Savaş | S7 Savaş |
| S5 Savaş | S7 Savaş, S8 Savaş, A1 Sunak |
| S6 Savaş | S8 Savaş, S9 Savaş |
| S7 Savaş | M Muhafız |
| S8 Savaş | M Muhafız |
| S9 Savaş | G1 Gizli, M Muhafız |

### Kat 8

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  S7["Savaş 7"]
  S8["Savaş 8"]
  S9["Savaş 9"]
  S10["Savaş 10"]
  M["Muhafız (boss)"]
  O1["Ocak 1"]
  D1["Bedel 1"]
  B --> S1
  B --> S2
  B --> S3
  S1 --> S4
  S2 --> S4
  S2 --> S5
  S3 --> S5
  S3 --> S6
  S4 --> S7
  S5 --> S7
  S5 --> S8
  S6 --> S8
  S6 --> S9
  S7 --> S10
  S8 --> S10
  S9 --> S10
  S6 -.-> O1
  S8 -.-> D1
  S10 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş, S3 Savaş |
| S1 Savaş | S4 Savaş |
| S2 Savaş | S4 Savaş, S5 Savaş |
| S3 Savaş | S5 Savaş, S6 Savaş |
| S4 Savaş | S7 Savaş |
| S5 Savaş | S7 Savaş, S8 Savaş |
| S6 Savaş | S8 Savaş, S9 Savaş, O1 Ocak |
| S7 Savaş | S10 Savaş |
| S8 Savaş | S10 Savaş, D1 Bedel |
| S9 Savaş | S10 Savaş |
| S10 Savaş | M Muhafız |

### Kat 9

```mermaid
flowchart LR
  B["Başlangıç"]
  S1["Savaş 1"]
  S2["Savaş 2"]
  S3["Savaş 3"]
  S4["Savaş 4"]
  S5["Savaş 5"]
  S6["Savaş 6"]
  S7["Savaş 7"]
  S8["Savaş 8"]
  S9["Savaş 9"]
  S10["Savaş 10"]
  S11["Savaş 11"]
  M["Muhafız (boss)"]
  G1["Gizli 1"]
  A1["Sunak 1"]
  B --> S1
  B --> S2
  B --> S3
  S1 --> S4
  S2 --> S4
  S2 --> S5
  S3 --> S5
  S3 --> S6
  S4 --> S7
  S5 --> S7
  S5 --> S8
  S6 --> S8
  S6 --> S9
  S7 --> S10
  S8 --> S10
  S8 --> S11
  S9 --> S11
  S6 -.-> G1
  S8 -.-> A1
  S10 --> M
  S11 --> M
```

| Düğüm | Çıkış kapıları (hedef) |
|---|---|
| B Başlangıç | S1 Savaş, S2 Savaş, S3 Savaş |
| S1 Savaş | S4 Savaş |
| S2 Savaş | S4 Savaş, S5 Savaş |
| S3 Savaş | S5 Savaş, S6 Savaş |
| S4 Savaş | S7 Savaş |
| S5 Savaş | S7 Savaş, S8 Savaş |
| S6 Savaş | S8 Savaş, S9 Savaş, G1 Gizli |
| S7 Savaş | S10 Savaş |
| S8 Savaş | S10 Savaş, S11 Savaş, A1 Sunak |
| S9 Savaş | S11 Savaş |
| S10 Savaş | M Muhafız |
| S11 Savaş | M Muhafız |

## 4. Ziggurat'tan alınacak dersler (kısa)

1. **Harita baştan görünür, sır sadece içeriktedir:** oyuncu tüm katın düğümlerini ve türlerini görür; "bu dalda ne var"
   sorusu plan yapmayı sağlar. Bizde ikonlar hedefi söyler, ödülün tam içeriği (hangi eser / hangi bedel) odada belli olur.
2. **Kısa kat, çok seçim:** 4–6 adımlık, 7–15 odalı katlar; her kat bir oturuşta biter. Uzun koridor değil, her adımda
   2–3 kapı tercihi.
3. **Yan dallar "açgözlülük vergisi":** özel oda ana yoldan 1 adım sapar; almak için 1 oda fazla oynamayı kabul edersin.
4. **Geri dönüş bedava:** dallanan yapıda geri yürümek ceza değil; kapılar kapanmaz, sadece temizlenmiş odalar sessizleşir.
5. **Boss kapısı son katmanda herkese açık:** tüm yollar boss'a çıkar, ama hangi yolla gittiğin ödülünü değiştirir.
6. **Kat bittiğinde ilerleme kalıcı:** kazanılan öz/form/mühür bir sonraki kata taşınır; kat planı sadece "nereden geçtin"i değiştirir.

## 5. Mini harita ikonları

Tek renk silüet, `icons.tint` #f4ecdf (Unity'de `Image.color` ile durum rengine boyanır). Ölçü: harita düğümü 40×40 px
(844×390'da 32 px), kapı plakası 24 px, seçili oda başlıkta 48 px. Aynı çizim hem mini haritada hem kapı plakasında kullanılır.

| Oda türü | İkon çizimi | Ne gösterir | Dosya (`icons/` altında) |
|---|---|---|---|
| Savaş | Çapraz iki kılıç | Standart savaş odası | `map/map_combat.png` |
| Sunak | Alev çanağı / sunak taşı | Öz, Form, Mühür seçimi (armağan) | `map/map_altar.png` |
| Bedel | Damlayan kalp / kan damlası | Lanetli anlaşma | `map/map_deal.png` |
| Ocak | Örs + çekiç | Kor ile yükseltme | `map/map_forge.png` |
| Gizli | Anahtar | Nadir eser | `map/map_secret.png` |
| Muhafız | Taçlı kurukafa | Boss | `map/map_boss.png` |
| Başlangıç | Kemerli kapı + yukarı ok | Katın başladığı oda | `map/map_start.png` |

Durum renkleri (`palette.json`):

| Durum | Renk | Ek işaret |
|---|---|---|
| Mevcut oda | `gold` #ffd97d | Altın hale, ikon 48 px |
| Açık komşu (gidilebilir) | `bronzeLight` #d8b184 | Bronz çerçeve |
| Ziyaret edilmiş | `muted` #a79a9d | %60 opaklık, çerçeve yok |
| Kilitli / bilinmeyen | `locked` #4f485c | Kilit noktası |
| Özel oda vurgusu | öz rengi (Sunak `light`, Bedel `blood`, Ocak `ember`, Gizli `void`) | İkonun yanında küçük ◆ |
| Boss | `bossHigh` #ff7a33 | Düğümün çevresinde çift halka |

İşaret dosyaları (`icons/map/`, 64×64): `mark_boss.png` (boss düğümü çevresinde çift halka + elmas), `mark_lock.png` (kilitli düğümün ortasında asma kilit), `mark_elite.png` (elit düşmanın baş üstünde altın taç).
Mini harita yerleşimi: ekranın sol üst köşesi (HUD can barının altı, 844×390'da 150×110 px panel, `panel` #141018 %80 opak);
katmanlar yatay, düğümler arası 22 px, bağlantı çizgileri `line` (bronz %28). Harita dokunmayla açılıp kapanır (tek dokunuş:
aç/kapa, seçili düğüm büyür).

## 6. Pedestal görsel dili (Sunak, Bedel, Gizli, Ocak, Boss ödülü)

Seçimler artık panel listesi değil, **odanın içinde yan yana duran taş kaideler**. Oyuncu birine yaklaşıp dokunarak seçer;
diğerleri söner. Seçenek sayısı 2–4 arası (K1–K4 Sunak: 3 seçenek; Bedel: 3 bedel + Reddet = 4; Gizli: 2–3; Boss ödülü: 3).

| Öğe | Görsel | Renk |
|---|---|---|
| Kaide gövdesi | Sekizgen taş sütun, 0,9 m yüksek, 0,55 m çap; hafif çatlak | `panel2` #1b1520, gölge `bgDeep` #050406 |
| Üst tabla | 0,7 m çapında yuvarlak taş disk, kenarı eğimli | `stageCenter` #2c2024 |
| Çerçeve | Tablanın çevresinde ince paslı bronz halka + 4 perçin | `bronze` #a47c53, üst ışık `bronzeLight` #d8b184 |
| Rün oluğu | Gövdede dikey oyulmuş rün çizgisi, tabladan zemine | Boşta `ember` #ffb36e %40 parlaklık; seçilince `gold` #ffd97d |
| Seçenek ikonu | Tablanın 0,45 m üstünde yüzen silüet (billboard), hafif salınım ±0,03 m | İkon rengi tür rengi; altın halo seçilince |
| Işık | Tablanın üstünde küçük nokta ışık (mobilde gölge yok) | Tür rengi, yoğunluk 1,2 |
| Seçim halesi | Tabla çevresinde 0,9 m yarıçaplı yatay halka, 0,25 sn'de büyür | `gold` #ffd97d, dış kenar `ember` #ffb36e |
| Sönme | Seçilmeyen kaidelerin rünü ve ikonu 0,6 sn'de söner, kaide `locked` #4f485c'ye çekilir | `locked` #4f485c |

Tür ikonları (`docs/ui-mockups/icons/pedestal/`, 128×128 tek renk silüet):

| Dosya | Anlam | Kullanıldığı yer |
|---|---|---|
| `gift.png` | Armağan — kutsal çanak içinde yükselen alev/ışık | Sunak kaidesinin tepesi (seçenek ikonu öz/form/mühür ikonuna döner) |
| `pact.png` | Bedel — kırık halka içinde damla | Bedel odası kaideleri (seçenek ikonu bedelin kendi rünü) |
| `forge.png` | Ocak — örs üstünde çekiç | Ocak tezgahı ve "Döv" kaidesi |
| `refuse.png` | Reddet — içi boş daireyi kesen çapraz çizgi (yasak işareti) | Bedel odasındaki "Reddet" kaidesi |

Seçenek ikonları: mevcut `essence_*.png`, `form_*.png`, `form_<seal>.png` (mühürler form_ önekiyle) kullanılır; eser ve bedel
seçenekleri için oda türü ikonu (`gift`/`pact`) + altında tek kelime etiket (ör. "KEMİK ZIRH") kullanılır, yeni ikon çizilmedi.

Ölçüler (yatay 844×390 taban):

| Öğe | 1600×900 | 1280×800 | 844×390 |
|---|---|---|---|
| Kaide yüksekliği (dünya) | 0,9 m | 0,9 m | 0,9 m |
| Ekranda kaide boyu | ~190 px | ~180 px | ~96 px |
| İkon (billboard) | 72 px | 64 px | 44 px |
| Seçim halesi çapı | 150 px | 140 px | 84 px |
| Kaideler arası boşluk | 1,8 m | 1,8 m | 1,5 m (4 kaide 844 px'e sığar: 4×0,9 m + 3×1,5 m ≈ 8,1 m) |
| Etkileşim mesafesi | 2,2 m | 2,2 m | 2,4 m (parmakla dokunma toleransı) |
| Yaklaşma ipucu | 28 px "Seç" etiketi, `gold` | 26 px | 20 px |

Etkileşim kuralı: oyuncu 2,2 m içindeki kaideye bakınca çerçeve `bronzeLight`'e parlar ve ipucu çıkar; dokununca seçim
uygulanır, seçilen kaidede altın hale 0,25 sn'de açılır, diğerleri 0,6 sn'de söner; 1,2 sn sonra odadan çıkış kapısı açılır.
Bedel odasında "Reddet" de bir kaidedir ve seçilince +15 can verir. Sunak'ta 1 kez seçim yapılır, sonra tüm kaideler söner.
