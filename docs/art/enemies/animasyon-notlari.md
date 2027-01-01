# Düşman animasyonu: temas karesi, flinch ve ölüm varyantları (Dalga 4 / B-05)

Düşman saldırı klipleri artık telegraf (windup) **başlarken** oynatılıyor ve klibin darbe karesi windup bittiği anda ekrana geliyor. Windup bitişiyle hasarın düştüğü an aynı kare olduğu için görünen darbe ile hasar çakışıyor; ardından 0,05 sn donmuş temas pozu ve 0,09 sn'lik yumuşak dönüş var. Hasar mantığına (windup süresi, menzil, bekleme, hasar) dokunulmadı; yalnız animasyonun ne zaman ve hangi hızda oynadığı değişti. Üstüne iki katman eklendi: vurulunca kısa flinch (saldırıyı kesmiyor) ve ölümde rastgele Death_A/B/C varyantı.

## Zaman çizelgesi

```
windup başlar ──► [Gecikme] ──► [Vuruş: klip hızla ilerler] ──► [Tutuş 0,05 sn] ──► [Çapraz geçiş 0,09 sn] ──► idle/yürüyüş
                  (klip bekler)   hız = cf × T / windup            temas karesinde        tabana ağırlık
                                  0,6× – 2,2× arası kırpılır        donmuş kare           1 → 0
```

