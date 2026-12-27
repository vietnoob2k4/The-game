# Fantasia Chronicles — Quy tắc dự án

## Bắt buộc: Ghi lại mọi NPC / nhân vật mới vào file Excel

Mỗi khi **thêm mới, sửa tên/vai trò, đổi sprite, di chuyển vị trí, hoặc xóa bất kỳ NPC / nhân vật / quái vật nào** trong dự án (dù ở map nào thuộc Thế giới thực hay Fantasia), **bắt buộc cập nhật ngay file Excel**:

- File danh mục chính: `Danh_Sach_NPC_Fantasia_Chronicles.xlsx` (tại thư mục gốc dự án `d:\The-game\`).
- Script tạo/cập nhật tự động: `Tools/build_npc_excel.py` (`python Tools/build_npc_excel.py`).

### Quy trình cập nhật

1. Nếu nhân vật **đã được lưu vào `Assets/Scenes/SampleScene.unity`**:
   - Chạy lệnh tại thư mục gốc dự án:
     ```powershell
     python Tools/build_npc_excel.py
     ```
   - Script sẽ tự động quét toàn bộ NPC (`GymPatrolNPC25D`, `NeighborNPC25D`, `CompanionNPC25D`, `FollowNPC25D`, `BlacksmithNPC25D`, `FarmerNPC25D`, `ShopNPC25D`, `GoldShopNPC25D`, `CaveExpMerchantNPC25D`, `CityGuardCaptainNPC25D`, `ArenaLeaderRebeccaNPC25D`) và quái vật (`WolfEnemy25D`), trích xuất ảnh đại diện từ sprite sheet thực tế, tên, vai trò, bản đồ, tọa độ (`Grid`/`Local`), thoại mẫu, **`Sprite Di Chuyển`** và **`Sprite Chiến Đấu`** vào 3 sheet: **`Tổng Quan`**, **`Danh Sách NPC`** (`11` cột), **`Quái Vật`** (`12` cột).
2. Nếu nhân vật **chỉ mới tạo trong script `Assets/Editor/Setup*.cs` và Unity chưa chạy/lưu lại `SampleScene.unity`**:
   - Ghi rõ điều đó khi báo cáo **và** cập nhật bổ sung dòng tương ứng (ảnh, tên, vai trò, map, tọa độ, **`Sprite Di Chuyển`**, **`Sprite Chiến Đấu`**) trực tiếp vào `Danh_Sach_NPC_Fantasia_Chronicles.xlsx`, hoặc chạy `python Tools/build_npc_excel.py` ngay sau khi Unity lưu scene.
3. Khi thêm **map mới** có NPC:
   - Bổ sung entry tương ứng vào `MAP_INFO` trong `Tools/build_npc_excel.py` (tên map tiếng Việt, thế giới, trạng thái mở khóa, tên script map 2.5D nếu có) trước khi chạy lại script.
4. Khi thêm **script NPC mới**:
   - Đảm bảo tên script khớp filter `npc_scripts` trong `Tools/build_npc_excel.py` (chứa `NPC`, `Duelist`, `Enemy`, `Villager`, `Companion`, `Follower`, `Merchant`, `Guard`, hoặc `Shop`).

### Yêu cầu kiểm tra sau khi cập nhật Excel

- Xác nhận file `Danh_Sach_NPC_Fantasia_Chronicles.xlsx` mở/đọc lại bình thường bằng `openpyxl`, không còn chuỗi escape `\xHH` / `\uHHHH`, và số lượng ảnh nhúng khớp đúng số dòng NPC & Quái vật.
- Báo cáo rõ tên nhân vật, bản đồ, vị trí và tổng số NPC sau khi cập nhật.
