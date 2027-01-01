# Görsel yükseltme B — Karakterler, silahlar, animasyon, VFX, ses

Eller, silahlar, düşmanlar, bosslar, proplar, animasyon, büyü VFX'i, SFX, müzik. Işık A'da, arayüz/kamera C'de. Ölçümler Dalga 32–33 kodundan ve 83 WAV analizinden; `(spekülatif)` kareyle doğrulanamaz.

## 1. Elde tutulan silah, kuşanılan silah olsun

**Ne:** Savaş Baltası, Kırık Mızrak, Zincirli Topuz, Kemik Orak, Taş Çekiç ve Paslı Pala'nın kendi el modeli olsun; darbe hissi silahın ağırlığına göre değişsin.
**Neden şimdi:** `WeaponData.cs`'te 7 silah ve her birinin ayrı sesi var (`weapon_axe_swing`, `flail_swing`, `hammer_slam`…), ama `HandsModel.cs` yalnız tek mesh kuruyor (`TryBuildD32Pala`, satır 471); `Tick(bool weapon, …)` yalnız bool alıyor, `WeaponId` hiç okunmuyor. AutoShot'un `WeaponShots` modu (AutoShot.cs:926) hep Kör Pala çekiyor. Silah çeşitliliği ses ve hasarda var, gözde yok.
**Nasıl:** `d32_pala.fbx` hattı şablon: Blender betiğiyle gövde profili + başlık parametrik, 1,5–4 bin üçgen, 4 alt mesh (deri/pirinç/çelik/ağız), 512² albedo/normal/orm. Unity alt mesh sırası Blender'dan farklı (0 deri, 1 pirinç, 2 çelik, 3 ağız) — isimle değil bu sırayla bağlanmalı. `HandsModel`'e `TryBuildD32Weapon(WeaponId)`. Zincirli topuzda zincir ayrı sarkaç kemiği (prosedürel ikincil hareket, `unity-animation`). `create-game-assets`: stil kılavuzu → Blender üretimi → QA karesi → lisans kaydı.
**Maliyet/risk:** Aynı anda tek silah görünür, çizim çağrısı artmaz; ~15 MB doku. Risk: silah başına 4–6 karelik hizalama turu (orta). `(spekülatif)` Otomatik üretimin kalitesi.
**Kanıt:** AutoShot `weapon` modu 7 silahı döner, `weapon_<id>_idle.png` 7 kare; log'da üçgen/alt mesh sayısı.

## 2. Viewmodel eli ve pala cilası

**Ne:** Ön koldaki mor-mavi benekler kalksın, parmaklar eldiven eklemiyle ayrışsın; pala gövdesi çelik, balçak koyu bronz okunsun; Öz Yükü dolunca ağız sol eldeki özün rengine boyansın.
**Neden şimdi:** `compare_d27_d32.png`: ön kollar benekli tüp, pala ince siyah çubuk + parlak sarı balçak (V-04, V-12). Pala her karede ekranın sağ altında.
**Nasıl:** `d32_hand_albedo.png` lekesini temizle, normal 0,45→0,35; parmak eklemlerine Blender'da loop ekle, `OpenCurl {58,50,40}` / `FingerStagger` değerlerini aralığa göre aç. `CreatePalaMaterial` (satır 508): steel 0,46→0,58, metallic 0,38→0,25, smoothness 0,62, pirinç ×0,6, ağız emissive 0,15. `UpdateOrb` yanına `UpdateBladeInfusion`: Öz Yükü ≥1 iken ağız `leftCastColor`'a lerp (`weapon_infuse_1` sesi var).
**Maliyet/risk:** Doku + sabit ayar, FPS etkisi yok; düşük risk.
**Kanıt:** `compare_d27_d32` aynı 4 satırla yeniden; şarj karesinden piksel örneği.

## 3. Sol avuç küresi öz orb'una dönsün

