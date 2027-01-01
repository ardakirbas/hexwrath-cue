# Dalga 2 — eller, Kör Pala ve sol el büyü küresi (materyal / renk / doku cilası)

Önizleme: `docs/art/hands/wave2_hands_preview.png` (üretici: `wave2_preview.py`).
**Bu sayfa simülasyondur** — Unity bu ortamda çalışmadığı için görseller `HandsModel.cs`'teki değerlerin
CPU'da aynı sayılarla ışıklandırılmış halidir (Lambert + Blinn-Phong, VmKey/VmRim, düşük ortam; küre için
URP/Lit çekirdek + `halo_soft.png` alfa profiliyle iki eklemeli kuad). Ton eşleme ve bloom yok.
Gerçek kare ölçümü bulut hattında yapılmalı.

## 1 · Eller (D32)

Ölçülen sorun: `d32_hand_albedo` üst yarı soğuk-gri eldiven (sRGB 65,68,75), alt yarı kahve sargı (58,53,48).
Eski `_BaseColor` (0,80 · 0,68 · 0,58) ikisini de turuncu-kahve kütleye çeviriyordu; `d32_hand_normal`
saf yüksek frekans gürültüydü (ortalama eğim 26,7°) ve BumpScale 0,45 ile kürk gibi titriyordu; mavi kenar
ışığıyla birleşince sol elde mor-mavi leke oluşuyordu.

Değişenler (`HandsModel.ApplyD32HandLook`):
- `_BaseColor` → (0,95 · 0,98 · 1,03): nötr-soğuk, hafif açık; eldiven sRGB ~(64,67,76), sargı ~(58,54,51).
  Sıcak ocak ışığı (VmKey) rengi zaten ısıtıyor, tint'in ısıtmasına gerek yok.
- `_Metallic` 0 (ORM.r ~0,02 — eski kod da 1×0,02 veriyordu, davranış aynı), `_Smoothness` 1,0.
- Normal: yeni `d32_hand_normal_leather.png` (1024², ortalama eğim 7,7°, p95 17,3°) + `_BumpScale` 0,95.
  Dosya yoksa eski harita 0,20 BumpScale ile kullanılır (kod geriye düşer).
- `d32_hand_orm.png` A (smoothness) kanalı gama 0,78 ile 0,32 → 0,41 (ortalama 80,9 → 103,5).
  R (metalik) ve G (AO) değişmedi. Orijinal: `docs/art/hands/backup/d32_hand_orm_orig.png`.
  Üretici: `lift_hand_orm_smoothness.py`.
- Yeni normal haritası üreticisi: `make_leather_normal.py` (FFT periyodik, tohum 3312).

Not: URP/Lit smoothness'i kırpmaz — `perceptualRoughness = 1 - s`, `roughness = (1-s)²`. 1'in üstünde
değer geri katlanır (1,3 → 0,7 gibi), bu yüzden `_Smoothness` daima 0..1, istenen değer dokuda ayarlanır.

## 2 · Kör Pala (D32)

Ölçülen sorun: çelik dokusu koyu (sRGB 49,50,56 → doğrusal 0,030), eski tint 0,46 onu 0,014'e indiriyordu;
etkin metalik 0,86×0,38 = 0,33, smoothness 0,40×0,55 = 0,22 → gövde karede zifiri silüet. Balçak ise
emissive (0,055 · 0,040 · 0,018) ile neon turuncu-altın parlıyordu.

Değişenler (`HandsModel.TunePalaMaterial` / `SetPalaEmission`):

| Malzeme | Tint (eski → yeni) | Metalik (etkin) | Smoothness (etkin) | Emissive (eski → yeni) |
|---|---|---|---|---|
| Çelik gövde | (0,46,0,48,0,53) → (1,85,1,92,2,00) | 0,33 → 0,17 | 0,22 → 0,40 | — → (0,010,0,012,0,016) |
| Ağız şeridi | (1,1,1) → (0,95,0,99,1,08) | 0,93 → 0,51 | 0,62 → 0,62 | (0,110,0,100,0,080) → (0,075,0,081,0,094) |
| Balçak (pirinç) | (1,1,1) → (0,58,0,78,1,30) | 0,78 → 0,31 | 0,43 → 0,40 | (0,055,0,040,0,018) → (0,022,0,018,0,010) |
| Kabza derisi | (1,1,1) → (0,78,0,83,0,92) | 0 → 0 | 0,26 → 0,26 | — → — |

