# SekiroLike

## Làm việc với Unity

- Trả lời bằng tiếng Việt trừ khi người dùng chọn ngôn ngữ khác. Giữ quy ước đặt tên trong mã hiện có.
- Đọc phiên bản Editor từ `ProjectSettings/ProjectVersion.txt` và package từ `Packages/manifest.json`. Dùng skill Unity phù hợp với tác vụ. Ưu tiên skill trực tiếp nếu có, dùng mục lục `using-unity` của plugin để tìm hướng dẫn còn thiếu. Tránh chạy hai lần cùng một quy trình.
- Ưu tiên `unity-cli` và `unity-pipeline` khi thao tác với Editor. Chạy lệnh từ thư mục gốc SekiroLike hoặc chỉ định `--project-path` trỏ đến thư mục này. Nếu PowerShell chưa nhận PATH, thay `unity` bằng `& "$env:LOCALAPPDATA\Unity\bin\unity.exe"`.
- Chỉ dùng Unity MCP khi cần khả năng bổ sung hoặc CLI không khả dụng. Xác nhận kết nối đúng dự án và kiểm tra trạng thái trước khi thử lại một thao tác có thể đã thành công.

## Phạm vi thay đổi

- Tìm hệ thống liên quan trong `Assets/_Game/Scripts` và kiểm tra cả `Assets/Scripts` khi cần. Xác định script, prefab và scene thực sự được dùng trước khi sửa. Scene dự án nằm trong `Assets/_Game/Scenes`.
- Giữ GUID và tệp `.meta` đi cùng asset. Bảo toàn tham chiếu đã serialize, thay đổi chưa lưu và trạng thái Play Mode của người dùng. Không sửa trực tiếp các thư mục sinh tự động như `Library`, `Temp` và `Logs`.

## Xác minh

1. Trước khi sửa mã Unity hoặc thao tác với Editor, chạy `unity command console status`. Ghi nhận session, cursor và lỗi có sẵn. Không xóa Console.
2. Sau mỗi nhóm chỉnh sửa C# hoặc assembly, bảo đảm Editor đã nhận thay đổi. Nếu cần, chạy `unity command script recompile` rồi kiểm tra `unity command script recompile_status` đến khi hoàn tất hoặc báo lỗi. Thử kết nối lại trong thời gian ngắn khi domain reload. Trạng thái idle riêng lẻ chưa chứng minh mã mới đã được biên dịch.
3. Kiểm tra lại `unity command console status`. Nếu có lỗi mới, xem chi tiết bằng `unity command console get -- --since <cursor> --level error` với cursor đã lưu nếu session còn nguyên. Khi session đổi, lấy lại trạng thái và đọc lỗi hiện tại. Sửa lỗi do thay đổi gây ra trước khi chạy test.
4. Chọn test liên quan bằng `unity command test list --mode editor` hoặc `--mode playmode`. Chạy test phù hợp với phạm vi thay đổi và xác minh kết quả cuối cùng. Với thay đổi gameplay, kiểm tra hành vi trong Play Mode khi có thể làm an toàn. Với thay đổi chỉ ở tài liệu, kiểm tra nội dung tệp là đủ.
5. Báo cáo thay đổi, kết quả kiểm tra thực tế, lỗi còn tồn tại và phần chưa xác minh. Nếu không kết nối được Editor, thực hiện các kiểm tra độc lập khả thi và nêu rõ giới hạn.
