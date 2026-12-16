# Đấu boss trong chiến dịch và sân luyện

Trong trận, theo dõi thanh ngay dưới tên boss. Mỗi nhịp của chuỗi đòn có thanh thời gian riêng. Chẳng hạn, **2/4** nghĩa là boss đang chuẩn bị đòn thứ hai trong chuỗi bốn đòn. Đòn cuối có thể đến muộn hơn nhịp trước.

Vệt sáng trên sàn tiến dần tới đường biên. Vùng hình quạt báo đòn trước mặt, dải thẳng báo đòn tầm xa, vòng tròn báo đòn quét hoặc sát thương vùng. Biên sáng lên khi boss chốt hướng. Hãy nhìn lời nhắc trên đầu boss và vị trí chân nhân vật. Vàng cho phép đỡ hoặc Issen, đỏ yêu cầu chú ý cách né hoặc phản đòn riêng, xanh lam báo sét.

## Phản đòn

| Dấu hiệu | Thao tác | Kết quả |
| --- | --- | --- |
| Tên chiêu màu vàng chuyển xanh và hiện **ISSEN** | Thả đỡ, bấm mới chuột trái, J hoặc RT trong 90 mili giây cuối | Nếu đòn sắp trúng, bạn ngắt chuỗi và gây 35 sát thương cận chiến hoặc phản lại 26 sát thương tầm xa. Cả hai gây 42 điểm mất thế. |
| Đòn sắp chạm vị trí đang đứng | Bấm Ctrl trái hoặc B trên tay cầm Xbox trong 135 mili giây cuối | Né phản xạ hồi 15 điểm thế và tăng một vạch phản xạ. Mỗi lần né chỉ được tính một lần. |
| Đủ ba vạch và hiện **Tam liên** | Bấm đánh trong 1,05 giây sau lần né chuẩn, cách boss tối đa 9 m | Nhân vật áp sát và đánh ba nhịp gây 17, 17 và 28 sát thương nếu trúng hết. |
| Đòn quét | Nhảy bằng Space để vượt qua đòn thấp | Có thể đáp xuống gần boss để đánh tiếp. |
| Đột kích | Hướng về boss, bấm W + Space khi đòn tới gần | Phản đột kích làm boss mất thế. |
| Vòng nguy hiểm | Chạy khỏi vòng sau khi boss chốt vị trí hoặc né đúng lúc | Tránh sát thương vùng. |
| Sét | Nhảy và bấm đánh khi còn trên không trong thời gian cảnh báo | Trả sét lại cho boss. Sét không tích phản xạ. |

Nếu bỏ lỡ Tam Liên, ba vạch vẫn còn. Hãy né chuẩn một lần nữa khi ở gần boss để mở lại cơ hội. Ctrl có thời gian hồi 0,8 giây. Không cần bấm né theo từng nhịp của chuỗi nhanh. Hãy né ngang để rời hướng đánh hoặc dùng đỡ và phản đòn khi thích hợp.

## Ba pha của trận đấu

Mỗi boss giữ bốn chiêu gốc và có thêm năm chiêu. Hai chiêu mới xuất hiện từ đầu, hai chiêu mở khi còn tối đa 66% máu và chiêu cuối mở khi còn tối đa 33%. Boss chọn chiêu theo khoảng cách, thời gian hồi, thế đỡ của người chơi và hai chiêu vừa dùng.

| Boss | Pha 1 | Pha 2 | Pha 3 |
| --- | --- | --- | --- |
| Daigo | Xung thành, Hồi trảm | Hoành tảo, Thiết môn giáng | Phá vây |
| Ren | Xuyên vân, Gió ngược | Lôi giáng, Vũ bão | Bạt phong |
| Aya | Ảnh bộ, Nanh sói | Bóng giả, Song nguyệt | Dạ kích |
| Jin | Tuyết lở, Chuông vọng | Địa chấn, Rạn băng | Sơn băng |
| Goro | Cát cuốn, Bổ núi | Lốc đỏ, Chém ngược | Tử địa |
| Mina | Song tiễn, Hạc bộ | Mưa tên, Cánh hạc | Truy ảnh |
| Sora | Triều dâng, Thủy ảnh | Lôi ấn, Nguyệt quang | Thủy triều đen |

## Phá thế và trọng kích

Ở cả ba pha, khi thanh thế của boss đầy, boss dừng tấn công và choáng trong 4 giây. Áp sát trong phạm vi 4,5 m, thả đỡ và bấm mới **chuột trái**, **J** hoặc **RT**. Nhân vật sẽ áp sát, đánh hai nhịp và gây sát thương ở nhịp cuối. Thanh đếm ngược cho biết bạn còn bao lâu để bấm đánh. Nếu bỏ qua, boss hồi thế và tiếp tục đấu.

| Boss | Sát thương khi đánh đúng cơ hội |
| --- | --- |
| Aya, Mina | Kết liễu ngay |
| Jin, Ren | 35% máu tối đa |
| Daigo | 40% máu tối đa |
| Goro | 45% máu tối đa |
| Sora | 50% máu tối đa |

Sát thương được làm tròn lên. Nếu lượng máu còn lại của boss thấp hơn hoặc bằng lượng sát thương này, lời nhắc đổi thành **KẾT LIỄU**.

## Điều chỉnh trong Unity

Chọn [DuelBossRoster.asset](../Assets/_Game/Resources/DuelBossRoster.asset) rồi mở **Commanders**. Mỗi vùng có bộ phận đầu, tóc hoặc mũ, mắt, miệng và phụ kiện riêng. Chỉnh **Break Percent** để thay đổi lượng máu mất và **Break Seconds** để thay đổi thời gian choáng. Giá trị 100 cho phép kết liễu ở mọi mức máu. Menu **SekiroLike → Duel → Update commander models** áp dụng lại diện mạo từ [DuelRosterBuilder.cs](../Assets/_Game/Scripts/Editor/DuelRosterBuilder.cs) và giữ hai thông số phá thế.

- [DuelMoveSet.cs](../Assets/_Game/Scripts/AI/DuelMoveSet.cs) quy định tên chiêu, tầm đánh, thời gian báo đòn và số nhịp.
- [BossDuel.cs](../Assets/_Game/Scripts/AI/BossDuel.cs) điều khiển chọn chiêu, chốt hướng, di chuyển và xử lý va chạm sau khi đọc thao tác. Khi bắt đầu Duel, máu boss tăng 35% và sức chịu thế tăng 27% so với thông số trong scene.
- [DuelCounters.cs](../Assets/_Game/Scripts/Player/DuelCounters.cs) chứa các hằng số `IssenWindow`, `ReflexWindow` và `MaxReflex`. Đơn vị thời gian là giây.
- [DuelMotionBuilder.cs](../Assets/_Game/Scripts/Editor/DuelMotionBuilder.cs) gắn các clip Humanoid của dự án vào Animator Controller. Sau khi thay clip, chạy **SekiroLike → Duel → Update combat motions** trong Editor.
