using System;
using UnityEngine;
using UnityEngine.UI;

namespace PirateTreasure
{
    public partial class GameRoot
    {
        // ================= LỊCH SỬ CHƠI =================
        void ShowHistory(int page = 0)
        {
            const int PerPage = 8;
            var list = Session.Profile.history;
            int pages = Mathf.Max(1, (list.Count + PerPage - 1) / PerPage); page = Mathf.Clamp(page, 0, pages - 1);
            Open(GameState.Menu);
            UI.Background(screenRoot, "bg_menu");
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.5f));
            var p = UI.Panel(screenRoot, "panel_parchment", UI.C, UI.C, Vector2.zero, new Vector2(1660, 980)).transform;
            UI.Label(p, Loc.Get("history"), 60, UI.Ink, UI.T, UI.T, new Vector2(0, -22), new Vector2(1000, 80), TextAnchor.MiddleCenter, true, false);

            // tổng kết
            int wins = 0; float total = 0;
            foreach (var r in list) { if (r.result == "win") wins++; total += r.seconds; }
            string[] sum = { Loc.Get("h_plays") + ": " + list.Count, Loc.Get("h_wins") + ": " + wins, Loc.Get("h_total_time") + ": " + FormatTime(total), Loc.Get("best") + ": " + Session.Profile.highScore };
            for (int i = 0; i < sum.Length; i++)
            {
                var box = UI.Img(p, "UI/panel_wood", 24, null, "Summary"); box.rectTransform.Place(UI.T, UI.T, new Vector2(-585 + i * 390, -112), new Vector2(370, 76));
                UI.Label(box.transform, sum[i], 27, UI.Cream, UI.C, UI.C, Vector2.zero, new Vector2(350, 60));
            }

            // bảng
            string[] head = { Loc.Get("h_date"), Loc.Get("h_level"), Loc.Get("h_captain"), Loc.Get("h_result"), Loc.Get("score"), Loc.Get("coins"), Loc.Get("h_kills"), Loc.Get("time") };
            float[] x = { 50, 330, 690, 930, 1130, 1260, 1360, 1480 }, w = { 270, 350, 230, 190, 120, 90, 110, 130 };
            for (int i = 0; i < head.Length; i++) Cell(p, head[i], x[i], -212, w[i], new Color32(150, 40, 30, 255), 27);
            var line = UI.Img(p, null, 0, new Color32(120, 80, 40, 160), "Line"); line.rectTransform.Place(UI.TL, UI.TL, new Vector2(44, -258), new Vector2(1572, 3));
            if (list.Count == 0) UI.Label(p, Loc.Get("history_empty"), 32, UI.Ink, UI.C, UI.C, Vector2.zero, new Vector2(1300, 80), TextAnchor.MiddleCenter, false, false);
            for (int i = 0; i < PerPage && page * PerPage + i < list.Count; i++)
            {
                var r = list[page * PerPage + i]; float y = -270 - i * 70;
                if (i % 2 == 1) { var bg = UI.Img(p, null, 0, new Color32(120, 80, 40, 28), "Row"); bg.rectTransform.Place(UI.TL, UI.TL, new Vector2(44, y + 4), new Vector2(1572, 68)); }
                Cell(p, r.date, x[0], y, w[0], UI.Ink);
                Cell(p, r.level + ". " + LevelTitle(r.level), x[1], y, w[1], UI.Ink);
                Cell(p, Session.Characters[Mathf.Clamp(r.character, 0, Session.Characters.Length - 1)].name, x[2], y, w[2], UI.Ink);
                Color c = r.result == "win" ? new Color32(46, 125, 50, 255) : r.result == "lose" ? new Color32(183, 28, 28, 255) : new Color32(110, 95, 75, 255);
                Cell(p, Loc.Get("r_" + r.result), x[3], y, 90, c);
                for (int s = 0; s < r.stars; s++) UI.Icon(p, "star", UI.TL, UI.TL, new Vector2(x[3] + 88 + s * 30, y - 17), 30);
                Cell(p, r.score.ToString(), x[4], y, w[4], UI.Ink); Cell(p, r.coins.ToString(), x[5], y, w[5], UI.Ink);
                Cell(p, r.kills.ToString(), x[6], y, w[6], UI.Ink); Cell(p, FormatTime(r.seconds), x[7], y, w[7], UI.Ink);
            }

            if (pages > 1)
            {
                UI.Btn(p, "<", false, () => ShowHistory(page - 1), UI.B, UI.B, new Vector2(-130, 28), new Vector2(90, 74), 40).interactable = page > 0;
                UI.Label(p, (page + 1) + " / " + pages, 30, UI.Ink, UI.B, UI.B, new Vector2(0, 40), new Vector2(150, 50), TextAnchor.MiddleCenter, false, false);
                UI.Btn(p, ">", false, () => ShowHistory(page + 1), UI.B, UI.B, new Vector2(130, 28), new Vector2(90, 74), 40).interactable = page < pages - 1;
            }
            UI.Btn(p, Loc.Get("back"), true, ShowMainMenu, UI.BR, UI.BR, new Vector2(-50, 28), new Vector2(300, 74));
            if (list.Count > 0) UI.Btn(p, Loc.Get("history_clear"), false, () =>
            {
                Confirm(Loc.Get("history_confirm"), () => { Session.Profile.history.Clear(); Session.SaveProfile(); ShowHistory(); }, () => ShowHistory(page));
                UI.Background(screenRoot, "bg_menu").transform.SetAsFirstSibling();
            }, UI.BL, UI.BL, new Vector2(50, 28), new Vector2(330, 74), 26);
        }

        static void Cell(Transform p, string text, float x, float y, float w, Color c, int size = 25)
        {
            UI.Label(p, text, size, c, UI.TL, UI.TL, new Vector2(x, y), new Vector2(w, 64), TextAnchor.MiddleLeft, false, false);
        }

        static string LevelTitle(int lv) { var d = LevelData.Load(lv); return d != null ? d.Title : ""; }
    }
}
