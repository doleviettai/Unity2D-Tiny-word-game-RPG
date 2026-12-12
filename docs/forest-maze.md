# Rừng mê cung — SampleScene3

Mở `Assets/Scenes/SampleScene3.unity` và nhấn Play. Nhân vật bắt đầu tại `(8, -5.5)`, ngay phía trên cổng `Teleport_Down_To_SampleScene` ở mép nam. Cổng nối về làng; cổng bắc trong làng đưa nhân vật trở lại lối vào rừng.

- Nền cỏ liền mạch, tông xanh tối nhẹ (Tilemap Color khoảng 0.8).
- Cây dày tạo tường có va chạm; hành lang rộng 3 ô.
- Ba ngõ cụt: bí ngô và xương ở tây nam, nấm ở nhánh phía đông khu giữa, biển đầu lâu ở nhánh phía tây bắc.
- Khoảng trống trung tâm có đồi Elevation và cầu thang đá rộng 2 ô ở phía nam. Vách đồi chặn ba phía, cầu thang cho phép đi lên.
- Bốn goblin ở các ngã rẽ, cách xa lối vào ít nhất 8 ô.
- Rương ở cuối nhánh dài nhất, góc tây bắc; lại gần sẽ mở và nhận 100 vàng qua hệ thống Loot hiện có. Mỗi rương chỉ trao thưởng một lần trong lượt vào scene.

Các lớp có thể chỉnh dưới `ForestMaze`: `Ground (Flat)`, `Elevation`, `Decor`, `Collision`. Những object logic cũ vẫn được giữ; hình trang trí và va chạm cũ đã được tắt. Asset nguồn không bị sửa. Sprite/tile mới và hai trạng thái của rương nằm trong `Assets/World/ForestMaze/ForestTileLibrary.asset`.

`Tools > World > Build Forest Maze (SampleScene3)` dựng lại bản thiết kế này và ghi đè các chỉnh sửa thủ công trong scene. `BuildForestMaze.Build` cũng chạy được bằng Unity batch mode.

Đã xác minh bằng `VerifyForestMaze.Run` trong Play Mode: nhân vật với collider thật đi qua ba ngõ cụt, lên cầu thang, tới rương và nhận đúng 100 vàng; cổng đi rừng → làng → rừng đúng tọa độ; nhân vật được giữ thứ tự hiển thị theo chân khi quay lại. Kiểm tra không lưu thay đổi runtime vào scene.

Camera dùng một vùng `Confiner` hoạt động tại Transform `(0, 0, 0)`, giới hạn thế giới từ `(-13, -8)` đến `(29, 22)`. Vùng Confiner cũ đã được tắt. `ConfinerFinder` gán vùng giới hạn của scene hiện tại khi bắt đầu Play và khi chuyển scene, làm mới bộ nhớ đệm Cinemachine và giữ mục tiêu theo dõi là player đang tồn tại.

`Tools > World > Fix Forest Camera` sửa riêng camera và lưu scene, không dựng lại mê cung. `Tools > World > Verify Forest Camera` kiểm tra camera thật qua 10 vị trí (gồm hành lang phải), đi cổng rừng → làng → rừng rồi kiểm tra mép phải lần nữa. Kết quả ghi trong `Logs/forest-camera-test.txt`; trạng thái runtime được bỏ khi kết thúc.

Ảnh toàn cảnh: [forest-maze.png](previews/forest-maze.png).
