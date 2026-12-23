# Pirate Treasure – Truy tìm kho báu

Game hành động phiêu lưu 2D góc nhìn từ trên xuống, làm bằng Unity 6 và C#. Bài tập lớn môn Lập trình Game.

**Chơi thử trên trình duyệt:** https://pirate-treasure-game.web.app

## Nội dung
- 4 màn chơi: Đảo Hoang, Hang Bí Mật, Pháo Đài Cướp Biển, Đảo Đầu Lâu
- 3 thuyền trưởng để chọn, 5 loại kẻ thù, trong đó có 2 boss
- Chém kiếm, bắn súng (băng 6 viên), lăn né, ẩn thân trong cây, bản đồ lớn
- Cửa hàng mua thuốc và trang bị bằng vàng nhặt được
- Giao diện tiếng Anh và tiếng Việt, lưu tiến độ, lịch sử chơi, bản web có điều khiển cảm ứng

## Mở dự án
1. Cài Unity **6000.5.9f1** (mẫu Universal 2D).
2. Mở thư mục này bằng Unity Hub.
3. Mở scene `Assets/PirateTreasure/Scenes/PirateTreasure.unity` rồi bấm Play.

## Điều khiển
| Hành động | Phím |
|---|---|
| Di chuyển / chạy nhanh | W A S D hoặc mũi tên / Shift (trên điện thoại: giữ nút chiếc ủng) |
| Chém / bắn | Chuột trái hoặc Z / chuột phải hoặc C |
| Lăn né (trên điện thoại là nút bàn tay, đẩy lùi kẻ địch), đúng lúc địch ra đòn thì được chém gấp đôi | Space hoặc X |
| Nói chuyện, mở cổng, mở rương | E |
| Uống thuốc / nạp đạn | Q / R |
| Bản đồ lớn / tạm dừng | M / Esc |

## Cấu trúc
- `Assets/PirateTreasure/Scripts`: mã nguồn, chia thành Core, Characters, Combat, Levels, UI
- `Assets/PirateTreasure/Resources/PT`: ảnh, font và dữ liệu màn chơi
- `Assets/PirateTreasure/Docs`: hướng dẫn và nguồn tài nguyên
- `Web`: cấu hình và hướng dẫn đưa bản web lên mạng

## Nguồn tài nguyên
Nhân vật và ô nền dùng bộ Liberated Pixel Cup (CC-BY-SA 3.0 / GPL 3.0 / OGA-BY 3.0). Danh sách tác giả: [CREDITS.txt](Assets/PirateTreasure/Docs/CREDITS.txt).
