# Hexwrath — Düşman Çeşitliliği: Yeni Türler

Mevcut 5 düşmanın (Koşucu, Avcı, Dev, Asit, Gölge) ve 3 boss'un (Kül Muhafızı, Asit Kolosu, Zaman Hükümdarı) üzerine **11 yeni düşman türü**. Modeller `docs/models/catalog-props.md` kataloğundan seçildi; yalnızca iki uçan tür kardeş katalog `docs/models/catalog.md`'den gelir (nedeni [Uçan rol ve katalog boşluğu](#uçan-rol-ve-katalog-boşluğu) bölümünde). Tarih: 27 Aralık 2026.

> **Yollar nereye göre?** Aşağıdaki tüm model yolları `unity/Assets/ArtGenerated/Models/_raw/` klasörüne göredir. Ham dosyalar diskte vardır, depoda tutulmaz; başka makinede `bash tools/fetch-models.sh` çalıştırılır. Bu doküman C# ve Unity dosyalarına dokunmaz.

## Bir bakışta

| # | Tür | Rol | Ana model (poligon) | Arketip eşlemesi | Zorluk |
|---:|---|---|---|---|---|
| 1 | **Kül Yarasası** | Uçan | `Glub.glb` (2.528) | Runner + uçuş | Erken–Orta |
| 2 | **Süzülen Kâhin** | Uçan / menzilli | `Ghost Skull.glb` (3.144) | Caster + uçuş | Orta |
| 3 | **Rün Fıçısı** | Patlayan | `Barrel.glb` (1.384) | Bomber (fizikli obje) | Erken |
| 4 | **Kırağı Kristali** | Patlayan | `Crystal2.glb` (116) | Bomber (sabit mayın) | Orta |
| 5 | **Mezar Muhafızı** | Kalkanlı | `Skeleton_Warrior.glb` (5.934) | Shielder | Orta |
| 6 | **Kemik Arbaletçisi** | Menzilli | `Skeleton_Minion.glb` (5.288) | Caster | Erken–Orta |
| 7 | **Kemik Çağırıcı** | Çağıran | `Skeleton_Mage.glb` (4.588) | Caster + çağırma | Orta–Geç |
| 8 | **Kemik Sürüsü** | Sürü | `Skeleton_Minion.glb` ×3–4 | Runner (sürü) | Erken |
| 9 | **Küf Anası** | Çağıran (elit) | `Mushroom King.glb` (6.044) | Brute + çağırma | Orta–Geç |
| 10 | **Zincir Yüzbaşısı** | Elit | `Knight.glb` (6.952) | Shielder / Brute | Geç |
| 11 | **Sessiz Suikastçı** | Elit | `Rogue_Hooded.glb` (6.035) | Runner + ışınlanma | Orta–Geç |

## Nasıl okunur

**Roller.** *Uçan* havada kalır, yatay büyülerin çoğu altından geçer. *Patlayan* kendi iradesiyle ya da ölünce patlar. *Kalkanlı* önden gelen hasarın çoğunu emer. *Menzilli* uzaktan mermi atar. *Çağıran* yeni düşman üretir. *Sürü* kalabalık hâlde gelir. *Elit* tek başına mini-boss gibi oynanır.

**Zorluk katmanı.** Erken: kat 1–3 · Orta: kat 4–9 · Geç: kat 10+ (Loop). Biyomlar 6 katta bir döner (`(kat−1) mod 6`): 1 Küllü Katedral, 2 Zincirli Mahzen, 3 Donmuş Çan Kulesi, 4 Yüzen Kemik Köprüleri, 5 Asit Kuyusu, 6 Zaman Çöküğü; 7'den sonra aynı sıra ikinci döngü olarak devam eder. "Geç" türler kendi biyomlarına ancak ikinci/üçüncü döngüde girer.

**Arketip eşlemesi.** Bugünkü `EnemyArchetype` değerleri (Runner, Brute, Caster, Shielder, Bomber). Yanında davranış yazıyorsa (uçuş, çağırma, ışınlanma) mevcut arketipin üstüne küçük bir bayrak/davranış eklenmesi gerekir; bu yalnızca ilerideki kod işi için nottur.

**Tek tema.** Her tür tek bir görsel dille çizilir: gövde bazalt `#0b090e`–`#141018`, kenar ve zırh paslı bronz `#a47c53` (açık kenar `#d8b184`), ışık yalnızca **tek bir rün renginden** gelir (`docs/ui-mockups/palette.json` → `essences`). Altın `#ffd97d` arayüzde ve elit/boss vurgusunda kalır; düşman gövdesini altınla doldurmak tek temayı bozar.

---

## Uçan rol ve katalog boşluğu

`catalog-props.md`'deki 550 modelin hiçbiri uçmaya uygun değil: 10 animasyonlu karakterin hepsi yerde yürüyen insansı iskelet/şövalye (KayKit Skeletons, KayKit Adventurers, Quaternius AnimatedKnight); kanat geometrisi ya da uçuş klibi olan tek dosya yok. En yakın klipler `Jump_*` ve `Roll`; bunlar süzülme değil, zıplama.

**Çözüm — kardeş katalog `docs/models/catalog.md`.** Aynı gün çıkarılan Quaternius yaratık kataloğu (Ultimate Monsters + Animated Enemies, CC0, aynı `_raw/quaternius/` ağacı) uçan modelleri zaten indirmiş durumda:

| Model (yol `_raw/` altından) | Poligon | Animasyonlar | FBX ikizi | Kullanım |
|---|---:|---|---|---|
| `quaternius/UltimateMonsters_glb/Glub.glb` | 2.528 | `Flying_Idle`, `Fast_Flying`, `Headbutt`, `HitReact`, `Death`, `Punch`, `No`, `Yes` | `UltimateMonsters_fbx/Glub/Glub.fbx` | Kül Yarasası |
| `quaternius/UltimateMonsters_glb/Ghost Skull.glb` | 3.144 | `Flying_Idle`, `Fast_Flying`, `Headbutt`, `HitReact`, `Death`, `Punch`, `No`, `Yes` | `UltimateMonsters_fbx/Ghost Skull/Ghost_Skull.fbx` | Süzülen Kâhin |
| `quaternius/AnimatedEnemies_glb/Wasp.glb` | 3.734 | `Wasp_Flying`, `Wasp_Attack`, `Wasp_Death` | `AnimatedEnemies_fbx/Wasp/Wasp.fbx` | Yedek: Kırağı Arısı (Donmuş Çan Kulesi) |

Wasp'ın FBX ikizinde yalnız `Attack/Idle/Jump/Walk` var; uçan klibi için GLB kullanılmalı. Bu iki tür (1 ve 2) `catalog-props.md` kapsamında değildir. **`catalog.md`'deki yaratık paketleri kullanılmazsa** iki yol kalır: (a) uçan türleri erteleyip yerine mevcut iskelete prosedürel zar kanadı (iki alpha quad, ~40 üçgen) eklemek ve ragdoll'u sabit irtifada tutmak — görsel olarak zayıf, kod maliyeti var; (b) uçanı "süzülen" sabit menzilciye çevirmek (`Skeleton_Mage` + `Spellcast_Raise`) — ama o zaman Kemik Çağırıcı ile aynı silueti paylaşır, önerilmez. Birinci yol tercih edilir.

---

## 1. Kül Yarasası — Uçan

| | |
|---|---|
| **Rol** | Uçan |
| **Model** | `quaternius/UltimateMonsters_glb/Glub.glb` — 2.528 poligon, 8 animasyon (kaynak: `catalog.md`) |
| **Animasyonlar** | `Flying_Idle` (daire), `Fast_Flying` (dalış), `Headbutt` (vuruş), `HitReact`, `Death` |
| **Arketip eşlemesi** | Runner + uçuş (sabit irtifa ~2,2 m; dalış sonrası yerde 1,2 sn sersemleme) |
| **Davranış (tek satır)** | Omuz hizasında daire çizer, 6 saniyede bir kanatlarını kapatıp `Headbutt` ile dalar ve tekrar yükselir. |
| **Biyomlar** | Küllü Katedral, Yüzen Kemik Köprüleri, Zaman Çöküğü |
| **Zorluk** | Erken–Orta (kat 1–9) |
| **Tehdit** | Yatay giden Ağır Gülle ve yerden atılan mızrak çoğu zaman altından geçer; dalış arkadan gelince görüş dışında kalır; 2–3 tanesi aynı anda dalınca parry penceresi daralır. |
| **Karşılık** | Dalış anında zamanlı **parry** dalışı yansıtır, yarasa duvara/sütuna çarpar (ragdoll çarpma hasarı). **Sessiz Mızrak**'ın Çekim mührü onu havadan yere indirir (çekim uçanlara da uygulanmalı). **Şok Dalgası** alçak dalışta yere serer. **Kıyamet Güllesi** havadayken boşa gider. |
| **Tek tema** | Gövde en koyu bazalt `bgDeep` `#050406`, kanat kemikleri bronz `#a47c53`; tek rün: iki göz kan kırmızısı `#d92638` (Kan) — `catalog.md` tema tablosuyla aynı. |

## 2. Süzülen Kâhin — Uçan / menzilli

| | |
|---|---|
| **Rol** | Uçan (menzilli) |
| **Model** | `quaternius/UltimateMonsters_glb/Ghost Skull.glb` — 3.144 poligon, 8 animasyon (kaynak: `catalog.md`) |
| **Animasyonlar** | `Flying_Idle` (asılı duruş), `Fast_Flying` (yana kayma), `Headbutt` (yakın dalış), `HitReact`, `Death` |
| **Arketip eşlemesi** | Caster + uçuş |
| **Davranış (tek satır)** | 2,5 m irtifada asılı kalır, 4 saniyede bir üç okla yelpaze atar; yaklaşan oyuncuya `Headbutt` ile dalar. |
| **Biyomlar** | Yüzen Kemik Köprüleri, Zincirli Mahzen, Zaman Çöküğü |
| **Zorluk** | Orta (kat 4–9) |
| **Tehdit** | Melee ve yatay büyüler ıskalar; dar kemik köprüsünde üçlü yelpaze kaçış bırakmaz; arbaletçiyle çapraz ateş kurar. |
| **Karşılık** | Okları zamanlı **parry** geri yansıtır (Avcı'nın mermisi gibi parry edilebilir). **Sessiz Mızrak** Çekim ile yere indirir, Buz işareti hızını yarıya düşürür. **Şok Dalgası** 2,5 m altındayken kanadını kırar. **Kıyamet Güllesi** havadayken harcanmaz. |
| **Tek tema** | Kanat ve gövde `panel2` `#1b1520`, kanat kemikleri bronz `#a47c53`, kafatası kemik `#d4ccb8`; tek rün: göz çukurları ve avuç içi buz mavisi `#5ef2ff` (Buz) — `catalog.md` tema tablosuyla aynı. |

## 3. Rün Fıçısı — Patlayan

| | |
|---|---|
| **Rol** | Patlayan |
| **Model** | `quaternius/ModularDungeons_glb/Barrel.glb` — 1.384 poligon, animasyon yok (demir çemberli ahşap fıçı; zaten koyu palet) |
| **Animasyonlar** | Yok — hareket fizikle: kısa zıplama/yuvarlanma; patlama anında rün çatlağı büyür |
| **Arketip eşlemesi** | Bomber (ragdoll değil, fırlatılabilir obje gövdesi) |
| **Davranış (tek satır)** | Kısa zıplamalarla oyuncuya yuvarlanır, 1,2 saniyelik rün yanıp sönmesinden sonra 3 m yarıçaplı kor patlaması yapar; ölünce de patlar. |
| **Biyomlar** | Zincirli Mahzen, Asit Kuyusu, Küllü Katedral |
| **Zorluk** | Erken (kat 1–3) |
| **Tehdit** | Dar köşede patlama ciddi hasar verir; yakın dövüşte öldürmek fünyeyi anında tetikler; iki fıçı arka arkaya gelirse patlama zinciri oluşur. |
| **Karşılık** | Tek vuruşla yönü değişir: **Kıyamet Güllesi** iter, **Sessiz Mızrak**'ın Buz işareti yuvarlanmayı yarı hıza düşürür, Çekim sürükler. Fırlatılabilir obje olarak kapılıp düşmanların içine atılabilir (GDD obje fırlatma). Patlama anı parry ile kesilmez; mesafe alınır. |
| **Tek tema** | Ahşap `#291510`, demir çemberler `#0f0d17`, model kendi koyu tonunda; tek rün: çember aralarındaki çatlaklarda ve fünye yanıp sönmesinde kor `#ff6429` (Ateş). |

## 4. Kırağı Kristali — Patlayan (buz mayını)

| | |
|---|---|
| **Rol** | Patlayan |
| **Model** | `quaternius/UltimateRPG_glb/Crystal2.glb` — 116 poligon, animasyon yok (patlama sonrası için kırık varyant `Crystal2_Damaged.glb`, 72) |
| **Animasyonlar** | Yok — çatlak parlaması ve patlama ölçek/VFX ile |
| **Arketip eşlemesi** | Bomber (sabit mayın; ragdoll yok) |
| **Davranış (tek satır)** | Zeminden ya da sütun dibinden yükselir; oyuncu 2,5 m'ye girince 0,8 saniye çatlar ve 3 m'lik kırağı patlamasıyla Frost işareti (hız ×0,5) bırakır. |
| **Biyomlar** | Donmuş Çan Kulesi, Zaman Çöküğü |
| **Zorluk** | Orta (kat 4–9) |
| **Tehdit** | Karanlıkta yalnız çatlakları parlar; patlama hasarı düşük ama yavaşlatma arbaletçi ve suikastçının işini kolaylaştırır; buzlu zeminde kaçış daralır. |
| **Karşılık** | Uzaktan vur (**İnce Mızrak** ya da **Kıyamet Güllesi**) → erken patlar ve çevresindeki düşmanlara Frost verir. Ateş işareti kristali eritir; **Termal Şok** (Ateş ↔ Buz istisna çifti) patlamayı söndürür. Parry edilmez, alan hasarı olduğu için mesafe korunur. |
| **Tek tema** | Taban bazalt `#0b090e`, çevresindeki taş kenar bronz `#a47c53`, kristalin kendisi tek rün: buz mavisi `#5ef2ff` (Buz; Süzülen Kâhin ile aynı, ikisi de buz). |

## 5. Mezar Muhafızı — Kalkanlı

| | |
|---|---|
| **Rol** | Kalkanlı |
| **Model** | `kaykit/KayKit_Skeletons/characters/Skeleton_Warrior.glb` — 5.934 poligon, 95 animasyon. Ekipman: `kaykit/KayKit_Skeletons/items/Skeleton_Shield_Large_A.gltf` (626), `kaykit/KayKit_Skeletons/items/Skeleton_Axe.gltf` (534) |
| **Animasyonlar** | `Skeletons_Awaken_Floor` (çıkış), `Idle_Combat`, `Walking_A`, `Blocking` (kalkan siperinde yürüyüş), `Block_Hit`, `Block_Attack` (kalkan itişi), `1H_Melee_Attack_Chop` (balta), `Hit_A`, `Death_A` |
| **Arketip eşlemesi** | Shielder (mevcut; kalkan canı 70 → 90 önerilir) |
| **Davranış (tek satır)** | Kalkanı önde yavaş yürür, kalkanı kırılana kadar önden gelen hasarın %75'ini emer ve arkasındaki arbaletçi/çağırıcıyı siper eder. |
| **Biyomlar** | Zincirli Mahzen, Küllü Katedral, Yüzen Kemik Köprüleri |
| **Zorluk** | Orta (kat 4–9) |
| **Tehdit** | Önünden büyü atmak boşa gider; kalkan kırılınca `Block_Attack` ile oyuncuyu duvara sıkıştırır; arkasındaki menzillilere ulaşmak için önce onu aşmak gerekir. |
| **Karşılık** | **Asit işareti** kalkan hasarını ×1,5 yapar (kodda zaten var, `EnemyRagdoll.TakeHit`). Yandan/arkadan vurmak kalkanı atlar (ön açısı şartı). `Block_Attack` anını **parry**'lemek kalkanı açar ve 1,4 saniye sersemletir. **Bash** ile yandan girip arkasına geçilir. |
| **Tek tema** | Kemik gövde `#d4ccb8`, kalkan ve balta paslı bronz `#a47c53` (kenar `#d8b184`); tek rün: kalkan göbeğindeki yemin mührü ve gözler altın `#ffd97d` (Işık). |

## 6. Kemik Arbaletçisi — Menzilli

| | |
|---|---|
| **Rol** | Menzilli |
| **Model** | `kaykit/KayKit_Skeletons/characters/Skeleton_Minion.glb` — 5.288 poligon, 95 animasyon. Ekipman: `kaykit/KayKit_Skeletons/items/Skeleton_Crossbow.gltf` (584), isteğe bağlı `Skeleton_Quiver.gltf` (335) |
| **Animasyonlar** | `Idle_Combat`, `Walking_A`, `1H_Ranged_Aiming` (nişan), `1H_Ranged_Shoot` (atış), `1H_Ranged_Reload` (şarjör), `Dodge_Backward` (geri sıçrama), `Unarmed_Melee_Attack_Kick` (köşeye sıkışınca), `Hit_A`, `Death_A` |
| **Arketip eşlemesi** | Caster (mermi `EnemyProjectile`; yavaş orb yerine düz ve hızlı ok) |
| **Davranış (tek satır)** | En uzak köşede durur, 1,1 saniye nişan alıp ince bir rün çizgisi bıraktıktan sonra düz uçan bir arbalet oku atar; oyuncu 3 m'ye yaklaşınca geri sıçrar. |
| **Biyomlar** | Küllü Katedral, Zincirli Mahzen, Donmuş Çan Kulesi |
| **Zorluk** | Erken–Orta (kat 1–9) |
| **Tehdit** | Avcı'nın yavaş orbundan farklı olarak hızlı ve düz gider; nişan çizgisi oyuncunun kaçış hattını keser; muhafızın arkasından güvenle ateş eder. |
| **Karşılık** | Nişan çizgisi görünür; tam atış anında **parry** oku geri yansıtır ve arbaletçiyi 1,5 saniye sersemletir. **Sessiz Mızrak**'ın Çekim mührü onu öne çeker ve nişanı bozar. **Kıyamet Güllesi** duvara/sütuna yapıştırır. |
| **Tek tema** | Kemik gövde `#d4ccb8`, arbalet ve sadağın ahşabı `#291510`, metal uçlar bronz `#a47c53`; tek rün: nişan izi ve ok ucu soluk nane yeşili `#a8f0c6` (Rüzgar). |

## 7. Kemik Çağırıcı — Çağıran

| | |
|---|---|
| **Rol** | Çağıran |
| **Model** | `kaykit/KayKit_Skeletons/characters/Skeleton_Mage.glb` — 4.588 poligon, 95 animasyon. Ekipman: `kaykit/KayKit_Skeletons/items/Skeleton_Staff.gltf` (1.519) |
| **Animasyonlar** | `Idle_Combat`, `Walking_A`, `Spellcast_Raise` (asa kaldırma, telegraph), `Spellcast_Summon` (2,2 sn çağırma kanalı), `Hit_A`, `Death_A`, `Skeletons_Awaken_Floor` (çağrılanların çıkışı) |
| **Arketip eşlemesi** | Caster + çağırma kanalı |
| **Davranış (tek satır)** | Savaşın arkasında durup 2,2 saniyelik `Spellcast_Summon` kanalıyla zeminden 2 Kemik Sürüsü askeri çıkarır; kanal sırasında gövdesi kırılgandır. |
| **Biyomlar** | Yüzen Kemik Köprüleri, Zincirli Mahzen, Zaman Çöküğü |
| **Zorluk** | Orta–Geç (kat 4+) |
| **Tehdit** | Öldürülmezse sahadaki sürü katlanır; muhafız ve arbaletçi onu korurken sürekli baskı yapar. Çağırdığı iskeletler ölünce çöker, bu yüzden onu hedef almak sürüyü de bitirir. |
| **Karşılık** | Kanal sırasında tek vuruş kanalı keser (stun) — öncelikli hedef. **Sessiz Mızrak**'ın Çekim mührü onu öne çeker, Frost hızını yarıya indirip kanalı uzatır. **Kıyamet Güllesi** duvara/sütuna yapıştırır (duvar hasarı). **Şok Dalgası** kanalı keser. |
| **Tek tema** | Kemik gövde `#d4ccb8`, cübbe `#141018`, asa bronz `#a47c53`; tek rün: asa başındaki kafatası ve gözler soluk kemik `#d4ccb8` (Kemik). Çağırdığı sürü aynı rengi taşır. |

## 8. Kemik Sürüsü — Sürü

| | |
|---|---|
| **Rol** | Sürü |
| **Model** | `kaykit/KayKit_Skeletons/characters/Skeleton_Minion.glb` — 5.288 poligon, 95 animasyon; 3–4 kopya (ağırlık bütçesi için üst sınır 4) |
| **Animasyonlar** | `Spawn_Ground_Skeletons` / `Skeletons_Awaken_Floor` (zeminden çıkış), `Running_A`, `1H_Melee_Attack_Slice_Horizontal` (ya da silahsız `Unarmed_Melee_Attack_Punch_A`), `Hit_A`, `Death_A` |
| **Arketip eşlemesi** | Runner (sürü hâlinde; tek tek zayıf, seri sersemletme) |
| **Davranış (tek satır)** | Zeminden 3–4'lü grup hâlinde fışkırır, yandan kuşatıp kısa pençe atar ve kaçış yönünü kapatır. |
| **Biyomlar** | Zincirli Mahzen, Yüzen Kemik Köprüleri, Küllü Katedral (ikinci döngü) |
| **Zorluk** | Erken (kat 1–3) |
| **Tehdit** | Tek tek önemsiz ama etrafı sarınca parry tek birine çalışır, diğerleri arkadan vurur; dar köprüde iterek düşürür. |
| **Karşılık** | **Şok Dalgası** hepsini aynı anda devirir; **Kıyamet Güllesi** bowling gibi duvara savurur (domino etkisi); **Zincirleme** mührü hepsini birbirine bağlar (hasar paylaşımı); **Girdap Küresi** toplayıp tek noktada patlatır; **Bash** ile kalabalıktan çıkılır. |
| **Tek tema** | Kemik gövde `#d4ccb8`, koyu demir bilek zırhları `#0f0d17`, bronz kemer `#a47c53`; tek rün: gözler soluk kemik `#d4ccb8` (Kemik — Çağırıcı'nın izi). |

## 9. Küf Anası — Çağıran (elit)

| | |
|---|---|
| **Rol** | Çağıran (mini-boss / elit) |
| **Model** | `quaternius/UltimateMonsters_glb/Mushroom King.glb` — 6.044 poligon, 14 animasyon; çağırdığı: `quaternius/UltimateMonsters_glb/Mushnub.glb` — 1.248 poligon, 9 animasyon (kaynak: `catalog.md`) |
| **Animasyonlar** | Küf Anası: `Idle`, `Walk`, `Run`, `Weapon` (asa ile spor atışı), `Wave` (çağırma), `HitReact`, `Death`. Mushnub: `Idle`, `Walk`, `Jump`, `Bite_Front`, `HitRecieve`, `Death` |
| **Arketip eşlemesi** | Brute + çağırma (yavaş gövde, menzil sporu, %60 canın altında çağırma) |
| **Davranış (tek satır)** | Kuyunun ortasında durup `Weapon` ile asit sporu fırlatır; canı %60'a inince `Wave` yapıp 3 Mushnub çağırır, onlar ölünce 2 m asit bulutu bırakır. |
| **Biyomlar** | Asit Kuyusu (kat 5 ve 11; Asit Kolosu odasında eşlikçi), Zaman Çöküğü (geç) |
| **Zorluk** | Orta–Geç (kat 4+) |
| **Tehdit** | Asit sporu isabet ederse Acid işareti (saniyede 3,5 hasar) ve zemin 3 saniye asitli kalır; çağırdığı Mushnub'lar ölünce patlar, oyuncuyu patlama zincirine sokar. |
| **Karşılık** | Asa kaldırma anı parry'ye uygun değil; sporu havada ateşle yakmak (**Termal Şok**) ya da yandan kaçmak gerekir. **Sessiz Mızrak** donduğunda (Frost) atış yavaşlar. `Wave` anında sırtı açık: **Kıyamet Güllesi** ile duvara/sütuna yapıştırılır. Mushnub'ları ölmeden **Şok Dalgası** ile Küf Anası'ndan uzağa it, patlamaları boşa gitsin. |
| **Tek tema** | Gövde `panel` `#141018`, taç ve asa bronz `#d8b184`, şapka benekleri ve gözler asit yeşili `#8ef02c` (Asit) — `catalog.md` tema tablosuyla aynı. Mushnub: gövde `panel2` `#1b1520`, vurgu bronz `#a47c53`, gözler `#8ef02c`. |

## 10. Zincir Yüzbaşısı — Elit

| | |
|---|---|
| **Rol** | Elit |
| **Model** | `kaykit/KayKit_Adventurers/characters/Knight.glb` — 6.952 poligon, 76 animasyon (zırh dokusu bazalt + bronza boyanır). Ekipman: `kaykit/KayKit_Adventurers/items/sword_1handed.gltf` (300) ya da `quaternius/MedievalWeapons_glb/Sword_Big.glb` (830) |
| **Animasyonlar** | `Idle`, `Walking_A`, `Running_A`, `Blocking`, `Block_Hit`, `Block_Attack`, `1H_Melee_Attack_Chop`, `2H_Melee_Attack_Slice` (geniş kesme), `Dodge_Forward`, `Hit_A`, `Hit_B`, `Death_A` |
| **Arketip eşlemesi** | Shielder / Brute karışımı; %50 canda 2 zırh plakası kırılır (boss zırh parçası mantığı) |
| **Davranış (tek satır)** | Ağır adımlarla yaklaşır, hafif büyüleri `Blocking` ile karşılar, açık görünce geniş `2H_Melee_Attack_Slice` atar; canı yarıya inince zırh plakaları kırılıp hızlanır. |
| **Biyomlar** | Zincirli Mahzen, Küllü Katedral, Zaman Çöküğü |
| **Zorluk** | Geç (kat 10+) |
| **Tehdit** | Mini-boss gibi oynanır: önden gelen darbeleri bloklar, geniş kesme kaçış alanını daraltır; yanına arbaletçi konduğunda baskı altında kalınır. |
| **Karşılık** | Geniş kesmeyi **parry**'lemek en iyi yol (şok dalgası sersemletir, plakalar açılır). **Kıyamet Güllesi**'nin ağır kütlesi bloğu kırar ve duvara yapıştırır. **Asit işareti** zırh hasarını çözer. **Sessiz Mızrak** donduğunda 2 saniyelik serbest vuruş penceresi açar. |
| **Tek tema** | Zırh bazalt `#141018`–`#2c2024`, kenarlar ve tokalar paslı bronz `#a47c53` (açık `#d8b184`); tek rün: miğfer siperi ve kılıç çentiği soluk leylak `#e6b8ff` (Zaman). |

## 11. Sessiz Suikastçı — Elit

| | |
|---|---|
| **Rol** | Elit |
| **Model** | `kaykit/KayKit_Adventurers/characters/Rogue_Hooded.glb` — 6.035 poligon, 76 animasyon (kumaş koyu boşluk moruna boyanır). Ekipman: `kaykit/KayKit_Adventurers/items/dagger.gltf` (172) |
| **Animasyonlar** | `Idle`, `Running_A`, `Dualwield_Melee_Attack_Stab`, `Dualwield_Melee_Attack_Slice`, `Dodge_Backward`, `Throw` (hançer fırlatma), `Hit_A`, `Death_A` |
| **Arketip eşlemesi** | Runner + ışınlanma (Zaman Hükümdarı'nın blink kodu gibi) |
| **Davranış (tek satır)** | Duman içinde kaybolur, oyuncunun arkasında 1,5 m'de belirir; 0,6 saniyelik çift hançer telegraph'ından sonra saldırır, uzaktaysa `Throw` ile hançer atar. |
| **Biyomlar** | Zaman Çöküğü, Zincirli Mahzen, Donmuş Çan Kulesi |
| **Zorluk** | Orta–Geç (kat 4+) |
| **Tehdit** | Önden parry'ye alışkın oyuncuyu arkadan yakalar; hançer fırlatması hızlıdır ve dikkat dağıtır; kalabalıkta nereden geldiği zor okunur. |
| **Karşılık** | Belirme anında kısa rün parlaması ve ses ipucu verilir; arkaya dönünce **Şok Dalgası** görünmezken de alan hasarı işler. Saldırıyı **parry** yansıtır. **Sessiz Mızrak** Çekim ile yakına çeker, Frost kaçışını keser. **Girdap Küresi** alanındayken görünmezliği bozulur. |
| **Tek tema** | Kumaş ve pelerin bazalt `#0b090e`–`#141018`, hançer kabzası bronz `#a47c53`; tek rün: kapüşon içindeki gözler ve hançer kenarı boşluk menekşesi `#a65eff` (Boşluk). |

---

## Biyom × tür matrisi

Yeni türlerin biyomlara dağılımı (mevcut 5 düşman ve boss'lar her biyomda kendi kurallarıyla devam eder):

| Biyom | İlk döngü | Erken | Orta | Geç |
|---|---|---|---|---|
| Küllü Katedral | kat 1 | Rün Fıçısı, Kemik Sürüsü, Kemik Arbaletçisi | Kül Yarasası, Mezar Muhafızı | Zincir Yüzbaşısı |
| Zincirli Mahzen | kat 2 | Rün Fıçısı, Kemik Arbaletçisi, Kemik Sürüsü | Mezar Muhafızı, Kemik Çağırıcı, Süzülen Kâhin | Sessiz Suikastçı, Zincir Yüzbaşısı |
| Donmuş Çan Kulesi | kat 3 | Kemik Arbaletçisi | Kırağı Kristali, Sessiz Suikastçı | — |
| Yüzen Kemik Köprüleri | kat 4 | Kemik Sürüsü | Mezar Muhafızı, Kemik Çağırıcı, Süzülen Kâhin, Kül Yarasası | — |
| Asit Kuyusu | kat 5 | Rün Fıçısı | Küf Anası | Küf Anası (eşlikçi) |
| Zaman Çöküğü | kat 6 | — | Kül Yarasası, Kırağı Kristali | Kemik Çağırıcı, Sessiz Suikastçı, Süzülen Kâhin, Zincir Yüzbaşısı, Küf Anası |

Donmuş Çan Kulesi'nin tek uçan adayı `Wasp.glb` (Kırağı Arısı) olarak yedekte durur; istenirse Donmuş Çan Kulesi'ne ikinci uçan olarak eklenir.

## Karşılık özeti — hangi araç hangi türe

| Oyuncu aracı | İşe yaradığı türler |
|---|---|
| **Parry (zamanlı blok)** | Kül Yarasası dalışı, Süzülen Kâhin okları, Kemik Arbaletçisi oku, Mezar Muhafızı `Block_Attack`, Zincir Yüzbaşısı geniş kesme, Sessiz Suikastçı çift hançer |
| **Kıyamet Güllesi** (iter, duvara yapıştırır) | Kemik Sürüsü, Mezar Muhafızı (kalkanı iter), Kemik Çağırıcı, Zincir Yüzbaşısı (bloğu kırar), Küf Anası, Rün Fıçısı (yön değiştirir) |
| **Sessiz Mızrak** (çeker, dondurur) | Uçanları yere indirir (Kül Yarasası, Süzülen Kâhin); Kemik Arbaletçisi ve Kemik Çağırıcı'yı öne çeker; Sessiz Suikastçı'yı yavaşlatır; Rün Fıçısı'nı yavaşlatır |
| **Şok Dalgası** | Kemik Sürüsü (hepsi), Sessiz Suikastçı'nın belirmesi, Kemik Çağırıcı kanalı, Süzülen Kâhin'in kanadı |
| **Asit işareti** | Mezar Muhafızı ve Zincir Yüzbaşısı'nın kalkan/zırh katmanı (kalkan hasarı ×1,5) |
| **Ateş / Termal Şok** | Kırağı Kristali'ni eritir, Küf Anası'nın sporunu havada yakar |
| **Bash (ağır atılma)** | Mezar Muhafızı'nın yanına girip arkasına geçmek, Kemik Sürüsü'nden çıkmak |
| **Obje kap / fırlat** | Rün Fıçısı'nı düşmanların içine atmak |
| **Girdap Küresi** | Kemik Sürüsü'nü toplamak, Sessiz Suikastçı'nın görünmezliğini bozmak |
| **Zincirleme mührü** | Kemik Sürüsü'nü birbirine bağlamak |

## Sahne bütçesi

`catalog-props.md` notu: 5k üzeri tek parça mobilde çok kullanılmamalı, aynı anda 3–5 KayKit iskeleti uygun. Bu listeye göre önerilen eşzamanlılık:

| Tür | Gövde | Eşlikçi parçalar | Toplam | Aynı anda en fazla |
|---|---:|---|---:|---:|
| Kül Yarasası | 2.528 | — | 2.528 | 3 |
| Süzülen Kâhin | 3.144 | — | 3.144 | 2 |
| Rün Fıçısı | 1.384 | — | 1.384 | 3 |
| Kırağı Kristali | 116 | — | 116 | 6 |
| Mezar Muhafızı | 5.934 | kalkan 626 + balta 534 | 7.094 | 2 |
| Kemik Arbaletçisi | 5.288 | arbalet 584 (+ sadak 335) | 5.872–6.207 | 2 |
| Kemik Çağırıcı | 4.588 | asa 1.519 | 6.107 | 1 |
| Kemik Sürüsü | 5.288 × 3–4 | — | 15.864–21.152 | 1 grup |
| Küf Anası | 6.044 | 3 × Mushnub 1.248 | 9.788 | 1 |
| Zincir Yüzbaşısı | 6.952 | kılıç 300 | 7.252 | 1 |
| Sessiz Suikastçı | 6.035 | hançer 172 | 6.207 | 1 |

## İçe alma notları

- **KayKit karakterleri (GLB):** Skeletons ve Adventurers paketlerinin FBX ikizleri (~90–100 MB oldukları için) indirilmedi; Unity'nin yerleşik alıcısı GLB açmaz. Bu yüzden glTFast eklenmeli ya da Blender'dan FBX'e çevrilmeli (`catalog-props.md` → "Klasör düzeni" notu). Ekipman `.gltf` dosyaları ayrı `textures/skeleton_texture.png` ister.
- **Quaternius GLB'leri:** `Barrel.glb` ve `Crystal2.glb` yalnız GLB; aynı yol izlenir. `catalog.md` modellerinin FBX ikizleri hazır: `UltimateMonsters_fbx/Glub/Glub.fbx`, `UltimateMonsters_fbx/Ghost Skull/Ghost_Skull.fbx`, `UltimateMonsters_fbx/Mushroom King/MushroomKing.fbx`, `UltimateMonsters_fbx/Mushnub/Mushnub.fbx`, `AnimatedEnemies_fbx/Wasp/Wasp.fbx`.
- **Animasyon adları:** KayKit'te öneksiz (`Blocking`, `1H_Ranged_Shoot` gibi); Quaternius'ta GLB içinde önekli (`CharacterArmature|Flying_Idle`, `WaspArmature|Wasp_Flying`). Unity'de klip adı olarak son parçayı almak yeterli.
- **Glow malzemesi:** KayKit iskeletlerinde "Glow" malzemesi rün rengi için doğrudan emissive verilebilir; Quaternius Ultimate Monsters modelleri düz renkli materyaldir, `baseColor` değerleri yukarıdaki bazalt/bronz/rün tonlarına çevrilir.

## Sonraki adımlar (kod tarafı — bu dokümanın dışı)

- Mevcut 5 arketipin üstüne davranış bayrağı eklemek yeterli: **uçuş** (sabit irtifa, yerde sersemleme), **çağırma kanalı**, **sabit mayın**, **ışınlanma**. Yeni `EnemyArchetype` değeri şart değil.
- Uçanlar için ragdoll yerine hafif gövde önerilir; parry sonrası yere düşüş mevcut `StunTimer` akışıyla uyumlu.
- Çağırıcı ve Küf Anası, çağırdıkları için `Skeletons_Awaken_Floor` / `Spawn_Ground_Skeletons` (KayKit) ve Mushnub için `Idle`/`Walk`/`Death` kliplerini kullanır.
- Rün Fıçısı ragdoll değil, fırlatılabilir obje gövdesi; patlama için mevcut `EnemyAI.BomberExplode` yardımcısı yeniden kullanılabilir.

## Kaynaklar

- `docs/models/catalog-props.md` — KayKit + Quaternius arena/karakter kataloğu (550 model; poligon, animasyon, lisans).
- `docs/models/catalog.md` — Quaternius yaratık kataloğu (Ultimate Monsters, Animated Enemies) ve "Tema giydirme" tablosu; uçan türlerin (Glub, Ghost Skull) ve Küf Anası/Mushnub'un kaynağı.
- `docs/GDD.md` — aktif ragdoll, duvar/sütun çarpma hasarı, parry/şok dalgası, obje fırlatma, `[ÖZ]+[FORM]+[MÜHÜR]`, Kıyamet Güllesi ve Sessiz Mızrak.
- `docs/ui-mockups/palette.json` — bazalt, bronz, altın ve 12 öz rün rengi.
- `unity/Assets/Scripts/Enemies/EnemyRagdoll.cs` — `EnemyArchetype`, `BossKind`, kalkan/Asit ×1,5 kuralı, işaretler (Burn, Frost, Acid, Bone, Void, Time...).
- `unity/Assets/Scripts/Enemies/EnemyAI.cs` — Caster mermisi (parry edilebilir), Bomber fünyesi, boss davranışları.
