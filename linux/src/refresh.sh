#!/usr/bin/env bash
# MoreModern7Zip - refresh desktop icon caches
set -u

ICON_ROOT="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor"

if command -v gtk-update-icon-cache >/dev/null 2>&1; then
  gtk-update-icon-cache -f -t "$ICON_ROOT" >/dev/null 2>&1 && echo "gtk-update-icon-cache: ok" || echo "gtk-update-icon-cache: skipped (no index.theme yet, harmless)"
else
  echo "gtk-update-icon-cache: not installed (harmless on KDE)"
fi

for k in kbuildsycoca6 kbuildsycoca5; do
  if command -v "$k" >/dev/null 2>&1; then
    "$k" --noincremental >/dev/null 2>&1 && echo "$k: ok"
    break
  fi
done

if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database -q "$HOME/.local/share/applications" >/dev/null 2>&1 || true
fi

echo "icon cache refreshed"
