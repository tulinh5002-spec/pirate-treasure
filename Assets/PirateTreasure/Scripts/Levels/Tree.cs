using UnityEngine;

namespace PirateTreasure
{
    // Cây vẽ đè lên nhân vật khi nhân vật đứng phía sau gốc. Vào trong tán lá thì tán mờ bớt để vẫn thấy mình,
    // còn kẻ thù thì không nhìn thấy (xem PlayerController.Hidden).
    public class Tree : MonoBehaviour
    {
        const float FadedAlpha = 0.6f, CanopyHeight = 2.5f;
        SpriteRenderer sr; bool hide; float footY; Vector2 center, radius;

        public static Tree Spawn(LevelRuntime lv, TreeDef d)
        {
            var go = new GameObject("Tree"); go.transform.SetParent(lv.transform, false);
            go.transform.position = lv.Data.W(d.x, d.y + d.h);   // góc dưới-trái
            var t = go.AddComponent<Tree>(); t.Init(lv, d);
            return t;
        }

        void Init(LevelRuntime lv, TreeDef d)
        {
            hide = d.hide;
            footY = lv.Data.height - d.foot + 0.12f;
            center = lv.Data.W(d.x + d.w * 0.5f, d.y + CanopyHeight * 0.5f);
            radius = new Vector2(d.w * 0.47f, CanopyHeight * 0.5f);
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Res.SpritePart("Levels/level" + lv.Data.id + "_trees", new Rect(d.ax, d.ay, d.w * Res.PPU, d.h * Res.PPU));
            sr.sortingOrder = 2000 - Mathf.RoundToInt(footY * 20f);
        }

        public bool Covers(Vector2 feet)
        {
            if (!hide || feet.y <= footY) return false;
            Vector2 p = feet + Vector2.up * 0.75f - center;   // giữa thân người
            return p.x * p.x / (radius.x * radius.x) + p.y * p.y / (radius.y * radius.y) < 1f;
        }

        void Update()
        {
            var lv = LevelRuntime.Current;
            bool inside = lv != null && lv.Player != null && Covers(lv.Player.transform.position);
            var c = sr.color; c.a = Mathf.MoveTowards(c.a, inside ? FadedAlpha : 1f, Time.deltaTime * 3f); sr.color = c;
        }
    }
}
