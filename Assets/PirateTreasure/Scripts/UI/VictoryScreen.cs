using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace PirateTreasure
{
    public partial class GameRoot
    {
        // ================= CHIẾN THẮNG =================
        void ShowVictory(bool record, int stars)
        {
            UnloadLevel();
            Open(GameState.Victory);
            Time.timeScale = 1f;
            UI.Rect("Victory", screenRoot).Fill().gameObject.AddComponent<VictoryScreen>().Play(record, stars,
                FormatTime(Session.PlayTime), () => ShowCharacterSelect(true), ShowMainMenu);
        }
    }

    // Màn chiến thắng: rương kho báu tỏa sáng, pháo hoa, giấy màu, thủy thủ đoàn ăn mừng, điểm chạy dần.
    // Chạm / bấm phím bất kỳ để xem nhanh.
    public class VictoryScreen : MonoBehaviour
    {
        class Bit { public RectTransform rt; public Image img; public Vector2 pos, vel; public float spin, life, total, gravity, size, flip; public bool fade; }

        static Sprite rays;
        RectTransform root, back, front, raysA, raysB, bg, chest, glow; Image chestImg, flash;
        readonly List<Bit> bits = new List<Bit>(); readonly Stack<Bit> pool = new Stack<Bit>();
        bool skip, party; float born, nextFirework, nextConfetti;
        int MaxBits => TouchInput.Mobile ? 130 : 240;
        static readonly Color[] Party = { new Color32(255, 214, 90, 255), new Color32(255, 96, 80, 255), new Color32(90, 200, 255, 255), new Color32(130, 235, 130, 255), new Color32(235, 130, 255, 255) };

        // tia sáng tỏa ra, vẽ một lần bằng code
        static Sprite Rays()
        {
            if (rays != null) return rays;
            const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - 127.5f) / 128f, dy = (y - 127.5f) / 128f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float k = Mathf.Clamp01((Mathf.Sin(Mathf.Atan2(dy, dx) * 12f) + 0.15f) * 3f) * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 6f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(k * 255));
                }
            t.SetPixels32(px); t.Apply();
            return rays = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        public void Play(bool record, int stars, string time, Action again, Action menu) { StartCoroutine(Show(record, stars, time, again, menu)); }

        IEnumerator Show(bool record, int stars, string time, Action again, Action menu)
        {
            born = Time.unscaledTime; root = (RectTransform)transform;
            bg = UI.Background(root, "bg_victory").rectTransform;
            UI.Shade(root, new Color(0.05f, 0.02f, 0.08f, 0.5f));
            raysA = RayImg(2600, new Color(1f, 0.8f, 0.3f, 0)); raysB = RayImg(2000, new Color(1f, 0.55f, 0.2f, 0));
            glow = UI.Img(root, "Objects/fx_glow", 0, new Color(1f, 0.8f, 0.35f, 0), "Glow").rectTransform; glow.Place(UI.C, UI.C, ChestPos, new Vector2(1100, 900));
            back = UI.Rect("Back", root).Fill();

            // thủy thủ đoàn: nhân vật đang chơi bên trái, hai bạn đồng hành bên phải
            var crew = new List<RectTransform>(); int me = Mathf.Clamp(Session.Profile.character, 0, Session.Characters.Length - 1);
            crew.Add(Pirate(Session.Characters[me].id, 760, 0f));
            crew.Add(Pirate(Session.Characters[(me + 1) % 3].id, 560, 0.35f)); crew.Add(Pirate(Session.Characters[(me + 2) % 3].id, 560, 0.7f));
            float[] stand = { -560, 480, 730 }, from = { -1500, 1500, 1750 };
            for (int i = 0; i < 3; i++) crew[i].anchoredPosition = new Vector2(from[i], CrewY);

            chestImg = UI.Img(root, "Objects/chest_open", 0, null, "Chest"); chestImg.preserveAspect = true; chest = chestImg.rectTransform;
            chest.Place(UI.C, new Vector2(0.5f, 0.1f), ChestPos + Vector2.down * 130, new Vector2(336, 308));
            front = UI.Rect("Front", root).Fill();
            flash = UI.Img(root, null, 0, new Color(1f, 0.97f, 0.85f, 0), "Flash"); flash.rectTransform.Fill();

            // 1. rương đã mở sẵn, tia sáng bừng lên
            Audio.Play(Sfx.Treasure); Audio.Play(Sfx.BossDie); party = true;
            StartCoroutine(Tween(0.5f, k => flash.color = new Color(1f, 0.97f, 0.85f, 0.55f * (1 - k))));
            StartCoroutine(Tween(0.8f, k => { raysA.GetComponent<Image>().color = new Color(1f, 0.8f, 0.3f, 0.42f * k); raysB.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 0.3f * k); glow.GetComponent<Image>().color = new Color(1f, 0.8f, 0.35f, 0.7f * k); }));
            StartCoroutine(Tween(0.6f, k => chest.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(k * Mathf.PI) * (1 - k) * 2f)));

            // 2. tựa đề đập xuống, mọi người chạy vào
            var title = UI.Label(root, Loc.Get("victory"), 168, UI.Gold, UI.T, UI.C, new Vector2(0, -118), new Vector2(1800, 200), TextAnchor.MiddleCenter, true); title.rectTransform.localScale = Vector3.zero;
            StartCoroutine(Tween(0.7f, k => { for (int i = 0; i < 3; i++) crew[i].anchoredPosition = new Vector2(Mathf.Lerp(from[i], stand[i], 1 - (1 - k) * (1 - k)), CrewY); }));
            yield return Tween(0.4f, k => { title.rectTransform.localScale = Vector3.one * Mathf.Lerp(3.2f, 1f, k * k); var c = title.color; c.a = k; title.color = c; });
            Audio.Play(Sfx.Hit); Audio.Play(Sfx.Victory); title.gameObject.AddComponent<GoldShine>();
            StartCoroutine(Tween(0.3f, k => root.anchoredPosition = Random.insideUnitCircle * 14f * (1 - k)));
            for (int i = 0; i < 3; i++) Firework(new Vector2(-620 + i * 620, Random.Range(230f, 400f)));
            var sub = UI.Label(root, Loc.Get("victory_sub"), 46, UI.Cream, UI.T, UI.C, new Vector2(0, -236), new Vector2(1600, 64), TextAnchor.MiddleCenter, true);
            yield return Tween(0.35f, k => { var c = sub.color; c.a = k; sub.color = c; });
            root.anchoredPosition = Vector2.zero;

            // 3. sao
            for (int i = 0; i < 3; i++)
            {
                bool on = i < stars; float size = i == 1 ? 128 : 104; var p = new Vector2(-140 + i * 140, i == 1 ? -112 : -126);
                var s = UI.Icon(root, "star", UI.C, UI.C, p, size); s.color = on ? Color.white : new Color(0.12f, 0.08f, 0.1f, 0.8f); s.rectTransform.localScale = Vector3.zero;
                if (on) { Audio.Play(Sfx.Reward); Burst(p, 10, UI.Gold, 420f); }
                yield return Tween(0.24f, k => s.rectTransform.localScale = Vector3.one * Back(k));
            }

            // 4. bảng điểm, số chạy dần
            var card = UI.Panel(root, "panel_wood", UI.C, UI.C, new Vector2(0, -272), new Vector2(1500, 176)); var ct = card.rectTransform;
            string[] icons = { "star", "coin", "skull", "heart", "flag" }, names = { "total_score", "coins", "enemies_defeated", "lives", "time" };
            int[] nums = { Session.Score, Session.Coins, Session.Kills, Session.Lives, 0 }; var vals = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                float x = -580 + i * 290;
                UI.Icon(ct, icons[i], UI.C, UI.C, new Vector2(x - 84, 20), 64);
                vals[i] = UI.Label(ct, i == 4 ? time : "0", i == 0 ? 56 : 48, i == 0 ? UI.Gold : UI.Cream, UI.C, UI.C, new Vector2(x + 34, 22), new Vector2(190, 70));
                UI.Label(ct, Loc.Get(names[i]), 24, UI.Cream, UI.C, UI.C, new Vector2(x, -44), new Vector2(284, 36));
            }
            yield return Tween(0.35f, k => ct.localScale = new Vector3(Back(k), Mathf.Clamp01(k * 1.4f), 1));
            float tick = 0;
            yield return Tween(1.3f, k =>
            {
                float e = 1 - (1 - k) * (1 - k) * (1 - k);
                for (int i = 0; i < 4; i++) vals[i].text = Mathf.RoundToInt(nums[i] * e).ToString();
                if (k < 0.95f && Time.unscaledTime > tick) { tick = Time.unscaledTime + 0.09f; Audio.Play(Sfx.Coin); }
            });
            StartCoroutine(Tween(0.3f, k => vals[0].rectTransform.localScale = Vector3.one * (1 + 0.35f * Mathf.Sin(k * Mathf.PI))));

            // 5. con dấu kỷ lục mới
            if (record)
            {
                var st = UI.Label(root, Loc.Get("new_record"), 62, new Color32(255, 90, 70, 255), UI.C, UI.C, new Vector2(620, 300), new Vector2(620, 90), TextAnchor.MiddleCenter, true);
                st.rectTransform.localEulerAngles = new Vector3(0, 0, 8);
                yield return Tween(0.25f, k => st.rectTransform.localScale = Vector3.one * Mathf.Lerp(3f, 1f, k * k));
                Audio.Play(Sfx.Checkpoint); Burst(new Vector2(620, 300), 16, Party[1], 520f); st.gameObject.AddComponent<Pulse>();
            }

            // 6. nút
            var b1 = (RectTransform)UI.Btn(root, Loc.Get("play_again"), true, again, UI.B, UI.B, Vector2.zero, new Vector2(420, 96), 32).transform;
            var b2 = (RectTransform)UI.Btn(root, Loc.Get("main_menu"), false, menu, UI.B, UI.B, Vector2.zero, new Vector2(420, 96), 30).transform;
            yield return Tween(0.35f, k => { float y = Mathf.Lerp(-140, 40, Back(k)); b1.anchoredPosition = new Vector2(-235, y); b2.anchoredPosition = new Vector2(235, y); });
            Audio.PlayMusic(Music.Menu);
        }

        static readonly Vector2 ChestPos = new Vector2(0, 60);
        const float CrewY = -170f;

        RectTransform RayImg(float size, Color c)
        {
            var i = UI.SpriteImg(root, Rays(), UI.C, UI.C, ChestPos, new Vector2(size, size)); i.color = c; return i.rectTransform;
        }

        RectTransform Pirate(string id, float size, float delay)
        {
            var i = UI.SpriteImg(root, CharacterSprite.Portrait(id), UI.C, new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(size, size));
            var a = i.gameObject.AddComponent<UiCharacter>(); a.sheet = id; a.row = 6; a.frames = 6; a.fps = 7f;   // vung kiếm ăn mừng
            i.gameObject.AddComponent<Cheer>().delay = delay; return i.rectTransform;
        }

        // chạy từ 0 tới 1; khi người chơi bấm xem nhanh thì nhảy tới cuối
        IEnumerator Tween(float time, Action<float> f)
        {
            float t = 0; f(0);
            while (t < time && !skip) { yield return null; t += Time.unscaledDeltaTime; f(Mathf.Clamp01(t / time)); }
            f(1);
        }
        static float Back(float k) { k -= 1; return 1 + 2.7f * k * k * k + 1.7f * k * k; }

        // ---------- hạt: giấy màu, pháo hoa ----------
        Bit Spawn(string sprite, Vector2 pos, Vector2 vel, float size, float life, float gravity, Color c, bool fade, RectTransform layer)
        {
            if (bits.Count >= MaxBits) return null;
            Bit b;
            if (pool.Count > 0) { b = pool.Pop(); b.img.gameObject.SetActive(true); }
            else { b = new Bit(); b.img = UI.Img(layer, null, 0, null, "Bit"); b.rt = b.img.rectTransform; }
            b.rt.SetParent(layer, false); b.img.sprite = sprite == null ? Res.WhiteSprite() : Res.Sprite(sprite, 100f);
            b.rt.Place(UI.C, UI.C, pos, new Vector2(size, size)); b.rt.localEulerAngles = Vector3.zero; b.rt.localScale = Vector3.one; b.img.color = c;
            b.pos = pos; b.vel = vel; b.life = b.total = life; b.gravity = gravity; b.size = size; b.fade = fade; b.spin = 0; b.flip = 0;
            bits.Add(b); return b;
        }

        void Burst(Vector2 p, int n, Color c, float speed)
        {
            for (int i = 0; i < n; i++)
            {
                float a = (i + Random.value * 0.5f) / n * Mathf.PI * 2f;
                Spawn("Objects/fx_glow", p, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(0.75f, 1.05f), Random.Range(34f, 54f), Random.Range(0.7f, 1.1f), 420f, c, true, front);
            }
        }

        void Firework(Vector2 p) { var c = Party[Random.Range(0, Party.Length)]; Burst(p, 18, c, 620f); Burst(p, 8, Color.white, 300f); }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (t - born > 0.6f && (TouchInput.Tapped || (kb != null && kb.anyKey.wasPressedThisFrame))) skip = true;
            if (bg != null) bg.localScale = Vector3.one * (1.04f + 0.04f * Mathf.Sin((t - born) * 0.25f));
            if (raysA != null) { raysA.Rotate(0, 0, 10f * dt); raysB.Rotate(0, 0, -16f * dt); }
            if (glow != null && party) glow.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(t * 3f));
            if (party)
            {
                if (t > nextConfetti)
                {
                    nextConfetti = t + 0.09f;
                    var b = Spawn(null, new Vector2(Random.Range(-1150f, 1150f), 600), new Vector2(Random.Range(-60f, 60f), Random.Range(-330f, -190f)), 1, 6.5f, 0, Party[Random.Range(0, Party.Length)], false, back);
                    if (b != null) { b.rt.sizeDelta = new Vector2(12, 24); b.spin = Random.Range(-260f, 260f); b.flip = Random.Range(3f, 7f); }
                }
                if (t > nextFirework) { nextFirework = t + Random.Range(0.8f, 1.6f); Firework(new Vector2(Random.Range(0, 2) == 0 ? Random.Range(-880f, -380f) : Random.Range(380f, 880f), Random.Range(180f, 440f))); }
            }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i]; b.life -= dt; b.vel.y -= b.gravity * dt; if (b.fade) b.vel *= 1f - 1.6f * dt; b.pos += b.vel * dt;
                if (b.life <= 0 || b.pos.y < -640) { b.img.gameObject.SetActive(false); bits.RemoveAt(i); pool.Push(b); continue; }
                b.rt.anchoredPosition = b.pos;
                if (b.spin != 0) b.rt.Rotate(0, 0, b.spin * dt);
                if (b.flip != 0) b.rt.localScale = new Vector3(Mathf.Cos(t * b.flip + i), 1, 1);   // giấy lật khi rơi
                if (b.fade) { float k = b.life / b.total; var c = b.img.color; c.a = k; b.img.color = c; b.rt.localScale = Vector3.one * (0.4f + 0.6f * k); }
            }
        }
    }

    // chữ vàng lấp lánh
    public class GoldShine : MonoBehaviour
    {
        Text t; void Awake() { t = GetComponent<Text>(); }
        void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
            t.color = Color.Lerp(new Color32(255, 190, 60, 255), new Color32(255, 240, 170, 255), k);
            transform.localScale = Vector3.one * (1f + 0.025f * k);
        }
    }

    public class Pulse : MonoBehaviour { void Update() { transform.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(Time.unscaledTime * 5f)); } }

    // nhún nhảy ăn mừng
    public class Cheer : MonoBehaviour
    {
        public float delay;
        void Update()
        {
            float h = Mathf.Abs(Mathf.Sin((Time.unscaledTime + delay) * 5f)); transform.localScale = new Vector3(1.03f - 0.05f * h, 0.96f + 0.08f * h, 1f);
            var rt = (RectTransform)transform; rt.pivot = new Vector2(0.5f, 0.27f - 0.045f * h);
        }
    }
}
