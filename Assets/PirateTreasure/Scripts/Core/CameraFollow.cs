using UnityEngine;

namespace PirateTreasure
{
    // Camera đi theo người chơi, không ra ngoài mép map, rung khi trúng đòn.
    public class CameraFollow : MonoBehaviour
    {
        static CameraFollow inst;
        public Transform target;
        public Vector2 mapSize = new Vector2(80, 40);
        Camera cam; Vector3 vel, basePos; float shakeT, shakeDur, shakeStr;

        void Awake() { inst = this; cam = GetComponent<Camera>(); basePos = transform.position; }

        public static void Shake(float strength, float duration)
        {
            if (inst == null) return;
            inst.shakeStr = Mathf.Max(inst.shakeStr * (inst.shakeT > 0 ? 1 : 0), strength); inst.shakeDur = duration; inst.shakeT = duration;
        }

        public void Snap()
        {
            if (target == null) return;
            basePos = Clamp(new Vector3(target.position.x, target.position.y + 0.6f, -10)); vel = Vector3.zero;
            transform.position = basePos;
        }

        Vector3 Clamp(Vector3 p)
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            p.x = w * 2 >= mapSize.x ? mapSize.x / 2 : Mathf.Clamp(p.x, w, mapSize.x - w);
            p.y = h * 2 >= mapSize.y ? mapSize.y / 2 : Mathf.Clamp(p.y, h, mapSize.y - h);
            p.z = -10; return p;
        }

        void LateUpdate()
        {
            if (target != null)
            {
                basePos = Vector3.SmoothDamp(basePos, Clamp(new Vector3(target.position.x, target.position.y + 0.6f, -10)), ref vel, 0.12f);
                basePos = Clamp(basePos);
            }
            Vector3 off = Vector3.zero;
            if (shakeT > 0) { shakeT -= Time.unscaledDeltaTime; off = (Vector3)(Random.insideUnitCircle * shakeStr * Mathf.Clamp01(shakeT / shakeDur)); }
            transform.position = basePos + off;
        }
    }
}
