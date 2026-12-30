# Dalga 21 — 48 büyü gövdesi (12 öz × 4 form) ve yürürken saldırı animasyonu hatası

Önceki tur: Dalga 20 (`171d3ff`). Arda'nın 30 Aralık sabahı iki isteği: "Büyülerin modellerine ve texturelarına uğraşın hâlâ çok yetersiz. Hepsinin modeli de farklı olsun dokusu da farklı olsun." ve "Ufak bi hata var: yürürken saldırınca saldırma animasyonu takılıyor."

Kareler: `docs/reviews/wave21-visual/` (13 PNG: `spells_01_light.png` … `spells_12_time.png` + `spells_13_flight.png`). Ölçüm: `docs/reviews/wave21-visual/olcum/olcum-spells.txt`. Doku kontak sayfası: `docs/vfx/out/spell_bodies_contact.png`.

## 1. Yürürken saldırı animasyonu neden takılıyordu

`HandsModel.PlayOneShot` savurma klibini (`Sword_Slash1`) başlatıyor ama `currentClip` alanını güncellemiyordu. Savurma bitince `Tick` her karede `PlayBase(want, false)` çağırıyor; buradaki erken çıkış `if (!force && currentClip == name && oneShotName.Length == 0) return;` yürürken `want = Sword_Walk` ve `currentClip` hâlâ `Sword_Walk` olduğu için tetikleniyor, `CrossFade` hiç yapılmıyordu. Animator ise `ClampForever` ile son karede bekleyen `Sword_Slash1`'de kalıyordu: pala savurma sonunda donuyordu. Dururken saldırınca `want = Sword_Idle ≠ currentClip` olduğu için hata görünmüyordu — Arda'nın "yürürken" demesinin nedeni bu.

Düzeltme (`Assets/Scripts/Gameplay/HandsModel.cs`, `ViewmodelRig.cs`): `PlayOneShot` sonunda `currentClip = name;`. Ayrıca aynı klibi üst üste savururken (one-shot zaten oynarken) tekrar başlaması için `RestartOneShot()` eklendi (`oneShotName = ""; oneShotUntil = 0f;`), `ViewmodelRig.WeaponSwing` ve sol el `Cast` bunu çağırıyor. `PoseInfo()`'ya `playing=` alanı eklendi (Animator'da o an oynayan klibi yazar; test kanıtı buradan geliyor).

Kanıt — yeni PlayMode testi `Viewmodel_WalkingAttack_AnimationReturnsToWalk_NotStuck` (`Assets/Tests/PlayMode/Phase1CoreTests.cs`): üç kez yürürken savurur; her savurmadan 0,10 sn sonra `playing=Sword_Slash1`, 0,60 sn sonra `Sword_Walk` ve içinde `Sword_Slash1` yok; ardından durup savurunca `Sword_Idle`'a döner. Düzeltme kapalıyken test kırmızıydı (`clip=Sword_Walk … playing=Sword_Slash1`), açıkken yeşil.

## 2. Büyü gövdeleri: her öz × her form ayrı model ve ayrı doku

Önceden `SpellProjectile.Create` bütün formlar için `GameObject.CreatePrimitive(PrimitiveType.Sphere)` kullanıyordu (mızrak sadece uzatılmış, burgaç büyük, zincir baş küresi). Artık 48 kombinasyonun her biri kendi prosedürel 3B mesh'ine ve kendi 256² dokusuna sahip.

**Modeller** (`Assets/Scripts/Spells/SpellBodyModels.cs`, yeni ~980 satır): `SpellBodyModels.Get(es, kind)` 48 mesh döndürür (ad `Spell_<Öz>_<Form>`), `Prewarm()` hepsini önceden üretebilir (şu an çağrılmıyor, tembel üretim var). Mesh'ler `MeshBuilder` ile kod içinde kuruluyor: triplanar UV, otomatik sarım düzeltmesi, hepsi 1 birimlik kutuya sığacak şekilde normalize (ölçek `SpellBodyVisuals.ApplyScale` ile: küre 2r, burgaç 2r, zincir 2,4r, mızrak 2r×2r×9r + atış yönüne döndürme).