**Ne:** Düz açık mavi disk yerine özün kendi renkli, kenarı sönen, şarjla büyüyen küresi.
**Neden şimdi:** Karede sol avuç 0,06 m düz disk, emission 1,15 (V-05); sol el her karede görünür, öz farkı okunmaz.
**Nasıl:** `UpdateOrb` (satır 1329): disk yerine UV-küre (0,05 m) + `SpellFxLibrary` "mote" dokusu; çekirdek + dış `FxBillboard` halo. Renk `spell-vfx-package.md` öz tablosundan. Şarjda ölçek 1→1,35, emission ×1→×2 (`EmissionMul`).
**Maliyet/risk:** 1–2 çizim çağrısı. **Kanıt:** `hands` modu 4 öz × 3 şarj = 12 kare; medLum 20–60 bandı.

## 4. Düşman silüeti grimdark'a geçsin

**Ne:** Büyük kafalı, parlak oranlar yerine küçük kafalı, uzun kollu, kapüşonlu/pelerinli siluetler; her tür 20 m'den ayırt edilsin.
**Neden şimdi:** `kinds_4_lineup` ve `combat_4_impact`: chibi oran, düz vertex renk, cyan gözler (V-08); sıcak zeminde turuncu düşman eriyor.
**Nasıl:** KayKit `.glb` iskeletine dokunmadan Blender'da oran geçişi: baş 0,72–0,8, gövde +%15, kapüşon/pelerin/zırh aynı armature'a weight transfer ile skin; yeni albedo + normal + ORM. 95 klip aynı isimle kalır. `create-game-assets` QA: kafa/gövde oranı ve palet kilidi.
**Maliyet/risk:** 14 model dosyası, +~1,5 bin üçgen/model; skin bozulursa klip kayar — önce `Skeleton_Minion` pilot, orta risk.
**Kanıt:** `kinds` 4'lü sıra önce/sonra; oran log'u; `combat` modunda klip uyarısı 0.

## 5. Animasyon: telegrafın bittiği kare = temas karesi

**Ne:** Düşman vuruşu ısınma halkası biterken iniyor; isabet edince `Hit_A/B` ile sarsılıyor; ölüm `Death_A/B/C` rastgele.
**Neden şimdi:** `fps-shooter` "telegraphed attacks" ister; `EnemyModelRig` saldırı klibini baştan çalıyor, halka süresi ile temas karesi ayrı sayılıyor. `Hit_A/B`, `Death_A/B/C` KayKit'te hazır.
**Nasıl:** `EnemyKinds`'e saldırı başına `contactFraction`; klip hızı = uzunluk ÷ (windup ÷ contactFraction), sonra 0,04–0,06 s tutuş. Hasar zamanlayıcıda kalır. Geçiş 0,08–0,10 s, root motion kapalı, flinch üst katmanda (`unity-animation`). `(spekülatif)` KayKit temas karesi ölçülmedi.
**Kanıt:** windup %50 ve %95'te 2 kare; log'da |temas − halka bitişi| ≤ 30 ms.

## 6. Boss kimliği ve faz geçişi

