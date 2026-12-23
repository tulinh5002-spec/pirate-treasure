using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PirateTreasure
{
    // Toàn bộ màn hình giao diện: bắt đầu, đăng nhập, menu, chọn nhân vật, chọn màn, cài đặt, hướng dẫn,
    // giới thiệu màn, tạm dừng, mất mạng, qua màn, game over, chiến thắng, hội thoại NPC.
    public partial class GameRoot
    {
        Action screenUpdate;      // xử lý phím riêng của màn hình đang mở
        bool subScreenOpen;
        float screenOpenedAt;

        void Open(GameState s, Action perFrame = null)
        {
            ClearScreens(); SetState(s); screenUpdate = perFrame; screenOpenedAt = Time.unscaledTime;
        }

        void UpdateScreens() { screenUpdate?.Invoke(); }

        bool AnyKeyAfter(float delay)
        {
            if (Time.unscaledTime - screenOpenedAt < delay) return false;
            var kb = Keyboard.current;
            return (kb != null && kb.anyKey.wasPressedThisFrame) || TouchInput.Tapped;
        }

        // ================= MÀN HÌNH BẮT ĐẦU =================
        void ShowStart()
        {
            UnloadLevel();
            Open(GameState.Start, () =>
            {
                if (AnyKeyAfter(0.4f))
                {
                    Audio.Play(Sfx.Click);
                    string last = PlayerPrefs.GetString("pt_last_user", null);
                    if (last != null) { Session.SignIn(last); ShowMainMenu(); } else ShowLogin(false);
                }
            });
            Audio.PlayMusic(Music.Menu);
            UI.Background(screenRoot, "bg_start");
            UI.Img(screenRoot, "UI/logo", 0, null, "Logo").rectTransform.Place(UI.C, UI.C, new Vector2(0, 160), new Vector2(1100, 420));
            UI.Label(screenRoot, Loc.Get("subtitle"), 46, UI.Cream, UI.C, UI.C, new Vector2(0, -90), new Vector2(1200, 70), TextAnchor.MiddleCenter, true);
            var press = UI.Label(screenRoot, Loc.Get("press_start"), 40, UI.Gold, UI.C, UI.C, new Vector2(0, -300), new Vector2(1200, 60));
            press.gameObject.AddComponent<Blink>();
            UI.Label(screenRoot, "v1.0  ·  Unity 6", 22, new Color(1, 1, 1, 0.6f), UI.BR, UI.BR, new Vector2(-30, 20), new Vector2(400, 40), TextAnchor.LowerRight);
        }

        // ================= ĐĂNG NHẬP / ĐĂNG KÝ =================
        void ShowLogin(bool register)
        {
            Open(GameState.Login);
            UI.Background(screenRoot, "bg_start");
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.45f));
            UI.Img(screenRoot, "UI/logo", 0, null, "Logo").rectTransform.Place(UI.T, UI.T, new Vector2(0, -20), new Vector2(620, 236));
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, new Vector2(0, -110), new Vector2(720, 640)).transform;
            UI.Btn(p, Loc.Get("login"), !register, () => ShowLogin(false), UI.T, UI.T, new Vector2(-150, -36), new Vector2(280, 70));
            UI.Btn(p, Loc.Get("register"), register, () => ShowLogin(true), UI.T, UI.T, new Vector2(150, -36), new Vector2(280, 70));
            UI.Label(p, Loc.Get("username"), 26, UI.Cream, UI.T, UI.T, new Vector2(0, -130), new Vector2(560, 36), TextAnchor.MiddleLeft);
            var user = UI.Input(p, Loc.Get("username"), false, UI.T, UI.T, new Vector2(0, -170), new Vector2(560, 72));
            UI.Label(p, Loc.Get("password"), 26, UI.Cream, UI.T, UI.T, new Vector2(0, -258), new Vector2(560, 36), TextAnchor.MiddleLeft);
            var pass = UI.Input(p, "••••", true, UI.T, UI.T, new Vector2(0, -298), new Vector2(560, 72));
            var err = UI.Label(p, "", 26, UI.Red, UI.T, UI.T, new Vector2(0, -382), new Vector2(620, 40));
            Action submit = () =>
            {
                string e = register ? Session.Register(user.text, pass.text) : Session.Login(user.text, pass.text);
                if (e != null) { err.text = Loc.Get(e); Audio.Play(Sfx.Locked); } else ShowMainMenu();
            };
            UI.Btn(p, register ? Loc.Get("create_account") : Loc.Get("login"), true, submit, UI.T, UI.T, new Vector2(0, -432), new Vector2(560, 80), 34);
            UI.Btn(p, Loc.Get("guest"), false, () => { Session.SignIn(""); PlayerPrefs.DeleteKey("pt_last_user"); ShowMainMenu(); }, UI.T, UI.T, new Vector2(0, -530), new Vector2(560, 70), 26);
            screenUpdate = () =>
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) submit();
                if (kb != null && kb.tabKey.wasPressedThisFrame) { if (user.isFocused) pass.ActivateInputField(); else user.ActivateInputField(); }
            };
            user.ActivateInputField();
        }

        // ================= MENU CHÍNH =================
        public void ShowMainMenu()
        {
            UnloadLevel();
            Open(GameState.Menu);
            Audio.PlayMusic(Music.Menu);
            UI.Background(screenRoot, "bg_menu");
            UI.Img(screenRoot, "UI/logo", 0, null, "Logo").rectTransform.Place(UI.TL, UI.TL, new Vector2(70, -40), new Vector2(720, 275));
            string[] keys = { "continue", "new_game", "level_select", "change_captain", "shop", "history", "how_to_play", "settings", "quit" };
            Action[] acts = {
                () => { Session.NewRun(Mathf.Clamp(Session.Profile.unlocked, 1, Session.LevelCount)); StartLevel(Session.Level); },
                () => ShowCharacterSelect(true),
                ShowLevelSelect,
                () => ShowCharacterSelect(false, 1, true),
                () => ShowShop(ShowMainMenu),
                () => ShowHistory(),
                () => ShowHowTo(ShowMainMenu),
                () => ShowSettings(ShowMainMenu),
                Quit };
            float y = -320;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == "quit" && (TouchInput.Mobile || TouchInput.Web)) continue;   // điện thoại và trình duyệt không có nút thoát
                if (i == 0 && Session.Profile.unlocked <= 1 && Session.Profile.bestScore[1] == 0) continue;   // chưa chơi lần nào thì ẩn Continue
                UI.Btn(screenRoot, Loc.Get(keys[i]), i == 0 || (i == 1 && Session.Profile.unlocked <= 1), acts[i], UI.TL, UI.TL, new Vector2(150, y), new Vector2(480, 70), 30);
                y -= 80;
            }
            // góc phải: tài khoản và kỷ lục
            var badge = UI.Panel(screenRoot, "panel_wood", UI.TR, UI.TR, new Vector2(-40, -36), new Vector2(520, 170)).transform;
            UI.Icon(badge, "skull", UI.L, UI.L, new Vector2(28, 20), 64);
            UI.Label(badge, Session.DisplayName, 34, UI.Gold, UI.TL, UI.TL, new Vector2(110, -24), new Vector2(380, 46), TextAnchor.MiddleLeft);
            UI.Label(badge, Loc.Get("high_score") + ": " + Session.Profile.highScore, 26, UI.Cream, UI.TL, UI.TL, new Vector2(110, -72), new Vector2(380, 40), TextAnchor.MiddleLeft);
            UI.Btn(badge, Loc.Get("logout"), false, () => { PlayerPrefs.DeleteKey("pt_last_user"); ShowLogin(false); }, UI.BR, UI.BR, new Vector2(-24, 18), new Vector2(170, 46), 22);
            // nhân vật đang chọn
            var ch = UI.SpriteImg(screenRoot, CharacterSprite.Portrait(Session.Character.id), UI.BR, UI.BR, new Vector2(-120, -60), new Vector2(720, 720));
            ch.gameObject.AddComponent<UiCharacter>().sheet = Session.Character.id;
            ch.raycastTarget = true;   // bấm vào nhân vật cũng mở màn đổi nhân vật
            var chBtn = ch.gameObject.AddComponent<Button>(); chBtn.transition = Selectable.Transition.None;
            chBtn.onClick.AddListener(() => { Audio.Play(Sfx.Click); ShowCharacterSelect(false, 1, true); });
            UI.Label(screenRoot, Session.Character.name, 38, UI.Gold, UI.BR, UI.BR, new Vector2(-300, 60), new Vector2(500, 60), TextAnchor.MiddleCenter, true);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ================= CHỌN NHÂN VẬT =================
        void ShowCharacterSelect(bool newGame, int levelToStart = 1, bool pickOnly = false)
        {
            Open(GameState.Menu);
            UI.Background(screenRoot, "bg_select");
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.35f));
            UI.Label(screenRoot, Loc.Get("choose_captain"), 72, UI.Gold, UI.T, UI.T, new Vector2(0, -40), new Vector2(1400, 100), TextAnchor.MiddleCenter, true);
            int sel = Session.Profile.character;
            var stage = UI.Rect("Stage", screenRoot).Place(UI.C, UI.C, new Vector2(-260, 40), new Vector2(700, 700));
            var preview = UI.SpriteImg(stage, CharacterSprite.Portrait(Session.Characters[sel].id), UI.C, UI.C, Vector2.zero, new Vector2(760, 760));
            var anim = preview.gameObject.AddComponent<UiCharacter>();
            var info = UI.Panel(screenRoot, "panel_parchment", UI.R, UI.R, new Vector2(-90, 40), new Vector2(620, 560)).transform;
            var nameT = UI.Label(info, "", 52, UI.Ink, UI.T, UI.T, new Vector2(0, -30), new Vector2(560, 70), TextAnchor.MiddleCenter, true, false);
            var descT = UI.Label(info, "", 28, UI.Ink, UI.T, UI.T, new Vector2(0, -100), new Vector2(560, 40), TextAnchor.MiddleCenter, false, false);
            UI.Label(info, Loc.Get("hp_lives"), 28, UI.Ink, UI.T, UI.T, new Vector2(0, -150), new Vector2(560, 40), TextAnchor.MiddleCenter, false, false);
            var bars = new List<RectTransform>(); var vals = new List<Text>();
            string[] labels = { Loc.Get("speed"), Loc.Get("sword"), Loc.Get("gun") };
            string[] icons = { "star", "sword", "pistol" };
            for (int i = 0; i < 3; i++)
            {
                float y = -220 - i * 90;
                UI.Icon(info, icons[i], UI.TL, UI.TL, new Vector2(40, y), 56);
                UI.Label(info, labels[i], 28, UI.Ink, UI.TL, UI.TL, new Vector2(110, y), new Vector2(200, 56), TextAnchor.MiddleLeft, false, false);
                var frame = UI.Img(info, "UI/bar_frame", 10, null, "Bar"); frame.rectTransform.Place(UI.TL, UI.TL, new Vector2(300, y - 10), new Vector2(200, 36));
                var fill = UI.Img(frame.transform, null, 0, UI.Gold, "Fill"); fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(0.5f, 1); fill.rectTransform.offsetMin = new Vector2(6, 6); fill.rectTransform.offsetMax = new Vector2(-2, -6);
                bars.Add(fill.rectTransform);
                vals.Add(UI.Label(info, "", 28, UI.Ink, UI.TL, UI.TL, new Vector2(510, y), new Vector2(90, 56), TextAnchor.MiddleLeft, false, false));
            }
            var cards = new List<Image>();
            Action refresh = null;
            refresh = () =>
            {
                var c = Session.Characters[sel];
                anim.sheet = c.id; preview.sprite = CharacterSprite.Portrait(c.id);
                nameT.text = c.name; descT.text = Loc.Pick(c.desc_en, c.desc_vi);
                float[] v = { c.speed / 4f, c.sword / 28f, c.gun / 13f }; string[] txt = { c.speed.ToString("0.0"), c.sword.ToString(), c.gun.ToString() };
                for (int i = 0; i < 3; i++) { bars[i].anchorMax = new Vector2(Mathf.Clamp01(v[i]), 1); vals[i].text = txt[i]; }
                for (int i = 0; i < cards.Count; i++) cards[i].sprite = Res.Sprite(i == sel ? "UI/slot_sel" : "UI/slot", 100f, null, 12);
            };
            for (int i = 0; i < Session.Characters.Length; i++)
            {
                int k = i;
                var card = UI.Img(screenRoot, "UI/slot", 12, null, "Card"); card.rectTransform.Place(UI.B, UI.B, new Vector2(-460 + i * 230, 130), new Vector2(200, 200)); card.raycastTarget = true;
                var face = UI.SpriteImg(card.transform, CharacterSprite.Portrait(Session.Characters[i].id), UI.C, UI.C, new Vector2(0, -20), new Vector2(330, 330));
                var btn = card.gameObject.AddComponent<Button>(); btn.targetGraphic = card;
                btn.onClick.AddListener(() => { Audio.Play(Sfx.Click); sel = k; refresh(); });
                card.gameObject.AddComponent<ButtonFx>();
                cards.Add(card);
            }
            UI.Btn(screenRoot, "<", false, () => { sel = (sel + 2) % 3; refresh(); }, UI.C, UI.C, new Vector2(-620, 40), new Vector2(90, 110), 54);
            UI.Btn(screenRoot, ">", false, () => { sel = (sel + 1) % 3; refresh(); }, UI.C, UI.C, new Vector2(100, 40), new Vector2(90, 110), 54);
            UI.Btn(screenRoot, Loc.Get("back"), false, (newGame || pickOnly) ? (Action)ShowMainMenu : ShowLevelSelect, UI.BL, UI.BL, new Vector2(60, 50), new Vector2(300, 84));
            UI.Btn(screenRoot, Loc.Get(pickOnly ? "choose" : "set_sail"), true, () =>
            {
                Session.Profile.character = sel; Session.SaveProfile();
                if (pickOnly) { ShowMainMenu(); return; }
                Session.NewRun(newGame ? 1 : levelToStart); StartLevel(Session.Level);
            }, UI.BR, UI.BR, new Vector2(-60, 50), new Vector2(380, 96), 38);
            refresh();
        }

        // ================= CHỌN MÀN =================
        void ShowLevelSelect()
        {
            Open(GameState.Menu);
            UI.Background(screenRoot, "worldmap");
            UI.Label(screenRoot, Loc.Get("level_select"), 64, UI.Gold, UI.T, UI.T, new Vector2(0, -30), new Vector2(1200, 90), TextAnchor.MiddleCenter, true);
            UI.Btn(screenRoot, Loc.Get("back"), false, ShowMainMenu, UI.TL, UI.TL, new Vector2(40, -40), new Vector2(260, 80));
            Vector2[] nodes = { new Vector2(380, 700), new Vector2(760, 430), new Vector2(1180, 680), new Vector2(1540, 340) };
            var info = UI.Panel(screenRoot, "panel_parchment", UI.BR, UI.BR, new Vector2(-40, 40), new Vector2(560, 420)).transform;
            var title = UI.Label(info, "", 44, UI.Ink, UI.T, UI.T, new Vector2(0, -26), new Vector2(520, 60), TextAnchor.MiddleCenter, true, false);
            var goals = UI.Label(info, "", 26, UI.Ink, UI.T, UI.T, new Vector2(0, -96), new Vector2(500, 190), TextAnchor.UpperLeft, false, false);
            var best = UI.Label(info, "", 26, UI.Ink, UI.T, UI.T, new Vector2(0, -262), new Vector2(500, 40), TextAnchor.MiddleLeft, false, false);
            Button play = null; int chosen = Mathf.Clamp(Session.Profile.unlocked, 1, 4);
            Action<int> select = lv =>
            {
                chosen = lv; var d = LevelData.Load(lv);
                title.text = Loc.Get("level") + " " + lv + " – " + (d != null ? d.Title : "");
                var lines = d == null ? new string[0] : (Loc.Vi ? d.intro_vi : d.intro_en);
                goals.text = "• " + string.Join("\n• ", lines);
                bool open = lv <= Session.Profile.unlocked;
                best.text = open ? Loc.Get("best") + ": " + Session.Profile.bestScore[lv] : Loc.Get("locked");
                play.interactable = open; play.SetLabel(open ? Loc.Get("play") : Loc.Get("locked"));
            };
            play = UI.Btn(info, Loc.Get("play"), true, () => ShowCharacterSelect(false, chosen), UI.B, UI.B, new Vector2(0, 26), new Vector2(360, 80), 34);
            for (int i = 0; i < 4; i++)
            {
                int lv = i + 1; bool open = lv <= Session.Profile.unlocked; int stars = Session.Profile.stars[lv];
                var pos = new Vector2(nodes[i].x, -nodes[i].y);
                var b = UI.Btn(screenRoot, open ? lv.ToString() : "", open && lv == Session.Profile.unlocked, () => select(lv), UI.TL, UI.C, pos, new Vector2(110, 110), 54);
                if (!open) UI.Icon(b.transform, "lock", UI.C, UI.C, Vector2.zero, 64);
                if (stars > 0) for (int s = 0; s < 3; s++) UI.Icon(b.transform, s < stars ? "star" : "skull", UI.B, UI.T, new Vector2(-40 + s * 40, -4), 40).color = s < stars ? Color.white : new Color(1, 1, 1, 0.35f);
                var d = LevelData.Load(lv);
                if (d != null) UI.Label(screenRoot, d.Title, 30, UI.Cream, UI.TL, UI.C, pos + new Vector2(0, 120), new Vector2(420, 44), TextAnchor.MiddleCenter, true);
            }
            select(chosen);
        }

        // ================= CÀI ĐẶT =================
        void ShowSettings(Action back)
        {
            bool inGame = State == GameState.Paused;
            if (inGame) { subScreenOpen = true; for (int i = screenRoot.childCount - 1; i >= 0; i--) Destroy(screenRoot.GetChild(i).gameObject); }
            else Open(GameState.Menu);
            if (!inGame) UI.Background(screenRoot, "bg_menu");
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.55f));
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, Vector2.zero, new Vector2(980, 850)).transform;
            UI.Label(p, Loc.Get("settings"), 64, UI.Gold, UI.T, UI.T, new Vector2(0, -24), new Vector2(800, 90), TextAnchor.MiddleCenter, true);
            var s = Session.Settings;
            float y = -150;
            Action<string> row = label => UI.Label(p, label, 32, UI.Cream, UI.TL, UI.TL, new Vector2(70, y), new Vector2(420, 60), TextAnchor.MiddleLeft);
            row(Loc.Get("music")); UI.SliderCtl(p, s.music, v => { s.music = v; Audio.ApplySettings(); }, UI.TL, UI.TL, new Vector2(500, y - 14), new Vector2(400, 34)); y -= 90;
            row(Loc.Get("sfx")); UI.SliderCtl(p, s.sfx, v => { s.sfx = v; Audio.Play(Sfx.Coin); }, UI.TL, UI.TL, new Vector2(500, y - 14), new Vector2(400, 34)); y -= 90;
            Button fs = null, res = null, lang = null, dmg = null;
            if (!TouchInput.Mobile && !TouchInput.Web) { row(Loc.Get("fullscreen")); fs = UI.Btn(p, "", false, () => { s.fullscreen = !s.fullscreen; fs.SetLabel(Loc.Get(s.fullscreen ? "on" : "off")); Session.ApplyDisplay(); }, UI.TL, UI.TL, new Vector2(500, y), new Vector2(400, 64)); fs.SetLabel(Loc.Get(s.fullscreen ? "on" : "off")); y -= 90;
            Func<string> resText = () => { var r = Session.Resolutions[s.resolution]; return "<  " + r.x + " x " + r.y + "  >"; };
            row(Loc.Get("resolution")); res = UI.Btn(p, "", false, () => { s.resolution = (s.resolution + 1) % Session.Resolutions.Length; res.SetLabel(resText()); Session.ApplyDisplay(); }, UI.TL, UI.TL, new Vector2(500, y), new Vector2(400, 64)); res.SetLabel(resText()); y -= 90; }
            row(Loc.Get("language")); lang = UI.Btn(p, s.language == 1 ? "Tiếng Việt" : "English", false, () => { s.language = 1 - s.language; Session.SaveSettings(); ShowSettings(back); }, UI.TL, UI.TL, new Vector2(500, y), new Vector2(400, 64)); y -= 90;
            row(Loc.Get("damage_numbers")); dmg = UI.Btn(p, "", false, () => { s.damageNumbers = !s.damageNumbers; dmg.SetLabel(Loc.Get(s.damageNumbers ? "on" : "off")); }, UI.TL, UI.TL, new Vector2(500, y), new Vector2(400, 64)); dmg.SetLabel(Loc.Get(s.damageNumbers ? "on" : "off"));
            UI.Btn(p, Loc.Get("reset_default"), false, () => { Session.Settings = new GameSettings(); Session.SaveSettings(); Audio.ApplySettings(); Session.ApplyDisplay(); ShowSettings(back); }, UI.B, UI.B, new Vector2(-220, 40), new Vector2(380, 80));
            UI.Btn(p, Loc.Get("save"), true, () => { Session.SaveSettings(); back(); }, UI.B, UI.B, new Vector2(220, 40), new Vector2(380, 80), 34);
        }

        // ================= HƯỚNG DẪN =================
        void ShowHowTo(Action back, int tab = 0)
        {
            bool inGame = State == GameState.Paused;
            if (inGame) { subScreenOpen = true; for (int i = screenRoot.childCount - 1; i >= 0; i--) Destroy(screenRoot.GetChild(i).gameObject); }
            else Open(GameState.Menu);
            if (!inGame) UI.Background(screenRoot, "bg_menu");
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.5f));
            var p = UI.Panel(screenRoot, "panel_parchment", UI.C, UI.C, new Vector2(0, -10), new Vector2(1640, 920)).transform;
            UI.Label(p, Loc.Get("how_to_play"), 60, UI.Ink, UI.T, UI.T, new Vector2(0, -22), new Vector2(1000, 80), TextAnchor.MiddleCenter, true, false);
            string[] tabs = { "tab_controls", "tab_enemies", "tab_rules" };
            for (int i = 0; i < 3; i++) { int k = i; UI.Btn(p, Loc.Get(tabs[i]), i == tab, () => ShowHowTo(back, k), UI.T, UI.T, new Vector2(-420 + i * 420, -112), new Vector2(380, 72)); }
            var area = UI.Rect("Content", p).Place(UI.T, UI.T, new Vector2(0, -200), new Vector2(1520, 580));
            if (tab == 0)
            {
                string[,] rows = {
                    { "W A S D  /  ARROW KEYS", "controls_move" }, { "SHIFT", "controls_sprint" }, { "SPACE  /  X", "controls_dodge" },
                    { "LEFT CLICK  /  Z", "controls_sword" }, { "RIGHT CLICK  /  C", "controls_gun" }, { "E", "controls_interact" }, { "Q  /  R", "controls_potion" }, { "M", "controls_map" }, { "ESC  /  P", "controls_pause" } };
                if (TouchInput.Mobile) rows = new[,] {
                    { Loc.Get("touch_stick"), "controls_move" }, { Loc.Get("touch_run"), "controls_sprint" }, { Loc.Get("touch_shove"), "controls_push" },
                    { Loc.Get("touch_sword"), "controls_sword" }, { Loc.Get("touch_gun"), "controls_gun" }, { Loc.Get("touch_use"), "controls_interact" }, { Loc.Get("touch_potion"), "controls_drink" }, { Loc.Get("touch_map"), "controls_map" } };
                for (int i = 0; i < rows.GetLength(0); i++)
                {
                    float y = -i * 66;
                    var key = UI.Img(area, "UI/panel_dark", 16, null, "Key"); key.rectTransform.Place(UI.TL, UI.TL, new Vector2(120, y), new Vector2(560, 58));
                    UI.Label(key.transform, rows[i, 0], 28, UI.Gold, UI.C, UI.C, Vector2.zero, new Vector2(540, 60));
                    UI.Label(area, Loc.Get(rows[i, 1]), 32, UI.Ink, UI.TL, UI.TL, new Vector2(720, y), new Vector2(700, 58), TextAnchor.MiddleLeft, false, false);
                }
            }
            else if (tab == 1)
            {
                string[] ids = { "pirate", "skeleton", "crab", "commander", "captain" };
                for (int i = 0; i < ids.Length; i++)
                {
                    var d = EnemyDef.All[ids[i]];
                    var card = UI.Img(area, "UI/panel_wood", 24, null, "Card"); card.rectTransform.Place(UI.TL, UI.TL, new Vector2(i * 304, 0), new Vector2(288, 560));
                    UI.Label(card.transform, d.name, d.name.Length > 12 ? 28 : 34, UI.Gold, UI.T, UI.T, new Vector2(0, -20), new Vector2(270, 50), TextAnchor.MiddleCenter, true);
                    UI.SpriteImg(card.transform, CharacterSprite.Portrait(d.sheet), UI.T, UI.T, new Vector2(0, 0), new Vector2(380, 380));
                    string speed = d.chaseSpeed >= 3 ? Loc.Pick("Fast", "Nhanh") : d.chaseSpeed <= 1.4f ? Loc.Pick("Slow", "Chậm") : Loc.Pick("Medium", "Trung bình");
                    UI.Label(card.transform, Loc.Get("hp") + " " + d.hp + "\n" + Loc.Get("damage") + " " + d.damage + "\n" + Loc.Get("speed") + ": " + speed + "\n+" + d.score + " " + Loc.Get("points"), 28, UI.Cream, UI.B, UI.B, new Vector2(0, 30), new Vector2(260, 180));
                }
            }
            else
            {
                string plus = Loc.Pick("Coin +10\nPirate +20\nSkeleton +30\nCrab Monster +40\nMini Boss +200\nPirate Captain +500\nTreasure +100\nLevel clear +100",
                                       "Nhặt xu +10\nHạ Pirate +20\nHạ Skeleton +30\nHạ Crab Monster +40\nHạ Mini Boss +200\nHạ Pirate Captain +500\nKho báu +100\nQua màn +100");
                string minus = Loc.Pick("Hit by an enemy -10\nStep on spikes -20\nFall into a pit or lava -30\nLose a life -50",
                                        "Bị đánh trúng -10\nDẫm bẫy gai -20\nRơi xuống vực / dung nham -30\nMất 1 mạng -50");
                string lives = Loc.Pick("You have 3 lives and 100 HP. When HP reaches 0 or you fall, you lose a life and respawn at the last checkpoint flag. No lives left = GAME OVER, start again from level 1.",
                                        "Bạn có 3 mạng, mỗi mạng 100 HP. Hết máu hoặc rơi xuống vực sẽ mất 1 mạng và hồi sinh ở lá cờ checkpoint gần nhất. Hết mạng = GAME OVER, phải chơi lại từ màn 1.");
                lives += "\n" + (TouchInput.Mobile ? Loc.Pick("Sprinting and pushing use stamina (yellow bar).", "Chạy nhanh và đẩy tốn thể lực (thanh vàng).")
                    : Loc.Pick("Sprinting and rolling use stamina (yellow bar).", "Chạy nhanh và lăn né tốn thể lực (thanh vàng)."))
                    + Loc.Pick(" The pistol holds 6 bullets and only fires when an enemy is close.", " Súng có 6 viên, chỉ bắn được khi địch ở gần.")
                    + (TouchInput.Mobile ? Loc.Pick(" Push right as an enemy attacks: your next slash deals double damage.", " Đẩy đúng lúc địch ra đòn: nhát chém kế tiếp mạnh gấp đôi.")
                    : Loc.Pick(" Roll right as an enemy attacks: your next slash deals double damage.", " Lăn đúng lúc địch ra đòn: nhát chém kế tiếp mạnh gấp đôi."));
                UI.Label(area, "<color=#2e7d32>" + plus + "</color>", 32, UI.Ink, UI.TL, UI.TL, new Vector2(60, 0), new Vector2(560, 420), TextAnchor.UpperLeft, false, false);
                UI.Label(area, "<color=#b71c1c>" + minus + "</color>", 32, UI.Ink, UI.TL, UI.TL, new Vector2(640, 0), new Vector2(820, 220), TextAnchor.UpperLeft, false, false);
                UI.Label(area, lives, 26, UI.Ink, UI.TL, UI.TL, new Vector2(640, -240), new Vector2(820, 320), TextAnchor.UpperLeft, false, false);
            }
            UI.Btn(p, Loc.Get("back"), false, back, UI.B, UI.B, new Vector2(0, 26), new Vector2(320, 76));
        }

        // ================= GIỚI THIỆU MÀN =================
        void ShowIntro()
        {
            var d = level.Data;
            Open(GameState.Intro, () => { if (AnyKeyAfter(0.6f)) BeginPlay(); });
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.6f));
            var p = UI.Panel(screenRoot, "panel_parchment", UI.C, UI.C, Vector2.zero, new Vector2(900, 600)).transform;
            UI.Label(p, Loc.Get("level") + " " + d.id, 40, UI.Ink, UI.T, UI.T, new Vector2(0, -30), new Vector2(800, 50), TextAnchor.MiddleCenter, true, false);
            UI.Label(p, d.Title, 72, new Color32(150, 40, 30, 255), UI.T, UI.T, new Vector2(0, -80), new Vector2(840, 100), TextAnchor.MiddleCenter, true, false);
            UI.Label(p, Loc.Get("objectives"), 32, UI.Ink, UI.T, UI.T, new Vector2(0, -190), new Vector2(760, 44), TextAnchor.MiddleLeft, false, false);
            var lines = Loc.Vi ? d.intro_vi : d.intro_en;
            UI.Label(p, "• " + string.Join("\n• ", lines), 30, UI.Ink, UI.T, UI.T, new Vector2(0, -240), new Vector2(760, 240), TextAnchor.UpperLeft, false, false);
            UI.Label(p, Loc.Get("press_continue"), 28, new Color32(120, 70, 30, 255), UI.B, UI.B, new Vector2(0, 30), new Vector2(800, 44), TextAnchor.MiddleCenter, false, false).gameObject.AddComponent<Blink>();
        }

        // ================= TẠM DỪNG =================
        public void ShowPause()
        {
            Open(GameState.Paused);
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.6f));
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, new Vector2(-230, 0), new Vector2(620, 720)).transform;
            UI.Label(p, Loc.Get("paused"), 66, UI.Gold, UI.T, UI.T, new Vector2(0, -26), new Vector2(560, 90), TextAnchor.MiddleCenter, true);
            float y = -150;
            UI.Btn(p, Loc.Get("resume"), true, Resume, UI.T, UI.T, new Vector2(0, y), new Vector2(500, 82), 32); y -= 104;
            UI.Btn(p, Loc.Get("restart_cp"), false, RestartFromCheckpoint, UI.T, UI.T, new Vector2(0, y), new Vector2(500, 82), 26); y -= 104;
            UI.Btn(p, Loc.Get("how_to_play"), false, () => ShowHowTo(ShowPause), UI.T, UI.T, new Vector2(0, y), new Vector2(500, 82), 30); y -= 104;
            UI.Btn(p, Loc.Get("settings"), false, () => ShowSettings(ShowPause), UI.T, UI.T, new Vector2(0, y), new Vector2(500, 82), 30); y -= 104;
            UI.Btn(p, Loc.Get("main_menu"), false, () => Confirm(Loc.Get("confirm_quit"), ToMainMenu, ShowPause), UI.T, UI.T, new Vector2(0, y), new Vector2(500, 82), 30);
            var card = UI.Panel(screenRoot, "panel_parchment", UI.C, UI.C, new Vector2(330, 0), new Vector2(440, 560)).transform;
            var lv = level;
            string items = "";
            if (lv != null && lv.Data.hasGate)
            {
                var g = lv.Data.gate;
                if (g.needMap > 0) items += "\n" + (g.mapType == "TreasureMap" ? Loc.Get("treasure_map") : Loc.Get("map_pieces")) + ": " + lv.MapCount(g.mapType) + "/" + g.needMap;
                if (!string.IsNullOrEmpty(g.needKey)) items += "\n" + (g.needKey == "GoldenKey" ? Loc.Get("golden_key") : Loc.Get("key")) + ": " + (lv.Keys.Contains(g.needKey) ? 1 : 0) + "/1";
            }
            UI.Label(card, (lv != null ? Loc.Get("level") + " " + lv.Data.id + "\n" + lv.Data.Title : ""), 34, UI.Ink, UI.T, UI.T, new Vector2(0, -30), new Vector2(400, 110), TextAnchor.MiddleCenter, true, false);
            UI.Label(card, Loc.Get("score") + ": " + Session.Score + "\n" + Loc.Get("coins") + ": " + Session.Coins + "\n" + Loc.Get("lives") + ": " + Session.Lives + "\n" + Loc.Get("time") + ": " + FormatTime(Session.LevelTime) + items,
                     30, UI.Ink, UI.T, UI.T, new Vector2(0, -170), new Vector2(380, 360), TextAnchor.UpperLeft, false, false);
        }

        // ================= BẢN ĐỒ LỚN =================
        // Mở bằng cách bấm vào bản đồ nhỏ hoặc phím M; game tạm dừng trong lúc xem.
        public void ShowBigMap()
        {
            if (level == null || State != GameState.Playing) return;
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            Open(GameState.Paused, () =>
            {
                if (Time.unscaledTime > screenOpenedAt && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Resume();
            });
            Audio.Play(Sfx.Click);
            var lv = level; var d = lv.Data;
            var shade = UI.Shade(screenRoot, new Color(0, 0, 0, 0.7f));   // bấm ra ngoài khung cũng đóng
            var sb = shade.gameObject.AddComponent<Button>(); sb.transition = Selectable.Transition.None; sb.onClick.AddListener(Resume);
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, Vector2.zero, new Vector2(1640, 1000)).transform;
            UI.Label(p, Loc.Get("map") + " – " + d.Title, 50, UI.Gold, UI.T, UI.T, new Vector2(0, -18), new Vector2(1100, 70), TextAnchor.MiddleCenter, true);
            UI.Btn(p, Loc.Get("close"), true, Resume, UI.TR, UI.TR, new Vector2(-36, -22), new Vector2(200, 64), 28);

            const float W = 1560, H = 780;
            var raw = UI.Rect("BigMap", p).Place(UI.T, UI.T, new Vector2(0, -98), new Vector2(W, H)).gameObject.AddComponent<RawImage>();
            raw.texture = lv.MapTexture; raw.raycastTarget = false;
            raw.gameObject.AddComponent<RectMask2D>();
            Func<Vector2, Vector2> at = w => new Vector2(w.x / lv.Size.x * W, w.y / lv.Size.y * H);
            Vector2 foot = new Vector2(0.5f, 0.27f);   // chân nhân vật trong ô ảnh

            int coins = 0, potions = 0, items = 0, foes = 0;
            var pickups = new List<Pickup>(FindObjectsByType<Pickup>(FindObjectsSortMode.None));
            pickups.Sort((a, b) => MapRank(a.type).CompareTo(MapRank(b.type)));   // vật phẩm nhiệm vụ vẽ trên cùng
            foreach (var it in pickups)
            {
                int rank = MapRank(it.type);
                if (rank == 0) coins++; else if (rank == 1) potions++; else items++;
                UI.Icon(raw.transform, Res.ItemIcon(it.type), UI.BL, UI.C, at(it.transform.position), rank == 0 ? 28 : rank == 1 ? 36 : 44);
            }
            if (d.hasGate) UI.Icon(raw.transform, "flag", UI.BL, UI.C, at(d.W(d.gate.x, d.gate.y)), 48);
            if (d.hasChest && !lv.HasTreasure) UI.Icon(raw.transform, "chest", UI.BL, UI.C, at(d.W(d.chest.x, d.chest.y)), 48);
            if (d.hasNpc) UI.SpriteImg(raw.transform, CharacterSprite.Portrait("npc_sailor"), UI.BL, foot, at(d.W(d.npc.x, d.npc.y)), new Vector2(110, 110));
            foreach (var e in Enemy.Alive)
            {
                if (e == null || e.Health.Dead) continue;
                foes++;
                MapSpot(raw.transform, at(e.transform.position), UI.Red, e.IsBoss ? 34 : 22);
                float size = 110f * e.Def.scale;
                UI.SpriteImg(raw.transform, CharacterSprite.Portrait(e.Def.sheet), UI.BL, foot, at(e.transform.position), new Vector2(size, size));
            }
            var me = at(lv.Player.transform.position);
            MapSpot(raw.transform, me, UI.Gold, 48).gameObject.AddComponent<Blink>();
            UI.SpriteImg(raw.transform, CharacterSprite.Portrait(Session.Character.id), UI.BL, foot, me, new Vector2(150, 150));

            // chú thích + số lượng còn lại
            var legend = new List<(string icon, Color dot, string text)>
            {
                (null, UI.Gold, Loc.Get("map_you")), (null, UI.Red, Loc.Get("map_enemies") + ": " + foes),
                ("potion", Color.white, Loc.Get("map_potions") + ": " + potions), ("coin", Color.white, Loc.Get("map_coins") + ": " + coins),
            };
            if (d.hasGate) legend.Add((Res.ItemIcon(d.gate.needMap > 0 ? d.gate.mapType : d.gate.needKey), Color.white, Loc.Get("map_items") + ": " + items));
            legend.Add((d.hasGate ? "flag" : "chest", Color.white, Loc.Get("map_goal")));
            float x = 50, step = 1540f / legend.Count;
            foreach (var l in legend)
            {
                if (l.icon != null) UI.Icon(p, l.icon, UI.BL, UI.BL, new Vector2(x, 34), 48);
                else UI.Img(p, "Objects/fx_glow", 0, l.dot, "Dot").rectTransform.Place(UI.BL, UI.BL, new Vector2(x, 34), new Vector2(48, 48));
                UI.Label(p, l.text, 26, UI.Cream, UI.BL, UI.BL, new Vector2(x + 58, 34), new Vector2(step - 62, 48), TextAnchor.MiddleLeft);
                x += step;
            }
        }

        static int MapRank(string type) => type == "Coin" ? 0 : type == "Potion" ? 1 : 2;

        // đốm màu dưới chân nhân vật trên bản đồ lớn
        static Image MapSpot(Transform map, Vector2 pos, Color c, float size)
        {
            var i = UI.Img(map, "Objects/fx_glow", 0, c, "Spot");
            i.rectTransform.Place(UI.BL, UI.C, pos, new Vector2(size * 2f, size * 1.4f));
            return i;
        }

        void Confirm(string msg, Action yes, Action no)
        {
            for (int i = screenRoot.childCount - 1; i >= 0; i--) Destroy(screenRoot.GetChild(i).gameObject);
            subScreenOpen = true;
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.65f));
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, Vector2.zero, new Vector2(820, 360)).transform;
            UI.Label(p, msg, 32, UI.Cream, UI.T, UI.T, new Vector2(0, -50), new Vector2(720, 140));
            UI.Btn(p, Loc.Get("no"), false, no, UI.B, UI.B, new Vector2(-180, 40), new Vector2(300, 80));
            UI.Btn(p, Loc.Get("yes"), true, yes, UI.B, UI.B, new Vector2(180, 40), new Vector2(300, 80));
        }

        static string FormatTime(float s) { int m = (int)(s / 60), sec = (int)(s % 60); return m.ToString("00") + ":" + sec.ToString("00"); }

        // ================= MẤT MẠNG =================
        void ShowLifeLost()
        {
            float until = Time.unscaledTime + 3f;
            Text count = null;
            Open(GameState.LifeLost, () =>
            {
                int left = Mathf.CeilToInt(until - Time.unscaledTime);
                if (count != null) count.text = Loc.Get("respawn_in", Mathf.Max(1, left));
                if (Time.unscaledTime >= until) RespawnPlayer();
            });
            UI.Shade(screenRoot, new Color(0.15f, 0.02f, 0.02f, 0.65f));
            UI.Label(screenRoot, Loc.Get("you_died"), 110, UI.Red, UI.C, UI.C, new Vector2(0, 160), new Vector2(1400, 140), TextAnchor.MiddleCenter, true);
            int slots = Mathf.Max(Session.StartLives, Session.Lives + 1);
            for (int i = 0; i < slots; i++)
            {
                var h = UI.Icon(screenRoot, i <= Session.Lives ? "heart" : "heart_empty", UI.C, UI.C, new Vector2((i - (slots - 1) * 0.5f) * 110, 10), 96);
                if (i == Session.Lives) h.gameObject.AddComponent<HeartBreak>();
            }
            UI.Label(screenRoot, Loc.Get("lives_left", Session.Lives), 40, UI.Cream, UI.C, UI.C, new Vector2(0, -110), new Vector2(900, 60));
            count = UI.Label(screenRoot, "", 32, UI.Gold, UI.C, UI.C, new Vector2(0, -180), new Vector2(900, 50));
        }

        // ================= QUA MÀN =================
        void ShowLevelClear(int stars)
        {
            Open(GameState.LevelClear);
            SetState(GameState.LevelClear); Time.timeScale = 0f;
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.55f));
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, Vector2.zero, new Vector2(900, 820)).transform;
            UI.Label(p, Loc.Get("level_clear"), 80, UI.Gold, UI.T, UI.T, new Vector2(0, -24), new Vector2(820, 110), TextAnchor.MiddleCenter, true);
            UI.Label(p, level != null ? level.Data.Title : "", 36, UI.Cream, UI.T, UI.T, new Vector2(0, -130), new Vector2(820, 50), TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 3; i++) { var s = UI.Icon(p, "star", UI.T, UI.T, new Vector2(-120 + i * 120, -200), 100); if (i >= stars) s.color = new Color(0.25f, 0.2f, 0.15f); }
            string[] l = { Loc.Get("enemies_defeated"), Loc.Get("coins"), Loc.Get("time"), Loc.Get("bonus"), Loc.Get("total_score") };
            string[] v = { Session.LevelKills.ToString(), Session.LevelCoins.ToString(), FormatTime(Session.LevelTime), "+100", Session.Score.ToString() };
            var card = UI.Img(p, "UI/panel_parchment", 24, null, "Stats"); card.rectTransform.Place(UI.T, UI.T, new Vector2(0, -330), new Vector2(760, 300));
            for (int i = 0; i < l.Length; i++)
            {
                bool total = i == l.Length - 1;
                UI.Label(card.transform, l[i], total ? 34 : 30, UI.Ink, UI.TL, UI.TL, new Vector2(40, -22 - i * 52), new Vector2(420, 50), TextAnchor.MiddleLeft, false, false);
                UI.Label(card.transform, v[i], total ? 38 : 30, total ? new Color32(150, 40, 30, 255) : (Color32)UI.Ink, UI.TR, UI.TR, new Vector2(-40, -22 - i * 52), new Vector2(260, 50), TextAnchor.MiddleRight, false, false);
            }
            UI.Btn(p, Loc.Get("main_menu"), false, ToMainMenu, UI.B, UI.B, new Vector2(-318, 40), new Vector2(200, 80), 22);
            UI.Btn(p, Loc.Get("shop"), false, () => ShowShop(() => ShowLevelClear(stars)), UI.B, UI.B, new Vector2(-106, 40), new Vector2(200, 80), 24);
            UI.Btn(p, Loc.Get("replay"), false, RestartLevel, UI.B, UI.B, new Vector2(106, 40), new Vector2(200, 80), 24);
            UI.Btn(p, Loc.Get("next_level"), true, NextLevel, UI.B, UI.B, new Vector2(318, 40), new Vector2(200, 80), 22);
        }

        // ================= GAME OVER =================
        void ShowGameOver()
        {
            UnloadLevel();
            Open(GameState.GameOver);
            UI.Background(screenRoot, "bg_gameover");
            UI.Label(screenRoot, Loc.Get("game_over"), 150, UI.Red, UI.C, UI.C, new Vector2(0, 250), new Vector2(1600, 180), TextAnchor.MiddleCenter, true);
            UI.Label(screenRoot, Loc.Get("game_over_sub"), 44, UI.Cream, UI.C, UI.C, new Vector2(0, 130), new Vector2(1400, 60), TextAnchor.MiddleCenter, true);
            var card = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, new Vector2(0, -60), new Vector2(700, 240)).transform;
            UI.Label(card, Loc.Get("score") + ": " + Session.Score + "\n" + Loc.Get("level_reached") + ": " + Session.Level + "\n" + Loc.Get("high_score") + ": " + Session.Profile.highScore, 36, UI.Cream, UI.C, UI.C, Vector2.zero, new Vector2(640, 220));
            for (int i = 0; i < 3; i++) UI.Icon(screenRoot, "heart_empty", UI.C, UI.C, new Vector2(-90 + i * 90, -230), 70);
            UI.Btn(screenRoot, Loc.Get("restart_lv1"), true, () => { Session.NewRun(1); StartLevel(1); }, UI.C, UI.C, new Vector2(-200, -360), new Vector2(360, 90), 26);
            UI.Btn(screenRoot, Loc.Get("main_menu"), false, ShowMainMenu, UI.C, UI.C, new Vector2(200, -360), new Vector2(360, 90), 30);
        }

        // ================= HỘI THOẠI NPC =================
        public void ShowDialogue(string speaker, string sheet, string[] lines)
        {
            if (lines == null || lines.Length == 0) return;
            int idx = 0; float shownAt = Time.unscaledTime; Text body = null;
            Open(GameState.Dialogue, () =>
            {
                string full = lines[idx];
                int n = Mathf.Min(full.Length, (int)((Time.unscaledTime - shownAt) * 55f));
                body.text = full.Substring(0, n);
                var kb = Keyboard.current;
                bool next = (kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) || TouchInput.Tapped;
                if (next && Time.unscaledTime - screenOpenedAt > 0.2f)
                {
                    if (n < full.Length) shownAt = -999f;
                    else if (++idx >= lines.Length) BeginPlay();
                    else { shownAt = Time.unscaledTime; Audio.Play(Sfx.Click); }
                }
            });
            var p = UI.Panel(screenRoot, "panel_parchment", UI.B, UI.B, new Vector2(0, 40), new Vector2(1500, 300)).transform;
            var ring = UI.Img(p, "UI/ring", 0, null, "Portrait"); ring.rectTransform.Place(UI.L, UI.L, new Vector2(40, 0), new Vector2(220, 220));
            var mask = UI.Rect("Mask", ring.transform).Fill(14); mask.gameObject.AddComponent<RectMask2D>();
            UI.SpriteImg(mask, CharacterSprite.Portrait(sheet), UI.C, UI.C, new Vector2(0, -25), new Vector2(620, 620));
            UI.Label(p, speaker, 40, new Color32(150, 40, 30, 255), UI.TL, UI.TL, new Vector2(300, -26), new Vector2(900, 56), TextAnchor.MiddleLeft, true, false);
            body = UI.Label(p, "", 34, UI.Ink, UI.TL, UI.TL, new Vector2(300, -90), new Vector2(1150, 160), TextAnchor.UpperLeft, false, false);
            UI.Label(p, TouchInput.Mobile ? ">>" : "[E]  >>", 28, new Color32(120, 70, 30, 255), UI.BR, UI.BR, new Vector2(-30, 20), new Vector2(200, 40), TextAnchor.MiddleRight, false, false).gameObject.AddComponent<Blink>();
        }
    }

    // Trái tim vừa mất: nảy lên rồi mờ đi
    public class HeartBreak : MonoBehaviour
    {
        float t; Image img;
        void Awake() { img = GetComponent<Image>(); }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float s = t < 0.4f ? 1f + Mathf.Sin(t / 0.4f * Mathf.PI) * 0.5f : 1f;
            transform.localScale = Vector3.one * s;
            if (t > 0.4f && img != null) img.sprite = Res.Sprite("UI/icon_heart_empty", 100f);
        }
    }
}