| Öz | Küre (HeavyOrb) | Mızrak (ThinSpear) | Burgaç (Vortex) | Zincir (Chain) |
|---|---|---|---|---|
| Işık | yıldız hâle | kutsal mızrak | güneş çarkı | yıldız düğümü |
| Ateş | alev topu | alev mızrağı | alev burgacı | kor kafası |
| Kaya | kaya kütlesi | keski mızrak | dönen kaya halkası | taş topuz |
| Yıldırım | şimşek çekirdeği | zikzak ok | kırık halka | çatal düğüm |
| Rüzgâr | yaprak sarmalı | rüzgâr oku | hortum | yaprak düğümü |
| Su | damla | su jeti | su halkası | damla kümesi |
| Kan | dikenli damla | iğne mızrak | dişli halka | pençe başı |
| Asit | kabarcık kümesi | sümük mızrağı | kabarcık halkası | baloncuk başı |
| Kemik | kafatası | uzun kemik | kemik çarkı | omurga başı |
| Boşluk | içe çöken halka | boşluk mızrağı | üç halka | düğüm |
| Buz | kristal kümesi | buz mızrağı | kristal halka | kristal baş |
| Zaman | dişli + akrep | dişli mızrak | kadran | dişli düğüm |

**Dokular** (`docs/vfx/make_spell_bodies.py` → `unity/Assets/Resources/Art/Vfx/spell_<öz>_<form>.png`, 48 PNG 256², toplam 3,6 MB): öz başına bir motif (alev damarı, buz yüzeyi, dişli halka, kabarcık, omurga…), form başına bir düzen (küre: merkezden yayılan; mızrak: boyuna akış; burgaç: spiral; zincir: halka bantları) ve öz başına üç tonlu palet (koyu / orta / parlak). Kontak sayfası: `docs/vfx/out/spell_bodies_contact.png`.

**Materyal ve bağlama** (`SpellFxLibrary.cs`, `SpellProjectile.cs`, `AutoShot.cs`): `BodyMaterial(palette, es, kind)` artık form başına ayrı materyal üretir (ad `SpellBody_<Öz>_<Form>`, `_BaseMap` ve `_EmissionMap` = form dokusu, `_BaseColor` 0,82 gri, `_EmissionColor` = özün emissive rengi × öz başına `EmissionMul`; pürüzsüzlük Buz/Kan/Su'da 0,72 diğerlerinde 0,42, metalik Kaya/Yıldırım'da 0,25 diğerlerinde 0,05); eski iki argümanlı çağrı küreye gider. Önbellek anahtarı `(palet, öz, form)` oldu. `SpellProjectile.Create` artık primitif küre değil `SpellBodyVisuals.AttachBody` + `ApplyScale` + `AttachLight` kullanıyor; uçuşta mızrak kendi ekseninde 420°/sn, küre atış yönü etrafında 200°/sn, burgaç dikey eksende 320°/sn dönüyor. `AutoShot` vitrini de aynı yolu kullanıyor (`MakeShowBody`).

**Mobil bütçe:** 48 gövdenin toplamı 22 264 üçgen, en ağırı `Spell_Wind_Vortex` 1 212 üçgen (test logu). Yani mermi başına ≤1,3k üçgen, doku 256², gölgesiz nokta ışık; mermi başına ek maliyet: gövde 1 draw call + iz + parçacık + hale. Mesh, doku ve materyal tembel üretiliyor: yalnız o öz ve form ilk kez kullanıldığında kuruluyor.

**Yeni testler** (`Assets/Tests/EditMode/SpellBodyTests.cs`, 3 test): 48 mesh birbirinden farklı ve hepsi 9 000 üçgenin altında; 48 doku birbirinden farklı; 48 materyal birbirinden farklı, `_BaseMap` doğru dokuya bağlı, iki argümanlı `BodyMaterial(pal, es)` küre materyaliyle aynı.

## 3. Kareler ve ölçüm

Vitrin kadrajı: oyuncu Kare Hücre'de (0; 0,1; 7,5), yaw 180°, pitch 3,5°; HUD kapalı, görünüm katmanı (8) kamera maskesinden çıkarıldı, vurgu kaynakları `showcaseAccentMul 1,45`. Her öz için dört form yan yana (küre, mızrak, burgaç, zincir) + altta ad plakası. `spells_13_flight.png`: gerçek `SpellProjectile.Create` ile uçan 4 mermi (Ateş ve Buz × küre ve mızrak).