- `hız = clamp(cf × T / windup, 0,6, 2,2)`; `gecikme = max(0, windup − (cf × T) / hız)`; `temasKaresi = cf × T` (klip içi saniye). `T` klip süresi, `cf` `KindDef.contactFraction`.
- Windup, klibin temas süresinden uzunsa klip `gecikme` kadar bekletilir, sonra hızla temas karesine koşar. Hız 0,6× tabanına takılan türlerde klip geç başlar (aşağıdaki simülasyon tablosu).
- Hasar anında `EnemyBody.AttackSnap` → `EnemyModelRig.AttackContact()` çağrılır: klip o kare temas karesine kilitlenir ve tutuş o andan sayılır. Böylece kare kuantizasyonu ne olursa olsun görünen temas hasarla aynı karede kalır.
- Telegraf kesilirse (sersemleme, faz geçişi kilidi, boss'un duvara çarpması) `CancelAttack()` 0,08 sn'de tabana döner.
- Animasyon 3 girdili bir `AnimationMixerPlayable` ile sürülüyor: 0 taban (idle/yürüyüş, kendi kendine ilerler), 1 saldırı, 2 flinch. Saldırı ve flinch zamanı elle set edilir (hız 0) → deterministik. `animator.applyRootMotion = false`.
- Legacy (FBX, tek `Animation` kanalı) modeller aynı çizelgeyi `Play`/`CrossFade` ile alır.

## contactFraction tablosu

Değerler Blender 4.2'de kliplerin kendisi ölçülerek bulundu (GLB'lerde el kemiği `handslot.r`, FBX'lerde ilgili uç kemik; tepe hız karesi / klip süresi). Unity içe aktarımındaki kare zamanlaması birebir aynı değilse birkaç kare kayabilir; bulut karesinde gözle doğrulanmalı.

| Tür (model) | animModel | Saldırı klibi | T (sn) | cf | Dayanak |
|---|---|---|---|---|---|
| Runner (GhoulRunner) | Skeleton_Minion | Unarmed_Melee_Attack_Punch_A | 1,467 | 0,30 | ölçüm: el tepe hızı f ≈ 0,30 |
| BoneSwarm (BoneSkitter) | Skeleton_Minion | Unarmed_Melee_Attack_Punch_A | 1,467 | 0,30 | ölçüm: aynı klip |
| Brute (HornBrute) | Knight | 2H_Melee_Attack_Slice | 1,100 | 0,36 | ölçüm |
| ChainCaptain (ChainKnight) | Knight | 2H_Melee_Attack_Slice | 1,100 | 0,36 | ölçüm: aynı klip |
| Caster (RobeWarlock) | Skeleton_Mage | Spellcast_Shoot | 0,933 | 0,12 | ölçüm: el en erken burada tepe yapıyor |
| Arbalest (BoltArcher) | Skeleton_Minion | 1H_Ranged_Shoot | 1,067 | 0,13 | ölçüm |
| BoneCaller (RibCaller) | Skeleton_Mage | Spellcast_Summon | 4,300 | 1,00 | ölçüm: kanal sonu (son poz) |
| Shielder (TowerShield) | Skeleton_Warrior | 1H_Melee_Attack_Chop | 1,067 | 0,50 | ölçüm |
| GraveGuard (TombGuard) | Skeleton_Warrior | 1H_Melee_Attack_Chop | 1,067 | 0,50 | ölçüm: aynı klip |
| SilentAssassin (NightHood) | Rogue_Hooded | Dualwield_Melee_Attack_Stab | 1,600 | 0,26 | ölçüm |
| Mushnub (SporeImp) | Mushnub | Bite_Front | 0,400 | 0,25 | ölçüm: FBX tepe f = 0,25 |
| AshBat (WingedBat) | Glub | Headbutt | 1,167 | 0,20 | ölçüm: baş ucu tepe f = 0,20 |
| Seer (CrownSeer) | Ghost_Skull | Headbutt | 1,167 | 0,20 | ölçüm: baş ucu tepe f = 0,20 |
| MoldMother (SporeQueen) | MushroomKing | Weapon | 0,867 | 0,385 | ölçüm: FBX tepe f = 0,385 |
| Warden (AshWarden) | Demon | Punch | 1,167 | 0,40 | **tercih**: çoklu yumruk (tepe f = 0,057 / 0,20 / 0,29 / 0,40) → üçüncü vuruş seçildi |
| Colossus (AcidColossus) | Goleling_Evolved | Headbutt | 1,167 | 0,20 | ölçüm |
| Sovereign (ClockLord) | Monkroose | Weapon | 0,867 | 0,385 | ölçüm |
| Bomber (RuneBomber) | — (animModel null) | — | — | 0,5 (kullanılmaz) | statik gövde, klip yok |
| RuneBarrel (RuneCask) | — (animModel null) | — | — | 0,5 (kullanılmaz) | statik gövde, klip yok |
| FrostCrystal (IceShard) | — (animModel null) | — | — | 0,5 (kullanılmaz) | statik gövde, klip yok |

Tahmin edilen değer yok: 17 türün tamamı ölçümden geldi, yalnız Warden Punch (0,40) ölçülen dört tepeden seçilen bir tercih.

## Doğrulama: simülasyon

`/tmp/anim/sim_b05.py`, `EnemyModelRig.PlayAttack` + `UpdateAnimation` mantığının birebir Python karşılığı; 60 fps kare kuantizasyonuyla her tür ve her saldırı varyantı (boss hücum/sarsıntı/baraj/özel hamle, öfke çarpanı, kalkan kırık, Zaman özü ×1,25) için koşuldu — 37 vaka.

- **En büyük |temas − windup| = 16,7 ms** (doğal akış, kare kuantizasyonundan gelen 1 kare). Zorlanan yol (oyundaki gerçek yol: `AttackSnap → AttackContact`) **0,0 ms**.
- Hız 2,2× tavanına takılan vaka yok. 22 vakada hız 0,6× tabanına takılıyor → klip gecikmeli başlıyor (gecikme 0,869 sn'ye kadar, Arbaletçi; Kolos Emme 0,811).
- Doğal sapma > 30 ms olan vaka yok.

`doğal sapma` = sadece kare kuantizasyonuyla, hasar zorlaması olmadan temas karesinin windup bitişine göre kayması; `zorlanan sapma` = `AttackContact()` devreye girdiğinde (oyundaki durum).

| Tür / saldırı | windup (sn) | hız | gecikme (sn) | temas karesi (klip içi, sn) | doğal sapma (ms) | zorlanan sapma (ms) |
|---|---|---|---|---|---|---|
| Runner · Punch_A | 0.480 | 0.92× | 0.000 | 0.440 | +0.0 | +0.0 |
| BoneSwarm · Punch_A | 0.320 | 1.38× | 0.000 | 0.440 | +0.0 | +0.0 |
| Brute · 2H_Slice | 0.680 | 0.60× | 0.020 | 0.396 | +0.0 | +0.0 |
| ChainCaptain · 2H_Slice | 0.780 | 0.60× | 0.120 | 0.396 | +0.0 | +0.0 |
| Caster · Spellcast_Shoot | 0.720 | 0.60× | 0.533 | 0.112 | +0.0 | +0.0 |
| Arbalest · 1H_Ranged_Shoot | 1.100 | 0.60× | 0.869 | 0.139 | +16.7 | +0.0 |
| BoneCaller · Spellcast_Summon (kanal) | 2.200 | 1.95× | 0.001 | 4.299 | +0.0 | +0.0 |
| Shielder · 1H_Chop | 0.780 | 0.68× | 0.000 | 0.533 | +0.0 | +0.0 |
| Shielder · 1H_Chop (kalkan kırık) | 0.600 | 0.89× | 0.000 | 0.533 | +0.0 | +0.0 |
| GraveGuard · 1H_Chop | 0.780 | 0.68× | 0.000 | 0.533 | +0.0 | +0.0 |
| SilentAssassin · Stab | 0.600 | 0.69× | 0.000 | 0.416 | +0.0 | +0.0 |
| Mushnub · Bite_Front | 0.400 | 0.60× | 0.233 | 0.100 | +0.0 | +0.0 |
| AshBat · Headbutt | 0.480 | 0.60× | 0.091 | 0.233 | +0.0 | +0.0 |
| Seer · Headbutt | 0.720 | 0.60× | 0.331 | 0.233 | +0.0 | +0.0 |
| MoldMother · Weapon (yakın) | 0.680 | 0.60× | 0.124 | 0.334 | +0.0 | +0.0 |
| MoldMother · Weapon (spor çemberi) | 0.900 | 0.60× | 0.344 | 0.334 | +0.0 | +0.0 |
| Warden · Punch (sarsıntı) | 0.900 | 0.60× | 0.122 | 0.467 | +0.0 | +0.0 |
| Warden · Punch (hücum f1) | 0.720 | 0.65× | 0.000 | 0.467 | +0.0 | +0.0 |
| Warden · Punch (hücum f2) | 0.620 | 0.75× | 0.000 | 0.467 | +0.0 | +0.0 |
| Warden · Punch (öfke hücum) | 0.576 | 0.81× | 0.000 | 0.467 | +0.0 | +0.0 |
| Warden · Punch (Kül Halkası) | 0.500 | 0.93× | 0.000 | 0.467 | +0.0 | +0.0 |
| Warden · Punch (Kül Yağmuru) | 0.900 | 0.60× | 0.122 | 0.467 | +0.0 | +0.0 |
| Warden · Punch (baraj) | 0.600 | 0.78× | 0.000 | 0.467 | +0.0 | +0.0 |
| Colossus · Headbutt (sarsıntı) | 0.960 | 0.60× | 0.571 | 0.233 | +0.0 | +0.0 |
| Colossus · Headbutt (öfke sarsıntı) | 0.749 | 0.60× | 0.360 | 0.233 | +0.0 | +0.0 |
| Colossus · Headbutt (hücum) | 0.820 | 0.60× | 0.431 | 0.233 | +0.0 | +0.0 |
| Colossus · Headbutt (öfke hücum) | 0.656 | 0.60× | 0.267 | 0.233 | +0.0 | +0.0 |
| Colossus · Headbutt (Emme) | 1.200 | 0.60× | 0.811 | 0.233 | +16.7 | +0.0 |
| Colossus · Headbutt (baraj) | 0.600 | 0.60× | 0.211 | 0.233 | +0.0 | +0.0 |
| Sovereign · Weapon (sarsıntı) | 0.880 | 0.60× | 0.324 | 0.334 | +0.0 | +0.0 |
| Sovereign · Weapon (öfke sarsıntı) | 0.686 | 0.60× | 0.130 | 0.334 | +0.0 | +0.0 |
| Sovereign · Weapon (hücum) | 0.700 | 0.60× | 0.144 | 0.334 | +0.0 | +0.0 |
| Sovereign · Weapon (öfke hücum) | 0.560 | 0.60× | 0.004 | 0.334 | +0.0 | +0.0 |
| Sovereign · Weapon (Saat Kadranı) | 0.500 | 0.67× | 0.000 | 0.334 | +0.0 | +0.0 |
| Sovereign · Weapon (baraj) | 0.550 | 0.61× | 0.000 | 0.334 | +0.0 | +0.0 |
| Runner [Zaman 1,25×] · Punch_A | 0.600 | 0.73× | 0.000 | 0.440 | +0.0 | +0.0 |
| Warden [Zaman 1,25×] · Punch (hücum f1) | 0.900 | 0.60× | 0.122 | 0.467 | +0.0 | +0.0 |

## Flinch ve ölüm

**Flinch** (`PlayFlinch`, `EnemyBody.TakeHit` ve `TakeBossHit` sonunda): `Hit_A` / `Hit_B` (FBX'te `HitReact` / `HitRecieve`) eşit olasılıkla rastgele. Süre 0,20 sn (0,04 sn giriş + 0,06 sn çıkış zarfı), 0,15 sn tekrar koruması. Playables modellerde 3. mixer girdisinde oynar; ağırlığı saldırı sırasında 0,5, boştayken 1,0 → saldırıyı kesmez, üstüne biner. Saldırının gecikme aşamasında başlarsa vuruş başlarken ağırlık 0,5'e iner (saldırıyı maskelemez). Legacy FBX modellerde tek kanal olduğu için flinch saldırı sırasında atlanır, boştayken 0,04 sn çapraz geçişle 0,2 sn'de oynatılır ve bitince taban klibe döner (bu sırada idle/yürüyüş istekleri bloke edilir).

**Ölüm** (`PlayDeath`, `EnemyBody` ölüm akışından çağrılmaya devam ediyor): adaylar `[istenen, Death_A, Death_B, Death_C_Skeletons, Death_C, Death]` içinden o modelde bulunanlar arasından eşit olasılıkla rastgele seçilir (rezervuar örnekleme). KayKit GLB'lerde `Death_A`/`Death_B` var (`Knight` ve `Rogue_Hooded`'da `Death_C` yok), FBX'lerde yalnız `Death`. Ölüm akışının geri kalanına (ceset, temizlik, ses) dokunulmadı; ölüm sırasında süren saldırı/flinch durumu temizlenir.

**Eksik klip**: saldırı klibi (ve `AttackAnimAlts` alternatifleri) bulunamazsa model idle'da kalır (T-poz yok), `[Hexwrath] B-05 saldırı klibi bulunamadı: …` uyarısı tür + istenen klip başına **bir kez** loglanır. `animModel` yoksa (statik gövdeler) uyarı hiç yazılmaz. Her tür|klip için ilk başlatmada bir kez `[Hexwrath] B-05 animasyon … T= cf= windup= hız= gecikme= temasKaresi=` satırı düşülür.

## Değişen dosyalar (dosya:satır)

- `unity/Assets/Scripts/Enemies/EnemyKinds.cs` — `KindDef.contactFraction` alanı :80; 17 türün değeri :247, 250, 253, 256, 264, 270, 286, 292, 298, 304, 310, 316, 322, 328, 334, 339, 344.
- `unity/Assets/Scripts/Enemies/EnemyModelRig.cs` — mixer alanları :46–53; B-05 sabitleri/durum :56–75; `animSource`/`staticBody` :53–54, 106–107; `PlayLegacyFade` :554–563; `Play` güncellemesi (baseKey, legacy saldırı/flinch koruması, mixer) :565–592; `EnsureGraph` :599–615; `ConnectAttackClip` :622–626; `ConnectFlinchClip` :633–637; `DeathAlts`/`FlinchAlts` + `PickRandomClip` :643–657; `PlayDeath` :663–686; `PlayAttack` :718–750; `AttackContact` :753–757; `CancelAttack` :760–768; `WarnMissingAnim` :771–777; `PlayFlinch` :784–806; `FadeLegacyToBase` :809–811; `EndAttack` :818–823; `UpdateAnimation` :827–885; `DriveMixer` :889–917; `LateUpdate` içinde `UpdateAnimation(Time.time)` :929.
- `unity/Assets/Scripts/Enemies/EnemyBody.cs` — `AttackAnimAlts` :980; `BeginAttackAnim` :986–990; `CancelAttackAnim` :993–996; `AttackSnap` artık `ModelRig.AttackContact()` çağırıyor :999–1003; `TakeHit` → `PlayFlinch()` :1111; `TakeBossHit` → `PlayFlinch()` :1583; `PlayDeath` çağrısı (zaten vardı, imza aynı) :1247.
- `unity/Assets/Scripts/Enemies/EnemyAI.cs` — telegraf başında `BeginAttackAnim()` :370 (Kırağı Kristali), :383 (Kemik Çağıran kanal), :456 (Bombacı fünyesi), :479 (menzilli: Arbalest/Kâhin), :511 (Küf Anası spor çemberi), :530 (T4 gecikmeli mayın), :571 (Küf Anası yakın), :592 (`UpdateCaster`), :683 (boss hamleleri: sarsıntı, hücum, Kül Halkası, Kül Yağmuru, Emme, Saat Kadranı, baraj); telegraf iptali `CancelAttackAnim()` :159 (faz kilidi), :174 (sersemleme), :901 (duvara çarpma); yardımcı `BeginAttackAnim()` :975–979 (`windupTimer × max(1, WindupScale)`).
- `docs/art/enemies/animasyon-notlari.md` — bu rapor.

Dokunulmayanlar: `ArenaVisuals.cs`, `GeometryKit.cs`, `HandsModel.cs`, `Sfx.cs`, `GameFeel.cs` ve başka ajanların çalışma ağacındaki değişiklikleri. Commit edilmedi.

## Derleme

`dotnet build /tmp/hwcheck/hwcheck.csproj -p:UnityEditorData=/home/ubuntu/Unity/Hub/Editor/6000.7.1f1/Editor/Data` (Scripts/**/*.cs, netstandard2.1, C# 9, Unity 6000.7.1f1 referans derlemeleri): **0 hata, 0 uyarı**. Derleme çıktısı (bin/obj) sonra silindi. Unity'nin kendisi bu ortamda çalışmadığı için Playables grafiğinin çalışma zamanı davranışı bulut karesinde ilk kez görülecek.

## Bulut karesinde bakılacaklar

1. **Koşucu / Dev**: kırmızı telegraf dolarken düşman savurma pozunda mı; telegraf bitince darbe karesi (el silahla önde) ve ~0,05 sn donma görünüyor mu; ardından ~0,09 sn içinde yürüyüşe yumuşak dönüş var mı.
2. **Büyücü / Arbaletçi**: windup 0,72 / 1,1 sn, hız 0,6× tabanında → klip gecikmeli başlıyor. El kaldırıp nişan alma windup'ın son ~0,2 sn'sinde görünmeli; mermi çıkışıyla el ucu aynı karede mi.
3. **Kemik Çağıran kanalı (2,2 sn)**: `Spellcast_Summon` (4,3 sn) ~1,96× hızda; kanal bitince son pozda durup bırakıyor mu.
4. **Kül Muhafızı**: Kül Halkası (0,5 sn, hız 0,93×) ve hücum (0,72 sn) → `Punch` klibinin seçilen üçüncü yumruğu (cf 0,40) darbe anıyla çakışıyor mu. Çoklu yumruktan hangisinin "doğru" olduğu burada netleşir.
5. **Asit Kolosu**: sarsıntı 0,96 sn ve Emme 1,2 sn'de hız 0,6× + 0,57–0,81 sn gecikme → kafa savurması windup'ın son ~0,39 sn'sinde; erken kısımda düşman donuk duruyor mu, kabul edilebilir mi.
6. **Flinch**: boştaki düşmana vur → `Hit_A/B` kısa sarsıntı; ağır saldırı sırasında vur → saldırı kesilmeden üstüne binen yarım ağırlıklı sarsıntı. Art arda vuruşta 0,15 sn'de bir.
7. **Ölüm**: aynı türden birkaç kez öldür → `Death_A/B/C` varyantları değişiyor mu; ölüm sonu son pozda kalıyor mu, ceset temizliği bozulmamış mı.
8. **Statik gövdeler** (RuneBomber / RuneCask / IceShard): T-poz yok, konsolda eksik klip uyarısı spam'i yok.
9. **Konsol**: `[Hexwrath] B-05 animasyon …` satırları tür|klip başına bir kez; `saldırı klibi bulunamadı` uyarısı yalnız gerçekten eksikse ve bir kez.
10. **Legacy FBX türleri** (Yarasa, Kâhin, Küf Anası, Hükümdar, Kolos, Mushnub): flinch yalnız boştayken görünür; saldırı sırasında vurulunca flinch yok (bilinen sınır, aşağıda).
11. **Zaman özü (WindupScale 1,25)**: telegraf uzarken animasyon da aynı oranda uzuyor, temas yine sonda.

## Riskler ve doğrulanmamış noktalar

- **Darbe kareleri Unity'de ölçülmedi.** `contactFraction` değerleri Blender'da FBX/GLB klipleri üzerinden (el kemiği / baş ucu tepe hızı) bulundu. Unity'nin içe aktardığı klibin kare zamanlaması veya kemik seçimi farklıysa darbe karesi birkaç kare kayabilir; bulut karesinde gözle bakılmalı. Özellikle Warden `Punch` tek tepe değil, dört yumruk tepesinden seçilmiş bir değer.
- **Hız 0,6× tabanı** yüzünden uzun winduplarda (Kolos Emme 1,2 sn → 0,81 sn gecikme, Hükümdar sarsıntı 0,88 sn → 0,32 sn) klip geç başlıyor; telegrafın erken kısmında düşman donuk durabilir. Tabloda gecikmesi 0,2 sn'yi geçen 12 vaka var.
- **Legacy FBX'te flinch saldırı sırasında yok** (tek `Animation` kanalı); yalnız boştayken 0,2 sn oynuyor.
- **Playables çalışma zamanı test edilmedi.** `AnimationMixerPlayable` / `AnimationClipPlayable` kodu Unity 6000.7.1f1 referans derlemeleriyle 0 hata verdi, ancak ağırlık karışımı ve `applyRootMotion` davranışı ilk kez bulutta çalışacak. Bu sürümde `AnimationClipPlayable.SetClip` olmadığı için klip değişiminde mixer girdisine yeni bir playable bağlanıyor (`Disconnect` + `Connect`); her taban klip değişiminde grafik yeniden kuruluyor (saldırı sırasında da güvenli: ağırlıklar ve klip zamanı `DriveMixer`'da her kare yeniden uygulanıyor).
- **Statik gövde türlerinde `contactFraction` anlamsız** (0,5 varsayılan); `BeginAttackAnim` çağrılıyor ama `Resolve` klip bulamayınca uyarı yazmadan çıkıyor.
- **Ölüm varyantı dağılımı** eşit olasılıklı ama `Death_C_Skeletons` yalnız iskelet modellerde var; `Knight` ve `Rogue_Hooded`'da `Death_C` bulunmadığından o türlerde iki varyant kalıyor.
