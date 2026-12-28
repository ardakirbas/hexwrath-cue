# Hexwrath — düşman modeli adayları

## Kısa karar

- **Önce gösterilen şeyin ne olduğunu doğrula.** `EnemyKinds.cs` içindeki temel Runner, Brute, Caster, Shielder ve Bomber tanımlarında model ataması yok; `RunManager.cs` bazı durumlarda Runner, Caster ve Brute doğuruyor. Bunlar model yükleme hatası olmadan da prosedürel gövde olarak görünebilir. Ayrıca `EnemyRagdoll.AttachModel`, atanmış `Resources/Models/<ad>` yüklenemezse kutu/küre fizik gövdesini görünür bırakıyor; yüklenirse fizik parçalarının renderer’larını kapatıyor. 125/127/132. karelerde hangi durumun görüldüğü APK’da tür, log ve renderer kontrolüyle doğrulanmalı. Yeni paket de atanmaz/yüklenemezse aynı sonuç çıkar.
- **Görsel yön için en güçlü yeni aday:** **Quaternius Bestiary Standard + ayrı ücretsiz animasyonlar.** Aşağıdaki E, iki parçalı ve retarget gerektiren **koşullu** adaydır; hazır animasyonlu paket olarak sayılmamıştır. Ücretsiz örnek yalnız Imp ve Puglin’dir, vitrin görselindeki tüm yaratıklar değil.
- **Hayvansı / yaratık açığı için:** **Fantasy Creatures** içinden kurt ve örümceği prototiple. Ayrı, Generic rig’leri ve kamera/kalite farkı nedeniyle entegrasyonu KayKit’ten zahmetli.
- **4 teknik aday:** A–D, doğrudan rig ve en az idle + yürüyüş + saldırı içeren, ticari kullanıma açık seçeneklerdir. A–B proje içinde zaten var, D ise özellikle bloklu silüeti nedeniyle Arda’nın geri bildirimine zayıf cevap verir. Yani dördünü de eşdeğer, sorunsuz yeni çözüm diye sunmak doğru olmaz. E–F ayrıca denemeye değer, ama animasyonları ayrı alınması gerektiğinden bu dört adaya dahil değil.
- **Öneri: hibrit, ağırlık yeni modelde.** Önce fallback kontrolü; sonra aynı odada Bestiary’den bir Imp + Fantasy Creatures’tan bir yaratık + mevcut Mushnub’un seçici iyileştirmesini eşit ışıkta karşılaştır. KayKit’i yalnızca uygun rollerde tut; bütün düşmanları birkaç plaka/ışıma ile kurtarmaya çalışma. Karar Arda/Ordis’te.

## A — KayKit Character Pack: Skeletons

![İskelet savaşçı](A_kaykit_skeleton_warrior.png)
![İskelet büyücü](A_kaykit_skeleton_mage.png)

