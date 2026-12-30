# Dalga 22 — "Anahtar istedi, bulamıyorum" hatası: kök neden ve düzeltme

Arda'nın 08:18 bildirimi: kilitli kapı anahtar istiyor, oyunda aranacak anahtar parçası bulunamıyor. Parçalar aslında doğuyor ve yürüyerek toplanıyordu (önceki turda her tohumda ölçüldü); sorun parçanın görünmemesi ve nerede aranacağının söylenmemesiydi. Bu turda hem yerleşim hatası hem de keşfedilebilirlik baştan düzeltildi.

## Kök neden

1. **Yuvalar hiç kullanılmıyordu.** `TryFragmentSpot` içindeki boşluk denetimi `Physics.CheckCapsule` kapsülünün alt küresi zemine giriyordu (merkez `gy+0,55`, yarıçap 1,05 → alt uç `gy−0,50`). Kapsül her yuvada zemine değip "dolu" döndüğü için bütün adaylar reddediliyor, fonksiyon yedek olarak **oda merkezini** döndürüyordu. Yani parça her odada tam ortada (genelde çıkış portalının parlak ışığının önünde) doğuyordu; tasarlanan iç yuvalar hiç devreye girmiyordu.
2. **Parça fark edilmiyordu.** 0,30×0,52 m'lik soluk sarı küp, 5 cd ışık; hale, sütun, zemin lekesi yok. Mini haritada işaret yok, odaya girince bant yok, kilitli kapı yalnız "MÜHÜRLÜ · 0/2" diyordu (hangi oda olduğu yazmıyordu). Oda adı bandı (`GİRİŞ`/`SAVAŞ`) 1,85 sn ekranda kalıp parça bandını da gölgeliyordu.

## Düzeltmeler

**Yerleşim (kod: `RoomShapes.cs`, `RunManager.cs`)**
- Savaş odalarının her biri için `BuildFragmentSlots`: merkez çevresinde 5 halka × 24 açıdan, birbirinden ≥5 m uzak 4 iç yuva; duvardan 3,8 m, kaideden 3,8 m, kapıdan 2,4 m, sütun/çukur/taş/mangal/doğuş noktası/kaide dışı.
- Çalışma anında `TryFragmentSpot`: zemin rayı (normal ≥0,9, yükseklik ±0,3 m) + 1,05 m kapsül boşluğu. Kapsül artık `gy+1,10…gy+1,75` (alt uç `gy+0,05`, zemine girmiyor). Kapsül denetimi hâlâ zemine girseydi tüm yuvalar yine reddedilirdi.
- Sonuç: tohum 4242, Uzun Salon'da parça artık `(8,27; 2,65)`'te, oda merkezinde değil; 4 yuvadan biri (ya da ızgara yedeği) gerçekten kullanılıyor.
- Toplama, parçanın doğduğu odaya yazılıyor (`fragmentRoomId`), `MapVersion++` ile mini harita anında tazeleniyor.

**Görünürlük (kod: `KeyFragment.cs`, yeni `Resources/Shaders/KeyShardUnlit.shader`)**
- Kristal: 6 kenarlı çift piramit (12 üçgen), 0,42×0,72 m. Parçanın kendi 9 cd ışığı 0,35 m uzakta olduğu için URP/Lit yüzleri bembeyaz ediyordu; bu yüzden yüz rengini vertex renginden alan tek pass'lik `Hexwrath/KeyShardUnlit` shader'ı yazıldı: üst yüzler açık altın, alt yüzler koyu kehribar → fasetler her açıdan okunuyor.
- Hale (kameraya bakan, nefes alan 2,6 m billboard), iki çapraz ışık sütunu (7,4 m × 1,9 m), zemine düşen sıcak leke (3,8 m), 9 cd / 9 m titreşen sıcak nokta ışık. Hepsi gölgesiz, collider yok: 5 quad + 1 ışık.

**HUD ve ipuçları (kod: `HudController.cs`, `RunManager.cs`)**
- Mini haritada parçası alınmamış savaş odasında altın ◆ işareti (koyu zemin + parıltı); parça alınınca kayboluyor.
- Odaya girince "ANAHTAR PARÇASI BURADA" bandı. Bant kuyruğu eklendi: oda adı bandı ve ilk-run ipucu şeridi bitmeden parça bandı çıkmıyor (üçü aynı yere çiziliyordu).
- Parçayı alınca "ANAHTAR PARÇASI 1/2" (tamamlanınca "· ANAHTAR TAMAM").
- Kilitli kapı bandı: "MUHAFIZ KAPISI MÜHÜRLÜ · 1/2 · parça: Kare Hücre" — kalan parçanın hangi odada olduğunu söylüyor (birden fazlaysa "+N").

## Testler ve doğrulama

| Ne | Sonuç |
|---|---|
| EditMode | 64/64 |
| PlayMode | 55/55 |
| Linux player | Succeeded, 0 hata, 337.889.664 bayt (~338 MB) |

Yeni testler:
- EditMode `FragmentSlots_AreInteriorSafe_ForEveryCombatShape` — her savaş şeklinde ≥3 yuva, hepsi iç alanda ve temiz, tohumla ≥2 farklı yuva.
- EditMode `FragmentRooms_AreReachable_WithoutLockedDoors` — K1–10 × döngü 0–1 × 8 tohum: kilitli kapıya girmeden parça odalarına ulaşılabiliyor; parça yalnız savaş odasında.
- PlayMode `KeyFragment_SpawnsClear_ShowsBeaconBannerMarker_CollectedByWalking` — parça doğuyor, zeminden 1,25 m yukarıda, etrafı boş, hale/sütun/havuz/ışık (9 cd ±%20) var, bant çıkıyor, mini harita işareti parça sayısı kadar; oyuncu gerçek `CharacterController` ile yürüyüp topluyor, bant "1/2" oluyor, işaret azalıyor.
- PlayMode `LockedBossDoor_ShowsHintWithFragmentRoom_ThenKeyComplete_UnlocksDoor` — kilitli boss kapısı "MÜHÜRLÜ · 0/2 · parça: <oda>" diyor, ipucu metni oda adını içeriyor; iki parça yürünerek toplanınca anahtar tamamlanıyor ve kapı açılıyor.

## Kareler (`docs/reviews/wave22/`)

- `key_1_beacon.png` — 7,4 m uzaklıktan ışık sütunu, hale, zemin lekesi, "ANAHTAR PARÇASI BURADA" bandı ve mini haritada ◆ işareti.
- `key_2_closeup.png` — 3,4 m yakın plan: fasetli kristal, sütun, zemin lekesi.
- `key_3_collected.png` — toplandıktan sonra "ANAHTAR PARÇASI 1/2" bandı, mini harita işareti azalmış.
- `key_4_locked_hint.png` — kilitli Muhafız kapısı (runik parmaklık) önünde "MUHAFIZ KAPISI MÜHÜRLÜ · 1/2 · parça: Kare Hücre".

## Açık kalanlar

- Karelerde parçanın yanında ışıktan altın görünen dekoratif bir kaya/taş prop olabiliyor (collider'sız prop kümesi); mekaniğe engel değil.
- Gerçek fare/klavye girdisiyle (xdotool) ayrıca denenmedi; yürüyerek toplama PlayMode testinde gerçek `CharacterController` ile doğrulandı.
- Android APK bu turda derlenmedi (Arda: "apk gerek yok şuan").

Commit: `039fffa` (main; push Ordis tarafında).
