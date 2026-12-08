#!/usr/bin/env bash
# MoreModern7Zip - install MIME icons for 7-Zip archives (user scope, no sudo)
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ICON_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor"
STAMP="$(date +%Y%m%d-%H%M%S)"
BACKUP="$HERE/.backup-$STAMP"
SIZES=(16 22 24 32 48 64 128 256)

ICONS="$HERE/../assets/icons"
[ -f "$HERE/mapping.tsv" ] || { echo "mapping.tsv not found next to install.sh" >&2; exit 1; }
[ -d "$ICONS" ] || { echo "icons folder not found at $ICONS" >&2; exit 1; }

mkdir -p "$BACKUP"
installed=0
backed=0

while IFS=$'\t' read -r base mimes; do
  [ -z "${base:-}" ] && continue
  case "$base" in \#*) continue ;; esac
  for size in "${SIZES[@]}"; do
    src="$ICONS/$size/$base.png"
    [ -f "$src" ] || continue
    for mime in $mimes; do
      dest="$ICON_ROOT/$size/mimetypes/$mime.png"
      mkdir -p "$ICON_ROOT/$size/mimetypes"
      if [ -f "$dest" ] && [ ! -f "$BACKUP/$size/mimetypes/$mime.png" ]; then
        mkdir -p "$BACKUP/$size/mimetypes"
        cp -a "$dest" "$BACKUP/$size/mimetypes/$mime.png"
        backed=$((backed+1))
      fi
      cp -f "$src" "$dest"
      installed=$((installed+1))
    done
  done
done < "$HERE/mapping.tsv"

echo "installed : $installed icon files"
echo "backed up : $backed pre-existing icon files -> $BACKUP"
echo "target    : $ICON_ROOT"

bash "$HERE/refresh.sh"
echo
echo "Done. If a file manager still shows old icons, switch icon theme once or sign out."
