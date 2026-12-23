using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PirateTreasure
{
    // Điều khiển thuyền trưởng: WASD/mũi tên di chuyển, Shift chạy, Space/X lăn né,
    // chuột trái/Z chém kiếm, chuột phải/C bắn súng, R nạp đạn, E tương tác.
    public class PlayerController : MonoBehaviour
    {
        public Health Health { get; private set; }
        public CharacterSprite Body { get; private set; }
        public bool Rolling { get; private set; }
        public bool Hidden { get; private set; }   // đang núp trong tán cây: kẻ thù thường không thấy
        public CharacterDef Def { get; private set; }
        public float GunReady01 => Mathf.Clamp01(1f - (nextShot - Time.time) / Def.gunCooldown);
        public float Stamina01 => stamina / MaxStamina;
        public bool Tired { get; private set; }   // cạn thể lực: phải hồi lại một ít mới chạy nhanh được
        public float SwordReady01 => Mathf.Clamp01(1f - (nextSlash - Time.time) / 0.35f);
        public Interactable Focus { get; private set; }

        Rigidbody2D rb;
        Vector2 move, facing = Vector2.down;
        // ---------- băng đạn ----------
        public const int Magazine = 6;
        const float ReloadTime = 1.5f;
        public int Ammo { get; private set; } = Magazine;
        public bool Reloading { get; private set; }
        public float Reload01 => Reloading ? Mathf.Clamp01(1f - (reloadUntil - Time.time) / ReloadTime) : 1f;
        float reloadUntil, nextPotion;

        float nextRoll, nextSlash, nextShot, lastSlash, lockMoveUntil, revealUntil;
        int combo;
        Enemy aimTarget; float aimUntil;   // kẻ thù đang bị ngắm: vẫn quay mặt về phía nó khi vừa chạy vừa bắn
        bool frozen, sprint;

        const float SprintMul = 1.6f, RollSpeed = 9f, RollTime = 0.28f, RollCooldown = 0.8f, RevealTime = 1.5f, AimTime = 1.5f, GunRange = 5f, PushRange = 2.2f, PushCooldown = 1.2f;
        // thể lực: chạy nhanh liên tục được khoảng 4.5 giây, lăn né liền tối đa 4 lần
        const float MaxStamina = 100f, SprintCost = 22f, RollCost = 25f, StaminaRegen = 12f, RegenDelay = 1f, TiredUntil = 25f;
        float stamina = MaxStamina, regenAt; bool winded;   // winded: hết hơi khi đang giữ nút CHẠY, phải thả ra bấm lại
        public bool CanPush => stamina >= RollCost;
        public bool CanRun => !Tired;
        const float CounterTime = 2f;
        float counterUntil = -1f;
        public bool CounterReady => Time.time < counterUntil;   // vừa né đẹp: nhát chém kế tiếp mạnh gấp đôi

        public void Init(CharacterDef def)
        {
            Def = def;
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.mass = 10f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            var col = gameObject.AddComponent<CircleCollider2D>(); col.radius = 0.28f; col.offset = new Vector2(0, 0.18f);
            var bodyGo = new GameObject("Body"); bodyGo.transform.SetParent(transform, false);
            Body = bodyGo.AddComponent<CharacterSprite>(); Body.Init(def.id);
            Health = gameObject.AddComponent<Health>(); Health.Init(100, Team.Player); Health.damageTaken = Session.Gear.armor > 0 ? Session.GearArmor : 1f; Health.invulnAfterHit = 0.6f;
            Health.Damaged += d => { Session.AddScore(-10); Audio.Play(Sfx.Hurt); CameraFollow.Shake(0.06f, 0.12f); };
            Health.Died += () => { rb.linearVelocity = Vector2.zero; Body.PlayOnce(Anim.Hurt, 8f, null, true); Audio.Play(Sfx.Die); GameRoot.Instance.PlayerDied(false); };
        }

        public void Freeze(bool f) { frozen = f; if (f && rb != null) rb.linearVelocity = Vector2.zero; }

        public void Respawn(Vector2 pos)
        {
            StopAllCoroutines(); Rolling = false; frozen = false; Falling = false; Body.transform.localScale = Vector3.one;
            transform.position = pos; rb.position = pos; rb.linearVelocity = Vector2.zero;
            Ammo = Magazine; Reloading = false;
            Health.Revive(); Health.SetInvulnerable(1.5f); Health.Blink(new Color(1, 1, 1, 0.35f), 1.5f, 0.1f);
            Body.Stop();
            stamina = MaxStamina; Tired = false; counterUntil = -1f;
        }

        // rơi xuống vực / dung nham
        public bool Falling { get; private set; }

        public void Fall()
        {
            if (Health.Dead || Falling) return;
            Falling = true;
            Session.AddScore(-30);
            Audio.Play(Sfx.Fall);
            StartCoroutine(FallRoutine());
        }

        IEnumerator FallRoutine()
        {
            frozen = true; rb.linearVelocity = Vector2.zero;
            var t = Body.transform; float k = 0;
            while (k < 1) { k += Time.deltaTime * 2.5f; t.localScale = Vector3.one * (1 - k * 0.9f); yield return null; }
            t.localScale = Vector3.one;
            GameRoot.Instance.PlayerDied(true);
        }

        void Update()
        {
            Hidden = Time.time >= revealUntil && LevelRuntime.Current != null && LevelRuntime.Current.InTree(transform.position);
            if (frozen || Falling || Health == null || Health.Dead || GameRoot.Instance == null || !GameRoot.Instance.Playing) { if (rb != null && !Rolling) rb.linearVelocity = Vector2.zero; Body?.SetMoving(false); return; }
            var kb = Keyboard.current; var mouse = Mouse.current;
            bool Held(Key k) => kb != null && kb[k].isPressed;
            bool Down(Key k) => kb != null && kb[k].wasPressedThisFrame;

            move = Vector2.zero;
            if (Held(Key.A) || Held(Key.LeftArrow)) move.x -= 1;
            if (Held(Key.D) || Held(Key.RightArrow)) move.x += 1;
            if (Held(Key.S) || Held(Key.DownArrow)) move.y -= 1;
            if (Held(Key.W) || Held(Key.UpArrow)) move.y += 1;
            if (TouchInput.Move != Vector2.zero) move = TouchInput.Move;
            if (move.sqrMagnitude > 1) move.Normalize();
            if (Aiming) facing = ((Vector2)(aimTarget.transform.position - transform.position)).normalized;
            else if (move != Vector2.zero) facing = move;

            UpdateStamina(Held(Key.LeftShift) || Held(Key.RightShift) || TouchInput.Sprint);
            bool busy = Body.Busy;
            if (!busy) Body.SetDirection(facing);
            Body.SetMoving(move != Vector2.zero, sprint ? 1.6f : 1f);

            // bàn phím: lăn né; nút cảm ứng trên điện thoại: đẩy lùi kẻ thù (cùng tốn thể lực như nhau)
            bool pushKey = TouchInput.Take(TouchInput.Shove);
            if ((Down(Key.Space) || Down(Key.X) || pushKey) && !Rolling && Time.time >= nextRoll && stamina >= RollCost)
            {
                if (pushKey) Push(); else StartCoroutine(Roll());
            }

            bool slash = Down(Key.Z) || Down(Key.J) || TouchInput.Held(TouchInput.Sword) || (mouse != null && mouse.leftButton.wasPressedThisFrame && !GameRoot.Instance.PointerOverUI);
            bool shoot = Down(Key.C) || Down(Key.K) || TouchInput.Held(TouchInput.Gun) || (mouse != null && mouse.rightButton.wasPressedThisFrame);
            if (slash && !Rolling && Time.time >= nextSlash) Slash();
            else if (shoot && !Rolling && !Reloading && Time.time >= nextShot) Shoot(mouse != null && mouse.rightButton.wasPressedThisFrame);

            if (Reloading && Time.time >= reloadUntil) { Reloading = false; Ammo = Magazine; Audio.Play(Sfx.Checkpoint); }
            if (Down(Key.R)) Reload();
            if (Down(Key.Q) || TouchInput.Take(TouchInput.Potion)) DrinkPotion();

            // tương tác
            Focus = FindInteractable();
            if ((Down(Key.E) || TouchInput.Take(TouchInput.Use)) && Focus != null) Focus.Interact(this);
        }

        void UpdateStamina(bool wantSprint)
        {
            if (!TouchInput.Sprint) winded = false; else if (Tired) winded = true;   // tránh nhanh chậm liên tục trên điện thoại
            sprint = wantSprint && move != Vector2.zero && !Tired && !winded && !Rolling;
            if (sprint) SpendStamina(SprintCost * Time.deltaTime);
            else if (Time.time >= regenAt) stamina = Mathf.Min(MaxStamina, stamina + StaminaRegen * Time.deltaTime);
            if (Tired && stamina >= TiredUntil) Tired = false;
        }

        void SpendStamina(float v)
        {
            stamina = Mathf.Max(0f, stamina - v); regenAt = Time.time + RegenDelay;
            if (stamina <= 0f) Tired = true;
        }

        void FixedUpdate()
        {
            if (rb == null || Rolling) return;
            if (frozen || Falling || Health.Dead || GameRoot.Instance == null || !GameRoot.Instance.Playing) { rb.linearVelocity = Vector2.zero; return; }
            float speed = Session.MoveSpeed * (sprint ? SprintMul : 1f);
            if (Time.time < lockMoveUntil) speed *= 0.25f;   // chậm lại khi đang chém/bắn
            rb.linearVelocity = move * speed;
        }

        IEnumerator Roll()
        {
            Rolling = true; nextRoll = Time.time + RollCooldown; SpendStamina(RollCost);
            TryCounter();
            Vector2 dir = move != Vector2.zero ? move : facing;
            Health.SetInvulnerable(RollTime + 0.05f);
            Audio.Play(Sfx.Roll);
            Body.SetMoving(true, 2.5f);
            float end = Time.time + RollTime;
            while (Time.time < end)
            {
                rb.linearVelocity = dir.normalized * RollSpeed;
                if (Random.value < 0.5f) Effects.Spawn("Objects/shadow", (Vector2)transform.position + Random.insideUnitCircle * 0.1f, 0.25f, 1f);
                yield return new WaitForFixedUpdate();
            }
            rb.linearVelocity = Vector2.zero;
            Rolling = false;
        }

        // né đúng lúc kẻ thù gần đó đang gồng hoặc tung đòn: được một nhát phản công
        void TryCounter()
        {
            foreach (var e in Enemy.Alive)
            {
                if (e == null || e.Health.Dead || e.Threat <= 0 || Vector2.Distance(e.transform.position, transform.position) > e.Threat) continue;
                counterUntil = Time.time + CounterTime;
                Health.Blink(new Color(1f, 0.85f, 0.3f), 0.5f, 0.08f);
                Audio.Play(Sfx.Checkpoint);
                return;
            }
        }

        // nút ĐẨY trên điện thoại: hất lùi mọi kẻ thù đứng gần (không gây sát thương)
        void Push()
        {
            TryCounter();
            nextRoll = Time.time + PushCooldown; SpendStamina(RollCost); revealUntil = Time.time + RevealTime; Hidden = false;
            Vector2 me = transform.position;
            foreach (var e in Enemy.Alive)
            {
                if (e == null || e.Health.Dead) continue;
                Vector2 d = (Vector2)e.transform.position - me;
                if (d.magnitude > PushRange) continue;
                e.Knock(d.sqrMagnitude > 0.001f ? d.normalized : facing);
                Effects.Spawn("Objects/spark", (Vector2)e.transform.position + Vector2.up * 0.6f, 0.18f, 1.1f);
            }
            Health.SetInvulnerable(0.3f);
            Body.PlayOnce(Anim.Slash, 26f);
            Audio.Play(Sfx.Roll); CameraFollow.Shake(0.06f, 0.12f);
        }

        void Slash()
        {
            revealUntil = Time.time + RevealTime; Hidden = false;   // đánh là lộ vị trí
            combo = Time.time - lastSlash > 0.9f ? 1 : combo % 3 + 1;
            lastSlash = Time.time; nextSlash = Time.time + 0.35f; lockMoveUntil = Time.time + 0.25f;
            // tự quay về kẻ thù gần nhất
            var target = LevelRuntime.Current.NearestEnemy(transform.position, 2.5f);
            Vector2 aim = facing;
            if (target != null) aim = (target.transform.position - transform.position);
            if (aim.sqrMagnitude > 0.0001f) { facing = aim.normalized; Body.SetDirection(facing); }
            Body.PlayOnce(Anim.Slash, combo == 3 ? 20f : 24f);
            Audio.Play(Sfx.Slash);
            int dmg = combo == 3 ? Mathf.RoundToInt(Session.SwordDamage * 1.5f) : Session.SwordDamage;
            if (CounterReady) { dmg *= 2; counterUntil = -1f; CameraFollow.Shake(0.1f, 0.15f); }
            StartCoroutine(SlashHit(facing, dmg, combo == 3));
        }

        IEnumerator SlashHit(Vector2 dir, int dmg, bool heavy)
        {
            yield return new WaitForSeconds(0.1f);
            Vector2 c = (Vector2)transform.position + Vector2.up * 0.5f + dir.normalized * 0.75f;
            bool hit = false;
            foreach (var col in Physics2D.OverlapCircleAll(c, 0.8f))
            {
                var h = col.GetComponentInParent<Health>();
                if (h == null || h.team == Team.Player || h.Dead) continue;
                if (h.TakeDamage(dmg)) { hit = true; if (heavy) h.GetComponent<Enemy>()?.Stagger(dir); Effects.Spawn("Objects/spark", col.transform.position + Vector3.up * 0.6f, 0.12f, 0.8f); }
            }
            if (hit) { Audio.Play(Sfx.Hit); CameraFollow.Shake(0.04f, 0.08f); }
        }

        bool Aiming => Time.time < aimUntil && aimTarget != null && !aimTarget.Health.Dead && Vector2.Distance(aimTarget.transform.position, transform.position) < GunRange;
        // súng chỉ bắn được khi có kẻ thù trong tầm và không bị tường che
        public bool EnemyInGunRange => LevelRuntime.Current != null && LevelRuntime.Current.NearestEnemy(transform.position, GunRange) != null;

        void Reload()
        {
            if (Reloading || Ammo >= Magazine) return;
            Reloading = true; reloadUntil = Time.time + ReloadTime; Audio.Play(Sfx.Door);
        }

        // uống thuốc mua ở cửa hàng
        void DrinkPotion()
        {
            var bag = Session.Profile.bag;
            if (bag.potion <= 0 || Health.Hp >= Health.Max || Time.time < nextPotion) { Audio.Play(Sfx.Locked); return; }
            nextPotion = Time.time + 1f; bag.potion--; Session.SaveProfile();
            Health.Heal(50); Audio.Play(Sfx.Potion);
        }

        void Shoot(bool useMouse)
        {
            if (Reloading) { nextShot = Time.time + 0.3f; return; }   // đang nạp đạn
            var lv = LevelRuntime.Current; Vector2 dir = facing, chest = (Vector2)transform.position + Vector2.up * 0.6f;
            Enemy target;
            if (useMouse && Mouse.current != null && Camera.main != null)
            {
                Vector3 m = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                dir = (Vector2)m - chest;
                target = lv.NearestEnemy(transform.position, GunRange, dir, 0.7f) ?? lv.NearestEnemy(transform.position, GunRange);   // ưu tiên kẻ thù phía con trỏ chuột
            }
            else
            {
                // giữ mục tiêu cũ; chưa có thì lấy kẻ thù phía trước, rồi tới kẻ thù gần nhất phía sau
                target = Aiming && lv.Visible(transform.position, aimTarget.transform.position) ? aimTarget
                    : lv.NearestEnemy(transform.position, GunRange, facing) ?? lv.NearestEnemy(transform.position, GunRange);
            }
            if (target == null)   // chưa có ai trong tầm: không bắn, không tốn đạn
            {
                nextShot = Time.time + 0.4f; Audio.Play(Sfx.Locked); return;
            }
            revealUntil = Time.time + RevealTime; Hidden = false; nextShot = Time.time + Def.gunCooldown;
            aimTarget = target; aimUntil = Time.time + AimTime;
            dir = (Vector2)target.transform.position + Vector2.up * 0.5f - chest;
            if (dir.sqrMagnitude < 0.0001f) dir = facing;
            dir.Normalize(); facing = dir; Body.SetDirection(dir);
            Body.PlayOnce(Anim.Shoot, 40f);
            Audio.Play(Sfx.Gun);
            Bullet.Fire(chest + dir * 0.5f, dir, 12f, Session.GunDamage, Team.Player, GunRange + 1.5f, target.Health);
            if (--Ammo <= 0) Reload();   // hết băng thì tự nạp
        }

        Interactable FindInteractable()
        {
            Interactable best = null; float bd = float.MaxValue;
            foreach (var it in Interactable.All)
            {
                if (it == null || !it.Available) continue;
                float d = Vector2.Distance(it.transform.position, transform.position);
                if (d < it.radius && d < bd) { bd = d; best = it; }
            }
            return best;
        }
    }
}
