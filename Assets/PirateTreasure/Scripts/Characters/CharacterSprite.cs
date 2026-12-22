using System;
using System.Collections.Generic;
using UnityEngine;

namespace PirateTreasure
{
    public enum Anim { Walk = 0, Slash = 4, Shoot = 8, Hurt = 12 }

    // Chạy animation từ sprite sheet nhân vật (ô 128x128, 13 cột x 13 hàng):
    // hàng 0-3 đi bộ (9 khung), 4-7 chém (6), 8-11 bắn (13), 12 gục ngã (6). Hướng: lên, trái, xuống, phải.
    public class CharacterSprite : MonoBehaviour
    {
        const int Cell = 128, Cols = 13;
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        static readonly int[] FrameCount = { 9, 9, 9, 9, 6, 6, 6, 6, 13, 13, 13, 13, 6 };

        public SpriteRenderer Renderer { get; private set; }
        public int Dir { get; private set; } = 2;     // 0 lên, 1 trái, 2 xuống, 3 phải
        public Anim Current { get; private set; } = Anim.Walk;
        public bool Busy => oneShot;

        Sprite[] frames;
        float t, fps = 10f;
        bool moving, oneShot, holdLast;
        Action onDone;
        SpriteRenderer shadow;

        public static Sprite[] Frames(string sheet)
        {
            if (cache.TryGetValue(sheet, out var f) && f != null && f.Length > 0 && f[0] != null) return f;
            var tex = Res.Tex("Characters/" + sheet);
            f = new Sprite[Cols * Cols];
            if (tex != null)
            {
                for (int r = 0; r < Cols; r++)
                    for (int c = 0; c < Cols; c++)
                    {
                        // hàng r tính từ trên xuống, còn tọa độ texture tính từ dưới lên
                        var rect = new Rect(c * Cell, tex.height - (r + 1) * Cell, Cell, Cell);
                        if (rect.y < 0) continue;
                        f[r * Cols + c] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.27f), Res.PPU, 0, SpriteMeshType.FullRect);
                    }
            }
            cache[sheet] = f;
            return f;
        }

        public static Sprite Portrait(string sheet) => Frames(sheet)[2 * Cols];   // khung đứng quay mặt xuống

        public void Init(string sheet, float scale = 1f)
        {
            frames = Frames(sheet);
            Renderer = gameObject.AddComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * scale;
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(transform, false);
            sh.transform.localPosition = new Vector3(0, 0.02f, 0);
            shadow = sh.AddComponent<SpriteRenderer>();
            shadow.sprite = Res.Sprite("Objects/shadow");
            Show(0);
        }

        public void SetDirection(Vector2 v)
        {
            if (v.sqrMagnitude < 0.0001f) return;
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y) * 1.05f) Dir = v.x < 0 ? 1 : 3;
            else Dir = v.y > 0 ? 0 : 2;
        }

        public static Vector2 DirVector(int d)
        {
            switch (d) { case 0: return Vector2.up; case 1: return Vector2.left; case 3: return Vector2.right; default: return Vector2.down; }
        }

        public void SetMoving(bool m, float speedFactor = 1f)
        {
            moving = m;
            if (!oneShot) fps = 9f * speedFactor;
        }

        // Chạy một lần (chém, bắn, gục ngã). Trả về thời lượng (giây).
        public float PlayOnce(Anim a, float framesPerSecond, Action done = null, bool hold = false)
        {
            Current = a; oneShot = true; holdLast = hold; fps = framesPerSecond; t = 0; onDone = done;
            int n = Count(a);
            return n / framesPerSecond;
        }

        public void Stop() { oneShot = false; holdLast = false; Current = Anim.Walk; t = 0; onDone = null; }

        int Row(Anim a) => a == Anim.Hurt ? 12 : (int)a + Dir;
        int Count(Anim a) => FrameCount[Row(a)];

        void Show(int col)
        {
            if (frames == null || Renderer == null) return;
            int idx = Row(Current) * Cols + col;
            if (idx >= 0 && idx < frames.Length && frames[idx] != null) Renderer.sprite = frames[idx];
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (oneShot)
            {
                t += dt;
                int n = Count(Current);
                int col = Mathf.FloorToInt(t * fps);
                if (col >= n)
                {
                    if (holdLast) { Show(n - 1); }
                    else
                    {
                        oneShot = false; Current = Anim.Walk; t = 0;
                        var cb = onDone; onDone = null; cb?.Invoke();
                        Show(0);
                    }
                }
                else Show(col);
            }
            else
            {
                Current = Anim.Walk;
                if (moving) { t += dt; int col = 1 + Mathf.FloorToInt(t * fps) % 8; Show(col); }
                else { t = 0; Show(0); }
            }
            // nhân vật ở thấp hơn (gần camera) được vẽ đè lên nhân vật ở cao hơn
            int order = 2000 - Mathf.RoundToInt(transform.position.y * 20f);
            if (Renderer != null) Renderer.sortingOrder = order;
            if (shadow != null) shadow.sortingOrder = order - 1;
        }
    }
}
