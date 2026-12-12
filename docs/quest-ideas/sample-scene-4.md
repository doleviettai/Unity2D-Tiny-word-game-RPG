# SampleScene4 — Bình yên cho đàn cừu

> Ý tưởng, chưa triển khai. Một nhiệm vụ duy nhất cho map nông trại, theo ví dụ bảo vệ đàn cừu của nhóm.

## Câu chuyện

Ba Goblin trú ở rìa đồng cỏ đang rình bắt cừu. Bác nông dân nhờ làng cử người tới dẹp chúng. Player tiêu diệt ba con, báo tin cho bác rồi quay về bảng nhiệm vụ nhận thưởng.

Map đã có bảy cừu trong hàng rào, bác nông dân gần nhà lớn và ba địch mang tên Sheep Thief Goblin. Vì vậy có thể dùng chính những đối tượng này.

## Nội dung tại QuestBoard và QuestCanvas

- **Tên:** Bình yên cho đàn cừu.
- **Nơi nhận/trả:** QuestBoard trong SampleScene.
- **Mô tả:** “Ba Goblin đang đe dọa đàn cừu ở nông trại phía đông. Hãy tiêu diệt chúng, báo tin cho bác nông dân rồi về bảng nhiệm vụ nhận thưởng.”
- **Mục tiêu 1:** Tiêu diệt Goblin trộm cừu — 0/3.
- **Mục tiêu 2:** Báo tin cho bác nông dân — Đang làm.
- **Thưởng đề xuất:** 120 vàng + 3 bí ngô, dùng Gold và Pumpkin hiện có.

## Các bước chơi

1. Nhận nhiệm vụ tại làng, ra cổng đông tới SampleScene4.
2. Theo đường tới đồng cỏ phía đông. Có thể hỏi bác nông dân trước để biết hướng đi, nhưng không bắt buộc.
3. Hạ đúng ba Goblin trộm cừu ở rìa đồng cỏ/trại nhỏ đông nam.
4. QuestCanvas lần lượt hiển thị 1/3, 2/3 rồi Hoàn thành ở mục tiêu đầu.
5. Quay lại bác nông dân cạnh nhà lớn, hiện ở khoảng (9, 13), đọc hết đoạn cảm ơn.
6. Dòng báo tin chuyển sang Hoàn thành. Về làng qua cổng trái, tới QuestBoard nhấn Nhận thưởng.

“Tiêu diệt hết” ở đây là hết **ba Goblin của nhóm trộm cừu**. Không yêu cầu tìm quái ở map khác.

## Lời thoại mẫu

| Thời điểm | Bác nông dân nói |
| --- | --- |
| Chưa nhận nhiệm vụ | “Ba con Goblin cứ lảng vảng ngoài đồng cỏ. Bác đã nhờ giúp trên bảng nhiệm vụ ở làng, cháu xem giúp bác nhé.” |
| Đã nhận, chưa hạ đủ ba con | “Chúng ở ngoài rào phía đông, gần trại nhỏ phía đông nam. Cháu cẩn thận nhé!” |
| Đã hạ đủ, chờ xác nhận | “Cháu đuổi hết bọn Goblin rồi à? Tốt quá, đàn cừu an toàn rồi! Cảm ơn cháu. Bác đã gửi tiền và bí ngô ở bảng nhiệm vụ, cháu về nhận nhé.” |
| Đã xác nhận | “Đàn cừu lại yên tâm gặm cỏ rồi. Cháu nhớ về bảng nhiệm vụ nhận phần thưởng nhé.” |
| Đã nhận thưởng | “Nhờ cháu mà nông trại lại yên bình. Khi rảnh cứ ghé thăm đàn cừu nhé!” |

## Giữ nhiệm vụ đơn giản

Cừu tiếp tục đi lại trong hàng rào như hiện tại. Không thêm máu cừu, đếm ngược, nhiều đợt Goblin, cơ chế dắt cừu hay AI Goblin tấn công cừu. Bảo vệ đàn cừu được thể hiện bằng câu chuyện và việc dẹp ba kẻ địch đe dọa khu vực.

Player bị hạ xử lý theo hệ thống hiện tại; không thêm điều kiện thất bại riêng cho đàn cừu.

## Những gì dùng lại và cần thay sau này

- Dùng lại bác nông dân, đàn cừu, hàng rào, ba Goblin hiện có và item thưởng.
- Thêm theo dõi ba mục tiêu cụ thể và trạng thái bác nông dân đã xác nhận nhiệm vụ. Nói chuyện trước khi hạ đủ ba con không hoàn thành dòng báo tin.
- Khi đổi scene rồi quay lại, giữ tiến độ và không đếm lại cùng một Goblin đã được ghi nhận.
- Map hiện có nhiệm vụ **Thu hoạch bí ngô**, nhận/trả trực tiếp ở bác nông dân và thưởng 50 vàng. Phương án này sẽ thay nhiệm vụ đó, chuyển nhận/trả sang bảng ở làng; bí ngô trong ruộng có thể tiếp tục là vật phẩm nhặt bình thường.
- Bác nông dân không tự mở màn hình trả nhiệm vụ sau câu cảm ơn. Nhận thưởng chỉ diễn ra tại bảng.
- Không dùng “toàn bộ nhiệm vụ đã hoàn thành” làm điều kiện mở lời cảm ơn, vì lời cảm ơn chính là mục tiêu cuối.

Luồng QuestCanvas dùng chung được ghi trong [tổng quan](README.md).
