# Làng trung tâm — SampleScene

Mở `Assets/Scenes/SampleScene.unity` và nhấn Play. Player bắt đầu trong quảng trường.

- Bắc → SampleScene3; đường cát vòng bên phải lâu đài dẫn tới cầu phía bắc.
- Đông → SampleScene4.
- Nam → SampleScene5.
- Tây → SampleScene2.

Khu làng có lâu đài Blue, bốn ngôi nhà, tháp canh, NPC gần lâu đài, cửa hàng, bảng nhiệm vụ, đồng cỏ bốn con cừu, vườn bí ngô và mỏ vàng phía đông bắc. Đất liền khoảng 42 × 26 ô, camera được giới hạn trong vùng 46 × 30 ô gồm bờ nước.

Các lớp mới nằm dưới `HubVillage`: `Water`, `Ground (Flat)`, `Elevation`, `Decor`, `Collision`. Nước và các lớp va chạm dùng TilemapCollider2D kết hợp CompositeCollider2D. Thân nhà, vách đá, gốc cây và hàng rào chặn player; mép cầu được chừa thông tới các cổng.

Mọi hình ảnh lấy từ Tiny Swords có sẵn. `Assets/World/HubVillage/VillageTileLibrary.asset` chứa các tile và sprite được cắt từ những texture đó; không thay đổi file ảnh nguồn.

Các object logic ban đầu được giữ tên và định danh. Goblin được tắt riêng trong hub. Tilemap cũ được làm trống và lớp hình trang trí cũ được tắt; nội dung mới có thể chỉnh trong `HubVillage`.

`VillageDepthSort` sắp xếp nhân vật/cây/nhà theo chân, và khôi phục thứ tự của player khi sang scene khác. `VillageSheep` giữ cừu trong đồng cỏ; `VillageSpriteAnimation` chạy Foam ven bờ.

Đã kiểm tra trong Unity: đường đi từ quảng trường tới cả bốn cổng, va chạm nước/nhà/vách đá, NPC và shop, cừu di chuyển trong hàng rào, camera Confiner và tám lượt đi/về qua teleport. Các scene 2–5 không bị chỉnh sửa trong lần thiết kế này.
