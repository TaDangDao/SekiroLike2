# Chỉnh cảnh phim và chữ kết trận Duel

Trong Unity, thoát Play Mode rồi chọn **SekiroLike → Duel → Chỉnh chữ và cảnh phim**. Inspector sẽ mở [DuelPresentation.asset](../Assets/_Game/Resources/DuelPresentation.asset). Bạn cũng có thể chọn tệp này từ cửa sổ Project.

| Mục trong Inspector | Tác dụng |
| --- | --- |
| Victory Title, Defeat Title | Tiêu đề thắng và thua trong chiến dịch |
| Practice Victory Title, Practice Defeat Title | Tiêu đề thắng và thua ở sân luyện |
| Victory Line, Defeat Line, Practice Line | Dòng chữ bên dưới tiêu đề |
| Victory Color, Defeat Color | Màu chữ lớn và đường trang trí |
| Intro Seconds, Result Seconds | Thời lượng mở màn và kết trận, mặc định 5,6 và 4,2 giây |
| Volume, Entrance, Victory, Defeat | Âm lượng và ba đoạn nhạc hiệu |
| Introductions | Danh hiệu và lời thoại trên màn hình của từng tướng |
| Roles | Bộ hoạt ảnh thách đấu và ăn mừng tương ứng với từng Animator Controller |

Ví dụ, đổi **Victory Title** thành `Khải hoàn` và **Victory Line** thành `{boss} đã khuất phục`. Khi thắng Daigo, màn hình hiện **KHẢI HOÀN** và dòng **Daigo đã khuất phục**. Chỉ sửa **Rank** và **Line** khi đổi lời giới thiệu của tướng. Giữ nguyên **Region** để game chọn đúng tướng.

Lưu dự án rồi chạy lại trận Duel để xem. Nếu chơi bằng bản Windows, hãy xuất lại game sau khi sửa cấu hình.

## Trong trận

- **Esc** trên bàn phím hoặc **Start** trên tay cầm bỏ qua cảnh đang phát. Sau phần mở đầu, camera và điều khiển được trả về cho người chơi.
- **F10** là rút lui. Lệnh này không đổi kết quả đã xác nhận.
- Chiến thắng trong chiến dịch mở vùng đất. Khi thua, người chơi về sân luyện để có thể thử lại. Đấu tập giữ nguyên quyền sở hữu và tài nguyên.