- **Yapımcı / lisans:** Kay Lousberg; **CC0 1.0**, ticari kullanım serbest, atıf zorunlu değil. [İçerik ve indirme](https://kaylousberg.itch.io/kaykit-skeletons) · [animasyon listesi](https://kaylousberg.com/game-assets/characters-skeletons) · [CC0 metni](https://creativecommons.org/publicdomain/zero/1.0/).
- **Ücretsiz içerik:** 4 iskelet: Minion, Rogue, Warrior, Mage; silah ve ekipman var. Golem ve Necromancer ücretli Extra’dadır.
- **Üçgen / karakter:** projedeki GLB’lerde Mage **4.588**, Minion **5.288**, Rogue **5.278**, Warrior **5.934**; bunlar üçgen sayılarıdır, toplam paket boyutu değildir.
- **Animasyon:** mevcut GLB’lerde karakter başına **95 klip**: idle, walking, running; 1H/2H/çift silah saldırıları, Hit_A/B, Death_A/B/C, Spellcast_Shoot/Raise/Charge/Summon, blok ve uyanış. Ağır saldırıya en yakın 2H ve sıçrayarak saldırı var; ayrı “heavy attack” adı doğrulanmadı. Yeni [ücretsiz Character Animations](https://kaylousberg.itch.io/kaykit-character-animations) sayfası 161 animasyon belirtir; sürümler ve rig tipleri farklıdır, mevcut GLB’de 161 olduğu varsayılmamalı.
- **Biçim / Unity:** FBX, glTF/GLB. Bu proje zaten Skeleton_Mage/Minion/Warrior GLB’lerini kullanıyor. `com.unity.cloud.gltfast` manifestte var; eklemeler için klip adları, malzeme ve ölçek kontrolü gerekir.
- **Dürüst uyum:** Silüetleri mevcut kutu/küreden daha okunur; ancak kafalar büyük ve stil şirin. **Yeni keşif değil**, zaten mevcut; koyu malzeme ve zırh düzenlemesiyle destek seçeneği. [Görsel kaynağı](https://kaylousberg.com/game-assets/characters-skeletons).

## B — KayKit Character Pack: Adventurers

![Şövalye](B_kaykit_adventurers_knight.png)

- **Yapımcı / lisans:** Kay Lousberg; **CC0 1.0**, ticari kullanım serbest, atıf zorunlu değil. [İçerik ve indirme](https://kaylousberg.itch.io/kaykit-adventurers) · [ücretsiz animasyonlar](https://kaylousberg.itch.io/kaykit-character-animations).
- **Ücretsiz içerik:** 5 model: Barbarian, Knight, Mage, Rogue, Rogue_Hooded. İnsan, kapüşonlu, büyücü ve zırhlı düşman rollerinde kullanılabilir. Extra’daki üç ek karakter ücretsiz beşe dahil değil.
- **Üçgen / karakter:** mevcut GLB’ler: Barbarian **6.543**, Knight **6.952**, Mage **5.683**, Rogue **6.377**, Rogue_Hooded **6.035**.
- **Animasyon:** mevcut GLB’lerde **76 klip/model**: idle, walking, running, 1H/2H/çift silah saldırıları, Hit_A/B, Death_A/B, büyü atma ve blok. Ağır saldırı için 2H örnekleri kullanılabilir; özel heavy adı doğrulanmadı. Daha yeni ayrı animasyon paketi retarget/klip eşlemesi ister.
- **Biçim / Unity:** FBX, glTF/GLB. `Knight` ve `Rogue_Hooded` zaten aktif türlerde kullanılıyor; mevcut `EnemyModelRig` klip adlarıyla çalışıyor.
- **Dürüst uyum:** Silah, pelerin ve zırh okunaklı; ama iri kafa/chibi oranları grimdark beklentisine ters düşebilir. Tam bir yeni çözüm değil. [Görsel kaynağı](https://kaylousberg.com/game-assets/characters-adventurers).

## C — Fantasy Creatures: 26 rigged and animated

![Örümcek çeşitleri](C_fantasy_creatures_spider.png)
![Kurt çeşitleri](C_fantasy_creatures_wolf.png)

- **Yapımcı / lisans:** algumacoisaqq; **CC0 1.0**, ticari kullanım serbest, atıf zorunlu değil. Model, doku ve animasyonlar yazar beyanına göre yapay zekâ destekli kodla oluşturulmuş. [Paket, teknik liste ve indirme](https://algumacoisaqq.itch.io/fantasy-creatures-wolf-giant-rat-spider-wasp-centipede/purchase) · [ayrıntılı kaynak sayfası](https://algumacoisaqq.itch.io/fantasy-creatures-wolf-giant-rat-spider-wasp-centipede).
- **İçerik:** sayfa **26 rigli/animasyonlu yaratık** bildiriyor: kurt, zombi kurt, warg, dev fare, dev yarasa, örümcek, yavru örümcek, örümcek kraliçesi, dev sülük, balçık, ejderha, hidra ve diğer hayvanlar. Köpek/örümcek türleri yeni düşman rolü olarak aday; mantar veya insansı yaratık paketi değil.
- **Üçgen örnekleri:** kurt **4.851**, zombi kurt **5.076**, warg **7.072** (+ koşumlu sürüm **1.868**), örümcek **5.012**, yavru örümcek **1.996**, kraliçe **6.796**, dev yarasa **5.080**. Ejderha **29.710 + 1.198** ve hidra **40.366 + 2.508**; bunlar mobilde özellikle ağır adaylar.
- **Animasyon:** kurtta **12**: idle, panting idle, walk, trot, run, bite, lunge, threat, howl, hit, death, get up. Örümcekte **10**, bacak saldırısı ve ağ püskürtme dahil; tam ad listesi belirtilmemiş. Dev yarasada **7**: idle, hover, fly, dive, screech, hit, death; yürüyüş yerine uçuş. Özel büyü ve ağır saldırı listesi belirtilmemiş; ateş püskürten ejderhada ayrıca fire breath var.
- **Biçim / Unity:** FBX+PNG veya Unity paketi; kaynak sayfası Unity **6 (6000.3) URP**, Generic rig, LOD yok diyor. FBX’ler klip başına ayrı; mevcut `Resources.LoadAll` model-yerleşimine göre klipleri bağlamak, adları eşlemek ve kök hareketini denemek gerekir. 298–303 MB’lık tam indirmeyi bu araştırmada yapmadık.
- **Dürüst uyum:** İnce, daha doğal hayvan silüeti çeşitlilik sağlar; ama üstten kamera için yapılmış, yakın FPS görünümü ve hareketler basit kalabilir. 4K ejderha/hidra dokuları ve 30–43 bin üçgen düşük mobil bütçede ilk tercih değil. [Görsel kaynağı](https://algumacoisaqq.itch.io/fantasy-creatures-wolf-giant-rat-spider-wasp-centipede).

## D — Free Drake Blade

![Drake Blade](D_drake_blade.png)

- **Yapımcı / lisans:** ssung-studio; özel ücretsiz kullanım izni, kişisel/ticari projelerde serbest, atıf takdir ediliyor; dosyaların yeniden satışı yasak. [İçerik, lisans ve indirme](https://ssung-studio.itch.io/free-drake-blade-animated-dark-fantasy-monster). Yapımcı AI destekli model, doku ve animasyon beyan ediyor.
- **Ücretsiz içerik:** **1** rigli pullu drake kılıççısı; ücretli Fallen Kingdom paketinin örneği.
- **Üçgen:** **5.702**. **6 animasyon:** idle, walk, attack, attack2, death, spawn; koşu, hasar tepkisi, büyü ve özel ağır saldırı belirtilmemiş.
- **Biçim / Unity:** FBX + GLB; emisyon haritası var, pivot ayakta. URP malzemesi, emisyon ve klip adları bağlanmalı.
- **Dürüst uyum:** Daha koyu ama **belirgin voxel/kutu** görünümünde; Arda’nın şikâyetine rağmen ana çözüm olarak önermiyorum. İstersen yalnız alternatif görsel kontrol için bak. [Görsel kaynağı](https://ssung-studio.itch.io/free-drake-blade-animated-dark-fantasy-monster).

## E — Quaternius Bestiary Standard + Universal Animation Library (koşullu)

![Yalnızca ücretsiz Bestiary modelleri](E_quaternius_bestiary_free.png)

- **Yapımcı / lisans:** Quaternius; yeni Bestiary **[QAL v1.0](https://quaternius.com/license.html)**, ticari oyunda kullanım/değiştirme serbest ve atıf şart değil; ham/değiştirilmiş varlıkların bağımsız varlık olarak yeniden dağıtımı yasak. Kütüphanenin sayfası **CC0** bildiriyor. Alınan sürümün lisansını sakla; kamuya açık depoya ham QAL dosyalarını koyma.
- **Ücretsiz içerik:** **2 model, Imp ve Puglin**, üçer renk varyasyonu. Vitrinde 7 model gösterilse de tüm 7’si ücretli Source tarafında. **Paket hiçbir animasyon içermiyor.** [Model sayfası / indirme](https://quaternius.itch.io/bestiary-dungeon-monsters-kit) · [ücretsiz içeriği gösteren resmî görsel](https://quaternius.com/assets/images/fullres/bestiarydungeonmonsterskit/standard.jpg).
- **Üçgen:** belirtilmemiş; sayfa yalnız düşük poligonlu diyor. Mobil uygunluğu ölçülmeli.
- **Animasyon:** ayrıca alınan [Universal Animation Library Standard](https://quaternius.itch.io/universal-animation-library) ile rig uyumlu olarak retarget edilmeli. [Ücretsiz sürüm listesinde](https://quaternius.com/assets/images/fullres/universalanimationlibrary/standard.jpg) idle, walk, jog, sword attack, punch, hit head/chest, death 1, tek elle spell idle/enter/exit/shoot bulunuyor. **120+ animasyonun tamamı ücretsiz değil.** [Library 2 Standard](https://quaternius.itch.io/universal-animation-library-2) ayrıca 42 ücretsiz klip, sword regular combo ve knockback içerir. Bu kliplerin Imp/Puglin anatomisinde iyi durması ve ağır saldırı karşılığı ayrıca test edilmeli.
- **Biçim / Unity:** FBX/GLB, humanoid rig. `EnemyModelPostprocessor` FBX’leri şu an otomatik **Legacy** içe alıyor; humanoid retarget için bu davranış model bazında düzenlenmeli, Avatar/animasyonlar ve `EnemyModelRig` klip yükleme yolu eşleştirilmeli. Rig humanoid denmesi otomatik sorunsuz entegrasyon demek değil.
- **Dürüst uyum:** Önizlemede daha biçimli yüz, kas ve sivri kulak/silüetler mevcutlardan belirgin daha güçlü. Ancak sadece iki ücretsiz tür, ayrıca animasyon işi var ve mantar/yarasa açığını kapatmaz. **İlk görsel prototip için önerim budur**, bitmiş paket olarak değil.

## F — Quaternius Fantasy Races + ücretsiz kıyafet ve animasyon (koşullu)

![Ücretsiz elf ve orclar](F_quaternius_fantasy_races_free.png)
![Ücretsiz ranger ve köylü kıyafetleri](F_quaternius_free_outfits.png)

- **Lisans:** Fantasy Races **QAL**; ayrı [Modular Character Outfits](https://quaternius.itch.io/modular-character-outfits-fantasy) ve [Universal Animation Library](https://quaternius.itch.io/universal-animation-library) sayfaları **CC0** diyor. Lisanslar bileşen bazında ayrı tutulmalı.
- **Ücretsiz içerik:** resmî Standard görseline göre **2 ırk — elf ve orc**, erkek/dişi ve üç renk varyantı; 12 modelin tamamı ücretsiz diye sayılmamalı. Ücretsiz kıyafetler ranger ve köylü; şövalye/büyücü kıyafetlerinin ücretsiz olduğu doğrulanmadı. [Irk indirme sayfası](https://quaternius.itch.io/characters-fantasy-races) · [ücretsiz kıyafet görseli](https://quaternius.com/assets/images/fullres/modularcharacteroutfitsfantasy/standard.jpg).
- **Üçgen:** belirtilmemiş. **Animasyon:** ırk paketinin kendisinde yok; E’deki ayrı ücretsiz idle/walk/jog/sword attack/hit/death/spell klipleri retarget edilmeli. Erkek/dişi kıyafet uyumu, clipping ve blendshape ayrı denenmeli.
- **Biçim / Unity:** FBX/GLB; materyal/doku ve modüler parçaların rig’e bağlanması gerekir; E’deki Legacy/Humanoid kısıtı burada da geçerli.
- **Dürüst uyum:** Düşman kültisti/orc için iyi temel; bedava modeller çıplak baz gövdeye yakın ve hazır zırhlı düşman değil. Bestiary’den daha fazla hazırlık ister.

## Mevcut modelleri düzeltmek mi, yenilemek mi?

| | Mevcut modellere müdahale | Seçici yeni paket |
|---|---|---|
| **Görsel kazanç** | Omuz/miğfer/kafa parçaları, boyun-kafa oranı, asimetrik zırh, silüet dikenleri, çizik ve göz vurgusu okunurluğu iyileştirir; mevcut anatomi ve yüz tasarımının sınırı kalır. Yalnız renk veya parlama şikâyeti çözmez. | Daha iyi silüet, yüz ve malzemeyle daha yüksek tavan; ama stil uyumsuzluğu ve hareket kalitesi yakından kontrol edilmeli. |
| **İş / kod** | Küçük bir pilotta model-bone soketlerine parçalar takmak ve tür bazlı varyantlar tanımlamak daha az içe alma işi; birden çok türe elle uygun oran/attachment ayarı gerekir. | Prefab, FBX/GLB, materyal, klip adı, ölçek/pivot ve animasyon olayı eşlemesi; humanoid retarget ve yeni yaratık rig’lerinde ek iş gerekir. |
| **Risk** | Kemik ölçeği bind pose/skinning, clipping ve animasyonları bozabilir; collider/hit alanı ve görsel silüet farklılaşabilir. Ek parça/renderer çizim maliyeti getirir. | Rig uyumsuzluğu, kliplerin bağlanamaması, materyal/doku kaybı, lisans ve mobil performans farkları. Yeni mesh fiziksel ragdoll’a otomatik tam uymaz. |

**Projeye özgü notlar:** `EnemyModelRig.Recolor` mevcut tablolu ve tablo dışı modellerde kaynak dokuyu siliyor (`tex = null`); ardından `SurfaceFor` / `EnsureSurfaceUV` üzerinden kendi yüzeyini atamaya çalışıyor. Dolayısıyla yeni PBR/atlaslı modelin dokusu varsayılan olarak korunmayabilir; model bazlı malzeme politikası gerekir. Mevcut kod yüzey dokusu/UV üretimi içerdiğinden “hiç doku sistemi yok” demek artık doğru değil; **son APK’da etkili olup olmadığı ayrıca kontrol edilmeli**. `EnemyRagdoll` fizik gövdesi ile `EnemyModelRig` görseli ayrıdır: fizik parçalarını sadece ölçeklemek, görünür FBX/GLB’nin kemiklerini otomatik düzeltmez; görsel rig ayrı ele alınmalı. GLB için glTFast zaten manifestte mevcut.

**Küçük doğrulama planı:** (1) Son APK’da fallback mi gerçek model mi log/renderer ile bak; (2) aynı ışık, kamera ve boyutta tek örnek karşılaştır; (3) idle/yürü/saldırı/hasar/ölüm, hit alanı ve materyali test et; (4) telefonda eşzamanlı düşmanlarla FPS, bellek, draw call ve üçgenleri ölç. İskelet/şövalye yerine Quaternius paketinin vaat ettiği kalite otomatik kabul edilmemeli.

Görseller kaynak sayfalarının küçültülmüş inceleme önizlemeleridir; model paketleri bu klasörde dağıtılmıyor.
