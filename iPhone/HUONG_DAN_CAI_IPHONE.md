# Cài Pirate Treasure lên iPhone bằng Apple ID miễn phí

App cài kiểu này **hết hạn sau 7 ngày**, phải cài lại (tiến độ chơi vẫn còn nếu cài đè, không xóa app).
Mỗi Apple ID miễn phí chỉ giữ được 3 app loại này trên một máy.

## Bước 1. Xuất từ Unity (trên Windows)
1. Unity Hub > Installs > bánh răng ở bản 6000.5.9f1 > Add modules > **iOS Build Support**. Cài xong mở lại Unity.
2. Trong Unity: **Pirate Treasure > 4. Xuất bản iPhone**. Lần đầu khá lâu.
3. Kết quả: project Xcode ở `Build/iPhone`, bản nén ở `iPhone/xcode.zip`.

## Bước 2A. Có máy Mac
1. Cài Xcode, chép thư mục `Build/iPhone` sang Mac. Mở Terminal, chạy `chmod -R u+x <thư mục đó>`.
2. Mở `Unity-iPhone.xcodeproj`. Xcode > Settings > Accounts: đăng nhập Apple ID.
3. Chọn target Unity-iPhone > Signing & Capabilities > tick Automatically manage signing > Team: tên bạn (Personal Team).
   Nếu báo trùng Bundle Identifier thì đổi `com.piratetreasure.game` thành tên khác.
4. Cắm iPhone, chọn máy ở thanh trên, bấm Run. Sang Bước 3.

## Bước 2B. Không có máy Mac
Dùng máy Mac miễn phí của GitHub để đóng gói, rồi cài từ Windows.
1. Tạo tài khoản GitHub và một repo **Private**.
2. Trong repo: Add file > Create new file, đặt tên `.github/workflows/build-ipa.yml`, dán nội dung file `iPhone/build-ipa.yml`, rồi Commit.
3. Releases > Create a new release > tag `ios` > kéo `iPhone/xcode.zip` vào > Publish.
4. Actions > Build iPhone app > Run workflow. Xong thì tải mục `PirateTreasure-ipa`, giải nén ra `PirateTreasure.ipa`.
5. Cài **Sideloadly** (sideloadly.io) theo hướng dẫn của trang đó, cắm iPhone vào máy, kéo file `.ipa` vào, nhập Apple ID, bấm Start.
   Đây là công cụ của bên thứ ba và cần đăng nhập Apple ID, nên dùng một **Apple ID phụ**, không dùng tài khoản chính.

## Bước 3. Trên iPhone
1. Cài đặt > Quyền riêng tư & Bảo mật > **Chế độ nhà phát triển** > bật, máy khởi động lại (iOS 16 trở lên).
2. Cài đặt > Cài đặt chung > **VPN & Quản lý thiết bị** > chọn Apple ID của bạn > Tin cậy.
3. Mở game và chơi.
