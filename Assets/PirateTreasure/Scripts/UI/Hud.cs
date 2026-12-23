using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PirateTreasure
{
    // Giao diện khi đang chơi: máu + thể lực + tim (trái trên), điểm/xu/vật phẩm nhiệm vụ (phải trên), danh sách nhiệm vụ,
    // ô vũ khí (trái dưới), bản đồ nhỏ (phải dưới), thanh máu Boss, gợi ý [E], thông báo.
    public class Hud
    {
        readonly RectTransform root; readonly LevelRuntime lv;
        RectTransform hpFill, hpTrail; Text hpText; Image[] hearts;
        class Counter { public Image icon; public Text text; public string type; public float pulse = -9; public string last; }
        readonly List<Counter> counters = new List<Counter>();
        Text questText, ammoText, potionText; GameObject potionSlot; Image swordCd, gunCd, staminaFill;
        RectTransform miniMap, playerDot; readonly List<RectTransform> enemyDots = new List<RectTransform>(); RectTransform gateDot;
        RectTransform bossBar; RectTransform bossFill; Text bossName;
        Text prompt; Text toast; float toastUntil;
        float shownHp = 1, trailHp = 1;

        public Hud(RectTransform parent, LevelRuntime level)
        {
            lv = level;
            root = UI.Rect("HUD_" + level.Data.id, parent).Fill();
            if (TouchInput.Mobile) TouchInput.BuildStick(root);   // nằm dưới cùng để không che nút khác
            BuildTopLeft(); BuildTopRight(); BuildWeapons(); BuildMiniMap(); BuildBossBar();
            prompt = UI.Label(root, "", 28, UI.Gold, UI.BL, UI.B, Vector2.zero, new Vector2(420, 44));
            toast = UI.Label(root, "", 34, UI.Cream, UI.B, UI.B, new Vector2(0, 170), new Vector2(1300, 60));
            // nút tạm dừng
            UI.Btn(root, "II", false, () => { if (GameRoot.Instance.Playing) GameRoot.Instance.ShowPause(); }, UI.T, UI.T, new Vector2(0, -20), new Vector2(76, 64), 30);
        }

        public void Destroy() { if (root != null) Object.Destroy(root.gameObject); }

        void BuildTopLeft()
        {
            var ring = UI.Img(root, "UI/ring", 0, null, "Avatar"); ring.rectTransform.Place(UI.TL, UI.TL, new Vector2(24, -20), new Vector2(130, 130));
            var mask = UI.Rect("Mask", ring.transform).Fill(10); mask.gameObject.AddComponent<RectMask2D>();
            UI.SpriteImg(mask, CharacterSprite.Portrait(Session.Character.id), UI.C, UI.C, new Vector2(0, -15), new Vector2(370, 370));
            var frame = UI.Img(root, "UI/bar_frame", 10, null, "HP"); frame.rectTransform.Place(UI.TL, UI.TL, new Vector2(168, -38), new Vector2(420, 44));
            var back = UI.Img(frame.transform, null, 0, new Color(0.12f, 0.06f, 0.04f), "Back"); back.rectTransform.Fill(7);
            hpTrail = UI.Img(back.transform, null, 0, new Color(1f, 0.85f, 0.4f), "Trail").rectTransform; hpTrail.Fill();
            var f = UI.Img(back.transform, null, 0, UI.Green, "Fill"); hpFill = f.rectTransform; hpFill.Fill();
            hpText = UI.Label(frame.transform, "", 24, Color.white, UI.C, UI.C, Vector2.zero, new Vector2(400, 40));
            // thanh thể lực mỏng ngay dưới thanh máu
            var sta = UI.Img(root, null, 0, new Color(0.12f, 0.06f, 0.04f), "Stamina"); sta.rectTransform.Place(UI.TL, UI.TL, new Vector2(172, -86), new Vector2(412, 18));
            var staIn = UI.Rect("In", sta.transform).Fill(3);
            staminaFill = UI.Img(staIn, null, 0, UI.Gold, "Fill"); staminaFill.rectTransform.Fill();
            hearts = new Image[Mathf.Max(Session.StartLives, Session.Lives)];
            for (int i = 0; i < hearts.Length; i++) hearts[i] = UI.Icon(root, "heart", UI.TL, UI.TL, new Vector2(170 + i * 54, -108), 48);
            UI.Label(root, Session.Character.name, 24, UI.Cream, UI.TL, UI.TL, new Vector2(178 + hearts.Length * 54, -110), new Vector2(260, 44), TextAnchor.MiddleLeft);
        }

        void BuildTopRight()
        {
            var bar = UI.Img(root, "UI/panel_dark", 16, null, "Resources"); bar.rectTransform.Place(UI.TR, UI.TR, new Vector2(-24, -20), new Vector2(620, 76));
            var list = new List<(string icon, string type)> { ("star", "Score"), ("coin", "Coin") };
            if (lv.Data.hasGate)
            {
                var g = lv.Data.gate;
                if (g.needMap > 0) list.Add((g.mapType == "TreasureMap" ? "treasuremap" : "mappiece", g.mapType));
                if (!string.IsNullOrEmpty(g.needKey)) list.Add((g.needKey == "GoldenKey" ? "goldkey" : "key", g.needKey));
            }
            if (lv.Data.hasChest) { list.Add(("skull", "Boss")); list.Add(("chest", "Treasure")); }
            float x = 20, w = 580f / list.Count;
            foreach (var it in list)
            {
                string icon = it.icon, type = it.type;
                var c = new Counter { type = type };
                c.icon = UI.Icon(bar.transform, icon, UI.L, UI.L, new Vector2(x, 0), 50);
                c.text = UI.Label(bar.transform, "", 30, Color.white, UI.L, UI.L, new Vector2(x + 58, 0), new Vector2(w - 60, 50), TextAnchor.MiddleLeft);
                counters.Add(c); x += w;
            }
            var q = UI.Img(root, "UI/panel_parchment", 24, null, "Quests"); q.rectTransform.Place(UI.TR, UI.TR, new Vector2(-24, -104), new Vector2(460, 190));
            UI.Label(q.transform, Loc.Get("objectives"), 26, UI.Ink, UI.TL, UI.TL, new Vector2(20, -12), new Vector2(420, 34), TextAnchor.MiddleLeft, true, false);
            questText = UI.Label(q.transform, "", 23, UI.Ink, UI.TL, UI.TL, new Vector2(20, -48), new Vector2(430, 140), TextAnchor.UpperLeft, false, false);
        }

        void BuildWeapons()
        {
            if (TouchInput.Mobile) { TouchInput.BuildButtons(root, out swordCd, out gunCd); AmmoLabels(TouchInput.Potion.transform); return; }
            for (int i = 0; i < 2; i++)
            {
                var s = UI.Img(root, "UI/slot", 12, null, "Weapon"); s.rectTransform.Place(UI.BL, UI.BL, new Vector2(24 + i * 120, 24), new Vector2(104, 104));
                UI.Icon(s.transform, i == 0 ? "sword" : "pistol", UI.C, UI.C, new Vector2(0, 8), 64);
                var cd = UI.Img(s.transform, null, 0, new Color(0, 0, 0, 0.6f), "Cooldown"); cd.rectTransform.Fill(6); cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Vertical; cd.fillOrigin = 1;
                UI.Label(s.transform, i == 0 ? "Z / LMB" : "C / RMB", 17, UI.Gold, UI.B, UI.B, new Vector2(0, 4), new Vector2(104, 24));
                if (i == 0) swordCd = cd; else gunCd = cd;
            }
            var b = UI.Img(root, "UI/slot", 12, null, "PotionSlot"); b.rectTransform.Place(UI.BL, UI.BL, new Vector2(264, 24), new Vector2(104, 104));
            UI.Icon(b.transform, "potion", UI.C, UI.C, new Vector2(0, 8), 60); UI.Label(b.transform, "Q", 17, UI.Gold, UI.B, UI.B, new Vector2(0, 4), new Vector2(104, 24));
            AmmoLabels(b.transform);
        }

        // số đạn trên ô súng, số thuốc mua ở cửa hàng
        void AmmoLabels(Transform potion)
        {
            ammoText = UI.Label(gunCd.transform.parent, "", 24, UI.Cream, UI.TR, UI.TR, new Vector2(-6, -4), new Vector2(90, 30), TextAnchor.UpperRight);
            potionText = UI.Label(potion, "", 26, UI.Cream, UI.TR, UI.TR, new Vector2(-8, -4), new Vector2(60, 32), TextAnchor.UpperRight); potionSlot = potion.gameObject;
        }


        void BuildMiniMap()
        {
            var frame = UI.Img(root, "UI/panel_dark", 16, null, "MiniMap"); frame.rectTransform.Place(UI.BR, UI.BR, new Vector2(-24, 24), new Vector2(348, 186));
            if (TouchInput.Mobile) frame.rectTransform.Place(UI.TL, UI.TL, new Vector2(24, -166), new Vector2(300, 162));   // góc phải dưới dành cho nút bấm
            // bấm vào bản đồ nhỏ để mở bản đồ lớn
            frame.raycastTarget = true;
            var open = frame.gameObject.AddComponent<Button>(); open.targetGraphic = frame; open.navigation = new Navigation { mode = Navigation.Mode.None };
            open.onClick.AddListener(() => { if (GameRoot.Instance.Playing) GameRoot.Instance.ShowBigMap(); });
            frame.gameObject.AddComponent<ButtonFx>();
            var raw = UI.Rect("Map", frame.transform).Fill(12).gameObject.AddComponent<RawImage>();
            raw.texture = lv.MapTexture; raw.raycastTarget = false;
            miniMap = raw.rectTransform;
            if (lv.Data.hasGate) { var g = UI.Icon(miniMap, "flag", UI.BL, UI.C, Vector2.zero, 22); gateDot = g.rectTransform; }
            var p = UI.Img(miniMap, null, 0, UI.Gold, "Player"); playerDot = p.rectTransform; playerDot.Place(UI.BL, UI.C, Vector2.zero, new Vector2(12, 12));
            if (!TouchInput.Mobile) UI.Label(frame.transform, Loc.Get("open_map"), 18, UI.Gold, UI.T, UI.B, new Vector2(0, 2), new Vector2(348, 26));
        }

        void BuildBossBar()
        {
            var frame = UI.Img(root, "UI/bar_frame", 10, null, "BossBar"); bossBar = frame.rectTransform; bossBar.Place(UI.T, UI.T, new Vector2(0, -150), new Vector2(820, 46));
            var back = UI.Img(frame.transform, null, 0, new Color(0.15f, 0.05f, 0.05f), "Back"); back.rectTransform.Fill(7);
            bossFill = UI.Img(back.transform, null, 0, UI.Red, "Fill").rectTransform; bossFill.Fill();
            var mark = UI.Img(back.transform, null, 0, new Color(1, 1, 1, 0.8f), "Half"); mark.rectTransform.anchorMin = new Vector2(0.5f, 0); mark.rectTransform.anchorMax = new Vector2(0.5f, 1); mark.rectTransform.sizeDelta = new Vector2(4, 0);
            UI.Icon(frame.transform, "skull", UI.L, UI.C, new Vector2(-6, 0), 64); UI.Icon(frame.transform, "skull", UI.R, UI.C, new Vector2(6, 0), 64);
            bossName = UI.Label(frame.transform, "", 34, UI.Gold, UI.T, UI.B, new Vector2(0, 4), new Vector2(900, 50), TextAnchor.MiddleCenter, true);
            bossBar.gameObject.SetActive(false);
        }

        public void Toast(string msg) { toast.text = msg; toastUntil = Time.unscaledTime + 2.6f; }

        public void Pulse(string type)
        {
            foreach (var c in counters) if (c.type == type || (type == "Coin" && c.type == "Score")) c.pulse = Time.unscaledTime;
        }

        static void Width(RectTransform rt, float k) { rt.anchorMax = new Vector2(Mathf.Clamp01(k), 1); rt.offsetMax = Vector2.zero; }

        string Value(string type)
        {
            switch (type)
            {
                case "Score": return Session.Score.ToString();
                case "Coin": return Session.Coins.ToString();
                case "MapPiece": return lv.MapPieces + "/" + lv.Data.gate.needMap;
                case "TreasureMap": return lv.TreasureMaps + "/" + lv.Data.gate.needMap;
                case "Key": case "GoldenKey": return (lv.Keys.Contains(type) ? 1 : 0) + "/1";
                case "Boss": return (lv.BossDefeated ? 1 : 0) + "/1";
                case "Treasure": return (lv.HasTreasure ? 1 : 0) + "/1";
            }
            return "";
        }

        bool Done(string type)
        {
            switch (type)
            {
                case "MapPiece": case "TreasureMap": return lv.MapCount(type) >= lv.Data.gate.needMap;
                case "Key": case "GoldenKey": return lv.Keys.Contains(type);
                case "Boss": return lv.BossDefeated;
                case "Treasure": return lv.HasTreasure;
            }
            return false;
        }

        string Quests()
        {
            var d = lv.Data; var names = Loc.Vi ? d.quests_vi : d.quests_en;
            var done = new List<bool>();
            switch (d.id)
            {
                case 1: done.Add(lv.TalkedToNpc); done.Add(lv.MapPieces >= 3); done.Add(lv.Keys.Contains("Key")); done.Add(false); break;
                case 2: done.Add(lv.TreasureMaps >= 1); done.Add(lv.Keys.Contains("Key")); done.Add(false); break;
                case 3: done.Add(lv.CommanderDefeated); done.Add(lv.Keys.Contains("GoldenKey")); done.Add(false); break;
                default: done.Add(lv.BossDefeated); done.Add(lv.HasTreasure); break;
            }
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < names.Length; i++)
            {
                bool ok = i < done.Count && done[i];
                string extra = (d.id == 1 && i == 1) ? " (" + lv.MapPieces + "/3)" : "";
                sb.Append(ok ? "<color=#2e7d32>[x] " : "<color=#5a3a1a>[  ] ").Append(names[i]).Append(extra).Append("</color>\n");
            }
            return sb.ToString();
        }

        public void Update(Camera cam, RectTransform canvas, bool playing)
        {
            var p = lv.Player; if (p == null) return;
            root.gameObject.SetActive(true);
            TouchInput.FitSafeArea(root); TouchInput.ShowUse(playing && p.Focus != null);
            // máu
            float k = p.Health.Hp / (float)p.Health.Max;
            shownHp = Mathf.Lerp(shownHp, k, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            trailHp = trailHp > shownHp ? Mathf.MoveTowards(trailHp, shownHp, Time.unscaledDeltaTime * 0.6f) : shownHp;
            Width(hpFill, shownHp); Width(hpTrail, trailHp);
            hpFill.GetComponent<Image>().color = Color.Lerp(UI.Red, UI.Green, Mathf.InverseLerp(0.2f, 0.6f, shownHp));
            hpText.text = "HP  " + p.Health.Hp + " / " + p.Health.Max;
            for (int i = 0; i < hearts.Length; i++) hearts[i].sprite = Res.Sprite(i < Session.Lives ? "UI/icon_heart" : "UI/icon_heart_empty", 100f);
            // bộ đếm
            foreach (var c in counters)
            {
                string v = Value(c.type);
                if (c.last != null && c.last != v && c.type != "Score") c.pulse = Time.unscaledTime;
                c.last = v; c.text.text = v;
                c.text.color = Done(c.type) ? UI.Gold : Color.white;
                float t = (Time.unscaledTime - c.pulse) / 0.35f;
                c.icon.rectTransform.localScale = Vector3.one * (t >= 0 && t < 1 ? 1 + 0.45f * Mathf.Sin(t * Mathf.PI) : 1);
            }
            questText.text = Quests();
            swordCd.fillAmount = 1f - p.SwordReady01; ammoText.text = p.Reloading ? Loc.Get("reloading") : p.Ammo + "/" + PlayerController.Magazine; ammoText.color = p.Reloading ? UI.Gold : p.Ammo <= 1 ? UI.Red : UI.Cream;
            int potions = Session.Profile.bag.potion; potionText.text = "x" + potions; potionSlot.SetActive(potions > 0);
            gunCd.fillAmount = p.Reloading ? 1f - p.Reload01 : p.EnemyInGunRange ? 1f - p.GunReady01 : 1f;   // ô súng tối đi khi chưa có kẻ thù trong tầm
            swordCd.transform.parent.GetComponent<Image>().color = p.CounterReady ? UI.Gold : Color.white;   // ô kiếm vàng = được phản công
            Width(staminaFill.rectTransform, p.Stamina01); staminaFill.color = p.Tired ? UI.Red : UI.Gold; TouchInput.ShowStamina(p.CanPush, p.CanRun);
            // bản đồ nhỏ
            Vector2 size = miniMap.rect.size;
            playerDot.anchoredPosition = new Vector2(p.transform.position.x / lv.Size.x * size.x, p.transform.position.y / lv.Size.y * size.y);
            if (gateDot != null) { var g = lv.Data.W(lv.Data.gate.x, lv.Data.gate.y); gateDot.anchoredPosition = new Vector2(g.x / lv.Size.x * size.x, g.y / lv.Size.y * size.y); }
            int n = 0;
            foreach (var e in Enemy.Alive)
            {
                if (e == null || e.Health.Dead) continue;
                if (n >= enemyDots.Count) { var dot = UI.Img(miniMap, null, 0, UI.Red, "Enemy"); dot.rectTransform.Place(UI.BL, UI.C, Vector2.zero, new Vector2(8, 8)); enemyDots.Add(dot.rectTransform); }
                enemyDots[n].gameObject.SetActive(true);
                enemyDots[n].anchoredPosition = new Vector2(e.transform.position.x / lv.Size.x * size.x, e.transform.position.y / lv.Size.y * size.y);
                n++;
            }
            for (int i = n; i < enemyDots.Count; i++) enemyDots[i].gameObject.SetActive(false);
            playerDot.SetAsLastSibling();
            // Boss
            var boss = lv.ActiveBoss();
            bossBar.gameObject.SetActive(boss != null);
            if (boss != null)
            {
                bossName.text = boss.Def.type == "captain" ? Loc.Pick("CAPTAIN REDBEARD", "THUYỀN TRƯỞNG RÂU ĐỎ") : Loc.Pick("FORT COMMANDER", "CHỈ HUY PHÁO ĐÀI");
                Width(bossFill, boss.Health.Hp / (float)boss.Health.Max);
                bossFill.GetComponent<Image>().color = boss.Phase2 ? new Color(1f, 0.45f, 0.15f) : UI.Red;
            }
            // gợi ý [E]
            var f = playing ? p.Focus : null;
            prompt.gameObject.SetActive(f != null);
            if (f != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(f.PromptPos);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out var local);
                prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                prompt.rectTransform.anchoredPosition = local; prompt.text = TouchInput.Mobile ? f.Prompt.Replace("[E] ", "") : f.Prompt;
            }
            toast.gameObject.SetActive(Time.unscaledTime < toastUntil);
        }
    }
}
