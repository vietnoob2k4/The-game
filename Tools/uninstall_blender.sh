#!/usr/bin/env bash
set -euo pipefail

# Gỡ cài đặt Blender trên Ubuntu/Linux (Snap / APT / Flatpak)
# Mặc định GIỮ LẠI cấu hình & add-ons (~/.config/blender) và cache (~/.cache/blender).
#
# Cách dùng:
#   ./Tools/uninstall_blender.sh --dry-run        # Xem trước những gì sẽ gỡ
#   ./Tools/uninstall_blender.sh                  # Gỡ Blender (giữ config & add-ons)
#   ./Tools/uninstall_blender.sh --remove-config  # Gỡ Blender + xóa luôn config & cache

DRY_RUN=false
REMOVE_CONFIG=false

for arg in "$@"; do
    case "$arg" in
        --dry-run) DRY_RUN=true ;;
        --remove-config) REMOVE_CONFIG=true ;;
        -h|--help)
            sed -n '3,11p' "$0"
            exit 0
            ;;
        *)
            echo "Tham số không hợp lệ: $arg" >&2
            exit 1
            ;;
    esac
done

HAS_SNAP=false
HAS_APT=false
HAS_FLATPAK=false

if command -v snap >/dev/null 2>&1 && snap list blender >/dev/null 2>&1; then
    HAS_SNAP=true
fi
if dpkg -s blender >/dev/null 2>&1; then
    HAS_APT=true
fi
if command -v flatpak >/dev/null 2>&1 && flatpak info org.blender.Blender >/dev/null 2>&1; then
    HAS_FLATPAK=true
fi

echo "============================================================"
echo "  GỠ CÀI ĐẶT BLENDER"
echo "============================================================"
echo ""
echo "[SẼ GỠ]"
if $HAS_SNAP; then
    echo "  - Snap: blender ($(snap list blender | awk 'NR==2{print $2}'))"
fi
if $HAS_APT; then
    echo "  - APT: blender"
fi
if $HAS_FLATPAK; then
    echo "  - Flatpak: org.blender.Blender"
fi
if ! $HAS_SNAP && ! $HAS_APT && ! $HAS_FLATPAK; then
    echo "  - Không phát hiện bản cài Blender (Snap/APT/Flatpak)."
fi

if $REMOVE_CONFIG; then
    [ -d "$HOME/.config/blender" ] && echo "  - Config/add-ons: $HOME/.config/blender ($(du -sh "$HOME/.config/blender" 2>/dev/null | cut -f1))"
    [ -d "$HOME/.cache/blender" ] && echo "  - Cache: $HOME/.cache/blender ($(du -sh "$HOME/.cache/blender" 2>/dev/null | cut -f1))"
    [ -d "$HOME/.local/share/blender" ] && echo "  - Local data: $HOME/.local/share/blender"
else
    echo ""
    echo "[SẼ GIỮ NGUYÊN]"
    [ -d "$HOME/.config/blender" ] && echo "  - Config/add-ons: $HOME/.config/blender"
    [ -d "$HOME/.cache/blender" ] && echo "  - Cache: $HOME/.cache/blender"
    echo "  (Thêm cờ --remove-config nếu muốn xóa luôn config & cache)"
fi
echo ""

if $DRY_RUN; then
    echo "[DRY-RUN] Chưa thay đổi bất kỳ file hay gói nào."
    exit 0
fi

if ! $HAS_SNAP && ! $HAS_APT && ! $HAS_FLATPAK && ! $REMOVE_CONFIG; then
    echo "Không có gì để gỡ."
    exit 0
fi

read -r -p "Bạn có chắc muốn gỡ Blender? [y/N]: " CONFIRM
case "$CONFIRM" in
    y|Y|yes|YES) ;;
    *)
        echo "Đã hủy."
        exit 0
        ;;
esac

echo ""
echo "1) Đóng Blender đang chạy (nếu có)..."
pkill -x blender 2>/dev/null || true
sleep 1

if $HAS_SNAP; then
    echo "2) Gỡ Snap blender..."
    sudo snap remove --purge blender
fi

if $HAS_APT; then
    echo "2) Gỡ APT blender..."
    sudo apt-get remove -y blender
fi

if $HAS_FLATPAK; then
    echo "2) Gỡ Flatpak org.blender.Blender..."
    flatpak uninstall -y org.blender.Blender
fi

if $REMOVE_CONFIG; then
    echo "3) Xóa config & cache Blender..."
    rm -rf "$HOME/.config/blender" "$HOME/.cache/blender" "$HOME/.local/share/blender"
    echo "  -> Đã xóa config & cache."
fi

echo ""
echo "HOÀN TẤT! Blender đã được gỡ cài đặt."
