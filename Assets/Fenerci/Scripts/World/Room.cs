using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    public class Bench { public float x, y; }
    public class Sign { public float x, y; public string key; }
    public class Cache { public float x, y; public string id; public int amount; public bool got; public Transform tr; }
    /// <summary>Bir kez alınan eşya: dash, claw, shard (alev parçası), oil (fener yağı).</summary>
    public class Pickup { public float x, y; public string kind, id; public bool got, hidden; public Transform tr; }

    /// <summary>Boss arayüzü: odaya girince uyanır, can çubuğu gösterir.</summary>
    public interface IBoss
    {
        bool Awake { get; }
        float HpFrac { get; }
        string NameKey { get; }
        /// <summary>Giriş sinematiğinde adın altında görünen unvan.</summary>
        string SubKey { get; }
        void Wake();
    }

    /// <summary>Yüklenmiş, oynanan oda: karo verisinin kopyası, varlıklar ve görseller.</summary>
    public class Room
    {
        public readonly RoomDef Def;
        public string Id => Def.id;
        public readonly int W, H;
        public readonly float PW, PH;
        public readonly char[][] G;
        public Pal Pal => Def.pal;

        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Bench> Benches = new List<Bench>();
        public readonly List<Sign> Signs = new List<Sign>();
        public readonly List<Cache> Caches = new List<Cache>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public Enemy BossEnemy;
        public IBoss Boss => BossEnemy as IBoss;

        public readonly Transform Root;
        Transform farRoot, midRoot;
        GameObject gate;
        struct Mote { public float x, y, s, v, p; public SpriteRenderer sr; }
        readonly List<Mote> motes = new List<Mote>();

        public Room(RoomDef def)
        {
            Def = def;
            H = def.H; W = def.W;
            PW = W * Phys.T; PH = H * Phys.T;
            G = new char[H][];
            for (int y = 0; y < H; y++) G[y] = (char[])def.g[y].Clone();
            // daha önce kırılmış duvarlar açık kalır
            var items = SaveData.Current.items;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (G[y][x] == '%' && items.Contains(BreakKey(x, y))) G[y][x] = '.';
            Root = new GameObject("Room_" + def.id).transform;
            Phys.Room = this;
            BuildBackground();
            BuildTiles();
            SpawnEnts();
            BuildGate();
        }

        public void Destroy() { if (Root) Object.Destroy(Root.gameObject); }

        public bool BossDone => Def.boss != null && SaveData.Current.bosses.Contains(Def.boss);

        // ---------- varlıklar ----------
        void SpawnEnts()
        {
            var save = SaveData.Current;
            var killed = Game.I != null ? Game.I.Killed : null;
            for (int idx = 0; idx < Def.ents.Count; idx++)
            {
                var e = Def.ents[idx];
                float x = e.x * Phys.T + Phys.T / 2f, y = (e.y + 1) * Phys.T;
                string key = Def.id + ":" + idx;
                bool isFoe = e.type == "crawler" || e.type == "flyer" || e.type == "hopper" || e.type == "guard" || e.type == "spitter" || e.type == "diver";
                if (isFoe && killed != null && killed.Contains(key)) continue; // dinlenene kadar ölü kalır
                int before = Enemies.Count;
                switch (e.type)
                {
                    case "bench":
                        Benches.Add(new Bench { x = x, y = y });
                        Gfx.Spr(Root, Art.LanternPost, Color.white, Layer.Props, "post").transform.localPosition = Body.ToWorld(x, y);
                        Gfx.GlowAt(Root, x, y - 33, 70, new Color(1f, 0.75f, 0.43f, 0.32f));
                        break;
                    case "sign":
                        Signs.Add(new Sign { x = x, y = y, key = e.text });
                        Gfx.Spr(Root, Art.Sign, Color.white, Layer.Props, "sign").transform.localPosition = Body.ToWorld(x, y);
                        Gfx.GlowAt(Root, x, y - 16, 14, new Color(0.8f, 0.75f, 0.9f, 0.12f));
                        break;
                    case "cache":
                        if (save.items.Contains(e.id)) break;
                        var c = new Cache { x = x, y = y, id = e.id, amount = e.amount };
                        c.tr = new GameObject("cache").transform; c.tr.SetParent(Root, false);
                        Gfx.Spr(c.tr, Art.Crystal, Color.white, Layer.Props);
                        Gfx.GlowAt(c.tr, 0, 0, 24, new Color(1f, 0.63f, 0.24f, 0.35f));
                        Caches.Add(c);
                        break;
                    case "item":
                        if (save.items.Contains(e.id)) break;
                        var p = new Pickup { x = x, y = y, kind = e.kind, id = e.id, hidden = e.afterBoss && !BossDone };
                        p.tr = new GameObject("item_" + e.kind).transform; p.tr.SetParent(Root, false);
                        Sprite s; Color glow;
                        switch (e.kind)
                        {
                            case "claw": s = Art.ClawRune; glow = new Color(1f, 0.8f, 0.55f, 0.4f); break;
                            case "shard": s = Art.Flame; glow = new Color(1f, 0.6f, 0.25f, 0.45f); break;
                            case "oil": s = Art.OilFlask; glow = new Color(1f, 0.85f, 0.5f, 0.45f); break;
                            case "wings": s = Art.WingsIcon; glow = new Color(0.75f, 0.65f, 1f, 0.45f); break;
                            default: s = Art.DashRune; glow = new Color(0.6f, 0.82f, 1f, 0.4f); break;
                        }
                        var sr = Gfx.Spr(p.tr, s, e.kind == "shard" ? UIKit.Accent : Color.white, Layer.Props);
                        if (e.kind == "shard") sr.transform.localScale = new Vector3(0.7f, 0.7f, 1);
                        Gfx.GlowAt(p.tr, 0, 0, 36, glow);
                        p.tr.gameObject.SetActive(!p.hidden);
                        Pickups.Add(p);
                        break;
                    case "crawler": Enemies.Add(new Crawler(Root, x, y)); break;
                    case "flyer": Enemies.Add(new Flyer(Root, x, y - 8)); break;
                    case "hopper": Enemies.Add(new Hopper(Root, x, y)); break;
                    case "guard": Enemies.Add(new Guard(Root, x, y)); break;
                    case "spitter": Enemies.Add(new Spitter(Root, x, y)); break;
                    case "diver": Enemies.Add(new Diver(Root, x, y)); break;
                    case "rootmother":
                        if (BossDone) break;
                        BossEnemy = new RootMother(Root, x, y);
                        Enemies.Add(BossEnemy);
                        break;
                    case "warden":
                        if (BossDone) break;
                        BossEnemy = new Warden(Root, x, y);
                        Enemies.Add(BossEnemy);
                        break;
                    case "watcher":
                        if (BossDone) break;
                        BossEnemy = new Watcher(Root, x, y);
                        Enemies.Add(BossEnemy);
                        break;
                }
                if (isFoe && Enemies.Count > before) Enemies[Enemies.Count - 1].spawnKey = key;
            }
            // gölge: bu odada öldüysen kıvılcımların burada bekliyor
            if (save.HasShade && save.shadeRoom == Def.id)
                Enemies.Add(new Shade(Root, save.shadeX, save.shadeY));
        }

        public void RevealPickups()
        {
            foreach (var p in Pickups) if (p.hidden && !p.got) { p.hidden = false; p.tr.gameObject.SetActive(true); }
        }

        // ---------- boss kapısı ----------
        void BuildGate()
        {
            if (Def.gate.Count == 0) return;
            gate = new GameObject("gate");
            gate.transform.SetParent(Root, false);
            foreach (var c in Def.gate)
            {
                float gx = c.x * Phys.T, gy = c.y * Phys.T;
                Gfx.Rect(gate.transform, gx, gy, Phys.T, Phys.T, Pal.rock, Layer.Tiles + 1);
                for (int i = 0; i < 4; i++) Gfx.Rect(gate.transform, gx + 2 + i * 4, gy, 1.5f, Phys.T, Pal.edge, Layer.Tiles + 2);
            }
            gate.SetActive(false);
        }

        public void SetGate(bool closed)
        {
            if (Def.gate.Count == 0) return;
            foreach (var c in Def.gate) G[c.y][c.x] = closed ? '#' : '.';
            gate.SetActive(closed);
        }

        // ---------- kırılabilir duvarlar ve çöken platformlar ----------
        readonly Dictionary<Vector2Int, Transform> breakGo = new Dictionary<Vector2Int, Transform>();
        readonly Dictionary<Vector2Int, int> breakHits = new Dictionary<Vector2Int, int>();
        class Crumble { public float t = -1, back; public bool gone; public Transform tr; }
        readonly Dictionary<Vector2Int, Crumble> crumbles = new Dictionary<Vector2Int, Crumble>();

        string BreakKey(int x, int y) => "break:" + Def.id + ":" + x + ":" + y;

        /// <summary>Kılıç kutusu kırılabilir duvara değdiyse vurur; 3 vuruşta kırılır. Bir şeye değdiyse true.</summary>
        public bool HitBreakable(Box box)
        {
            int T = Phys.T;
            int x0 = Mathf.FloorToInt(box.x / T), x1 = Mathf.FloorToInt((box.x + box.w - 0.01f) / T);
            int y0 = Mathf.FloorToInt(box.y / T), y1 = Mathf.FloorToInt((box.y + box.h - 0.01f) / T);
            bool any = false;
            var game = Game.I;
            for (int ty = y0; ty <= y1; ty++)
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (Phys.TileAt(tx, ty) != '%') continue;
                    any = true;
                    var k = new Vector2Int(tx, ty);
                    breakHits.TryGetValue(k, out int hits);
                    hits++;
                    breakHits[k] = hits;
                    game.Fx.Burst(tx * T + 8, ty * T + 8, 6, Gfx.A(Pal.edge, 0.9f), 90, 0.4f, 300, 1.5f);
                    if (hits >= 3)
                    {
                        G[ty][tx] = '.';
                        if (breakGo.TryGetValue(k, out var go) && go) Object.Destroy(go.gameObject);
                        game.Fx.Burst(tx * T + 8, ty * T + 8, 18, Gfx.A(Pal.edge, 0.9f), 150, 0.7f, 400, 2.5f);
                        var items = SaveData.Current.items;
                        if (!items.Contains(BreakKey(tx, ty))) items.Add(BreakKey(tx, ty));
                        game.Play("break");
                    }
                    else if (breakGo.TryGetValue(k, out var go2) && go2) go2.localPosition = Body.ToWorld(tx * T + Random.Range(-1.2f, 1.2f), ty * T);
                }
            if (any) { game.Play("clang", 0.5f); game.Shake = Mathf.Max(game.Shake, 2); }
            return any;
        }

        /// <summary>Oyuncu çöken platforma bastı: kısa bir sallantıdan sonra düşer, 3 sn sonra geri gelir.</summary>
        public void StepOn(int tx, int ty)
        {
            if (!crumbles.TryGetValue(new Vector2Int(tx, ty), out var c) || c.gone || c.t >= 0) return;
            c.t = 0.45f;
            Game.I.Play("crumble", 0.5f);
        }

        public void TickWorld(float dt, Box player)
        {
            int T = Phys.T;
            foreach (var kv in crumbles)
            {
                var c = kv.Value; var p = kv.Key;
                if (c.t >= 0 && !c.gone)
                {
                    c.t -= dt;
                    c.tr.localPosition = Body.ToWorld(p.x * T + Random.Range(-0.8f, 0.8f), p.y * T + Random.Range(0f, 0.6f));
                    if (c.t < 0)
                    {
                        c.gone = true; c.back = 3f;
                        G[p.y][p.x] = '.';
                        c.tr.gameObject.SetActive(false);
                        Game.I.Fx.Burst(p.x * T + 8, p.y * T + 3, 10, Gfx.A(Pal.edge, 0.8f), 60, 0.6f, 400, 2);
                    }
                }
                else if (c.gone)
                {
                    c.back -= dt;
                    if (c.back <= 0 && !player.Overlaps(new Box(p.x * T, p.y * T - 4, T, T + 4)))
                    {
                        c.gone = false; c.t = -1;
                        G[p.y][p.x] = '~';
                        c.tr.gameObject.SetActive(true);
                        c.tr.localPosition = Body.ToWorld(p.x * T, p.y * T);
                    }
                }
            }
        }

        // ---------- karolar ----------
        void BuildTiles()
        {
            var tiles = new GameObject("tiles").transform; tiles.SetParent(Root, false);
            int T = Phys.T;
            // oda dışı kaya
            Gfx.Rect(tiles, -2000, -2000, PW + 4000, 2000, Pal.rock, Layer.Tiles);
            Gfx.Rect(tiles, -2000, PH, PW + 4000, 2000, Pal.rock, Layer.Tiles);
            Gfx.Rect(tiles, -2000, 0, 2000, PH, Pal.rock, Layer.Tiles);
            Gfx.Rect(tiles, PW, 0, 2000, PH, Pal.rock, Layer.Tiles);

            for (int ty = 0; ty < H; ty++)
            {
                int run = -1;
                for (int tx = 0; tx <= W; tx++)
                {
                    bool solid = tx < W && G[ty][tx] == '#';
                    if (solid && run < 0) run = tx;
                    if (!solid && run >= 0) { Gfx.Rect(tiles, run * T - 0.3f, ty * T - 0.3f, (tx - run) * T + 0.6f, T + 0.6f, Pal.rock, Layer.Tiles); run = -1; }
                    if (tx == W) break;
                    char c = G[ty][tx];
                    float x = tx * T, y = ty * T;
                    if (c == '#')
                    {
                        if (ty > 0 && G[ty - 1][tx] != '#')
                        {
                            Gfx.Rect(tiles, x, y, T, 1.5f, Pal.edge, Layer.Tiles + 1);
                            Gfx.Rect(tiles, x, y + 1.5f, T, 2f, Gfx.A(Pal.edge, 0.25f), Layer.Tiles + 1);
                        }
                        if (ty < H - 1 && G[ty + 1][tx] != '#') Gfx.Rect(tiles, x, y + T - 1, T, 1, Gfx.A(Pal.edge, 0.2f), Layer.Tiles + 1);
                        if (tx > 0 && G[ty][tx - 1] != '#') Gfx.Rect(tiles, x, y, 1, T, Gfx.A(Pal.edge, 0.3f), Layer.Tiles + 1);
                        if (tx < W - 1 && G[ty][tx + 1] != '#') Gfx.Rect(tiles, x + T - 1, y, 1, T, Gfx.A(Pal.edge, 0.3f), Layer.Tiles + 1);
                    }
                    else if (c == '=')
                    {
                        Gfx.Rect(tiles, x, y, T, 2, Pal.edge, Layer.Tiles + 1);
                        Gfx.Rect(tiles, x, y + 2, T, 3, Art.Hex("#0c0b12"), Layer.Tiles + 1);
                        if (tx == 0 || G[ty][tx - 1] != '=') Gfx.Rect(tiles, x + 1, y + 5, 2, 5, Art.Hex("#0c0b12"), Layer.Tiles + 1);
                        if (tx == W - 1 || G[ty][tx + 1] != '=') Gfx.Rect(tiles, x + T - 3, y + 5, 2, 5, Art.Hex("#0c0b12"), Layer.Tiles + 1);
                    }
                    else if (c == '^')
                    {
                        var s = Gfx.Spr(tiles, Art.Spikes, Color.white, Layer.Tiles + 1, "spikes");
                        s.transform.localPosition = Body.ToWorld(x, y);
                    }
                    else if (c == '%')
                    {
                        // kırılabilir kaya: kayaya benzer ama ince çatlakları var (dikkatli bakana ipucu)
                        var tr = new GameObject("breakable").transform; tr.SetParent(tiles, false);
                        tr.localPosition = Body.ToWorld(x, y);
                        Gfx.Rect(tr, -0.3f, -0.3f, T + 0.6f, T + 0.6f, Pal.rock, Layer.Tiles);
                        var crack = Gfx.A(Pal.edge, 0.22f);
                        Gfx.Rect(tr, 4, 3, 1, 6, crack, Layer.Tiles + 1);
                        Gfx.Rect(tr, 5, 8, 5, 1, crack, Layer.Tiles + 1);
                        Gfx.Rect(tr, 10, 8, 1, 5, crack, Layer.Tiles + 1);
                        breakGo[new Vector2Int(tx, ty)] = tr;
                    }
                    else if (c == '~')
                    {
                        // çöken platform: kırık taş parçaları
                        var tr = new GameObject("crumble").transform; tr.SetParent(tiles, false);
                        tr.localPosition = Body.ToWorld(x, y);
                        Gfx.Rect(tr, 0, 0, T, 2, Pal.edge, Layer.Tiles + 1);
                        Gfx.Rect(tr, 0, 2, 7, 5, Art.Hex("#14121a"), Layer.Tiles + 1);
                        Gfx.Rect(tr, 8, 2, 8, 4, Art.Hex("#14121a"), Layer.Tiles + 1);
                        Gfx.Rect(tr, 3, 7, 3, 2, Art.Hex("#14121a"), Layer.Tiles + 1);
                        crumbles[new Vector2Int(tx, ty)] = new Crumble { tr = tr };
                    }
                }
            }
        }

        // ---------- arka plan (paralaks) ----------
        void BuildBackground()
        {
            uint seed = 7;
            foreach (char ch in Def.id) seed = seed * 31 + ch;
            float Rnd() { seed = seed * 1664525u + 1013904223u; return seed / 4294967296f; }

            farRoot = new GameObject("far").transform; farRoot.SetParent(Root, false);
            for (float x = -300; x < PW * 0.3f + 900; x += 30 + Rnd() * 50)
            {
                float w = 14 + Rnd() * 40, h = 60 + Rnd() * 160;
                bool spire = Rnd() < 0.4f;
                Gfx.Rect(farRoot, x, 290 - h, w, h + 900, Pal.far, Layer.Far);
                if (spire)
                {
                    var s = Gfx.Spr(farRoot, Art.Spire, Pal.far, Layer.Far, "spire");
                    s.transform.localPosition = Body.ToWorld(x, 290 - h);
                    s.transform.localScale = new Vector3(w, w * 1.2f, 1);
                }
            }
            midRoot = new GameObject("mid").transform; midRoot.SetParent(Root, false);
            for (float x = -300; x < PW * 0.6f + 900; x += 90 + Rnd() * 120)
            {
                float w = 10 + Rnd() * 14;
                Gfx.Rect(midRoot, x, -600, w, PH + 1200, Pal.mid, Layer.Mid);
                float cap = Rnd() * PH;
                Gfx.Rect(midRoot, x - 4, cap, w + 8, 6, Pal.mid, Layer.Mid);
            }
            // süzülen toz: karanlığın üstünde soluk ışıltılar
            int count = Mathf.RoundToInt(PW * PH / 6000f);
            for (int i = 0; i < count; i++)
            {
                var m = new Mote { x = Rnd() * PW, y = Rnd() * PH, s = 0.5f + Rnd() * 1.2f, v = 3 + Rnd() * 8, p = Rnd() * 6.28f };
                m.sr = Gfx.Spr(Root, Art.Pixel, Gfx.A(Pal.fog, 0.22f), Layer.Motes, "mote");
                m.sr.transform.localScale = new Vector3(m.s, m.s, 1);
                motes.Add(m);
            }
        }

        /// <summary>Kameranın sol üst köşesine (oyun pikseli) göre paralaks ve süs animasyonu.</summary>
        public void Tick(float camX, float camY, float time)
        {
            farRoot.localPosition = Body.ToWorld(camX * 0.7f, camY * 0.85f);
            midRoot.localPosition = Body.ToWorld(camX * 0.4f, camY * 0.4f);
            foreach (var m in motes)
            {
                float my = (m.y - time * m.v) % PH; if (my < 0) my += PH;
                m.sr.transform.localPosition = Body.ToWorld(m.x + Mathf.Sin(time * 0.3f + m.p) * 10, my);
            }
            foreach (var c in Caches) if (!c.got) c.tr.localPosition = Body.ToWorld(c.x, c.y - 10 + Mathf.Sin(time * 2) * 1.5f);
            foreach (var p in Pickups) if (!p.got) p.tr.localPosition = Body.ToWorld(p.x, p.y - 16 + Mathf.Sin(time * 2.5f) * 3);
        }
    }
}
