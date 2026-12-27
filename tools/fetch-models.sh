#!/usr/bin/env bash
# fetch-models.sh — Hexwrath ham model kütüphanesini indirir (KayKit + Quaternius).
#
# Ham model dosyaları lisans tutarlılığı için repoda tutulmaz (.gitignore: _raw/).
# Bu script, docs/models/catalog-props.md içinde listelenen dosyaları
# unity/Assets/ArtGenerated/Models/_raw/ altına aynı klasör düzeniyle indirir.
#
# Kullanım (depo kökünden):
#   bash tools/fetch-models.sh              # eksik dosyaları indir (var olanlara dokunmaz)
#   bash tools/fetch-models.sh --dry-run    # sadece ne indirileceğini listele
#   bash tools/fetch-models.sh --force      # var olanları da yeniden indir
#   bash tools/fetch-models.sh --jobs 4     # paralel indirme sayısı (varsayılan 6)
#   bash tools/fetch-models.sh --target DIR # hedef klasörü değiştir (varsayılan _raw)
#
# Gereksinimler: bash, curl, python3. GitHub API anonim saatte 60 istek verir;
# script 5 API isteği kullanır. Sınırı aşmak için GITHUB_TOKEN ortam değişkeni verilebilir.
#
# Kaynaklar:
#   KayKit (CC0):   github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0
#                   github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0
#                   github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0
#   Quaternius:     ayna github.com/trebeljahr/quaternius-showcase (6 paket)
#                   ayna github.com/Papyszoo/CC0-Public-Domain-Models (Ultimate Modular Ruins, 25/90 model)
#                   Paket sayfaları CC0 diyor; site genel lisansı (quaternius.com/license.html, QAL v1.0)
#                   ham varlıkların yeniden dağıtımını yasaklıyor -> dosyalar repoda değil, burada indirilir.
#
# Toplam: 550 model dosyası (~92 MB; KayKit zindan FBX ikizleri dahil).

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
TARGET="$REPO_ROOT/unity/Assets/ArtGenerated/Models/_raw"
FORCE=0
DRY_RUN=0
JOBS=6

while [ $# -gt 0 ]; do
  case "$1" in
    --force) FORCE=1 ;;
    --dry-run) DRY_RUN=1 ;;
    --jobs) JOBS="${2:?--jobs için sayı gerekli}"; shift ;;
    --target) TARGET="$2"; shift ;;
    -h|--help) sed -n '2,30p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "Bilinmeyen seçenek: $1 (--help)" >&2; exit 2 ;;
  esac
  shift
done

for bin in curl python3; do
  command -v "$bin" >/dev/null 2>&1 || { echo "Gerekli komut yok: $bin" >&2; exit 1; }
done

mkdir -p "$TARGET"
TARGET="$(cd "$TARGET" && pwd)"

WORK="$(mktemp -d "${TMPDIR:-/tmp}/hexwrath-models.XXXXXX")"
trap 'rm -rf "$WORK" 2>/dev/null || true' EXIT

LIST="$WORK/downloads.tsv"
: > "$LIST"

api() { # api <url> <outfile>
  local hdr=(-H "Accept: application/vnd.github+json" -H "User-Agent: hexwrath-fetch-models")
  if [ -n "${GITHUB_TOKEN:-}" ]; then
    hdr+=(-H "Authorization: Bearer $GITHUB_TOKEN")
  fi
  curl -fsSL --retry 3 --retry-delay 2 --connect-timeout 20 "${hdr[@]}" "$1" -o "$2"
}

echo "Hedef: $TARGET"

