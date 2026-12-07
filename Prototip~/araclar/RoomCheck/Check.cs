using System;
using System.Collections.Generic;
using System.Linq;
using Fenerci;

namespace UnityEngine
{
    public struct Color { public float r, g, b, a; }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
}
namespace Fenerci
{
    public static class Art { public static UnityEngine.Color Hex(string h) => default; }
}

/// <summary>
/// Dünya doğrulayıcı: kapı hizası, çakışma, zemindeki varlıklar, boss kapıları ve kaba erişilebilirlik.
/// Karolar: '#' kaya, '%' kırılabilir (vurarak geçilir), '=' tek yönlü, '~' çöken, '^' diken.
/// </summary>
static class Check
{
    static int errors;
    static void Err(string s) { errors++; Console.WriteLine("HATA: " + s); }
    static bool FloorC(char c) => c == '#' || c == '=' || c == '~' || c == '%';

    static void Main()
    {
        var rooms = RoomDefs.All.ToList();
        Console.WriteLine($"{rooms.Count} oda");

        for (int i = 0; i < rooms.Count; i++)
            for (int j = i + 1; j < rooms.Count; j++)
            {
                var a = rooms[i]; var b = rooms[j];
                if (a.wx < b.wx + b.W && a.wx + a.W > b.wx && a.wy < b.wy + b.H && a.wy + a.H > b.wy)
                    Err($"{a.id} ile {b.id} üst üste biniyor");
            }

        RoomDef At(int x, int y) => rooms.FirstOrDefault(r => x >= r.wx && x < r.wx + r.W && y >= r.wy && y < r.wy + r.H);
        char TileW(int x, int y) { var r = At(x, y); return r == null ? '#' : r.g[y - r.wy][x - r.wx]; }
        char TileOrVoid(int x, int y) { var r = At(x, y); return r == null ? 'V' : r.g[y - r.wy][x - r.wx]; }

        foreach (var r in rooms)
        {
            var doors = new Dictionary<string, int>();
            int pits = 0;
            for (int y = 0; y < r.H; y++)
                for (int x = 0; x < r.W; x++)
                {
                    bool border = x == 0 || y == 0 || x == r.W - 1 || y == r.H - 1;
                    if (!border || r.g[y][x] == '#') continue;
                    int ox = x, oy = y;
                    if (x == 0) ox = -1; else if (x == r.W - 1) ox = r.W;
                    else if (y == 0) oy = -1; else oy = r.H;
                    int wx = r.wx + ox, wy = r.wy + oy;
                    var t = At(wx, wy);
                    if (t == null)
                    {
                        if (y == r.H - 1 && x > 0 && x < r.W - 1) { pits++; continue; } // alttaki açıklık: dipsiz uçurum
                        Err($"{r.id} ({x},{y}) açıklığı boşluğa çıkıyor"); continue;
                    }
                    if (TileW(wx, wy) == '#') Err($"{r.id} ({x},{y}) açıklığı {t.id} içinde kayaya çıkıyor");
                    doors[t.id] = doors.TryGetValue(t.id, out var c) ? c + 1 : 1;
                }
            Console.WriteLine($"  {r.id,-7} ({r.wx},{r.wy}) {r.W}x{r.H} → " + string.Join(", ", doors.Select(kv => $"{kv.Key}[{kv.Value}]")) + (pits > 0 ? $"  (uçurum {pits})" : ""));
        }

        var flying = new HashSet<string> { "flyer", "watcher", "diver" };
        foreach (var r in rooms)
            foreach (var e in r.ents)
            {
                int x = (int)Math.Floor(e.x), y = (int)Math.Floor(e.y);
                if (x < 0 || y < 0 || x >= r.W || y + 1 >= r.H) { Err($"{r.id} {e.type} oda dışında ({e.x},{e.y})"); continue; }
                if (r.g[y][x] == '#') Err($"{r.id} {e.type} kayanın içinde ({e.x},{e.y})");
                if (flying.Contains(e.type)) continue;
                char below = r.g[y + 1][x];
                if (!FloorC(below)) Err($"{r.id} {e.type} havada ({e.x},{e.y}), altı '{below}'");
                if (y - 1 >= 0 && r.g[y - 1][x] == '#') Err($"{r.id} {e.type} için baş üstü dar ({e.x},{e.y})");
            }

        foreach (var r in rooms)
            foreach (var g in r.gate)
                if (r.g[g.y][g.x] == '#') Err($"{r.id} boss kapısı ({g.x},{g.y}) zaten kaya");

        // erişilebilirlik: yetenek kombinasyonları (atılma, pençe, kanat)
        var combos = new[] { (false, false, false), (true, false, false), (true, true, false), (true, false, true), (true, true, true) };
        foreach (var (dash, claw, wings) in combos)
        {
            var seen = Reach(rooms, At, TileOrVoid, dash, claw, wings);
            Console.WriteLine($"  atılma={(dash ? 1 : 0)} pençe={(claw ? 1 : 0)} kanat={(wings ? 1 : 0)}: {seen.Count} oda → {string.Join(" ", seen.OrderBy(s => s))}");
        }

        Console.WriteLine(errors == 0 ? "SONUÇ: hata yok" : $"SONUÇ: {errors} hata");
    }

