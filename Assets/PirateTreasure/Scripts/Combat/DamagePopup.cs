using UnityEngine;

namespace PirateTreasure
{
    // Chữ nổi bay lên rồi mờ dần (số sát thương, +10 xu...)
    public class DamagePopup : MonoBehaviour
    {
        TextMesh tm; Color color; float age; const float Life = 0.8f;

        public static void Spawn(Vector3 pos, string text, Color color, float size = 0.32f)
        {
            var go = new GameObject("Popup");
            go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Res.Body; tm.text = text; tm.fontSize = 64; tm.characterSize = size * 10f / 64f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.material = Res.Body.material; mr.sortingOrder = 30000;
            var p = go.AddComponent<DamagePopup>(); p.tm = tm; p.color = color;
        }

        void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * 1.2f * Time.deltaTime;
            var c = color; c.a = 1f - age / Life; tm.color = c;
            if (age >= Life) Destroy(gameObject);
        }
    }
}