# ---------------------------------------------------------------- KayKit (CC0)
kaykit() { # kaykit <repo> <api-prefix> <mode> <out-json>
  local repo="$1" prefix="$2" mode="$3" out="$4"
  api "https://api.github.com/repos/KayKit-Game-Assets/$repo/git/trees/main?recursive=1" "$out"
  python3 - "$out" "$repo" "$prefix" "$mode" "$TARGET" >> "$LIST" <<'PY'
import json, sys
tree, repo, prefix, mode, target = sys.argv[1:6]
d = json.load(open(tree, encoding='utf-8'))
if 'tree' not in d:
    sys.exit('GitHub API hatası (%s): %s' % (repo, d.get('message')))
root = {'dungeon': 'kaykit/KayKit_Dungeon_Remastered',
        'adventurers': 'kaykit/KayKit_Adventurers',
        'skeletons': 'kaykit/KayKit_Skeletons'}[mode]
base = 'https://raw.githubusercontent.com/KayKit-Game-Assets/%s/main/' % repo
out = []
for e in d['tree']:
    if e['type'] != 'blob':
        continue
    p = e['path']
    name = p.rsplit('/', 1)[-1]
    rel = None
    if p == 'LICENSE.txt':
        rel = root + '/LICENSE.txt'
    elif p.startswith(prefix):
        sub = p[len(prefix):]
        if mode == 'dungeon':
            if sub.startswith('gltf/') and sub.endswith('.glb'):
                if name.endswith('.gltf.glb'):
                    name = name[:-len('.gltf.glb')] + '.glb'
                rel = root + '/glb/' + name
            elif sub.startswith('fbx/') and sub.endswith('.fbx'):
                rel = root + '/fbx/' + name
            elif sub == 'texture/dungeon_texture.png':
                rel = root + '/textures/dungeon_texture.png'
        else:
            if sub.startswith('Characters/gltf/') and sub.endswith('.glb'):
                rel = root + '/characters/' + name
            elif sub.startswith('Assets/gltf/') and (sub.endswith('.gltf') or sub.endswith('.bin')):
                rel = root + '/items/' + name
            elif sub.startswith('Textures/') and sub.endswith('.png'):
                rel = root + '/textures/' + name
    if rel:
        out.append('%s%s\t%s/%s' % (base, p, target, rel))
sys.stdout.write('\n'.join(sorted(set(out))) + ('\n' if out else ''))
PY
}

echo "KayKit: dosya listeleri alınıyor..."
kaykit "KayKit-Dungeon-Remastered-1.0" "addons/kaykit_dungeon_remastered/Assets/" "dungeon" "$WORK/kk_dungeon.json"
kaykit "KayKit-Character-Pack-Adventures-1.0" "addons/kaykit_character_pack_adventures/" "adventurers" "$WORK/kk_adventurers.json"
kaykit "KayKit-Character-Pack-Skeletons-1.0" "addons/kaykit_character_pack_skeletons/" "skeletons" "$WORK/kk_skeletons.json"

# ---------------------------------------------------------------- Quaternius (ayna: trebeljahr/quaternius-showcase)
echo "Quaternius: dosya listesi alınıyor..."
api "https://api.github.com/repos/trebeljahr/quaternius-showcase/git/trees/main?recursive=1" "$WORK/showcase.json"
python3 - "$WORK/showcase.json" "$TARGET" >> "$LIST" <<'PY'
import json, sys
tree, target = sys.argv[1:3]
d = json.load(open(tree, encoding='utf-8'))
if 'tree' not in d:
    sys.exit('GitHub API hatası (quaternius-showcase): %s' % d.get('message'))
