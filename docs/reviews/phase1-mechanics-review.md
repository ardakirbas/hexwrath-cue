# Hexwrath — Faz 1 Mekanik ve Oynanış İncelemesi

**Gerekçe.** Oynanış kodu (HEAD `2527809` + çalışma ağacındaki bekleyen değişiklikler) satır satır okundu, sayılar koddan çıkarıldı; ölçüt `roguelike`, `fps-shooter`, `level-design` ve `game-ai` checklistleri. `review-atlas.md`'de kapatılan kalemler (parry yavaş çekimi, DİRİL açıklaması, öğreticide 2 zayıf Koşucu, hasar vinyeti, girdi tamponu, parry önceliği, HUD) doğrulandı; aşağıda yalnız hâlâ geçerli olanlar "hâlâ açık" etiketli. Görsel konular başka raporda; HUD'a yalnız oynanışı engellediği yerde değinildi.

## 1. Tek sayfa özet

1. **Meta ödüllerinin yarısı vitrin:** Oyma 3 hiç uygulanmıyor (`MetaProgress.cs:237-238`), Oyma 1 metinleri yalnız HubScreen'de, BloodPact'in "+3 can" yarısı yok (`DeathEchoSystem.cs:15,72` ↔ `RunManager.cs:298-300`), ExtraChoice sunakta çalışmıyor.
2. **Parry zayıflığı normal düşmanda hasar vermiyor:** `EnemyBody.cs:992-1063` WeakMult/WeakNoArmor'u yok sayıyor; parry yalnız %30 yavaşlatıyor.
3. **Ocak'ta sınırsız alım:** `RunManager.cs:1865-1870` seçim sonrası `OpenForge()` yeniden açılıyor → ÖFKE 15 korla sınırsız yığılıyor.
4. **Ağır vuruş her silahta en iyi hamle; Kör Pala bitiricisi hasar artırmıyor** (`PlayerCombat.Weapon.cs:290-305`): ağır DPS 1,30–2,02×, kombo DPS'i ağır spam'in altında (25,2 vs 40,4).
5. **Silah varsayılanı Öz Çarkı'nı öldürdü:** `PlayerCombat.cs:234` silah takılıyken uyum kontrolü atlanıyor → 12 özlük çark ölü kural.
6. **P0 — Öğretici sonrası iyileşme yok (hâlâ açık):** K1'de Ocak yok, Sunak can vermiyor; ilk savaş odasına ~31 canla giriliyor.
7. **P0 — Erken ölümde DİRİL kilitli (hâlâ açık):** 5 kırık eşiği; kat 1–3 ölümü 1–4 kırık.
8. **Döngü kırık farmı:** `RunManager.cs:1387` `runAwarded=false`; `MetaProgress.cs:120-125` Loop'u içermiyor.

## 2. Bulgular

### P0

**P0-1 · Öğretici sonrası iyileşme yok — hâlâ açık.**
*Kanıt:* `RunManager.cs:1005-1013` öğretici bitişinde yalnız kapı açılıyor, can doldurulmuyor; K1'in özel odası Sunak (`FloorMap`), Sunak can vermiyor. Öğretici düşmanı 41 HP/3 hasar; 1–2 vuruş yiyen oyuncu ilk savaş odasına yaralı giriyor. O1 ipucu 0,8 sn'de açılıyor (`587-596`), düşman 1,6 sn'de doğuyor → okuma çakışıyor.
*Neden:* İlk run adaleti kanıtlamalı; yaralı başlayıp ölen oyuncu haksızlığı hatırlar, DİRİL de kilitli (P0-2).
*Çözüm:* Öğretici bitişinde `Hp = MaxHp`; K1'de ilk savaş öncesi Sunak'ta bir kerelik "Kurban" (+40 can); O1 ipucu 0,3/1,4 sn, ilk düşman 2,2 sn. *Efor S, risk düşük.*

