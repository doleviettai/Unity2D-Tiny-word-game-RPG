# Bán đảo sát đất liền — SampleScene2

Mở `Assets/Scenes/SampleScene2.unity` và nhấn Play. Điểm bắt đầu `(28, 15)` giữ nguyên tọa độ đến từ cổng tây của hub.

Chạy thẳng sang phải từ bãi cập bờ để về làng trung tâm `SampleScene`. Cổng `Teleport_Right_To_SampleScene` ở `(35.45, 15)`, trước vùng nước, đưa player đến `(-13, 12)` trong làng. Biển mũi tên bên phải chỉ lối ra; cây chắn hành lang đã được dời lên phía trên. Cổng trên đảo thưởng vẫn hoạt động riêng.

- Bãi cập bờ phía đông nối với đảo lớn trung tâm bằng cầu gỗ.
- Đảo trung tâm có Goblin House, Wood Tower, thùng tiếp tế và các goblin giữ đầu cầu.
- Nhánh phía bắc dẫn tới đảo vách đá cao với cầu thang đá rộng 2 ô, cao hai hàng tile.
- Đi từ đảo trung tâm xuống đảo nhỏ phía nam, rồi qua cầu tây để tới đảo xa nhất.
- Đảo xa nhất có rương chứa kiện hàng nhiệm vụ và cổng dạng hang đá quay về hub tại `(-13, 12)`. Rương không còn trao 100 vàng trực tiếp.
- Người giữ bến tại `(29, 17)` xác nhận kiện hàng. Nhận/trả “Kiện hàng thất lạc” tại bảng trong hub; thưởng 80 vàng và một thịt nướng. Xem [nhiệm vụ SampleScene2](quest-ideas/sample-scene-2.md).

Cả 5 đảo có nền cỏ và viền cát. Bốn cầu gỗ đều rộng 2 ô. Hai cạnh mỗi cầu có BoxCollider2D; nước ngoài đảo và mặt cầu dùng TilemapCollider2D kết hợp CompositeCollider2D để chặn nhân vật. Vách đá, gốc cây và thân công trình cũng có va chạm. Foam ven bờ và đá nổi có 8 khung hình hoạt ảnh, lệch pha để mặt nước không chuyển động đồng loạt.

Các lớp mới nằm dưới `CoastalIslands`: `Water`, `Sand Shores`, `Grass Islands`, `Bridge`, `Elevation and Stairs`, `Decor`, `Water and Cliff Collision`. Các hình trang trí cũ được tắt; object gameplay gốc được giữ. Asset nguồn không bị sửa. Tile/sprite mới nằm trong `Assets/World/CoastalIslands/IslandTileLibrary.asset`; rương dùng lại hai sprite và hệ thống Loot của cảnh rừng.

Camera có một Confiner hoạt động ở Transform `(0, 0, 0)`, giới hạn thế giới `(-24, -12)` đến `(38, 34)`. `IslandSceneActors` bổ sung sắp xếp theo chân cho player tồn tại qua teleport; thứ tự cũ được khôi phục khi sang scene khác.

`Tools > World > Build Coastal Islands (SampleScene2)` dựng lại bản thiết kế và ghi đè chỉnh sửa thủ công trong SampleScene2. `Tools > World > Verify Coastal Islands` chạy kiểm tra Play Mode; kết quả ghi ở `Logs/coastal-playtest.txt`, trạng thái runtime được bỏ khi kết thúc.

`Tools > World > Add Right Island Teleport` cập nhật riêng cổng phải. `Tools > World > Verify Right Island Teleport` cho player chạy sang phải bằng Rigidbody2D để kiểm tra trigger thực tế, điểm đến trong làng, lượt quay về đảo, camera và việc không bị chuyển ngược ngay khi xuất hiện; kết quả ghi tại `Logs/right-island-teleport-test.txt`.

Bài kiểm tra `Verify Coastal Islands` kiểm tra collider thật của player qua cả 5 đảo và 4 cầu, cầu thang, nhận đúng một kiện hàng và không nhận vàng từ rương; mép hai bên của từng cầu và mép bờ chặn đường xuống nước; camera theo player tại cả 5 đảo; đi đảo xa → hub → bãi cập bờ đúng tọa độ và giữ camera/player xuyên scene. `Tools > Quests > Verify Lost Shipment` kiểm tra riêng luồng nhận/xác nhận/trả nhiệm vụ và các trường hợp biên, ghi tại `Logs/lost-shipment-test.txt`.

Ảnh toàn cảnh: [coastal-islands.png](previews/coastal-islands.png).
