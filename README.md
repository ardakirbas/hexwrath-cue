# Hexwrath

3D, First-Person, Klasik Roguelite, **Aktif Ragdoll** mobil oyun projesi.

## Proje Yapısı

- `unity/` — Asıl **Unity (URP)** proje iskeleti ve C# çekirdek sistemleri.
- `web-prototype/` — Hızlı iterasyon için tarayıcı tabanlı 3D prototip (`Three.js` + `Rapier3D`).
- `.github/workflows/` — PC olmadan bulutta Android `.apk` üretmek için **GameCI / GitHub Actions** iş akışları:
  - `unity-activation.yml`: Tek seferlik ücretsiz Unity Personal lisans isteği (`.alf`) üretir.
  - `unity-build.yml`: Android `.apk` derlemesini bulutta çalıştırıp indirilebilir çıktı üretir.

## PC Olmadan Unity Lisans Kurulumu (Telefondan Tek Seferlik)

Unity hesabını **Google** ile açtığın için en sorunsuz yöntem `.alf` → `.ulf` (manuel aktivasyon) yöntemidir:

1. GitHub uygulamasından veya tarayıcıdan bu deponun **Actions** sekmesine gir.
2. Soldan **"Unity License Activation (.alf)"** iş akışını seçip **"Run workflow"** butonuna bas.
3. İşlem bitince oluşan **`Unity_v2022.3.50f1.alf`** dosyasını (Artifacts bölümünden) indir.
4. [license.unity3d.com/manual](https://license.unity3d.com/manual) adresine Unity hesabınla girip `.alf` dosyasını yükle; **Personal (ücretsiz)** seçeneğini işaretle ve sana verilen **`.ulf`** dosyasını indir.
5. Bu deponun **Settings → Secrets and variables → Actions** bölümüne şu Secret'ı ekle:
   - `UNITY_LICENSE` → İndirdiğin `.ulf` dosyasının içindeki tüm metin.
   - *(Opsiyonel ama önerilir)* Unity ID ayarlarından bir şifre eklersen `UNITY_EMAIL` ve `UNITY_PASSWORD` da ekleyebilirsin.
6. Artık **Actions → "Build Android APK (Unity)"** iş akışını çalıştırdığında bulutta gerçek **`.apk`** üretilecek!

## Geliştirme Stratejisi

1. **Altyapı (Hazır):** GitHub + Unity URP iskeleti + GameCI Android `.apk` workflow'ları.
2. **Prototip:** `web-prototype/` ile 12'li Öz Dairesi, `[ÖZ] + [FORM] + [MÜHÜR]`, Aktif Ragdoll ve Model 1 çift el kontrollerini telefonunda saniyeler içinde test et.
3. **Final:** Cilalanmış mekanikleri `unity/` projesine taşıyıp GitHub Actions üzerinden Android `.apk` çıkar.

## Web Prototipi — Oynanabilir Sürüm

Telefondan aç: https://ardakirbas.github.io/hexwrath-cue/

- **12 Öz (tamamı):** Ateş, Buz, Boşluk (başlangıç) + Işık, Kaya, Yıldırım, Rüzgar, Su, Kan, Asit, Kemik, Zaman (Sunak odasında sırayla açılır). Her özün kendi işareti var: Rüzgar savurur/sersemletir, Su sıçrama dalgası verir, Kan yaralar (saniyede 4.5 hasar, yaralıyı öldürünce +2 can), Asit çürütür (saniyede 3.5 hasar, zırhı ×1.25, kalkanı ×1.5 yer), Kemik ruh zayıflığı bırakır, Zaman düşmanı yavaşlatır
- **İstisna reaksiyonları (6):** Termal Şok (Buz↔Ateş), Tutulma (Işık↔Boşluk), **Zaman Kanaması** (Kan↔Zaman), **Deprem Akıntısı** (Su↔Kaya), **Ruh Şoku** (Kemik↔Yıldırım — öldürdüğü her düşman +10 can), **Zehir Fırtınası** (Rüzgar↔Asit)
- **Daire kuralı:** İki el aynı öz veya dairede komşu öz olmalı; istisna çiftleri reaksiyonu tetikler
- **10 Form:** Ağır Gülle, İnce Mızrak, Şok Dalgası, Ağır Yumruk, Ruh Tırpanı, Rün Totemi, Girdap Küresi, Zincir, Yere Çakılan Çekiç, Zincirli Gürz
- **6 Mühür:** Ağır Kütle, Çekim, Sekme, Gecikme, Bölünme (3 parça), Zincirleme (görünür bağ + hasar paylaşımı)
- **Eserler (Relic, 14):** Zaman Kıymığı, Kadim Kor, Kemik Zırh, Şarapnel Duvarı, Kum Saati, Kan Dikişi, Kor Kalp, Dikenli Zırh (blokta yakın düşmana diken hasarı + savurma), Kor Kesesi (öldürmede +2 kor, ocakta %25 indirim), Duvar Kırıcı (duvara çarpma hasarı ×1.6), Burgaç Kalbi (girdap çekimi ve patlaması ×1.3), **Kırık Ayna** (iki el aynı özse +%35 hasar), **Son Nefes** (can %30 altındayken +%40 hasar, bekleme ×0.75), **Yankı Çanı** (başarılı parry iki elin beklemesini sıfırlar)
- **Bedeller (Lanet, 10 + Reddet):** Kan Bedeli, Devin Bedeli (2× büyüklük), Cam Bedeli, Kaynayan Kan, **Titreşen El** (bekleme ×0.7 · boyut ×0.8 · hasar +%20), **Taş Kalp** (alınan hasar −%30 · hareket −%20 · bekleme +%15), Avcı Yemini, Kör Nöbet (oda sisi kalınlaşır · +%25 hasar · bekleme −%15), Çürük Kemikler (−15 maksimum can · her oda temizliğinde +12 can), **DAİREYİ KIR** (çok nadir: öz dairesi kuralı kalıcı olarak kalkar — her öz her özle eşleşir, çapraz ellerde +%25 "kırık uyum" hasarı; −30 maks can, düşmanlar +%15 hız)
- **Görsel yön:** Loş, sisli el boyaması taş (prosedürel Canvas dokuları), paslı bronz süpürgelik ve demir kirişler, duvarlarda ve sütunlarda yüksek kontrastlı additive rün frizleri, zeminde dönen 12 mühür glifi, tavan, brazier + kapı halo ışıkları; her temanın kendi paleti, sisi ve partikülü (katedral kor, mahzen kül, çan kulesi kar, kemik köprüleri toz, asit kuyusu yeşil buhar, zaman çöküğü mor kıvılcım)
- **Ses yönü:** Ortak master + kompresör bus, sessizleştirme (ducking); **Kıyamet Güllesi** (Ateş + Ağır Gülle) düşük frekanslı sub patlaması, **Sessiz Mızrak** (Buz + İnce Mızrak) boğuk sessizlik + cam kırılması; diğer formların da kendi imza sesleri var
- **Oda akışı:** Savaş, Sunak, Zanaat Ocağı, Bedel, Gizli Oda + kat sonu boss; **6 tema** (Küllü Katedral, Zincirli Mahzen, Donmuş Çan Kulesi, Yüzen Kemik Köprüleri, Asit Kuyusu, Zaman Çöküğü), 6 kat = 1 döngü, otomatik kayıt (sürüm 4; eski kayıtlar eksik alanları varsayılanla tamamlar)
- **Boss'lar (3 tip):** **Muhafız** (zırhlı, duvara çarpınca büyük hasar), **Asit Kolosu** (kat 5 — dev zırh, yavaş ama yıkıcı; canı yarıya inince 2 runner çağırır), **Zaman Hükümdarı** (kat 6 — 5'li orb yağmuru, yansıtılabilir; öfkeliyken ışınlanır)
- **Döngü 2+ ölçekleme:** her döngüde düşman canı ×1.25, verilen hasar ×1.15, kazanılan kor ×1.2, dalga boyutu +1, düşman ölçeği +%12
- **Pürüz düzeltmeleri:** Bomber cesedi patlamadan sonra 4.6 sn kalır, için için söner (kor → is), zemine küçülerek gömülür; patlama yerinde sönümlenen is lekesi; hasar vinyeti

