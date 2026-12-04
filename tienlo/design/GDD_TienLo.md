# Game Design Document (GDD) — Tiên Lộ (2D Action Roguelike Tu Tiên)

> **Mục tiêu:** Đồ án chuyên ngành (4 tuần, làm solo trên **Godot 4.7 .NET / C#**).
> **Màn hình:** Ngang `1280x720` (16:9), Pixel Art 2D Top-down (`Nearest` filter + `Y-Sort`).

---

## 1. Tóm tắt ý tưởng (High Concept)
Người chơi nhập vai một tu sĩ bước vào con đường tu tiên: khám phá các khu vực từ **Ngoại Vi Sơn Môn** đến **Bí Cảnh Rừng Sâu** và **Tế Đàn Yêu Vương**; vừa chiến đấu tiêu diệt yêu thú để lên cấp chọn công pháp, vừa thu thập **Linh Thảo / Yêu Đan** để luyện hóa tăng **Tu Vi**, **Đột Phá Cảnh Giới** và đánh bại **Boss Yêu Vương**.

---

## 2. Luồng màn hình & Vòng lặp chơi

```mermaid
flowchart LR
	Menu["Main Menu\n(Chơi mới / Tiếp tục)"] --> Floor1["Tầng 1: Ngoại Vi\n(Quái cơ bản + Linh Thảo)"]
	Floor1 -- "Cổng Trận Pháp" --> FloorN["Tầng N: Sinh Ngẫu Nhiên\n(Quái = Trộn 2 tầng trước)"]
	FloorN -- "Cổng Trận Pháp" --> FloorN
	Floor1 & FloorN -- "Diệt đủ 10 quái thường" --> Elite["Triệu hồi Boss Tinh Anh\n(Rớt vật liệu hiếm)"]
	Floor1 & FloorN -- "HP = 0" --> Lose["Màn hình Thất Bại\n(Chơi lại)"]
```

### Vòng lặp cốt lõi (Core Loop)
1. **Khám phá & Nói chuyện NPC:** Gặp *Trưởng Thôn* / *Tiểu Hỏa* nhận hướng dẫn hoặc nhiệm vụ mở khóa bí cảnh.
2. **Chiến đấu & Nhặt EXP:** Dùng Phi Kiếm đánh yêu thú → nhận EXP → Lên cấp → **Chọn 1 trong 3 Công Pháp buff** (kiểu Roguelike).
3. **Thu thập & Tu luyện:** Hái Linh Thảo + nhặt Yêu Đan → Luyện hóa (`R`) tăng **Tu Vi** → Đủ Tu Vi bấm **Đột Phá (`B`)** lên cảnh giới mới.
4. **Qua Map & Đấu Boss:** Bước vào Vòng Trận Pháp Truyền Tống để tiến sang khu vực khó hơn và hạ **Boss Yêu Vương**.

---

## 3. Hệ thống nhân vật & Chỉ số

### 4 Thanh chỉ số chính
| Chỉ số | Màu thanh | Vai trò |
|---|---|---|
| **Sinh lực (HP)** | Đỏ | Máu nhân vật; về 0 là Thất Bại (đầy lại khi Đột Phá) |
| **Linh lực (Mana)** | Xanh dương | Tiêu hao khi dùng kỹ năng / Phi kiếm đặc biệt, tự hồi theo thời gian |
| **Nộ (Rage)** | Cam / Vàng | Tích từ 0% → 100% khi đánh trúng quái; đủ 100% tung **Đại Chiêu (`Q`)** |
| **Tu Vi (Linh khí %)** | Tím | Tăng bằng cách luyện hóa Linh Thảo / Yêu Đan; đủ 100% cho phép **Đột Phá** |

### Điều khiển
- **`WASD` / Phím mũi tên**: Di chuyển 8 hướng
- **`Chuột trái`**: Phóng Phi Kiếm theo hướng con trỏ
- **`Space` / `Shift`**: Lướt né (Dash) có bất tử ngắn
- **`Q`**: Tuyệt kỹ *Vạn Kiếm Quy Tông* (khi đủ Nộ / hết hồi chiêu)
- **`E`**: Tương tác nói chuyện với NPC
- **`R`**: Luyện hóa vật liệu trong túi thành Tu Vi
- **`B`**: Đột phá Cảnh Giới (khi đủ Tu Vi)
- **`Esc`**: Tạm dừng (Pause Menu + Lưu game)

---

## 4. Tiến trình Tu Tiên & Roguelike

### Bảng Cảnh Giới (`assets/data/realms.json`)
1. **Phàm Nhân** (Max Lv 5, Tu Vi cần: 100)
2. **Luyện Khí** (Max Lv 10, Tu Vi cần: 250)
3. **Trúc Cơ** (Max Lv 18, Tu Vi cần: 600)
4. **Kim Đan** (Max Lv 28, Tu Vi cần: 1400)
5. **Nguyên Anh** (Max Lv 40, Tu Vi cần: 3000)

### Thẻ Công Pháp khi Lên Cấp (Chọn 1 trong 3)
- *Ngự Kiếm Thuật*: +1 tia Phi Kiếm mỗi lần bắn
- *Kiếm Khí Xuyên Tâm*: Phi Kiếm xuyên thêm +1 mục tiêu
- *Tốc Kiếm Quyết*: Giảm 15% thời gian hồi chiêu đánh thường
- *Cường Thân Quyết*: +25 Sinh lực tối đa và hồi 25 HP
- *Tụ Linh Quyết*: Tăng tầm hút EXP & vật liệu +40%

---

## 5. Thiết kế Bản đồ Ngẫu Nhiên & Kẻ địch

### Sinh Map Ngẫu Nhiên (`ProceduralMapGenerator`)
Thay vì dùng map cố định, mỗi lần qua **Cổng Trận Pháp** (`CurrentFloor++`), hệ thống sẽ tự sinh một bản đồ mới:
- **Địa hình ngẫu nhiên:** Kích thước vùng đấu, chủ đề màu sắc (Rừng Xanh → Đầm Lầy → Hang Đá → Huyết Vực), cụm vật cản (đá/cây) và các bụi **Linh Thảo** rải ngẫu nhiên (luôn chừa vùng an toàn quanh điểm Spawn và Cổng).
- **Quy tắc Quái kết hợp từ 2 Map trước đó:**
  - **Tầng 1:** Quái cơ bản (`Huyết Lang`).
  - **Tầng 2:** Quái mới (`Thanh Độc Xà`) kết hợp với Tầng 1.
  - **Tầng $N \ge 3$:** Danh sách loại quái là **sự kết hợp giữa Tầng $N-1$ và Tầng $N-2$** (mở khóa thêm `Hắc Giáp Yêu` và tăng nhẹ chỉ số theo số tầng).
- **Cơ chế Boss Tinh Anh (Elite Boss):**
  - Hệ thống đếm số quái thường đã hạ (`NormalKillCount`).
  - **Cứ mỗi 10 con quái thường bị tiêu diệt**, lập tức triệu hồi **1 Boss Tinh Anh** xuất hiện gần người chơi (kích thước lớn hơn, máu & sát thương cao hơn, chắc chắn rơi vật liệu hiếm + thưởng nhiều EXP).
- **Boss Cuối (Đại Boss):** Sẽ thiết kế chi tiết ở giai đoạn sau khi hoàn thiện vòng lặp sinh map & chiến đấu.

---

## 6. Bố cục Giao diện (UI Layout `1280x720`)
- **Góc trên trái:** Avatar nhân vật + Nhãn Cảnh Giới & Cấp độ + 4 thanh chỉ số (Sinh lực, Linh lực, Nộ, Tu Vi %) + dòng nhắc Đột Phá.
- **Giữa trên:** Cụm nút nhanh gọn (*Menu / Lưu*, *Túi đồ*, *Đột phá*).
- **Góc trên phải:** **Minimap** thu nhỏ (chấm xanh = Player, chấm đỏ = Quái/Boss, chấm tím = Cổng) + Tên Map hiện tại.
- **Phía dưới (khi nói chuyện NPC):** Khung đối thoại cổ phong (tên NPC, nội dung, 1–2 nút lựa chọn).
- **Popup lớp trên:** Bảng chọn 3 Công Pháp khi lên cấp, Pause Menu, Victory, Game Over.

---

## 7. Kiến trúc kỹ thuật C# (Phục vụ Báo cáo Đồ án)
- **Persistent Session (`MapManager`):** Giữ `Player` và `HUD` cố định trong `Main.tscn`, chỉ hoán đổi scene bản đồ trong `MapContainer`.
- **FSM (`EnemyFSM` & `BossController`):** Quản lý trạng thái `Idle → Patrol → Chase → Attack → SpecialSkill → Dead`.
- **Data-driven (`DataLoader` + JSON):** Tách dữ liệu cảnh giới, vật phẩm, quái ra `assets/data/*.json`.
- **Observer Pattern (`Godot Signal`):** Tách rời hoàn toàn logic (`PlayerController`, `CultivationSystem`, `InventorySystem`) khỏi giao diện (`HUD`, `DialogueUI`).
- **Persistence (`SaveSystem`):** Lưu/tải tiến trình ra `user://save.json`.

---

## 8. Phạm vi KHÔNG LÀM (Để đảm bảo xong trong 4 tuần)
- Không làm tính năng Online / Bảng xếp hạng / Cửa hàng / Chat / CSKH.
- Không làm chế tạo trang bị nhiều ô phức tạp (tập trung vào vật liệu tăng Tu Vi & thẻ Công Pháp).
- Không làm cốt truyện rẽ nhánh quá dài (chỉ 2–3 NPC hướng dẫn & giao nhiệm vụ ngắn).
