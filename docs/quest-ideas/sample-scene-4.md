# SampleScene4 — Bình yên cho đàn cừu

> Đã triển khai trong game. Một nhiệm vụ duy nhất cho map nông trại; nhận và trả tại bảng trong SampleScene.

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

## Triển khai trong project

- Dùng lại bác nông dân tại `(9, 13)`, 7 cừu trong hàng rào gỗ, ba địch `Sheep Thief Goblin 1..3` ở rìa đồng cỏ/trại đông nam và item thưởng `Gold`, `Pumpkin`.
- Gắn `QuestEnemyTarget` cho đúng ba `Sheep Thief Goblin` với định danh riêng từng con. Hạ quái ở map khác hoặc trước khi nhận nhiệm vụ không làm tăng tiến độ; nếu dọn trước khi nhận nhiệm vụ thì khi nhận xong quay lại map cả ba Goblin vẫn xuất hiện để làm được nhiệm vụ.
- Khi đang làm nhiệm vụ, mỗi Goblin đã hạ được ghi nhận theo định danh nên QuestCanvas lần lượt hiển thị `1/3`, `2/3`, rồi `Hoàn thành`. Khi qua cổng đổi scene rồi quay lại, tiến độ được giữ nguyên và Goblin đã hạ không xuất hiện hoặc bị đếm lại.
- Thay nhiệm vụ **Thu hoạch bí ngô** (50 vàng tại NPC) bằng **Bình yên cho đàn cừu** nhận/trả tại `QuestBoard` trong `SampleScene` (giữ nguyên các nhiệm vụ đã có trên bảng làng); 3 quả bí ngô trong ruộng tiếp tục là vật phẩm nhặt bình thường. Bảng nhiệm vụ cũ trong `SampleScene4` đã tắt tương tác.
- Bác nông dân có đủ 5 trạng thái hội thoại như bảng trên. Đoạn cảm ơn dùng `requiredPrimaryObjectivesQuest` và `confirmQuestOnEnd` (gồm hai câu; đóng sớm bằng **L** trước câu cuối chưa xác nhận), không tự mở màn hình trả nhiệm vụ và không trao thưởng trực tiếp. Chỉ khi về `QuestBoard` ở làng nhấn **Nhận thưởng** mới trao đúng **120 vàng + 3 bí ngô** một lần.

### File và công cụ

- Dữ liệu nhiệm vụ, `ActorSO` bác nông dân và 5 file hội thoại: `Assets/World/SunnyFarm/Quest/`.
- Theo dõi mục tiêu hạ quái theo nhóm và từng cá thể: `QuestEnemyTarget`, `Enemy_Health`, `QuestSO`, `QuestManager`.
- `Tools > Quests > Build Peace For The Flock (SampleScene4)` cập nhật dữ liệu cùng hai scene `SampleScene` và `SampleScene4` (công cụ `Build Sunny Farm` cũng tự gắn lại cấu hình nhiệm vụ).
- `Tools > Quests > Verify Peace For The Flock` kiểm tra tự động toàn bộ luồng chơi và trường hợp biên trong Play Mode, ghi kết quả tại `Logs/peace-for-the-flock-test.txt`.

Luồng QuestCanvas dùng chung được ghi trong [tổng quan](README.md).
