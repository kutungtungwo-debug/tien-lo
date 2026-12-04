# Hướng dẫn lắp Scene Tuần 1 trong Godot 4.7 (.NET / C#)

## 1. Bật Autoload `DataLoader`
1. Mở **Project → Project Settings → Globals → Autoload**.
2. Chọn file `res://src/Core/DataLoader.cs`, đặt tên Node là `DataLoader`, bấm **Add**.

## 2. Tạo Scene đạn Phi Kiếm (`scenes/SwordProjectile.tscn`)
1. Tạo Scene mới với Root Node là **`Area2D`**, đặt tên `SwordProjectile`.
2. Gắn script `res://src/Gameplay/SwordProjectile.cs` vào Root.
3. Thêm Node con:
   - `CollisionShape2D` (chọn `RectangleShape2D` nhỏ, ví dụ 20x8).
   - `ColorRect` (hoặc `Sprite2D`) màu xanh ngọc để nhìn thấy phi kiếm khi test.
4. Lưu vào `res://scenes/SwordProjectile.tscn`.

## 3. Tạo Scene vật phẩm rơi (`scenes/LootDrop.tscn`)
1. Tạo Scene mới với Root Node là **`Area2D`**, đặt tên `LootDrop`.
2. Gắn script `res://src/Gameplay/LootDrop.cs`.
3. Thêm `CollisionShape2D` (`CircleShape2D`) + `ColorRect` nhỏ màu vàng/xanh lá.
4. Lưu vào `res://scenes/LootDrop.tscn`.

## 4. Tạo Scene Nhân vật (`scenes/Player.tscn`)
1. Tạo Scene mới với Root Node là **`CharacterBody2D`**, đặt tên `Player`.
2. Gắn script `res://src/Gameplay/PlayerController.cs`.
3. Ở Inspector bên phải của `Player`, kéo `res://scenes/SwordProjectile.tscn` vào ô **`Sword Projectile Scene`**.
4. Thêm Node con:
   - `CollisionShape2D` (`CircleShape2D` hoặc `CapsuleShape2D`).
   - `ColorRect` (tạm thời) + `Camera2D` (bật `Position Smoothing` cho mượt).
5. Lưu vào `res://scenes/Player.tscn`.

## 5. Tạo Scene Quái vật (`scenes/Enemy.tscn`)
1. Tạo Scene mới với Root Node là **`CharacterBody2D`**, đặt tên `Enemy`.
2. Gắn script `res://src/Gameplay/EnemyFSM.cs`.
3. Ở Inspector bên phải:
   - `Enemy Id`: `yeu_soi` (hoặc `doc_xa`, `hac_quy`, `yeu_vuong`).
   - `Loot Drop Scene`: kéo `res://scenes/LootDrop.tscn` vào.
4. Thêm `CollisionShape2D` + `ColorRect` màu đỏ.
5. Lưu vào `res://scenes/Enemy.tscn`.

## 6. Chạy thử trên `scenes/Main.tscn`
1. Tạo Scene mới (`Node2D`), đặt tên `Main`, lưu vào `res://scenes/Main.tscn`.
2. Kéo `Player.tscn` và vài `Enemy.tscn` vào `Main.tscn`.
3. Bấm nút **Build** (góc trên phải) rồi bấm **Play (F5)**!
   - **WASD**: Di chuyển 8 hướng
   - **Chuột trái**: Phóng Phi Kiếm theo hướng chuột
   - **Space / Shift**: Lướt (Dash)
   - **R**: Luyện hóa toàn bộ vật liệu trong túi thành Tu Vi
   - **B**: Đột phá Cảnh Giới (khi đủ Tu Vi)