**P0-2 · Erken ölümde DİRİL erişilemez — hâlâ açık.**
*Kanıt:* `MetaProgress.cs:120-125` tam = `kat×2 + elit + 3×boss`, ölümde `ceil(×0,5)`; `RunManager.cs:79,83` `ReviveCost=5`. Kat 1 ölümü 1, kat 3 ölümü 3, kat 4 (elitsiz) 4 kırık → 5 için kat 5 ya da elit/boss şart. Açıklama eklendi (`1326-1328`) ama buton kilitli.
*Neden:* İkinci şans, hedef kitlenin en çok öldüğü kat 1–4'te görünmüyor.
*Çözüm:* Eşiği 3 yap + ilk run ücretsiz; ya da eşik toplam kırık bakiyesine baksın. *Efor S, risk orta (kırık enflasyonu; run başına 1 sınırı zaten var).*

### P1

**P1-1 · Ölüm-dönüş ve oyma sisteminin bağlanmamış parçaları.**
*Kanıt:* `MetaProgress.cs:237-238` `CarvedRuleDamageMult`/`CarvedSelfBurn` hiç okunmuyor; `Awaken`/`Carvings` grep'i yalnız `HubScreen.cs`; `RunManager.cs:198` yalnız `FixedStartEssences` (Oyma 2). `DeathEchoSystem.cs:15,72` BloodPact "+3 can" metni, kodda yalnız `DamageTakenMult *= 1.20` (`RunManager.cs:298-300`), `RunMods.ActiveVow` başka yerde okunmuyor. `ExtraChoice` yalnız `RelicDealData.cs:71`; `OpenAltar` (`1513-1605`) kaide eklemiyor. `DeathEchoSystem.cs:109` `BossRevengeMult` ve `RecordBossDeath/Kill` çağrılmıyor.
*Neden:* Oyuncu kırık harcayıp metni okuyor, karşılığını almıyor; 12 dilimlik ana hat 3 kuraldan 2'sinde boş, Oyma 3 (84 kırık) en pahalı vaat.
*Çözüm:* Oyma 3'ü hasar yoluna tek çarpan + yakma olarak bağla; Oyma 1 metnini uygula ya da kaldır; BloodPact'i öldürmeye, ExtraChoice'ı ortak kaide sayısına bağla; ölü boss intikamını bağla ya da sil. *Efor M, risk düşük-orta (tek kademe, istiflenmez).*

**P1-2 · Parry zayıflığı normal düşmanda hasar vermiyor.**
*Kanıt:* `PlayerCombat.cs:545-551` `SetWeakness(2.5, 1.4, true, 1, 0.7)`; `EnemyBody.cs:1054` `dmg = damage * EffectiveArmor(armorPierce)`; WeakMult/WeakNoArmor yalnız `ApplyRawDamage:298` ve `TakeBossHit:1520-1531`'de okunuyor. Normal düşmanda tek etki `WeakSlow` (`255`).
*Neden:* 0,30 sn'lik parry penceresi oyunun beceri tavanı; ödül yalnız yavaşlama olunca oyuncu risk almayı bırakıyor.
*Çözüm:* `TakeHit` başında `if (WeakTimer > Time.time) { dmg *= WeakMult; if (WeakNoArmor) armorPierce = 1f; }`. *Efor S, risk orta (normal TTK ~%30 kısalır; K1–K3 yeniden ölçülmeli).*

**P1-3 · Ocak'ta sınırsız alım.**
*Kanıt:* `RunManager.cs:1671-1748` `OpenForge`, `1865-1870` seçim sonrası yeniden çağrılıyor. ÖFKE +%10 hasar 15 kor, İYİLEŞME 35 can 8, form ustalığı 12, mühür 10, katman 14. Gelir: öldürme 3+⌊(F−1)/2⌋, oda 6+(F−1), boss (25+2F)×(1+0,2×Loop).
*Neden:* Fırsat maliyeti sıfır; toplamsal ÖFKE sınırsız hasar, İYİLEŞME sınırsız can demek.
*Çözüm:* Ziyaret başına 1 alım (`CloseForge`) ya da her tekrarda fiyat ×1,75; ÖFKE en fazla 3 kademe. *Efor S, risk düşük.*

