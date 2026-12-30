# Dalga 28 — Yapay zekâ 3B adayları (Meshy/Tripo yerine ücretsiz Hunyuan3D-2.1)

Arda: "bence meshy tripo felan bi tane güzel promptla sen yaptır". Meshy ve Tripo hesap/kredi istiyor;
bizde hesap yok. Hugging Face Spaces'teki ücretsiz, anonim görselden-3B alanları denendi. Çalışan tek yol
`tencent/Hunyuan3D-2.1` şekil üretimi oldu; doku üretimi anonim kotaya takıldığı için doku referanstan
projeksiyon ya da prosedürel pişirildi. Üç aday çıktı: **tam zırhlı eldiven + ön kol**, **Kör Pala**,
**zırhlı iskelet şövalye**. Hiçbiri oyuna bağlanmadı.

## 1. Denenen servisler ve engeller

| Space | Uç | Sonuç |
| --- | --- | --- |
| `tencent/Hunyuan3D-2.1` | `/shape_generation` | **Çalıştı** (anonim, ZeroGPU) |
| `tencent/Hunyuan3D-2.1` | `/generation_all` (doku) | Engelli: "requested GPU duration (270s) is larger than the maximum allowed" |
| `microsoft/TRELLIS.2` | `/generate_glb` | Engelli: 360 sn |
| `prithivMLmods/TRELLIS.2-Text-to-3D` | `/generate_txt2img` | Engelli: 240 sn |
| `trellis-community/TRELLIS` | `/generate_and_extract_glb` | Kota yok: 120 sn istendi, 158 sn kaldı deniyor ama "exceeded" |
| `tencent/Hunyuan3D-2` | `/generation_all` | Bozuk: `name 'texgen_worker' is not defined` |
| `stabilityai/TripoSR` | — | RUNTIME_ERROR |
| `frogleo/Image-to-3D` | `/gen_shape` | Kuyruk dolu (60 sn GPU yok) |
| `jainarham/trellis-3d-api` | — | api_name uyuşmazlığı |

ZeroGPU kuyruğu zaman zaman "No GPU was available after 60s" veriyor; tekrar denemek gerekiyor. Anonim
"runs limit" birkaç denemeden sonra doluyor; şövalye şekli limit açıldığında (22:40) üretilebildi.
Kanıt logları `docs/art/ai3d/logs/`.

**Not:** Doku üreten uçlar (Hunyuan `/generation_all`, TRELLIS.2) anonim kullanılamıyor. Yani bu turdaki
modellerin dokusu **yapay zekâ dokusu değil**; ayrıntı `docs/art/ai3d/README.md`.

## 2. Adaylar ve ölçümler

Referanslar metin-görsel aracıyla (2048², açık gri stüdyo zemini, tek nesne) üretildi:
`docs/art/ai3d/refs/ref_gauntlet.png`, `ref_pala.png`, `ref_skeleton_knight.png`.

| Model | Ham yüz | Son yüz | Köşe | Doku | Boyut | Boyutlar (X×Y×Z) |
| --- | ---: | ---: | ---: | --- | ---: | --- |
| Kör Pala | 12.040 | **8.000** | 5.010 | 1024² albedo | 1,34 MB | 1,99 × 0,51 × 0,15 |
| Zırhlı eldiven + ön kol | 131.856 | **11.998** | 8.647 | 1024² albedo | 1,05 MB | 1,30 × 1,98 × 1,34 |
| İskelet şövalye | 79.174 | **10.000** | 7.925 | 1024² albedo | 1,61 MB | 0,57 × 0,85 × 0,47 |

Üçü de mobil bütçenin (≤8–15k yüz) içinde. Önizlemeler `docs/art/ai3d/preview/`
(`raw_*` ham şekiller, `*_ai3d.png` dokulu adaylar).

- **Pala:** en iyi sonuç. Silüet referansla aynı yönde (ağız solda, kabza sağda); kararmış çelik bıçak,
  pirinç balçak, deri kabza ve kabza topuzu referanstan birebir projekte oldu. Bıçak sırtındaki açık
  renkli aşınma lekeleri referansın parlama noktalarından geliyor; biraz yamalı duruyor.
- **Eldiven:** Hunyuan mesh'i gerçekten parmaklı bir tam zırhlı eldiven + vambrace üretti (ham önizlemede
  parmaklar, manşet ve bilek ayrı okunuyor). Doku prosedürel: kararmış çelik, el üstü deri panel, plaka
  olukları, pirinç halkalar. Pirinç halkalar ön kolda kısa çizgiler gibi görünüyor (halka profili dar).
  Tek parça statik mesh; **rigsiz**, parmaklar hareket etmez.
- **İskelet şövalye:** şekil A-pozda, taç ve zırh silüeti iyi. Hunyuan 2×2'lik düz taban plakasını ayrı
  bileşen olarak eklemiş, atıldı. 10k yüzde doku referans projeksiyonundan geldiği için yamalı; bonus aday.

## 3. Unity vitrin kareleri (`docs/reviews/wave28/`)

`AutoShot`'a `-hexmode ai3d` eklendi (`AutoShot.cs` → `AI3DShots`). GLB + albedo
`unity/Assets/Resources/AI3D/` altında; modeller kameraya ebeveynli sergileniyor, 0,8 cd'lik küçük bir
ana ışıkla aydınlatılıyor (sahne ışığına dokunulmadı, `showcaseMul=0,92`, tema 1).

