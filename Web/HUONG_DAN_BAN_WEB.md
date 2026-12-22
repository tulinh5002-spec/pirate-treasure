# Bản web của Pirate Treasure

1. Unity Hub > Installs > bánh răng ở bản 6000.5.9f1 > Add modules > **Web Build Support**. Cài xong mở lại Unity.
2. Trong Unity: **Pirate Treasure > 3. Xuất bản web**. Kết quả: thư mục `Web/game` và file `Web/game.zip`.
   Mở thẳng `index.html` bằng cách bấm đúp sẽ không chạy, phải đưa lên một trang web.
3. Đưa lên mạng miễn phí, chọn một:
   - **Netlify:** tạo tài khoản, vào app.netlify.com/drop, kéo thả thư mục `Web/game`.
   - **itch.io:** Upload new project > Kind of project: HTML > tải `game.zip` lên > tick "This file will be played in the browser" và "Mobile friendly" (Landscape).
4. Trên iPhone: mở link bằng Safari > Chia sẻ > **Thêm vào MH chính**. Mở từ biểu tượng đó sẽ được toàn màn hình.

Xuất lại bản mới thì tải lên đè bản cũ. Tiến độ chơi lưu trong trình duyệt của từng máy.

## Link dạng ten-ban-chon.web.app (Firebase Hosting)
Chạy trong thư mục `Web` (đã có sẵn `firebase.json`):
1. `npm install -g firebase-tools`
2. `firebase login` (đăng nhập Google trong trình duyệt)
3. `firebase projects:create ten-ban-chon` (tên này thành link, phải chưa ai dùng, chữ thường, số và dấu gạch ngang)
4. `firebase deploy --only hosting --project ten-ban-chon`

Lần sau xuất bản mới chỉ cần chạy lại bước 4. Gói miễn phí giới hạn 360 MB tải mỗi ngày, khoảng 13 lượt tải mới.