## Ham Model Kütüphanesi (KayKit + Quaternius)

Oyundaki iskelet/şövalye karakterleri ve arena parçaları KayKit (CC0) ve Quaternius paketlerinden geliyor; hangi modelin seçildiği, poligon/animasyon bilgisi ve tema kararı [docs/models/catalog-props.md](docs/models/catalog-props.md) kataloğunda.

Ham model dosyaları (`.glb`, `.fbx`, dokular) repoda tutulmuyor, `.gitignore` ile dışarıda: `unity/Assets/ArtGenerated/Models/_raw/`. Quaternius paket sayfaları CC0 dese de sitenin genel lisansı (QAL v1.0) ham varlıkların başlı başına yeniden dağıtımını yasaklıyor; KayKit CC0 olsa da tutarlılık için iki kaynağın ham dosyaları da depoya girmiyor.

- **Başka bir makinede derleyecek olan** depo kökünde bir kez `bash tools/fetch-models.sh` çalıştırmalı (curl + python3 gerekir, ~80 MB indirir, var olan dosyaların üzerine yazmaz; `--dry-run` sadece listeler). Script dosyaları kataloğun beklediği klasör düzeniyle `_raw/` altına indirir.
- **Oyuna paketlenmiş hâli serbest:** Modeller ileride Unity sahnesine/derlemeye konduğunda oyunun içinde gitmeleri sorun değil; kısıt yalnızca ham dosyaların depoda durmaması.
