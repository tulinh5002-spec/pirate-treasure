using System.Collections.Generic;
using UnityEngine;

namespace PirateTreasure
{
    // Dựng toàn bộ một màn chơi từ file JSON + ảnh map + ảnh mask, và giữ trạng thái của màn.
    public class LevelRuntime : MonoBehaviour
    {
        public static LevelRuntime Current { get; private set; }
        public LevelData Data { get; private set; }
        public PlayerController Player { get; private set; }
        public Texture2D MapTexture { get; private set; }
        public Vector2 Size => new Vector2(Data.width, Data.height);

        // trạng thái nhiệm vụ
        public int MapPieces, TreasureMaps;
        public readonly HashSet<string> Keys = new HashSet<string>();
        public bool BossDefeated, HasTreasure, TalkedToNpc, CommanderDefeated;
        public Vector2 RespawnPoint;
        bool[,] solid;   // tường thật (không gồm vực/dung nham)
        readonly Dictionary<float, bool[,]> clearGrids = new Dictionary<float, bool[,]>();
        public Enemy Boss { get; private set; }
        public readonly List<EnemyGroup> Groups = new List<EnemyGroup>();
        public readonly List<Tree> Trees = new List<Tree>();
        int summoned;

        // lưới đi lại (ô 0,5 đơn vị, gốc dưới-trái)
        bool[,] walk, dangerGrid; int gw, gh; const float Cell = 0.5f;
        public bool IsDanger(Vector2 p) { var c = ToCell(p); return dangerGrid != null && dangerGrid[c.x, c.y]; }

        public static LevelRuntime Build(int level, Transform parent)
        {
            var data = LevelData.Load(level);
            if (data == null) return null;
            var go = new GameObject("Level" + level);
            go.transform.SetParent(parent, false);
            var lv = go.AddComponent<LevelRuntime>();
            Current = lv; lv.Data = data;
            lv.BuildWorld();
            return lv;
        }

        // Không xóa Interactable.All ở đây: Unity hủy màn cũ ở CUỐI khung hình, lúc đó cổng/rương/NPC của màn mới
        // đã đăng ký rồi, xóa đi sẽ làm người chơi không mở được cổng. Mỗi vật tự gỡ mình trong OnDisable.
        void OnDestroy() { if (Current == this) Current = null; }

