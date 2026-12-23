using System;
using UnityEngine;
using UnityEngine.UI;

namespace PirateTreasure
{
    public partial class GameRoot
    {
        class ShopItem
        {
            public string id, icon; public int price, max;
            public Func<Bag, int> get; public Action<Bag> add;
        }

        static readonly ShopItem[] ShopItems =
        {
            new ShopItem { id = "potion", icon = "potion", price = 8,  max = 3, get = b => b.potion, add = b => b.potion++ },
            new ShopItem { id = "sword",  icon = "sword",  price = 15, max = 1, get = b => b.sword,  add = b => b.sword++ },
            new ShopItem { id = "gun",    icon = "pistol", price = 12, max = 1, get = b => b.gun,    add = b => b.gun++ },
            new ShopItem { id = "armor",  icon = "armor",  price = 18, max = 1, get = b => b.armor,  add = b => b.armor++ },
            new ShopItem { id = "boots",  icon = "boots",  price = 10, max = 1, get = b => b.boots,  add = b => b.boots++ },
            new ShopItem { id = "life",   icon = "heart",  price = 25, max = 1, get = b => b.life,   add = b => b.life++ },
        };

        // trả về false nếu không đủ vàng hoặc đã mua đủ
        static bool Buy(ShopItem it)
        {
            var p = Session.Profile;
            if (p.wallet < it.price || it.get(p.bag) >= it.max) return false;
            p.wallet -= it.price; it.add(p.bag); Session.SaveProfile();
            return true;
        }

        // ================= CỬA HÀNG =================
        void ShowShop(Action back)
        {
            bool afterLevel = State == GameState.LevelClear;
            Open(afterLevel ? GameState.LevelClear : GameState.Menu);
            if (afterLevel) Time.timeScale = 0f; else UI.Background(screenRoot, "bg_menu");
            UI.Shade(screenRoot, new Color(0, 0, 0, 0.55f));
            var p = UI.Panel(screenRoot, "panel_wood", UI.C, UI.C, Vector2.zero, new Vector2(1500, 980)).transform;
            UI.Label(p, Loc.Get("shop"), 66, UI.Gold, UI.T, UI.T, new Vector2(0, -18), new Vector2(900, 90), TextAnchor.MiddleCenter, true);
            UI.Label(p, Loc.Get("shop_sub"), 26, UI.Cream, UI.T, UI.T, new Vector2(0, -108), new Vector2(1300, 40));
            var purse = UI.Img(p, "UI/panel_dark", 16, null, "Purse"); purse.rectTransform.Place(UI.TR, UI.TR, new Vector2(-40, -26), new Vector2(230, 72));
            UI.Icon(purse.transform, "coin", UI.L, UI.L, new Vector2(18, 0), 48);
            UI.Label(purse.transform, Session.Profile.wallet.ToString(), 38, UI.Gold, UI.L, UI.L, new Vector2(80, 0), new Vector2(140, 60), TextAnchor.MiddleLeft);

            for (int i = 0; i < ShopItems.Length; i++)
            {
                var it = ShopItems[i]; int have = it.get(Session.Profile.bag); bool full = have >= it.max, rich = Session.Profile.wallet >= it.price;
                var card = UI.Img(p, "UI/panel_parchment", 24, null, "Item_" + it.id); card.rectTransform.Place(UI.T, UI.T, new Vector2(-470 + i % 3 * 470, -164 - i / 3 * 346), new Vector2(446, 330));
                var c = card.transform;
                UI.Icon(c, it.icon, UI.TL, UI.TL, new Vector2(28, -26), 104);
                UI.Label(c, Loc.Get("i_" + it.id), 34, new Color32(150, 40, 30, 255), UI.TL, UI.TL, new Vector2(150, -26), new Vector2(284, 50), TextAnchor.MiddleLeft, false, false);
                UI.Label(c, Loc.Get("owned") + ": " + have + "/" + it.max, 25, UI.Ink, UI.TL, UI.TL, new Vector2(150, -80), new Vector2(284, 40), TextAnchor.MiddleLeft, false, false);
                UI.Label(c, Loc.Get(it.id == "potion" && TouchInput.Mobile ? "d_potion_t" : "d_" + it.id), 26, UI.Ink, UI.T, UI.T, new Vector2(0, -144), new Vector2(400, 70), TextAnchor.MiddleCenter, false, false);
                UI.Icon(c, "coin", UI.BL, UI.BL, new Vector2(34, 34), 50);
                UI.Label(c, it.price.ToString(), 38, rich ? UI.Ink : (Color)new Color32(183, 28, 28, 255), UI.BL, UI.BL, new Vector2(92, 30), new Vector2(90, 58), TextAnchor.MiddleLeft, false, false);
                var b = UI.Btn(c, Loc.Get(full ? "full" : "buy"), !full && rich, () => { if (Buy(it)) { Audio.Play(Sfx.Reward); ShowShop(back); } else Audio.Play(Sfx.Locked); }, UI.BR, UI.BR, new Vector2(-28, 24), new Vector2(210, 70), 28);
                b.interactable = !full && rich;
            }
            UI.Btn(p, Loc.Get("back"), true, back, UI.B, UI.B, new Vector2(0, 26), new Vector2(340, 80), 32);
        }
    }
}
