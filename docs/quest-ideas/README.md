# Ý tưởng nhiệm vụ cho SampleScene2–5

> Thiết kế chung cho nhóm. SampleScene2 — “Kiện hàng thất lạc” và SampleScene4 — “Bình yên cho đàn cừu” đã triển khai; hai nhiệm vụ SampleScene3 và SampleScene5 dưới đây vẫn là đề xuất.
> Mỗi map 2–5 có đúng **một nhiệm vụ mới**, nhận và lĩnh thưởng tại **QuestBoard trong SampleScene**. Giữ nguyên nhiệm vụ “Khám phá Đồi Xanh” đã có ở làng trung tâm.

## Bốn nhiệm vụ được đề xuất

| Map | Bối cảnh hiện có | Nhiệm vụ | Hai mục tiêu trong QuestCanvas | Thưởng đề xuất |
| --- | --- | --- | --- | --- |
| SampleScene2 | Quần đảo nối bằng cầu gỗ | [Kiện hàng thất lạc](sample-scene-2.md) | Lấy 1 kiện hàng; nhờ người giữ bến xác nhận | 80 vàng + 1 thịt nướng |
| SampleScene3 | Rừng mê cung | [Nấm thuốc cho dân làng](sample-scene-3.md) | Thu thập 3 nấm; nhờ người hái thuốc xác nhận | 100 vàng + 2 thịt nướng |
| SampleScene4 | Nông trại, đàn cừu, 3 Goblin ngoài rào | [Bình yên cho đàn cừu](sample-scene-4.md) | Hạ 3 Goblin trộm cừu; báo tin cho bác nông dân | 120 vàng + 3 bí ngô |
| SampleScene5 | Đầm lầy, trại Goblin, thủ lĩnh trước hang | [Dẹp loạn đầm lầy](sample-scene-5.md) | Hạ thủ lĩnh Goblin; báo tin cho trinh sát | 200 vàng + 1 giáp |

Các con số thưởng là gợi ý, chưa được cân bằng qua chơi thử. Bốn nhiệm vụ độc lập, có thể nhận theo thứ tự tùy thích. Không thêm nhiệm vụ phụ hoặc chuỗi mở khóa. Mục tiêu thời lượng khoảng 3–5 phút/map, tùy tốc độ di chuyển và chiến đấu.

## Luồng chơi thống nhất

1. Player tới QuestBoard ở làng trung tâm, nhấn **K**.
2. Chọn một trong bốn nhiệm vụ. QuestCanvas hiện tên, mô tả, hai mục tiêu và thưởng.
3. Chọn **Nhận nhiệm vụ** hoặc **Từ chối**, dùng cách tương tác tương ứng các nút đang có ở SampleScene.
4. Đi tới map nhiệm vụ. Có thể mở menu nhiệm vụ để xem tiến độ.
5. Làm xong mục tiêu chính, nói chuyện hết đoạn xác nhận với NPC tại map đó.
6. NPC cảm ơn và nhắc về QuestBoard; lúc này nhiệm vụ ở trạng thái **Đủ điều kiện nhận thưởng**.
7. Về QuestBoard trong SampleScene, chọn nhiệm vụ đã đủ điều kiện. QuestCanvas hiện nút **Nhận thưởng**.
8. Chỉ sau khi nhấn nút này mới trao vàng/vật phẩm thưởng và đánh dấu **Đã nhận thưởng**.

NPC tại map hướng dẫn và xác nhận kết quả. Hội thoại cảm ơn không tự trao thưởng, không tự mở màn hình trả nhiệm vụ. Đi tới map hoặc nói chuyện xã giao trước khi làm việc chưa hoàn thành mục tiêu xác nhận.

## Trình bày trên QuestCanvas

Giữ bố cục và cách tương tác của QuestCanvas hiện có: danh sách nhiệm vụ, tên, mô tả, mục tiêu, biểu tượng và số lượng vật phẩm thưởng. Mỗi nhiệm vụ chỉ cần hai dòng mục tiêu, phù hợp ba ô mục tiêu đang được gán ở SampleScene.

| Tình huống | Nội dung mong muốn |
| --- | --- |
| Xem nhiệm vụ chưa nhận tại bảng | Hiện mô tả, mục tiêu, thưởng; có nút Nhận nhiệm vụ và Từ chối |
| Đã nhận nhưng đang làm | Hiện tiến độ và lời nhắc việc tiếp theo; chưa cho nhận thưởng |
| Mục tiêu chính xong, chưa nói chuyện NPC | Dòng đầu hoàn thành; dòng xác nhận vẫn đang làm |
| Đã được NPC xác nhận | Trong menu hiện lời nhắc về bảng; tại bảng có nút Nhận thưởng |
| Đã lĩnh thưởng | Đánh dấu đã nhận thưởng; không thể nhận lại nhiệm vụ hay thưởng |

