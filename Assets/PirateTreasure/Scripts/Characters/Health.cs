using System;
using System.Collections;
using UnityEngine;

namespace PirateTreasure
{
    public enum Team { Player, Enemy }

    // Máu dùng chung: nhận sát thương, bất tử ngắn sau khi trúng đòn, nháy màu, số sát thương bay lên.
    public class Health : MonoBehaviour
    {
        public Team team;
        public int Max = 100;
        public int Hp { get; private set; }
        public bool Dead { get; private set; }
        public float invulnAfterHit = 0.5f;
        public event Action<int> Damaged;
        public event Action Died;

        public float damageTaken = 1f;   // áo giáp: nhận ít sát thương hơn
        float invulnUntil;
        SpriteRenderer[] renderers;
        Color[] baseColors;
        Coroutine flashRoutine;
        public Color BaseTint = Color.white;

        public void Init(int max, Team t)
        {
            Max = max; Hp = max; team = t; Dead = false;
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        public bool Invulnerable => Time.time < invulnUntil;
        public void SetInvulnerable(float s) { invulnUntil = Mathf.Max(invulnUntil, Time.time + s); }

        public bool TakeDamage(int amount)
        {
            if (Dead || Invulnerable || amount <= 0) return false;
            amount = Mathf.Max(1, Mathf.RoundToInt(amount * damageTaken));
            Hp = Mathf.Max(0, Hp - amount);
            invulnUntil = Time.time + invulnAfterHit;
            Flash(new Color(1f, 0.3f, 0.3f), 0.15f);
            if (Session.Settings.damageNumbers)
                DamagePopup.Spawn(transform.position + Vector3.up * 1.6f * transform.localScale.y, "-" + amount, team == Team.Player ? new Color(1f, 0.35f, 0.35f) : Color.white);
            Damaged?.Invoke(amount);
            if (Hp == 0) { Dead = true; Died?.Invoke(); }
            return true;
        }

        public void Heal(int amount)
        {
            if (Dead) return;
            Hp = Mathf.Min(Max, Hp + amount);
            DamagePopup.Spawn(transform.position + Vector3.up * 1.6f, "+" + amount, new Color(0.4f, 1f, 0.45f));
        }

        public void Revive()
        {
            Dead = false; Hp = Max; invulnUntil = 0;
            SetTint(BaseTint);
        }

        public void SetTint(Color c)
        {
            BaseTint = c;
            if (renderers == null) return;
            foreach (var r in renderers) if (r != null && r.name != "Shadow") r.color = c;
        }

        public void Flash(Color c, float time) { Blink(c, time, 0f); }

        public void Blink(Color c, float time, float interval = 0.06f)
        {
            if (!isActiveAndEnabled) return;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(BlinkRoutine(c, time, interval));
        }

        IEnumerator BlinkRoutine(Color c, float time, float interval)
        {
            float end = Time.time + time; bool on = true;
            while (Time.time < end)
            {
                foreach (var r in renderers) if (r != null && r.name != "Shadow") r.color = on ? c : BaseTint;
                if (interval <= 0f) { yield return new WaitForSeconds(time); break; }
                on = !on;
                yield return new WaitForSeconds(interval);
            }
            foreach (var r in renderers) if (r != null && r.name != "Shadow") r.color = BaseTint;
            flashRoutine = null;
        }
    }
}
