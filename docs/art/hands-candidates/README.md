# İlk şahıs eller + silah tutuşu — aday araştırması

Mevcut durum: `ViewmodelRig.cs` elleri kodla kutu/kürelerden kuruyor, animasyon yok (prosedürel salınım). Aşağıdaki adaylar bu rig'in yerine geçecek hazır, animasyonlu, rigli modeller. Önizleme görselleri bu klasörde (kaynak sayfaların tanıtım görselleri, oyuna giren varlık değil).

## A — WRAD ARMS (wriks) — CC0
- **Ne:** Low-poly FPS viewmodel elleri, IK armature ile tam rigli. İki ten rengi, 512² doku.
- **Lisans:** CC0 1.0 (sayfada ve yorumda yazar onayı). Atıf gerekmez, ticari serbest.
- **Animasyon:** Listede animasyon yok — sadece rig (açık el pozları). Savurma/blok/büyü için kendimiz animasyon yazmalıyız (Blender ya da Unity'de).
- **Poligon:** 1.200 üçgen. Format: GLB, FBX, OBJ.
- **Link:** https://wriks.itch.io/wrad-arms
- **Görsel:** `A_wrad_arms_1.png`, `A_wrad_arms_2.png`
- **Artı/eksi:** Çok hafif, temiz, CC0. Ama kılıç tutuşu ve animasyon yok; düşük poligon PS1 havası.

## B — PSX FPS Arms Free (heyheythere) — CC BY 4.0
- **Ne:** Tek skinned mesh, tek iskelet: ön kollar, eller, her parmakta 3 kemik, ceket kolları, sağ elde `weapon_r` kemiği. 512² atlas, 30 fps, gerçek ölçek.
- **Lisans:** CC BY 4.0 — ticari serbest, kredi şart: `PSX FPS Arms Free by heyheythere - https://heyheythere.itch.io/psx-fps-arms-free - CC BY 4.0`. Sayfa "AI assistance (kod, model, doku, animasyon kodla üretilmiş)" açıklıyor.
- **Animasyon (27 klip):** Çıplak el 10 (idle, draw, holster, sağ/sol yumruk, press, pick up, throw, push, bakış); tabanca 6; mutfak bıçağı 5 (saplama); el feneri 6. **Kılıç savurma, ağır savurma, büyü atma yok**; en yakını bıçak saplama + yumruk.
- **Poligon:** sayfada yazmıyor (ölçülmedi).
- **Link:** https://heyheythere.itch.io/psx-fps-arms-free (9,4 MB zip; GLB + FBX + OBJ)
- **Görsel:** `B_heyheythere_psx_arms.png`
- **Artı/eksi:** İyi rig, `weapon_r` kemiği tam bizim sağ el silah modeli için. Ama kılıç yok, kredi istiyor, PS1 estetiği ve AI açıklaması var.

## C — Unity-First-Person-Melee (BigAndCrispy) — CC0 1.0
- **Ne:** Unity URP şablonu: `Arms.fbx` (2,56 MB, 59 düğüm: Shoulder/UpperArm/LowerArm/Wrist + Index/Middle/Ring/Pinky 4'er kemik, Thumb 3) + `Steel Shortsword.fbx` + Player prefab + vuruş VFX/ses. Yazar kendi yapmış.
- **Lisans:** CC0 1.0 (GitHub deposu LICENSE).
- **Animasyon (10 klip, FBX içinde):** `Fists_Idle`, `Fists_Block`, `Sword_Idle`, `Sword_Walk`, `Sword_Slash1`, `Sword_Slash2`, `Sword_Block`, `Sword_BlockK`, `Lefthand_Spell1`, `Consumable_Drink`.
  - idle ✔ · yürü ✔ · savur ✔ (Slash1/2) · blok/parry ✔ (Block/BlockK) · büyü atma ✔ (Lefthand_Spell1) · ağır savur ✘ (Slash2'yi yavaşlatmak ya da Mixamo'dan eklemek gerekir).
- **Poligon:** yayında yok (ölçülmedi).
- **Link:** https://github.com/BigAndCrispy/Unity-First-Person-Melee
- **Görsel:** `C_fpmelee_sword.png` (oynanış), `C_fpmelee_oga_blend_tek_el.png` ve `..._iki_el.png` (aynı yazarın OGA'daki .blend sürümü)
- **Artı/eksi:** İhtiyaç listesini neredeyse birebir karşılıyor, CC0, doğrudan Unity. Eller kaba ve düz renk (ten rengi + kırmızı kabza); bizim palete çekmek için doku/materyal gerekir.

## Ek: OGA LowPoly Animated Sword (zisongbr) — CC0
- https://opengameart.org/content/lowpoly-animated-sword-w12-animations-blend-rigged — ilk şahıs, iki elde kılıç, sadece `.blend` (Blender 2.79). 12 aksiyon: `Attack_01..04`, `Block_Idle`, `Block_GetHit`, `Draw_sword`, `Idle`, `Idle_GetHit`, `Skill_Heal`, `Unequip_Sword`, `Walking`.
- C'nin iki elli sürümü gibi; ama `.blend` olduğu için Unity'ye FBX'e çevirmek lazım (Blender yok). Yedek.

## Ek: Mixamo (animasyon takviyesi)
- Ücretsiz Adobe ID, karakter ve animasyonlar kişisel/ticari oyunlarda royalty-free, kredi yok; ham dosyaları yeniden dağıtmak yasak.
- İşe yarayanlar: `Great Sword Slash`, `Great Sword Power Slash` (ağır savur), `Great Sword Blocking` / `Great Sword Impact` (parry), `Standing 1H Cast Spell 01`, `Standing 1H Magic Attack 01..03` (büyü), `Sword And Shield Slash`.
- C'nin iskeleti insan benzeri (omuz-kol-el-parmak) olduğu için retarget denenebilir; garanti değil, rig adları Mixamo adlandırması değil.

## Öneri
1. **C'yi birincil al:** CC0, tam ihtiyaç seti (idle, walk, slash×2, block, block-hit, sol el büyü), Unity hazır. Ellerin dokusunu palete (bazalt deri/bronz bilek) çekip mevcut `ViewmodelRig`'in yerine takarız; ağır savur için Mixamo ya da Slash2'nin yavaşlatılmış varyantı.
2. **A'yı görsel yedek tut:** eller daha temiz ve CC0, ama animasyonu yok — C'nin klipleri uymazsa diye.
3. **B'yi ele:** kılıç/büyü animasyonu yok, kredi ve AI açıklaması var.
