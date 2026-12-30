# Dalga 28 — Yapay zekâ 3B adayları (Hunyuan3D-2.1, Hugging Face Spaces)

> **Dalga 30 notu:** Bu klasör tarihsel kayıttır. Arda'nın 30 Aralık 22:59 kararıyla AI eldiveni ve
> iskelet şövalye oyuna bağlanmadı, kullanılmıyor; `unity/Assets/Resources/AI3D/` ve `AutoShot` `ai3d`
> vitrini projeden kaldırıldı. Eller Dalga 27'deki rigli Drillimpact modeliyle devam ediyor.

Arda'nın isteği: "bence meshy tripo felan bi tane güzel promptla sen yaptır". Meshy ve Tripo hesap/kredi
istiyor (bizde hesap yok, ücret yok). Bu turda **Hugging Face Spaces üzerindeki ücretsiz, anonim**
görselden-3B alanı `tencent/Hunyuan3D-2.1` kullanıldı. Üretilen şeyler **aday**dır; oyuna bağlanmadı.

## Kaynak servis ve şartlar

| Konu | Durum |
| --- | --- |
| Model | `tencent/Hunyuan3D-2.1` (Hunyuan3D-2.1, arXiv 2506.15442) |
| Erişim | Hugging Face Space `tencent/Hunyuan3D-2.1`, `gradio_client` ile **anonim** (token yok) |
| Kullanılan uç | `/shape_generation` (yalnız şekil, dokusuz GLB) |
| Kullanılamayan uç | `/generation_all` (şekil + doku): anonim ZeroGPU sınırı "requested GPU duration (270s) is larger than the maximum allowed" |
| Doku | **AI doku üretimi değil.** 1024² albedo, referans görselden ön projeksiyon (pala, şövalye) ya da prosedürel (eldiven) ile bizim betikle pişirildi |
| Model lisansı | HF sayfasında `License: tencent-hunyuan-community` (Tencent Hunyuan Community License) |
| Space / ZeroGPU şartları | HF Spaces ücretsiz anonim kullanım; GPU kotası paylaşımlı (runs limiti / 60 sn kuyruk hatası veriyor) |
| Ticari kullanım notu | Çıktıların ticari kullanımı model lisansına ve HF şartlarına tabidir. Oyuna girmeden önce `tencent-hunyuan-community` lisans metni okunmalı; bu klasör şimdilik yalnız kalite adayıdır |

Denenen diğer alanlar (hepsi anonimde engelli ya da bozuk, kanıt logları `logs/` altında):
`microsoft/TRELLIS.2` (360 sn > izin), `prithivMLmods/TRELLIS.2-Text-to-3D` (240 sn), `trellis-community/TRELLIS` (120 sn > kalan kota),
`tencent/Hunyuan3D-2` (`texgen_worker is not defined`), `stabilityai/TripoSR` (RUNTIME_ERROR), `frogleo/Image-to-3D` (kuyruk dolu),
`jainarham/trellis-3d-api` (api_name uyuşmazlığı). **Sonuç: anonim kullanılabilen tek yol Hunyuan3D-2.1 şekil üretimi.**

## Referans görseller ve promptlar

Görselden-3B, metinden-3B'den daha iyi sonuç veriyor. Bu yüzden önce metin-görsel aracıyla
(`generate_image`, 2048×2048, tek nesne, açık gri stüdyo zemini) üç referans üretildi (`refs/`):

- **Eldiven** — "First-person viewmodel of a dark fantasy grimdark fully armored gauntlet with a forearm vambrace,
  forged blackened steel plates with rivets, worn edges, leather underlayer, articulated fingers slightly curled
  as if gripping a hilt, three-quarter view, single object centered, plain light gray studio background,
  even soft lighting, no text, no logo, game-ready concept art, high detail."
- **Kör Pala** — "Dark fantasy grimdark short heavy curved single-edged war falchion, side view, blackened forged steel
  blade with nicks and scratches, tarnished brass crossguard, leather-wrapped grip with brass pommel,
  single object horizontal centered, plain light gray studio background, even soft lighting, no text, no logo,
  game-ready concept art."
- **İskelet şövalye** — "Dark fantasy grimdark armored skeleton knight, front view A-pose, blackened plate armor
  with tarnished brass trim, crowned skull, tattered dark cape, full body, single object centered,
  plain light gray studio background, even soft lighting, no text, no logo, game-ready concept art."

Hunyuan3D-2.1 çağrısı (`scripts/ai3d_shape.py`): `steps=10` (eldiven 12), `guidance_scale=5.0`, `seed=1234`,
`octree_resolution=128` (eldiven 160), `check_box_rembg=True`, `num_chunks=8000`, `randomize_seed=False`.