Nhãn hiển thị ở đây là đề xuất nội dung. Không khẳng định các nút/nhãn mới đã có trong project. Không thêm dòng “Quay về bảng” thành mục tiêu thứ ba: đó là thao tác trả nhiệm vụ.

## Các quy tắc nhỏ để chơi dễ hiểu

- Mục tiêu xác nhận chỉ xong sau khi đã nhận nhiệm vụ, đạt mục tiêu chính và đọc hết hội thoại xác nhận tương ứng.
- Nhiệm vụ thu thập yêu cầu giữ đủ đồ đến lúc trả tại bảng. NPC chỉ kiểm tra/xác nhận, không lấy đồ. Bảng thu đúng số lượng yêu cầu một lần rồi trao thưởng.
- Kiện hàng nhiệm vụ không thể dùng hoặc bán. Với nấm có thể hồi máu, nếu dùng bớt thì mục tiêu thu thập thiếu trở lại; cần có điểm hái lại để tránh kẹt nhiệm vụ.
- Mục tiêu chiến đấu tính đúng nhóm địch hoặc đúng boss của nhiệm vụ, sau khi nhận nhiệm vụ. Goblin ở map khác không làm tăng tiến độ. Nếu Player đã dọn quái trước khi nhận, cần cho mục tiêu xuất hiện lại khi vào map để vẫn làm được nhiệm vụ.
- Tiến độ, xác nhận và trạng thái đã lĩnh thưởng được giữ khi đi qua cổng. Khi vào lại map, mục tiêu đã ghi nhận không bị tính thêm lần nữa.
- Không có giới hạn thời gian, hộ tống, nhiều đợt tấn công hoặc điều kiện cừu chết. “Bảo vệ cừu” là dẹp nhóm Goblin đe dọa đồng cỏ.
- Rương/loot khám phá ngoài nhiệm vụ được phân biệt với thưởng tại bảng. Riêng rương dùng chứa kiện hàng ở đảo sẽ cần đổi nội dung khi triển khai, như tài liệu map 2.

## Hiện trạng và căn cứ thiết kế

