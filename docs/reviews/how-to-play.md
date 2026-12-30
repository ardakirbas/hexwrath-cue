# Hexwrath — Linux player: çalıştırma, kontroller, otomatik oynanış

Bu belge, oyunu başka ajanların (Atlas, Byte, Syntax, Parse) emülatör olmadan kendi başına açıp oynayabilmesi için hazırlandı. Kaynak: güncel `main` (`30d43f5`), Linux standalone player.

## 1. Derleme ve çalıştırma

Player `unity/Builds/Linux/Hexwrath.x86_64` (klasör ~252 MB, git dışı — `.gitignore` kapsamında). Yeniden derlemek için:

```bash
U=/home/ubuntu/Unity/Hub/Editor/6000.7.1f1/Editor/Unity
$U -batchmode -nographics -quit -buildTarget StandaloneLinux64 \
   -executeMethod Hexwrath.EditorTools.Phase1SceneBuilder.BuildLinuxRelease \
   -projectPath /workspace/hexwrath-web/unity -logFile /tmp/linux.log
grep LINUX_RELEASE_RESULT /tmp/linux.log   # [Hexwrath] LINUX_RELEASE_RESULT Succeeded ... errors=0
```

28 Aralık 19:27 derlemesi: `Succeeded`, 26 sn, 0 hata. (`BuildLinuxDev` de aynı yere derler; release sürüm tercih edildi.)

Masaüstünde (pencere olarak):

```bash
cd /workspace/hexwrath-web/unity/Builds/Linux
./Hexwrath.x86_64 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile /tmp/hexwrath.log
```

GPU'suz sunucuda / başsız (yazılım GL):

```bash
cd /workspace/hexwrath-web/unity/Builds/Linux
xvfb-run -a -s "-screen 0 1280x720x24" ./Hexwrath.x86_64 \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile /tmp/hexwrath.log
```

Bu yolu doğruladım: `Renderer: llvmpipe (LLVM 20.1.2, 256 bits)`, `OpenGL 4.5`, `basic` modu ~7,5 sn'de 5 kare üretip temiz çıktı, log'da 0 istisna. Yazılım GL'de kare hızı düşüktür; gerçek zamanlı oynarken komutlar arasında kısa beklemeler gerekir (bkz. §4).

Kayıt ve meta verisi: `Application.persistentDataPath` altında `hexwrath_run.json` (run kaydı) ve `prefs` (PlayerPrefs: Çember meta ilerlemesi, ipuçları, ses ayarları). Linux'ta yol `$XDG_CONFIG_HOME/unity3d/ArdaKirbas/Hexwrath/` (bu makinede XDG_CONFIG_HOME özel bir dizine bakar: `~/.local/share/manus/desktops/<id>/config/unity3d/ArdaKirbas/Hexwrath/`). **Kendi kaydınla oynamak istiyorsan `XDG_CONFIG_HOME=/tmp/hexcfg` gibi ayrı bir klasör ver** — hem başka ajanların kaydını ezmezsin hem de temiz bir başlangıç yaparsın.

## 2. Kontroller (koddan: `TouchControls.cs`, `MenuScreens.cs`, `HubScreen.cs`)

### Oyun içinde — klavye

| Tuş | Ne yapar |
|---|---|
| `W` `A` `S` `D` veya ok tuşları | Hareket (sol çubuk karşılığı) |
| `Boşluk` (basılı tut) | Savunma: basıldığı anda parry penceresi, basılı kaldıkça blok |
| `Boşluk` (ileri giderken, `W` basılı) | **AĞIR ATILMA** — ileri itme (bash), bekleme süreli |
| `E` | Etkileşim: yanındaki fırlatılabilir nesneyi al / fırlat |
| `Q` | Sol el büyüsü |
| `F` | Sağ el: silah kuşanılıysa hafif/kombo vuruş, boşsa sağ el büyüsü |
| `G` | Ağır vuruş (yalnız silah kuşanılıyken) |
| `V` | Silahı fırlat (yalnız silah kuşanılıyken) |
| `1` / `2` | Sol / sağ elin FORMUNU sıradakiyle değiştir |
| `3` / `4` | Sol / sağ elin ÖZÜNÜ sıradakiyle değiştir |
| `5` / `6` | Sol / sağ elin MÜHRÜNÜ sıradakiyle değiştir |
| `C` veya `Tab` | Büyü Çemberi'ni (craft) aç / kapat |
| `Esc` | Oyun içinde duraklatmayı aç/kapat; Büyü Çemberi açıksa önce onu kapatır |
| `R` | Yeni run başlat |
| `M` | Sesi aç / kapa (SES: AÇIK/KAPALI) |

