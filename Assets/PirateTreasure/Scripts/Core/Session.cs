using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace PirateTreasure
{
    [Serializable]
    public class GameSettings
    {
        public float music = 0.6f;
        public float sfx = 0.8f;
        public bool fullscreen = true;
        public int resolution = 0;      // chỉ số trong Session.Resolutions
        public int language = 0;        // 0 = English, 1 = Tiếng Việt
        public bool damageNumbers = true;
    }

    [Serializable]
    public class Profile
    {
        public int unlocked = 1;        // màn cao nhất đã mở (1..4)
        public int highScore = 0;
        public int character = 0;
        public int[] bestScore = new int[5];
        public int[] stars = new int[5];
        public bool finished;
        public int wallet = 20;         // vàng để dành mua đồ, tặng sẵn 20
        public Bag bag = new Bag();     // đồ đã mua, chưa dùng
        public List<PlayRecord> history = new List<PlayRecord>();   // mới nhất ở đầu
    }

    // Đồ mua ở cửa hàng. Trong Profile là đồ đang để dành, trong Session.Gear là đồ đang dùng ở màn hiện tại.
    [Serializable]
    public class Bag { public int potion, sword, gun, armor, boots, life; }

    // một lần chơi một màn, dùng cho trang Lịch sử chơi
    [Serializable]
    public class PlayRecord
    {
        public string date;      // yyyy-MM-dd HH:mm
        public int level, character, score, coins, kills, stars, seconds;
        public string result;    // win, lose, quit
    }

    public class CharacterDef
    {
        public string id, name, desc_en, desc_vi;
        public float speed; public int sword, gun; public float gunCooldown;
    }

    // Toàn bộ dữ liệu của lượt chơi và phần lưu trên máy (PlayerPrefs).
    public static class Session
    {
        public static readonly CharacterDef[] Characters =
        {
            new CharacterDef{ id="player_jack", name="Captain Jack", desc_en="Balanced fighter", desc_vi="Cân bằng", speed=3.2f, sword=20, gun=10, gunCooldown=0.6f },
            new CharacterDef{ id="player_anna", name="Red Anna", desc_en="Fast and agile", desc_vi="Nhanh nhẹn", speed=3.8f, sword=16, gun=12, gunCooldown=0.45f },
            new CharacterDef{ id="player_barbos", name="Old Barbos", desc_en="Slow but strong", desc_vi="Chậm mà khỏe", speed=2.8f, sword=26, gun=8, gunCooldown=0.7f },
        };
        // Mục đầu luôn là độ phân giải thật của màn hình máy, sau đó là các cỡ nhỏ hơn
        static Vector2Int[] resolutions;
        public static Vector2Int[] Resolutions
        {
            get
            {
                if (resolutions != null) return resolutions;
                var native = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
                var list = new System.Collections.Generic.List<Vector2Int> { native };
                foreach (var r in new[] { new Vector2Int(1920, 1080), new Vector2Int(1600, 900), new Vector2Int(1280, 720) })
                    if (r.x < native.x && r.y < native.y) list.Add(r);
                return resolutions = list.ToArray();
            }
        }
        public const int StartLives = 3;
        public const int LevelCount = 4;

        public static GameSettings Settings = new GameSettings();
        public static Profile Profile = new Profile();
        public static string User = "";             // rỗng = khách
        public static bool IsGuest => string.IsNullOrEmpty(User);

        // lượt chơi hiện tại
        public static int Level = 1, Score, Coins, Lives = StartLives, Kills;
        public static float PlayTime;
        public static int LevelStartScore, LevelStartCoins, LevelStartKills;
        public static int LevelKills, LevelCoins, LivesLostThisLevel;
        public static float LevelTime;
        public static CharacterDef Character => Characters[Mathf.Clamp(Profile.character, 0, Characters.Length - 1)];

        // ---------- đồ trang bị cho màn đang chơi ----------
        public static Bag Gear = new Bag();
        public const float GearDamage = 1.3f, GearArmor = 0.7f, GearSpeed = 1.15f;
        public static int SwordDamage => Mathf.RoundToInt(Character.sword * (Gear.sword > 0 ? GearDamage : 1f));
        public static int GunDamage => Mathf.RoundToInt(Character.gun * (Gear.gun > 0 ? GearDamage : 1f));
        public static float MoveSpeed => Character.speed * (Gear.boots > 0 ? GearSpeed : 1f);

        // vào màn: mặc hết đồ đang để dành (thuốc thì vẫn nằm trong túi, uống lúc nào tùy ý)
        public static void Equip()
        {
            var b = Profile.bag; if (b.sword + b.gun + b.armor + b.boots + b.life == 0) return;
            if (b.sword > 0) { Gear.sword = 1; b.sword = 0; }
            if (b.gun > 0) { Gear.gun = 1; b.gun = 0; }
            if (b.armor > 0) { Gear.armor = 1; b.armor = 0; }
            if (b.boots > 0) { Gear.boots = 1; b.boots = 0; }
            if (b.life > 0) { if (Gear.life == 0) Lives++; Gear.life = 1; b.life = 0; }
            SaveProfile();
        }

        public static void NewRun(int level)
        {
            Level = level; Score = 0; Coins = 0; Lives = StartLives; Kills = 0; PlayTime = 0; Gear = new Bag();
            BeginLevel();
        }

        public static void BeginLevel()
        {
            LevelStartScore = Score; LevelStartCoins = Coins; LevelStartKills = Kills;
            LevelKills = 0; LevelCoins = 0; LevelTime = 0; LivesLostThisLevel = 0;
        }

        public static void RestartLevel()
        {
            Score = LevelStartScore; Coins = LevelStartCoins; Kills = LevelStartKills; Lives = StartLives + Gear.life;   // chơi lại màn thì vẫn giữ đồ đang mặc
            BeginLevel();
        }

        public static void AddScore(int v) { Score = Mathf.Max(0, Score + v); }

        // ---------- lưu / nạp ----------
        static string ProfileKey => "pt_profile_" + (IsGuest ? "_guest" : User.ToLowerInvariant());

        public static void LoadSettings()
        {
            string s = PlayerPrefs.GetString("pt_settings", "");
            if (!string.IsNullOrEmpty(s)) { try { JsonUtility.FromJsonOverwrite(s, Settings); } catch { } }
            Settings.resolution = Mathf.Clamp(Settings.resolution, 0, Resolutions.Length - 1);
        }

        public static void SaveSettings()
        {
            PlayerPrefs.SetString("pt_settings", JsonUtility.ToJson(Settings));
            PlayerPrefs.Save();
        }

        public static void LoadProfile()
        {
            Profile = new Profile();
            string s = PlayerPrefs.GetString(ProfileKey, "");
            if (!string.IsNullOrEmpty(s)) { try { JsonUtility.FromJsonOverwrite(s, Profile); } catch { } }
            if (Profile.bag == null) Profile.bag = new Bag();
            if (Profile.history == null) Profile.history = new List<PlayRecord>();
            if (Profile.bestScore == null || Profile.bestScore.Length < 5) Profile.bestScore = new int[5];
            if (Profile.stars == null || Profile.stars.Length < 5) Profile.stars = new int[5];
        }

        public static void SaveProfile()
        {
            PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(Profile));
            PlayerPrefs.Save();
        }

        const int MaxHistory = 50;

        // ghi lại lượt chơi màn hiện tại (điểm, xu, quái chỉ tính trong màn)
        public static void AddHistory(string result, int stars)
        {
            Profile.history.Insert(0, new PlayRecord
            {
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture), level = Level, character = Profile.character, result = result, stars = stars,
                score = Mathf.Max(0, Score - LevelStartScore), coins = LevelCoins, kills = LevelKills, seconds = Mathf.RoundToInt(LevelTime)
            });
            if (Profile.history.Count > MaxHistory) Profile.history.RemoveRange(MaxHistory, Profile.history.Count - MaxHistory);
            SaveProfile();
        }

        // ---------- tài khoản (lưu trên máy, mật khẩu được băm) ----------
        static string Hash(string user, string pw)
        {
            using (var sha = SHA256.Create())
            {
                var b = sha.ComputeHash(Encoding.UTF8.GetBytes("pt|" + user.ToLowerInvariant() + "|" + pw));
                var sb = new StringBuilder();
                foreach (var x in b) sb.Append(x.ToString("x2"));
                return sb.ToString();
            }
        }

        public static string Register(string user, string pw)
        {
            user = (user ?? "").Trim();
            if (user.Length == 0 || string.IsNullOrEmpty(pw)) return "err_empty";
            if (pw.Length < 4) return "err_short";
            string key = "pt_user_" + user.ToLowerInvariant();
            if (PlayerPrefs.HasKey(key)) return "err_exists";
            PlayerPrefs.SetString(key, Hash(user, pw));
            PlayerPrefs.Save();
            SignIn(user);
            return null;
        }

        public static string Login(string user, string pw)
        {
            user = (user ?? "").Trim();
            if (user.Length == 0 || string.IsNullOrEmpty(pw)) return "err_empty";
            string key = "pt_user_" + user.ToLowerInvariant();
            if (!PlayerPrefs.HasKey(key) || PlayerPrefs.GetString(key) != Hash(user, pw)) return "err_wrong";
            SignIn(user);
            return null;
        }

        public static void SignIn(string user)
        {
            User = user ?? "";
            PlayerPrefs.SetString("pt_last_user", User);
            LoadProfile();
        }

        public static string DisplayName => IsGuest ? Loc.Get("guest_name") : User;

        public static void ApplyDisplay()
        {
            if (TouchInput.Mobile || TouchInput.Web) return;   // điện thoại và trình duyệt tự quyết định kích thước
#if !UNITY_EDITOR
            Vector2 r = Resolutions[Mathf.Clamp(Settings.resolution, 0, Resolutions.Length - 1)];
            // chế độ cửa sổ: thu lại để thanh tiêu đề và taskbar không che mất game
            if (!Settings.fullscreen) r *= Mathf.Min(1f, 0.88f * Resolutions[0].x / r.x, 0.88f * Resolutions[0].y / r.y);
            Screen.SetResolution(Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y), Settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
        }
    }
}