## Dosyalar

| Dosya | Ne | Yüz | Köşe | Doku | Boyut |
| --- | --- | ---: | ---: | --- | ---: |
| `raw/pala_shape_s10_o128.glb` | Ham Hunyuan pala şekli (dokusuz) | 12.040 | 6.022 | — | 0,22 MB |
| `raw/gauntlet_s12_o160.glb` | Ham Hunyuan eldiven şekli (dokusuz) | 131.856 | 65.908 | — | 2,37 MB |
| `raw/skeleton_knight_s10_o128.glb` | Ham Hunyuan şövalye şekli (2×2 taban plakası dahil) | 79.174 | 39.571 | — | 1,43 MB |
| `pala_ai3d.glb` | Sadeleştirilmiş + UV + pişirilmiş **pala adayı** | 8.000 | 5.010 | 1024² | 1,34 MB |
| `gauntlet_ai3d.glb` | Sadeleştirilmiş + UV + pişirilmiş **eldiven adayı** | 11.998 | 8.647 | 1024² | 1,05 MB |
| `skeleton_knight_ai3d.glb` | Sadeleştirilmiş + UV + pişirilmiş **şövalye adayı** (taban atıldı) | 10.000 | 7.925 | 1024² | 1,61 MB |
| `*_ai3d_albedo.png` | 1024×1024 albedo atlasları | — | — | — | 0,7–1,3 MB |
| `preview/*.png` | Ham ve işlenmiş modellerin yazılım rasterleyici önizlemeleri | — | — | — | — |
| `scripts/` | Kullanılan betikler: `ai3d_shape.py` (HF çağrısı), `ai3d_bake.py` (sadeleştir + UV + doku), `render_mesh.py` (önizleme) | — | — | — | — |

Boyutlar (glTF birim, sırasıyla X×Y×Z): pala 1,99 × 0,51 × 0,15; eldiven 1,30 × 1,98 × 1,34;
şövalye 0,57 × 0,85 × 0,47 (taban plakası çıkarıldıktan sonra).

## İşleme hattı (`scripts/ai3d_bake.py`)

1. `fast_simplification` ile hedef yüz sayısına sadeleştirme (pala 12k→8k, eldiven 132k→12k, şövalye 10k).
2. `xatlas` ile UV atlası (0.0.11; `Atlas(); add_mesh(V,F); generate(); get_mesh(0)`).
3. Doku pişirme: her UV texel'ine 3B konumdan renk yazma + seam taşması için en yakın dolu texel'e dilatasyon.
   - **Pala:** referans görselin maskeli ön projeksiyonu; yan yüzler %28 koyu (dövme kalınlığı hissi).
   - **Eldiven:** prosedürel — kararmış çelik gövde (#34373e–#787c84), el üstü deri panel, plaka olukları,
     pirinç halkalar (bilek, manşet kenarı, ön kol), ince dövme gürültüsü ve çizikler.
   - **Şövalye:** referansın ön projeksiyonu, yan yüzler %42 koyu; taban plakası bileşeni atılır.
4. `trimesh` PBR materyali (`baseColorTexture` = albedo, `metallicFactor` 0,35–0,75, `roughnessFactor` 0,45–0,55) ile GLB dışa aktarım.

Not: Prosedürel/ön projeksiyon dokular gerçek PBR değil; normal/AO/roughness haritası yok, yalnız albedo var.

## Unity vitrin kareleri

`unity/Assets/Resources/AI3D/` altına GLB + albedo kopyalandı; `AutoShot`'a `-hexmode ai3d` modu eklendi
(`AutoShot.cs` → `AI3DShots`). Modeller oyuna bağlanmadı; kameraya ebeveynli sergileniyor, 0,8 cd'lik
küçük bir ana ışıkla aydınlatılıyor (sahne medyanı 42,5–44,4'te kalıyor). Kareler `docs/reviews/wave28/`:

- `ai3d_1_gauntlet_dark.png` — eldiven adayı tek başına
- `ai3d_2_pala_dark.png` — pala adayı tek başına
- `ai3d_3_gauntlet_vs_hands.png` — AI eldiven (sol) mevcut ellerle (sağ) aynı karede
- `ai3d_4_pala_vs_pala.png` — AI pala (sol) mevcut eldeki palayla
- `ai3d_5_both_hud.png`, `ai3d_6_both_nohud.png` — ikisi birlikte, HUD'lu ve HUD'suz
- `ai3d_7_knight_dark.png` — iskelet şövalye adayı sahnede, zeminde