| Kare | Ne gösteriyor |
| --- | --- |
| `ai3d_1_gauntlet_dark.png` | Eldiven adayı tek başına, karanlık ışıkta |
| `ai3d_2_pala_dark.png` | Pala adayı tek başına |
| `ai3d_3_gauntlet_vs_hands.png` | AI eldiven (sol) mevcut ellerle (sağ) aynı karede |
| `ai3d_4_pala_vs_pala.png` | AI pala (sol) mevcut eldeki palayla |
| `ai3d_5_both_hud.png` / `ai3d_6_both_nohud.png` | İkisi birlikte, HUD'lu ve HUD'suz |
| `ai3d_7_knight_dark.png` | İskelet şövalye sahnede, zeminde |

Işık ölçümü (`w3s.py`, HUD maskeli):

| Kare | medyan | p90 | koyu<40 | >220 |
| --- | ---: | ---: | ---: | ---: |
| ai3d_1_gauntlet_dark | 43,5 | 128,1 | %44,8 | %1,12 |
| ai3d_2_pala_dark | 43,5 | 123,7 | %44,6 | %1,09 |
| ai3d_3_gauntlet_vs_hands | 43,8 | 126,7 | %44,6 | %1,24 |
| ai3d_4_pala_vs_pala | 43,2 | 126,1 | %44,9 | %1,18 |
| ai3d_5_both_hud | 43,1 | 125,2 | %45,3 | %1,16 |
| ai3d_6_both_nohud | 44,4 | 125,6 | %42,7 | %1,07 |
| ai3d_7_knight_dark | 42,5 | 126,0 | %46,5 | %1,08 |

Karanlık denge korunuyor (medyan 42,5–44,4; Dalga 27 eller kareleriyle aynı bant).

## 4. Mevcut ellerle karşılaştırma

`ai3d_3` ve `ai3d_6` karelerinde fark net: mevcut viewmodel kolları ince, benekli/tek renk tüp gibi
dururken AI eldiveni gerçek parmak boğumları, plaka kalınlığı, manşet ve pirinç detayıyla zırhlı bir el
gibi okunuyor. AI pala da mevcut paladan daha hacimli ve kesici profili daha inandırıcı.

Buna karşılık AI eldiveni **tek parça, statik, rigsiz**: oyundaki `HandsModel`/`ViewmodelRig` API'si
(idle, yürü, savur, blok, cast, hasar sarsıntısı) doğrudan bağlanamaz. Şu an için iki kullanım yolu var:

1. **Sabit tutuş pozu olarak bağlama:** eldiveni tek parça olarak sağ ele koyup palayı ayrı mesh olarak
   kabzaya hizalamak; savurma/blok hareketi tüm eldiven-pala grubunu döndürerek yapılır. Parmaklar
   kıvrık ve sabit olduğu için yürürken/büyüde sorun çıkmaz, ama blok/cast gibi parmak değişimi yok.
2. **Referans/ölçü olarak kullanma:** bu meshleri Dalga 27'deki rigli elin oran ve detay hedefi yapmak.

## 5. Açıklar

- Doku AI değil: Hunyuan'ın doku ucu ve TRELLIS.2 anonim ZeroGPU kotasına takıldı; albedo referans
  projeksiyonu ya da prosedürel. Normal/AO/roughness haritası yok.
- Eldiven tek parça statik mesh; riglenemez, parmaklar hareket etmez.
- Pala dokusunda referansın parlama noktaları açık yamalar bırakıyor.
- İskelet şövalye 10k yüzde kaba ve doku yamalı; düşman gövdesi için henüz kullanılabilir değil.
- Oyuna bağlanmadı; yalnız `AutoShot -hexmode ai3d` vitrini ve `Resources/AI3D/` altındaki dosyalar.
- Lisans: Hunyuan3D-2.1 `tencent-hunyuan-community`. Oyuna girmeden önce ticari kullanım şartları
  okunmalı.

## 6. Öneri

Pala ve eldiven adayları Dalga 27'nin mevcut ellerine göre belirgin bir sıçrama. En pratik sonraki adım:
eldiveni sabit sağ-el pozu olarak `HandsModel`'e alternatif doku/mesh katmanı yapmak (pala ayrı, mevcut
savurma animasyonu tüm grubu döndürsün) ve mevcut pala dokusunu AI palanın oranlarıyla birleştirmek.
Bunun için Arda'nın onayı gerekiyor; bu turda oyuna bağlanmadı.

> **Dalga 30 notu:** Arda'nın 30 Aralık 22:59 kararıyla AI eldiveni, pala adayı ve iskelet şövalye
> kullanılmıyor; oyuna bağlanmadı. `unity/Assets/Resources/AI3D/` (7,0 MB) ve `AutoShot` içindeki
> `ai3d` modu / `SpawnAI3D` / `AI3DKeyLight` / `AI3DShots` projeden tamamen kaldırıldı. Eller Dalga
> 27'deki rigli Drillimpact PSX First Person Arms (CC0) modeliyle kalıyor. Bu dosya tarihsel kayıttır.
