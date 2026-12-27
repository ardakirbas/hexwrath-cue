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

- **6 Öz:** Ateş, Buz, Kaya, Yıldırım, Boşluk, Işık (komşu/istisna tepkileri: Termal Şok, Tutulma)
- **10 Form:** Ağır Gülle, İnce Mızrak, Şok Dalgası, Ağır Yumruk, Ruh Tırpanı, Rün Totemi, Girdap Küresi, Zincir, Yere Çakılan Çekiç, Zincirli Gürz
- **6 Mühür:** Ağır Kütle, Çekim, Sekme, Gecikme, Bölünme (3 parça), Zincirleme (görünür bağ + hasar paylaşımı)
- **Eserler (Relic, 11):** Zaman Kıymığı, Kadim Kor, Kemik Zırh, Şarapnel Duvarı, Kum Saati, Kan Dikişi, Kor Kalp, Dikenli Zırh (blokta yakın düşmana diken hasarı + savurma), Kor Kesesi (öldürmede +2 kor, ocakta %25 indirim), Duvar Kırıcı (duvara çarpma hasarı ×1.6), Burgaç Kalbi (girdap çekimi ve patlaması ×1.3)
- **Bedeller (Lanet, 8):** Kan Bedeli, Devin Bedeli (2× büyüklük), Cam Bedeli, Kaynayan Kan, Kırık Daire, Avcı Yemini, Kör Nöbet (oda sisi kalınlaşır · +%25 hasar · bekleme −%15), Çürük Kemikler (−15 maksimum can · her oda temizliğinde +12 can)
- **Görsel yön:** Loş, sisli el boyaması taş (prosedürel Canvas dokuları), paslı bronz süpürgelik ve demir kirişler, duvarlarda ve sütunlarda yüksek kontrastlı additive rün frizleri, zeminde dönen 12 mühür glifi, tavan, brazier + kapı halo ışıkları; her temanın kendi paleti, sisi ve partikülü (katedral kor, mahzen kül, çan kulesi kar, kemik köprüleri toz)
- **Ses yönü:** Ortak master + kompresör bus, sessizleştirme (ducking); **Kıyamet Güllesi** (Ateş + Ağır Gülle) düşük frekanslı sub patlaması, **Sessiz Mızrak** (Buz + İnce Mızrak) boğuk sessizlik + cam kırılması; diğer formların da kendi imza sesleri var
- **Oda akışı:** Savaş, Sunak, Zanaat Ocağı, Bedel, Gizli Oda + kat sonu Muhafız; 4 tema, 6 kat döngüsü, otomatik kayıt
- **Pürüz düzeltmeleri:** Bomber cesedi patlamadan sonra 4.6 sn kalır, için için söner (kor → is), zemine küçülerek gömülür; patlama yerinde sönümlenen is lekesi; hasar vinyeti
