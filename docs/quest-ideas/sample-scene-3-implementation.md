# Triển khai “Nấm thuốc cho dân làng” — SampleScene3

> Cập nhật sau khi thêm Game Over: hết máu hiện mở màn hình thua, Chơi lại trở về làng với phiên mới và đặt lại tiến độ. Luồng tự hồi sinh tại lối vào trong báo cáo ban đầu đã được thay thế. Kiểm tra bằng `Tools > UI > Verify Game Over`; xem [hướng dẫn chơi](../player-guide.md#hết-máu-và-chơi-lại).

## Kết quả

Đã thêm nhiệm vụ vào QuestBoard ở SampleScene, giữ nhiệm vụ cũ trên bảng. Player thu thập 3 Mushroom, đọc xong thoại xác nhận của người hái thuốc ở rừng, rồi quay về đúng bảng ở làng nhận 100 Gold và 2 Steak. Nấm có trước khi nhận vẫn được tính, nhưng không thay thế bước nhận quest/xác nhận.

Chỉ thay scene SampleScene và SampleScene3. Scene 2, 4, 5 và dữ liệu nhiệm vụ Thu hoạch bí ngô không bị chỉnh. Những script dùng chung được mở rộng để phục vụ quest này và giữ các đường gọi cũ.

## Khác biệt đã kiểm chứng so với giả định

- QuestManager ban đầu chỉ theo dõi item, NPC đã nói chuyện và địa điểm. Xác nhận nhiệm vụ hiện được lưu riêng theo QuestSO + ActorSO.
- requiredCompletedQuests hiện kiểm tra IsQuestComplete của nhiệm vụ đang làm, không phải lịch sử đã nhận thưởng. Giữ nguyên ý nghĩa này cho hội thoại cũ; người hái thuốc dùng điều kiện riêng để tránh vòng chờ.
- Loot ban đầu gửi sự kiện cho inventory rồi hủy object; khi đầy túi, inventory tạo loot tràn ra ngoài. Pickup mới kiểm tra toàn bộ lượng cần nhặt trước, giữ nguyên object nếu không đủ chỗ.
- Bản đầu hồi phục Player ở lối vào sau 1 giây. Cập nhật Game Over hiện thay bằng màn hình thua và nút Chơi lại để bắt đầu phiên mới từ làng. Chưa lưu ra đĩa.
- Rương 100 vàng góc tây bắc không được gắn vào nhiệm vụ và không thay code/nội dung.

## Nội dung trong scene

| Đối tượng | Vị trí / cấu hình |
| --- | --- |
| QuestBoard ở làng | Danh sách gồm quest mẫu cũ và quest nấm mới |
| Người hái thuốc | Gần cổng nam tại gốc NPC (9, -3.5); trigger hội thoại, không collider cứng cản đường |
| Điểm nấm tây nam | (-7.5, -1.5), ID forest-medicine-southwest |
| Điểm nấm nhánh đông | (17.5, 5.5), ID forest-medicine-east |
| Điểm nấm trên đồi | (8.5, 8.5), ID forest-medicine-hill |

Nấm nhặt được là Loot thật, dùng Mushroom sẵn có. Các nấm trang trí khác vẫn là trang trí.

## Quy tắc đã thực hiện

- Runtime state nằm trong QuestManager, không ghi tiến độ vào ScriptableObject.
- Xác nhận chỉ được ghi cho quest đã nhận, sau khi người chơi đọc đến lựa chọn đóng cuối hội thoại xác nhận, và vẫn đủ 3 nấm khi kết thúc. L/Lựa chọn đóng sớm không xác nhận.
- Sáu hội thoại của NPC được xét theo thứ tự trong yêu cầu. NPC không thu nấm, trao thưởng hoặc mở màn trả quest.
- Dùng/bán/vứt/nhặt đồ phát thay đổi inventory để QuestCanvas cập nhật; xác nhận không mất nếu dùng nấm.
- Chỉ bảng có quest và đang ở đúng scene được trả nhiệm vụ này. Nút thưởng chỉ hiện khi đủ điều kiện; lúc nhấn vẫn kiểm tra lại.
- Trả thưởng mô phỏng trừ đồ và thêm toàn bộ thưởng trên bản sao dữ liệu ô túi. Nếu thất bại, chưa đổi nấm, vàng, vật phẩm hoặc trạng thái quest. Ô được giải phóng bởi 3 nấm được tính.
- Khi thành công, thu đúng 3 nấm, giữ phần dư và đánh dấu đã nhận thưởng trước khi phát thông báo. Chặn nhận lại và bấm lặp.
- Mỗi điểm nấm có ID; điểm đã hái giữ trạng thái qua scene. Khi quest đang làm và tổng nấm trong túi + Loot nấm còn nhặt được trong rừng dưới 3, sau 10 giây mọc bù phần thiếu ở điểm trống, cách Player ít nhất 1.5 đơn vị.
- Nấm người chơi vứt được lưu trong phiên và phục hồi khi vào lại scene; được tính vào tổng để tránh mọc trùng.
- Nếu túi đầy, vật phẩm dưới đất còn nguyên; có thông báo và thử nhặt lại được sau khi dọn túi.
- Hội thoại/QuestCanvas tạm dừng game, khóa chiến đấu, ẩn/khóa túi và khôi phục timeScale/con trỏ khi đóng. Chặn mở chồng modal và chặn phím đóng tác động lên modal vừa mở trong cùng frame.
- Giữ một QuestManager, inventory, Player và DialogueManager khi qua cổng. Những subscription mới có hủy đăng ký; static quest/inventory/modal được reset lúc bắt đầu Play.

## Kiểm thử đã chạy

Đã biên dịch và chạy Play Mode bằng Unity 6000.3.22f1. Để không phụ thuộc việc thao tác Editor đang mở, kiểm tra đầy đủ chạy trên bản sao tạm của Assets/Packages/ProjectSettings, dùng cùng script/scene với project.

Bài kiểm tra dùng Loot, inventory, DialogueManager, QuestLogUI và cổng thật. Khi kiểm tra đường đi, Player dùng Rigidbody2D/collider thật qua hành lang và cầu thang. Input di chuyển/AI được tắt trong bài kiểm tra để kết quả lặp lại được; việc chọn UI và kết thúc hội thoại gọi các handler đang được gắn với UI.

| Mục từ yêu cầu | Kết quả | Phạm vi đã kiểm tra |
| --- | --- | --- |
| 1. Nhận → hái → xác nhận → về làng → thưởng | Đạt tự động | Đúng 100 vàng + 2 thịt, đúng 3 nấm bị thu |
| 2. NPC trước khi nhận / chưa đủ nấm | Đạt tự động | Không ghi xác nhận |
| 3. Có sẵn 3 nấm hoặc hơn | Đạt tự động | Dùng 4 nấm ở nhiều stack; vẫn phải nhận và xác nhận |
| 4. Dùng hết nấm trước/sau xác nhận | Đạt tự động | Mọc lại đúng phần thiếu sau khoảng 10 giây; giữ xác nhận |
| 5. Đóng thoại giữa chừng | Đạt tự động | Không xác nhận; khôi phục modal/timeScale |
| 6. Đầy túi khi nhặt / trả thưởng | Đạt tự động | Loot không mất; giao dịch thất bại không thay trạng thái; ô nấm vừa trống chứa được Steak |
| 7. Chết sau xác nhận | Luồng mới | Game Over và Chơi lại về làng, đặt lại quest/túi/xác nhận; kiểm tra riêng bằng Verify Game Over |
| 8. Qua cổng 10 lần | Đạt tự động | Không mất tiến độ, không nhân đôi Player/manager/hội thoại; loot vứt qua scene còn nguyên |
| 9. Bấm liên tục tương tác / Nhận thưởng | Đạt phần nhận thưởng; chưa kiểm tra K liên tục bằng tay | Gọi handler Nhận thưởng 30 lần chỉ trả một lần; phím K thực tế cần kiểm tra thêm trong Game view |

Kiểm tra bổ sung: mở thẳng SampleScene3 không NullReference; UI xem được trong rừng và không trả thưởng ở rừng; không nhận sát thương khi UI khóa điều khiển; thiếu nấm ở thời điểm kết thúc thoại không xác nhận; quest bí ngô cũ vẫn nhận tại nông dân và trả 50 vàng. Kiểm tra khởi đầu phiên mới thấy quest chưa nhận và chưa có thưởng từ phiên trước.

Trong lượt kiểm tra cuối không ghi nhận error/exception. Các lượt đầu của project tạm từng gặp lỗi khởi tạo SearchDatabase của Unity Editor; bài kiểm tra hiện đợi Editor khởi động xong, không bỏ qua hoặc lọc error để báo đạt. Cảnh báo có sẵn về Rigidbody2D.isKinematic trong Arrow.cs chưa được sửa vì ngoài phạm vi.

Chưa kiểm tra bằng tay toàn bộ bố cục UI, tốc độ đọc tiếng Việt và spam phím trên thiết bị thật; cần làm các bước dưới đây. Chưa tạo build standalone để kiểm tra.

## Các bước trong Unity Editor

1. Dừng Play Mode nếu đang chạy, đợi Unity biên dịch xong. Nếu Editor đang giữ bản scene cũ trong bộ nhớ, mở lại SampleScene từ Assets/Scenes; không lưu đè bản scene cũ.
2. Không cần kéo thả reference hoặc chạy Build Forest Maze: asset và scene đã được nối sẵn.
3. Play SampleScene, tới QuestBoard, nhấn K, chọn Nấm thuốc cho dân làng ở danh sách rồi Nhận nhiệm vụ.
4. Đi cổng bắc sang rừng, hái nấm ở ba vị trí trên, quay lại người hái thuốc gần cổng nam. Nhấn K để đọc tiếp đến lựa chọn Đóng; đóng sau khi đọc hết.
5. Về làng qua cổng nam, mở bảng, chọn quest nấm rồi Nhận thưởng. Kiểm tra +100 vàng, +2 thịt nướng, -3 nấm.
6. Thử L/Escape/nút Đóng khi chưa đọc xong, spam K, mở menu nhiệm vụ khi đang trong rừng, dùng/vứt nấm, đầy túi và chết sau xác nhận.
7. Muốn chạy lại kiểm tra tự động: Tools > Quests > Verify Forest Medicine Quest. Công cụ chạy Play Mode, không lưu runtime vào scene; kết quả ở Logs/forest-medicine-verification.txt. Để Editor tự chạy đến khi dừng.
8. Tools > Quests > Build Forest Medicine Quest chỉ cần khi muốn dựng lại nội dung quest do công cụ này tạo. Công cụ kiểm tra scene chưa lưu và dừng nếu có chỉnh sửa chưa lưu; thao tác dựng lại thay nội dung riêng của ForestMedicine và UI thông báo/nút đóng do công cụ tạo.

Dừng rồi Play lại để bắt đầu phiên mới. Chưa có nút New Game trong game.

## File đã thay đổi

### Scene và dữ liệu

- Assets/Scenes/SampleScene.unity
- Assets/Scenes/SampleScene3.unity
- Assets/World/ForestMedicine/ForestMedicineQuest.asset
- Assets/World/ForestMedicine/Herbalist.asset
- Assets/World/ForestMedicine/Herbalist-0.asset đến Herbalist-5.asset: sáu nhánh thoại theo thứ tự yêu cầu.

### Quest và UI

- Assets/Scripts/QuestSystem/QuestSO.cs: xác nhận riêng cho mục tiêu và nơi trả quest.
- Assets/Scripts/QuestSystem/QuestManager.cs: tiến độ, xác nhận, trả thưởng an toàn, điểm hái và đồ vứt trong phiên.
- Assets/Scripts/QuestSystem/QuestBoard.cs: nhiều quest, giữ các trường quest cũ.
- Assets/Scripts/QuestSystem/QuestLogUI.cs: chọn quest, cập nhật ngay, giới hạn trả tại bảng.
- Assets/Scripts/QuestSystem/QuestEvents.cs: sự kiện UI/tiến độ/thông báo và reset.
- Assets/Scripts/QuestSystem/QuestDialogueCondition.cs: điều kiện theo quest, dùng mở rộng được cho NPC khác.
- Assets/Scripts/QuestSystem/GameplayModal.cs: khóa input, pause, con trỏ và đóng modal.
- Assets/Scripts/QuestSystem/QuestNotice.cs: thông báo ngắn trên HUD hiện có.
- Assets/Scripts/UIManager.cs: không chồng menu lên modal.

### Inventory, hội thoại và thế giới

- Assets/Scripts/Items/InventoryManager.cs: cộng/trừ/capacity và giao dịch thưởng.
- Assets/Scripts/Items/InventorySlot.cs: báo thay đổi item, chặn dùng đồ khi modal mở.
- Assets/Scripts/Items/Loot.cs: pickup một lần, không mất loot khi đầy túi.
- Assets/Scripts/Items/Shop/ShopKeeper.cs: chặn mở shop chồng modal.
- Assets/Scripts/NPC Script/DialogueSOs/DialogueSO.cs: điều kiện và callback xác nhận quest.
- Assets/Scripts/NPC Script/DialogueScripts/DialogueManager.cs: xác nhận cuối thoại, modal, một canvas.
- Assets/Scripts/NPC Script/NPC States/NPC_Talk.cs: thứ tự hội thoại tùy chọn, hủy thoại đúng cách.
- Assets/Scripts/NPC Script/NPC States/NPC_Patrol.cs: tránh gọi animator khi object không hoạt động.
- Assets/Scripts/World/ForestMedicineGathering.cs: điểm nấm, đếm nguồn nấm và mọc bù.
- Assets/Scripts/GameManager.cs: dịch vụ xuyên scene, khởi tạo Game Over và thu thập các đối tượng của phiên cũ để chơi lại.
- Assets/Scripts/PlayerScripts/PlayerHealth.cs: bảo vệ khi UI mở, ghi nhận trạng thái chết và thông báo Game Over khi hết máu.
- Assets/Scripts/PlayerScripts/PlayerMovement.cs
- Assets/Scripts/PlayerScripts/Player_Bow.cs
- Assets/Scripts/PlayerScripts/Player_ChangeEquipment.cs
- Assets/Scripts/PlayerScripts/Player_Combat.cs
- Assets/Scripts/Enemy/Enemy_Combat.cs
- Assets/Scripts/SceneChange/SceneChanger.cs
- Assets/Scripts/SkillTree/ToggleSkillTree.cs

Nhóm file điều khiển cuối chỉ thêm kiểm tra khóa thao tác khi modal đang mở.

### Công cụ, tài liệu và metadata

- Assets/Editor/ForestMedicineSetup.cs: dựng/nối dữ liệu và scene.
- Assets/Editor/VerifyForestMedicine.cs: kiểm tra Play Mode, có RunBatch cho bản sao tạm.
- docs/quest-ideas/README.md: ghi trạng thái mới của quest rừng.
- docs/quest-ideas/sample-scene-3.md: cách chơi và dữ liệu đã triển khai.
- docs/quest-ideas/sample-scene-3-implementation.md: báo cáo này.
- docs/quest-ideas/sample-scene-3-verification.txt: bản kết quả tự động cuối.
- Các file .meta tương ứng script/thư mục/asset mới do Unity tạo, được giữ cùng asset.

Không sửa Mushroom, Gold, Steak, rương thưởng hoặc dữ liệu quest bí ngô.
