using System;
using UnityEngine;

namespace PirateTreasure
{
    // Cấu trúc file Resources/PT/Levels/levelN.json. Tọa độ tính theo ô, gốc ở góc TRÊN-TRÁI của map.
    [Serializable] public class P2 { public float x, y; }
    [Serializable] public class EnemySpawn { public string type; public float x, y; public string group; }
    [Serializable] public class GroupDef { public string id; public bool ambush; public float tx, ty, tw, th; public string reward; public float rx, ry; }
    [Serializable] public class PickupDef { public string type; public float x, y; }
    [Serializable] public class RectDef { public float x, y, w, h; }
    [Serializable] public class NpcDef { public float x, y; public string name; public string[] lines_en; public string[] lines_vi; }
    [Serializable] public class FxDef { public string type; public float x, y, r, g, b; }
    // cây có tán che: x,y = góc trên-trái (ô), foot = hàng gốc cây (ô), ax,ay = vị trí trong ảnh levelN_trees.png (px, gốc dưới-trái),
    // hide = đi xuyên qua và ẩn thân được trong tán lá
    [Serializable] public class TreeDef { public float x, y, w, h, foot; public int ax, ay; public bool hide; }
    [Serializable] public class GateDef { public float x, y, w, h; public int needMap; public string needKey; public string art; public string mapType; }

    [Serializable]
    public class LevelData
    {
        public int id; public string key, title_en, title_vi, theme;
        public int width = 80, height = 40;
        public string[] quests_en, quests_vi, intro_en, intro_vi;
        public P2 start;
        public P2[] checkpoints;
        public EnemySpawn[] enemies;
        public GroupDef[] groups;
        public PickupDef[] pickups;
        public RectDef[] spikes;
        public bool hasNpc; public NpcDef npc;
        public bool hasGate; public GateDef gate;
        public bool hasChest; public P2 chest;
        public bool hasShip; public RectDef ship;
        public TreeDef[] trees;
        public FxDef[] fx;   // hiệu ứng động trên map: lửa, đuốc, pha lê, nước lấp lánh, tàn lửa

        public string Title => Loc.Pick(title_en, title_vi);

        // đổi tọa độ ô (gốc trên-trái) sang tọa độ thế giới Unity (gốc dưới-trái)
        public Vector2 W(float x, float y) => new Vector2(x, height - y);

        public static LevelData Load(int level)
        {
            var t = Res.Text("Levels/level" + level);
            if (t == null) return null;
            var d = JsonUtility.FromJson<LevelData>(t.text);
            d.checkpoints = d.checkpoints ?? new P2[0];
            d.enemies = d.enemies ?? new EnemySpawn[0];
            d.groups = d.groups ?? new GroupDef[0];
            d.pickups = d.pickups ?? new PickupDef[0];
            d.spikes = d.spikes ?? new RectDef[0];
            d.trees = d.trees ?? new TreeDef[0];
            d.fx = d.fx ?? new FxDef[0];
            return d;
        }
    }
}
