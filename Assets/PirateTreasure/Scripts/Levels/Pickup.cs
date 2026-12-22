using System.Collections;
using UnityEngine;

namespace PirateTreasure
{
    // Vật phẩm: chạm vào là nhặt. Loại: Coin, Potion, MapPiece, TreasureMap, Key, GoldenKey.
    public class Pickup : MonoBehaviour
    {
        public string type;
        Vector3 basePos; bool ready = true; float phase;

        public static Pickup Spawn(string type, Vector2 pos)
        {
            var go = new GameObject("Pickup_" + type);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Sprite("Objects/item_" + Res.ItemIcon(type), Res.PPU, new Vector2(0.5f, 0.2f));
            sr.sortingOrder = 2000 - Mathf.RoundToInt(pos.y * 20f) + 5;
            var col = go.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.45f; col.offset = new Vector2(0, 0.3f);
            var p = go.AddComponent<Pickup>(); p.type = type; p.basePos = pos; p.phase = Random.value * 6f;
            return p;
        }

        // Bật ra từ một điểm, bay vòng cung tới chỗ đáp
        public static void SpawnFlying(string type, Vector2 from, Vector2 to)
        {
            var p = Spawn(type, from);
            p.StartCoroutine(p.Fly(from, to));
        }

        IEnumerator Fly(Vector2 from, Vector2 to)
        {
            ready = false;
            float t = 0, dur = 0.5f;
            while (t < dur)
            {
                t += Time.deltaTime; float k = Mathf.Clamp01(t / dur);
                Vector2 p = Vector2.Lerp(from, to, k); p.y += Mathf.Sin(k * Mathf.PI) * 1.4f;
                transform.position = p; transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, k);
                yield return null;
            }
            transform.position = to; basePos = to; transform.localScale = Vector3.one; ready = true;
        }

        void Update()
        {
            if (!ready) return;
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + phase) * 0.08f;
        }

        void OnTriggerEnter2D(Collider2D other) { TryCollect(other); }
        void OnTriggerStay2D(Collider2D other) { TryCollect(other); }

        void TryCollect(Collider2D other)
        {
            if (!ready || LevelRuntime.Current == null || GameRoot.Instance == null || !GameRoot.Instance.Playing) return;
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc == null || pc.Health.Dead) return;
            if (type == "Potion" && pc.Health.Hp >= pc.Health.Max) return;   // đầy máu thì để dành
            ready = false;
            LevelRuntime.Current.Collect(type, pc, transform.position);
            Destroy(gameObject);
        }
    }
}
