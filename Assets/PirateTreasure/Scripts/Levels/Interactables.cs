using System.Collections.Generic;
using UnityEngine;

namespace PirateTreasure
{
    // Vật thể bấm E để tương tác (NPC, cổng, rương)
    public abstract class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public float radius = 1.6f;
        public abstract string Prompt { get; }
        public virtual bool Available => true;
        public abstract void Interact(PlayerController p);
        public virtual Vector3 PromptPos => transform.position + Vector3.up * 1.6f;
        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }
    }

    public class Npc : Interactable
    {
        public NpcDef def;
        public string sheet;
        public override string Prompt => Loc.Get("talk");
        public override void Interact(PlayerController p)
        {
            var lines = Loc.Vi && def.lines_vi != null && def.lines_vi.Length > 0 ? def.lines_vi : def.lines_en;
            LevelRuntime.Current.TalkedToNpc = true;
            GameRoot.Instance.ShowDialogue(def.name, sheet, lines);
        }
    }

    public class Gate : Interactable
    {
        public GateDef def;
        SpriteRenderer sr; bool opened;
        public override string Prompt => Loc.Get("open_gate");
        public override bool Available => !opened;

        public void Init(GateDef d)
        {
            def = d;
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Sprite("Objects/gate_" + d.art + "_closed", Res.PPU, new Vector2(0.5f, 0f));
            sr.sortingOrder = 2000 - Mathf.RoundToInt(transform.position.y * 20f);
            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(d.w, d.h); col.offset = new Vector2(0, d.h * 0.5f);
            radius = Mathf.Max(d.w, d.h) * 0.5f + 1.2f;
        }

        public override Vector3 PromptPos => transform.position + Vector3.up * (def.h + 0.6f);

        public override void Interact(PlayerController p)
        {
            var lv = LevelRuntime.Current;
            string missing = lv.MissingForGate(def);
            if (missing != null) { GameRoot.Instance.Toast(Loc.Get("need", missing)); Audio.Play(Sfx.Locked); return; }
            opened = true;
            sr.sprite = Res.Sprite("Objects/gate_" + def.art + "_open", Res.PPU, new Vector2(0.5f, 0f));
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            Audio.Play(Sfx.Door);
            GameRoot.Instance.CompleteLevel();
        }
    }

    public class Chest : Interactable
    {
        SpriteRenderer sr; bool opened;
        public override string Prompt => Loc.Get("open_chest");
        public override bool Available => !opened;

        public void Init()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Sprite("Objects/chest_closed", Res.PPU, new Vector2(0.5f, 0.1f));
            sr.sortingOrder = 2000 - Mathf.RoundToInt(transform.position.y * 20f);
            var col = gameObject.AddComponent<BoxCollider2D>(); col.size = new Vector2(1.3f, 0.6f); col.offset = new Vector2(0, 0.3f);
        }

        public override void Interact(PlayerController p)
        {
            var lv = LevelRuntime.Current;
            if (!lv.BossDefeated) { GameRoot.Instance.Toast(Loc.Get("need_boss")); Audio.Play(Sfx.Locked); return; }
            opened = true;
            sr.sprite = Res.Sprite("Objects/chest_open", Res.PPU, new Vector2(0.5f, 0.1f));
            lv.Collect("Treasure", p, transform.position);
            // mở được rương cuối cùng là chuyển sang màn chiến thắng luôn
            GameRoot.Instance.Victory();
        }
    }

    // Cờ checkpoint: đi qua thì lưu điểm hồi sinh
    public class Checkpoint : MonoBehaviour
    {
        SpriteRenderer sr; bool active;
        public void Init()
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Sprite("Objects/flag_down", Res.PPU, new Vector2(0.5f, 0.05f));
            sr.sortingOrder = 2000 - Mathf.RoundToInt(transform.position.y * 20f);
            var c = gameObject.AddComponent<BoxCollider2D>(); c.isTrigger = true; c.size = new Vector2(1.6f, 2f); c.offset = new Vector2(0, 0.6f);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (active || other.GetComponentInParent<PlayerController>() == null) return;
            active = true;
            sr.sprite = Res.Sprite("Objects/flag_up", Res.PPU, new Vector2(0.5f, 0.05f));
            LevelRuntime.Current.SetCheckpoint(transform.position + Vector3.down * 0.3f);
        }
    }

    // Bẫy gai: trồi 1 giây, thụt 1,2 giây
    public class SpikeTrap : MonoBehaviour
    {
        SpriteRenderer sr; float offset; bool up;
        public const float UpTime = 1f, DownTime = 1.2f;

        public void Init(RectDef r)
        {
            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Sprite("Objects/spikes_down", Res.PPU, new Vector2(0f, 1f));
            sr.drawMode = SpriteDrawMode.Tiled; sr.size = new Vector2(r.w, r.h);
            sr.sortingOrder = -500;
            var c = gameObject.AddComponent<BoxCollider2D>(); c.isTrigger = true;
            c.size = new Vector2(r.w - 0.2f, r.h - 0.1f); c.offset = new Vector2(r.w * 0.5f, -r.h * 0.5f);
            offset = (transform.position.x * 0.37f) % (UpTime + DownTime);
        }

        void Update()
        {
            float t = (Time.time + offset) % (UpTime + DownTime);
            bool nowUp = t < UpTime;
            if (nowUp != up)
            {
                up = nowUp;
                sr.sprite = Res.Sprite(up ? "Objects/spikes_up" : "Objects/spikes_down", Res.PPU, new Vector2(0f, 1f));
                if (up && LevelRuntime.Current != null && LevelRuntime.Current.Player != null &&
                    Vector2.Distance(LevelRuntime.Current.Player.transform.position, transform.position) < 8f) Audio.Play(Sfx.Spikes);
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!up) return;
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc == null || pc.Rolling) return;
            if (pc.Health.TakeDamage(15)) Session.AddScore(-10);   // tổng -20 (gồm -10 khi bị trúng đòn)
        }
    }

    // Vực sâu / dung nham: rơi vào là mất 1 mạng
    public class DangerZone : MonoBehaviour
    {
        void OnTriggerStay2D(Collider2D other)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc == null || pc.Health.Dead || pc.Falling) return;
            // chỉ tính khi chân nhân vật thực sự ở trong vùng
            if (LevelRuntime.Current == null || !LevelRuntime.Current.IsDanger(pc.transform.position)) return;
            pc.Fall();
        }
    }

    // Con tàu cuối game: có kho báu thì lên tàu để thắng
    public class ShipExit : MonoBehaviour
    {
        // Vùng lên tàu (toạ độ thế giới). Kiểm tra trực tiếp vị trí người chơi mỗi khung hình,
        // không phụ thuộc sự kiện va chạm vật lý (trước đây có lúc không nhận).
        public Rect area;
        float nextToast; bool done;
        void Update()
        {
            var lv = LevelRuntime.Current;
            if (done || lv == null || lv.Player == null || GameRoot.Instance.State != GameState.Playing) return;
            if (lv.Player.Health.Dead || lv.Player.Falling) return;
            if (!area.Contains((Vector2)lv.Player.transform.position)) return;
            if (lv.HasTreasure) { done = true; GameRoot.Instance.Victory(); }
            else if (lv.BossDefeated && Time.time > nextToast) { nextToast = Time.time + 4f; GameRoot.Instance.Toast(Loc.Get("need_treasure")); }
        }
    }
}
