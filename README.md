# Fantasia Chronicles (`The-game`)

Dự án game RPG 2.5D isometric xây dựng bằng **Unity `6000.7.1f1`** (`d6f3d73be958`).

---

## 1. Yêu cầu môi trường

- **Unity Editor:** `6000.7.1f1` (khuyến nghị cài đúng phiên bản qua Unity Hub để tránh lỗi chuyển đổi scene/asset).
- **Git + Git LFS:** **Bắt buộc cài đặt Git LFS** trước khi clone hoặc pull vì file `Assets/Scenes/SampleScene.unity` (`~105.5 MB`) được lưu bằng Git LFS.
- **Python 3** (tùy chọn, dùng để xuất lại danh mục Excel NPC): cần gói `openpyxl` và `Pillow`.

---

## 2. Lấy code về máy mới (Clone / Pull)

### Clone lần đầu

```powershell
git lfs install
git clone https://github.com/vietnoob2k4/The-game.git
cd The-game
```

> **Nếu lỡ clone trước khi cài Git LFS**, chạy thêm trong thư mục dự án:
> ```powershell
> git lfs install
> git lfs pull
> ```

### Pull cập nhật từ bản cũ

```powershell
git lfs install
git pull
git lfs pull
```

### Kiểm tra file scene thật (tránh lỗi file pointer LFS)

```powershell
(Get-Item "Assets/Scenes/SampleScene.unity").Length / 1MB
```

- Kết quả đúng: **`~105.5 MB`** (và 3 dòng đầu bắt đầu bằng `%YAML 1.1`).
- Nếu chỉ khoảng `0.0001 MB` (`~134 byte`), nghĩa là bạn đang có file pointer LFS — hãy chạy `git lfs pull`.

---

## 3. Mở và chạy bằng Unity

1. Mở **Unity Hub** → **Add project from disk** → chọn thư mục `The-game`.
2. Chọn đúng Unity Editor **`6000.7.1f1`** để mở.
3. Lần mở đầu tiên sẽ mất vài phút vì Unity tự tạo lại `Library/`, `Temp/`, `Logs/`, `UserSettings/` và tải các gói từ `Packages/manifest.json`.
4. Mở scene chính: `Assets/Scenes/SampleScene.unity`.
5. **Lưu ý tự dựng map/NPC chưa lưu vào scene:** Do `Library/*.done` không được đẩy lên Git, khi mở project lần đầu Unity có thể tự chạy các script `[InitializeOnLoad]` trong `Assets/Editor/Setup*.cs` (và bạn cũng có thể chạy tay qua menu **`Tools`**):
   - `Tools → Setup Reserve NPC Vault (88x88)` (dựng sảnh dự trữ `Điện Lưu Trữ` và tự gọi `Setup Reserve Vault NPCs (135)`)
   - `Tools → Setup Frozen Forest (76x76)` (kéo theo Bãi Biển Thiên Đường & Trung Nguyên Cổ Đại)
   - `Tools → Setup Miko Shrine & Refresh Japan Sprites`
   - `Tools → Setup Skeleton Realm (88x88)`
   - `Tools → Setup Forest Elf Archer NPC`

---

## 4. Phím tắt hữu ích khi chơi

- **Di chuyển / Tương tác / Chiến đấu:** Hỗ trợ cả bàn phím (`WASD`/mũi tên, `E` tương tác) và nút cảm ứng trên thiết bị di động.
- **`M` (hoặc chạm minimap góc trên bên phải):** Mở bản đồ khu vực hiện tại & bản đồ toàn thế giới.
- **Trụ dịch chuyển (Teleport Pillar):** Cho phép dịch chuyển giữa các vùng, bao gồm **Điện Lưu Trữ (Kho Nhân Vật)**.

---

## 5. Cấu trúc thư mục chính

| Đường dẫn | Mô tả |
|---|---|
| `Assets/Scenes/SampleScene.unity` | Scene chính (lưu qua **Git LFS**, `~105.5 MB`) |
| `Assets/Scripts/` | Mã nguồn runtime (map 2.5D, NPC, chiến đấu, HUD, minimap, dịch chuyển…) |
| `Assets/Editor/` | Các script Editor `Setup*.cs` dựng map, cắt sprite và bố trí NPC |
| `Assets/Sprites/` | Toàn bộ sprite nhân vật, quái vật, kiến trúc và địa hình |
| `Assets/Materials/`, `Assets/Shaders/`, `Assets/Textures/` | Vật liệu, shader và texture |
| `Packages/`, `ProjectSettings/` | Cấu hình gói và thiết lập dự án Unity |
| `Tools/build_npc_excel.py` | Script tự động xuất danh mục NPC & Quái vật ra Excel |
| `Danh_Sach_NPC_Fantasia_Chronicles.xlsx` | Bảng danh mục NPC & Quái vật hiện hành (`Tổng Quan`, `Danh Sách NPC`, `Quái Vật`) |
| `AGENTS.md` | Quy tắc bắt buộc của dự án (cập nhật Excel mỗi khi thêm/sửa/xóa NPC) |

---

## 6. Quy tắc & công cụ danh mục NPC (Excel)

Mỗi khi thêm mới, đổi tên/vai trò, đổi sprite, di chuyển vị trí hoặc xóa NPC/quái vật (xem chi tiết trong `AGENTS.md`), cập nhật lại file Excel bằng lệnh:

```powershell
python Tools/build_npc_excel.py
```

Số liệu hiện tại (theo `Danh_Sach_NPC_Fantasia_Chronicles.xlsx`):
- **Bản đồ:** `28` khu vực (Thế giới thực & Fantasia).
- **NPC:** `303` dòng (gồm **`135` nhân vật dự trữ** tại `Điện Lưu Trữ 88×88`).
- **Quái vật / Boss:** `36` dòng.

---

## 7. Build Android (APK)

Các thư mục/file build (`Builds/`, `build/`, `*.apk`, `*.aab`) được bỏ qua trong `.gitignore`. Để xuất APK trên máy mới: vào **File → Build Profiles / Build Settings → Android** trên Unity `6000.7.1f1` (cần cài sẵn module *Android Build Support* + SDK/NDK/JDK qua Unity Hub).

---

## 8. Lưu ý cho người push code mới

- Repo đã cấu hình [.gitattributes](.gitattributes) để theo dõi `Assets/Scenes/SampleScene.unity` bằng Git LFS.
- Push bình thường bằng `git push` (đảm bảo máy đã chạy `git lfs install`).
- Nếu gặp lỗi GitHub vượt dung lượng `100 MB` với một file mới khác, chạy `git lfs track "<đường_dẫn_file>"` rồi commit lại `.gitattributes` và file đó.
