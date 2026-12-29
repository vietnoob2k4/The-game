#!/usr/bin/env bash
set -euo pipefail

# Gỡ cài đặt Unity Editor & Unity Hub trên Ubuntu/Linux
# NHƯNG VẪN GIỮ NGUYÊN:
#   - Toàn bộ project Unity (bao gồm Assets/, Packages/, ProjectSettings/, Library/)
#   - Cache thư viện / gói UPM / Asset Store (~/.config/unity3d, ~/.cache/unity3d, ~/.local/share/unity3d, ~/.unity)
#   - Các thư viện hệ thống Ubuntu (libunity9, libunity-protocol-private0, libunity-scopes-json-def-desktop)
#   - Tùy chọn sao lưu riêng Android SDK/NDK/OpenJDK trước khi gỡ Editor
#
# Cách dùng:
#   ./Tools/uninstall_unity_keep_libs.sh --dry-run    # Xem trước những gì sẽ gỡ / giữ lại
#   ./Tools/uninstall_unity_keep_libs.sh              # Chạy gỡ thật (có hỏi xác nhận)

DRY_RUN=false
REMOVE_CLI=false

for arg in "$@"; do
    case "$arg" in
        --dry-run) DRY_RUN=true ;;
        --remove-cli) REMOVE_CLI=true ;;
        -h|--help)
            sed -n '3,13p' "$0"
            exit 0
            ;;
        *)
            echo "Tham số không hợp lệ: $arg" >&2
            exit 1
            ;;
    esac
done

EDITOR_ROOT="$HOME/Unity/Hub/Editor"
CLI_BIN="$HOME/.local/bin/unity"
BACKUP_ANDROID_DIR="$HOME/Android_UnityLibs_Backup"

echo "============================================================"
echo "  GỠ CÀI ĐẶT UNITY (GIỮ LẠI THƯ VIỆN & PROJECT)"
echo "============================================================"
echo ""
echo "[SẼ GỠ]"
if [ -d "$EDITOR_ROOT" ]; then
    EDITOR_SIZE="$(du -sh "$EDITOR_ROOT" 2>/dev/null | cut -f1 || echo '?')"
    echo "  - Unity Editor(s): $EDITOR_ROOT ($EDITOR_SIZE)"
    ls -1 "$EDITOR_ROOT" | sed 's/^/      * /'
else
    echo "  - Unity Editor(s): (không tìm thấy)"
fi

if dpkg -s unityhub >/dev/null 2>&1; then
    echo "  - Gói APT: unityhub (dùng 'apt remove', KHÔNG purge)"
else
    echo "  - Gói APT: unityhub (chưa cài)"
fi

if $REMOVE_CLI && [ -e "$CLI_BIN" ]; then
    echo "  - Unity CLI: $CLI_BIN"
fi

echo ""
echo "[SẼ GIỮ NGUYÊN]"
echo "  - Thư mục project & thư viện project (vd: $HOME/My project/Library)"
echo "  - $HOME/.config/unity3d (license, thiết lập, Asset Store/editor config)"
echo "  - $HOME/.cache/unity3d (UPM/package/shader/GI cache)"
echo "  - $HOME/.local/share/unity3d"
echo "  - $HOME/.unity"
echo "  - Các thư viện hệ thống Ubuntu (libunity9, ...)"
if ! $REMOVE_CLI && [ -e "$CLI_BIN" ]; then
    echo "  - Unity CLI: $CLI_BIN (thêm cờ --remove-cli nếu muốn gỡ luôn)"
fi
echo ""

if $DRY_RUN; then
    echo "[DRY-RUN] Chưa thay đổi bất kỳ file hay gói nào."
    exit 0
fi

read -r -p "Bạn có chắc muốn gỡ Unity Editor & Unity Hub? [y/N]: " CONFIRM
case "$CONFIRM" in
    y|Y|yes|YES) ;;
    *)
        echo "Đã hủy."
        exit 0
        ;;
esac

# Tùy chọn giữ lại Android SDK / NDK / OpenJDK nếu có trong Unity Editor
ANDROID_TOOLS_FOUND=()
if [ -d "$EDITOR_ROOT" ]; then
    for sub in "$EDITOR_ROOT"/*/Editor/Data/PlaybackEngines/AndroidPlayer; do
        if [ -d "$sub/SDK" ] || [ -d "$sub/NDK" ] || [ -d "$sub/OpenJDK" ]; then
            ANDROID_TOOLS_FOUND+=("$sub")
        fi
    done
fi

if [ ${#ANDROID_TOOLS_FOUND[@]} -gt 0 ]; then
    echo ""
    echo "Phát hiện thư viện Android (SDK / NDK / OpenJDK) bên trong Unity Editor:"
    for p in "${ANDROID_TOOLS_FOUND[@]}"; do
        echo "  - $p"
    done
    read -r -p "Bạn muốn di chuyển các thư viện Android này ra $BACKUP_ANDROID_DIR để giữ lại không? [Y/n]: " KEEP_ANDROID
    case "${KEEP_ANDROID:-Y}" in
        n|N|no|NO)
            echo "  -> Bỏ qua sao lưu Android SDK/NDK/OpenJDK."
            ;;
        *)
            mkdir -p "$BACKUP_ANDROID_DIR"
            for p in "${ANDROID_TOOLS_FOUND[@]}"; do
                ver="$(basename "$(dirname "$(dirname "$(dirname "$(dirname "$p")")")")")"
                dest="$BACKUP_ANDROID_DIR/$ver"
                mkdir -p "$dest"
                for lib in SDK NDK OpenJDK; do
                    if [ -d "$p/$lib" ]; then
                        echo "  -> Giữ lại $lib ($ver) -> $dest/$lib"
                        mv "$p/$lib" "$dest/$lib"
                    fi
                done
            done
            ;;
    esac
fi

echo ""
echo "1) Đóng các tiến trình Unity / Unity Hub đang chạy (nếu có)..."
pkill -f "/Editor/Unity" 2>/dev/null || true
pkill -f "/usr/bin/unityhub" 2>/dev/null || true
sleep 1

echo "2) Xóa Unity Editor binaries..."
if [ -d "$EDITOR_ROOT" ]; then
    rm -rf "$EDITOR_ROOT"
    echo "  -> Đã xóa $EDITOR_ROOT"
fi

echo "3) Gỡ gói unityhub (giữ nguyên config & cache)..."
if dpkg -s unityhub >/dev/null 2>&1; then
    sudo apt-get remove -y unityhub
else
    echo "  -> unityhub chưa được cài."
fi

if $REMOVE_CLI && [ -e "$CLI_BIN" ]; then
    echo "4) Gỡ Unity CLI..."
    rm -f "$CLI_BIN"
    echo "  -> Đã xóa $CLI_BIN"
fi

echo ""
echo "HOÀN TẤT! Unity đã được gỡ cài đặt."
echo "Tất cả project, thư mục Library/ và cache thư viện của bạn vẫn được giữ nguyên."
if [ -d "$BACKUP_ANDROID_DIR" ]; then
    echo "Thư viện Android đã giữ lại tại: $BACKUP_ANDROID_DIR"
fi
