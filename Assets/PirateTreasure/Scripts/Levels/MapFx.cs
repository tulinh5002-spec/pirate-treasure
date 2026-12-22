using UnityEngine;

namespace PirateTreasure
{
    // Hiệu ứng động đặt lên ảnh map tĩnh để map "sống": lửa trại, quầng sáng đuốc/pha lê, nước lấp lánh, tàn lửa dung nham
    public class MapFx : MonoBehaviour
    {
        static Sprite[] fire; static Sprite glow, sparkle, ember;
        string type; SpriteRenderer sr, halo; float phase, speed; Color baseCol; Vector3 basePos;

        public static void Spawn(FxDef f, Vector2 pos, Transform parent)
        {
            if (f == null || string.IsNullOrEmpty(f.type)) return;
            var go = new GameObject("Fx_" + f.type); go.transform.SetParent(parent, false); go.transform.position = pos;
            var fx = go.AddComponent<MapFx>(); fx.Init(f);
        }

        static void LoadSprites()
        {
            if (glow != null) return;
            glow = Res.Sprite("Objects/fx_glow");
            sparkle = Res.Sprite("Objects/fx_sparkle");
            ember = Res.Sprite("Objects/fx_ember");
            var t = Res.Tex("Objects/fx_fire");
            fire = new Sprite[4];
            for (int i = 0; i < 4; i++)
                fire[i] = t != null ? Sprite.Create(t, new Rect(i * 32, 0, 32, 32), new Vector2(0.5f, 0.15f), Res.PPU) : Res.WhiteSprite();
        }

        SpriteRenderer Halo(Color c, float size, int order)
        {
            var h = new GameObject("Glow").AddComponent<SpriteRenderer>();
            h.transform.SetParent(transform, false);
            h.sprite = glow; h.color = c; h.sortingOrder = order;
            h.transform.localScale = Vector3.one * size;
            return h;
        }

        void Init(FxDef f)
        {
            LoadSprites();
            type = f.type; phase = Random.value * 10f; speed = Random.Range(0.8f, 1.3f); basePos = transform.position;
            switch (type)
            {
                case "fire":
                    sr = gameObject.AddComponent<SpriteRenderer>(); sr.sprite = fire[0];
                    sr.sortingOrder = 2000 - Mathf.RoundToInt((transform.position.y - 0.35f) * 20f) + 1;
                    halo = Halo(new Color(1f, 0.6f, 0.25f, 0.35f), 4.5f, -900);
                    break;
                case "torch":
                    halo = Halo(new Color(1f, 0.65f, 0.3f, 0.3f), 3.2f, -900);
                    break;
                case "crystal":
                    baseCol = new Color(f.r, f.g, f.b, 0.35f);
                    halo = Halo(baseCol, 3.0f, -900);
                    break;
                case "sparkle":
                    sr = gameObject.AddComponent<SpriteRenderer>(); sr.sprite = sparkle; sr.sortingOrder = -950;
                    sr.color = new Color(1, 1, 1, 0);
                    break;
                case "ember":
                    sr = gameObject.AddComponent<SpriteRenderer>(); sr.sprite = ember; sr.sortingOrder = -900;
                    halo = Halo(new Color(1f, 0.45f, 0.15f, 0.18f), 1.6f, -905);
                    break;
            }
        }

        void Update()
        {
            float t = Time.time * speed + phase;
            switch (type)
            {
                case "fire":
                    sr.sprite = fire[(int)(t * 9f) % 4];
                    Flicker(halo, 0.28f, 0.42f, 4.2f, 4.9f, t);
                    break;
                case "torch":
                    Flicker(halo, 0.22f, 0.36f, 2.9f, 3.4f, t);
                    break;
                case "crystal":
                    float k = 0.5f + 0.5f * Mathf.Sin(t * 1.6f);
                    halo.color = new Color(baseCol.r, baseCol.g, baseCol.b, Mathf.Lerp(0.18f, 0.42f, k));
                    halo.transform.localScale = Vector3.one * Mathf.Lerp(2.6f, 3.2f, k);
                    break;
                case "sparkle":
                {
                    // lấp lánh ngắn rồi tắt, lặp lại ở chỗ hơi khác
                    float cyc = (t * 0.45f) % 1f;
                    float a = cyc < 0.25f ? Mathf.Sin(cyc / 0.25f * Mathf.PI) : 0f;
                    sr.color = new Color(1, 1, 1, a * 0.9f);
                    if (cyc > 0.97f) transform.position = basePos + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-0.3f, 0.3f), 0);
                    break;
                }
                case "ember":
                {
                    float cyc = (t * 0.5f) % 1f;
                    transform.position = basePos + new Vector3(Mathf.Sin(t * 3f) * 0.15f, cyc * 1.4f, 0);
                    sr.color = new Color(1f, 0.6f + 0.3f * (1 - cyc), 0.2f, 1f - cyc);
                    if (halo != null) halo.color = new Color(1f, 0.45f, 0.15f, 0.18f * (1 - cyc));
                    break;
                }
            }
        }

        static void Flicker(SpriteRenderer h, float a0, float a1, float s0, float s1, float t)
        {
            if (h == null) return;
            float n = Mathf.PerlinNoise(t * 3f, 0.37f);
            var c = h.color; c.a = Mathf.Lerp(a0, a1, n); h.color = c;
            h.transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, n);
        }
    }
}
