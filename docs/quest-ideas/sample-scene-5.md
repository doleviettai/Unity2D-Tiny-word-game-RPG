# SampleScene5 — Dẹp loạn đầm lầy

> Đã có công cụ dựng, cần chạy trong Unity và chơi thử. Một nhiệm vụ duy nhất cho map đầm lầy.

## Câu chuyện

Trinh sát phát hiện thủ lĩnh Goblin đang tập hợp tay sai trước cửa hang, đe dọa đường vào làng. Player nhận yêu cầu tiêu diệt thủ lĩnh, tiến vào trại rồi trở lại báo tin.

Map đã có đường quanh vũng nước, cầu gỗ, trại ở đông nam và Swamp Boss - Goblin Chief. Nhiệm vụ dùng lại boss này để tạo trận kết thúc rõ ràng.

## Nội dung tại QuestBoard và QuestCanvas

- **Tên:** Dẹp loạn đầm lầy.
- **Nơi nhận/trả:** QuestBoard trong SampleScene.
- **Mô tả:** “Thủ lĩnh Goblin đang tập hợp tay sai trước hang trong đầm lầy. Hãy đánh bại hắn, báo tin cho trinh sát rồi về bảng nhiệm vụ nhận thưởng.”
- **Mục tiêu 1:** Đánh bại thủ lĩnh Goblin — 0/1.
- **Mục tiêu 2:** Báo tin cho trinh sát — Đang làm.
- **Thưởng đề xuất:** 200 vàng + 1 giáp, dùng Gold và Armour hiện có. Công dụng giáp theo hệ thống item hiện tại; tài liệu này không bổ sung chỉ số phòng thủ.

## Các bước chơi

1. Nhận nhiệm vụ tại làng, ra cổng nam tới SampleScene5.
2. Gặp **trinh sát** gần lối vào phía bắc nếu cần hỏi hướng đi.
3. Theo đường đất và các cầu gỗ tới trại/hang phía đông nam.
4. Đánh bại đúng Swamp Boss - Goblin Chief. Có thể xử lý Goblin thường cản đường, nhưng không cần tiêu diệt đủ chín con.
5. Trở lại trinh sát gần lối vào, đọc hết đoạn xác nhận và cảm ơn.
6. Đi cổng trên về làng, tới QuestBoard nhấn Nhận thưởng.

Mục tiêu chỉ gồm một boss, không mở màn chơi mới bên trong hang, không cần chìa khóa hoặc vật phẩm rơi ngẫu nhiên.

## Lời thoại mẫu

| Thời điểm | Trinh sát nói |
| --- | --- |
| Chưa nhận nhiệm vụ | “Tôi đã báo vị trí thủ lĩnh lên làng. Hãy nhận nhiệm vụ ở bảng trước khi tiến vào trại.” |
| Đã nhận, boss còn sống | “Theo đường đất tới trại phía đông nam. Tên Goblin to lớn trước hang chính là thủ lĩnh. Hạ hắn là được.” |
| Đã hạ boss, chờ xác nhận | “Bạn đã hạ được thủ lĩnh rồi sao? Tốt quá! Tôi sẽ báo làng chuẩn bị lại đường tiếp tế. Cảm ơn bạn, hãy về bảng nhiệm vụ nhận phần thưởng.” |
| Đã xác nhận | “Tin thắng trận đã được xác nhận. Phần thưởng đang chờ bạn ở bảng nhiệm vụ trong làng.” |
| Đã nhận thưởng | “Làng đã nhận được tin rồi. Cảm ơn bạn đã giúp mọi người yên tâm hơn.” |

## Giữ nhiệm vụ vừa sức

Boss hiện có 60 máu và dùng hệ thống chiến đấu đang có. Trước mắt giữ cơ chế đó, chưa thêm nhiều giai đoạn, gọi lính hoặc chiêu thức mới. Khi chơi thử sau này mới điều chỉnh độ khó.

Không yêu cầu dọn sạch trại, thu huy hiệu hoặc vào sâu trong hang. Ba vùng bùn hiện chỉ là placeholder; nhiệm vụ không phụ thuộc cơ chế làm chậm chưa có.

## Những gì dùng lại và cần thêm sau này

- Dùng lại boss, chín Goblin thường, trại, cầu, cửa hang và đường về làng.
- Thêm NPC trinh sát ở khoảng đất an toàn gần cổng bắc, tách khỏi tầm phát hiện của Goblin. Đây là NPC đề xuất; thiết kế đầm lầy hiện tắt các NPC cũ.
- Thêm theo dõi đúng danh tính boss. Hạ một Goblin thường không hoàn thành mục tiêu này; không dùng lượng EXP nhận được để suy ra đã hạ boss.
- Ghi nhận kết quả sau khi boss bị đánh bại, không bắt Player nhặt thêm vật phẩm để chứng minh.
- Giữ trạng thái boss đã hạ và trinh sát đã xác nhận khi qua cổng; việc scene được nạp lại không tạo quyền nhận thưởng lần hai.
- Boss bị hạ chỉ hoàn thành dòng đầu. Nếu chưa nghe trinh sát xác nhận, QuestBoard chưa cho lĩnh thưởng.

## Triển khai trong project

- Gắn `QuestEnemyTarget` chỉ cho `Swamp Boss - Goblin Chief`, nhóm `SwampGoblinChief`, định danh `SwampGoblinChief_1`. Chín Goblin thường vẫn hoạt động nhưng không làm tăng tiến độ. Hạ boss trước khi nhận nhiệm vụ không được tính.
- Thêm NPC **Trinh sát** `Swamp Scout - Quest NPC` tại `(10.5, 17)`, cạnh đường vào phía bắc, dùng sprite Archer xanh. NPC có đủ 5 trạng thái hội thoại như bảng trên. Đoạn xác nhận dùng `requiredPrimaryObjectivesQuest` và `confirmQuestOnEnd`, không trao thưởng trực tiếp.
- Nhiệm vụ **Dẹp loạn đầm lầy** được thêm vào `additionalQuests` của `QuestBoard` trong `SampleScene`, giữ các nhiệm vụ đã có. Chỉ khi nhấn **Nhận thưởng** ở bảng làng mới trao **200 vàng + 1 giáp**.

### File và công cụ

- Dữ liệu nhiệm vụ, `ActorSO` trinh sát, sprite/animation và 5 file hội thoại: `Assets/World/GoblinSwamp/Quest/`.
- `Tools > Quests > Build Swamp Uprising (SampleScene5)` cập nhật dữ liệu cùng hai scene `SampleScene` và `SampleScene5`. Công cụ `Build Goblin Swamp` cũng tự gắn lại cấu hình nhiệm vụ.
- Chưa có công cụ kiểm tra tự động trong Play Mode như map 4.

Luồng QuestCanvas và các phần cần bổ sung vào hệ thống được ghi trong [tổng quan](README.md).
