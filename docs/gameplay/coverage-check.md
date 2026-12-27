# Kapsam kontrolü — spec §1–§19 vs kod (Byte, 28 Aralık 02:00)

Kaynak: `docs/gameplay/expansion-spec.md` §1–§19, `unity/PHASE2_WORKLOG.md` (159 satır, son kayıt ~01:25 §17), `unity/Assets/Scripts/` (güncel çalışma ağacı) ve `Resources/Audio` + `Resources/Art/Vfx` dosya listesi. Kod okundu, değiştirilmedi.

**Commit'siz çalışma notu:** Ağaçta Ordis'in henüz commit etmediği boss 2. faz + recolor işi duruyor (`EnemyAI.cs`, `EnemyRagdoll.cs`, `BossFx.cs`, `RecolorTable.cs`, `ArenaVisuals.cs` + `arch_boss_*`). Bu raporda bu dosyalar **"commit'siz"** diye işaretli; kanıt satır numarası çalışma ağacındandır, derlenmiş/test edilmiş sayılmaz.

Kısa özet: **Yapıldı 17 · Kısmen 19 · Yok 26** (madde = spec'teki başlık/tablo satırı). İlk 10 dakikayı doğrudan etkileyen büyük bloklar (hub, silah, türler, boss) büyük ölçüde ayakta; **mekanik derinliği (domino, ortam tepkimeleri, Bedel zarı, S1–S12, Y1/Y2) neredeyse hiç yok** ve bunlar final APK için zorunlu değil.

---

## 1. Yapıldı (kanıt)

| Bölüm | Madde | Kanıt |
|---|---|---|
| §2 | Elit düşman (zar, sıfat, taç, halka) | `RunManager.cs:409` (kat/döngü tablosu), `EnemyKinds.RollEliteAffix/BuildEliteMark`; WORKLOG 150–159; 44–46 SS. Taç okunurluğu kusuru §19b-3'te açık. |
| §6g | Silah Kuşanma: 6+1 silah, aşılama, mühür taşıma, Öz Yükü, fırlatma | `Magic/WeaponData.cs` (7 silah, fiyat/satır 61–79), `PlayerCombat.Weapon.cs:121,135,257,466,503` (1,5 sn uçuş), WORKLOG 96–105 |
| §7, 7a–7e | Kor Kırığı, oyma 2/4/7, Eldiven Ocağı 3/5/8/12, Silah Rafı, başlangıç çekilişi | `MetaProgress.cs:43–46,126–129`, `RunDraw.cs`, WORKLOG 139–149; EditMode 38/38 |
| §9d | Çemberde canlı dilim | `MetaProgress.cs:128`, `HubScreen.cs:916` |
| §10a B4 | Ölüm ekranı kırık satırı + ÇEMBER butonu | `RunManager.BuildShardLine`, WORKLOG 139–149; 34 SS |
| §10d Y3 | Fırlatma Boşluğu (uçuş 1,5 sn) | `PlayerCombat.Weapon.cs:20,620` |
| §12a | İşaretli dilim = son koşunun sol el özü | `HubScreen.cs:936` |
| §12c | "Bu koşu hedefi" şeridi (K(n+1), kat×2 kırık, öneri, en iyi) | `HubScreen.cs:952–968` (`RefreshGoal`) |
| §13a H1–H6 | Vuruş hissi (kıvılcım, mikro durma, hasar sayısı, sarsıntı, flaş/kül, son vuruş) | `HitFeedback.cs:30,128`, WORKLOG 133–138 |
| §14 O1–O7 | Kırık yağmuru, nabız, uyandırma satırı, üç yuva, basılı tut, ilk açılış, Döngü 2 halkası | `HubScreen.cs:108,288,343,403,465,508,824,944`; WORKLOG 139–149 |
| §14b | Hazır kırık metinleri (M1–M4) | `RunManager.BuildShardLine`, WORKLOG 145 |
| §14c | Satın alma = kuşanma, damga, yuva durumları | `HubScreen.cs:717–726` |
| §15, 15a | 7 silah özel kuralı (kalkan kırma, hat %60, kendine savurma, kanatma, 1,2 sn sarsma, Kör Pala 3. vuruş) | `PlayerCombat.Weapon.cs:262,326–368`; WORKLOG 122–131 |
| §16 | İpuçları (T1–T9: korPala, solEl, ozYuku, parry, ilkOlum, hubHarca, ilkSilah, agirVurus) | `Core/Tips.cs` (8 bayrak); WORKLOG 141 |
| §10g T1,T2,T3,T4,T5,T7,T8,T9,T10 | Tür mekanikleri (kor kıvılcımı, üçlü yelpaze, sekmeli kor, kırağı zinciri, siper duvarı, kesilen kanal, sürü çöküşü, spor çemberi, zincir bağı) | `EnemyAI.cs:432,458,477,958,994`, `KindFx.cs:78–260`, `EnemyRagdoll.cs:813`; WORKLOG 150–159 |
| §17 | 11 tür + modeller + KindFx + tür davranışları | `EnemyKinds.cs:10–21,153,252–272`, `EnemyModelRig.cs`, `RunManager.cs:359,428`; WORKLOG 150–159; EditMode 42/42 |
| §18a–h (büyük kısım) | Boss tablosu, faz 2, zırh, hamleler, ödül kaideleri | `RunManager.cs:1216–1264` (KADİM ÖFKE / MUHAFIZ KALBİ / USTALIK / ÖZ AÇILIŞI), WORKLOG `0304649` |

---

## 2. Kısmen (ne var, ne eksik)

| Bölüm | Madde | Var | Eksik |
|---|---|---|---|
| §3 | Boss 2. faz | **commit'siz:** `EnemyAI.cs:578–598` (Kül Halkası, Kül Yağmuru, Kolos ember, Hükümdar saat), `:781–814` (faz geçişi 1,8 sn + `boss_phase2_1`), `:863` `boss_rewind_1`; `BossFx.cs` (AshRain, RingWave, AcidPool, TimeZone), `EnemyRagdoll.cs:98–118` zırh parçaları | Commit yok, test/build yok; 18h-8'deki "parçalı zırh yok / sersem direnci yok" açıkları bu diff'te kapanmış görünüyor, doğrulanmalı. §3'ün K1'de kapalı olması (`K4+`) kontrol edilmeli. |
| §5 | Denge | Elit zarı tablosu `RunManager.cs:409`; tür çekilişi %62 | Hasar/hız ölçek formülü (`1+(kat−1)×0,05`, `min(1,15,…)`) kodda doğrulanamadı; boss odasında 2 can kristali yok. |
| §6c | Parry yavaşlaması + zayıflık | Zayıflık penceresi `PlayerCombat.cs:498–503` (boss 2,5 sn, ×1,4, zırh yok, %30 yavaş), HUD altın çizgi `WorldHealthBar.cs:77`, mermi iadesi `EnemyProjectile.cs:94–124` | `Time.timeScale` 0,35 / 0,45 sn yavaşlama yok (`GameFeel` yalnız hitstop); elit zayıflığı 1,5 sn değil; `parry_perfect_1.wav` dosyada var, kodda çağrılmıyor. |
| §6d | Bedel gerçek bahis | 3 anlaşma + REDDET kaidesi `RunManager.cs:1081–1105` | Zar/oran dilimi, üç sonuç yazısı, "Ret diğerlerini söndürür" yok; Ret şu an +15 can veriyor. Yeni 3 anlaşma (§4b) yok. |
| §6e | Daireyi Kır → çarpıklaşma | `circlebreak` anlaşması `RelicDealData.cs:103,185` | Çarpıklaşma 0–3 seviyesi ve `corruption_crack_sheet` yayılımı yok. |
| §6f | Oyma etkileri | Oyma verisi, canlı dilim, uyandırma metinleri (`MetaProgress.cs:224`) | Oymanın koşu içi etkisi (sıfat/uyandırma) kodu ayrıca doğrulanmadı; Forge aşılama +1 `PlayerCombat.Weapon.cs:634` var. |
| §10a B1 | Öz Yükü görünür | Sağ el dairesinde 3 nokta + dolu/boş durum (WORKLOG 114–120) | `charge_ring.png` ve ekran kenarı öz rengi parlaması bağlanmadı (kodda 0 referans). |
| §10a B2 | Parry altın anı | Parry halkası `PlayerCombat.cs:519–525`, "PARRY" yazısı | `parry_perfect_1` yok, `Sfx.Duck(0.25,0.45)` yok (Duck yalnız Sessiz Mızrak'ta), 0,45 sn yavaşlama yok. |
| §10d | Y1, Y2 | — | Y1 aşılama izi, Y2 mühür yankısı (%50) yok. |
| §10e | Parse VFX bağlama | `hit_spark_sheet` + `ash_stain_1..3` bağlı (`HitFeedback.cs:30,128`) | `parry_ring_gold`, `weakness_crack`, `charge_ring`, `pedestal_beam`, `damage_vignette_arrow`, `corruption_crack_sheet`, `flame_*` kodda çağrılmıyor (dosyalar `Resources/Art/Vfx`'te duruyor). |
| §10g T6 | Arbaletçi Nişan Çizgisi | `arbalest_aim_1.wav` hazır | Nişan çizgisi ve parry ile ok döndürme yok (`arbalest_aim_1` kodda 0 referans). |
| §10g B | Boss 2. faz hamleleri | **commit'siz:** Kül Halkası `EnemyAI.cs:578–590,694`, Balçık Dalgası (`BossFx.AcidPool`), Geri Sarma (`:863`, `LockRewind`) | Commit/test yok. |
| §11 | Öz hissi (12 satır) | Tek `EssenceHit` sesi (`RunManager.cs:971`) | Öz başına pitch tablosu (1,15 / 0,85 / 0,70 …) yok, sabit 0.8. |
| §12b | Silah Rafı sırası/fiyatı | Paslı Pala 4, Mızrak 5, Topuz 7, Orak 8, Çekiç 10 doğru (`WeaponData.cs:64–79`) | Savaş Baltası 8 (spec 6) → sıralama bozuk (§19a #12). |
| §13b/13c | UI düzeltme listesi | 00:15 commit'i (`114–120`) 16+ maddeden çoğunu kapattı (mini harita, kaideler, can barı konumu, aşırı yay) | 13c #15 sol joystick, #16 sayı biçimi (0.82 → 0,82), #19 düşman barı palet dışı, #20 gizli düğüm ikonu; 13b #16 "Development Build" açık. |
| §17a | Recolor | **commit'siz:** `RecolorTable.cs` (148 satır), `EnemyModelRig.cs:171` | Commit/test yok; §19b-2 (gövde renkleri palet dışı) bu tabloyla kapanıyor mu SS ile bakılmalı. |
| §18h-8 | Boss bilinen açıklar | **commit'siz:** `boss_phase2_1` çağrılıyor (`EnemyAI.cs:814`), zırh parçaları (`EnemyRagdoll.cs:98–118`), parry kısıtı (`PlayerCombat.cs:489–490`) | Commit yok. |
| §18g | Boss odası görselleri | **commit'siz:** `ArenaVisuals.cs` boss kemeri + `arch_boss_{warden,colossus,sovereign}.png` | `ArchNames` (satır 271) yeni kemerleri içermiyor; boss kemerinin ayrı yoldan bağlandığı diff'te görülüyor, SS yok. |
| §19a | Hub denetimi 15 madde | Rapor 01:40'ta verildi | Henüz uygulanmamış (34–43 SS'leri 19a öncesi). |

---

## 3. Yok (hiç dokunulmamış)

| Bölüm | Madde | Not |
|---|---|---|
| §1 | 8 yeni türün orijinal adları (Yarasa, Şişkin, Taş Muhafız, Kemik Fısıldayıcı, Sıçan, Ağcı, Pusu Yılanı, Mantar Çağırıcı) | §17'de 11 farklı türle değiştirildi; kapsam dışı sayılmalı. |
| §4a | 7 yeni eser (`emberCage`, `ashCloak`, `sealHunter`, `bloodClock`, `chainHeart`, `greedyEye`, `echoStone`) | `RelicDealData.cs` eski 22 id; yeni 7 yok. |
| §4b | 3 yeni anlaşma (`stoneoath`, `twinseal`, `greed`) | `DealData` yalnız 9 + `circlebreak`. `DealIconId` (RunManager:1067–1071) sadece eski anlaşmalara yeni ikon adı takıyor; mantık yok. |
| §4c | Mühürler `shockRing`, `twinPath` | `SpellSealType` 6 mühür (`SpellCraftTypes.cs:43–48`), ikisi yok. |
| §4d | İmzalar Kemik Çanı, Fırtına Girdabı, Kan Mızrağı | `SpellSignatures` yalnız Kıyamet Güllesi + Sessiz Mızrak (`SpellCraftTypes.cs:84–90`). |
| §6a | Ortam tepkimeleri (su birikintisi, yağ lekesi, mantar yatağı, kırık rün taşı) | Kodda iz yok. |
| §6b | Ragdoll domino bonusu (≥4 m/s, 8–40, 0,6 sn, "DOMİNO ×N", %25 kırık) | Kodda yok ("domino" yalnız yorum/ipucu metni). |
| §8a | Hasarsız oda | Yok. |
| §8b | Boss sonrası üçlü pedestal | 18f kararı: uygulanmayacak (kapsam dışı). |
| §8c | Başlangıç armağanı (3 pedestal) | Yok. |
| §8d | Döngü 2/3 içerikleri (3 düşman + 2 sıfat, faz 3 + biyom) | Yalnız O7 vitrini var; içerik yok, tasarım notu da gelmedi. |
| §8e | Kanlı dal | Yok. |
| §8f | Günlük tohum | Yok. |
| §9a | Kırık İzi | Yok (yalnız oyma uyandırma metninde ad geçiyor). |
| §9b | Yeminli Oda kapı tint'i | Yok. |
| §9c | Sıra Bozan Sunak | Yok. |
| §9e | Tek Vuruşluk Ölüm Anı (0,4 sn) | Yok. |
| §10a B3 | Kapı dili (kapıda oda türü ikonu) | Yok. |
| §10a B5 | İlk oda öğretici (2 zayıf koşucu, Öz Yükü kapalı) | Yok. |
| §10a B6 | Boss öncesi hazırlık odası | Yok. |
| §10a B7 | Domino sesi | Yok (domino yok). |
| §10b | C1 süre baskısı, C2 sersem bitirici, C3 altın rün mıknatısı | Üçü de yok. |
| §10c | S1–S12 (12 fikir) | Hiçbiri yok. |
| §10d | Y7 (oyma ilerleme çubuğu), Y8 (YENİ REKOR damgası) | Yok (`bestFloor` var, damga yok). |
| §10g T11 | Sessiz Suikastçı: Yansıyan Duman | Yok. |
| §10i | Biyom kapısı + motif bağlama | `Resources/Art/Env/Gates/` (6) ve `Motifs/` dosyaları var; kodda yükleme yok. |

---

## 4. Öncelik listesi — final APK (06:15) öncesi

Sıra: oyuncunun ilk 10 dakikada gördüğü şey → boss → cila. "İş" tahmini: düşük (<30 dk), orta (30–90 dk), yüksek (>90 dk).

| # | Madde | Neden şimdi | İş |
|---:|---|---|---|
| 1 | **Commit'siz boss 2. faz + zırh + recolor + boss kemeri çalışmasını derle, testleri koştur ve commit et** | Ağaçtaki en büyük kod bloğu (≈700 satır diff); derlenmezse 06:15 build'i de düşer. Recolor ilk 10 dakikada görülen tür renklerini düzeltiyor. | Orta |
| 2 | **§19a hub açıkları (34–43):** sayaç pill taşması, "OYULDU/AÇIK" kontrastı, seçili dilim `gold` kenar, Savaş Baltası 6 kırık + sıra, DİRİL butonunu kaldır (veya kırık kesintisiyle), zafer ekranı kat numarası/istatistik kartı | Hub ilk 5 dakikada ve her ölümde görülen ekran; yanlış kat numarası ve bedava DİRİL doğrudan oyuncuya yanlış bilgi veriyor. | Orta |
| 3 | **B5 ilk oda öğretici:** ilk run'ın ilk odası 2 zayıf koşucu, Öz Yükü kapalı, pedestal yok, "Savur, duvara çarptır" ipucu | Oyunun ilk 30 saniyesi; oyuncu şu an 4–5 düşmanla ve tüm sistemler açık başlıyor. | Orta |
| 4 | **Parry yavaşlaması + altın an:** `Time.timeScale` 0,35 / 0,45 sn, `parry_perfect_1`, `Sfx.Duck`, elit zayıflık 1,5 sn | Savaş hissinin en güçlü tek anı; ses dosyası hazır, zayıflık altyapısı (`WeakTimer`) zaten var. | Düşük |
| 5 | **VFX bağlama:** `parry_ring_gold`, `weakness_crack`, `charge_ring`, `pedestal_beam` (dosyalar hazır, kodda 0 referans) | Aynı anda hem parry anını hem Öz Yükü'nü hem kaide seçimini görünür kılar; yeni çizim gerekmez. | Düşük |
| 6 | **Düşman görselleri (19b):** can barı rengi `hpLow/hpHigh`/`gold`, uçan türler `flightAlt` yüksekliğinde, elit tacı `gold` 3 ◆ düzgün, Mushnub/Kâhin/Muhafız recolor doğrulaması | Savaşta ilk 1–3 dakikada görülen düşmanlar; palet dışı bar renkleri ve yerde duran yarasası en göze batan kusurlar. | Düşük |
| 7 | **T6 Arbaletçi nişan çizgisi** (`arbalest_aim_1` ile 1,1 sn çizgi, parry'de ok döner) | Menzilli düşmanın telegrafı yoksa K3'te adaletsiz vuruş hissi; ses hazır. | Orta |
| 8 | **Boss odası cilası:** `arch_boss_*` kemerinin SS ile doğrulanması, boss ödül ikonlarının `gold`'a çekilmesi (§13b-11), boss parry/sersem direncinin bir SS ile teyidi | Boss 10 dakikanın finali; görsel doğrulama yoksa 18g'nin bağlandığı kanıtsız kalır. | Düşük |
| 9 | **Yayın hijyeni:** "Development Build" yazısını kapat, hub arka planını koyulaştır (19a-14), 1280×800 + 844×390 SS'i al ve ölç | Erken APK 68.9 MB alındı; "Development Build" yazısı ve ölçülmemiş dar ekran final APK'da görünür risk. | Düşük |
| 10 | **Yeni içerik paketi (opsiyonel, zaman kalırsa):** §4a 7 eser + §4b 3 anlaşma + §4c 2 mühür (`shockRing`, `twinPath`) | İlk 10 dakikayı doğrudan değiştirmez (gizli oda/boss ödülü); ama boss ödülü ve Bedel odası şu an hep eski havuzdan geliyor. Zaman yetmezse APK sonrasına bırakılabilir. | Yüksek |

**Bilinçli kapsam dışı (APK için yapılmayacak):** §6a ortam tepkimeleri, §6b domino, §6d zar/oran, §10b C1–C3, §10c S1–S12, §10d Y1/Y2/Y7/Y8, §10g T11, §10i kapı/motif, §8a/8c/8e/8f, §9a/9b/9c/9e, §8d Döngü 2/3 içerikleri (tasarım notu gelmedi).

**Bilinen sınır:** 1280×800 ve 844×390 ekran görüntüsü yok; ölçüm kod üzerinden tahmini. Bu iki boyut için tek bir SS turu (#9) ölçü riskini kapatır.