**Ne:** Warden, Colossus, Sovereign'a 1–2 özel parça (dişli taç, kül halkası, asit çekirdeği); faz 2'de sahne değişsin.
**Neden şimdi:** `boss_3_sovereign_phase1`'de oda iyi ama boss genel bir karakter gibi; `boss_phase2.wav` ve `music_boss_phase2_loop` var, görsel karşılık zayıf.
**Nasıl:** İskelete bağlı ek mesh (Blender, 500–1.200 üçgen) + `BossFx.cs`'te faz 2 emisyonu; asit havuzu V-18 materyal emissive'i (ışık A'nın işi). Risk orta, tek boss pilot.
**Kanıt:** `boss` modu faz 1/2 karesi.

## 7. Prop kiti: avlu greybox'tan çıksın

**Ne:** Mezar taşı, lahit, kafes, kemik yığını, mum, kırık sütun tabanı.
**Neden şimdi:** Avlu greybox (V-16); KayKit kiti var, bu prop'lar yok.
**Nasıl:** Blender betiğiyle 6–8 prop, 300–900 üçgen, tek 1024² atlas, 3 varyant; yerleşim `procedural-gen` seed'li RNG.
**Maliyet/risk:** ≤ +8 çizim çağrısı, ~1 MB atlas; düşük risk.
**Kanıt:** `rooms`/`biomes` önce/sonra; çizim çağrısı ≤ +8.

## 8. VFX: düz sprite'lar, halka maskesi, parlaklık dengesi

**Ne:** İsabet ve patlama merkezde sıcak çekirdek + sönen kenar; su/void/frost halkaları doğru okunuyor; ölü karanlık ve patlamış beyaz gövde yok.
**Neden şimdi:** V-14 düz renk impact/halka, V-15 halka maskesi; V-13: void medLum 6,3–7,6, `bone.orb` 67,3, `acid.orb` %5,83 piksel >220.
**Nasıl:** `HitFeedback.MakeAdditiveMat` ve `SpellFxLibrary.BurstMaterial`'a UV radyal gradyan; halkaya ayrı "ring" dokusu (çift çizgi + gürültülü kenar); `EmissionMul` ile 12 özü medLum 20–60 bandına çek.
**Maliyet/risk:** Doku + shader sabiti, FPS etkisi yok. **Kanıt:** `vfx` modu 12 kare + parlaklık raporu.

## 9. Ses: gerçek 3D, oda yankısı, ton varyantı

**Ne:** Düşman soldan geliyorsa soldan, uzaksa kısık; mahzen yankılı, avlu kuru; aynı vuruş ±%5 farklı tonda.
**Neden şimdi:** `Sfx.cs` 12 kanalın hepsi `spatialBlend = 0`; `PlayAt(worldPos)` konumu yok sayıyor; projede `AudioMixer`, `AudioReverbZone`, `AudioLowPass` yok; pitch sabit.
**Nasıl:** Dünya sesleri 3D kanala (spatialBlend 1, min 2 m, max 28 m, log rolloff, spread 30–60°); müzik/UI/kendi sesi 2D kalır; kökte tek `AudioReverbZone` (stone room, decay 1,2 s, wet 0,25), mahzen/avlu geçişinde parametre; `PlayNamedVariant` + pitch 0,95–1,05 (kritikte ±0,02).
**Maliyet/risk:** Reverb ucuz, kanal 12→20; küçük hoparlörde kaybolmaya karşı kısa kuru ön katman.
**Kanıt:** Log: dünya seslerinin %100'ü konumsal; ölçüm: kuyruk, pitch dağılımı. `(spekülatif)` Telefonda duyulacak fark.

## 10. Müzik: 8 saniyelik döngüden parçaya

**Ne:** 45–60 s, iki katmanlı (temel + yoğunluk) savaş/boss müziği, eşit seviyede; hub'a sakin parça.
**Neden şimdi:** Ölçüm: `music_combat_loop` 9,6 s, rms 0,045, tepe 0,25; `music_boss_loop` 8,0 s, rms 0,126 — ~9 dB fark, 8 saniyede başa dönüş, hub müziği yok, hepsi mono.
**Nasıl:** numpy sentezi: drone/pedal, perküsyon, melodi; 44,1 kHz; dikiş örnek-hassas `PlayMusicLayer`; rms 0,08–0,10, tepe −3 dBFS; Vorbis (60 s ≈ 0,5 MB). `(spekülatif)` Betik müziğinin dinlenirliği; ilk 30 s onaylanmadan hepsi üretilmez.
**Kanıt:** rms/tepe/dikiş farkı ölçümü (kare yok).

## Önerilen 3 dalga (1 = en yüksek etki / en düşük risk)

- **Dalga 1 — kesin ve ucuz:** 9 (3D ses + reverb + varyant), 2 (el/pala cilası), 8 (VFX sprite/maske/parlaklık), 3 (avuç küresi). Her biri 1 kare veya ölçümle kapanır.
- **Dalga 2 — görünür büyük kazanım:** 1 (önce Paslı Pala + Savaş Baltası, sonra kalan 4), 5 (telegraf–temas hizası, flinch, ölüm varyantı), 10 (normalize + 60 s döngü, sonra hub).
- **Dalga 3 — ağır sanat geçişi:** 4 (düşman silüeti, tek türle pilot), 6 (boss ek parçası), 7 (prop kiti).