| Kare | Med | p90 | Koyu % | >220 % |
|---|---|---|---|---|
| spells_01_light | 49,4 | 119,6 | 3,9 | 0,22 |
| spells_02_fire | 48,3 | 106,1 | 4,1 | 0,14 |
| spells_03_stone | 48,3 | 108,4 | 4,0 | 0,12 |
| spells_04_lightning | 49,1 | 111,5 | 4,0 | 0,22 |
| spells_05_wind | 50,3 | 119,1 | 3,9 | 0,29 |
| spells_06_water | 48,6 | 102,5 | 4,1 | 0,19 |
| spells_07_blood | 48,2 | 109,1 | 4,2 | 0,20 |
| spells_08_acid | 49,6 | 112,3 | 4,0 | 0,18 |
| spells_09_bone | 48,5 | 112,4 | 4,1 | 0,17 |
| spells_10_void | 48,3 | 102,0 | 4,2 | 0,18 |
| spells_11_frost | 49,1 | 116,5 | 4,0 | 0,20 |
| spells_12_time | 48,3 | 100,5 | 4,2 | 0,16 |
| spells_13_flight | 55,7 | 130,5 | 3,5 | 0,17 |

Okuma: medyan 12/12 bantta (48,2–50,3), koyu %4 civarı, >220 %0,3'ün altında. p90 12 karenin 7'sinde ≥110; kalan altısı 100,5–109,1 (ateş, kaya, su, kan, boşluk, zaman). Bu kadraj oyun kadrajı değil: oyuncu normalden 1 m geride ve vitrin ışığı vurgu kaynaklarına yüklü (`showcaseAccentMul 1,45`); vurgu ışığını daha da açmak p90'ı birkaç puan oynatırken medyanı da yukarı çekiyor, o yüzden zorlanmadı. Uçuş karesi 4 mermiyle medyan 55,7, yani bant üst sınırı 55'in 0,7 üstünde; mermi sayısını ya da vitrin ışığını kısmak gövdeleri karanlıkta bırakıyordu, bu haliyle bırakıldı.

**Kare çekiminde bulunan yan hata (düzeltildi):** ikinci çekimde kareler bozulmuştu — HUD ve eller görünüyor, gövdeler yok, etiketler çift. Nedeni: `ViewmodelRig` kameranın kendi GameObject'ine ekleniyor (`PlayerController.BuildViewmodel`), `Rig.gameObject.SetActive(false)` kamerayı da kapatıyor; 3B hiç çizilmiyor, ekranda son kare donuyor, IMGUI etiketleri de üst üste birikiyordu. Çözüm: görünüm katmanı (8) kamera culling maskesinden çıkarılıyor (`camMask = -257`), sonra geri konuyor. Ayrıca senkron yakalama için `AutoShot.ShotNow` eklendi (`WaitForEndOfFrame` + `CaptureScreenshotAsTexture` + `EncodeToPNG`); asenkron `CaptureScreenshot` yazılım GL'de kareyi geciktirebiliyor. Vitrin modunun kendi log satırı var: `[Hexwrath] SpellShots: camMask=-257 canvas=False`.

## 4. Olan / olmayan

Olan: 48 gövde mesh'i + 48 doku + 48 materyal, mermi ve vitrin aynı yoldan; animasyon hatası kök nedeniyle düzeltildi ve testle kanıtlandı; EditMode 62/62, PlayMode 53/53 yeşil; Linux player yeniden derlendi (24 sn artımlı, 0 hata); 13 kare ve ölçüm repoda.

Olmayan / açık kalanlar:
- Boşluk mızrağı vitrinde bile tel gibi ince kalıyor; Boşluk, Buz ve Kaya burgacının halkaları zayıf okunuyor. Bu dört gövdenin kalınlığı ayrı bir turda artırılmalı.
- Melee formları (tırpan, balta, çekiç, totem) bu turun dışında: onların gövde modeli yok, yay ve iz VFX'leri öz bazlı trail dokusuyla ayrışıyor.
- LUT revizyonu (Syntax) hâlâ gelmedi; vitrin p90'ının 6 karede 110'un altında kalması bu kadrajın ışığından, oyun kadrajı ölçümlerini etkilemiyor.
- Vitrin yarıçapları oyununkinden farklı: küre 0,30 (oyunda 0,17), mızrak 0,16 (0,13), burgaç 0,44 (oyunda 0,52), zincir 0,22 (0,20). Küçük olanlar detay okunsun diye vitrinde büyütüldü, burgaç oyunda daha büyük.