**P1-4 · Ağır vuruş her silahta en iyi hamle — hâlâ açık.**
*Kanıt:* `PlayerCombat.Weapon.cs:290-305`; Kör Pala finisher'ı `WeaponHitDamage(false)` (hafif hasar) + savurma ×1,2. Tablo 1: ağır/hafif DPS 1,30–2,02; 3'lü kombo DPS'i her silahta ağır spam'in altında.
*Neden:* Tek optimal tuş var; hafif dokunuş ve kombo vitrin, mobilde dokun-tut eşiği (0,30 sn, `TouchControls.cs:998`) zaten keşfedilmeye muhtaç.
*Çözüm:* Finisher hasarı ×1,35 (Kör Pala dahil); ağırın üstünlüğünü hasardan zırh delme (+%30) ve sersemletmeye (+0,4 sn) kaydır (ağır çarpanı 1,9→1,55); hafif seri +%8. *Efor M, risk orta.*

**P1-5 · Form makası: Yumruk 123,5 DPS, Totem 16,8 DPS — hâlâ açık.**
*Kanıt:* Tablo 3. `TotemEntity.cs:15-18` 16 hasar/0,95 sn, 6 nabız, 6,2 m; `SpellProjectile.cs:48,412-431` Burgaç 13/0,34 = 38,2 DPS; Küre 34/0,56 = 60,7.
*Neden:* Melee riski 2×'i açıklar, 7,3×'i açıklamaz; Totem tek hedefte boş, öz imzası da orada en zayıf (Guc 0,5 → yanma 1,5; Yumruk'ta 3,9).
*Çözüm:* Totem 16→22, aralık 0,95→0,85 (25,9 DPS); Şok Dalgası merkez 22→26; Yumruk 42→36 veya menzil 2,7→2,4 m. *Efor S, risk düşük.*

**P1-6 · Silah varsayılanı Öz Çarkı uyumunu öldürdü.**
*Kanıt:* `PlayerCombat.cs:234`; run Kör Pala ile başlıyor (`RunManager.cs:198`) → `EssenceWheel` komşuluk/6 istisna çifti kuralı hiç çalışmıyor; crackedMirror, circlebreak, WheelBroken zayıf kalıyor.
*Neden:* Çark en özgün parçaydı; oyuncu onu hiç görmüyor, "her run farklı" hissi yarıya iniyor.
*Çözüm (karar gerekli):* Ya çark "komşu mühür %25 güçlü" kuralına dönüşür, ya BIRAK ile büyüye dönüş uyumlu öze +%15 hasar verir. *Efor S–M.*

**P1-7 · K1–K3 havuzu dar; Kırağı Kristali K3'te doğmuyor.**
*Kanıt:* `EnemyKinds.cs` minFloor: Kırağı Kristali, Çağıran, Suikastçı min 4; K1 (KK) → Yarasası, Rün Fıçısı, Arbaletçi + konuk; K3 (DCK) → Arbaletçi + konuk. `190`: elite şansı `0.10 × max(0, loop−1)` → 2. döngüde bonus 0.
*Neden:* İlk 3 kat çeşitlilik vaadini kurar; aynı 3–4 düşman "her run aynı" dedirtir.
*Çözüm:* Kırağı Kristali ve Çağıran min 4→3; K1'e sabit 1 Rün Fıçısı; formül `loop`. *Efor S, risk düşük.*

**P1-8 · Döngü kırık farmı; döngünün kendi içeriği yok.**
*Kanıt:* `RunManager.cs:1387` `runAwarded=false` → her döngüde tam ödül; `MetaProgress.cs:120-125` Loop'suz. Döngü içeriği: HP ×(1+0,25×Loop), hasar ×(1+0,12×Loop), +1 düşman, elite +%10.
*Neden:* "Devam" bir meydan okuma değil, ödül tekrarı.
*Çözüm:* `loopAwarded` bayrağı; döngüye özgü içerik (bir mühür kilitli "Çürük Döngü", çift sıfat, 1 yeni boss varyantı). *Efor M.*

### P2

- **Boss tekrarı (hâlâ açık):** `RunManager.cs:951-957` `floor % 6` → 0–3 Warden, 4 Colossus, 5 Sovereign; Warden 6 katta 4 kez.
- **Masaüstünde R onaysız yeni run (hâlâ açık):** `TouchControls.cs:1139`; mobilde etkisiz.
- **Mobil kare hızı/ısı ayarı kodda yok (hâlâ açık):** `targetFrameRate`/`QualitySettings` grep'i boş.
- **Sunak kilitli ödül sırası sabit:** `RunManager.cs:161-180` `NextLockedEssence` dizi sırası → her run aynı öz→form→mühür.
- **K1'de rota yok:** `FloorMap` K1 `[1,2,1]`, parçalar farklı katmandan ve K1'de katman ≤1 hariç → tek yol.
- **Burgaç'ta HeavyMass ×1,12 yok:** `SpellProjectile.cs:412-431`.
- **Boss zırhı okunaksız (kısa):** hasarın %75'i zırha gidiyor (`EnemyBody.cs:1520-1531`) ama zırh miktarı ekranda yok → "hasar vermiyorum" hissi; parça üstü birikimli sayı yeterli.

## 3. Denge tabloları

**Tablo 1 — Silah DPS'i (tek hedef, zırhsız; döngü = savurma + max(0,05, ara×cd − savurma/2))**

| Silah | Hafif DPS | Ağır DPS | Ağır/Hafif | 3'lü kombo DPS | Fiyat |
|---|---|---|---|---|---|
| Kör Pala | 27,8 | 40,4 | 1,46× | 25,2 | 0 |
| Paslı Pala | 27,1 | 35,1 | 1,30× | 30,4 | 4 |
| Kırık Mızrak | 33,3 | 52,8 | 1,58× | 40,9 | 5 |
| Savaş Baltası | 22,6 | 44,5 | 1,97× | 30,5 | 6 |
| Zincirli Topuz | 21,8 | 36,4 | 1,67× | 27,3 | 7 |
| Kemik Orak | 29,5 | 44,9 | 1,52× | 35,5 | 8 |
| Taş Çekiç | 19,5 | 39,3 | 2,02× | 26,5 | 10 |

*Dengesizlik:* En yüksek tek hedef DPS 5 korluk Kırık Mızrak'ta (52,8); 10 korluk Taş Çekiç 39,3. Fiyat ↔ DPS ters; Mızrak'ın dar yayı (22°) dengeleyici ama delmesi (arkadaki 2 hedefe %60) bunu da telafi ediyor.

**Tablo 2 — Kör Pala ağır vuruşla TTK (19 hasar, 0,47 sn)**

| Düşman | K1 (×1,0) | K4 (×1,48) |
|---|---|---|
| Kemik Sürüsü | 2 vuruş · 0,66 s | 3 · 1,13 s |
| Rün Fıçısı | 3 · 1,13 s | 4 · 1,60 s |
| Koşucu / Yarasası | 4 · 1,60 s | 6 · 2,54 s |
| Arbaletçi / Çağıran | 5 · 2,07 s | 7 · 3,01 s |
| Sessiz Suikastçı | 9 · 3,95 s | 14 · 6,30 s |
| Mezar Muhafızı (≈211) | 12 · 5,36 s | 17 · 7,71 s |
| Küf Anası | 21 · 9,59 s | 31 · 14,29 s |
| Zincir Yüzbaşısı (≈448) | 24 · 11,00 s | 35 · 16,17 s |

**Tablo 3 — Form DPS'i ve öz imzası ölçeği (Guc)**

| Form | Tek hedef DPS | Kapsam | Guc | Ateş yanma (3×) | Buz (2,5×) | Kan (4×) |
|---|---|---|---|---|---|---|
| Yumruk | 123,5 | 2,7 m / 46° | 1,3 | 3,90 | 3,25 | 5,20 |
| Tırpan | 75,0 | 3,3 m / 72°, 3 hedef | 1,1 | 3,30 | 2,75 | 4,40 |
| Çekiç | 66,7 | r 3,6 | 1,2 | 3,60 | 3,00 | 4,80 |
| Mızrak | 61,1 | delme 1, 44 m/s | 1,0 | 3,00 | 2,50 | 4,00 |
| Küre | 60,7 | r 2,3 | 1,0 | 3,00 | 2,50 | 4,00 |
| Sallama | 51,7 | 2 hedef | 1,2 | 3,60 | 3,00 | 4,80 |
| Zincir | 41,9 | 3 zıplama (%12 azalan) | 0,8 | 2,40 | 2,00 | 3,20 |
| Burgaç | 38,2 | r 2,5 içinde | 0,6 | 1,80 | 1,50 | 2,40 |
| Şok Dalgası | 26,8 | r 4,2 | 0,6 | 1,80 | 1,50 | 2,40 |
| Totem | 16,8 | r 6,2, tüm hedefler | 0,5 | 1,50 | 1,25 | 2,00 |

*Dengesizlik:* Öz kimliği (yanma, donma, kanama) melee formlarda Totem'in 2,6 katı güçlü; öz seçimi melee formda neredeyse form seçimi kadar belirleyici, Totem'de değil.

**Tablo 4 — Bosslar ve kat yapısı (etkin ham hasar = zırh/0,75 + kalan can; zırh HP'si katla ölçeklenmez)**

| Boss / Kat | Can | Zırh | Etkin | Kör Pala ağır | Yumruk + Kör Pala |
|---|---|---|---|---|---|
| Warden / K1 | 360 | 225 | 585 | 14,5 s | 3,6 s |
| Colossus / K5 | 672 | 400 | 1 072 | 26,5 s | 6,5 s |
| Sovereign / K6 | 645 | 265 | 910 | 22,5 s | 5,6 s |
| Warden / Döngü 2 K1 | 585 | 225 | 810 | 20,0 s | 4,9 s |

*Dengesizlik:* Yumruk + Kör Pala ham DPS'de Warden'ı 3,6 sn'de eritiyor (kaçınma ile 10–15 sn); zırh parçaları hedefli nişan istemiyor, her vuruş zırha işliyor → "zırhı kırma" beceri değil sadece süre. Oda sayıları: K1 7, K2 8, K3 9, K4 10, K5 11, K6 12, K7 13, K8 14, K9 15 (savaş odası K1'de 4, K9'da 11).

**Tablo 5 — Meta ekonomi (kırık)**

| Kalem | Maliyet | Toplam |
|---|---|---|
| Oyma 1 / 2 / 3 (12 dilim) | 2 / 4 / 7 | 24 / 48 / 84 |
| Ocak kademeleri (4) | 3 / 5 / 8 / 12 | 28 |
| Silahlar (6) | 4–10 | 40 |
| Perkler (9 kademe) | 3–14 | 74 |
| **Toplam** | | **298** |

*Kazanım:* kat F → tam `2F + elit + 3×boss`, ölümde yarısı: kat 1 ölümü 1, kat 3 ölümü 3, kat 5 ölümü 5, kat 9 zaferi (2 boss, 3 elit) 27; Isı ×1,0–1,8. Ortalama 4,5 kırık/run ile 298 ≈ **66 run**; 7 silah, 3 oyma, 14 eserlik içerik için eğri çok uzun (oyma 2/3/5 ya da kat başına 3 kırık daha uygun).

## 4. Skill perspektifinden eksikler

**Roguelike.** Koşu çeşitliliği zayıf: tohum `Random.Range(1,999999)` ile rastgele (günlük tohum yok), Sunak sırası sabit, 6 katta 3 boss var ve Warden 4 kez geliyor, K1–K3'te rota yok. Risk-ödül katmanı tek (Bedel odaları, circlebreak); yeni öz/form yalnız Sunak'ta sıralı; meta ölçütü tutmuyor, oymaların 2/3'ü çalışmıyor.

**FPS-shooter.** Geri bildirim güçlü: hitstop, hasar vinyeti, parry yavaş çekimi, girdi tamponu, aim assist (Küre 26 m/13°/0,85; Mızrak 30 m/8°/0,92). Eksik: zayıf nokta yok, boss zırh parçasına nişan ödüllendirilmiyor; düşmanlar arası rol yok (menzilli arkada durmuyor, tank öne çıkmıyor); takım davranışı ve yeni düşman tanıtımı yok.

**Level-design.** K1'de bile tek yol; oda kimliği 4 şekil + "temizle, kapı açılsın" döngüsüne inmiş; gating parça toplama (K1–2'de 2, K3+'ta 3 parça, farklı katmandan) ve Muhafız/Gizli kapıları `KeyComplete` istiyor (`RunManager.cs:1148-1158`) → ödül "yolda" değil "sonunda"; keşif ve geri dönüş yok.

**Daha ne yapabiliriz.**

*Günlük Tohum.* `FloorSeed`'i tarihten gelen sabit tohuma bağlamak: aynı harita, çekiliş ve Sunak sırası. Sınırlı içerikte tekrar oynanabilirliği ikiye katlar; `FloorSeed` tek noktadan geçtiği için iş yalnız tohumu dışarıdan vermek.

*Rota seçimi.* K1'de bile iki kapı: biri savaş, biri "kısa ama ödülsüz" ya da "uzun ama Ocak'lı", kapı üstünde ikon. Roguelike'ın ilk kararı budur; şu an oyuncu ilk 10 dakikada koridor öğreniyor. `FloorMap` K1'i `[2,1,1]` yapmak yeterli.

*Hasarsız oda ödülü.* Odayı hasarsız temizleyene ekstra kor ya da 1 kırık: parry/blok öğrenimini ödüllendirir, P1-2 ile aynı hedefe bakar. 0,30 sn pencereli sistemde riske iten tek teşvik "daha hızlı ölüm" olmamalı.

*Ölüm fısıltısını göreve çevirmek.* Altyapı hazır: ölümde "sonraki run'da X türünden 3 öldür → +2 kırık". Ölüm ekranı "kaybettim" değil "görev aldım" olur, meta geliri ölüm başına 1–3 kırıktan bağımsız bir hatta taşınır.

*Düşman tanıtımı ve hedef oda.* K4'te ilk görülen Küf Anası ve Çağıran için 1,5 sn'lik ipucu kartı; `KeyComplete` yerine "anahtar taşıyan Muhafız" — ödül odada doğar, oyuncu onu önceliklendirmek zorunda kalır. Taksonomi iyi ama öncelik sırasını öğretecek yönlendirme yok.

## 5. Sonraki 3 sprint

**Sprint 1 — "Adalet" (P0 + S eforlu P1).** P0-1 öğretici iyileşmesi ve O1 zamanı; P0-2 DİRİL eşiği 3 + ilk run ücretsiz; P1-2 `TakeHit` zayıflık çarpanı; P1-3 Ocak tekrar alımı; P1-4 Kör Pala finisher hasarı; P1-7 minFloor ve elite formülü; P2 R tuşu onayı. Her biri için `Phase1CoreTests`'e birim test.

**Sprint 2 — "Meta gerçek olsun".** P1-1 (Oyma 3, Oyma 1 metinleri, BloodPact, ExtraChoice, boss intikamı), P1-5 form makası (Totem/Şok Dalgası/Yumruk), P1-8 döngü ödülü + Çürük Döngü, Tablo 5 eğrisinin yeniden ölçümü. Sprint sonunda 3 oyma da etkili.

**Sprint 3 — "Çeşitlilik".** P1-6 Öz Çarkı kararı (kullanıcı onayıyla), Sunak rastgele sırası, K1 rota seçimi, boss rotasyonu, günlük tohum, hasarsız oda ödülü, üçlü kaide. Sprint sonunda ilk 3 kat her run farklı okunuyor.

**Kullanıcıya sorulacak kararlar:** (1) Oyma 3 sabit "×2 hasar + her atışta yakma" mı, yoksa seçilebilir birkaç kural mı? (2) Ocak'ta ÖFKE sınırsız kalsın mı, ziyaret başına 1 alım mı? (3) Silah varsayılanı korunurken Öz Çarkı uyumu kalksın mı, "uyumlu öz +%15 hasar"a mı dönüşsün? (4) DİRİL eşiği 3 kırığa inip ilk run ücretsiz olsun mu?
