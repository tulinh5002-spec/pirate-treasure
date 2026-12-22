using System.Collections.Generic;
using UnityEngine;

namespace PirateTreasure
{
    // Nạp tài nguyên từ thư mục Resources/PT và tạo Sprite khi chạy game.
    public static class Res
    {
        public const float PPU = 32f;   // 32 pixel = 1 ô = 1 đơn vị Unity
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static Font bodyFont, titleFont;
        static Sprite white;

        public static Texture2D Tex(string path)
        {
            if (textures.TryGetValue(path, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("PT/" + path);
            if (t == null) Debug.LogError("[PirateTreasure] Không tìm thấy ảnh: Resources/PT/" + path + ".png");
            else { t.filterMode = path.EndsWith("fx_glow") ? FilterMode.Bilinear : FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; }
            textures[path] = t;
            return t;
        }

        // Sprite cả ảnh. pivot mặc định ở giữa. border > 0 để kéo giãn kiểu 9-slice.
        public static Sprite Sprite(string path, float ppu = PPU, Vector2? pivot = null, float border = 0)
        {
            string key = path + "|" + ppu + "|" + pivot + "|" + border;
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            var t = Tex(path);
            if (t == null) return WhiteSprite();
            s = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot ?? new Vector2(0.5f, 0.5f), ppu, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            s.name = path;
            sprites[key] = s;
            return s;
        }

        // một phần của ảnh lớn (px, gốc dưới-trái), pivot ở góc dưới-trái
        public static Sprite SpritePart(string path, Rect r)
        {
            string key = path + "|" + r;
            if (sprites.TryGetValue(key, out var s) && s != null) return s;
            var t = Tex(path);
            if (t == null) return null;
            s = UnityEngine.Sprite.Create(t, r, Vector2.zero, PPU, 0, SpriteMeshType.FullRect);
            s.name = path; sprites[key] = s;
            return s;
        }

        public static Sprite WhiteSprite()
        {
            if (white != null) return white;
            var t = new Texture2D(4, 4);
            var c = new Color32[16];
            for (int i = 0; i < 16; i++) c[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(c); t.Apply();
            white = UnityEngine.Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            return white;
        }

        public static Font Body
        {
            get
            {
                if (bodyFont == null) bodyFont = Resources.Load<Font>("PT/Fonts/Nunito-ExtraBold");
                if (bodyFont == null) bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return bodyFont;
            }
        }

        public static Font Title
        {
            get
            {
                if (titleFont == null) titleFont = Resources.Load<Font>("PT/Fonts/GrenzeGotisch-Bold");
                if (titleFont == null) titleFont = Body;
                return titleFont;
            }
        }

        public static TextAsset Text(string path)
        {
            var t = Resources.Load<TextAsset>("PT/" + path);
            if (t == null) Debug.LogError("[PirateTreasure] Không tìm thấy file: Resources/PT/" + path + ".json");
            return t;
        }

        // Icon vật phẩm dùng trong game (2x) và trên giao diện (4x)
        public static string ItemIcon(string type)
        {
            switch (type)
            {
                case "Coin": return "coin";
                case "Potion": return "potion";
                case "MapPiece": return "mappiece";
                case "TreasureMap": return "treasuremap";
                case "Key": return "key";
                case "GoldenKey": return "goldkey";
                case "Treasure": return "chest";
                default: return "star";
            }
        }
    }
}
