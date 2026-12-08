#!/usr/bin/env bash
# 7-Zip 图标美化 · MoreModern7Zip —— Linux 图形/对话式界面
# 依赖：none（有 kdialog 或 zenity 就用对话框，没有就退化为终端菜单）
set -uo pipefail

HERE="$(cd "$(dirname "$0")" && pwd)"
TITLE="7-Zip 图标美化 · MoreModern7Zip"
LOGFILE="$(mktemp -t 7zicons.XXXXXX.log)"
trap 'rm -f "$LOGFILE"' EXIT

if command -v kdialog >/dev/null 2>&1; then
  UI=kdialog
elif command -v zenity >/dev/null 2>&1; then
  UI=zenity
else
  UI=text
fi

msg() {
  local text="$1"
  case "$UI" in
    kdialog) kdialog --title "$TITLE" --msgbox "$text" ;;
    zenity)  zenity --title "$TITLE" --info --text "$text" --no-wrap 2>/dev/null ;;
    *)       printf '%s\n' "$text" ;;
  esac
}

confirm() {
  local text="$1"
  case "$UI" in
    kdialog) kdialog --title "$TITLE" --yesno "$text" ;;
    zenity)  zenity --title "$TITLE" --question --text "$text" 2>/dev/null ;;
    *)       printf '%s [y/N] ' "$text"; read -r a; [ "$a" = "y" ] ;;
  esac
}

show_log() {
  local head="$1"
  { printf '== %s ==\n\n' "$head"; cat "$LOGFILE"; } > "$LOGFILE.view"
  case "$UI" in
    kdialog) kdialog --title "$TITLE" --textbox "$LOGFILE.view" 760 520 ;;
    zenity)  zenity --title "$TITLE" --text-info --filename "$LOGFILE.view" --width 760 --height 520 2>/dev/null ;;
    *)       cat "$LOGFILE.view" ;;
  esac
  rm -f "$LOGFILE.view"
}

run_step() {
  local action="$1"
  case "$action" in
    install)
      if confirm "把 MoreModern7Zip 图标安装到 ~/.local/share/icons/hicolor？\n\n（只影响当前用户，不需要 sudo；同名旧图标会自动备份）"; then
        bash "$HERE/install.sh" >"$LOGFILE" 2>&1
        show_log "安装结果"
      fi
      ;;
    uninstall)
      if confirm "卸载已安装的图标，并恢复安装前的原图标？"; then
        bash "$HERE/uninstall.sh" >"$LOGFILE" 2>&1
        show_log "卸载结果"
      fi
      ;;
    refresh)
      bash "$HERE/refresh.sh" >"$LOGFILE" 2>&1
      show_log "刷新图标缓存"
      ;;
    about)
      { printf '%s\n\n' "7-Zip 图标美化 · MoreModern7Zip (Linux)"
        printf '%s\n' "· 把 30 种压缩包格式的图标装进用户级图标主题 hicolor"
        printf '%s\n' "· 覆盖 KDE Plasma / GNOME / Xfce 等所有回退到 hicolor 的桌面"
        printf '%s\n\n' "· 只写 ~/.local/share/icons/hicolor，不碰系统目录，不需要 sudo"
        printf '%-22s %s\n' "安装目录" "$HOME/.local/share/icons/hicolor"
        printf '%-22s %s\n' "图标尺寸" "16 22 24 32 48 64 128 256"
        printf '%-22s %s\n\n' "MIME 映射" "$HERE/mapping.tsv"
        printf '%s\n' "命令行： ./7zIcons-gui.sh install | uninstall | refresh | about"
        printf '%s\n' "纯脚本： ./install.sh  ./uninstall.sh  ./refresh.sh"
      } > "$LOGFILE"
      show_log "关于"
      ;;
  esac
}

# 直接带参数运行（脚本/自动化用）
if [ "$#" -gt 0 ]; then
  case "$1" in
    install|uninstall|refresh|about) run_step "$1"; exit 0 ;;
    --help|-h)
      printf '%s\n' "用法: $0 [install|uninstall|refresh|about]"
      printf '%s\n' "不带参数则打开菜单界面。"
      exit 0 ;;
    *) printf 'unknown action: %s\n' "$1" >&2; exit 1 ;;
  esac
fi

# 菜单循环
while true; do
  case "$UI" in
    kdialog)
      choice=$(kdialog --title "$TITLE" --menu "选择操作：" \
        install   "安装 MoreModern7Zip 图标（当前用户）" \
        uninstall "卸载并恢复原图标" \
        refresh   "刷新图标缓存" \
        about     "关于 / 说明" \
        quit      "退出")
      rc=$?
      [ "$rc" -ne 0 ] && break
      [ "$choice" = "quit" ] && break
      run_step "$choice"
      ;;
    zenity)
      choice=$(zenity --title "$TITLE" --list --radiolist \
        --column "" --column "操作" --column "说明" \
        TRUE install "安装 MoreModern7Zip 图标（当前用户）" \
        FALSE uninstall "卸载并恢复原图标" \
        FALSE refresh "刷新图标缓存" \
        FALSE about "关于 / 说明" \
        --width 560 --height 320 2>/dev/null)
      rc=$?
      [ "$rc" -ne 0 ] && break
      [ -z "$choice" ] && break
      run_step "$choice"
      ;;
    *)
      printf '\n===== %s =====\n' "$TITLE"
      printf '  1) 安装图标\n  2) 卸载并恢复原图标\n  3) 刷新图标缓存\n  4) 关于\n  q) 退出\n'
      printf '选择: '
      read -r pick
      case "$pick" in
        1) run_step install ;;
        2) run_step uninstall ;;
        3) run_step refresh ;;
        4) run_step about ;;
        q|Q) break ;;
        *) printf '无效选择\n' ;;
      esac
      ;;
  esac
done