# kaynak klasör -> hedef klasör
PACKS = {
    'modular_dungeon_1': 'ModularDungeons_glb',        # 48 model
    'modular_dungeon_pack': 'MedievalDungeon_glb',     # 41 model
    'rpg_items_pack': 'UltimateRPG_glb',               # 106 model
    'real_time_strategy_pack': 'UltimateFantasyRTS_glb',  # 128 modelin seçilmiş 45'i
    'single_knight_pack': 'AnimatedKnight_glb',        # 9 model (sayfa 10 diyor)
    'medieval_weapons_pack': 'MedievalWeapons_glb',    # 24 model
}
# Ultimate Fantasy RTS: arenaya uyan 45 yapı (çiftlik, liman, pazar, ev gibi kalanlar dahil değil)
RTS_SELECTED = {
    'Barracks_SecondAge_Level1', 'Barracks_SecondAge_Level2', 'Barracks_SecondAge_Level3',
    'Barrel', 'Crate', 'Crate_Big_Stack2', 'Logs', 'Mine',
    'MountainLarge_Single', 'Mountain_Group_1', 'Mountain_Group_2', 'Mountain_Single',
    'Resource_Gold_1', 'Resource_Gold_2', 'Resource_Gold_3',
    'Resource_Rock_1', 'Resource_Rock_2', 'Resource_Rock_3', 'Rock', 'Rock_Group',
    'Temple_SecondAge_Level1', 'Temple_SecondAge_Level2', 'Temple_SecondAge_Level3',
    'TowerHouse_FirstAge', 'TowerHouse_SecondAge',
    'WallTowers_DoorClosed_FirstAge', 'WallTowers_DoorClosed_SecondAge',
    'WallTowers_Door_FirstAge', 'WallTowers_Door_SecondAge',
    'WallTowers_FirstAge', 'WallTowers_SecondAge', 'Wall_FirstAge', 'Wall_SecondAge',
    'WatchTower_FirstAge_Level1', 'WatchTower_FirstAge_Level2', 'WatchTower_FirstAge_Level3',
    'WatchTower_SecondAge_Level1', 'WatchTower_SecondAge_Level2', 'WatchTower_SecondAge_Level3',
    'WonderWalls_FirstAge', 'WonderWalls_SecondAge', 'Wonder_FirstAge_Level3',
    'Wonder_SecondAge_Level1', 'Wonder_SecondAge_Level2', 'Wonder_SecondAge_Level3',
}
base = 'https://raw.githubusercontent.com/trebeljahr/quaternius-showcase/main/'
out = []
for e in d['tree']:
    if e['type'] != 'blob':
        continue
    p = e['path']
    parts = p.split('/')
    if len(parts) != 4 or parts[0] != 'public' or parts[1] != 'glb' or not parts[3].endswith('.glb'):
        continue
    src_dir, name = parts[2], parts[3]
    if src_dir not in PACKS:
        continue
    if src_dir == 'real_time_strategy_pack' and name[:-4] not in RTS_SELECTED:
        continue
    out.append('%s%s\t%s/quaternius/%s/%s' % (base, p, target, PACKS[src_dir], name))
sys.stdout.write('\n'.join(sorted(out)) + ('\n' if out else ''))
PY

# ---------------------------------------------------------------- Quaternius Ultimate Modular Ruins (ayna: Papyszoo/CC0-Public-Domain-Models)
# Resmi Google Drive klasörü kotaya takıldığı için paketin yalnızca 25 modeli alınabildi.
echo "Quaternius Ruins: dosya listesi alınıyor..."
api "https://api.github.com/repos/Papyszoo/CC0-Public-Domain-Models/contents/packs/quaternius-ultimate-modular-ruins/models" "$WORK/ruins.json"
python3 - "$WORK/ruins.json" "$TARGET" >> "$LIST" <<'PY'
import json, sys
src, target = sys.argv[1:3]
d = json.load(open(src, encoding='utf-8'))
if not isinstance(d, list):
    sys.exit('GitHub API hatası (ruins): %s' % d.get('message', d))
base = 'https://raw.githubusercontent.com/Papyszoo/CC0-Public-Domain-Models/main/packs/quaternius-ultimate-modular-ruins/models/'
out = []
for e in d:
    if e.get('type') != 'dir':
        continue
    n = e['name']
    out.append('%s%s/%s.glb\t%s/quaternius/UltimateModularRuins_glb/%s.glb' % (base, n, n, target, n))
sys.stdout.write('\n'.join(sorted(out)) + ('\n' if out else ''))
PY

