# Nông trại buổi sáng — SampleScene4

Mở `Assets/Scenes/SampleScene4.unity` và nhấn Play. Player bắt đầu tại `(-12, 6.5)`, trên đường cát từ cổng trái `Teleport_Left_To_SampleScene`. Chạy về mép trái để trở lại làng trung tâm, xuất hiện tại `(27.5, 6.5)` trong `SampleScene`.

- Vùng chơi chính khoảng 45 × 30 ô, đường cát rộng 2–3 ô chia nhánh tới các khu; có biển báo ở ngã ba.
- Khu nhà phía trên giữa gồm 3 House Yellow, 1 Tower Yellow làm kho, thùng gỗ, kiện cỏ khô và bí ngô.
- Nông dân đứng cạnh nhà lớn nhất tại `(9, 13)`. Lại gần để hiện Interacticon; nhấn **K** nói chuyện/đọc tiếp, **L** đóng hội thoại.
- Nhiệm vụ “Thu hoạch bí ngô”: nhận nhiệm vụ từ nông dân, nhặt 3 bí ngô tại hàng ruộng trên bên trái, trở lại nông dân nhận **50 vàng** qua giao diện nhiệm vụ hiện có.
- Sáu luống ruộng hình chữ nhật xếp thành 2 hàng, có hàng bí ngô và mầm cây; lối cỏ ngăn giữa các luống.
- Đồng cỏ phía đông có hàng rào gỗ, một lối mở ở cạnh trái và 7 cừu đi lại trong phạm vi rào.
- Ao ở đông bắc có Water, Foam động, đá nổi và cây ven bờ. Nước chặn player.
- Mỏ vàng phía tây bắc tựa vào Elevation thấp, cầu thang đá rộng 2 ô ở mặt nam. Vách và thân mỏ có va chạm.
- Trại Goblin nhỏ nằm sau hàng cây ở đông nam; chỉ 3 goblin ở rìa đồng cỏ, cách xa khu nhà và lối vào.

Global Light 2D có intensity `1.0`, màu sáng ấm. Hai hàng cây dày ở biên trên/dưới, bên trong chỉ có vài cây lẻ. Bụi, nấm, đá nhỏ và cỏ khô rải trên nền cỏ. Các sprite nguồn không bị sửa; sprite/tile, hội thoại, ActorSO và QuestSO của nông trại nằm trong `Assets/World/SunnyFarm/FarmTileLibrary.asset`.

Các lớp nằm dưới `SunnyFarm`: `Grass`, `Sand Roads`, `Crop Beds`, `Pond Water`, `Elevation and Stairs`, `Decor`, `Collision`. Artwork và collider nền cũ được tắt. Camera dùng một Confiner hoạt động ở Transform `(0, 0, 0)`, giới hạn thế giới `(-16, -10)` đến `(33, 25)`; player tồn tại qua teleport được bổ sung `FarmDepthSort`.

`Tools > World > Build Sunny Farm (SampleScene4)` dựng lại bản thiết kế và ghi đè các chỉnh sửa thủ công trong scene. `Tools > World > Verify Sunny Farm` (Ctrl+Shift+F8) kiểm tra Play Mode và ghi kết quả vào `Logs/sunny-farm-test.txt`.

Đã kiểm tra: collider thật của player đi tới NPC, ruộng, mỏ/cầu thang, cổng đồng cỏ, bờ ao và rìa trại Goblin; rào và nước chặn chuyển động; NPC phát nhiệm vụ, 3 bí ngô nhặt được, hoàn thành nhận đúng 50 vàng; 7 cừu ở trong rào và di chuyển; camera tại 6 khu vực; cổng nông trại → làng → nông trại giữ đúng tọa độ và player. Kiểm tra không lưu trạng thái runtime vào scene.

Ảnh toàn cảnh: [sunny-farm.png](previews/sunny-farm.png).
