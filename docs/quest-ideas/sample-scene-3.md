# SampleScene3 — Nấm thuốc cho dân làng

> Ý tưởng, chưa triển khai. Một nhiệm vụ duy nhất cho map rừng mê cung.

## Câu chuyện

Người hái thuốc cần ba cây nấm để chuẩn bị thuốc cho dân làng, nhưng Goblin xuất hiện ở các ngã rẽ khiến công việc bị gián đoạn. Player nhận yêu cầu ở làng, vào rừng hái nấm rồi nhờ người hái thuốc kiểm tra.

Nhiệm vụ khuyến khích khám phá vài nhánh mê cung, dùng vật phẩm Mushroom đã có trong project.

## Nội dung tại QuestBoard và QuestCanvas

- **Tên:** Nấm thuốc cho dân làng.
- **Nơi nhận/trả:** QuestBoard trong SampleScene.
- **Mô tả:** “Hãy thu thập 3 cây nấm trong rừng và nhờ người hái thuốc kiểm tra. Sau đó mang nấm về bảng nhiệm vụ để nhận thưởng.”
- **Mục tiêu 1:** Thu thập nấm — 0/3.
- **Mục tiêu 2:** Nhờ người hái thuốc xác nhận — Đang làm.
- **Thưởng đề xuất:** 100 vàng + 2 thịt nướng, dùng Gold và Steak hiện có.

## Các bước chơi

1. Nhận nhiệm vụ tại làng, đi cổng bắc tới SampleScene3.
2. Tìm ba điểm hái nấm: một ở nhánh cụt tây nam, một ở nhánh phía đông khu giữa, một trên đồi trung tâm có cầu thang.
3. Nhặt đủ ba nấm. Có thể né hoặc đánh Goblin trên đường; không cần tiêu diệt cả bốn con.
4. Quay lại gặp **người hái thuốc** gần lối vào phía nam và đọc hết hội thoại kiểm tra nấm.
5. Về làng qua cổng nam của rừng, tới QuestBoard nhấn Nhận thưởng.
6. Bảng thu đúng 3 nấm và trao thưởng. Nấm dư vẫn nằm trong túi.

Ba vị trí trên là điểm bố trí đề xuất, chưa phải ba vật phẩm nhặt được đã có sẵn. Tránh đặt nấm sau cây hoặc ngoài lối đi.

## Lời thoại mẫu

| Thời điểm | Người hái thuốc nói |
| --- | --- |
| Chưa nhận nhiệm vụ | “Tôi cần nấm để làm thuốc. Yêu cầu đã được đăng ở bảng nhiệm vụ trong làng rồi.” |
| Đã nhận, chưa đủ nấm | “Hãy tìm ở các nhánh rừng và trên đồi giữa map. Mang đủ ba cây về cho tôi kiểm tra nhé.” |
| Đủ nấm, chờ xác nhận | “Đúng loại nấm tôi cần rồi! Cảm ơn bạn, dân làng sẽ có thuốc sớm thôi. Giữ đủ ba cây và mang về bảng nhiệm vụ để nhận thưởng nhé.” |
| Đã xác nhận nhưng dùng mất nấm | “Bạn đã tìm đúng loại nấm. Hãy bổ sung cho đủ ba cây trước khi mang về bảng nhé.” |
| Đã nhận thưởng | “Tôi đã nhận được số nấm gửi từ bảng nhiệm vụ. Cảm ơn bạn đã giúp dân làng!” |

Nói chuyện khi túi chưa đủ nấm chỉ là hướng dẫn, chưa đánh dấu xác nhận.

## Những gì dùng lại và cần thêm sau này

- Dùng lại mê cung, đồi/cầu thang, đường về làng, Goblin và Mushroom đang có.
- Thêm NPC người hái thuốc gần cổng nam và ba điểm nấm có thể nhặt qua hệ thống Loot. Sprite nấm trang trí hiện có không tự đồng nghĩa với item nhặt được.
- Dùng loại nấm đang có để giảm asset mới: nấm đã sở hữu từ trước được tính theo tổng số trong túi. Người chơi vẫn phải nhận nhiệm vụ và được NPC xác nhận.
- Mushroom hiện có thể dùng hồi máu. Nếu dùng bớt sau xác nhận, mục tiêu số lượng thiếu trở lại và bảng chưa cho lĩnh thưởng. Các điểm hái cần có cách mọc lại khi nhiệm vụ chưa trả để tránh kẹt.
- NPC không lấy ba nấm; chỉ QuestBoard thu chúng khi Player nhận thưởng.
- Rương 100 vàng ở góc tây bắc là loot khám phá riêng, không dùng làm mục tiêu hoặc phần thưởng của nhiệm vụ này.

Luồng chung và yêu cầu giữ trạng thái qua cổng được ghi trong [tổng quan](README.md).
