using UnityEngine;

namespace PirateTreasure
{
    // Viên đạn: bám theo mục tiêu đã khóa (nếu có), không thì bay thẳng; vỡ khi chạm tường, gây sát thương cho phe đối địch.
    public class Bullet : MonoBehaviour
    {
        Team owner; int damage; Vector2 vel; float life; Health target;

        public static void Fire(Vector2 from, Vector2 dir, float speed, int damage, Team owner, float range = 9f, Health target = null)
        {
            var go = new GameObject("Bullet");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Res.Sprite(owner == Team.Player ? "Objects/item_bullet" : "Objects/item_ebullet");
            sr.sortingOrder = 29000;
            var b = go.AddComponent<Bullet>();
            b.owner = owner; b.damage = damage; b.vel = dir.normalized * speed; b.life = range / speed; b.target = target;
            Effects.Spawn("Objects/muzzle", from, 0.08f, 0.6f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (target != null && !target.Dead)
            {
                // luôn hướng vào thân mục tiêu, tới nơi thì trúng
                Vector2 to = (Vector2)target.transform.position + Vector2.up * 0.5f - (Vector2)transform.position;
                float speed = vel.magnitude;
                if (to.magnitude <= speed * dt + 0.25f)
                {
                    target.TakeDamage(damage);
                    Effects.Spawn("Objects/spark", (Vector2)transform.position + to, 0.12f, 0.7f);
                    Destroy(gameObject); return;
                }
                vel = to.normalized * speed;
            }
            Vector2 p = transform.position, np = p + vel * dt;
            foreach (var h in Physics2D.LinecastAll(p, np))
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                var hp = h.collider.GetComponentInParent<Health>();
                if (hp != null)
                {
                    if (hp.team == owner || hp.Dead) continue;
                    hp.TakeDamage(damage);
                    Effects.Spawn("Objects/spark", h.point, 0.12f, 0.7f);
                    Destroy(gameObject); return;
                }
                Effects.Spawn("Objects/spark", h.point, 0.1f, 0.5f);   // chạm tường
                Destroy(gameObject); return;
            }
            transform.position = np;
            life -= dt;
            if (life <= 0) Destroy(gameObject);
        }
    }

    // Hiệu ứng ngắn (tia lửa, chớp nòng súng)
    public class Effects : MonoBehaviour
    {
        float life, total; SpriteRenderer sr; float startScale;

        public static void Spawn(string sprite, Vector2 pos, float time, float scale = 1f)
        {
            var go = new GameObject("FX");
            go.transform.position = pos;
            var e = go.AddComponent<Effects>();
            e.sr = go.AddComponent<SpriteRenderer>(); e.sr.sprite = Res.Sprite(sprite); e.sr.sortingOrder = 29500;
            e.life = e.total = time; e.startScale = scale; go.transform.localScale = Vector3.one * scale;
        }

        void Update()
        {
            life -= Time.deltaTime;
            float k = Mathf.Clamp01(life / total);
            transform.localScale = Vector3.one * startScale * (1.2f - 0.4f * k);
            var c = sr.color; c.a = k; sr.color = c;
            if (life <= 0) Destroy(gameObject);
        }
    }
}
