# SampleScene2 — Kiện hàng thất lạc

> Ý tưởng, chưa triển khai. Một nhiệm vụ duy nhất cho map quần đảo.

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

## Những gì dùng lại và cần thêm sau này

- Dùng lại bố cục đảo, cầu, Goblin và rương ở đảo xa.
- Thêm NPC người giữ bến cạnh đường vào/cổng về làng; đây là NPC đề xuất, chưa có sẵn trong thiết kế đảo.
- Thêm ItemSO “Kiện hàng tiếp tế”, không dùng/bán, và loot bảo đảm nhận đúng một kiện.
- Rương ở đảo xa hiện trao **100 vàng trực tiếp**. Trong phương án này, đổi rương đó sang chứa kiện hàng, bỏ phần 100 vàng tự động của rương; 80 vàng và thịt nướng chỉ nhận tại bảng.
- Kiện hàng chỉ xuất hiện cho nhiệm vụ đã nhận, không rơi ngẫu nhiên. Qua cổng rồi quay lại không sinh thêm kiện nếu đã lấy.
- Khi trả tại bảng, thu 1 kiện hàng, trao thưởng một lần. Nếu chỉ nhặt hàng rồi về bảng mà chưa gặp NPC, chưa được lĩnh thưởng.

Luồng chung và các giới hạn của hệ thống hiện có được ghi trong [tổng quan](README.md).
