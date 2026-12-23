using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PirateTreasure
{
    public class EnemyDef
    {
        public string type, sheet, name;
        public int hp, damage, score;
        public float patrolSpeed, chaseSpeed, detect, attackRange, cooldown, scale = 1f, patrolRadius = 2.5f, leash = 12f, windup = 0.25f;   // windup: thời gian gồng đòn báo trước
        public bool contact;          // gây sát thương khi chạm (Crab)
        public Color tint = Color.white;

        public static readonly Dictionary<string, EnemyDef> All = new Dictionary<string, EnemyDef>
        {
            {"pirate",    new EnemyDef{ type="pirate", sheet="enemy_pirate", name="Pirate", hp=60, damage=15, score=20, patrolSpeed=1.2f, chaseSpeed=2.2f, detect=5f, attackRange=0.85f, cooldown=1.0f }},
            {"skeleton",  new EnemyDef{ type="skeleton", sheet="enemy_skeleton", name="Skeleton", hp=100, damage=22, windup=0.35f, score=30, patrolSpeed=0.7f, chaseSpeed=1.3f, detect=4.5f, attackRange=0.85f, cooldown=1.2f }},
            {"crab",      new EnemyDef{ type="crab", sheet="enemy_crab", name="Crab Monster", hp=70, damage=20, score=40, patrolSpeed=1.6f, chaseSpeed=3.0f, detect=3.5f, attackRange=0.6f, cooldown=0.8f, contact=true, patrolRadius=1.5f, leash=5f }},
            {"commander", new EnemyDef{ type="commander", sheet="miniboss_commander", name="Fort Commander", hp=450, damage=28, windup=0.5f, score=200, patrolSpeed=1.0f, chaseSpeed=2.0f, detect=8f, attackRange=1.0f, cooldown=1.1f, scale=1.3f, patrolRadius=1f, leash=20f }},
            {"captain",   new EnemyDef{ type="captain", sheet="boss_captain", name="Captain Redbeard", hp=800, damage=30, windup=0.5f, score=500, patrolSpeed=1.3f, chaseSpeed=2.5f, detect=8f, attackRange=1.05f, cooldown=1.0f, scale=1.45f, patrolRadius=4f, leash=30f }},
        };
    }

    // AI kẻ thù: tuần tra → phát hiện → đuổi (tìm đường quanh tường) → gồng đòn → tấn công → quay về.
    public class Enemy : MonoBehaviour
    {
        enum State { Patrol, Waiting, Chase, Attack, Return, Dead }

        public EnemyDef Def { get; private set; }
        public Health Health { get; private set; }
        public EnemyGroup Group;
        public bool IsBoss => Def.type == "captain" || Def.type == "commander";
        public bool IsAwake => state == State.Chase || state == State.Attack;
        public bool Phase2 { get; private set; }

        State state = State.Patrol;
        Rigidbody2D rb; CharacterSprite body; Collider2D col;
        Vector2 home, patrolTarget, desired;
        float waitUntil, nextAttack, nextPath, nextDash, nextVolley, nextSummon, stuckTimer, unstickUntil;
        Vector2 unstickTo, knockVel; float knockUntil = -1f; bool knocked;
        // thân dùng để tìm đường: rộng hơn collider một chút để không cọ vào góc tường
        float BodyR => 0.26f * Def.scale + 0.04f;
        float BodyY => 0.16f * Def.scale;
        bool acting;
        // tầm nguy hiểm của đòn đang gồng / đang tung ra (0 = không đánh); người chơi lăn đúng lúc này thì được phản công
        public float Threat { get; private set; }
        float warnUntil, warnGap, stunUntil, flankUntil = -1f; Color warnColor;
        List<Vector2> path = new List<Vector2>();
        static readonly List<Enemy> alive = new List<Enemy>();
        public static IReadOnlyList<Enemy> Alive => alive;

        public void Init(EnemyDef def)
        {
            Def = def;
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true; rb.mass = 100000f;   // người chơi đi vào không ủi được kẻ thù
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            col = gameObject.AddComponent<CircleCollider2D>();
            ((CircleCollider2D)col).radius = 0.26f * def.scale; col.offset = new Vector2(0, 0.16f * def.scale);
            var bodyGo = new GameObject("Body"); bodyGo.transform.SetParent(transform, false);
            body = bodyGo.AddComponent<CharacterSprite>(); body.Init(def.sheet, def.scale);
            Health = gameObject.AddComponent<Health>(); Health.Init(def.hp, Team.Enemy); Health.invulnAfterHit = 0.15f;
            Health.SetTint(def.tint);
            Health.Damaged += OnDamaged; Health.Died += OnDied;
            home = transform.position; patrolTarget = home;
            // kẻ thù không xô đẩy nhau
            foreach (var o in alive) if (o != null && o.col != null) Physics2D.IgnoreCollision(col, o.col, true);
            alive.Add(this);
            nextDash = Time.time + 3f; nextVolley = Time.time + 2f; nextSummon = Time.time + 6f;
        }

        void OnDestroy() { alive.Remove(this); }

        public void WaitForAmbush() { if (state != State.Dead) state = State.Waiting; }
        public void Wake()
        {
            if (state != State.Waiting && state != State.Patrol && state != State.Return) return;
            state = State.Chase; nextPath = 0; flankUntil = -1f;
            // Pirate gọi đồng bọn đang tuần tra gần đó (chỉ một lượt, không lan ra cả màn)
            if (Def.type != "pirate") return;
            foreach (var o in alive)
                if (o != null && o != this && o.Def.type == "pirate" && o.state == State.Patrol && Vector2.Distance(Feet, o.Feet) < 5f && LevelRuntime.Current.Visible(Feet, o.Feet))
                { o.state = State.Chase; o.nextPath = 0; o.flankUntil = -1f; }
        }

        // nháy màu báo hiệu; bị chém trúng giữa chừng vẫn nháy tiếp để người chơi còn thấy mà né
        void Warn(Color c, float time, float gap = 0f) { warnColor = c; warnGap = gap; warnUntil = Time.time + time; Health.Blink(c, time, gap); }

        PlayerController Player => LevelRuntime.Current != null ? LevelRuntime.Current.Player : null;

        void OnDamaged(int d)
        {
            if (Group != null) Group.WakeAll(); else Wake();
            Audio.Play(Sfx.EnemyHit);
            if (Time.time < warnUntil) Health.Blink(warnColor, warnUntil - Time.time, warnGap);
            if (IsBoss && !Phase2 && Health.Hp <= Def.hp / 2) StartPhase2();
        }

        void StartPhase2()
        {
            Phase2 = true;
            Health.SetTint(new Color(1f, 0.65f, 0.6f));
            CameraFollow.Shake(0.25f, 0.6f);
            Audio.Play(Sfx.Roar);
            nextVolley = Time.time + 1f; nextSummon = Time.time + 2f;
        }

        void OnDied()
        {
            state = State.Dead; StopAllCoroutines(); acting = false; Threat = 0; warnUntil = 0;
            rb.linearVelocity = Vector2.zero; rb.simulated = false; col.enabled = false;
            body.PlayOnce(Anim.Hurt, 9f, null, true);
            Audio.Play(IsBoss ? Sfx.BossDie : Sfx.EnemyDie);
            Session.AddScore(Def.score); Session.Kills++; Session.LevelKills++;
            DamagePopup.Spawn(transform.position + Vector3.up * 2f, "+" + Def.score, new Color(1f, 0.85f, 0.3f), 0.4f);
            LevelRuntime.Current?.EnemyDied(this);
            StartCoroutine(FadeAndDestroy());
        }

        IEnumerator FadeAndDestroy()
        {
            yield return new WaitForSeconds(1.2f);
            float t = 1;
            while (t > 0) { t -= Time.deltaTime * 2f; body.Renderer.color = new Color(1, 1, 1, t); yield return null; }
            Destroy(gameObject);
        }

        Vector2 Feet => transform.position;
        float DistToPlayer => Player == null ? 999f : Vector2.Distance(Feet, Player.transform.position);
        // người chơi núp trong cây thì kẻ thù thường không thấy, trừ khi đứng sát bên; Boss không bị lừa
        bool Sees => PlayerAlive && (IsBoss || !Player.Hidden || DistToPlayer < 0.8f);
        bool PlayerAlive => Player != null && !Player.Health.Dead && !Player.Falling;

        void Update()
        {
            if (state == State.Dead) return;
            if (GameRoot.Instance == null || !GameRoot.Instance.Playing) { desired = Vector2.zero; body.SetMoving(false); return; }
            if (acting) return;
            desired = Vector2.zero;
            float d = DistToPlayer;
            float distHome = Vector2.Distance(Feet, home);

            switch (state)
            {
                case State.Waiting:
                    if (Sees && d < 2.2f) { if (Group != null) Group.WakeAll(); else Wake(); }
                    else if (Sees && d < Def.detect) body.SetDirection(Player.transform.position - transform.position);
                    break;
                case State.Patrol:
                    Patrol();
                    if (Sees && d < Def.detect && LevelRuntime.Current.Visible(Feet, Player.transform.position)) { if (Group != null) Group.WakeAll(); else Wake(); }
                    break;
                case State.Chase:
                    if (!Sees || (!IsBoss && (d > Def.detect + 4f || distHome > Def.leash))) { state = State.Return; nextPath = 0; break; }
                    if (Def.type == "captain") { if (BossActions(d)) return; }
                    if (Def.type == "commander" && Time.time > nextDash && d > 2f && d < 7f) { StartCoroutine(Dash()); return; }
                    if (Def.type == "crab" && Time.time > nextDash && d > 1.2f && d < 4.5f && LevelRuntime.Current.FitsLine(Feet, Player.transform.position, BodyR, BodyY)) { StartCoroutine(Charge()); return; }
                    if (d <= Def.attackRange + 0.15f) { state = State.Attack; flankUntil = -1f; break; }
                    if (Def.type == "pirate" && FlankPoint(d, out var flank)) { Follow(flank, Def.chaseSpeed * 1.25f); break; }
                    Follow(Player.transform.position, Phase2 ? 3.3f : Def.chaseSpeed);
                    if (Def.contact && d < 0.7f) Player.Health.TakeDamage(Def.damage);
                    break;
                case State.Attack:
                    if (!Sees) { state = State.Return; nextPath = 0; break; }
                    if (Def.type == "captain" && BossActions(d)) return;   // bị áp sát vẫn gọi lính được
                    body.SetDirection(Player.transform.position - transform.position);
                    if (d > Def.attackRange + 0.5f) { state = State.Chase; break; }
                    if (Time.time >= nextAttack) StartCoroutine(Attack());
                    break;
                case State.Return:
                    if (Sees && d < Def.detect && distHome < Def.leash * 0.7f) { state = State.Chase; break; }
                    if (distHome < 0.3f) { state = State.Patrol; waitUntil = Time.time + 1f; break; }
                    Follow(home, Def.patrolSpeed * 1.6f);
                    break;
            }

            body.SetDirection(desired);
            body.SetMoving(desired.sqrMagnitude > 0.01f, desired.magnitude / Mathf.Max(0.5f, Def.chaseSpeed) + 0.4f);
        }

        void FixedUpdate()
        {
            if (state == State.Dead || rb == null) return;
            if (Time.time < knockUntil)
            {
                // không văng xuyên tường hay rơi xuống vực
                Vector2 to = Feet + knockVel * Time.fixedDeltaTime * 2f; knocked = true;
                rb.linearVelocity = LevelRuntime.Current.Fits(to, BodyR, BodyY) ? knockVel : Vector2.zero;
                return;
            }
            if (knocked) { knocked = false; rb.linearVelocity = Vector2.zero; nextPath = 0; }
            if (acting) return;
            // tự giãn ra để không chồng lên nhau
            Vector2 sep = Vector2.zero;
            foreach (var o in alive)
            {
                if (IsBoss) break;   // Boss không bị đám lính đẩy lệch hướng
                if (o == this || o == null || o.state == State.Dead) continue;
                Vector2 away = Feet - o.Feet; float dd = away.magnitude;
                if (dd < 0.7f && dd > 0.001f) sep += away / dd * (0.7f - dd) * 3f;
            }
            Vector2 v = desired + (desired != Vector2.zero ? sep : Vector2.zero);
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, v, 30f * Time.fixedDeltaTime);
            // kẹt tường thì tìm đường lại
            if (desired.sqrMagnitude > 0.1f && rb.linearVelocity.magnitude < 0.2f) { stuckTimer += Time.fixedDeltaTime; if (stuckTimer > 0.4f) Unstick(); }
            else stuckTimer = 0;
        }

        // bị nút ĐẨY hất lùi: ngắt đòn đang gồng, văng ra một đoạn; Boss chỉ lùi nhẹ và không bị ngắt đòn
        public void Knock(Vector2 dir)
        {
            if (state == State.Dead) return;
            if (!IsBoss) Interrupt(0.7f);
            if (Group != null) Group.WakeAll(); else Wake();
            knockVel = dir * (IsBoss ? 4f : 10f); knockUntil = Time.time + (IsBoss ? 0.15f : 0.25f);
            Health.Blink(new Color(0.75f, 0.9f, 1f), 0.2f);
        }

        // nhát chém thứ 3 của chuỗi làm địch khựng lại; Skeleton và Boss thì không
        public void Stagger(Vector2 dir)
        {
            if (state == State.Dead || IsBoss || Def.type == "skeleton") return;
            Interrupt(0.5f);
            knockVel = dir.normalized * 4f; knockUntil = Time.time + 0.15f;
        }

        void Interrupt(float delay)
        {
            nextAttack = Mathf.Max(nextAttack, Time.time + delay);
            if (Time.time < stunUntil) return;   // đang choáng thì để choáng cho hết
            StopAllCoroutines(); acting = false; Threat = 0; warnUntil = 0;
        }

        // Nhiều Pirate cùng đuổi: tên đầu đánh thẳng, các tên sau vòng sang trái, phải, sau lưng.
        bool FlankPoint(float d, out Vector2 point)
        {
            point = Vector2.zero;
            if (d > 4f) { flankUntil = -1f; return false; }
            Vector2 pl = Player.transform.position; Enemy leader = null; int rank = 0;
            foreach (var o in alive)
            {
                if (o == this) break;
                if (o == null || o.Def.type != "pirate" || !o.IsAwake || Vector2.Distance(o.Feet, pl) > 5f) continue;
                if (leader == null) leader = o;
                rank++;
            }
            if (rank == 0) return false;
            if (flankUntil < 0) flankUntil = Time.time + 2.5f;   // vòng quá lâu thì đánh thẳng luôn
            if (Time.time > flankUntil) return false;
            float want = rank % 3 == 1 ? 110f : rank % 3 == 2 ? -110f : 180f;
            Vector2 mine = Feet - pl, lead = leader.Feet - pl;
            float turn = Mathf.DeltaAngle(Vector2.SignedAngle(Vector2.right, mine), Vector2.SignedAngle(Vector2.right, lead) + want);
            if (Mathf.Abs(turn) < 30f) return false;             // đã tới sườn: lao vào
            point = pl + (Vector2)(Quaternion.Euler(0, 0, Mathf.Clamp(turn, -45f, 45f)) * mine.normalized) * 1.9f;
            return LevelRuntime.Current.Fits(point, BodyR, BodyY);
        }

        // Crab: gồng rồi lao thẳng; trượt hoặc đâm vào tường thì choáng 1 giây
        IEnumerator Charge()
        {
            acting = true; nextDash = Time.time + 3.5f; Threat = 5f;
            Vector2 dir = ((Vector2)Player.transform.position - Feet).normalized;
            body.SetDirection(dir); body.SetMoving(false); rb.linearVelocity = Vector2.zero;
            Warn(new Color(1f, 0.5f, 0.3f), 0.45f, 0.06f);
            yield return new WaitForSeconds(0.45f);
            float end = Time.time + 0.6f; bool hit = false;
            body.SetMoving(true, 2.5f);
            while (Time.time < end && !hit)
            {
                if (!LevelRuntime.Current.Fits(Feet + dir * 0.3f, BodyR, BodyY)) break;
                rb.linearVelocity = dir * 8f;
                if (PlayerAlive && DistToPlayer < 0.75f)
                {
                    hit = Player.Health.TakeDamage(Def.damage);
                    if (!hit && !Player.Rolling) break;   // người chơi đang bất tử: dừng lại, không húc đẩy đi
                }
                yield return new WaitForFixedUpdate();
            }
            rb.linearVelocity = Vector2.zero; body.SetMoving(false); Threat = 0;
            if (hit) yield return new WaitForSeconds(0.3f);
            else
            {
                stunUntil = Time.time + 1f;
                Warn(new Color(0.55f, 0.6f, 0.75f), 1f, 0.12f);
                yield return new WaitForSeconds(1f);
            }
            acting = false;
        }

        // không nhúc nhích được: lùi về ô trống gần nhất rồi tìm đường lại
        void Unstick()
        {
            stuckTimer = 0; nextPath = 0; path.Clear();
            if (state == State.Patrol) { patrolTarget = Feet; waitUntil = 0; }
            unstickTo = LevelRuntime.Current.NearestFit(Feet, BodyR, BodyY); unstickUntil = Time.time + 0.4f;
        }

        void Patrol()
        {
            if (Time.time < waitUntil) return;
            if (Vector2.Distance(Feet, patrolTarget) < 0.25f)
            {
                waitUntil = Time.time + Random.Range(0.8f, 2f);
                for (int i = 0; i < 6; i++)
                {
                    var p = home + Random.insideUnitCircle * Def.patrolRadius;
                    if (LevelRuntime.Current.Fits(p, BodyR, BodyY)) { patrolTarget = p; break; }
                }
                nextPath = 0;
                return;
            }
            Follow(patrolTarget, Def.patrolSpeed);
        }

        // di chuyển tới đích, dùng đường đi tìm trên lưới khi bị tường chắn
        void Follow(Vector2 target, float speed)
        {
            var lv = LevelRuntime.Current;
            Vector2 next = target;
            if (Time.time < unstickUntil && Vector2.Distance(Feet, unstickTo) > 0.08f) next = unstickTo;
            else if (!lv.FitsLine(Feet, target, BodyR, BodyY))
            {
                if (Time.time >= nextPath || path.Count == 0) { nextPath = Time.time + 0.4f; lv.FindPath(Feet, target, path, BodyR, BodyY); }
                while (path.Count > 0 && Vector2.Distance(Feet, path[0]) < Mathf.Max(0.12f, speed * Time.deltaTime * 1.5f)) path.RemoveAt(0);
                // bỏ qua các điểm trung gian đã nhìn thấy được
                while (path.Count > 1 && lv.FitsLine(Feet, path[1], BodyR, BodyY)) path.RemoveAt(0);
                if (path.Count > 0) next = path[0];
            }
            else path.Clear();
            Vector2 dir = next - Feet;
            desired = dir.sqrMagnitude > 0.0004f ? dir.normalized * speed : Vector2.zero;
        }

        IEnumerator Attack()
        {
            acting = true; rb.linearVelocity = Vector2.zero; body.SetMoving(false); Threat = Def.attackRange + 1f;
            body.SetDirection(Player.transform.position - transform.position);
            float quick = Phase2 ? 0.7f : 1f;   // Boss còn nửa máu thì ra đòn nhanh hơn
            Warn(new Color(1f, 0.9f, 0.35f), Def.windup * quick);   // gồng đòn: báo hiệu cho người chơi né
            yield return new WaitForSeconds(Def.windup * quick);
            if (state == State.Dead) yield break;
            body.PlayOnce(Anim.Slash, 16f);
            Audio.Play(Sfx.EnemySlash);
            yield return new WaitForSeconds(0.15f);
            if (state != State.Dead && PlayerAlive && DistToPlayer <= Def.attackRange + 0.45f) Player.Health.TakeDamage(Def.damage);
            Threat = 0; nextAttack = Time.time + Def.cooldown * quick;
            yield return new WaitForSeconds(0.25f);
            acting = false;
        }

        // Mini Boss: lao tới một đoạn dài; còn nửa máu thì lao 2 lần liên tiếp
        IEnumerator Dash()
        {
            acting = true; nextDash = Time.time + 4f; Threat = 5f;
            int times = Phase2 ? 2 : 1;
            for (int i = 0; i < times && PlayerAlive; i++)
            {
                float warn = i == 0 ? 0.45f : 0.3f;
                Vector2 dir = ((Vector2)Player.transform.position - Feet).normalized;
                body.SetDirection(dir); rb.linearVelocity = Vector2.zero;
                Warn(new Color(1f, 0.5f, 0.3f), warn, 0.05f);
                yield return new WaitForSeconds(warn);
                float end = Time.time + 0.35f; bool hit = false;
                body.PlayOnce(Anim.Slash, 18f);
                while (Time.time < end && state != State.Dead)
                {
                    rb.linearVelocity = dir * 7f;
                    if (!hit && PlayerAlive && DistToPlayer < 1.1f) { hit = Player.Health.TakeDamage(Def.damage); }
                    yield return new WaitForFixedUpdate();
                }
                rb.linearVelocity = Vector2.zero;
            }
            Threat = 0;
            yield return new WaitForSeconds(0.4f);
            acting = false;
        }

        // Boss: bắn loạt đạn ngay từ đầu; giai đoạn 2 bắn dồn dập hơn và gọi tiếp viện
        bool BossActions(float d)
        {
            if (Phase2 && Time.time > nextSummon) { nextSummon = Time.time + 9f; LevelRuntime.Current.SummonPirates(transform.position, 3, 6); }
            if (Time.time > nextVolley && d > 1.6f && d < 9f && LevelRuntime.Current.Visible(Feet, Player.transform.position)) { StartCoroutine(Volley()); return true; }
            return false;
        }

        IEnumerator Volley()
        {
            // giai đoạn 1 bắn 3 viên, thưa; giai đoạn 2 bắn dồn dập hơn và gọi lính; còn 1/4 máu thì bắn 5 viên
            bool rage = Health.Hp <= Health.Max / 4; int side = rage ? 2 : 1;
            acting = true; nextVolley = Time.time + (rage ? 1.2f : Phase2 ? 1.6f : 3f); Threat = 9f; rb.linearVelocity = Vector2.zero;
            Vector2 dir = ((Vector2)Player.transform.position - Feet).normalized;
            body.SetDirection(dir);
            float warn = Phase2 ? 0.3f : 0.5f;
            Warn(new Color(1f, 0.4f, 0.4f), warn);
            yield return new WaitForSeconds(warn);
            if (state == State.Dead) yield break;
            body.PlayOnce(Anim.Shoot, 40f);
            Audio.Play(Sfx.Gun);
            Vector2 from = Feet + Vector2.up * 0.9f;
            for (int i = -side; i <= side; i++)
                Bullet.Fire(from + dir * 0.6f, Quaternion.Euler(0, 0, 15f * i) * dir, 7f, 22, Team.Enemy, 12f);
            yield return new WaitForSeconds(0.3f);
            Threat = 0; acting = false;
        }
    }

    // Nhóm kẻ thù: phục kích (đứng chờ tới khi người chơi vào bẫy) và phần thưởng khi hạ hết.
    public class EnemyGroup
    {
        public GroupDef def;
        public readonly List<Enemy> members = new List<Enemy>();
        public bool awake, rewarded;
        public Rect trigger;   // tọa độ thế giới

        public void WakeAll()
        {
            // luôn đánh thức lại: sau khi người chơi hồi sinh, cả nhóm (kể cả Boss) đã quay về tuần tra
            foreach (var e in members) if (e != null) e.Wake();
            if (awake) return;
            awake = true;
            if (def.ambush) Audio.Play(Sfx.Ambush);
        }

        public bool AllDead { get { foreach (var e in members) if (e != null && !e.Health.Dead) return false; return true; } }
    }
}
