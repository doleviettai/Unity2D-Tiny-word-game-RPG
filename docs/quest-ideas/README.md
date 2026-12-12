# Ý tưởng nhiệm vụ cho SampleScene2–5

> Thiết kế chung cho nhóm. SampleScene2 — “Kiện hàng thất lạc” và SampleScene3 — “Nấm thuốc cho dân làng” đã triển khai. Các nhiệm vụ mới SampleScene4–5 vẫn là đề xuất.
> Mỗi map 2–5 có đúng **một nhiệm vụ mới**, nhận và lĩnh thưởng tại **QuestBoard trong SampleScene**. Giữ nguyên nhiệm vụ “Khám phá Đồi Xanh” đã có ở làng trung tâm.
> Xem [báo cáo và kiểm thử map 3](sample-scene-3-implementation.md). Nhiệm vụ thu hoạch bí ngô hiện có được giữ nguyên.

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

SampleScene2 và SampleScene3 dùng chung danh sách bảng làng, xác nhận theo từng nhiệm vụ, giao dịch thu đồ/trao thưởng và cập nhật QuestCanvas. Xem [triển khai map 2](sample-scene-2.md#triển-khai-trong-project) và [triển khai map 3](sample-scene-3-implementation.md). Mục tiêu hạ quái và nội dung nhiệm vụ mới map 4–5 vẫn cần nhóm triển khai tiếp.

Các căn cứ dưới đây được cập nhật theo phần triển khai map 2 và map 3:

| Thành phần hiện có | Liên quan đến ý tưởng |
| --- | --- |
| [QuestSO](../../Assets/Scripts/QuestSystem/QuestSO.cs) | Có tên, mô tả, cấp độ, danh sách mục tiêu và danh sách thưởng; mục tiêu hiện nhận ItemSO, ActorSO hoặc LocationSO |
| [QuestManager](../../Assets/Scripts/QuestSystem/QuestManager.cs) | Đếm item trong túi, kiểm tra lịch sử NPC/địa điểm; khi trả nhiệm vụ sẽ thu item mục tiêu và trao các phần thưởng |
| [QuestBoard](../../Assets/Scripts/QuestSystem/QuestBoard.cs) | Bảng làng giữ “Khám phá Đồi Xanh”, đồng thời có nhiệm vụ map 2 và map 3. Danh sách mới dùng additionalQuests, tương thích dữ liệu quests cũ |
| [QuestLogUI](../../Assets/Scripts/QuestSystem/QuestLogUI.cs) | Đã có luồng đề nghị/nhận/trả nhiệm vụ, ô mục tiêu và ô thưởng để dùng lại |
| [DialogueSO](../../Assets/Scripts/NPC%20Script/DialogueSOs/DialogueSO.cs) và [DialogueManager](../../Assets/Scripts/NPC%20Script/DialogueScripts/DialogueManager.cs) | Có hội thoại điều kiện và khả năng đề nghị/trả nhiệm vụ; thiết kế này chỉ trả thưởng ở bảng |
| [Enemy_Health](../../Assets/Scripts/Enemy/Enemy_Health.cs) | Có sự kiện hạ quái truyền EXP, chưa truyền danh tính mục tiêu nhiệm vụ |
| [QuestSupplyChest](../../Assets/Scripts/World/QuestSupplyChest.cs) | Rương map 2 cấp một kiện khi đã nhận nhiệm vụ và túi còn chỗ; giữ trạng thái khi qua cổng. Rương khám phá khác vẫn dùng ForestRewardChest |

QuestBoard trong SampleScene2 đã tắt tương tác; nhiệm vụ map 2 và map 3 chỉ trả thưởng ở bảng làng. Thiết kế lấy bảng ở làng làm điểm nhận/trả cho cả bốn nhiệm vụ khi nhóm hoàn tất.

Nông trại hiện có “Thu hoạch bí ngô”, do nông dân phát và trả 50 vàng. Nếu chọn phương án map 4 dưới đây, nhiệm vụ bảo vệ cừu sẽ **thay** nhiệm vụ thu hoạch trong thiết kế sau này, để map vẫn chỉ có một nhiệm vụ. Tài liệu này chưa thay nội dung hiện có.

## Tiến độ các phần dùng chung và việc còn lại

1. QuestBoard ở làng đã có danh sách để hiển thị/chọn nhiệm vụ và ưu tiên nhiệm vụ đủ điều kiện trả. Cần gắn dữ liệu nhiệm vụ mới map 4–5 khi triển khai xong.
2. Theo dõi mục tiêu hạ quái có danh tính và tiến độ riêng cho từng nhiệm vụ. Hai map 4–5 cần phần này; hệ thống hiện chưa có loại mục tiêu đó.
3. Đã có mục tiêu `requiresQuestConfirmation`, ghi nhận riêng theo nhiệm vụ sau khi đã nhận, đủ mục tiêu chính và hoàn tất hội thoại đúng NPC. Không dùng lịch sử HasSpokenWith cho bước xác nhận này.
4. DialogueSO đã có điều kiện riêng cho nhiệm vụ đang làm, mục tiêu chính đã xong, đã xác nhận và đã lĩnh thưởng. Dùng `requiredPrimaryObjectivesQuest` để mở lời xác nhận, tránh vòng chờ với `requiredCompletedQuests`.
5. Kiện hàng, rương và người giữ bến map 2; các điểm nấm và người hái thuốc map 3 đã có. Cần bổ sung nội dung nhiệm vụ mới map 4–5 theo từng tài liệu.
6. Đã giữ tiến độ qua chuyển scene, làm mới QuestCanvas sau thay đổi túi/xác nhận và chặn lĩnh thưởng lần hai. Các map chiến đấu cần phát sự kiện cập nhật tiến độ khi bổ sung mục tiêu hạ quái. Phạm vi hiện tại là trong một phiên chơi; chưa lưu qua tắt game.

Map 2 và map 3 đã có công cụ kiểm tra Play Mode. `Tools > Quests > Verify Lost Shipment` kiểm tra cả phiên nhận đồng thời ba nhiệm vụ: hoàn tất map 2 rồi map 3, giữ nguyên nhiệm vụ Đồi Xanh đang làm. `Tools > Quests > Verify Forest Medicine Quest` kiểm tra sâu việc dùng nấm, mọc lại, túi đầy, hồi phục và qua cổng. Các bài kiểm tra ghi kết quả trong `Logs/`.

Các công cụ dựng nhiệm vụ chỉ bổ sung dữ liệu của map tương ứng vào `additionalQuests`, giữ các nhiệm vụ đã có. Điều kiện hội thoại map 2 và `questCondition` map 3 dùng cùng trạng thái xác nhận trong QuestManager; mỗi lần kết thúc hội thoại chỉ xác nhận một lần. Phần thưởng của cả hai map dùng giao dịch kiểm tra túi trước khi thu đồ và đánh dấu hoàn thành.

## Cách duyệt ý tưởng

Với mỗi map, nhóm chỉ cần đi qua kịch bản: nhận ở làng → làm mục tiêu chính → nghe NPC cảm ơn → về bảng nhận đúng vàng và vật phẩm. Khi đánh giá bản triển khai sau này, kiểm tra thêm nói chuyện sớm, rời map giữa chừng và quay lại bảng sau khi đã lĩnh thưởng.

Các tài liệu bố trí map hiện có: [quần đảo](../coastal-islands.md), [rừng](../forest-maze.md), [nông trại](../sunny-farm.md), [đầm lầy](../goblin-swamp.md), [làng trung tâm](../hub-village.md).
