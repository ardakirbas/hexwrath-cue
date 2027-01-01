# Hexwrath — Faz 1 Zorluk ve Mekanik Düzeltmeleri (v2)

**Ne yapıldı.** Oyun "baya kolay" olduğu için hem zorluk ayarı hem de `phase1-mechanics-review.md`'deki P0/P1/P2 bulgularının çoğu tek seferde uygulandı. Tüm sayılar önce bir Python denge modelinde ölçüldü, sonra koda yazıldı; her değişikliğin dosya:satırı aşağıda. Commit/push yapılmadı, her şey çalışma ağacında duruyor. Görsel işe (doku, VFX, el modeli) dokunulmadı.

**Derleme.** `Scripts/**` ve `Tests/**` (EditMode + PlayMode) ayrı ayrı derlendi: **0 hata, 0 C# uyarısı**. Testler Unity içinde koşulmadı (sandbox'ta PlayMode koşucusu yok); testlerin derlendiği doğrulandı, davranışı değişen 4 test dosyası yeni kurallara göre güncellendi.

## 1. Tek bakışta

| # | Değişiklik | Etki |
|---|---|---|
| 1 | Ağır vuruş spam'i kapandı: ağır çarpanlar 1,30–1,60'a indi, ağırın üstünlüğü hasardan **zırh delme (%30) + sersemletme (+0,4 sn)**'ye kaydı, hafif seri +%8 (maks +%16) ve bitirici ×1,70 kazandı | Ağır/hafif DPS oranı 1,46–1,95 → **1,13–1,19**; Kör Pala kombo DPS'i 25,2 → 34,1 (ağır spam'in üstünde) |
| 2 | Form makası 7,35× → **3,33×**: Yumruk 42→32, Tırpan 36→29, Çekiç 48→38, Gürz 30→26; Şok Dalgası 22→30, Totem 16→24 (aralık 0,95→0,85), Burgaç ×1,38 | Yumruk DPS 123,5 → 94,1; Totem 16,8 → 28,2; Şok 26,8 → 36,6; Burgaç 38,2 → 52,7 |
| 3 | Öz imzası melee'de kısıldı, alan formlarında güçlendi (Yumruk 1,3→1,1, Çekiç/Gürz 1,2→1,05, Totem 0,5→0,7, Şok/Burgaç 0,6→0,7) | Yumruk/Totem imza oranı 2,60× → **1,57×** |
| 4 | Düşman zorluğu: can **1 + 0,15×(kat−1) + 0,15×döngü** (önce 1 + 0,12 + 0,12), hasar artık ölçekleniyor **(1 + 0,06×(kat−1)) × döngü**, oda başına düşman 3 + ⌊0,6×(kat−1) + 0,5×katman⌋ + döngü | Koşucu K9 133 → 150 can; Koşucu pençesi K9 9 → 13,3; K7+ odalarda 1–2 düşman fazla |
| 5 | Elit şansı K1 %0, K2–3 %12, K4–6 %22, K7–9 %30, döngü +%10 (tavan %50) — eski formüldeki `loop−1` hatası düzeldi | 2. döngü K4 18% → 32% |
| 6 | Boss zırhı artık canla ölçekleniyor (`armorScale = MaxHp / taban can`); boss saldırı hasarı da ölçekleniyor; boss intikamı bağlandı | K6 Sovereign zırh 265 → 398, etkin can 837 → 1 014; K9 Warden 786 → 1 026 |
| 7 | Parry zayıflığı normal düşmanda da hasar veriyor (`WeakTimer` → ×2,5 / elit ×1,5) | Parry penceresi artık gerçek ödül |
| 8 | Kırık ekonomisi: oyma 2/3/5 (toplam 156 → 120), kazanç kat×3 + elit×2 + boss×4, DİRİL eşiği 5 → **3** ve **ilk run ücretsiz** | Ortalama 4,72 → 7,18 kırık/run; tahmini tamamlanma 63 → 36 run |

## 2. Değişiklik tablosu (dosya:satır — önce → sonra)

### Silah (`Gameplay/PlayerCombat.Weapon.cs`, `Magic/WeaponData.cs`)
| Dosya:satır | Önce | Sonra |
|---|---|---|
| `WeaponData.cs:61,64,67,70,73,76,79` | heavyMult 1,9 / 1,8 / 2,0 / 2,2 / 2,0 / 1,9 / 2,2 | **1,55 / 1,60 / 1,45 / 1,30 / 1,40 / 1,45 / 1,30** |
| `WeaponData.cs:149-155` | — | `FinisherMult 1.70`, `LightStreakBonus 0.08`, `HeavyArmorPierce 0.30`, `HeavyStunBonus 0.40` |
| `WeaponData.cs:95` | — | `Affinity(WeaponId)` → silahın uyum özü (tablo §5) |
| `PlayerCombat.Weapon.cs:51,97,114,125,217,250` | — | `weaponStreak` (0..2): hafif isabetle artar, ağır/bitirici ve kombo zaman aşımı sıfırlar |
| `PlayerCombat.Weapon.cs:308-315` | bitirici = hafif hasar; hafif sabit | bitirici = `WeaponHitDamage(false) × 1,70 × streak`; hafif `× (1 + 0,08×streak)` |
| `PlayerCombat.Weapon.cs:551,567` | ağır vuruş zırh delmez | ağır vuruş `pierce 0,30` + normal düşmanda `+0,4 sn` sersemletme (tavan 2,6 sn) |
| `PlayerCombat.Weapon.cs:70-71,310,748` | — | uyumlu sol el özü → silah hasarı **+%15**; HUD'da "UYUM ÖZÜ X ✓ (+%15)" |

### Büyüler (`Magic/SpellDataTables.cs`, `Spells/*`)
| Dosya:satır | Önce | Sonra |
|---|---|---|
| `SpellDataTables.cs:106` | Şok Dalgası 22 | **30** |
| `SpellDataTables.cs:107` | Ağır Yumruk 42 | **32** |
| `SpellDataTables.cs:108` | Tırpan 36 | **29** |
| `SpellDataTables.cs:109` | Totem 16 | **24** |
| `SpellDataTables.cs:112` | Yere Çakılan Çekiç 48 | **38** |
| `SpellDataTables.cs:113` | Zincirli Gürz 30 | **26** |
| `SpellDataTables.cs:210` | — | `FormBalanceMult`: Burgaç ×1,38 (bkz. §6) |
| `PlayerCombat.cs:113`, `UI/CraftWheelUi.cs:651,699` | FormPower = ustalık × RunMods | ek olarak `× FormBalanceMult(form)` (HUD önizlemesi de aynı) |
| `EssenceSignature.cs:32-39` | Yumruk 1,3 · Tırpan 1,1 · Çekiç 1,2 · Gürz 1,2 · Zincir 0,8 · Burgaç 0,6 · Şok 0,6 · Totem 0,5 | **1,1 · 1,0 · 1,05 · 1,05 · 0,9 · 0,7 · 0,7 · 0,7** |
| `TotemEntity.cs:17,19` | aralık 0,95 sn, hasar 16 | **0,85 sn, 24** (yalnız bu iki sabit; dosyanın görsel kısmı başka ekibin) |
| `Spells/SpellCombat.cs:48,157-165` | Oyma 3 okunmuyor; `pierce` sabit | **Oyma 3 gerçek:** `dmg × 2` (istiflenmez) + her isabette 3 sn yanma; ayrıca `extraPierce` parametresi (silah ağır vuruşu) |

### Düşmanlar (`Enemies/*`, `Gameplay/RunManager.cs`)
| Dosya:satır | Önce | Sonra |
|---|---|---|
| `EnemyBody.cs:1060` | parry zayıflığı normal düşmanda yalnız yavaşlatıyordu | `WeakTimer > 0` → `dmg × WeakMult` (zırh delmeden bağımsız) |
| `EnemyBody.cs:1369,1389-1391` | boss zırhı sabit (225 / 400 / 265) | `× MaxHp / BossBaseHp` (360 / 480 / 430), en az ×1 |
| `EnemyBody.cs:1531` | boss intikamı yok | `× BossRevengeMult(ölüm sayısı)` (+%10/ölüm, maks +%20) |
| `EnemyAI.cs:123-129,683,698,748` | hasar ölçeği yok | `ScaleDamage(mult)`: saldırı, şarj, slam ve halka dalgası |
| `EnemyKinds.cs:182-186` | 0 / .10 / .18 / .25 + 0,10×(loop−1) | **0 / .12 / .22 / .30 + 0,10×loop, tavan 0,50** |
| `EnemyKinds.cs:275,292` | Kırağı Kristali, Kemik Çağıran min kat 4 | **min kat 3** |
| `RunManager.cs:777` | 3 + ⌊0,55(F−1) + 0,45×katman⌋ + döngü | **3 + ⌊0,60(F−1) + 0,50×katman⌋ + döngü** (kapasite sınırı aynı) |
| `RunManager.cs:786-787` | can 1 + 0,12(F−1) + 0,12×döngü; hasar 1 | **can 1 + 0,15(F−1) + 0,15×döngü; hasar (1 + 0,06(F−1)) × LoopDmgMult** |
| `RunManager.cs:886-907` | — | K1'in ilk savaş odasında 1 **Rün Fıçısı** garantili (elit zarından önce) |
| `RunManager.cs:943,1021` | — | spawn ve boss doğuşunda `AI.ScaleDamage(dmgScale)` |

### Meta, ekonomi ve akış (`Core/MetaProgress.cs`, `Gameplay/RunManager.cs`)
| Dosya:satır | Önce | Sonra |
|---|---|---|
| `MetaProgress.cs:55,60-66` | oyma 2/4/7 (156), toplam sabit yazılıydı | **2/3/5 (120)** + `TotalCarveCost()` (Hub "◆84" → dinamik) |
| `MetaProgress.cs:127-131` | tam = 2F + elit + 3×boss | **tam = 3F + 2×elit + 4×boss**, ölümde yarısı (yukarı yuvarlanır, en az 1) |
| `MetaProgress.cs:135-140` | `AwardRun(...)` | ek `shardOverride` (delta yazımı için; 0 yazılabilir) |
| `RunManager.cs:79,82-83,90` | DİRİL = 5 kırık | **3 kırık + ilk run ücretsiz** (`ReviveCostNow`, `CanRevive`) |
| `RunManager.cs:198-200,2101` | — | `firstRunFreeRevive = runsFinished == 0 && totalDeaths == 0` (yeni run ve kayıttan devam) |
| `RunManager.cs:1375-1379,1397` | "DİRİL ◆5", kilit mantığı | "DİRİL ÜCRETSİZ" / "DİRİL ◆3", kilit yalnız ücretliyken ve kırık yetmezken |
| `RunManager.cs:1243-1254` | her zaferden sonra `runAwarded=false` → döngü farmı | boss ölümü kaydı + **delta yazımı** (`awardedShardBaseline`): döngü yalnız yeni öldürülen elit/boss farkını verir |
| `RunManager.cs:141,1096` | O1 0,8 sn · ilk düşman 1,6 sn · öğretici sonu cansız | **O1 0,3 sn · ilk koşucu 1,4 sn · ikinci 2,4 sn · öğretici sonunda can dolu** |
| `RunManager.cs:1040,1070` | `RecordBossKill` yok; Kan Yemini "+3 can" yazıyor ama yok | boss öldürme kaydı; **her öldürmede +3 can** |
| `RunManager.cs:1564-1580,1591-1660` | Sunak sırası sabit (dizi sırası) | kilitli havuzdan **tohumlu rastgele** öz/form/mühür |
| `RunManager.cs:1673-1683` | Sunak can vermiyor | **K1 Sunağında 4. kaide: KURBAN (+40 can)** |
| `RunManager.cs:1684-1720` | GENİŞ SUNAK hiç çalışmıyor | perk varsa Sunak'ta **+1 kaide** (Öz Aşısı / Form Ustalığı / Mühür Ustalığı); gizli odada zaten çalışıyordu |
| `RunManager.cs:1857-1872` | ÖFKE sınırsız | **run başına en fazla 3** (kaide metni "bu run X/3") |
| `RunManager.cs:1991-2001` | Ocak seçimden sonra yeniden açılıyordu | **ziyaret başına tek alım**: kaideler kapanır, oda temizlenir, kapı açılır |
| `UI/TouchControls.cs:329,1144-1152` | R onaysız yeni run | **1,5 sn içinde ikinci R** onayı + "YENİ RUN: R'YE TEKRAR BAS" |
| `Gameplay/Phase1Bootstrap.cs:61-62` | kare hızı sınırı yok | `targetFrameRate = 60`, `vSyncCount = 0` |
| `UI/HubScreen.cs:331,991,1038-1043,1144` | "◆84", "Havuza yeni seçenek" (kodda karşılığı yok), oyma 3 metni belirsiz | toplam maliyet dinamik; oyma 1 metni **"Dilimi aç (2 ve 3'ün ön koşulu)"**; oyma 3 **"her vuruş düşmanı yakar; hasarı ×2"** |

## 3. Önce / sonra (model çıktıları)

### Silah DPS'i (tek hedef, zırhsız, Öz Yükü yok)
| Silah | Hafif DPS | Ağır DPS (önce → sonra) | Ağır/Hafif (önce → sonra) | Kombo DPS (önce → sonra) |
|---|---|---|---|---|
| Kör Pala | 27,8 | 40,4 → **33,0** | 1,46 → **1,19** | 25,2 → **34,1** |
| Paslı Pala | 27,1 | 35,1 → **31,2** | 1,30 → **1,15** | 30,4 → **32,4** |
| Kırık Mızrak | 33,3 | 52,8 → **38,3** | 1,58 → **1,15** | 40,9 → **41,4** |
| Savaş Baltası | 20,8 | 39,8 → **23,5** | 1,91 → **1,13** | 27,8 → **26,8** |
| Zincirli Topuz | 21,8 | 36,4 → **25,5** | 1,67 → **1,17** | 27,3 → **27,6** |
| Kemik Orak | 29,5 | 44,9 → **34,3** | 1,52 → **1,16** | 35,5 → **36,8** |
| Taş Çekiç | 17,4 | 34,0 → **20,1** | 1,95 → **1,15** | 23,4 → **22,6** |

Okuma: hiçbir silahta ağır spam artık kombo DPS'inin üstünde değil (Mızrak 38,3 < 41,4; Kör Pala 33,0 < 34,1). Ağır vuruş yine iyi: zırh deliyor, sersemletiyor, savuruyor — ama artık "dokun-tut" tek optimal tuş değil.

### Form DPS'i (tek hedef; 1. kat, ustalık yok)
| Form | Bekleme | Önce | Sonra | Değişim |
|---|---|---|---|---|
| Ağır Yumruk | 0,34 sn | 123,5 | **94,1** | 0,76× |
| Tırpan | 0,48 sn | 75,0 | **60,4** | 0,81× |
| Yere Çakılan Çekiç | 0,72 sn | 66,7 | **52,8** | 0,79× |
| İnce Mızrak | 0,36 sn | 61,1 | 61,1 | — |
| Ağır Gülle | 0,56 sn | 60,7 | 60,7 | — |
| Zincirli Gürz | 0,58 sn | 51,7 | **44,8** | 0,87× |
| Zincir | 0,62 sn | 41,9 | 41,9 | — |
| Girdap Küresi (Burgaç) | 0,95 sn | 38,2 | **52,7** | 1,38× |
| Şok Dalgası | 0,82 sn | 26,8 | **36,6** | 1,36× |
| Rün Totemi | 0,85 sn | 16,8 | **28,2** | 1,68× |

Makas (en yüksek/en düşük): **7,35× → 3,33×**. Totem hariç doğrudan hasar makası 4,60× → 2,57×. Melee hâlâ ~1,8× önde: riski ve menzilsizliği bunu açıklıyor, 7 katı açıklamıyordu.

### Düşman canı (1. döngü)
| Kat | Önce çarpan | Sonra çarpan | Koşucu (68 taban) | Kâhin (78) | Mezar Muhafızı (115) |
|---|---|---|---|---|---|
| K1 | 1,00 | 1,00 | 68 | 78 | 115 |
| K3 | 1,24 | **1,30** | 84 → **88** | 97 → **101** | 143 → **150** |
| K5 | 1,48 | **1,60** | 101 → **109** | 115 → **125** | 170 → **184** |
| K6 | 1,60 | **1,75** | 109 → **119** | 125 → **136** | 184 → **201** |
| K9 | 1,96 | **2,20** | 133 → **150** | 153 → **172** | 225 → **253** |

K1 Kör Pala hafif vuruşu (10) ile Koşucu ~6,8 vuruş; 3'lü kombo ~2,0 sn. Tek vuruşla ölüm yok: Koşucu pençesi K1 9, K6 11,7, K9 13,3 (oyuncu 100 can).

### Düşman hasarı çarpanı (yeni)
| Kat | Döngü 1 | Döngü 2 | Döngü 3 |
|---|---|---|---|
| K1 | 1,00 | 1,15 | 1,30 |
| K3 | 1,12 | 1,29 | 1,46 |
| K6 | 1,30 | 1,49 | 1,69 |
| K9 | 1,48 | 1,70 | 1,92 |

Örnek: Kolos slamı 24 → K5'te 30,5; Arbaletçi oku 12 → K9'da 17,8.

### Elit şansı (oda başına, katman ≥ 2)
| Kat | Döngü 1 (önce → sonra) | Döngü 2 | Döngü 3 |
|---|---|---|---|
| K1 | 0% | 10% | 20% |
| K2–K3 | 10% → **12%** | 10% → **22%** | 20% → **32%** |
| K4–K6 | 18% → **22%** | 18% → **32%** | 28% → **42%** |
| K7–K9 | 25% → **30%** | 25% → **40%** | 35% → **50%** |

### Oda başına düşman (katman 1/2/3, kapasite 8)
| Kat | Önce | Sonra |
|---|---|---|
| K1 | 3/3/4 | 3/**4**/4 |
| K2 | 4/4/4 | 4/4/**5** |
| K6 | 6/6/7 | 6/**7**/7 |
| K7 | 6/7/7 | **7/7/8** |
| K9 | 7/8/8 | **8/8/8** |

### Boss (zırh artık canla ölçekleniyor)
| Kat / Boss | Can | Zırh (önce → sonra) | Etkin can (önce → sonra) | TTK silah kombosu | TTK Yumruk spam | TTK karışık (%65 uptime) |
|---|---|---|---|---|---|---|
| K6 Sovereign | 645 | 265 → **398** | 837 → **1 014** | 29,8 sn | 10,8 sn | 12,2 sn |
| K9 Warden | 648 | 225 → **405** | 786 → **1 026** | 30,2 sn | 10,9 sn | 12,3 sn |
| K12 / Döngü 2 | 1 262 | 265 → **778** | 1 300 → **1 983** | 58,3 sn | 21,1 sn | 23,8 sn |

Eski hâlde K6 Warden'ı Yumruk spam 6,3 sn'de eritiyordu; şimdi ilk boss (K1 Warden) hızlı, sonrası dişli.

### Kırık ekonomisi
| Senaryo | Önce | Sonra |
|---|---|---|
| K1 ölüm | 1 | **2** |
| K3 ölüm | 3 | **5** |
| K4 ölüm (1 elit) | 5 | **7** |
| K6 ölüm (1 elit, 1 boss) | 8 | **12** |
| K9 zafer (2 elit, 2 boss) | 26 | **39** |

Ortalama getiri 4,72 → **7,18 kırık/run**; toplam meta maliyeti 298 → **262**; tahmini tamamlanma **63 → 36 run**. Örnek oyuncu profiliyle (K2–K7 ölümleri, sonra K9 zaferleri) tüm ağaç 28 → 23 run.

## 4. İnceleme bulguları: kapananlar

| Bulgu | Durum | Nerede |
|---|---|---|
| **P0-1** Öğretici sonrası iyileşme yok | **Kapandı** — öğretici sonunda can dolu; K1 Sunağında KURBAN +40 can; O1 0,3 sn, ilk koşucu 1,4 sn | `RunManager.cs:1096, 1673-1683, 141` |
| **P0-2** Erken ölümde DİRİL kilitli | **Kapandı** — eşik 3 kırık + ilk run ücretsiz | `RunManager.cs:79-90, 1375-1379` |
| **P1-1** Bağlanmamış meta parçaları | **Kapandı** — Oyma 3 ×2 + yakma; Oyma 1 metni koddaki işleve çekildi; Kan Yemini +3 can; GENİŞ SUNAK +1 kaide; boss intikamı bağlandı | `SpellCombat.cs:157-165`, `RunManager.cs:1070, 1684-1720, 1243`, `EnemyBody.cs:1531`, `HubScreen.cs:1038-1043` |
| **P1-2** Parry zayıflığı hasar vermiyor | **Kapandı** — normal düşmanda ×2,5 (elit ×1,5) | `EnemyBody.cs:1060` |
| **P1-3** Ocak'ta sınırsız alım | **Kapandı** — ziyaret başına 1 alım, ÖFKE en fazla 3 | `RunManager.cs:1857-1872, 1991-2001` |
| **P1-4** Ağır vuruş her silahta en iyi | **Kapandı** — bkz. §3 silah tablosu | `WeaponData.cs:61-79,149-155`, `PlayerCombat.Weapon.cs:308-315,551,567` |
| **P1-5** Form makası 7,3× | **Kapandı** — 3,33× | `SpellDataTables.cs:106-113,210`, `TotemEntity.cs:17,19`, `EssenceSignature.cs:32-39` |
| **P1-6** Silah varsayılanı Öz Çarkı'nı öldürdü | **Kapandı (kararla)** — silah varsayılanı korunur, çark "uyum özü" kuralına dönüştü (+%15) | `WeaponData.cs:95`, `PlayerCombat.Weapon.cs:70-71,310` |
| **P1-7** K1–K3 havuzu dar; Kırağı K3'te yok | **Kapandı** — min kat 3, K1'de 1 Rün Fıçısı, elit `loop` hatası düzeldi | `EnemyKinds.cs:182-186,275,292`, `RunManager.cs:886-907` |
| **P1-8** Döngü kırık farmı | **Kapandı** — delta yazımı; döngü yalnız yeni elit/boss farkını verir | `RunManager.cs:1244-1254`, `MetaProgress.cs:135-140` |
| **P2** R onaysız yeni run | **Kapandı** — 1,5 sn içinde çift basış | `TouchControls.cs:329,1144-1152` |
| **P2** Mobil kare hızı ayarı yok | **Kapandı** — 60 FPS, vSync kapalı | `Phase1Bootstrap.cs:61-62` |
| **P2** Sunak kilitli ödül sırası sabit | **Kapandı** — tohumlu rastgele | `RunManager.cs:1564-1660` |

### Açık kalanlar (bilerek dokunulmadı)
- **Döngü içeriği yok (P1-8'in ikinci yarısı):** döngü artık kırık farmı sağlamıyor ama kendi içeriği de yok (Çürük Döngü mührü, çift sıfat, yeni boss varyantı). Ayrı içerik işi.
- **Boss rotasyonu (P2):** 6 katta 3 boss; Warden 4 kez geliyor. Yeni boss/varyant gerektiriyor.
- **K1'de rota seçimi (P2):** K1 hâlâ tek yol; `FloorMap` düzenlemesi + kapı ikonu işi.
- **"Uyandırır: …" satırları:** `AwakenName` metinleri hâlâ yalnız vitrin (koda bağlı değil). Oyma 1'in "havuza yeni seçenek" vaadini kaldırdım; "Uyandırır" ise ürün kararı gerektiriyor (ya düşman havuzuna gerçek varyant olarak bağlanmalı ya da satır kaldırılmalı).
- **Oyma 1'in bağımsız etkisi yok:** 2 kırığa alınır, 2 ve 3'ün ön koşuludur. Metin artık bunu dürüstçe söylüyor; ileride kendi etkisini vermek içerik işi.
- **Burgaç'ta HeavyMass ×1,12 yok (P2), boss zırhı ekranda görünmüyor (P2), hasarsız oda ödülü, günlük tohum:** sıradaki sprintlerin işi.

## 5. Uyumlu öz (Öz Çarkı kararı)

Silah varsayılanı (Kör Pala ile başlama) korundu; çarkın komşuluk kuralı silahın **uyum özü**ne uygulanıyor. Sol el büyüsünün özü uyum özüne eşit, komşu ya da istisna çifti ise (`EssenceWheel.CanPair`) silah hasarı **+%15**; uyumsuzsa ceza yok, sadece bonus yok. Her silahta 12 özün 4'ü uyumlu (~%33).

| Silah | Uyum özü | Uyumlu sol el özleri |
|---|---|---|
| Kör Pala | Ateş | Işık, **Ateş**, Taş, Buz (istisna: Ateş–Buz) |
| Paslı Pala | Asit | Kan, **Asit**, Kemik, Rüzgar (istisna: Rüzgar–Asit) |
| Kırık Mızrak | Rüzgar | Yıldırım, **Rüzgar**, Su, Asit (istisna: Rüzgar–Asit) |
| Savaş Baltası | Taş | Ateş, **Taş**, Yıldırım, Su (istisna: Taş–Su) |
| Zincirli Topuz | Yıldırım | Taş, **Yıldırım**, Rüzgar, Kemik (istisna: Yıldırım–Kemik) |
| Kemik Orak | Kan | Su, **Kan**, Asit, Zaman (istisna: Kan–Zaman) |
| Taş Çekiç | Taş | Ateş, **Taş**, Yıldırım, Su (istisna: Taş–Su) |

Karar gerekçesi: çarkı "silaha komşu öz" kuralına çevirmek yeni içerik gerektirmiyordu ve mevcut 6 istisna çiftini (ısı şoku, tutulma, zamansal kanama, kıyamet dalgası, ruh şoku, veba fırtınası) doğrudan silah oyununa taşıyor. HUD'da silah satırı "UYUM ÖZÜ X ✓ (+%15)" yazıyor.

## 6. Burgaç neden `FormPower` üzerinden güçlendirildi

Burgaç'ın hasarı `Spells/SpellProjectile.cs` içinde tick (13) ve patlama (26) sabitleriyle hesaplanıyor; bu dosya dokunulmaz listesindeydi (başka ekibin görsel/VFX çalışması). Bu yüzden Burgaç güçlendirmesi `SpellDataTables.FormBalanceMult(Vortex) = 1.38` ile yapıldı: `PlayerCombat.FormPower` (ve craft çarkı önizlemesi) bu çarpanı içeriyor, dolayısıyla Burgaç'ın tüm vuruşları ve HUD'da görünen hasar aynı oranda artıyor. Yan etki: Burgaç'ın öz imzası da aynı çarpanla güçlenir (imza `Guc` değeri de 0,6 → 0,7'ye çıktı). İleride `SpellProjectile.cs`'e dokunulursa sabitler oradan da ölçeklenebilir; davranış aynı kalır.

## 7. Riskler

- **Parry çok güçlü olabilir.** Normal düşmanda zayıflık ×2,5 (elit ×1,5), 2,5 sn. 0,30 sn'lik parry penceresini tutturan oyuncu için TTK ~%60 kısalıyor. Arda parry'i "fazla ödüllü" bulursa `WeakMult` değeri (2,5 → 2,0) ya da süre kısaltılabilir.
- **Kırık ekonomisi hızlandı.** Tamamlanma 63 → 36 run (hedef 30–40). 3 kırık/kat + elit×2 + boss×4 fazla gelirse kat puanı 3 → 2'ye çekilebilir; `MetaProgressTests` değerleri ona göre güncellenmeli.
- **K1 Sunağı 4 kaide.** İlk sunakta 4 seçenek var (3 armağan + KURBAN). Oyuncu KURBAN'ı seçerse bir öz/form/mühür açmamış olur; K1 dengesi için bilinçli.
- **Ocak tek alım.** Kor biriktirmenin anlamı arttı; 3. kattan sonra kor fazlası olabilir (ileride fiyat kademesi ya da ek kaide düşünülebilir).
- **Döngü ödülsüz gibi.** Döngüye devam eden oyuncu kırık kazancı olarak yalnız yeni elit/boss farkını görür. Döngünün kendi ödülü/ içeriği gelene kadar "devam" motivasyonu düşük kalır.
- **Testler Unity içinde koşulmadı.** 4 test dosyası güncellendi ve derlendi; PlayMode davranış testlerinin (dirilme akışı, öğretici zamanlaması, Sunak/Ocak kaide sayıları) Unity'de bir kez koşulması gerekir.

## 8. Arda'nın oynayıp ayarlayabileceği parametreler

| Ne | Şu an | Nerede |
|---|---|---|
| Ağır vuruş çarpanları | 1,30–1,60 | `WeaponData.cs:61-79` |
| Bitirici / hafif seri / ağır zırh delme / ağır sersemletme | 1,70 / +%8 (maks +%16) / %30 / +0,4 sn | `WeaponData.cs:149-155` |
| Uyum özü bonusu | +%15 | `PlayerCombat.Weapon.cs:70` |
| Form taban hasarları | Yumruk 32, Tırpan 29, Çekiç 38, Gürz 26, Şok 30, Totem 24 | `SpellDataTables.cs:106-113` |
| Burgaç çarpanı | ×1,38 | `SpellDataTables.cs:210` |
| Totem nabız | 24 hasar / 0,85 sn | `TotemEntity.cs:17,19` |
| Düşman can ölçeği | 1 + 0,15×(kat−1) + 0,15×döngü | `RunManager.cs:786` |
| Düşman hasar ölçeği | (1 + 0,06×(kat−1)) × döngü | `RunManager.cs:787` |
| Oda başına düşman | 3 + ⌊0,6×(kat−1) + 0,5×katman⌋ + döngü | `RunManager.cs:777` |
| Elit şansı | 0 / 12 / 22 / 30% + 10%/döngü, tavan 50% | `EnemyKinds.cs:182-186` |
| Boss zırh ölçeği | MaxHp / taban can | `EnemyBody.cs:1389` |
| Parry zayıflık çarpanı | ×2,5 (elit ×1,5) | `PlayerCombat.cs` `SetWeakness` çağrısı |
| Kırık kazancı | 3/kat + 2/elit + 4/boss | `MetaProgress.cs:127-131` |
| Oyma bedelleri | 2 / 3 / 5 | `MetaProgress.cs:55` |
| DİRİL | 3 kırık, ilk run ücretsiz | `RunManager.cs:79,198` |
| Ocak | tek alım, ÖFKE en fazla 3 | `RunManager.cs:1857,1991` |
| K1 Sunak KURBAN | +40 can | `RunManager.cs:1673-1683` |

## 9. Testler

| Dosya | Ne değişti |
|---|---|
| `Tests/EditMode/MetaProgressTests.cs` | oyma 2/3/5, `TotalCarveCost()=120`, yeni `ComputeRunShards` değerleri (9/5/6/11/20/10/37/19/3/2/2), `AwardRun` 6 ve 20 (toplam 26), oyma testleri 3/5 bedelle |
| `Tests/EditMode/EnemyKindsTests.cs` | elit tablosu 0/0.12/0.12/0.22/0.22/0.30/0.40/0.50; K3'te Kırağı Kristali ve Kemik Çağıran doğuyor |
| `Tests/EditMode/SpellDataTests.cs` | form taban hasarları (30/32/29/24/38/26) |
| `Tests/PlayMode/Phase1CoreTests.cs` | dirilme: ilk run ücretsiz (kırık düşmez), ikinci ölümde hak biter, K6'da ◆3; öğretici: O1 0,3 sn ve sonunda can dolu; Sunak: 4 kaide + KURBAN + rastgele kilitli öz; Ocak: tek alım → kaideler kapanır, kapı açılır |

Derleme: `Scripts/**` 0 hata 0 uyarı; `Tests/**` 0 hata (yalnız MSBuild'in proje dosyası yerleşimiyle ilgili uyarısı, kod uyarısı değil).