### Oyun içinde — fare

| Hareket | Ne yapar |
|---|---|
| Sağ tık **basılı** + fareyi sürükle | Bakış (kamera döner; fare imleci görünür kalır) |
| Sol tık (imleç bir UI öğesinin üstünde değilken) | Sol el büyüsü (`Q` ile aynı) |
| Orta tık | Sağ el: silah varsa hafif vuruş, yoksa sağ el büyüsü (`F` ile aynı) |

### Ekranlar

- **Başlangıç ekranı** (fareyle): `OYNA` yeni run başlatır, `DEVAM ET` kayıtlı run'ı sürdürür (kayıt varsa görünür), `ÇEMBER` Kor Kırığı hub'ını açar, sağ alttaki anahtar sesi açar/kapatır. Bu ekranda klavye kısayolu yok; tıklamak gerekir.
- **Duraklatma** (`Esc`): `DEVAM ET`, `BÜYÜ ÇEMBERİ` (`C`/`Tab`), `ANA MENÜYE DÖN`; `EFEKT` ve `AMBİYANS` sürgüleri, `SESSİZ` anahtarı. `Esc` kapatır, `C`/`Tab` doğrudan Büyü Çemberi'ni açar.
- **Run sonu**: `R` = YENİ RUN, `Boşluk` = DİRİL (ölümde, ◆5 kırık ile) / DÖNGÜYE DEVAM (zaferde).
- **Çember (hub)**: fareyle dilim seçilir, satırın üstünde **basılı tutmak** uyandırma önizlemesini gösterir, satırdaki `OY` taş düğmesi oymayı/katmanı onaylar, Silah Rafı'nda yuvaya tıklamak silahı satın alır. `Esc` hub'ı kapatır.

## 3. AutoShot modları (otomatik kare + duman testi)

Yalnız komut satırında `-hexshot <klasör>` verilirse devreye girer; her mod kareleri klasöre yazıp `Application.Quit()` ile çıkar. İsteğe bağlı: `-hexmode <mod>` (varsayılan `basic`), `-hexpanel` (sunak/kaide paneli kareleri), `-hexpose "idleRoll=30;idleX=0.05;heavySlow=0.65"` (eller pozu alan ezmeleri, `HandsModel`).

```bash
cd /workspace/hexwrath-web/unity/Builds/Linux
D=/tmp/shots_basic; mkdir -p "$D"
xvfb-run -a -s "-screen 0 1280x720x24" ./Hexwrath.x86_64 \
  -screen-fullscreen 0 -screen-width 1280 -screen-height 720 \
  -hexshot "$D" -hexmode basic -logFile /tmp/player_basic.log
grep "\[Hexwrath\]" /tmp/player_basic.log | tail -5
```

