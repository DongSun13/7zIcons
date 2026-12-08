#!/usr/bin/env bash
# MoreModern7Zip - uninstall MIME icons (restore the newest backup)
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ICON_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor"
SIZES=(16 22 24 32 48 64 128 256)

[ -f "$HERE/mapping.tsv" ] || { echo "mapping.tsv not found next to uninstall.sh" >&2; exit 1; }
[ -d "$HERE/../assets/icons" ] || { echo "icons folder not found (assets/icons)" >&2; exit 1; }

BACKUP="$(ls -1d "$HERE"/.backup-* 2>/dev/null | sort | tail -n 1 || true)"

removed=0
while IFS=$'\t' read -r base mimes; do
  [ -z "${base:-}" ] && continue
  case "$base" in \#*) continue ;; esac
  for size in "${SIZES[@]}"; do
    for mime in $mimes; do
      dest="$ICON_ROOT/$size/mimetypes/$mime.png"
      if [ -n "$BACKUP" ] && [ -f "$BACKUP/$size/mimetypes/$mime.png" ]; then
        cp -f "$BACKUP/$size/mimetypes/$mime.png" "$dest"
      elif [ -f "$dest" ]; then
        rm -f "$dest"
      fi
      removed=$((removed+1))
    done
  done
done < "$HERE/mapping.tsv"

echo "processed : $removed icon files"
if [ -n "$BACKUP" ]; then
  echo "restored  : from $BACKUP"
else
  echo "restored  : no backup found, removed installed icons only"
fi

bash "$HERE/refresh.sh"
