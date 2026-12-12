# Đầm lầy – hang Goblin — SampleScene5

Mở `Assets/Scenes/SampleScene5.unity` và nhấn Play. Player bắt đầu tại `(8, 18.5)`. Cổng `Teleport_Up_To_SampleScene` nằm ở mép trên `(8, 21)`, đưa player về `(8, -5.5)` trong làng trung tâm. Cổng nam của làng đưa player trở lại đầm lầy.

- Nền `Moss Grass` có Tilemap Color **#6B7F4A**. Global Light 2D có intensity **0.6**, ngả xanh rêu.
- Đường đất ngoằn ngoèo từ phía trên qua phía tây, giữa map rồi xuống trại/hang ở đông nam.
- 11 vũng nước có Foam 8 khung hình; 4 cầu gỗ rộng 2 ô. Nước có TilemapCollider2D/CompositeCollider2D, hai cạnh cầu có BoxCollider2D.
- Vách Elevation cao ở đông nam có cửa hang lớn và cầu thang đá phía nam. Vách và phần trong cửa hang có collider; lối tiếp cận vẫn đi được.
- Trại trước hang gồm 3 Goblin House, 1 Wood Tower, TNT và nhiều thùng. Tổng 9 goblin thường, 7 trong số 10 kẻ địch tập trung ở trại nếu tính boss.
- `Swamp Boss - Goblin Chief` lớn gấp 1.7, 60 máu, sát thương 3, tầm phát hiện 4.5 ô. Boss dùng AI, animation và hệ thống chiến đấu hiện có; goblin thường có 8 máu.
- Nấm, đầu lâu, xương, biển cảnh báo, cây tối và đá rải quanh đường, vũng nước và trại.
- Ba Point Light 2D màu cam tại cửa hang, cạnh nhà và tháp. Sprite/tile dùng vật liệu **Sprite-Lit-Default** để nhận ánh sáng thực.
- Ba `Mud Zone - Placeholder` có trigger và component rỗng `SwampMudZone`. **Chưa có logic giảm tốc.**

Các lớp dưới `GoblinSwamp`: `Moss Grass`, `Winding Earth Path`, `Mud`, `Swamp Pools`, `Cave Elevation and Stairs`, `Decor`, `Water Cliff and Tree Collision`. Artwork/collider cũ được tắt. Asset nguồn không bị sửa; tile/sprite mới nằm trong `Assets/World/GoblinSwamp/SwampTileLibrary.asset`.

`SwampPresentation` sắp xếp nhân vật theo chân và áp dụng vật liệu nhận ánh sáng riêng của đầm lầy. Khi player qua cổng về làng, vật liệu trước đó được khôi phục; quay lại đầm lầy thì áp dụng lại. Confiner có Transform `(0, 0, 0)`, giới hạn thế giới `(-16, -11)` đến `(34, 25)`.

`Tools > World > Build Goblin Swamp (SampleScene5)` dựng lại thiết kế và ghi đè chỉnh sửa thủ công trong scene. `Tools > World > Verify Goblin Swamp` (Ctrl+Shift+F7) chạy kiểm tra Play Mode, kết quả ở `Logs/goblin-swamp-test.txt`.

Đã kiểm tra: collider thật của player qua cả 4 cầu, đường ngoằn ngoèo và cầu thang hang; mép cầu/nước chặn đường; đủ 10 kẻ địch, boss lớn nhận sát thương và khởi tạo 60 máu; đủ 3 trigger bùn; bật/tắt đèn cam làm thay đổi độ sáng ảnh render; camera tại 6 khu; cổng đầm lầy → làng → đầm lầy đúng tọa độ và khôi phục vật liệu player.

Ảnh toàn cảnh: [goblin-swamp.png](previews/goblin-swamp.png).
