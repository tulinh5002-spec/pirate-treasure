PIRATE TREASURE - CÁCH ĐƯA VÀO UNITY (Unity 6, mẫu Universal 2D)

1. Tạo project mới trong Unity Hub: chọn mẫu "Universal 2D".
2. Giải nén file zip, kéo nguyên thư mục "PirateTreasure" (trong thư mục Assets của file zip)
   thả vào cửa sổ Project của Unity, vào ngay dưới "Assets".
3. Chờ Unity nhập xong (góc dưới phải hết vòng xoay). Mở tab Console: không được có lỗi đỏ.
4. Trên thanh menu bấm:  Pirate Treasure > 1. Setup Project (chạy 1 lần)
5. Bấm Play.

Sửa vị trí kẻ thù / vật phẩm: mở Assets/PirateTreasure/Resources/PT/Levels/levelN.json.
Tọa độ tính theo ô (map rộng 80 ô, cao 40 ô, gốc ở góc TRÊN-TRÁI).
Xem ảnh lưới tọa độ trong Assets/PirateTreasure/Docs/LevelGrids/levelN_grid.png.

Tài liệu đầy đủ: xem tài liệu "Kịch bản game hoàn chỉnh & Hướng dẫn dựng trong Unity".

BỐ CỤC THƯ MỤC (Assets/PirateTreasure)
  Scenes/              scene chính của game
  Scripts/Core         khởi động game, lưu dữ liệu, ngôn ngữ, âm thanh, camera
  Scripts/Characters   người chơi, kẻ thù, máu, hoạt ảnh nhân vật
  Scripts/Combat       đạn, số sát thương
  Scripts/Levels       dựng màn, cổng, rương, vật phẩm, cây, hiệu ứng map
  Scripts/UI           HUD, các màn hình, bộ hàm giao diện
  Editor/              menu "Pirate Treasure" trong Unity
  Resources/PT/        ảnh, font, dữ liệu màn (không đổi tên/di chuyển vì code nạp theo đường dẫn)
  Docs/                hướng dẫn, nguồn tài nguyên, ảnh lưới tọa độ
