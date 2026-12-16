# Hiệu năng trên PC

Mở `SekiroLike_StrategyCampaign` trong Unity hoặc chạy `Builds/Windows/SekiroLike.exe` nếu đã xuất game. Chọn **Đồ họa** ở cuối menu chính. Game lưu lựa chọn trên máy, tách khỏi tiến độ chiến dịch. Mặc định là **Cao**. Với máy yếu, hãy thử **Thấp** trước.

| Mức | Độ phân giải kết xuất 3D theo mỗi chiều | Bóng động trong Duel | Cây và đá ở RTS |
| --- | --- | --- | --- |
| Thấp | 70% | Tắt | Luôn dùng mẫu đơn giản |
| Vừa | 85% | Bóng cứng, tối đa 30 m | Giảm chi tiết khi thu nhỏ qua cỡ camera 22 |
| Cao | 100% | Bóng mềm theo cấu hình PC | Giảm chi tiết khi thu nhỏ qua cỡ camera 31 |

Chữ và thanh máu dùng kích thước màn hình. Mức đồ họa không thay đổi sát thương, phạm vi tìm mục tiêu hay tốc độ di chuyển. Khi phóng to trở lại, ngưỡng đổi mẫu thấp hơn hai đơn vị để tránh thay đổi liên tục ở sát ngưỡng.

## Đấu trường từng vùng

Chiến dịch và sân luyện dùng chung scene `SekiroLike_CombatPrototype`. [CombatSceneController](../Assets/_Game/Scripts/Campaign/CombatSceneController.cs) lấy mã vùng từ trận hiện tại, nạp một prefab đã dựng sẵn rồi đặt ánh sáng và camera trước cảnh mở màn. Mưa, tuyết, bụi, lá và mây chuyển động trong lúc chơi. Ở mức đồ họa Thấp, các sân có thời tiết phát hạt với 35% tốc độ bình thường.

| Boss | Cảnh | Prefab trong `Resources/Baked` |
| --- | --- | --- |
| Daigo | Thiết Môn, lá đỏ lúc hoàng hôn | Courtyard |
| Aya | Đường đá trong rừng trúc | Duel_western_forest |
| Jin | Chùa trên đèo tuyết | Duel_frost_pass |
| Ren | Đỉnh núi giữa mưa giông | Duel_storm_highlands |
| Goro | Pháo đài trong hẻm núi cát đỏ | Duel_desert_march |
| Mina | Bến gỗ và thuyền buồm | Duel_eastern_shoals |
| Sora | Đền bên biển, trăng và đèn nổi | Duel_southern_coast |

Để dựng lại riêng sáu sân mới, thoát Play Mode rồi chọn **SekiroLike → Duel → Bake regional arenas**. Công cụ [DuelArenaBaker](../Assets/_Game/Scripts/Campaign/DuelArenaBaker.cs) gộp cảnh tĩnh theo vùng và lưu mesh, material cùng prefab. Sân Thiết Môn dùng sàn cũ của scene. Sáu sân còn lại có sàn riêng và cùng 12 cạnh va chạm. Khi sửa hình dạng sân, kiểm tra cả camera khóa mục tiêu và cảnh kết trận ở mép sân.

## Khi thay đổi cảnh

Các prefab và ảnh đã có trong dự án. Nếu thay đổi vị trí ô đất, cổng thành, mã dựng cây, kiến trúc hoặc đấu trường, hãy lưu cảnh chiến dịch rồi thoát Play Mode. Chọn **SekiroLike → Bake battle environments**. Công cụ đọc bản đã lưu của cảnh trong một cảnh xem trước.

- `Assets/_Game/Strategy/Resources/Baked` chứa thung lũng, cổng, đấu trường, 27 mẫu công trình và 8 ảnh địa hình.
- `Assets/_Game/Strategy/BakedData` chứa mesh và material dùng chung. Giữ các tệp `.meta` cùng tài nguyên để bảo toàn liên kết.
- Chạy bộ test `SekiroLike.EditorTools` rồi kiểm tra thao tác xây, tháo và chuyển vùng trước khi xuất bản.

Trong menu, game nạp trước chiến trường và chuẩn bị dần năm lính đầu tiên. Việc này dùng thêm bộ nhớ khi đang ở menu. Nếu vào trận ngay, game có thể phải hoàn tất việc nạp khi mở RTS. Mỗi cụm tối đa 4 × 4 ô dùng một mesh. Khi xây hoặc tháo, shader nhận mặt nạ 16 bit để đổi trạng thái từng ô. Lưới tìm kiếm của AI được cập nhật theo khung hình, độc lập với lưới hiển thị cây.

## Mốc đo trong Unity Editor

Đo ở 1920 × 1080, i5-12400F, RX 6600, mức Cao. Đặt camera RTS ở Ashen Keep, cỡ 19 khi nhìn gần và 39 khi nhìn toàn bản đồ. So sánh trận Daigo ở đầu pha 1. Các số liệu chịu ảnh hưởng của Editor, vị trí camera và thời điểm lấy mẫu.

| Phép đo | Trước | Sau |
| --- | ---: | ---: |
| Lần gọi đầu tiên vào RTS sau khi ở menu, luồng chính | 143,6 ms | 48,5 ms |
| Lệnh vẽ RTS gần | 390 | 273 |
| Tam giác RTS gần | 121.104 | 169.794 |
| Đỉnh RTS gần | 235.524 | 193.936 |
| Lệnh vẽ RTS toàn bản đồ | 566 | 281 |
| Tam giác RTS toàn bản đồ | 255.086 | 128.392 |
| Luồng chính RTS toàn bản đồ, trung bình 120 khung | 6,23 ms | 6,14 ms |
| Lệnh vẽ Duel | 242 | 154 |
| Tam giác Duel | 792.502 | 169.318 |

Gom ô làm tăng số tam giác gửi lên GPU ở góc gần vì một số cụm chỉ hiện một phần. Số đỉnh và lệnh vẽ ở góc này vẫn giảm. Thời gian vào RTS chỉ tính lời gọi `EnterSelectedRegionDetail`, chưa tính công việc đã chuyển sang menu. Để đánh giá FPS trên máy yếu cần đo bản Windows trên chính máy đó, gồm cả lúc đông quân và khi chuyển cảnh.