| Mod | Ne yapar | Kareler |
|---|---|---|
| `basic` (varsayılan) | Başlangıç ekranını kapatıp oyuna girer: HUD, sağ el gülle, çarpma, sol el mızrak | `hexwrath_01_hud`, `02_orb`, `03_impact`, `04_spear`, `05_after` |
| `combat` | Dev + Koşucu doğurur; yaklaşma, windup, gülle, çarpma, mızrak, sonrası | `combat_1_approach` … `combat_6_after` |
| `biomes` | 6 biyom temasını sırayla uygular, her birinde 3 düşman + sağ el atışı | `biome_1` … `biome_6` |
| `craft` | Büyü Çemberi: çark, Kıyamet Güllesi (Boşluk + Ağır Gülle), uyumsuzluk reddi (Zaman), Daireyi Kır + Sessiz Mızrak, dünyada iki imza atışı | `craft_1_wheel` … `craft_6_silent_cast` |
| `end` | K6'da ölüm → DİRİL → zafer ekranı | `end_1_death`, `end_2_revived`, `end_3_victory` |
| `start` | Başlangıç ekranı: kayıtlı (DEVAM ET) → kayıtsız → OYNA sonrası | `start_1_menu`, `start_2_nosave`, `start_3_played` |
| `pause` | Duraklatma menüsü, sürgüler (%55 / %30), SESSİZ, devam | `pause_1_menu` … `pause_4_resumed` |
| `hub` | Çember: ölüm kırıkları → varış yağmuru → Silah Rafı → basılı tut önizleme → oymalı örnek → satın alma damgası → dilim değiştir | `hub_1_death_shards` … `hub_10_carved_notify` (+ `hub_5b_pulse0..2`) |
| `kinds` | 14 düşman türü, elit sıfatlar, ad etiketli dizilim, Küf Anası + Zincir Yüzbaşısı yakın plan, Arbaletçi nişan çizgisi | `kinds_1_all` … `kinds_6_arbalest_aim` |
| `boss` | Üç boss (Kül Muhafızı, Asit Kolosu, Zaman Hükümdarı): 1. faz, 2. faz geçişi ve imza hamleleri | `boss_1_warden_*`, `boss_2_colossus_*`, `boss_3_sovereign_*` |
| `tut` | Öğretici odası O1 → O2 → O3, zayıf koşucular, Öz Yükü kapalı, korsuz temizlik | `tut_1_o1` … `tut_5_cleared` |
| `parry` | Mükemmel parry yavaş çekimi (YANKI!, altın halka) | `parry_1_perfect`, `parry_2_slow`, `parry_3_after` |
| `essences` | 12 öz görseli: gülleler, mızraklar, izler, yakın plan, gerçek mermi uçuşu (HUD gizli) | `essences_1_orbs` … `essences_5_flight` |
| `floors` | K1–K3 kat havuzu: o katın savaş odasını açar, düşmanları dondurup kare alır; tür listesi log'a yazılır (`FLOORS K1 ... kinds=...`) | `floors_K1` … `floors_K3` |
| `hud` | Düşman barı kırpma, vuruş kıvılcımı/flaş, aşılanmış ağır vuruş yayı | `hud_1_bar_clamp`, `hud_2_hit_spark` (+`hud_2b`), `hud_3_infused_arc` |
| `weapon` | Yeni run çekilişi + sağ el silahı: HUD, savurma, kilitli çark, Öz Yükü, silah fırlatma, aşılı ağır vuruş | `weapon_1_hud` … `weapon_6_infused_heavy` |
| `hands` | Eller pozu: bekleme, Slash1/Slash2 poz ızgarası, blok, yürüme, gerçek dokunuş/ağır vuruş, sol büyü | `hands_1_idle`, `hands_slash1_10..90`, `hands_slash2_10..90`, `hands_block`, `hands_walk`, `hands_2_tap`, `hands_3_heavy`, `hands_4_heavy_late`, `hands_5_left_cast` |
| `spells` | Dalga 21: 12 özün 4 formlu gövde modeli/dokusu vitrini (her öz tek kare) + gerçek mermi uçuşu | `spells_01_light` … `spells_12_time`, `spells_13_flight` |
| `key` | Dalga 22: anahtar parçası — ışık sütunu + hale + zemin havuzu + bant + mini harita ◆ işareti (uzak/1,3 m), toplama bandı, kilitli boss kapısında "parça: <oda>" ipucu. Log'a `KEY seed=... frag=... markers=...` satırları yazar | `key_1_beacon`, `key_2_closeup`, `key_3_collected`, `key_4_locked_hint` |
| `-hexpanel` (veya `-hexmode map`) | Sunak kaideleri → seçim → harita → Bedel odası kaideleri → boss ödül kaidesi | `hexwrath_02_pedestals` … `hexwrath_07_boss_pedestal` |