        Transform Make(string name, Vector2 pos)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); g.transform.position = pos; return g.transform;
        }

        void BuildWorld()
        {
            var d = Data;
            // ảnh map, gốc dưới-trái tại (0,0), 32 px = 1 đơn vị
            MapTexture = Res.Tex("Levels/level" + d.id + "_map");
            var map = Make("Map", Vector2.zero).gameObject.AddComponent<SpriteRenderer>();
            // tự tính tỉ lệ theo kích thước ảnh thật, để map luôn khớp 80 x 40 ô kể cả khi Unity thu nhỏ ảnh
            float ppu = MapTexture != null ? MapTexture.width / (float)d.width : Res.PPU;
            if (MapTexture != null && MapTexture.width != d.width * 32)
                Debug.LogWarning("[PirateTreasure] Ảnh map đang bị thu nhỏ (" + MapTexture.width + " px). Chạy menu Pirate Treasure > 1. Setup Project để ảnh sắc nét.");
            map.sprite = Res.Sprite("Levels/level" + d.id + "_map", ppu, Vector2.zero);
            map.sortingOrder = -1000;
            BuildCollision();
            foreach (var t in d.trees) Trees.Add(Tree.Spawn(this, t));
            foreach (var f in d.fx) MapFx.Spawn(f, d.W(f.x, f.y), transform);

            foreach (var s in d.spikes) Make("Spikes", d.W(s.x, s.y)).gameObject.AddComponent<SpikeTrap>().Init(s);
            foreach (var c in d.checkpoints) Make("Checkpoint", d.W(c.x, c.y)).gameObject.AddComponent<Checkpoint>().Init();
            foreach (var p in d.pickups) { var pk = Pickup.Spawn(p.type, d.W(p.x, p.y)); pk.transform.SetParent(transform, true); }

            if (d.hasNpc)
            {
                var t = Make("NPC", d.W(d.npc.x, d.npc.y));
                var b = new GameObject("Body"); b.transform.SetParent(t, false);
                b.AddComponent<CharacterSprite>().Init("npc_sailor");
                var c = t.gameObject.AddComponent<CircleCollider2D>(); c.radius = 0.3f; c.offset = new Vector2(0, 0.18f);
                var rb = t.gameObject.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
                var npc = t.gameObject.AddComponent<Npc>(); npc.def = d.npc; npc.sheet = "npc_sailor";
            }
            if (d.hasGate) Make("Gate", d.W(d.gate.x, d.gate.y)).gameObject.AddComponent<Gate>().Init(d.gate);
            if (d.hasChest) Make("Chest", d.W(d.chest.x, d.chest.y)).gameObject.AddComponent<Chest>().Init();
            if (d.hasShip)
            {
                var r = d.ship; var t = Make("ShipExit", d.W(r.x + r.w / 2, r.y + r.h / 2));
                var bl = d.W(r.x, r.y + r.h);   // góc dưới-trái
                t.gameObject.AddComponent<ShipExit>().area = new Rect(bl.x - 1f, bl.y - 1f, r.w + 2f, r.h + 2f);
            }

            // nhóm kẻ thù
            var groupById = new Dictionary<string, EnemyGroup>();
            foreach (var g in d.groups)
            {
                var eg = new EnemyGroup { def = g };
                var a = d.W(g.tx, g.ty + g.th); eg.trigger = new Rect(a.x, a.y, g.tw, g.th);
                Groups.Add(eg); groupById[g.id] = eg;
            }
            foreach (var e in d.enemies)
            {
                var en = SpawnEnemy(e.type, d.W(e.x, e.y));
                if (en == null) continue;
                if (!string.IsNullOrEmpty(e.group) && groupById.TryGetValue(e.group, out var eg))
                {
                    en.Group = eg; eg.members.Add(en);
                    if (eg.def.ambush) en.WaitForAmbush();
                }
                if (e.type == "captain") Boss = en;
            }

            // người chơi
            var pt = Make("Player", d.W(d.start.x, d.start.y));
            Player = pt.gameObject.AddComponent<PlayerController>();
            Player.Init(Session.Character);
            RespawnPoint = pt.position;
        }

        public Enemy SpawnEnemy(string type, Vector2 pos)
        {
            if (!EnemyDef.All.TryGetValue(type, out var def)) { Debug.LogWarning("Loại kẻ thù không có: " + type); return null; }
            var t = Make("Enemy_" + type, pos);
            var en = t.gameObject.AddComponent<Enemy>();
            en.Init(def);
            return en;
        }

        public void SummonPirates(Vector2 near, int count, int maxAlive)
        {
            int aliveSummons = 0;
            foreach (var e in Enemy.Alive) if (e != null && e.name.EndsWith("_summoned") && !e.Health.Dead) aliveSummons++;
            for (int i = 0; i < count && aliveSummons < maxAlive; i++)
            {
                for (int k = 0; k < 8; k++)
                {
                    var p = near + Random.insideUnitCircle.normalized * Random.Range(2f, 3.5f);
                    if (!Walkable(p)) continue;
                    var en = SpawnEnemy("pirate", p); en.name += "_summoned"; en.Wake();
                    Effects.Spawn("Objects/spark", p + Vector2.up * 0.5f, 0.3f, 1.5f);
                    aliveSummons++; summoned++; break;
                }
            }
        }

        // ---------- va chạm từ ảnh mask: trắng = đi được, đen = tường, đỏ = vực/dung nham ----------
        void BuildCollision()
        {
            var mask = Res.Tex("Levels/level" + Data.id + "_mask");
            gw = Mathf.RoundToInt(Data.width / Cell); gh = Mathf.RoundToInt(Data.height / Cell);
            walk = new bool[gw, gh];
            var danger = new bool[gw, gh];
            Color32[] px = ReadPixels(mask);
            if (px == null || mask.width != gw || mask.height != gh)
            {
                for (int x = 0; x < gw; x++) for (int y = 0; y < gh; y++) walk[x, y] = true;
            }
            else
            {
                for (int y = 0; y < gh; y++)
                    for (int x = 0; x < gw; x++)
                    {
                        var c = px[y * gw + x];   // hàng 0 của texture là hàng DƯỚI cùng
                        bool red = c.r > 150 && c.g < 100 && c.b < 100;
                        bool white = c.r > 150 && c.g > 150 && c.b > 150;
                        walk[x, y] = white || red; danger[x, y] = red;
                    }
            }
            var wallsGo = Make("Walls", Vector2.zero).gameObject;
            var rb = wallsGo.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
            var comp = wallsGo.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            comp.generationType = CompositeCollider2D.GenerationType.Manual;   // gộp một lần ở cuối cho nhanh
            foreach (var r in MergeRects((x, y) => !walk[x, y]))
            {
                var b = wallsGo.AddComponent<BoxCollider2D>();
                b.compositeOperation = Collider2D.CompositeOperation.Merge;
                b.size = new Vector2(r.width * Cell, r.height * Cell);
                b.offset = new Vector2((r.x + r.width * 0.5f) * Cell, (r.y + r.height * 0.5f) * Cell);
            }
            // tường bao quanh mép map: không cho đi ra ngoài
            void Edge(float x, float y, float w, float h)
            {
                var b = wallsGo.AddComponent<BoxCollider2D>();
                b.compositeOperation = Collider2D.CompositeOperation.Merge;
                b.size = new Vector2(w, h); b.offset = new Vector2(x + w * 0.5f, y + h * 0.5f);
            }
            const float T = 3f;
            Edge(-T, -T, T, Data.height + 2 * T); Edge(Data.width, -T, T, Data.height + 2 * T);
            Edge(-T, -T, Data.width + 2 * T, T); Edge(-T, Data.height, Data.width + 2 * T, T);
            comp.GenerateGeometry();
            dangerGrid = danger;
            var dz = Make("DangerZones", Vector2.zero).gameObject;
            foreach (var r in MergeRects((x, y) => danger[x, y]))
            {
                var b = dz.AddComponent<BoxCollider2D>(); b.isTrigger = true;
                b.size = new Vector2(r.width * Cell - 0.2f, r.height * Cell - 0.2f);
                b.offset = new Vector2((r.x + r.width * 0.5f) * Cell, (r.y + r.height * 0.5f) * Cell);
            }
            dz.AddComponent<DangerZone>();
            solid = new bool[gw, gh];
            for (int x = 0; x < gw; x++) for (int y = 0; y < gh; y++) solid[x, y] = !walk[x, y];
            // vực/dung nham: kẻ thù không đi vào
            for (int x = 0; x < gw; x++) for (int y = 0; y < gh; y++) if (danger[x, y]) walk[x, y] = false;
        }

        // đọc điểm ảnh của mask; nếu ảnh chưa bật Read/Write thì sao chép qua RenderTexture
        static Color32[] ReadPixels(Texture2D tex)
        {
            if (tex == null) return null;
            try { return tex.GetPixels32(); }
            catch
            {
                var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                rt.filterMode = FilterMode.Point;
                var prev = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); copy.Apply();
                RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                return copy.GetPixels32();
            }
        }

        List<RectInt> MergeRects(System.Func<int, int, bool> on)
        {
            var used = new bool[gw, gh]; var list = new List<RectInt>();
            for (int y = 0; y < gh; y++)
                for (int x = 0; x < gw; x++)
                {
                    if (!on(x, y) || used[x, y]) continue;
                    int x1 = x; while (x1 + 1 < gw && on(x1 + 1, y) && !used[x1 + 1, y]) x1++;
                    int y1 = y; bool grow = true;
                    while (grow && y1 + 1 < gh)
                    {
                        for (int i = x; i <= x1; i++) if (!on(i, y1 + 1) || used[i, y1 + 1]) { grow = false; break; }
                        if (grow) y1++;
                    }
                    for (int j = y; j <= y1; j++) for (int i = x; i <= x1; i++) used[i, j] = true;
                    list.Add(new RectInt(x, y, x1 - x + 1, y1 - y + 1));
                }
            return list;
        }

        // ---------- tìm đường ----------
        Vector2Int ToCell(Vector2 p) => new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(p.x / Cell), 0, gw - 1), Mathf.Clamp(Mathf.FloorToInt(p.y / Cell), 0, gh - 1));
        Vector2 ToWorld(Vector2Int c) => new Vector2((c.x + 0.5f) * Cell, (c.y + 0.5f) * Cell);
        bool Open(int x, int y) => x >= 0 && y >= 0 && x < gw && y < gh && walk[x, y];
        public bool Walkable(Vector2 p) { var c = ToCell(p); return Open(c.x, c.y); }

        // Chỗ đứng đủ rộng cho thân tròn bán kính r (tâm cao hơn chân offY), chân không ở vực/dung nham.
        // Boss to hơn một ô nên phải tính cả bề rộng, nếu không sẽ kẹt ở góc tường.
        public bool Fits(Vector2 feet, float r, float offY)
        {
            if (feet.x < r || feet.x > Data.width - r || !Walkable(feet)) return false;
            Vector2 c = feet + Vector2.up * offY;
            int x0 = Mathf.FloorToInt((c.x - r) / Cell), x1 = Mathf.FloorToInt((c.x + r) / Cell);
            int y0 = Mathf.FloorToInt((c.y - r) / Cell), y1 = Mathf.FloorToInt((c.y + r) / Cell);
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    if (x >= 0 && y >= 0 && x < gw && y < gh && !solid[x, y]) continue;
                    float dx = c.x - Mathf.Clamp(c.x, x * Cell, (x + 1) * Cell), dy = c.y - Mathf.Clamp(c.y, y * Cell, (y + 1) * Cell);
                    if (dx * dx + dy * dy < r * r) return false;
                }
            return true;
        }

        // đi thẳng từ a tới b có vừa thân không
        public bool FitsLine(Vector2 a, Vector2 b, float r, float offY)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.15f));
            for (int i = 1; i <= steps; i++) if (!Fits(Vector2.Lerp(a, b, i / (float)steps), r, offY)) return false;
            return true;
        }

        bool[,] ClearGrid(float r, float offY)
        {
            if (clearGrids.TryGetValue(r, out var g)) return g;
            g = new bool[gw, gh];
            for (int x = 0; x < gw; x++) for (int y = 0; y < gh; y++) g[x, y] = Fits(ToWorld(new Vector2Int(x, y)), r, offY);
            clearGrids[r] = g;
            return g;
        }

        // chỗ gần nhất đứng vừa thân (dùng để gỡ kẹt)
        public Vector2 NearestFit(Vector2 from, float r, float offY)
        {
            var g = ClearGrid(r, offY); var c = NearestIn(g, ToCell(from));
            return g[c.x, c.y] ? ToWorld(c) : from;
        }

        // đường thẳng giữa hai điểm có bị tường chắn không
        public bool Visible(Vector2 a, Vector2 b)
        {
            float dist = Vector2.Distance(a, b);
            int steps = Mathf.CeilToInt(dist / (Cell * 0.5f));
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector2.Lerp(a, b, i / (float)steps);
                var c = ToCell(p);
                if (!Open(c.x, c.y)) return false;
            }
            return true;
        }

        static readonly Vector2Int[] Dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
        int[] prev; int[] stamp; int searchId;

        public void FindPath(Vector2 from, Vector2 to, List<Vector2> result, float r, float offY)
        {
            var grid = ClearGrid(r, offY);
            bool Free(int x, int y) => x >= 0 && y >= 0 && x < gw && y < gh && grid[x, y];
            result.Clear();
            if (prev == null) { prev = new int[gw * gh]; stamp = new int[gw * gh]; }
            searchId++;
            var s = ToCell(from); var g = ToCell(to);
            s = NearestIn(grid, s); g = NearestIn(grid, g);
            var q = new Queue<int>(); int si = s.y * gw + s.x, gi = g.y * gw + g.x;
            q.Enqueue(si); stamp[si] = searchId; prev[si] = -1;
            int budget = gw * gh; bool found = false;
            while (q.Count > 0 && budget-- > 0)
            {
                int cur = q.Dequeue();
                if (cur == gi) { found = true; break; }
                int cx = cur % gw, cy = cur / gw;
                foreach (var dv in Dirs)
                {
                    int nx = cx + dv.x, ny = cy + dv.y;
                    if (!Free(nx, ny)) continue;
                    if (dv.x != 0 && dv.y != 0 && (!Free(cx + dv.x, cy) || !Free(cx, cy + dv.y))) continue;
                    int ni = ny * gw + nx;
                    if (stamp[ni] == searchId) continue;
                    stamp[ni] = searchId; prev[ni] = cur; q.Enqueue(ni);
                }
            }
            if (!found) return;
            for (int c = gi; c != -1; c = prev[c]) result.Add(ToWorld(new Vector2Int(c % gw, c / gw)));
            result.Reverse();
        }

        // ô trống gần nhất trong lưới (chính nó nếu đã trống)
        Vector2Int NearestIn(bool[,] grid, Vector2Int c)
        {
            if (grid[c.x, c.y]) return c;
            var best = c; float bd = float.MaxValue;
            for (int dx = -8; dx <= 8; dx++)
                for (int dy = -8; dy <= 8; dy++)
                {
                    int x = c.x + dx, y = c.y + dy, d = dx * dx + dy * dy;
                    if (x < 0 || y < 0 || x >= gw || y >= gh || !grid[x, y] || d >= bd) continue;
                    bd = d; best = new Vector2Int(x, y);
                }
            return best;
        }

        // ---------- sự kiện trong màn ----------
        void Update()
        {
            if (Player == null || GameRoot.Instance == null || !GameRoot.Instance.Playing) return;
            Vector2 p = Player.transform.position;
            foreach (var g in Groups)
            {
                if (!g.awake && g.def.ambush && g.trigger.Contains(p)) g.WakeAll();
            }
        }

        public void EnemyDied(Enemy e)
        {
            if (e == Boss) BossDefeated = true;
            if (e.Def.type == "commander") CommanderDefeated = true;
            var g = e.Group;
            if (g != null && !g.rewarded && g.AllDead)
            {
                g.rewarded = true;
                if (!string.IsNullOrEmpty(g.def.reward))
                {
                    Pickup.SpawnFlying(g.def.reward, e.transform.position, Data.W(g.def.rx, g.def.ry));
                    Audio.Play(Sfx.Reward);
                }
            }
        }

        public void SetCheckpoint(Vector2 p)
        {
            RespawnPoint = p; Audio.Play(Sfx.Checkpoint);
        }

        public void Collect(string type, PlayerController pc, Vector2 at)
        {
            switch (type)
            {
                case "Coin": Session.Coins++; Session.Profile.wallet++; Session.LevelCoins++; Session.AddScore(10); Audio.Play(Sfx.Coin); DamagePopup.Spawn(at + Vector2.up, "+10", new Color(1f, 0.85f, 0.3f), 0.26f); break;
                case "Potion": pc.Health.Heal(30); Audio.Play(Sfx.Potion); break;
                case "MapPiece": MapPieces++; Audio.Play(Sfx.Reward); break;
                case "TreasureMap": TreasureMaps++; Audio.Play(Sfx.Reward); break;
                case "Key": Keys.Add("Key"); Audio.Play(Sfx.Reward); break;
                case "GoldenKey": Keys.Add("GoldenKey"); Audio.Play(Sfx.Reward); break;
                case "Treasure": HasTreasure = true; Session.AddScore(100); Audio.Play(Sfx.Treasure); break;
            }
            GameRoot.Instance.HudPulse(type);
        }

        // người đứng ở điểm này có được tán cây che kín không
        public bool InTree(Vector2 feet)
        {
            foreach (var t in Trees) if (t != null && t.Covers(feet)) return true;
            return false;
        }

        public int MapCount(string mapType) => mapType == "TreasureMap" ? TreasureMaps : MapPieces;

        // null = đủ điều kiện, ngược lại là danh sách còn thiếu
        public string MissingForGate(GateDef g)
        {
            var miss = new List<string>();
            int have = MapCount(g.mapType);
            if (g.needMap > 0 && have < g.needMap)
                miss.Add(g.mapType == "TreasureMap" ? Loc.Get("treasure_map") : (g.needMap - have) + " " + Loc.Get("map_pieces"));
            if (!string.IsNullOrEmpty(g.needKey) && !Keys.Contains(g.needKey))
                miss.Add(g.needKey == "GoldenKey" ? Loc.Get("golden_key") : Loc.Get("key"));
            return miss.Count == 0 ? null : string.Join(", ", miss);
        }

        public Enemy NearestEnemy(Vector2 from, float range, Vector2? inFront = null, float minDot = 0.3f)
        {
            Enemy best = null; float bd = range;
            foreach (var e in Enemy.Alive)
            {
                if (e == null || e.Health.Dead) continue;
                Vector2 d = (Vector2)e.transform.position - from;
                if (inFront.HasValue && d.sqrMagnitude > 0.01f && Vector2.Dot(d.normalized, inFront.Value.normalized) < minDot) continue;
                if (d.magnitude < bd && Visible(from, e.transform.position)) { bd = d.magnitude; best = e; }
            }
            return best;
        }

        // Boss hoặc Mini Boss đang đánh nhau với người chơi (để hiện thanh máu lớn)
        public Enemy ActiveBoss()
        {
            foreach (var e in Enemy.Alive) if (e != null && e.IsBoss && !e.Health.Dead && e.IsAwake) return e;
            return null;
        }
    }
}