- Çelik albedo ortalama sRGB (32,34,40) → (68,71,81): gövde koyu ama silüet değil, soğuk çelik.
- Metalik düşüşü difüz payı artırır (viewmodelde ortam yansıması zayıf, metalik yüzey yalnız dar spekülar gösterir).
- Balçak tint'i R↓ B↑ → doku (115,87,43) sRGB (89,77,50) eski bronza iner; emissive ~2,5× düşürüldü, bloom eşiği (≈1,15) altında.
- Ağız şeridi siluette ince soğuk çizgi olarak kalır (emissive bloom altı, metalik 0,51).

## 3 · Sol el büyü küresi

Ölçülen sorun: `Greybox_Fx` (URP/Lit, opak, `_EmissionColor` 2,2) kopyasına emissive `hot × intensity`
(0,35–2,6) yazılıyordu → merkez beyaza kırpılıyor, kenarı sert, düz leylak-beyaz disk gibi okunuyordu.

Değişenler (`BuildOrb`, yeni `BuildOrbHalo`, `UpdateOrb`, yeni `UpdateOrbHalo`):
- Çekirdek: `_BaseColor` = öz renginin koyu tonu (`leftCastColor × 0,30` ile `hot` arası %35), `_Smoothness` 0,55,
  emissive = `hot × intensity × 0,55` (sakin atışta ~0,5 → kırpılmaz; parlama anında ~1,3 → bloom).
- Hale: `palette.vfxAdditive` klonu + `Resources/Art/Light/halo_soft.png`, "CastOrbHalo" altında iki kuad
  (`Outer`, `Inner`), ViewLayer, gölge yok, collider yok. Küre opak olduğu için kuad her karede kameraya
  çevrilir (billboard) ve küre merkezinden kamera yönünde `0,55 × çap` öne itilir; parmaklar ZTest ile haleyi keser.
- Ölçek: dış hale `çap × (2,30 + 1,00·flare + 0,35·k)`, iç hale `çap × (1,15 + 0,65·flare)`, ikisi de `pulse` ile.
- Renk: dış hale öz rengi (flare'de %20 beyaz), kazanç `0,42 + 0,38k + 0,30flare + 0,12settle`, alfa 0,80–1,0;
  iç hale beyaza çalan sıcak merkez (0,55 + 0,35·flare), kazanç `0,28 + 0,30k + 0,34flare + 0,08settle`, alfa 0,85.
- Çekirdek `hot` sakin atışta neredeyse saf öz rengi (0,08 beyaz), flare'de beyaza çalar.
- `leftCastColor` akışı ve `UpdateOrb(k, flare, settle)` çağrısı değişmedi; küre hâlâ yalnız atış/sönüm penceresinde görünür.

## 4 · Viewmodel ışıkları (`ViewmodelRig.BuildViewLights`)

- VmKey (1 · 0,90 · 0,78) → (1 · 0,94 · 0,86); VmRim (0,60 · 0,71 · 0,94) → (0,70 · 0,77 · 0,90). Şiddetler aynı.
  Sıcak anahtar + doygun mavi kenar, sıcak albedo ile birleşince elleri turuncu kütle ve mor lekeye çeviriyordu.

## Doğrulama

- Derleme: tüm `Assets/Scripts` geçici projede `dotnet build` (netstandard2.1, Unity 6000.7.1f1 DLL'leri) → 0 hata, 0 uyarı.
  (Aynı ağaçta çalışan başka bir görevin yarım `ArenaBuilder.cs`'i 5 hata veriyor; HEAD sürümüyle 0 hata.)
- Görsel doğrulama Unity'de yapılmadı. Bulut karelerinde bakılacaklar: el ROI medyanı 45–55 bandı,
  el/pala >220 parlama yok, küre halenin ölçüsü/parlaklığı, balçak tonu.