TOTAL=$(wc -l < "$LIST" | tr -d ' ')

# Eksik/boş olanlar (veya --force) filtrelenir
python3 - "$LIST" "$FORCE" > "$WORK/pending.tsv" <<'PY'
import os, sys
lst, force = sys.argv[1], sys.argv[2] == '1'
seen = set()
for line in open(lst, encoding='utf-8'):
    line = line.rstrip('\n')
    if not line:
        continue
    url, dest = line.split('\t', 1)
    if dest in seen:
        continue
    seen.add(dest)
    if force or not (os.path.isfile(dest) and os.path.getsize(dest) > 0):
        sys.stdout.write('%s\t%s\n' % (url, dest))
PY
PENDING=$(wc -l < "$WORK/pending.tsv" | tr -d ' ')
SKIP=$((TOTAL - PENDING))

if [ "$DRY_RUN" = 1 ]; then
  echo "Plan: $TOTAL dosya, $PENDING indirilecek, $SKIP zaten var."
  python3 - "$WORK/pending.tsv" "$TARGET" <<'PY'
import collections, sys
pend, target = sys.argv[1:3]
c = collections.Counter()
for line in open(pend, encoding='utf-8'):
    dest = line.rstrip('\n').split('\t', 1)[1]
    rel = dest[len(target) + 1:]
    c['/'.join(rel.split('/')[:2])] += 1
for k in sorted(c):
    print('  %-42s %3d dosya' % (k, c[k]))
PY
  exit 0
fi

if [ "$PENDING" -eq 0 ]; then
  echo "Her şey hazır: $TOTAL dosyanın tümü yerinde ($SKIP atlandı). Yeniden indirmek için --force."
  exit 0
fi

echo "İndiriliyor: $PENDING dosya ($JOBS paralel, $SKIP zaten var)..."

fetch_one() { # fetch_one <url> <dest>
  local url="$1" dest="$2" tmp
  mkdir -p "$(dirname "$dest")"
  tmp="$dest.part.$$"
  if curl -fsSL --retry 3 --retry-delay 2 --connect-timeout 20 -o "$tmp" "$url"; then
    mv -f "$tmp" "$dest"
  else
    rm -f "$tmp"
    echo "HATA: $url" >&2
    return 1
  fi
}
export -f fetch_one

# url<TAB>dest çiftlerini NUL ayraçlı hale getirip xargs ile paralel indir
if ! python3 - "$WORK/pending.tsv" <<'PY' | xargs -0 -n 2 -P "$JOBS" bash -c 'fetch_one "$1" "$2"' _
import sys
for line in open(sys.argv[1], encoding='utf-8'):
    url, dest = line.rstrip('\n').split('\t', 1)
    sys.stdout.write('%s\0%s\0' % (url, dest))
PY
then
  echo "Bazı dosyalar indirilemedi (yukarıdaki HATA satırları). Script'i tekrar çalıştırmak yalnızca eksikleri indirir." >&2
  exit 1
fi

# Doğrulama
python3 - "$LIST" "$TARGET" <<'PY'
import collections, os, sys
lst, target = sys.argv[1:3]
missing = []
c = collections.Counter()
for line in open(lst, encoding='utf-8'):
    line = line.rstrip('\n')
    if not line:
        continue
    dest = line.split('\t', 1)[1]
    rel = dest[len(target) + 1:]
    top = '/'.join(rel.split('/')[:2])
    c[top] += 1
    if not (os.path.isfile(dest) and os.path.getsize(dest) > 0):
        missing.append(rel)
print('Tamamlanan dosyalar:')
for k in sorted(c):
    print('  %-42s %3d' % (k, c[k]))
print('Toplam %d dosya, eksik %d.' % (sum(c.values()), len(missing)))
if missing:
    for m in missing[:20]:
        print('  eksik:', m)
    sys.exit(1)
PY
echo "Bitti. Katalog: docs/models/catalog-props.md"
