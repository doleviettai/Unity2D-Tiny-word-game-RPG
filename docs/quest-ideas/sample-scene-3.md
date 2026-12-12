# SampleScene3 — Nấm thuốc cho dân làng

> Đã triển khai trong project. Chi tiết thay đổi, kiểm thử và giới hạn tại [báo cáo triển khai](sample-scene-3-implementation.md).

## Câu chuyện

Người hái thuốc cần ba cây nấm để chuẩn bị thuốc cho dân làng. Player nhận yêu cầu ở làng, đi vào rừng mê cung hái nấm rồi quay lại nhờ người hái thuốc kiểm tra.

## Dữ liệu nhiệm vụ

- **Tên:** Nấm thuốc cho dân làng.
- **Nhận/trả:** QuestBoard tại SampleScene.
- **Mô tả:** “Hãy thu thập 3 cây nấm trong rừng và nhờ người hái thuốc kiểm tra. Sau đó mang nấm về bảng nhiệm vụ để nhận thưởng.”
- **Mục tiêu 1:** Thu thập nấm — x/3.
- **Mục tiêu 2:** Nhờ người hái thuốc xác nhận — Đang làm / Hoàn thành.
- **Thưởng:** 100 Gold + 2 Steak, dùng asset sẵn có.
- **Trạng thái:** Chưa nhận → Đang làm → Đủ điều kiện nhận thưởng → Đã nhận thưởng.

## Cách chơi

1. Tại làng trung tâm, tới QuestBoard và nhấn K. Chọn nhiệm vụ nấm trong danh sách, rồi Nhận nhiệm vụ. Từ chối vẫn nhận lại được.
2. Đi cổng bắc sang SampleScene3.
3. Thu thập đủ ba nấm: nhánh cụt tây nam (-7.5, -1.5), nhánh đông khu giữa (17.5, 5.5), đồi trung tâm (8.5, 8.5).
4. Trở lại người hái thuốc gần cổng nam, gốc NPC tại (9, -3.5). Nhấn K để đọc tiếp tới lựa chọn Đóng.
5. Đi cổng nam về làng, tới bảng, chọn nhiệm vụ nấm và nhấn Nhận thưởng.

Goblin là chướng ngại, không bắt buộc hạ. Rương 100 vàng góc tây bắc không thuộc quest. Có thể mở menu nhiệm vụ để xem tiến độ ngay trong rừng.

## Lời thoại người hái thuốc

Đọc theo thứ tự, dùng dòng đầu có điều kiện phù hợp:

| Điều kiện | Lời thoại |
| --- | --- |
| Đã nhận thưởng | “Tôi đã nhận được số nấm gửi từ bảng nhiệm vụ. Cảm ơn bạn đã giúp dân làng!” |
| Chưa nhận quest | “Tôi cần nấm để làm thuốc. Yêu cầu đã được đăng ở bảng nhiệm vụ trong làng rồi.” |
| Đã xác nhận, dưới 3 nấm | “Bạn đã tìm đúng loại nấm. Hãy bổ sung cho đủ ba cây trước khi mang về bảng nhé.” |
| Đã xác nhận, đủ nấm | “Hãy mang ba cây nấm về bảng nhiệm vụ để nhận thưởng nhé.” |
| Đủ nấm, chưa xác nhận | “Đúng loại nấm tôi cần rồi! Cảm ơn bạn, dân làng sẽ có thuốc sớm thôi. Giữ đủ ba cây và mang về bảng nhiệm vụ để nhận thưởng nhé.” |
| Đã nhận quest, chưa đủ nấm | “Hãy tìm ở các nhánh rừng và trên đồi giữa map. Mang đủ ba cây về cho tôi kiểm tra nhé.” |

NPC chỉ xác nhận; không lấy nấm và không trao thưởng.

## Quy tắc

- Nấm có sẵn trước khi nhận được tính theo tổng mọi stack, nhưng vẫn phải nhận quest và được xác nhận.
- Đóng thoại xác nhận sớm không tính. Khi đọc xong vẫn phải còn đủ ba nấm.
- Xác nhận giữ nguyên nếu dùng nấm. Thiếu nấm thì chưa nhận thưởng được.
- Nếu nguồn nấm trong túi và còn nhặt được trên map dưới ba, sau khoảng 10 giây mọc bù phần thiếu tại điểm trống, không ngay dưới chân Player.
- Nấm Player vứt ra được tính vào nguồn trên map và giữ khi qua cổng.
- Túi đầy thì loot vẫn nằm dưới đất. Khi trả quest, tính cả ô trống sau khi thu nấm trước khi đổi đồ; nếu chưa đủ chỗ thì giữ nguyên toàn bộ.
- Chỉ bảng ở làng trả thưởng; thu đúng ba nấm, giữ nấm dư, thưởng đúng một lần.
- Trạng thái giữ trong phiên chơi, không lưu ra đĩa. Dừng rồi Play lại là phiên mới.

[Luồng chung và ý tưởng các map khác](README.md).
