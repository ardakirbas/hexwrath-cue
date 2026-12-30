# Dalga 32 — Blender ile D27 elleri ve Kör Pala (ilk deneme)

## Özet

D27'deki Drillimpact PSX ellerinin iskeleti ve 18 Legacy klibi korunarak, Blender 4.2.3 ile üretilen yumuşatılmış D32 el mesh'i ve yeni kavisli Kör Pala mesh'i oyuna bağlandı. Eski `arms_rig.fbx`, `arms_gloves_01.png` ve tüm klipler yerinde duruyor; D32 dosyaları yoksa `HandsModel` otomatik olarak D27'ye düşüyor.

Işık ayarlarına (CalAmb 0,40 · CalFill 0,09 · CalKey 0,96 · CalExp −0,35) dokunulmadı. Aynı karelerde D27 → D32 medyanı 44 → 44, p90 127–132 → 127–130, koyu piksel %43,8–45,4 → %44,2–46,4; ışık dengesi korunmuş görünüyor.

## Ne değişti

**Eller (`arms_d32.fbx`)**
- D27 `arms_rig.fbx`'in mesh'i Blender'da 1 seviye Catmull-Clark ile yumuşatıldı: 1.176 → 5.424 üçgen (Unity'de 3.078 köşe, 67 kemik, tek alt mesh). PSX köşeleri yumuşadı, parmak boğumları ve manşet silueti daha yuvarlak.
- Yeni 1024² PBR seti: `d32_hand_albedo.png` (koyu antrasit/deri eldiven, sırt plakası, perçin, dikiş, iki kayış + pirinç toka), `d32_hand_normal.png`, `d32_hand_orm.png` (R metalik, G AO, A smoothness).
- `HandsModel.ApplyD32HandMesh` yeni SkinnedMeshRenderer'ın kemiklerini ad eşlemesiyle (`hand.R` ↔ `hand.R` vb.) eski rig'e bağlar; bind pose aynı olduğu için idle/walk/slash1/slash2/heavy/block/cast/tap klipleri değişmeden çalışır.
- Materyal: `d32_hand_albedo/normal/orm` yüklü; albedo hafif sıcak tint (0,80 · 0,68 · 0,58), normal şiddeti 0,45 (aşırı pullu görünümü azaltmak için).

**Kör Pala (`pala_d32.fbx`)**
- Blender Python ile sıfırdan: kavisli tek ağızlı gövde (keskin sivri uç), ayrı parlak ağız şeridi, oluklu deri kabza sargısı, pirinç bilezik + topuz, kavisli pirinç balçak ve uç topuzları. 2.109 → Unity'de 3.800 köşe (vertex split), 4.114 üçgen, 4 malzeme.
- 512² PBR setleri: `d32_pala_{steel,edge,brass,leather}_{albedo,normal,orm}.png`.
- `HandsModel.TryBuildD32Pala` FBX mesh'ini `Pala` kökü altına bağlar; eski `CreatePalaMesh` + silindir/küp parçalar yalnız D32 yoksa devreye girer. Trail yeni bıçak ucuna (`z = 0,452`) taşındı.
- **Önemli keşif:** Unity'nin FBX alt mesh sırası Blender'daki malzeme sırasıyla aynı değil. Renk kodlu testle doğrulandı: Unity alt mesh 0 = kabza derisi, 1 = balçak/pirinç, 2 = bıçak gövdesi, 3 = ağız şeridi. `mr.sharedMaterials` bu sırayla atanıyor (`leather, brass, steel, edge`). İlk denemede bu yüzden bıçak pirinç gibi görünüyordu.
- Çelik gövde sıcak ocak ışığında pirince kaçmasın diye mat kararmış çelik ayarında (taban çarpanı 0,46 · 0,48 · 0,53, metalik 0,38, smoothness 0,55); ağız ve pirinçte çok hafif emissive var.
- **Yön:** D32 mesh'i Blender'da Unity eksenine çevrilmişti; FBX kökü 270° X dönüşüyle geliyor. `OrientSwordForIdle` eski bıçak ekseni `+Z`'ye göre çalıştığı için D32 mesh'i `Euler(90,0,0)` ile bağlanıyor; böylece eski hedef çözümü ve blok pozu değişmeden doğru duruyor.

**Dokular ve import**
- `DrillimpactHandsImporter` `d32_*` dokularını albedo sRGB, `_normal` NormalMap, `_orm` linear + alpha'dan smoothness olarak içe aktarıyor; `Reimport()` artık bu dokuları da zorla yeniden içe aktarıyor (ilk içe aktarmada varsayılan ayarlarla kalmışlardı).

## Testler ve doğrulama

- EditMode: **64/64 geçti**.
- PlayMode: **57/57 geçti**; `Viewmodel_WalkingAttack_AnimationReturnsToWalk_NotStuck` dahil.
- Linux release player derlendi (`Builds/Linux/Hexwrath.x86_64`, 372.499.520 bayt).
- AutoShot `hands` ve `combat` modları hatasız çalıştı; `PoseInfo` artık `hands=D32 sword=D32` gösteriyor.
- Kareler: `docs/reviews/wave32/` — `hands_1_idle`, `hands_walk`, `hands_slash1_10..90`, `hands_slash2_10..90`, `hands_3_heavy`, `hands_4_heavy_late`, `hands_block`, `hands_2_tap`, `hands_5_left_cast`, `combat_1_approach..combat_6_after`.
- Yan yana sayfa: `docs/reviews/wave32/compare_d27_d32.png` (D27 `wave27/` kareleri solda, D32 sağda; idle, blok, ağır savur, sol büyü).

## Açık kalanlar

- Animasyonlar hâlâ D27 iskeletinden geliyor; D32 yalnız mesh + PBR. Yeni klip/parmak pozu üretilmedi.
- D32 el mesh'i yumuşatıldığı için D27'ye göre daha yuvarlak; yumrukta parmak ayrımı hâlâ D27 finger bone pozuna bağlı ve ilk bakışta biraz "mitten" gibi okunabiliyor. Bir sonraki turda parmak kıvrımı/ayrımı için poz veya geometri ayarı gerekebilir.
- Pala kabza ekseni ile eski `OrientSwordForIdle` hedefi arasındaki 90° düzeltme görsel olarak doğrulandı; ağır savur ve blok dışındaki tüm ara karelerde (slash1/slash2 10–90) ayrıca gözle kontrol edilmeli.
- Pala `steel` malzemesi koyu tutuldu; karanlık sahnede gövde silueti bazen arka plana karışabiliyor. Ağız parlaklığı okunur, gövde için gerekirse çok hafif rim/emissive eklenebilir.
- Mobil GPU (POCO X8 Pro / Mali) üzerinde gerçek FPS ölçümü yapılmadı; toplam ~9,5k üçgen viewmodel için bütçe içinde.
- Geçici `D32Inspect.cs` kaldırıldı, `/tmp/blenderwork` temizlendi. Commit/push yapılmadı; APK derlenmedi.
