# SampleScene2 — Kiện hàng thất lạc

> Đã triển khai trong game. Một nhiệm vụ duy nhất cho map quần đảo; nhận và trả tại bảng trong SampleScene.

## Câu chuyện

Một kiện hàng tiếp tế của làng bị Goblin mang ra đảo xa. Người giữ bến đã gửi yêu cầu lên bảng nhiệm vụ. Player vượt các cây cầu, lấy lại kiện hàng rồi nhờ người giữ bến kiểm tra trước khi về làng lĩnh thưởng.

Map đã có năm đảo, bốn cầu, Goblin giữ đường và một rương trên đảo xa phía tây. Nhiệm vụ tận dụng đường đi này, không yêu cầu dọn sạch cả map.

## Nội dung tại QuestBoard và QuestCanvas

- **Tên:** Kiện hàng thất lạc.
- **Nơi nhận/trả:** QuestBoard trong SampleScene.
- **Mô tả:** “Goblin đã mang kiện hàng tiếp tế ra đảo xa phía tây. Hãy lấy lại kiện hàng, nhờ người giữ bến xác nhận rồi về bảng nhiệm vụ nhận thưởng.”
- **Mục tiêu 1:** Thu hồi kiện hàng tiếp tế — 0/1.
- **Mục tiêu 2:** Nhờ người giữ bến xác nhận — Đang làm.
- **Thưởng đề xuất:** 80 vàng + 1 thịt nướng, dùng Gold và Steak hiện có.

## Các bước chơi

1. Nhận nhiệm vụ tại làng, ra cổng tây tới SampleScene2.
2. Từ bãi cập bờ phía đông, qua cầu tới đảo trung tâm.
3. Theo nhánh xuống đảo nhỏ phía nam, rồi qua cầu tây tới đảo xa.
4. Tới rương để lấy **1 Kiện hàng tiếp tế**. Goblin trên đường là chướng ngại, không phải mục tiêu bắt buộc.
5. Quay lại gặp **người giữ bến** tại bãi cập bờ phía đông. Đọc hết lời xác nhận.
6. Đi cổng phải về làng, tương tác QuestBoard và nhấn Nhận thưởng.

Cổng về làng trên đảo xa vẫn có thể dùng. Nếu đi về trước khi được NPC xác nhận, QuestCanvas nhắc quay lại bãi cập bờ.

## Lời thoại mẫu

| Thời điểm | Người giữ bến nói |
| --- | --- |
| Chưa nhận nhiệm vụ | “Kiện hàng của làng bị mang ra đảo xa rồi. Nếu muốn giúp, hãy nhận yêu cầu ở bảng nhiệm vụ trong làng nhé.” |
| Đã nhận, chưa có hàng | “Từ đảo giữa, đi xuống phía nam rồi qua cầu phía tây. Kiện hàng nằm trong chiếc rương trên đảo xa.” |
| Có hàng, chờ xác nhận | “Đúng kiện hàng của làng rồi, dây buộc vẫn còn nguyên! Cảm ơn bạn. Hãy về bảng nhiệm vụ để nhận phần thưởng.” |
| Đã xác nhận | “Mình đã xác nhận giúp bạn rồi. Nhớ mang kiện hàng về trả tại bảng nhiệm vụ nhé.” |
| Đã nhận thưởng | “Nhờ bạn mà chuyến tiếp tế được tiếp tục. Cảm ơn nhiều!” |

NPC không thu kiện hàng hoặc trao thưởng. Sau xác nhận, Player giữ kiện hàng trong túi đến khi trả tại bảng.

## Triển khai trong project

- Dùng lại bố cục đảo, cầu, Goblin và rương ở đảo xa.
- Người giữ bến đứng tại `(29, 17)` trên bãi cập bờ phía đông, có biểu tượng tương tác **K** và năm trạng thái hội thoại như trên. Đoạn xác nhận gồm hai câu; đóng trước khi đọc câu cuối chưa hoàn thành mục tiêu.
- ItemSO “Kiện hàng tiếp tế” không thể dùng, bán hoặc thả. Rương bảo đảm nhận đúng một kiện. Nếu túi đầy, rương giữ hàng; dọn một ô rồi tới rương hoặc tiếp tục đứng trong vùng nhặt để lấy.
- Rương ở đảo xa đã bỏ **100 vàng trực tiếp**, thay bằng kiện hàng. 80 vàng và một thịt nướng chỉ nhận tại bảng.
- Kiện hàng chỉ xuất hiện cho nhiệm vụ đã nhận, không rơi ngẫu nhiên. Qua cổng rồi quay lại không sinh thêm kiện nếu đã lấy.
- Khi trả tại bảng, thu 1 kiện hàng, trao thưởng một lần. Nếu chỉ nhặt hàng rồi về bảng mà chưa gặp NPC, chưa được lĩnh thưởng.
- Bảng nhiệm vụ cũ trong SampleScene2 đã tắt tương tác. QuestCanvas dùng lại các ô/nút có sẵn; danh sách bảng hỗ trợ thêm nhiệm vụ của các map khác khi nhóm triển khai.
- Bảng trong SampleScene giữ nguyên nhiệm vụ “Khám phá Đồi Xanh” đã có, đồng thời bổ sung “Kiện hàng thất lạc”. Công cụ dựng nhiệm vụ chỉ thêm vào danh sách, không gỡ nhiệm vụ cũ khỏi bảng làng.
- Tiến độ giữ trong phiên chơi qua các cổng. Chưa lưu qua tắt game.

### File và công cụ

- Dữ liệu nhiệm vụ, vật phẩm, NPC và hội thoại: `Assets/World/CoastalIslands/Quest/`.
- `QuestSupplyChest` thay phần thưởng cũ của rương. `QuestManager` ghi nhận xác nhận riêng theo nhiệm vụ; lịch sử nói chuyện xã giao không hoàn thành bước này.
- `Tools > Quests > Build Lost Shipment (SampleScene2)` cập nhật dữ liệu và hai scene liên quan. Công cụ dựng toàn bộ quần đảo cũng gắn lại phần nhiệm vụ.
- `Tools > Quests > Verify Lost Shipment` kiểm tra luồng đầy đủ trong Play Mode và ghi kết quả tại `Logs/lost-shipment-test.txt`. Mọi thay đổi trạng thái trong bài kiểm tra được bỏ khi thoát Play Mode.

### Kiểm tra khi chơi thử

1. Mở SampleScene, Play, tới bảng `(3, 8.3)`, nhấn **K**. Xem tên, hai mục tiêu và thưởng; thử từ chối rồi nhận lại.
2. Đi cổng tây, lấy hàng trong rương `(-13, -4)`. Thử dùng/bán/thả hàng; thử quay về bảng ngay: chưa được nhận thưởng, có lời nhắc quay lại bãi cập bờ.
3. Gặp người giữ bến, nhấn **K** để đọc tiếp. Đóng sớm bằng **L** sau câu đầu chưa xác nhận; đọc hết cả hai câu mới hoàn thành bước cuối. NPC giữ nguyên kiện hàng trong túi và không trao thưởng.
4. Về bảng, chọn nhiệm vụ rồi bấm **Nhận thưởng**: mất một kiện, nhận đúng 80 vàng và một thịt nướng. Bảng hiện đã nhận thưởng; qua cổng rồi quay lại cũng không nhận thêm hàng/thưởng.
5. Thử tới rương/nói chuyện trước khi nhận nhiệm vụ; thử túi đầy, rời bảng khi nút nhận thưởng đang hiện và quay lại map sau mỗi bước.

Luồng chung và các giới hạn của hệ thống hiện có được ghi trong [tổng quan](README.md).
