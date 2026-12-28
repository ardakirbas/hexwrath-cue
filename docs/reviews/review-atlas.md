# Hexwrath — Denetim Raporu (Atlas)

Sürüm: `30d43f5` / Linux player `unity/Builds/Linux/Hexwrath.x86_64`
Tarih: 28 Aralık 2026
Kapsam: gerçek oynanış (AutoShot modları + elle oynanan bölümler) ve kaynak kodu okuması. Oyun kodu değiştirilmedi, commit atılmadı.

Kanıt görselleri: [`atlas-evidence/`](atlas-evidence/) (26 dosya, 1920×1080 referansından 1280×720'ye küçültülmüş kareler).

---

## 1. Metod ve kapsam sınırları

**Ne yapıldı**
- Oyun kendi kaydıyla (`XDG_CONFIG_HOME=/tmp/hexcfg_atlas`) ve kendi sanal ekranında (Xvfb `:81`) çalıştırıldı; Xvfb'de yazılımsal GL (llvmpipe) kullanıldı.
- AutoShot modlarıyla kareler toplandı: `start`, `tut`, `combat`, `kinds`, `boss`, `craft`, `hub`, `hub2`, `end`, `pause`, `parry`, `essences`, `floors`, `weapon`, `hands`, `hud`, `biomes`, `panel`. Loglarda 0 istisna (exception) var.
- Elle oynanan kısım: ana menü, giriş odası, portal, öğretici (O1–O3), duraklat, büyü çemberi, ESC/duraklat testleri.
- Kod okuması: `unity/Assets/Scripts/**` altında oynanış, UI, ekonomi, düşman, büyü ve ses sistemleri. Satır numaraları bu sürüme aittir.
- Ses dosyaları: 83 WAV dosyasının süresi ve loudness'ı (mean/max dB) ölçüldü.

**Ne yapılamadı / sınırlar**
- Gerçek FPS ölçülemedi: llvmpipe'da kareler yaklaşık 1 saniyede bir çiziliyor. Performans bulguları bu yüzden kod ve yapı çıkarımıdır, ölçüm değil.
- Ses dinlenemedi; yalnızca dosya ölçümleri var.
- Dokunmatik giriş fiziksel telefonda değil, yalnızca kod üzerinden denetlendi.
- Diriliş (DİRİL) akışı çalışır durumda gözlemlenemedi; kilit nedeni log ve koddan doğrulandı.

---

## 2. Bulgular (önem sırasına göre)

Her bulgu: **Ne / Nerede / Neden sorun / Çözüm / Önem**.

### P0 — Oynanabilirliği doğrudan kıranlar

#### P0-1. Karanlıkta düşmanlar görünmüyor
- **Ne:** Savaş odalarında düşmanların gövdesi neredeyse tamamen siyah. Ekranda yalnızca pembe can barları ve zayıf göz parıltısı kalıyor; düşmanı görmek için can barına bakmak gerekiyor.
- **Nerede:** `atlas-evidence/02_ogretici_O1_ipucu.jpg`, `20_kat3_dusmanlar.jpg`, `24_kilitli_cember_ozet.jpg`; `shots/85_slash1` (sadece can barları görünüyor). Log: `tut.log` → `Recolor model=Skeleton_Minion mats=2 tablo=0 sezgi=2 ilk=#120B0C(S) | skeleton=#120B0C(S) Glow=#050405(S)`; `kinds.log` → `Ghost_Skull #0A0809`, `Glub #0A0809`, `Barrel Wood #0A0809`; `boss.log` → `Demon_Main #0F090B`, `Goleling_Main #080609`, `Monkroose_Main #080607`. `kinds.log` Surface satırları: `tex=enemy_bone ... c=RGBA(0.071,0.044,0.047)` (doku atılıp düz renge çevriliyor). Kod: `Enemies/EnemyModelRig.cs` ~196–235.
- **Neden sorun:** Oyuncu vuruş zamanını, yönünü ve mesafesini okuyamıyor; rakip gövdesi olmayınca ragdoll, parry ve blok gibi sistemlerin geri bildirimi de görünmez oluyor. Karanlık atmosfer iyi ama düşman silueti öncelikli olmalı. Kök neden: KayKit iskelet rengi `Lerp(#1b1520, #a47c53, 0.18/0.58)` ile koyu tutulmuş, glow `new Color(0.02, 0.015, 0.02)`, ardından `c = b.linear * (0.72 + 0.28*lum)` çarpanı linear uzayda uygulanıyor ve rengi ikinci kez karartıyor. Tablo `tablo=0` ile boş kalmış.
- **Çözüm:**
  1. Linear çarpanı kaldır; sRGB tabanı en az `#3a3038` seviyesine çek ve recolor tablosuna minimum kontrast kuralı koy (luma ≥ 0.18).
  2. Gövdeye URP Renderer Feature ile rim ışığı + outline ekle; göz/rün emissive'ını en az `#ff6a3a` yap ve `emissionK` değerini yükselt.
  3. Düşman başına 1 zayıf point light (yakın mesafe) ekle; doku atlasını koruyup düz renge düşmeyi engelle.
- **Önem:** Kritik. Savaşın okunabilirliği buna bağlı.

#### P0-2. Portal kapısı düz bej/amber bir dikdörtgen
- **Ne:** Giriş odasındaki açık kapı, üzerinde rün olan bir kapı değil, parlak bej/amber bir blok gibi görünüyor.
- **Nerede:** `atlas-evidence/06_portal_kapisi.jpg`; `shots/77_face.png`, `81_in.png`; `kinds_4_lineup` içinde de kapı düz krem dikdörtgen. Kod: `Gameplay/ArenaBuilder.cs` ~337–352 (`PortalGlow` tek `MakeBox`, `portalGlowMat._EmissionColor = (1, 0.56, 0.24) * 0.42`), animasyon yok, sadece `SetActive`.
- **Neden sorun:** Oyuncunun ilk bulması gereken etkileşim noktası en zayıf görsel öğe. Işık/emissive statik olduğu için "açık kapı" hissi vermiyor; manuel oynanışta portalı bulmak birkaç deneme aldı.
- **Çözüm:** Gradyan + dönen rün halkası + parçacık efekti, emissive nabız ve bloom, çevresine oymalı taş çerçeve; açıkken zemin okunu kapıya yönlendir. Kapıdan geçerken kısa ses ve "Devam et" işareti.
- **Önem:** Kritik (ilk 10 dakikanın yön bulma adımı).

#### P0-3. Hasar flaşı tüm ekranı kırmızıya boyuyor
- **Ne:** Her hasarda ekranın büyük bölümü düz kırmızıya dönüyor; HUD da kırmızıya gömülüyor, iki ardışık kare neredeyse aynı.
- **Nerede:** `atlas-evidence/04_hasar_flasi_tam_kirmizi.jpg`, `05_hasar_flasi_ikinci_kare.jpg`, `22_ikinci_hasar_flasi_tut4.jpg` (`shots/84_tut3.png`, `84_tut4.png`; HP 79 ve 76). Kare analizi: kırmızı-baskın piksel %59.6 (normal %1.4), parlak kırmızı %36.8, köşe (143,6,6), üst-orta (110,3,3). Kod: `UI/HudController.cs` 127–146 (`BuildVignetteSprite`, `InverseLerp(0.45, 1.15, r)`), 859–868 (`a = min(0.45, DamageFlash*0.55 + lowHP)`); `Gameplay/PlayerCombat.cs` 623 (`damageFlash = 1f`), 654 (`-unscaledDeltaTime * 2.2`).
- **Neden sorun:** 128 px kare sprite 16:9 ekrana gerilince r = 0.45'lik daire ekranın büyük kısmını kaplıyor. Oyuncu bir sonraki saldırıyı göremiyor, HUD okunmuyor; ekran sarsıntısına yakın bir rahatsızlık veriyor ve her isabet aynı şiddette.
- **Çözüm:** Vinyet iç yarıçapını ≥ 0.75'e (kare oranıyla düzelt) çek, alfa üst sınırını 0.25'e indir, sönümü 0.35 sn yap. Üst üste hasarda azalan kazanç uygula. Zaten var olan yönlü hasar okunu (`ShowDamageDirection`, `damage_vignette_arrow`) öne çıkar. Vinyeti HUD'un alt katmanında tut (şu an ilk çocuk; sıralamayı koru).
- **Önem:** Kritik. Hasar almak cezalandırıcı değil, kör edici.

#### P0-4. Öğretici iki koşucuyla cezalandırıyor; oyuncu ilk odaya 31 canla giriyor
- **Ne:** Öğretici başlar başlamaz iki koşucu 1.6 ve 2.8 sn'de doğuyor, O1 ipucu 0.8–3.3 sn arasında ekranda kalıyor. İpucu okunurken oyuncu vuruluyor; ~5 saniye içinde can 100 → 88 → 79 → 76 → 31'e düşüyor. Öğretici bitince can doldurulmuyor; ilk gerçek odaya 31/100 ile giriliyor.
- **Nerede:** `atlas-evidence/02_ogretici_O1_ipucu.jpg`, `03_ogretici_saldiri_sonrasi_can31.jpg`, `04_hasar_flasi_tam_kirmizi.jpg`, `22_ikinci_hasar_flasi_tut4.jpg`, `26_egitim_sonrasi_can31.png` (Oda Temizlendi, CAN 31/100, KOR 0, ESER 0). Kod: `Gameplay/RunManager.cs` 388–397 (`ScaleHp(41/68)`, `ApplyTutorialWeakness()`), `Enemies/EnemyAI.cs` 118 (`moveSpeed 4.25`, `attackDamage 3`), `HudController.cs` `ShowTip 2.5f` (960, 435).
- **Neden sorun:** İlk izlenim: oyuncu kontrolü öğrenmeden hasar alıyor. Üstelik log'daki "3 hasar" değeri gözlemle çelişiyor: ilk vuruş 12 düşürdü (100→88), sonra −9, −3, −45. Yani öğretici zayıflatması ya uygulanmıyor ya da başka bir hasar kaynağı devrede; `ApplyTutorialWeakness` yalnızca `RunManager.cs` 394'te spawn sırasında çağrılıyor. Bu kod kontrol edilmeli. Öğreticiden 31 canla çıkmak, ilk gerçek odayı da adaletsiz kılıyor.
- **Çözüm:** İlk 4 sn düşman doğurma (veya tek koşucu), ipucu süresini 4 sn yap, öğreticide saldırıdan önce 0.6 sn okunur telegraph. Öğretici boyunca can yenilenir veya dokunulmazlık verilir; bitince canı doldur. `attackDamage` uygulanmasını log ile doğrula.
- **Önem:** Kritik (ilk 10 dakika).

#### P0-5. Düşük FPS'te kısa tuş basışları kaçıyor
- **Ne:** ESC'ye kısa basış duraklatıyor bazen, bazen hiçbir şey olmuyor. 0.3 sn basılı tutunca veya HUD'daki butona dokununca çalışıyor.
- **Nerede:** `shots/41`, `43`, `62`, `64` (kısa ESC → pause açılmadı), `65` (0.3 sn basılı → açıldı), `66` (HUD butonu → açıldı), `67`, `68` (kapandı). Kod: `UI/TouchControls.cs` 1017–1018, 1029–1030, 1040, 1070–1079; `UI/MenuScreens.cs` 417–423 (`wasPressedThisFrame`).
- **Neden sorun:** `wasPressedThisFrame` yalnızca girişin yoklandığı karede basılıysa yakalar. Kare süresi uzadığında (mobilde tepe anlarında, düşük FPS'te, ayrıca bizim llvmpipe testinde) kısa basışlar kaybolur. Kullanıcı için "bazen çalışmıyor" hissi güveni sarsar.
- **Çözüm:** Basışı bir bayrakta biriktir (key-up'ta tüket), `wasPressedThisFrame` yerine InputAction callback'i veya en az 2 kare boyunca basılı kalma toleransı kullan. Duraklatma gibi kritik eylemlerde ayrıca ekran butonu her zaman çalışsın.
- **Önem:** Kritik (girdi güvenilirliği).

#### P0-6. Erken ölümde DİRİL kilitli; oyuncu mekaniği hiç göremiyor
- **Ne:** İlk ölümlerde kazanılan kırık sayısı 3'ü geçmediği için DİRİL (maliyet ◆5) kilitli kalıyor.
- **Nerede:** `hub.log` / `hub2.log` → `gained=3 total=3 floor=3`; `end_1_death.png` (K6'da +6 kırık, "DİRİL ◆5" görünüyor ama K3'te kilitli); `hub_1_death_shards.png` → "DİRİL için en az ◆5 kırık gerek". Kod: `Core/MetaProgress.cs` 100–107 (`ComputeRunShards`: `full = floor*2 + elites + boss*3`, ölümde `ceil(full/2)`), `Gameplay/RunManager.cs` 83 (`CanRevive => RunOver && !Victory && !ReviveUsed && RunShardsGained >= ReviveCost`), satır 5 (`ReviveCost 5`).
- **Neden sorun:** İlk 3–4 run neredeyse kesin K1–K3 ölümüyle bitiyor; bu da 1–3 kırık demek. Yani Diril mekaniği oyuncunun en çok ihtiyaç duyduğu anda kilitli, üstelik buton neden kilitli olduğunu açıklamıyor. "toplam" ibaresi oyuncuyu toplam birikime bakmaya itiyor, oysa ölçüt run içi kırık.
- **Çözüm:** Run başına ilk diriliş ücretsiz olsun ya da `ReviveCost` 3'e insin. Kilitliyken butonun üstünde net neden yazsın ("Bu run'da 3/5 kırık"). Ekranda "toplam" yerine "bu run'da kazanılan" vurgulansın.
- **Önem:** Kritik (roguelite ilerleme güveni).

### P1 — Belirgin kalite ve denge sorunları

#### P1-1. Sağ üst HUD şeridi sıkışık ve mobilde klavye tuşu gösteriyor
- **Ne:** Şerit "♪ SES AÇIK | C BÜYÜ ÇEMBERİ | ESC DURAKLAT" şeklinde; "BÜYÜ ÇEMBERİ" ESC kutusuna dayanıyor. Tuş kapakları ("C", "ESC", "♪") Android'de de çiziliyor.
- **Nerede:** `atlas-evidence/12_hud_sag_ust_serit.jpg` (`shots/c_topright2.png`, 4× zoom); `TouchControls.cs` 486–495 (sabit x/genişlik: −546/168, −344/220, −136/192), 730–738 (`BuildKeyButton` → `UiKit.KeyCap(..., key, ...)`, platform koşulu yok; `RuntimePlatform`/`Application.isMobilePlatform` grep 0 sonuç).
- **Neden sorun:** Dokunmatik oyuncu için "C" ve "ESC" anlamsız; ayrıca metin taşması okunurluğu düşürüyor.
- **Çözüm:** Platforma göre KeyCap'i gizle, yerine ikon kullan; dar ekranda ikon + kısa etiket; ölçüleri `HorizontalLayoutGroup` ile otomatikleştir.
- **Önem:** Yüksek (mobil arayüz).

#### P1-2. Alt bağlamsal istemler el etiketleriyle çakışıyor; mobilde "(E)/(V)" yazıyor
- **Ne:** Ekranın alt ortasında bağlamsal istem ile "ASİT SOL EL · BÜYÜ / KÖR PALA SAĞ EL · SİLAH" etiketleri üst üste biniyor.
- **Nerede:** `atlas-evidence/13_alt_istem_cakismasi.jpg` (`shots/c_prompt_overlap.png`); `HudController.cs` 987 ("Taşı almak için AL'a bas (E)"), 990 ("Silahı fırlat (V) · 1.5 sn uçar, geri döner"), 977 ("Bırakınca fırlat · sürükleyerek nişan al"); `TouchControls.cs` 510 (`GrabRoot` −215, 215 + HandD*0.5 + 24 + 84). `85_slash1`'de istem yokken el etiketleri görünür kalıyor.
- **Neden sorun:** En sık bakılan yer olan alt orta sürekli dolu ve mobilde klavye tuş adı geçiyor.
- **Çözüm:** İstem açıkken el etiketlerini gizle veya istemi el etiketlerinin üstüne sabitle; mobil metinlerden "(E)/(V)" gibi tuş adlarını kaldır, "AL / FIRLAT" gibi dokunmatik fiillere çevir.
- **Önem:** Yüksek.

#### P1-3. Büyü çemberi: üst sekmeler sahte, kapatma X'i yazıya biniyor, oyun durmuyor
- **Ne:** Üstteki "SAVAŞ HUD · BÜYÜ ÇEMBERİ · SUNAK" sekmeleri tıklanamıyor (sadece bilgi); kapatma X'i aktif sekme yazısının üstüne biniyor. Çember açıkken dünya devam ediyor.
- **Nerede:** `atlas-evidence/10_buyu_cemberi.jpg`, `11_cember_ust_sekmeler.jpg` (`shots/c_craft_topright.png`); `UI/CraftWheelUi.cs` 195–201 (`MakeTopPill`), `Open()` yalnızca `SetActive` çağırıyor; `GameFeel.Paused`/`timeScale` yok, `Craft.IsOpen` kontrolleri `RunManager`/Gameplay'de yok.
- **Neden sorun:** Tıklanabilir görünen ama çalışmayan öğe güven kırıcı; X'in yazıya binmesi hata gibi duruyor. Daha kötüsü, oyuncu büyü yaparken arkadan vurulabiliyor: menü açmak ceza haline gelmiş.
- **Çözüm:** X'i sağ üste ayrı bir konuma al; sekmeleri gerçek navigasyon yap ya da kaldır. Çember açıkken `GameFeel.Paused = true` (ya da oyunu %25 yavaşlat) ve girdiyi kilitle.
- **Önem:** Yüksek.

#### P1-4. Sağ el kartı "Kör Pala" iken sağ el büyüsü kullanılamıyor; ağır vuruş her zaman daha iyi, kombo bitiricisi ödülsüz
- **Ne:** Çekilişte 2 öz + 1 form var; ikinci öz ancak silah bırakılınca (BIRAK) sağ elde büyü olarak kullanılabiliyor. Çemberde sağ el kartı silahı gösteriyor. Ayrıca silah dengesinde ağır vuruş (G) neredeyse her zaman hafif vuruştan (F) daha yüksek DPS veriyor.
- **Nerede:** `atlas-evidence/10_buyu_cemberi.jpg`; `PlayerCombat.cs` 207–212, 309; `WeaponData` 4 katman: Aşılama 3, Mühür Taşıma 5, Öz Yükü 8, Fırlatma 12; `weapon.log` `layers=12`, çekiliş `Lightning+Void/ChainFlail`. Ölçümler: ham Kör Pala (hasar 10, swing 0.20, comboGap 0.26, range 2.5, arc 56°, force 9, heavy ×1.9, heavySwing 0.42) → hafif DPS ~27.8, ağır DPS ~40.4 (×1.46). Savaş Baltası ağır 55.7 DPS (×1.91), Taş Çekiç 54.4 (×1.95), Kırık Mızrak 52.8 (×1.58). Kör Pala 3. vuruş bitiricisi hasar ×1.0, sadece savurma +%20 (`PlayerCombat.Weapon.cs` 43, 178–180, 267–271).
- **Neden sorun:** İki farklı vuruştan biri neredeyse her zaman daha iyi olunca diğeri süs oluyor; kombo yapmanın da karşılığı yok. Oyuncunun "şimdi ağır mı hafif mi" kararı ortadan kalkıyor.
- **Çözüm:** Ağır vuruşa bedel getir (daha yavaş, Öz Yükü tüketimi veya yalnızca basılı tutunca). Kombo 3. vuruşuna hasar ×1.4 + savurma ekle. Silah başına ağır/hafif DPS oranını 1.1–1.25 bandına çek. Sağ elde silah varken ikinci özün ne işe yaradığını çemberde açıkça yaz ("Sağ el silahla dolu; bırakırsan büyü sağa geçer").
- **Önem:** Yüksek (savaş derinliği).

#### P1-5. Büyü formları arasında büyük DPS farkı: HeavyFist açık ara önde
- **Ne:** Form tablosunda HeavyFist 0.34 sn cooldown, 42 hasar → 123.5 DPS; menzilli formların ~2 katı. Totem ve Vortex ise tabanın altında.
- **Nerede:** `Magic/SpellDataTables.cs` 103–112. HeavyOrb: cd 0.56, hasar 34 → 60.7 DPS, force 13.5. ThinSpear: 0.36 / 22 → 61.1. Shockwave: 0.82 / 22 → 26.8. HeavyFist: 0.34 / 42 → 123.5, force 16.5, melee range 2.7, halfAngle 46°, `EssenceSignature Guc 1.3`. CleaveScythe: 0.48 / 36 → 75, force 13.0, range 3.3, halfAngle 72°, Guc 1.1. Chain: 0.62 / 26 → 41.9. HammerSlam: 0.72 / 48 → 66.7, force 15, Guc 1.2. ChainFlail: 0.58 / 30 → 51.7, force 17, Guc 1.2. Totem: 1.45 / 16 (nabız 0.95 sn, 5.8 sn ömür, 6.2 m menzil, ~16.8 DPS tek hedef; `Spells/TotemEntity.cs` 15–19; `Plant`'te aynı anda tek totem sınırı yok, yalnızca `Active` referansı). Vortex: 0.95 / 14 (tick 0.34 sn 13 hasar iç 2.5 m, ömür 2.6 sn, implode 26 hasar r 3.9–4.6 m; `Spells/SpellProjectile.cs` 48–49, 357–415; `Spells/SpellEffects.cs` 144).
- **Neden sorun:** HeavyFist en yüksek DPS ve en yüksek force; yakınlık riski de verimle orantılı değil, çünkü diğer formlar da güvenli değil. Form seçimi güç seçimine dönüşüyor, 12 öz × 10 form vaadi sulanıyor.
- **Çözüm:** HeavyFist 42 → 26–28 hasar veya cd 0.34 → 0.48. Melee formlara risk-bedel getir (kısa menzil, geri tepme yok, savurma sırasında açık kalma). Totem'e aynı anda 1 sınır veya hasar paylaşımı koy; Vortex tick/implode değerlerini hedef ~45–55 DPS'e çek.
- **Önem:** Yüksek (denge).

#### P1-6. Ekonomi ilk ilerlemeyi çok yavaşlatıyor; "Uyandırır" ifadesi yanıltıcı
- **Ne:** İlk oyma 2 kırık, ocak 3, silahlar 4–10 kırık; ilk run ölümü 1–3 kırık getiriyor. Hub'da "SONRAKİ OYMA 1 · ◆2 · Havuza yeni seçenek · Uyandırır: Hızlı Koşucu" yazıyor.
- **Nerede:** `atlas-evidence/15_hub_ilk_giris.jpg`, `16_hub_oyma_sonrasi.jpg`; `Core/MetaProgress.cs` 43–45 (`CarveCosts {2,4,7}`, `ForgeCosts {3,5,8,12}`, `CarvePerSlice 3`, toplam 36 oyma = 12 dilim × 3); silah fiyatları: Paslı Pala 4, Kırık Mızrak 5, Savaş Baltası 6, Zincirli Topuz 7, Kemik Orak 8, Taş Çekiç 10. `hub.log` ilk hub: `shards=3`; `hub2.log` sonu: `shards=0 carved=4 forge=2 rack=3 equipped=KirikMizrak`.
- **Neden sorun:** İlk oyma/ocak 1–3 run sürüyor; roguelite'ın "her run bir şey açar" döngüsü ilk oturumda hissedilmiyor. "Uyandırır: Hızlı Koşucu" ise oyuncuya düşmanı güçlendirdiğini düşündürüyor, oysa havuza yeni varyant ekliyor.
- **Çözüm:** İlk oyma bedava ya da 1 kırık; ölüm ödülü tabanına +1 ekle. Metni "Havuza ekler: Hızlı Koşucu (yeni varyant)" yap. Silah fiyatlarını 3–7 bandına çek ya da ilk silahı ilk oyma ödülü olarak ver.
- **Önem:** Yüksek (ilerleme hissi).

#### P1-7. Hub/Çember arayüzü tek ekranda fazla yoğun
- **Ne:** 3 bölüm (Buz Dilimi, Eldiven Ocağı, Silah Rafı) aynı ekranda; 12 dilimli çark solda, sağda uzun listeler, 14 px alt yazılar, "0/36 OYMA · 0 ALEV", "0/36 oyma · 4/4" gibi sayaçlar.
- **Nerede:** `atlas-evidence/15_hub_ilk_giris.jpg`, `16_hub_oyma_sonrasi.jpg` (`auto/hub2` `hub_4_start_cember.png`).
- **Neden sorun:** 1280×720'de yazılar ~9 px'e düşüyor; telefonda okunmuyor. Oyuncu neye önce basacağını bilemiyor.
- **Çözüm:** Sekmeli yapı (Oyma / Ocak / Raf), birincil eylemi büyüt, kart yazılarını 16–18 px'e çıkar, ilk açılışta tek seferlik kısa rehber turu.
- **Önem:** Yüksek.

#### P1-8. Parry yavaş çekimi log'da hiç tetiklenmedi
- **Ne:** Mükemmel parry sonrası `slow=False`, `ts=1.00` görülüyor; `inSlow=False`, `weak=1.17` ise doğru.
- **Nerede:** `parry.log` → `PARRY perfect=True perfectCount=1 slow=False ts=1.00`, `PARRY slow ts=1.00 inSlow=False`, `PARRY after ts=1.00 inSlow=False weak=1.17`. Kod: `PlayerCombat.cs` 549 (`GameFeel.ParrySlow()`), `GameFeel.cs` 58–62 (`slowTimer = slowDuration = 0.45`), `Update` 89 (`slowTimer -= unscaledDeltaTime`); AutoShot 1037 0.11 sn sonra log atıyor, 1039'da `slow=False`.
- **Neden sorun:** Parry'nin vaat ettiği zaman yavaşlaması çalışmıyorsa "mükemmel parry" sadece hasar önleme olur, his eksik kalır. Kodda `ParrySlow` çağrısı var; çalışma zamanında ya çağrılmıyor ya aynı karede sıfırlanıyor (başka bir tempo sıfırlama yok, `Paused=false`). AutoShot parry'si 1036'da `ReceiveEnemyAttack(18f, ...)` ile doğrudan çağırıyor.
- **Çözüm:** `hitstop` (0.085 sn) ile `slow` (0.45 sn) sırasını `Update` düzenine göre gözden geçir; `ParrySlow`'un gerçekten çağrıldığını log'la doğrula ve bu akışa otomatik test ekle. `slow` bittiğinde `timeScale`'i 1'e döndürdüğünden emin ol.
- **Önem:** Yüksek (savaş hissi).

#### P1-9. Ses: müzik SFX'ten 8–10 dB kısık, ayak sesi yok, döngüler kısa
- **Ne:** 83 WAV, 16 MB, 44.1 kHz 16-bit mono, toplam 177 sn. Loudness: `music_combat_loop` mean −27.0 dB / max −12.0; `music_boss` −18 / −9; `amb_cathedral` −32 / −9; `parry_perfect` −17.6 / −3; `weapon_swing` −15.4 / −3; `hit_melee` −22.3 / −5.1; `enemy_runner_telegraph` −18.5 / −3; `orb_apocalypse` −17.1 / −1.9. Döngü süreleri: combat 9.6 sn, boss 8.0/8.0 sn, amb_cathedral 14 sn, amb_hub 12 sn. `amb_crypt_loop`, `amb_hub_loop`, `amb_time_loop` aynı boyutta (1.058.444 bayt); md5 farklı ama süre ve üretim aynı. Ayak sesi dosyası yok (step/foot/walk/dash grep 0).
- **Nerede:** `unity/Assets/Resources/Audio/*.wav` (ölçüm), `Audio/SfxSynth.cs`.
- **Neden sorun:** Müzik savaşta SFX'in altında kalıyor, vuruş ve parry sesleri ise tepe seviyede (−3 dB). 8–10 sn'lik döngüler 5–10 dakikalık savaşta tekrara düşüyor. Ayak sesi olmayınca hareket hissi eksik.
- **Çözüm:** Müzikleri LUFS −16'ya, SFX'leri −14…−12'ye normalize et. Döngüleri introlu 24–32 sn'ye çıkar. Ayak sesi ekle (malzeme bazlı 2–3 varyasyon). 16-bit mono WAV yerine Vorbis'e geç (APK boyutu).
- **Önem:** Yüksek.

#### P1-10. Mobil performans için hiçbir ayar yok
- **Ne:** `Scripts` içinde `Application.targetFrameRate`, `vSyncCount`, `QualitySettings` grep 0 sonuç. `Phase1Bootstrap` 70–72: `Physics.defaultSolverIterations = 8`, `solverVelocityIterations = 2`, `fixedDeltaTime = 1/60`. Ragdoll'lu 8 düşman + 1280×720 UI.
- **Nerede:** `Core/Phase1Bootstrap.cs` 70–72; llvmpipe kareleri ~1–2 sn'de bir (log damgaları 20:02:46 → 47 → 48).
- **Neden sorun:** Mobilde hedef kare hızı sabitlenmemiş, kalite kademesi yok; 8 düşman ragdoll'u + solver 8 tepe anlarda FPS düşüşü ve P0-5'teki girdi kaybını tetikler. Açılış 10–12 sn sürüyor.
- **Çözüm:** Mobilde `targetFrameRate = 60`, `vSync = 0`; kalite kademesi (ragdoll solver 4–6, gölge kapalı, parçacık yoğunluğu yarı); düşman sayısı üst sınırı; açılış için splash/loading ve varlık yüklemesini kademelendir.
- **Önem:** Yüksek (cihaz hedefi POCO X8 Pro / Mali).

#### P1-11. Öğretici ipucu küçük ve yanlış yerde
- **Ne:** O1 ipucu "◆ Savur, duvara çarptır" 1920 ref'te (960, 435), 1280×720'de (640, 290) — tam kapının üstünde; font 1920 ref'te 14 px, 1280'de ~9 px. O2 ipucu (1705, 667) sağ el düğmesinin üstünde.
- **Nerede:** `atlas-evidence/02_ogretici_O1_ipucu.jpg`, `07_ogretici_O2_ipucu.jpg`; `shots/tut_1_o1.png`.
- **Neden sorun:** İpucu hedefin üstüne biniyor ve okunamayacak kadar küçük; oyuncu hem okuyamıyor hem de aynı anda saldırıya uğruyor (P0-4).
- **Çözüm:** İpucu fontu 18–20, koyu zemin ve yüksek kontrast; öğreticide zamanı yavaşlat veya ilk saldırıyı 4 sn geciktir; ipucu kapanmadan düşman doğurma.
- **Önem:** Yüksek (öğretici).

#### P1-12. Ölüm ekranı yanıltıcı bilgi veriyor
- **Ne:** "Kat 6 · Oda 1/12 — GİRİŞ odasında düştün" yazıyor; giriş odası 1/12 görünüyor. "KOR (RUN İÇİ) 40", kırık satırı "K6 · +6 kırık (kat ödülü) · ölümde yarısı · toplam 6". DİRİL kilitliyse nedeni altta küçük yazı. "ANLAŞMA 0".
- **Nerede:** `atlas-evidence/14_olum_ekrani.jpg` (`end_1_death.png`); `RunManager.cs` 890 (`ClearedCount`).
- **Neden sorun:** "Oda 1/12" gerçek ilerlemeyi yansıtmıyor; KOR run içi bir birim olduğu halde KOR KIRIĞI ile karışıyor.
- **Çözüm:** "Oda 1/12" yerine "Giriş odasında" ya da ilerleme yüzdesi; kilitli DİRİL'in nedenini butonun içine yaz; "KOR (RUN İÇİ)" ile "KOR KIRIĞI" adlarını ayır.
- **Önem:** Yüksek.

#### P1-13. Terminoloji ve ikon karışıklığı: aynı ◆ ikonu üç para birimi için
- **Ne:** HUD'da "◆ ESER" ve "🔥 KOR", hub'da "◆ KOR KIRIĞI", ölüm ekranında "◆ DİRİL" ve "◆2 oyma". Aynı elmas ikonu KOR KIRIĞI, ESER ve DİRİL için kullanılıyor. HUD'daki KOR başlangıçta 0, ilk kılıçtan sonra artıyor; çemberde de "KOR" run içi.
- **Nerede:** `atlas-evidence/12_hud_sag_ust_serit.jpg`, `14_olum_ekrani.jpg`, `15_hub_ilk_giris.jpg`, `26_egitim_sonrasi_can31.png`.
- **Neden sorun:** Oyuncu üç farklı kaynağı ayırt edemiyor; "KOR" alev mi kırık mı belirsiz. Öğreticide ilk kırık hiç açıklanmıyor.
- **Çözüm:** KOR KIRIĞI için ayrı ikon (çatlak elmas), ESER için ayrı (yıldız), run içi KOR için alev. Öğreticide ilk kırıkta kısa açıklama. Terim sözlüğü yayımla (KAT, DÖNGÜ, ODA, ÇEMBER, BÜYÜ ÇEMBERİ, ÖZ YÜKÜ, MÜHÜR).
- **Önem:** Yüksek.

### P2 — Cila ve orta vadeli iyileştirmeler

#### P2-1. Çember paneli okunurluğu
- **Ne:** 1920×1080 referansında 12–14 px yazılar; 1280'de küçük. "ÖZ YÜKÜ" kilitli katmanlar neden kilitli açıklamıyor; "İSTİSNA ÇİFTLERİ · 6" listesi bağlamsız. Hasar/savurma/bekleme çubukları var ama küçük.
- **Nerede:** `atlas-evidence/10_buyu_cemberi.jpg`, `11_cember_ust_sekmeler.jpg`, `24_kilitli_cember_ozet.jpg`.
- **Çözüm:** Kilitli katmana "Ocak'ta aç" gibi kısa neden; panelde canlı DPS/hasar önizlemesini büyüt; istisna çiftlerini ipucu olarak göster.
- **Önem:** Orta.

#### P2-2. Düşman havuzu ilk katlarda dar, boss tekrarı fazla
- **Ne:** `EnemyKinds` minFloor: Kül Yarasası 1, Rün Fıçısı 1, Kemik Arbaletçisi 1, Kemik Sürüsü 1, Mushnub; Süzülen Kâhin 4, Kırağı Kristali 4, Mezar Muhafızı 4, Kemik Çağırıcı 4, Küf Anası 4, Sessiz Suikastçı 4; Zincir Yüzbaşısı 10. `floors.log` K1: Kül Yarasası×2 + Kemik Arbaletçisi; K2: Arbaletçi + Rün Fıçısı×2 + Kemik Sürüsü×3; K3: 8 düşman. Elit şansı K1 %0, K2–3 %10, K4–6 %18, K7–9 %25 (`EnemyKinds.cs` 182–190). Boss'lar: K1 Warden (Kül Muhafızı 360 HP, dmg 20), K4 Colossus (Asit Kolosu 480), K5 Sovereign (Zaman Hükümdarı 430); `BossKindForFloor` `m==4` Colossus, `m==5` Sovereign, diğer tüm katlar Warden (`RunManager.cs` 670–677) → 6 katlık döngüde Warden 4 kez tekrar (K1, K2, K3, K6).
- **Nerede:** `atlas-evidence/17_biyomlar.jpg`, `20_kat3_dusmanlar.jpg`, `09_boss_warden_faz2.jpg`.
- **Çözüm:** K2/K3 için farklı hamle setli Warden varyantı ya da K6'da üçlü karışım; K1 düşman sayısı 3 → 4; Süzülen Kâhin'i K2'ye indir; her döngüde havuza 1 yeni tür.
- **Önem:** Orta.

#### P2-3. Boss savaşları aynı arenada, parry boss'ta çalışmıyor
- **Ne:** Warden faz 2 (ash ring, burn), Colossus (acid pools, core open), Sovereign (clock hands, frozen, time zone) mekanik çeşitlilik iyi; ancak arena hepsinde aynı, boss'a özel engel/alan yok. Parry boss saldırılarında Hücum/Emme olarak işlenmiyor.
- **Nerede:** `atlas-evidence/09_boss_warden_faz2.jpg`; `PlayerCombat.cs` 498.
- **Çözüm:** Boss arenasına özel sütun/çukur; faz geçişinde kısa sinematik zoom; Warden'a K2/K3'te yeni hamle; boss saldırılarında parry için ayrı kural (tam parry yalnızca zayıflık penceresinde).
- **Önem:** Orta.

#### P2-4. Özel oda istemleri uzun ve küçük
- **Ne:** Sunak'ta 3 kaide (öz, form, mühür) run başında kilitli; oyuncu birini açar. "FORM · AĞIR GÜLLE · Kilitli formu aç · çemberde seçilebilir" istemi alt ortada küçük (74 karakter kısaltma).
- **Nerede:** `atlas-evidence/panel` (`hexwrath_02_pedestals.png`); `HudController.cs` 983–986.
- **Çözüm:** İstemi kaidenin üstünde dünya-uzayı etiketi olarak göster; kısa başlık + tek satır. Bedel kaideleri, Ocak ve Gizli oda gibi içerikler için ayrı görsel dil.
- **Önem:** Orta.

#### P2-5. Görsel stil: biyom paleti güçlü, geometri tekrar ediyor; eller zayıf halka
- **Ne:** 6 biyom (altın, kırmızı, mavi buz, yeşil asit, mor zaman) güçlü palet ama aynı oda geometrisi 6 kez. Zemin rün halkaları büyük ve parlak, düşmanı ve oyuncuyu bastırıyor. Düşman modelleri KayKit stylized ama düz renk ve karanlık. Silahlar iyi; eller düşük poligon, deri düz turuncu, parmak animasyonu sınırlı. Ağır Gülle mermisi ekranın merkezini ~150 px kaplayan dev bir yeşil küre; arkasındaki düşmanı ve nişanı kapatıyor.
- **Nerede:** `atlas-evidence/17_biyomlar.jpg`, `18_silahlar.jpg`, `19_eller_savurma.jpg`, `20_kat3_dusmanlar.jpg`, `25_agir_gulle.png`, `23_el_butonlari_yakin.jpg`.
- **Çözüm:** El modeline doku/normal + parmak eklemleri (Arda için eller öncelikli). Her biyoma 1 geometri farkı (sütun, sandık, zincir). Zemin rün parlaklığını %30 düşür. Ağır Gülle görsel ölçeğini ~%40 küçült ya da yarı saydam yap; nişan noktasını kapatmasın.
- **Önem:** Orta.

#### P2-6. Kontroller: dokunmatikte ağır vuruş keşfedilebilir değil
- **Ne:** Klavye: sağ tık sürükle bakış, sol tık sol büyü, orta tık sağ büyü, F sağ (hafif), G ağır, V fırlat, E al/fırlat, Boşluk blok, Q sol, 1–6 döngü, R yeni run, M ses. Dokunmatik: sol joystick, sağ el büyü taşları (dokun = bırakınca at, basılı tut + sürükle = nişan), Blok (basılı), AL/FIRLAT taşı, sağ el 0.30 sn basılı = ağır. Ağır vuruş için basılı tutarken görsel geri bildirim yok (`rightChargeRing` yalnızca Öz Yükü için).
- **Nerede:** `atlas-evidence/23_el_butonlari_yakin.jpg`, `19_eller_savurma.jpg`.
- **Çözüm:** Basılı tutunca düğme çevresinde 0.30 sn'lik altın dolum halkası + "AĞIR" etiketi; ayarlardan dokunmatik düzen ve boyut; sol el için de basılı tut + nişan ipucu.
- **Önem:** Orta.

#### P2-7. Duraklat menüsü
- **Ne:** "DURAKLATILDI / DEVAM ET / BÜYÜ ÇEMBERİ [C] / ANA MENÜYE DÖN / Kayıt otomatik · mevcut run korunur / EFEKT %80 / AMBİYANS %60 / SESSİZ / ESC: devam et".
- **Nerede:** `atlas-evidence/pause_1_menu.png`.
- **Çözüm:** Mobilde "[C]" ve "ESC" etiketlerini kaldır; ses kaydırıcılarının dokunma hedefini büyüt; "Run'ı bitir / vazgeç" seçeneği ekle; ekran sarsıntısı ve flaş yoğunluğu ayarı.
- **Önem:** Orta.

#### P2-8. "OYNA" mevcut kaydı uyarısız siliyor
- **Ne:** Kayıt varken menüde "DEVAM ET" ve "KAYIT: KAT 1 · ODA 1 · DÖNGÜ 1" görünüyor; devam edince kayıt doğru yükleniyor. Ancak "OYNA" yeni run başlatıyor.
- **Nerede:** `atlas-evidence/01_baslangic_ekrani.jpg`; `60_menu_withsave`; `RunManager.cs` 182–184 (`if (AutoAdvance) RunSaveSystem.Clear()`).
- **Çözüm:** Kayıt varken OYNA'ya basınca onay göster ("Yeni run mevcut kaydı siler").
- **Önem:** Orta.

#### P2-9. Başlangıç ekranı sade ama eksik
- **Ne:** "HEXWRATH, ÖZ·FORM·MÜHÜR, OYNA, ÇEMBER, SES AÇIK". "ÇEMBER ◆3" kırık sayısını gösteriyor ama başlıkta değil. Ayarlar/Kontroller/Nasıl Oynanır yok.
- **Nerede:** `atlas-evidence/01_baslangic_ekrani.jpg`.
- **Çözüm:** "Nasıl Oynanır" ve "Ayarlar" ekle; ilk açılışta kısa kart.
- **Önem:** Düşük.

#### P2-10. R tuşu her yerde yeni run başlatıyor
- **Ne:** `TouchControls.cs` 1083–1087; onay yok. Kazara basış run'ı sıfırlar.
- **Çözüm:** Yalnızca ölüm ekranında ya da çift basmayla çalışsın.
- **Önem:** Orta.

#### P2-11. İlk 10 dakika: yön bulma ve ilk ölümler
- **Ne:** Açılış 10–12 sn (llvmpipe). OYNA → giriş odası: minimap ve HUD var, kapı yönü belirsiz; portal bej dikdörtgen, bulmak birkaç deneme aldı. Öğretici iyi kurgu ama cezalandırıcı. İlk 10 dakikada 2 ölüm (öğretici ve ilk savaş) ve 1–3 kırık → ilerleme hissedilmiyor.
- **Nerede:** `atlas-evidence/06_portal_kapisi.jpg`, `26_egitim_sonrasi_can31.png`.
- **Çözüm:** Giriş odasında kapıya yönlendiren zemin oku/rün; öğretici hasarını kıs; ilk ölümde en az 2 kırık; ilk savaş odasını hafiflet; ilk odada kapıyı geçince kısa ipucu.
- **Önem:** Orta-yüksek.

#### P2-12. Tekrar oynanabilirlik: çekirdek güçlü, erken döngü tekrarlı
- **Ne:** 12 öz × 10 form × 6 mühür × 6 istisna çifti; 6 kat döngü, döngüde +%25 can (`LoopHpMult`) ve +1 düşman/oda; 7 silah; 36 oyma dilimi. Hedef sistemi var ("BU KOŞU HEDEFİ K4'ü gör +8 kırık").
- **Nerede:** `atlas-evidence/17_biyomlar.jpg`, `21_ozler.jpg`, `15_hub_ilk_giris.jpg`.
- **Neden sorun:** K1–K3'te aynı düşmanlar, aynı Warden, aynı oda geometrisi; oyuncu ilk 3 kata "aynı şeyi tekrar" diye bakabilir.
- **Çözüm:** K2/K3'e mini-boss; her döngüde 1 yeni tür; hedefe ulaşınca görünür bildirim ve ödül animasyonu; günlük/seed koşusu.
- **Önem:** Orta.

#### P2-13. AutoShot/QA kılavuzu
- **Ne:** `docs/reviews/how-to-play.md` süre notları: `hub` 170 sn'yi aşıyor, `panel` 170'te timeout. Benim run'ımda timeout 400 + `atlas3` ile hub2 `rc=0`; `panel` `rc=124` ama 6 kare üretti.
- **Çözüm:** Kılavuzdaki süreleri güncelle; AutoShot modlarına `--timeout` parametresi veya "ilerleme durunca bitir" koşulu ekle.
- **Önem:** Düşük (araç).

#### P2-14. Pause/Craft/End arka planları
- **Ne:** Pause %80 koyu, craft tam opak `BgDeep`, ölüm ekranı kırmızı vinyetli; iyi ayrışıyor. Ek aksiyon gerekmiyor.
- **Önem:** Bilgi.

#### P2-15. Yazı tipi boyutları
- **Ne:** Alegreya/Metamorphous güzel; ancak craft/hub/ölüm ekranı alt yazıları 1280'de 9–12 px.
- **Çözüm:** Alt yazı tabanı 14 px, kart başlıkları 18 px.
- **Önem:** Orta.

#### P2-16. HUD ve minimap
- **Ne:** Sol üst CAN 100/100 büyük, 4 dilimli çubuk, KOR/ESER; minimap 230×170; boss halkası; iyi. Ziyaret edilen oda soluk, açık komşu bronz çerçeve; oyuncu oku var. Ancak minimap'ta hangi kapının açık olduğu yalnızca renkle belirtiliyor.
- **Nerede:** `atlas-evidence/26_egitim_sonrasi_can31.png`, `12_hud_sag_ust_serit.jpg`.
- **Çözüm:** Açık komşu kenarına altın çentik/ok ekle.
- **Önem:** Düşük.

#### P2-17. Düşman telegraph'ları karanlıkta okunmuyor
- **Ne:** `combat_2_windup`, `kinds_6_arbalest_aim`: arbalest 1.1 sn windup, koşucu 0.48 sn. Kırmızı parlama var mı belirsiz; gövde görünmediği için telegraph de görünmüyor.
- **Nerede:** `atlas-evidence/02_ogretici_O1_ipucu.jpg`, `20_kat3_dusmanlar.jpg`.
- **Çözüm:** P0-1 ile birlikte çöz; windup'ta silah/gövde üzerinde emissive flaş + kısa ses (koşucuda `enemy_runner_telegraph` var, görsel eşi olmalı).
- **Önem:** Orta (P0-1'e bağlı).

#### P2-18. El butonlarında yazı ile amblem birlikte
- **Ne:** El butonlarında amblem var (Asit damlası, Kör Pala ikonu) ama altında "ASİT / SOL EL · BÜYÜ" ve "KÖR PALA / SAĞ EL · SİLAH" yazıyor. Arda HUD'da FORM/ÖZ/MÜHÜR yazılarının yalnızca çemberde olmasını, el butonlarında yazı yerine amblem istemişti.
- **Nerede:** `atlas-evidence/23_el_butonlari_yakin.jpg`, `26_egitim_sonrasi_can31.png`.
- **Çözüm:** Alt etiketleri kaldır; yalnız amblem + küçük öz renk halkası kalsın; ad yalnızca basılı tutunca ipucu balonunda görünsün.
- **Önem:** Düşük-orta (tasarım tercihi).

#### P2-19. Ses tasarımı notları
- **Ne:** `SfxSynth.cs` prosedürel sentez (`SfxId` enum); dosyalarda loudness dengesizliği P1-9'da. Boss faz 2 için ayrı müzik dosyası var (`music_boss_phase2_loop`), combat geçişi 0.6/1.2 sn fade — iyi.
- **Çözüm:** Döngüler arası çapraz geçiş; ayak sesi; boss faz 2 geçişinde kısa "sting".
- **Önem:** Düşük.

#### P2-20. Yerelleştirme tutarlılığı
- **Ne:** "KOR" hem alev hem kırık; "ÖZ YÜKÜ" hem katman adı hem 3 yük; "Mühür" hem seal hem "Mühür Taşıma" katmanı; "ÇEMBER" hub, "BÜYÜ ÇEMBERİ" craft; kod yorumlarında "Büyü Dairesi".
- **Çözüm:** Terim sözlüğü ve tek isimlendirme; UI metinlerini tek bir tabloya taşı.
- **Önem:** Düşük.

#### P2-21. FPS ölçülemedi
- **Ne:** llvmpipe'da gerçek FPS alınamadı.
- **Çözüm:** Gerçek cihazda Unity Profiler, GPU Overdraw, ragdoll Physics ölçümü; hedef: orta segmentte savaşta 45+ FPS.
- **Önem:** Bilgi.

#### P2-22. Erişilebilirlik
- **Ne:** Renk körlüğü (kırmızı/yeşil telegraph ve hasar), küçük yazı, ekran sarsıntısı/flaş yoğunluğu ayarı yok (pause'da yalnızca EFEKT/AMBİYANS var). Dokunmatik butonlar 1920'de 168 px → 1280'de 112 px (~7 mm) sınırda.
- **Çözüm:** Sarsıntı ve flaş yoğunluğu ayarı; telegraph'lara şekil farkı; dokunma hedeflerini ≥ 9 mm.
- **Önem:** Orta.

#### P2-23. Giriş odasında çıkışın fark edilmemesi
- **Ne:** Kapının açık olduğu yalnızca üstündeki `DoorSign` rün işaretiyle belli; manuel oynanışta fark edilmedi.
- **Nerede:** `atlas-evidence/06_portal_kapisi.jpg`.
- **Çözüm:** Kapı açıkken zeminde ok, kapıdan geçerken "Devam et" işareti ve `door_open` sesi (dosya zaten var).
- **Önem:** Orta.

---

## 3. Çalışanlar (kısa)

- Başlangıç ekranı sade ve temaya uygun; Metamorphous/Alegreya ikilisi doğru seçim.
- Biyom paleti (6 tema) güçlü ve ayırt edici.
- Büyü çemberi fikri (12 dilimli çark, öz + form + mühür) Hexwrath'ın en özgün yeri; uygulama cilası eksik ama çekirdek doğru.
- Boss mekanikleri: Warden faz 2 (ash ring, burn), Colossus (acid pools, core open), Sovereign (clock hands, frozen, time zone) gerçekten farklı oynanıyor.
- Kırık yağmuru (ragdoll domino) ve parry tasarımı (zaman yavaşlaması + zayıflık penceresi) his olarak vaat ediyor; ikisi de teknik olarak doğrulanmalı (P1-8).
- Silah modelleri ve ellerin savurma silueti iyi yönde.
- AutoShot altyapısı denetimi mümkün kıldı; kılavuzdaki süre notları güncellenmeli.

---

## 4. İlk 10 dakika (gözlemlenen sıra)

1. Açılış ~10–12 sn (llvmpipe); menü temiz, "OYNA / ÇEMBER / SES AÇIK".
2. OYNA → giriş odası. Minimap ve HUD geliyor; kapının açık olduğu belirsiz, portal bej bir dikdörtgen. Kapıyı bulmak birkaç deneme aldı.
3. Portal → öğretici. O1 ipucu 0.8–3.3 sn ekranda; iki koşucu 1.6 ve 2.8 sn'de doğuyor. İpucu okunurken hasar geliyor; ekran kırmızıya boğuluyor.
4. Öğretici ~5 sn içinde can 100 → 31. Oda temizleniyor, can doldurulmuyor; ilk gerçek odaya 31/100 ile giriliyor.
5. Savaş odası: düşmanlar karanlıkta görünmüyor; yalnızca can barları. Vuruş geri bildirimi zayıf.
6. Sunak: 3 kaide, istem küçük ve uzun.
7. Boss Warden: faz geçişi iyi; arena sade.
8. Ölüm ekranı: K6'da 6 kırık, ölümde yarısı 3 → DİRİL (◆5) kilitli, nedeni küçük yazı.
9. Hub: 3 bölüm tek ekranda, yazılar küçük; "Uyandırır: Hızlı Koşucu" kafa karıştırıcı; ilk oyma ◆2, oyuncunun 3 kırığı var.

Sonuç: İlk 10 dakikada iki ölüm, 1–3 kırık ve görünmeyen düşmanlar var. Çekirdek eğlenceli, ama ilk oturum oyuncuyu kazanmadan cezalandırıyor.

---

## 5. Öncelikli yol haritası

**Sprint 1 — P0 (oynanabilirlik)**
1. Düşman görünürlüğü (recolor tabanı, rim/outline, emissive, düşman ışığı).
2. Hasar flaşı (vinyet yarıçapı, alfa, sönüm, yönlü ok).
3. Öğretici (ilk 4 sn düşman yok, tek koşucu, hasar uygulamasını doğrula, sonunda can doldur).
4. Girdi güvenilirliği (`wasPressedThisFrame` yerine bayrak/callback).
5. Portal görseli (gradyan, rün halkası, parçacık, zemin oku).
6. Diriliş (ilk diriliş ücretsiz ya da maliyet 3; kilit nedeni görünür).

**Sprint 2 — P1 (denge, his, arayüz)**
- Sağ üst HUD ve alt istem taşmaları; mobilde klavye tuşlarını kaldır.
- Çember: X konumu, sekmeler, açıkken oyunu duraklat.
- Denge: ağır/hafif vuruş oranı, kombo bitiricisi, HeavyFist, Totem sınırı, Vortex.
- Ekonomi: ilk oyma 0–1 kırık, "Uyandırır" metni, silah fiyatları.
- Hub sekmeli yapı ve yazı boyutları.
- Parry yavaş çekimi: doğrula, düzelt, test ekle.
- Ses normalizasyonu, döngü uzunlukları, ayak sesi.
- Mobil performans ayarları (hedef kare hızı, kalite kademesi).
- Ölüm ekranı ve terminoloji (KOR / KOR KIRIĞI / ESER / DİRİL).

**Sprint 3 — P2 (derinlik ve cila)**
- Boss varyantları ve özel arena; K2/K3 mini-boss.
- Ellere doku ve parmak animasyonu; biyom geometri farkları; Ağır Gülle görsel ölçeği.
- Dokunmatik ağır vuruş halkası; ayarlar ve erişilebilirlik.
- "Nasıl Oynanır", ayarlar menüsü, OYNA onayı, R kısayolu.
- AutoShot süre parametreleri ve kılavuz güncellemesi.

---

## Ek: Kanıt klasörü

`atlas-evidence/` — 26 kare: başlangıç ekranı, öğretici (O1/O2, hasar sonrası), hasar flaşı, portal, savaş, boss faz 2, büyü çemberi (tam, üst sekmeler, kilitli özet), HUD sağ üst, alt istem çakışması, ölüm ekranı, hub (ilk, oyma sonrası), biyomlar, silahlar, eller, Kat 3 düşmanlar, özler, el butonları, Ağır Gülle, öğretici sonrası oda.

Ham kareler ve loglar: `/tmp/rev_atlas/shots/`, `/tmp/rev_atlas/auto/`, `/tmp/rev_atlas/*.log` (geçici; kalıcı değil).