    /// <summary>
    /// Kaba erişilebilirlik (yaklaşık): durulabilir karolar arasında yürüme, düşme, zıplama.
    /// Zıplama 3 yukarı / 5 fark yana; atılma 8; kanat 6 yukarı / 9 yana. Pençe: duvar boyunca tırmanma.
    /// Kırılabilir duvarlar geçilebilir sayılır. Dipsiz uçurum ('V') ölümdür.
    /// </summary>
    static HashSet<string> Reach(List<RoomDef> rooms, Func<int, int, RoomDef> At, Func<int, int, char> T, bool dash, bool claw, bool wings)
    {
        bool Empty(int x, int y) { char c = T(x, y); return c != '#' && c != 'V'; }
        bool Stand(int x, int y) => Empty(x, y) && Empty(x, y - 1) && T(x, y) != '^' && FloorC(T(x, y + 1)) && T(x, y + 1) != '%' || (Empty(x, y) && Empty(x, y - 1) && T(x, y + 1) == '%');
        var start = (x: 16, y: 14);
        var q = new Queue<(int x, int y)>(); var vis = new HashSet<(int, int)>();
        var parent = new Dictionary<(int, int), (int, int)>();
        var cur = start;
        q.Enqueue(start); vis.Add(start);
        int reachX = wings ? 9 : dash ? 8 : 5;
        int up = wings ? 6 : 3;
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            cur = (x, y);
            void Push(int nx, int ny) { if (Stand(nx, ny) && vis.Add((nx, ny))) { q.Enqueue((nx, ny)); parent[(nx, ny)] = cur; } }
            for (int dx = -reachX; dx <= reachX; dx++)
                for (int dy = -up; dy <= 14; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx, ny = y + dy;
                    if (!Stand(nx, ny)) continue;
                    int top = Math.Min(y, ny);
                    bool clear = true;
                    for (int yy = top - 1; yy <= y && clear; yy++) if (!Empty(x, yy)) clear = false;
                    for (int xx = Math.Min(x, nx); xx <= Math.Max(x, nx) && clear; xx++) if (!Empty(xx, top - 1) || !Empty(xx, top)) clear = false;
                    for (int yy = top - 1; yy <= ny && clear; yy++) if (!Empty(nx, yy)) clear = false;
                    // yükselirken yatay menzil daralır (atılmayla ~6 karo fark; fizik hesabı: 3 karo yükselip ~100 px)
                    int lim = dy < 0 ? (wings ? 9 : dash ? 6 : 4) : dy > 0 ? reachX + dy / 2 : reachX;
                    if (clear && Math.Abs(dx) > lim) clear = false;
                    if (clear) Push(nx, ny);
                }
            foreach (int sx in new[] { x - 1, x + 1 })
                if (Empty(sx, y) && Empty(sx, y - 1))
                    for (int yy = y + 1; yy < y + 90; yy++) { if (T(sx, yy + 1) == 'V') break; if (!Empty(sx, yy + 1) || FloorC(T(sx, yy + 1))) { Push(sx, yy); break; } }
            // pençe: duvar zıplaması duvardan uzağa iter; tek duvara tırmanılamaz.
            // Karşıda 5 karo içinde ikinci bir duvar (baca) ya da kanat gerekir.
            if (claw)
                for (int yy = y - 1; yy > y - 80; yy--)
                {
                    if (!Empty(x, yy - 1)) break;
                    bool wl = !Empty(x - 1, yy), wr = !Empty(x + 1, yy);
                    bool oppR = false, oppL = false;
                    for (int k = 1; k <= 5; k++) { if (!Empty(x + k, yy)) oppR = true; if (!Empty(x - k, yy)) oppL = true; }
                    bool climb = (wl && oppR) || (wr && oppL) || (wings && (wl || wr));
                    for (int ex = -5; ex <= 5; ex++) Push(x + ex, yy);
                    if (!climb && yy < y - up) break;
                }
        }
        var trace = Environment.GetEnvironmentVariable("TRACE_ROOM");
        if (!string.IsNullOrEmpty(trace) && dash && claw && !wings)
        {
            var hit = vis.FirstOrDefault(p => At(p.Item1, p.Item2)?.id == trace);
            if (vis.Contains(hit) && At(hit.Item1, hit.Item2)?.id == trace)
            {
                var path = new List<(int, int)>();
                for (var p = hit; ; p = parent[p]) { path.Add(p); if (!parent.ContainsKey(p)) break; }
                path.Reverse();
                Console.WriteLine($"    iz → {trace}:");
                foreach (var p in path.Skip(Math.Max(0, path.Count - 14)))
                {
                    var rr = At(p.Item1, p.Item2);
                    Console.WriteLine($"      {rr?.id} yerel ({p.Item1 - rr?.wx},{p.Item2 - rr?.wy})");
                }
            }
        }
        return new HashSet<string>(vis.Select(p => At(p.Item1, p.Item2)?.id).Where(s => s != null));
    }
}