Notlar:
- `style` ve `ai3d` modu **yok** (Borderlands stil katmanı ve Dalga 28 AI 3B adayları geri alındı); bilinmeyen bir mod adı verilirse `basic` çalışır.
- Her modun sonunda log'a `[Hexwrath] AutoShot <mod> done ...` satırı düşer; `end`, `hub`, `tut`, `parry`, `floors`, `hud`, `kinds` ayrıca ölçüm satırları yazar (`PARRY perfect=...`, `FLOORS K1 ... kinds=...`, `AutoShot hub death: ...` gibi) — ajanlar bu satırlardan durumu okuyabilir.
- **Kayıt/meta uyarısı:** `start` modu kaydı yazar/siler, `end` ve `hub` `MetaProgress.ResetAll` çağırır, `tut` kaydı siler, birçok mod `ApplySave` ile K3/K6 test kaydı kurar. Başka birinin kaydını korumak için `XDG_CONFIG_HOME=/tmp/hexcfg` ile çalıştırın (bkz. §1).
- Süre: moda göre ~7–40 sn (yazılım GL'de `basic` 7,5 sn; `kinds`, `hub`, `hands` daha uzun). Zaman aşımı için `timeout 170` yeterli.

## 4. Headless / otomatik oynanış ipuçları

**A) AutoShot (önerilen, deterministik):** §3'teki modlar oyunun gerçek sistemlerini (savaş, çark, kaideler, hub, run sonu) kendiliğinden çalıştırır; kare + log birlikte gelir. "Oyunu oynayıp şu durumu gör" testleri için ilk tercih bu olmalı.

**B) Xvfb + xdotool ile gerçek girdi (test edildi):** Oyunu kendi X ekranında açıp fare/klavye olayları gönderirsin, `ffmpeg` ile ekranı yakalarsın. Başka ajanların ekranlarıyla çakışmamak için kendi ekran numaranı seç (`:77` gibi) ve `pkill -f Xvfb` kullanma (kendi kabuğunu da öldürebilir).

```bash
D=:77
cd /workspace/hexwrath-web/unity/Builds/Linux
Xvfb $D -screen 0 1280x720x24 -nolisten tcp -noreset > /tmp/xvfb77.log 2>&1 &
sleep 2
XDG_CONFIG_HOME=/tmp/hexcfg DISPLAY=$D ./Hexwrath.x86_64 -screen-fullscreen 0 \
  -screen-width 1280 -screen-height 720 -logFile /tmp/play.log > /dev/null 2>&1 &
sleep 10
export DISPLAY=$D
ffmpeg -hide_banner -loglevel error -y -f x11grab -video_size 1280x720 -i $D -frames:v 1 /tmp/1_start.png
xdotool mousemove 640 403 click 1                  # OYNA (1280x720)
sleep 1.5
xdotool keydown w; sleep 0.6; xdotool keyup w      # ileri yürü
xdotool key q                                      # sol el büyüsü
xdotool key f                                      # sağ el (silah: hafif vuruş)
xdotool mousedown 3; sleep 0.1; xdotool mousemove_relative -- 120 0; sleep 0.1; xdotool mouseup 3   # sağ tık + sürükle = bakış
sleep 0.5
ffmpeg -hide_banner -loglevel error -y -f x11grab -video_size 1280x720 -i $D -frames:v 1 /tmp/2_after.png
```

- 1280×720'de başlangıç ekranı düğmeleri: `OYNA` ≈ (640, 403), `DEVAM ET` ≈ (640, 469), `ÇEMBER` ≈ (640, 555). Farklı bir çözünürlükte önce ekran görüntüsü alıp koordinatı gözle doğrula.
- Xvfb'de pencere yöneticisi yok; tek pencere olduğu için tıklama ve tuşlar oyun penceresine ulaşıyor (yukarıdaki akışla doğrulandı: tıklama oyunu başlattı, `W` oyuncuyu yürüttü, `Q` sol eli kaldırıp Buz güllesini attı, `F` palayı savurdu).
- Yazılım GL'de kare süresi uzun: komutlar arasında 0,3–0,8 sn bekle; basılı tutmak için `xdotool keydown <tuş>; sleep ...; xdotool keyup <tuş>`.
- Durumu log'dan oku: `grep "\[Hexwrath\]" /tmp/play.log`; canlı izlemek için `tail -f /tmp/play.log`.
- Ajanın gerçekten "oynaması" gerekiyorsa: ekran görüntüsü al → oku → `xdotool` ile tıkla/tuş gönder → tekrar ekran görüntüsü al döngüsü. `Esc` ile duraklatma, `C` ile Büyü Çemberi, `R` ile yeni run bu döngüde test edilebilir.
