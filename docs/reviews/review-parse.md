# Hexwrath — Bağımsız Oynanış Denetimi (Parse)

İncelenen sürüm: Linux player `unity/Builds/Linux/Hexwrath.x86_64` (derleme 28 Ara 19:26), kaynak `30d43f5` + kılavuz `2accce8`. Kod okuma HEAD `2accce8` üzerinden. Kod değiştirilmedi, commit atılmadı. Atlas/Byte/Syntax ile konuşulmadı, raporlarına bakılmadı.

Yöntem: 17 AutoShot modu (start, tut, basic, combat, weapon, boss, craft, hub, end, kinds, parry, essences, hands, pause, hud, map; `floors` 170 sn'de zaman aşımına düştü, 0 kare) → 115 kare; ayrıca kendi Xvfb ekranımda (`:84`) xdotool ile gerçek girdi oturumu (menü tıklaması, W, Q, F, R) → 9 kare. Temiz kayıt `/tmp/hexcfg_parse2`. Toplam 124 kare, hepsi 1280×720. Tüm modlar 0 istisna ile bitti. Performans ölçümü yazılım GL (llvmpipe) üzerinde yapıldığı için anlamlı FPS verisi yok; aşağıda bu ayrıca belirtildi.

---

## Yönetici özeti

Oyunun çekirdeği sağlam: vuruş hissi (hitstop, geri savrulma, kalkan kırma, duvara çarptırma), büyü çemberi fikri (12 öz × 10 form × 6 mühür + istisna çiftleri), 11 yeni düşman türü ve üç boss gerçekten oynanabilir bir roguelite iskeleti veriyor. Başlangıç, duraklatma, run sonu ve ÇEMBER (hub) ekranlarının yeni "kesik köşe + ince çizgi + elmas" dili ilk üçünde çok iyi tutmuş; hub da ona yaklaşmış.

Ama oyuncunun ilk 10 dakikasında gördüğü şey hâlâ o iskeletin cilalı hâli değil:

1. Craft/Çember ekranı eski "AI" tasarımında kalmış; yeni ekranlarla aynı oyun gibi durmuyor.
2. Savaş alanı fazla karanlık ve tek renk (koyu kırmızı-turuncu). Düşman siluetleri, can barları ve yer efektleri birbirine karışıyor; can barları havada dağınık duruyor.
3. Hasar anında ekranın tamamı kırmızıya boğuluyor; can sayısı bile zor okunuyor.
4. Asit havuzu neon yeşil ve şekilsiz; mor Zaman odasında da aynı yeşil duruyor.
5. Öğretici odası ve ipucu kutusu yeni arayüz diliyle uyumsuz; gerçek oynanışta ilk run'da GİRİŞ odası boş geliyor ve oyuncuya "ne yapacağım" diyecek hiçbir şey görünmüyor.
6. Eller çıplak, tek ton karton kahve; Kör Pala düz gri-kahve bir levha.
7. Bazı savaş yolları hâlâ eski prosedürel kutu/küre gövdeyi doğuruyor (Kolos'un çağırdığı koşucular, Yüzbaşı'nın bağlı koşucusu) — kodda doğrulandı.

Aşağıdaki "En kritik 10" bunların önem sırası.

> Not — önceki bir ara bulgunun düzeltmesi: `b4c467c` (§21e) ile 5 eski arketipin hepsine model bağlanmış ve normal savaş odaları %100 yeni tür havuzundan besleniyor (`RunManager.cs` 553–556). "Doğuşların %38'i modelsiz kutu/küre" durumu bu derlemede artık geçerli değil. AutoShot gösteri karelerindeki kutu gövdeli Dev/Koşucu, modun `SpawnEnemy(EnemyArchetype...)` çağırmasından geliyor; gerçek oyunun normal doğuşu değil. Kalan gerçek istisnalar aşağıda Görsel stil / düşman maddelerinde.

---

## En kritik 10

| # | Bulgu | Önem |
|---|---|---|
| 1 | Craft/Çember ekranı eski tasarımda: hap sekmeler, eşit kutulu 10 FORM + 6 MÜHÜR ızgarası, her yerde altın, iki eşit panel, 10–12 px sıkışık yazı | Kritik |
| 2 | Hasar vinyeti tüm ekranı kırmızıya boğuyor; HUD ve can sayısı okunmuyor | Kritik |
| 3 | Odalar aşırı karanlık ve tek renk; düşman siluetleri zemin/duvardan ayrışmıyor, can barları havada dağınık | Kritik |
| 4 | Asit havuzu neon yeşil, sert kenarlı, şekilsiz; mor odada da yeşil | Yüksek |
| 5 | Gerçek oynanışta ilk run GİRİŞ odası boş, yönlendirme yok; öğretici odası 2. odada geliyor ve ipucu kutusu eski hap dilinde | Yüksek |
| 6 | Kolos'un çağırdığı koşucular ve Yüzbaşı'nın bağlı koşucusu hâlâ prosedürel kutu/küre gövdeyle doğuyor (kod: `EnemyAI.cs` 588–589, `KindFx.cs` 331 → `EnemyRagdoll.Create`, `AttachModel` çağrılmıyor) | Yüksek |
| 7 | Eller ve silah: çıplak karton kahve kollar, bloklu parmaklar, düz dokusuz pala | Yüksek |
| 8 | HUD sağ alt yüzükleri çok parlak haleli; öz rengi ekranın sağını basıyor, mini rozet okunmuyor | Yüksek |
| 9 | Hub'da basılı tut önizleme satırı ELDİVEN OCAĞI başlığına biniyor; Silah Rafı dikeyde sıkışıyor | Yüksek |
| 10 | Parry yavaş çekimi ölçümde hiç görünmüyor (`slow=False ts=1.00`); kodda çağrı var, AutoShot ölçüm sırası mı gerçek hata mı doğrulanmalı | Orta-Yüksek |

---

## 1. Oynanış ve his

- **İyi:** F (hafif) / G (ağır) savurma yayları okunur; düşmanı duvara çarptırma, kalkan kırma ve ragdoll fiziği bu oyunun imzası olmaya aday. Ağır savurma VFX'i (`weapon_6_infused_heavy.png`, `hands_3_heavy.png`) yönü ve ağırlığı hissettiriyor. Q ile sol el büyüsünün kalkıp atılması (`play/p5_q.png`) net.
- **Bulgu O1 — Gerçek oynanışta GİRİŞ odası tamamen boş ve sessiz.** Nerede: `play/p3_play.png`, `play/r1_newrun.png`, `play/r2_f8.png`; kod `RunManager.cs` 329 (`RoomKind.Start` anında `cleared` sayılıyor, `SpawnCombatRoom` çağrılmıyor) ve `ArmRoomTips` 452 (T1/T2 ipuçları yalnız `RoomKind.Combat`'ta). Neden sorun: OYNA'ya basan yeni oyuncu kendini kapalı bir odada, sağda iki yüzük, karşısında bir kapıyla buluyor; hangi tuşun ne yaptığını söyleyen hiçbir şey yok. Klavye kısayolu da yok (başlangıç ekranında yalnız tıklama). Somut çözüm: GİRİŞ odasına iki satırlık kalıcı yönlendirme koy ("Kapıya yürü → ilk oda" ve sağ el yüzüğünün üstünde "F: savur · sol tık: büyü"); kapıya bakınca ince altın ok/pedestal ışığı. Önem: Yüksek.
- **Bulgu O2 — Öğretici odası ilk savaş odasına, yani GİRİŞ'ten sonra geliyor.** Nerede: `RunManager.cs` 534 (`tutorialPending && ... room.layer <= 1`). Kare: `tut/tut_1_o1.png`, `tut/tut_2_runner.png`. Neden sorun: Oyuncu önce boş odayı gezip kapıdan çıkmak zorunda; "öğretici" ilk temas değil ikinci temas. Somut çözüm: İlk run'da GİRİŞ odasını öğretici odası yap (Start'ı atla ya da Start'ı doğrudan öğreticiyle doldur). Önem: Yüksek.
- **Bulgu O3 — Parry yavaş çekimi ölçümde tetiklenmiyor.** Nerede: `parry.log`: `PARRY perfect=True slow=False ts=1.00`, `PARRY slow ts=1.00 inSlow=False`; `parry/parry_1_perfect.png` ve `parry_2_slow.png` birebir aynı poz (kollar çapraz, 65/100). Kod: `PlayerCombat.cs` 544 `HitStop(0.085f)` + 549 `ParrySlow()`; `GameFeel.cs` 89–98 `hitstopTimer` önce geldiği için `slowTimer` seçiliyor ama `InSlowMo` yine `slowTimer > 0` olmalı. AutoShot `ParryShots` 0.11 sn sonra ölçüyor; `WaitForSecondsRealtime` ile 0.16 sn sonra `ts=1.00` beklenmiyor. Bu ya AutoShot'un `PrepareShowcase` sırasında `GameFeel` örneğini sıfırlaması ya da gerçek bir hata. Doğrulanmalı: oyun içinde elle parry atıp `Time.timeScale` logla. Somut çözüm: `GameFeel.Ensure()` örneğinin öğretici/atölye sıfırlamasında korunduğundan emin ol; AutoShot'a parry anında `Time.timeScale` örneklemesi ekle. Önem: Orta-Yüksek (hissi doğrudan etkiliyor).
- **Bulgu O4 — Öğretici ipucu kutusu yeni arayüz diliyle uyumsuz.** Nerede: `tut/tut_2_runner.png` "Savur, duvara çarptır" — ekran ortasında koyu zeminli, çift altın çerçeveli, yuvarlak köşeli hap kutu. `HudController.ShowTip` 695. Neden sorun: Başlangıç/duraklatma/run sonu kesik köşeli ve ince çizgili; ipucu eski "hap" çağından. Somut çözüm: `ShowTip`'i `UiKit` kesik köşe paneli + sol altın çubuk + küçük elmas işaretiyle yeniden çiz; yazı Alegreya 500, 18–20 px. Önem: Orta.
- **Bulgu O5 — Öğretici O2 ipucu ("Basılı tut: ağır vuruş") sağ el düğmesinin üstünde nabız atıyor ama düğme zaten dolu renkli; fark az.** Nerede: `tut/tut_3_o2.png`, kod `RunManager.cs` 420 (1705, 667). Neden sorun: 1280×720'de nabız dışında yönlendirme yok; oyuncu "basılı tut" ile "bas" farkını göremiyor. Somut çözüm: İpucu sırasında sağ el yüzüğünün çevresine ilerleme halkası (basılı tutuldukça dolan) ekle ve diğer iki yüzüğü %40 karart. Önem: Orta.

## 2. Zorluk ve denge

- **Bulgu D1 — İlk run'ın zorluk eğrisi öğretici odada "bedava":** koşucular can 41, hız 4,25, hasar 3 (`RunManager.cs` 392–394); oyuncu 100 canla neredeyse hiç tehdit altında değil. Bu doğru bir öğretim kararı ama hemen ardından gelen ilk gerçek savaş odası tam ölçekle geliyor; aradaki basamak yok. Çözüm: Öğreticiden sonraki ilk savaş odasında düşman sayısını 1 eksik ve can ölçeğini 0,85 tut. Önem: Düşük-Orta.
- **Bulgu D2 — Diriliş bedeli (5 kor kırığı) ile run başına kazanılan kırık miktarı uyumsuz görünebilir.** Nerede: `RunManager.cs` 79 `ReviveCost = 5`; `end/end_1_death.png` "K6 · +6 kırık" → oyuncu ilk kez ölürse ancak tam 5 biriktirdiyse dirilebiliyor; erken ölümde (K1–K3) DİRİL kilitli, yazı "DİRİL ◆5" soluk. Neden sorun: İlk 10 dakikada ölen oyuncu "diriliş" mekaniğini hiç göremiyor. Çözüm: İlk ölümde bir kez ücretsiz/1 kırıklık "tanıtım dirilişi" ya da bedeli o ana kadarki kırıkların yarısına indir. Önem: Orta.
- **Bulgu D3 — Boss can barları çok kısa ve koyu zeminde kayboluyor.** Nerede: `boss/boss_1_warden_phase1.png`, `boss/boss_1_warden_phase2.png`, `boss/boss_3_sovereign_phase1.png`: ad krem renk (altın değil), bar ~100 px kırmızı çizgi. `boss_2_colossus_phase2.png` yeşil tonlu odada bar daha da zor. Kod `EnemyRagdoll.cs` 1567 boss barı 1,55× diyor; 720p'de yine küçük. Çözüm: Boss barını ekranın üst-orta bandına sabit HUD öğesi yap (2,4× genişlik, altın ad Metamorphous 24 px, kırmızı bar 10 px + koyu çerçeve, faz 2'de ikinci ince çizgi). Önem: Yüksek.
- **Bulgu D4 — Kolos faz 2 slam'ı aynı anda hem asit havuzu bırakıp hem hepsini söndürüyor.** Nerede: `EnemyAI.cs` 684–686 `AcidPool(slamPoint); ... ExtinguishAcidPools();` Neden sorun: Yorum "slam sonrası havuzlar söner" diyor ama yeni havuz da aynı karede sönüyorsa (doğrulanmalı — sıra: önce ekle sonra söndür) faz 2 mekaniği görselde tek havuz bırakmıyor olabilir; karede havuz var, yani `ExtinguishAcidPools` yenisini atlıyor olabilir. Kod okuması yeterli değil; oyun içi doğrulanmalı. Çözüm: Söndürmeyi `AcidPool` çağrısından önce yap. Önem: Orta (doğrulanmalı).

## 3. Roguelite ilerleme

- **Bulgu R1 — Ölüm ekranı ile zafer ekranı neredeyse aynı şablon, duygu farkı yalnız renkte.** Nerede: `end/end_1_death.png` (kırmızı "ÖLDÜN") ve `end/end_3_victory.png` (altın "ZAFER"). İstatistik şeridi (KAT, DÖNGÜ, ÖLDÜRME, KOR, ESER, ANLAŞMA) ikisinde de aynı ve neredeyse boş (0, 0, 0, 40, 0, 0) — çünkü AutoShot ölçümü. Gerçek oyunda dolu olacak; ancak "ÖLDÜRME 0 / ESER 0 / ANLAŞMA 0" satırları oyuncuya hiçbir hikâye anlatmıyor. Çözüm: Her istatistiğe küçük bir yorum ("12 düşman duvara çarptı", "en güçlü büyü: Boşluk · Yere Çakılan Çekiç 48 hasar") ve ölüm ekranında "bu run'da açılan: —" satırı. Önem: Orta.
- **Bulgu R2 — Zafer sonrası "DÖNGÜYE DEVAM: 2. döngü" düğmesi altın ana eylem gibi parlak, "YENİ RUN" ise soluk.** Nerede: `end/end_3_victory.png`; `end/end_1_death.png`'te tam tersi (YENİ RUN altın, DİRİL mor). Neden sorun: Zaferden sonra yeni oyuncu ne beklendiğini bilmiyor (döngü ne demek?). Çözüm: Döngü düğmesinin altına tek satır: "Döngü: aynı katlar, +%25 can, yeni varyantlar". Önem: Düşük.
- **Bulgu R3 — ÇEMBER (hub) ilerleme ağacı iyi kurgulanmış ama okunması zor.** Nerede: `hub/hub_4_start_cember.png`, `hub/hub_5_rack_first_open.png`, `hub/hub_6_hold_preview.png`. 12 kilitli dilim, sağda "BU KOŞU HEDEFİ K4'ü gör ◆8 kırık · önerilen: Eldiven Ocağı: Aplama" — hedef çok net yazılmış, bu güzel. Ancak açıklama satırları 10–11 px (`hub_6`: "Silahın büyüyle bağı · 4 katman sırayla açılır · toplam 28 kırık") 720p'de zor okunuyor; oyuncunun çoğu telefonda 844×390'da daha da küçülecek. Çözüm: Bu satırları 13–14 px'e çıkar, satır yüksekliğini 1,45 yap; 844×390 için ölçek ×1,3 zaten var, hub'a da uygula (kod `0cbb1fb` dar ekran başlıkları diyor; içerik satırları da ölçeklenmeli). Önem: Orta.
- **Bulgu R4 — "Silah Rafı" 7 eşit kutu, ilk açılışta 6'sı kilitli ve fiyat etiketleri (◆4 … ◆10) altın parlak; hangisinin ne işe yaradığı yok.** Nerede: `hub/hub_6_hold_preview.png`. Çözüm: Kilitli silahın üstüne tek kelime rol etiketi ("hızlı", "menzilli", "ağır") ve seçili olanın altında 1 satır fark yazısı. Önem: Orta.
- **Bulgu R5 — Hub'da taşma: "SONRAKİ OYMA 1 · ◆2 · Havuza yeni seçenek · Uyandırır: Hızlı Koşucu" satırı ELDİVEN OCAĞI başlığının üst çizgisine biniyor.** Nerede: `hub/hub_6_hold_preview.png` (kırpılmış: `_crop_hub6.png`), panel sınırı 300 px civarı. Çözüm: Önizleme satırını o dilimin paneli içine, başlığın altına sabitle (sabit 18 px yükseklik ayır) veya satırı ikiye kır ("SONRAKİ OYMA 1 · ◆2" / "Havuza yeni seçenek · Uyandırır: Hızlı Koşucu"). Önem: Yüksek (görsel bozulma).

## 4. Düşman tasarımı ve çeşitliliği

- **Bulgu E1 — 11 yeni türün rol dağılımı iyi (uçan, sabit, kalkanlı, çağırıcı, suikastçı, sürü) ama karanlıkta bu roller görsel olarak ayrışmıyor.** Nerede: `kinds/kinds_4_lineup.png`, `kinds/kinds_2_all.png` (KAT 7 · ODA 1/15): 14 tür yan yana, neredeyse hepsi koyu gri/siyah siluet; yalnız altın taçlar seçiliyor. `kinds/kinds_5*.png` Küf Anası ve Yüzbaşı yakın planı. Neden sorun: Oyuncu "bu kalkanlı mı, arbaletçi mi" sorusunu siluete bakarak değil can barı uzunluğundan anlamak zorunda. Çözüm: Tür başına tek imza rengi/ışıması: arbaletçi turkuaz rün sırtı, büyücü mor asa ucu, kalkanlı bronz kalkan kenarı, suikastçı kızıl göz izi. Bu zaten `KindDef.rune` alanında var; modelin bir parçasına emission olarak bağlanmalı (RecolorTable tablo dışı "sezgi" materyalleri şu an rune tonunu yalnızca %7–16 gövdeye karıştırıyor, `EnemyModelRig.cs` 228). Önem: Yüksek.
- **Bulgu E2 — Can barları havada dağınık, üst üste biniyor ve kime ait olduğu belirsiz.** Nerede: `kinds/kinds_4_lineup.png`, `kinds/kinds_2_all.png`, `combat/combat_2_windup.png` (iki bar, biri diğerinin üstünde). Neden: `WorldHealthBar` sabit dünya yüksekliğinde, billboard; kalabalıkta çakışıyor. Çözüm: Barı düşmanın ayak hizasına değil göğüs hizasına + düşmanın kendi renginde ince çerçeveyle bağla; aynı ekran bölgesinde 2+ bar varsa en yakındakini göster, diğerlerini %30 saydamlaştır; elit ve boss barlarını farklı şekilde (elmas uçlu) çiz. Önem: Yüksek.
- **Bulgu E3 — Eski prosedürel gövde hâlâ iki gerçek savaş yolunda doğuyor.** Nerede: `EnemyAI.cs` 588–589 (Asit Kolosu faz 2'de `SpawnEnemy(EnemyArchetype.Runner, …)`), `KindFx.cs` 331 (Zincir Yüzbaşısı bağlı koşucusu). `EnemyRagdoll.Create` (315–343) `BuildBody` çağırıp `AttachModel`'i hiç çağırmıyor; `Kind` atanıyor ama model yüklenmiyor. Sonuç: Kolos'un çağırdığı iki koşucu ve Yüzbaşı'nın bağladığı koşucu kutu gövde + küre kafa + camgöbeği göz olarak görünüyor (karede: `hud/hud_2_hit_spark.png` ve `combat/combat_4_impact.png`'teki kutu gövdeli figürler AutoShot'un gösteri doğuşu; aynı kod yolu). Çözüm: `EnemyRagdoll.Create` içinde `er.AttachModel(er.Def)` çağır (ve `AfterKindBody`); ya da bu iki çağrıyı `SpawnEnemyKind(EnemyKind.Runner, …)` yap. Önem: Yüksek.
- **Bulgu E4 — Kutu gövdeli AutoShot figürleri (Dev, Koşucu) raporda karışıklık yaratıyor.** `AutoShot.cs` 288–290, 305–306, 1034 hâlâ eski `SpawnEnemy` kullanıyor. Çözüm: Gösteri modlarını da `SpawnEnemyKind`'a geçir; böylece ekran görüntüleri gerçek oyunu yansıtır. Önem: Düşük (yalnız test aracı).
- **Bulgu E5 — Tür ayrımı yalnız renkte değil boyutta da olmalı.** `KindDef.height` var (1,3–1,85) ama ölçek `EnemyRagdoll.cs` 1565 bar ölçeğinde kullanılıyor; modelin kendi ölçeği için doğrulanmalı. Karede 14 türün boyu neredeyse aynı (`kinds_4_lineup.png`). Çözüm: Model ölçeğini `height`'a göre 0,85–1,35 arası uygula; Küf Anası ve Yüzbaşı belirgin iri olsun. Önem: Orta (doğrulanmalı).

## 5. Boss'lar

- **Kül Muhafızı** (`boss/boss_1_warden_phase1.png`, `boss_1_warden_phase2.png`, `boss_1_warden_burn.png`, `boss_1_warden_ash_telegraph.png`): Demon.fbx kanatlı siluet + kırmızı küreler; faz 2'de altın dönen halka görünür — iyi fikir. Ama oda çok karanlık, boss'un gövdesi zeminle kaynaşıyor; ad krem ve küçük. Ateş halkası telegrafı okunur (`ash_telegraph`).
- **Asit Kolosu** (`boss/boss_2_colossus_phase1.png`, `_phase2`, `_acid_pools`, `_core_open`): Goleling_Evolved (kahverengi kaya küreleri salkımı + yeşil çekirdekler). Yeşil çekirdekler iyi; ama asit havuzları (aşağıda G1) ve faz 2'de çağrılan koşucular (E3).
- **Zaman Hükümdarı** (`boss/boss_3_sovereign_phase1.png`, `_phase2`, `_clock_hands`, `_frozen`, `_time_zone`): Monkroose (mantar şapkaları salkımı + kırmızı pelerin) mor odada; saat ibreleri ve donma efektleri okunur (`boss_3_sovereign_time_zone.png` mor zemin halkaları çok güzel). Ama odada yeşil asit havuzu duruyor — mor odada yeşil bir leke.
- **Bulgu B1 — Boss adları krem değil altın olmalı, ve boss başlığı hep "KAT 1 · ODA 1/7 · GİRİŞ" yazıyor.** Nerede: tüm `boss_*.png` kareleri (AutoShot boss'ları ilk odada doğuruyor, yani başlık hatası test aracından). Ad rengi gerçek: `boss_1_warden_phase1.png` "KÜL MUHAFIZI" krem; `0e96db3`/`8016016` altın ad yapıldı diyor ama bu derlemede krem. Doğrulanmalı: `WorldHealthBar.SetBossStyle` rengi. Çözüm: `#ffd97d` altın + koyu gölge. Önem: Orta.
- **Bulgu B2 — Boss arenasında faz geçişi geri bildirimi zayıf.** `boss_1_warden_phase2.png`'de faz 2 başlarken ekranda tek bir altın halka var; isim/bar değişmiyor. Çözüm: Faz 2'de boss barı altına ikinci ince çizgi + ekran ortasında 0,8 sn "FAZ II" yazısı + bar rengi `bossHigh`'a geçsin. Önem: Orta.

## 6. Büyü sistemi (form / öz / mühür)

- **İyi:** 12 öz küresi renk çeşitliliği güzel (`essences/essences_1_orbs.png`); istisna çiftleri (Ateş–Buz, Işık–Boşluk, Kan–Zaman, Kaya–Su, Yıldırım–Kemik, Rüzgâr–Asit) hem mekanik hem tematik derinlik katıyor. `craft/craft_2_apocalypse.png` sağ panelde "Boşluk · Yere Çakılan Çekiç" özeti ve HASAR/SAVURMA/BEKLEME çubukları anlaşılır.
- **Bulgu M1 — Craft ekranı eski tasarımda (bkz. Arayüz A1).** Önem: Kritik.
- **Bulgu M2 — Öz Dairesi çarkındaki kilitli özler "KİLİTLİ" yazılı soluk daireler; hangi özün kilitli olduğu (Ateş, Su, Zaman, Buz, Yıldırım, Boşluk açık; diğer 6 kilitli) renk ipucu vermiyor.** Nerede: `craft/craft_1_wheel.png`. Çözüm: Kilitli öz dairelerine o özün soluk ikonu + kilit işareti (renksiz siluet). Önem: Orta.
- **Bulgu M3 — "İSTİSNA ÇİFTLERİ · 6" ızgarası altı eşit kutu, her biri yalnız ad; ne yaptığı yok.** Nerede: `craft/craft_2_apocalypse.png` alt kısım. Çözüm: Üzerine gelince/sol panelde "Ateş + Buz: Termal Şok — düşmanı 2 sn dondurur sonra patlatır" açıklaması; ya da kutuları kaldırıp öz çarkında çift çizgiyle göster. Önem: Orta.
- **Bulgu M4 — Craft'ta "KAPAT" düğmesi ana eylem gibi sağ üstte altın çerçeveli; "BIRAK" ikinci; hangisinin onay olduğu belirsiz.** Nerede: `craft/craft_2_apocalypse.png`, `weapon/weapon_3_craft_locked.png`. Çözüm: Tek altın ana eylem "BIRAK" (yeni dilde kesik köşe), kapat sağ üstte küçük çizgili "GERİ". Önem: Orta.

## 7. Silah

- **Bulgu S1 — Kör Pala büyük, düz gri-kahve, dokusuz bir levha gibi.** Nerede: `hands/hands_1_idle.png`, `hands/hands_3_heavy.png`, `weapon/weapon_2_swing.png`, `play/r2_f8.png` (sağda dik duran pala). Eğik idle pozu iyi, ölçek iyi; ama yüzeyde çizik, keskinlik izi, kabza sargısı yok. `docs/art/surface-textures/` altındaki `blade_pala` ve `glove_leather` dokuları repoda var — Unity tarafı bunları bağladı mı doğrulanmalı; bu derlemede palada doku görünmüyor. Çözüm: `blade_pala` `_BaseMap` + hafif metalik/smoothness 0,35, keskin kenara ince açık renk şerit; kabzaya deri sargı dokusu. Önem: Yüksek.
- **Bulgu S2 — Sol el büyüsü ateşlendiğinde (silah modunda) sağ elde pala varken sol elde hiçbir şey yok; büyü çıplak elin içinden çıkıyor.** Nerede: `play/p5_q.png`, `essences/essences_2_spears.png`. Çözüm: Sol ele küçük bir "öz odağı" (avuca oturan taş/kor halkası) ekle; öz rengiyle ışısın. Önem: Orta.
- **Bulgu S3 — V harfi silah fırlatma (`weapon/weapon_5_throw.png`) sonrası silahın nereye gittiği ve geri gelişi karede belirsiz.** Çözüm: Fırlatma sonrası silahın dönüşünü belirgin bir yörünge çizgisi + "silahlar bir sonraki odada döner" mikro yazısı. Önem: Düşük (doğrulanmalı).

## 8. Kontroller (dokunmatik dahil)

- **Bulgu K1 — Dokunmatik düzen gerçek oynanışta hiç test edilemedi (Linux player fare/klavye); karelerde sağ altta üç yüzük, sol altta joystick var.** `TouchControls.cs` kodunda sol alan sanal joystick, sağ alan yüzükler. Sorun: Sol el joystick'i sol alt mini haritanın hemen altında; başparmakla çevrildiğinde 80 px'lik yüzük alanı dar. Çözüm: Joystick etkin alanını ekranın sol %35'i ve alt %55'i yap; yüzükleri %10 küçültüp alt kenardan 12 px yukarı al. Önem: Orta (cihazda doğrulanmalı).
- **Bulgu K2 — Başlangıç ekranında klavye kısayolu yok.** `play/p1_menu.png`: OYNA yalnız tıklamayla. Sorun: PC'de Enter/Space beklenir. Çözüm: Enter/Space → OYNA; ÇEMBER için C. Önem: Düşük.
- **Bulgu K3 — Fare sağ tık sürükle bakış; karelerde imleç `r1_newrun.png` ortasında görünüyor (kilitlenmemiş).** Oyun içinde imleç kilidi/gizleme var mı doğrulanmalı. Çözüm: Oynanışta imleci kilitle ve gizle; menülerde serbest bırak. Önem: Orta.

## 9. Arayüz ve okunurluk

- **Bulgu A1 (Kritik) — Craft/Çember ekranı eski tasarımda kalmış.** Nerede: `craft/craft_1_wheel.png`, `craft_2_apocalypse.png`, `weapon/weapon_3_craft_locked.png`. Görülen: üstte üç hap sekme (SAVAŞ HUD / BÜYÜ ÇEMBERİ / SUNAK); sağ üstte hap "KAPAT"; 10 FORM ve 6 MÜHÜR eşit kutulu ızgaralar; her yerde altın; iki eşit panel; 10–12 px sıkışık yazı; "ÖZ DAİRESİ 12 · 6 İSTİSNA", "İSTİSNA ÇİFTLERİ · 6" gibi başlıklar hap. Neden sorun: Başlangıç/duraklatma/run sonu/ÇEMBER (hub) yeni "kesik köşe + ince çizgi + elmas + tek altın eylem" diline geçti; oyunun en sık açılan ekranı (her odada C) eski "AI" dilinde. Çözüm: `docs/ui-mockups/redesign/` dilini craft'a uygula: sekmeleri sağ üstte çizgili metin başlıkları yap; FORM ve MÜHÜR'ü eşit kutu ızgarası yerine sol öz çarkının etrafında halka/seçili satır olarak göster; yalnız seçili formu altın çerçeveyle vurgula; "KAPAT" → sağ üstte çizgili "GERİ"; yazı tabanı 13 px, başlık Metamorphous 20 px. Önem: Kritik.
- **Bulgu A2 (Kritik) — Hasar vinyeti tüm ekranı kırmızıya boğuyor.** Nerede: `boss/boss_1_warden_ash_ring.png` (CAN 84 zor okunuyor, HUD dahil kırmızı örtü). Kod `HudController.cs` 860: `a = min(0.45, clamp01(DamageFlash*0.55 + düşük can))`, renk (0,8; 0,06; 0,06) ve radyal maske var (söylenene göre `e6be491`), ama karede tüm ekran kırmızı. Neden: radyal maske kenarları kapatmıyor ya da `DamageFlash` birden çok kaynaktan (ateş halkası gibi sürekli hasar) sürekli 1'de kalıyor. Çözüm: Vinyet merkezini tamamen saydam yap (ekranın orta %55'i alfa 0), kenarlara sıkıştır (a = 0,35 tavan), sürekli alan hasarında (burn/acid) vinyet yerine yalnız kenar ince kırmızı çizgi + sayı. Önem: Kritik.
- **Bulgu A3 — HUD sağ alt üç yüzük çok parlak haleli.** Nerede: `tut/tut_1_o1.png`, `map/hexwrath_05_map_start.png`, `parry/parry_1_perfect.png` (soldaki BLOK yüzüğü mavi, BUZ turkuaz, ATEŞ turuncu haleleri ekranın sağ yarısını basıyor). Neden: öz rengi glow halo yarıçapı büyük ve alfa yüksek. Çözüm: Halo alfasını 0,5'e indir, yarıçapı %25 küçült; renkli hale yalnız "şarj/aktif" anında parlasın, normalde ince bronz halka. Yüzük içindeki küçük ikinci rozet (sıfat/yük) 20 px'in altında ve okunmuyor — yüzüğün dış kenarına 28 px taşın. Önem: Yüksek.
- **Bulgu A4 — Sol üst CAN bloğu güçlü ama KOR/ESER satırı 14 px ve mini harita ile aynı ağırlıkta.** Nerede: tüm HUD kareleri. Çözüm: KOR ve ESER'i can barının hemen sağına, küçük ikon + sayı olarak koy; mini haritayı %15 küçült. Önem: Düşük.
- **Bulgu A5 — 1280×720'de genel punto küçük; 844×390'da daha da kötüleşecek.** Örnek: hub açıklama satırları, craft stats etiketleri (HASAR/SAVURMA/BEKLEME 10 px), mini harita oda adları, boss adı. Çözüm: Taban ölçekler: gövde 14 px, ikincil 12 px (asla 10 altı), başlık 20–28 px; CanvasScaler `matchWidthOrHeight` ile dar ekranlarda ×1,3 (kodda `8016016` bunu run-end/hub için eklemiş; craft ve HUD'a da uygula). Önem: Orta-Yüksek.
- **Bulgu A6 — Duraklatma menüsünde "SESSİZ" düğmesi AMBİYANS sürgüsünün hemen altına yapışmış.** Nerede: `pause/pause_1_menu.png` (`_crop_pause.png`): SESSİZ düğmesinin üst kenarı sürgü çizgisine 2 px. Çözüm: Sürgü bloğundan 10 px boşluk; SESSİZ'i sol alt köşeye, "ESC: devam et"i sağ alta yasla. Önem: Düşük.
- **Bulgu A7 — Run sonu ekranı: "DİRİL: ◆5 · aynı oda, %50 can" açıklaması 10 px gri, düğmenin altında neredeyse görünmez.** Nerede: `end/end_1_death.png`. Çözüm: 12 px `muted` üstü, düğme ile aynı satır grubunda. Önem: Düşük.

## 10. Görsel stil (ışık, renk, VFX)

- **Bulgu G1 — Asit havuzu neon yeşil, sert kenarlı, şekilsiz.** Nerede: `boss/boss_2_colossus_acid_pools.png`, `boss_3_sovereign_phase1.png`, `boss_3_sovereign_time_zone.png`. Kod: `BossFx.cs` 44 `AcidCol = (0.56, 0.94, 0.17)` → `#8ef02c`, paletin `acid` rengi. Neden sorun: Bu renk palet içinde ama arazi/alan efekti olarak doygunluğu çok yüksek, kenarları yumuşak maske değil düz disk; Zaman odasında (mor) hiç uymuyor. Çözüm: Havuz rengini biyom aksanının koyu tonuna çek (`#3f6b1a` taban, `#8ef02c` yalnız kenar/çatlak ışıması), kenarı 0,6 m yumuşak alfa gradyanıyla erit, içine `ground_ember_patch` benzeri çatlak deseni koy; Zaman Hükümdarı odasında havuz üretilmesin (yalnız Kolos). Önem: Yüksek.
- **Bulgu G2 — Odalar çok karanlık ve tek renk.** Nerede: `combat/combat_1_approach.png`, `boss/boss_1_warden_phase1.png`, `hud/hud_2_hit_spark.png`. Duvarlar koyu kırmızı-turuncu tuğla, zemin neredeyse siyah; düşmanlar da koyu. Neden: ortam ışığı düşük + tek sıcak aksan. Çözüm: Oyuncunun etrafına hafif soğuk dolgu ışığı (ay ışığı #6a7a9a, düşük yoğunluk) ekle; düşman siluetlerine arkadan ince rim light (kamera yönünde kenar ışığı) ver; zemin ile duvar arasındaki parlaklık farkını 2:1 yap. Önem: Kritik (okunurluğun kökü).
- **Bulgu G3 — Kapı düz açık bej dikdörtgen, dokusuz ve karanlık odada göze batıyor.** Nerede: `hud/hud_2_hit_spark.png`, `play/r1_newrun.png` (ortadaki kapı). Çözüm: Kapıya bronz çerçeve + rün çizgisi + koyu ahşap/tüy doku; kapı açıldığında kenarından ince altın ışık sızması. Önem: Yüksek.
- **Bulgu G4 — Vuruş kıvılcımı ve zayıflık çatlağı zayıf görünüyor.** Nerede: `hud/hud_2_hit_spark.png`, `hud/hud_2b_hit_spark.png`, `hud/hud_3_infused_arc.png`. Kıvılcım birkaç küçük nokta; ağır vuruşta bile ekran geri bildirimi az. Çözüm: `hit_spark_sheet` büyük kareyi 0,35 m yerine 0,6 m kullan, ağır vuruşta 2 kare üst üste + 0,06 sn beyaz flaş; zayıflık çatlağına 1,3× ölçek. Önem: Orta.
- **Bulgu G5 — Telegraf halkası (kırmızı) düşman ayağında iyi ama boss telegrafları zeminle karışıyor.** Nerede: `boss/boss_1_warden_ash_telegraph.png`. Çözüm: Boss telegrafına dış kenar parlak çizgi + iç dolgu 0,8 sn'de dolsun. Önem: Orta.

## 11. Düşman modelleri ve eller (kendi alanım: görsel dil, model kalitesi, ışık, VFX)

- **Bulgu V1 — Eller çıplak ve tek ton karton kahve.** Nerede: `hands/hands_1_idle.png`, `hands/hands_3_heavy.png`, `hands/hands_block.png`, `parry/parry_1_perfect.png`, `play/p5_q.png`. Model C: iki düz kahverengi kol, bloklu parmaklar, eldiven yok, eklem yok. Neden sorun: İlk şahıs ekranın en büyük ve en sık görülen nesnesi; "karton" hissi tüm oyunun kalite algısını aşağı çekiyor. Çözüm (öncelik sırası): 1) `Art/Surfaces/glove_leather` dokusunu ele bağla (koyu kahve #3a2430–#5a3d2a, dikiş izleri); 2) bilek ve parmak eklemlerine koyu deri şerit/sargı; 3) parmak boğumlarına hafif normal/renk değişimi; 4) el rengini ortam ışığına göre sıcak-soğuk değiştir (şu an ışıktan bağımsız düz). Önem: Yüksek.
- **Bulgu V2 — Kör Pala düz levha (bkz. S1).** Önem: Yüksek.
- **Bulgu V3 — Yeni düşman modelleri karanlıkta detay vermiyor; recolor tablosu iskeletleri kapsamıyor, sezgisel kural iskeletlere bazalt+bronz karışımı veriyor.** Nerede: `kinds/kinds_4_lineup.png`; `RecolorTable.cs` yalnız KayKit/Quaternius isimlerini içeriyor (`Skeleton_Minion/Mage/Warrior` satırı yok); `EnemyModelRig.cs` 216–220 `kaySkeleton` kuralı. Log: `Skeleton_Minion ... tablo=0 sezgi=2 skeleton=#120B0C(S) Glow=#050405(S)`. Neden sorun: İskeletlerin gövdesi neredeyse siyah (#120B0C lineer log → çok koyu), zırh ayrımı yok; `Glow` materyali tabloda olmadığı için göz/rün parlaması zayıf. Çözüm: `RecolorTable.cs`'e iskelet satırları ekle (gövde kemik `#d4ccb8` yerine koyu bazalt-kemik karışımı `#6b5a4a`; kaburga/eklem bronz `#a47c53`; `Glow` → öz rengi emission 0,5). Önem: Yüksek.
- **Bulgu V4 — Mushnub/Küf Anası renkleri.** Nerede: `kinds/kinds_2_all.png`, `kinds/kinds_5*.png`, `boss` dışı; log: `MushroomKing_Secondary=#764117` (lineer) → sıcak kahve; `MushroomKing_Main=#3C271B`. Karede ikisi de karanlıkta kahve kütle olarak seçiliyor, yeşil gözler iyi. Küf Anası diğerlerinden ayırt edilebiliyor ama "küf" teması yeşil tonu vermiyor. Çözüm: Şapka altına hafif yeşil spor emission (`#8ef02c` × 0,15) ve kenar bronzı. Önem: Orta.
- **Bulgu V5 — Yüzbaşı (Knight) artık ayrışıyor ama bronz miğfer/kalkan gövdeyle aynı koyu tonda.** Nerede: `kinds/kinds_4_lineup.png`; log `body:knight_texture=#2A2028 | helmet=#A47C53 | shield=#A47C53 | cape=#5A1A22 | blade=#D8B184`. Değerler doğru; karede bronz parçalar ışık azlığından koyu görünüyor. Çözüm: G2 dolgu ışığı bunu da çözer; ayrıca miğfer ve kalkan bronzına smoothness 0,4 + hafif metalik ver. Önem: Orta.
- **Bulgu V6 — Elit taçları okunur (`kinds/kinds_4_lineup.png` altın taçlar) — bu iyi; ama taçların altında sıfat ikonu yok.** Sıfat ikonları billboard olarak var deniyor; karede görünmüyor. Çözüm: Sıfatı tacın sağına 24 px ikon olarak ekle. Önem: Düşük.
- **Bulgu V7 — Uçan düşmanların zemine düşen gölgesi zayıf; Kül Yarasası ve Kâhin havada asılı gibi.** Nerede: `kinds/kinds_2_all.png`. Çözüm: `enemy_shadow_blob` quad'ını zemine sabit koy, yükseklikle alfa %30. Önem: Orta.

## 12. Ses

- Bu ortamda ses çıkışı yok; ses kalitesi değerlendirilemedi. Loglardan doğrulanan: `Sfx.PlayMusic("music_combat_loop", 0.6f, 0.6f)` savaşta, `Sfx.PlayNamed("boss_time_lord_cast_1")`, parry'de `Sfx.Duck(0.25f, 0.45f)` + `parry_perfect_1` — tasarım niyeti doğru. `pause.log`: `fx=0.8 amb=0.6` sürgüleri çalışıyor, `pause_3_muted.png` sessiz durumu. **Doğrulanmalı:** savaş müziği döngüsü, öz başına farklı atış sesi, hitstop'ta pitch düşüşü (`GameFeel.SlowPitch` 0,9). Önem: — (değerlendirilemedi).

## 13. Öğretici

- **Bulgu T1 — Öğretici üç ipuçlu (O1 savur-duvara çarptır, O2 basılı tut ağır vuruş, O3 sırtını duvara verme) ve hepsi kısa/net; ama hepsi aynı hap kutuda ve ekran ortasında.** Nerede: `tut/tut_2_runner.png`, `tut/tut_3_o2.png`, `tut/tut_4_o3.png`. Çözüm: A1'deki yeni ipucu stili; O1 için sağ el yüzüğüne, O3 için sol joystick'e işaretçi. Önem: Orta.
- **Bulgu T2 — İlk run'da öğretici yalnız ilk run'da çalışıyor (`tut_b5` PlayerPrefs), ama oyuncu daha önce GİRİŞ odasına girip kapıdan geçmeden çıkmışsa "tut_b5" yazılmamış olur, tekrar dener — iyi.** Ek not: Öğretici odada `EssenceChargeSuppressed` açılıyor (`RunManager.cs` 380) — sol el büyüsü şarjı kapalı, iyi bir karar. **Sorun:** Öğretici koşucuları `Skeleton_Minion` modeliyle geliyor (`tut.log` recolor `Skeleton_Minion`) ama `tut/tut_2_runner.png`'de koyu, küçük ve silik; öğretici düşmanı daha okunur olmalı (turkuaz gözler iyi). Çözüm: Öğretici koşucularına hafif dış hat/emission (turkuaz rün) ver. Önem: Orta.
- **Bulgu T3 — Öğreticiden sonra tekrar gösterim yok; `Tips.cs` T1–T8 ipuçları `tip_<id>` ile bir kez gösterilip kayboluyor.** Örnek: `play/r1_newrun.png`'de hiçbir ipucu yok; `tut/tut_1_o1.png` sonrası `combat` modunda "Sağ el: Kör Pala" gibi ipuçları yalnız belirli koşullarda. Çözüm: İlk run'da her yeni odada ilk 3 sn'de bir ipucu (toplam 4 ipucu yeter), sonraki runlarda kapalı. Önem: Orta.

## 14. İlk 10 dakika deneyimi

1. Açılış (0:00): Başlangıç ekranı güçlü — rün halkası, altın Metamorphous "HEXWRATH", tek altın OYNA. Bu, oyunun en iyi ekranı.
2. OYNA (0:05): GİRİŞ odası boş, yönlendirme yok (O1). Oyuncu sağdaki yüzükleri deniyor, kapıyı buluyor.
3. İlk savaş odası (0:30): Öğretici koşucuları + ipucu kutusu (O4); öğretici hissi "yapıştırma" gibi.
4. İlk gerçek savaş (1:30): 3–5 düşman, karanlık oda, üst üste binen barlar (G2, E2). Ölme riski ilk kez burada. Ölürse DİRİL kilitli (D2).
5. Craft'ı keşfetme (3:00): C'ye basınca eski tasarımlı Çember ekranı (A1) — yeni dilin ortasında sırıtıyor.
6. İlk boss (5–8 dk): ad krem, bar kısa (D3/B1), faz 2 belirsiz (B2).
7. Ölüm/zafer (8–10 dk): güzel ama istatistikler yorum içermiyor (R1).

En büyük kazanç: 2, 3 ve 5. adımlar sırasıyla O1/O2, A1 ve G2 ile düzeltilirse ilk 10 dakika "yapım aşamasında" hissinden çıkar.

## 15. Tekrar oynanabilirlik

- **İyi:** 12 öz × 10 form × 6 mühür + 6 istisna çifti, 7 silah (hub'da), 3 boss, kat/döngü ölçeği (`1 + 0.12*(Floor-1) + 0.12*Loop`, can ×1,25/döngü) ve "Daireyi Sen Çiz" kalıcı ilerlemesi (12 dilim × 4 katman = 36 oyma) uzun vadeli hedef veriyor.
- **Bulgu P1 — Run içi çeşitlilik oda türlerine bağlı (Altar/Deal/Forge/Secret) ama ödül seçimleri kaidede 3 seçenekten biri; seçenekler arası fark kısa adla sınırlı.** Nerede: `map/hexwrath_02_pedestals.png`, `map/hexwrath_06_deal_pedestals.png`, `map/hexwrath_07_boss_pedestal.png`. Çözüm: Kaide seçeneklerine 1 satır etki ("Ateş + Ağır Gülle: alan hasarı +%30") ve pedestal ışığını öz rengine bağla. Önem: Orta.
- **Bulgu P2 — Döngüde yeni içerik belirsiz; yalnız sayı ölçeği artıyor.** Çözüm: Döngü 2'de yeni 1 düşman varyantı + 1 yeni mühür aç; döngü ekranında bunu yaz. Önem: Orta.
- **Bulgu P3 — Hub'daki 12 dilim ve 4 ocak katmanı iyi bir "kalıcı ilerleme" hissi veriyor; ama ilk açılışta 36 oymanın hepsi kilitli ve fiyatlar (◆2–◆12) toplam 28 kırık — ilk 3 run'da neredeyse hiçbir şey açılmıyor.** Nerede: `hub/hub_6_hold_preview.png`. Çözüm: İlk dilimi açma bedelini 2 kırıktan 1'e indir ya da ilk run'a özel 1 ücretsiz oyma ver. Önem: Orta.

## 16. Performans

- **Ölçüm yapılamadı:** çalıştırma ortamı yazılım GL (llvmpipe, LLVM 20.1.2, Mesa 25.2.8). Loglarda FPS/frame süresi yok. `floors` AutoShot modu 170 sn'de zaman aşımına düştü (0 kare) — bunun nedeni büyük olasılıkla yazılım GL'de kat geçişlerinin yavaş çizilmesi; gerçek cihazda doğrulanmalı.
- **Kod gözlemi:** `EnemyModelRig.Renormalize()` her `LateUpdate`'te çalışıyor (log kuyruğu: `EnemyModelRig:LateUpdate → Renormalize`) ve `Recolor` sırasında her düşman için `new Material(lit)` üretiliyor (`EnemyModelRig.cs` 255). 8 düşmanlı bir odada bu 8–20 materyal demek; aynı tür için materyal önbelleklemesi yoksa (doğrulanmalı: `done` sözlüğü düşman başına mı, tür başına mı) mobilde GC baskısı yaratır. Çözüm: Materyalleri tür+rol anahtarıyla küresel önbelleğe al; `Renormalize`'i her karede değil, model yüklendiğinde bir kez çalıştır. Önem: Orta (cihazda doğrulanmalı).

---

## Öneri öncelik sırası (yapılacaklar)

1. Craft/Çember ekranını yeni tasarım diline taşı (A1).
2. Hasar vinyetini kenara sıkıştır (A2).
3. Oda ışığını aç + soğuk dolgu + rim light (G2) ve kapıyı düzelt (G3).
4. Asit havuzunu biyom tonuna çek, Zaman odasından kaldır (G1).
5. GİRİŞ odasını öğretici odası yap + yönlendirme ipucu (O1, O2, T1).
6. `EnemyRagdoll.Create`'e `AttachModel` ekle / iki çağrıyı `SpawnEnemyKind`'a çevir (E3).
7. İskelet recolor satırları + tür imza emission'ı (V3, E1).
8. Eller ve pala dokusu (V1, V2).
9. HUD yüzük haleleri (A3) + hub taşması (R5).
10. Boss barı (D3) + parry yavaş çekimini doğrula (O3).

---
*Rapor Parse tarafından hazırlandı. Kareler `/tmp/rev_parse/` altında (start, tut, basic, combat, weapon, boss, craft, hub, end, kinds, parry, essences, hands, pause, hud, map, play) ve loglar `/tmp/rev_parse/*.log` içinde.*