Phần SampleScene2 và SampleScene4 đã triển khai đầy đủ danh sách nhiệm vụ tại bảng làng, vật phẩm nhiệm vụ được bảo vệ, theo dõi mục tiêu hạ quái theo danh tính, mục tiêu xác nhận riêng theo nhiệm vụ và cập nhật QuestCanvas theo tiến độ. Xem chi tiết tại [map 2](sample-scene-2.md#triển-khai-trong-project) và [map 4](sample-scene-4.md#triển-khai-trong-project). Hai nhiệm vụ SampleScene3 và SampleScene5 vẫn cần nhóm triển khai tiếp.

Các căn cứ dưới đây được cập nhật theo phần triển khai map 2 và map 4:

| Thành phần hiện có | Liên quan đến ý tưởng |
| --- | --- |
| [QuestSO](../../Assets/Scripts/QuestSystem/QuestSO.cs) | Có tên, mô tả, cấp độ, danh sách mục tiêu và danh sách thưởng; mục tiêu nhận ItemSO, ActorSO, LocationSO hoặc mã nhóm địch `targetEnemyId` |
| [QuestManager](../../Assets/Scripts/QuestSystem/QuestManager.cs) | Đếm item trong túi, theo dõi nhóm/cá thể địch đã hạ theo từng nhiệm vụ, kiểm tra xác nhận/lịch sử NPC/địa điểm; khi trả nhiệm vụ sẽ thu item mục tiêu và trao các phần thưởng |
| [QuestBoard](../../Assets/Scripts/QuestSystem/QuestBoard.cs) | Có danh sách nhiệm vụ để chọn tại một bảng; bảng làng hiện gắn nhiệm vụ map 2 và map 4, sẵn chỗ cho nhóm gắn thêm map 3 và map 5 |
| [QuestLogUI](../../Assets/Scripts/QuestSystem/QuestLogUI.cs) | Đã có luồng đề nghị/nhận/trả nhiệm vụ, ô mục tiêu và ô thưởng để dùng lại |
| [DialogueSO](../../Assets/Scripts/NPC%20Script/DialogueSOs/DialogueSO.cs) và [DialogueManager](../../Assets/Scripts/NPC%20Script/DialogueScripts/DialogueManager.cs) | Có hội thoại điều kiện và khả năng đề nghị/xác nhận/trả nhiệm vụ; thiết kế này chỉ trả thưởng ở bảng |
| [Enemy_Health](../../Assets/Scripts/Enemy/Enemy_Health.cs) và [QuestEnemyTarget](../../Assets/Scripts/World/QuestEnemyTarget.cs) | Phát tín hiệu khi hạ đúng cá thể địch của nhiệm vụ và ẩn các mục tiêu đã ghi nhận khi quay lại scene |
| [QuestSupplyChest](../../Assets/Scripts/World/QuestSupplyChest.cs) | Rương map 2 cấp một kiện khi đã nhận nhiệm vụ và túi còn chỗ; giữ trạng thái khi qua cổng. Rương khám phá khác vẫn dùng ForestRewardChest |

QuestBoard trong SampleScene2 và SampleScene4 đã tắt tương tác; bảng làng đã có nhiệm vụ map 2 và map 4. Các QuestBoard trong scene 3 và 5 vẫn tham chiếu nhiệm vụ mẫu dùng chung. Thiết kế lấy bảng ở làng làm điểm nhận/trả cho cả bốn nhiệm vụ khi nhóm hoàn tất.

Nông trại SampleScene4 đã chuyển từ nhiệm vụ “Thu hoạch bí ngô” (50 vàng tại NPC) sang “Bình yên cho đàn cừu” nhận/trả tại bảng ở làng (120 vàng + 3 bí ngô); ba quả bí ngô trong ruộng giữ làm vật phẩm nhặt bình thường.

## Tiến độ các phần dùng chung và việc còn lại

1. QuestBoard ở làng đã có danh sách để hiển thị/chọn nhiệm vụ và ưu tiên nhiệm vụ đủ điều kiện trả (đã gắn map 2 và map 4). Cần gắn dữ liệu map 3 và map 5 khi triển khai xong.
2. Đã có theo dõi mục tiêu hạ quái có danh tính và tiến độ riêng cho từng nhiệm vụ (`QuestEnemyTarget` + `QuestManager`), đang dùng cho 3 `Sheep Thief Goblin` ở map 4 và sẵn sàng dùng lại cho thủ lĩnh Goblin ở map 5.
3. Đã có mục tiêu `requiresQuestConfirmation`, ghi nhận riêng theo nhiệm vụ sau khi đã nhận, đủ mục tiêu chính và hoàn tất hội thoại đúng NPC. Không dùng lịch sử HasSpokenWith cho bước xác nhận này.
4. DialogueSO đã có điều kiện riêng cho nhiệm vụ đang làm, mục tiêu chính đã xong, đã xác nhận và đã lĩnh thưởng. Dùng `requiredPrimaryObjectivesQuest` để mở lời xác nhận, tránh vòng chờ với `requiredCompletedQuests`.
5. Nội dung map 2 (kiện hàng, rương, người giữ bến) và map 4 (3 Goblin trộm cừu, bác nông dân xác nhận) đã có. Cần bổ sung nội dung map 3 và map 5 theo từng tài liệu; dùng lại Gold, Steak, Pumpkin, Mushroom và Armour đang có.
6. Đã giữ tiến độ qua chuyển scene, làm mới QuestCanvas sau thay đổi túi/hạ quái/xác nhận và chặn lĩnh thưởng lần hai. Phạm vi hiện tại là trong một phiên chơi; chưa lưu qua tắt game.

Phần map 2 và map 4 đã có công cụ kiểm tra Play Mode; map 3 và map 5 cần bài kiểm tra theo luồng tương ứng khi nhóm triển khai.

## Cách duyệt ý tưởng

Với mỗi map, nhóm chỉ cần đi qua kịch bản: nhận ở làng → làm mục tiêu chính → nghe NPC cảm ơn → về bảng nhận đúng vàng và vật phẩm. Khi đánh giá bản triển khai sau này, kiểm tra thêm nói chuyện sớm, rời map giữa chừng và quay lại bảng sau khi đã lĩnh thưởng.

Các tài liệu bố trí map hiện có: [quần đảo](../coastal-islands.md), [rừng](../forest-maze.md), [nông trại](../sunny-farm.md), [đầm lầy](../goblin-swamp.md), [làng trung tâm](../hub-village.md).
