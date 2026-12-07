using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    public class Pal
    {
        public Color bg1, bg2, far, mid, rock, edge, fog;
        public Pal(string bg1, string bg2, string far, string mid, string rock, string edge, string fog)
        {
            this.bg1 = Art.Hex(bg1); this.bg2 = Art.Hex(bg2); this.far = Art.Hex(far); this.mid = Art.Hex(mid);
            this.rock = Art.Hex(rock); this.edge = Art.Hex(edge); this.fog = Art.Hex(fog);
        }
    }

    /// <summary>Odadaki bir varlık. Koordinat karo cinsinden, y = üzerinde durduğu karonun bir üstü.</summary>
    public class Ent
    {
        public string type, id, text, kind;
        public float x, y;
        public int amount;
        public bool afterBoss;   // yalnızca odanın boss'u yenildiyse görünür
        public Ent(string type, float x, float y) { this.type = type; this.x = x; this.y = y; }
    }

    public class RoomDef
    {
        public string id, nameKey;
        public int wx, wy;                       // dünya konumu (karo): odalar bununla birbirine bağlanır
        public char[][] g;
        public Pal pal;
        public List<Ent> ents = new List<Ent>();
        public Dictionary<char, string> links = new Dictionary<char, string>(); // 'L','R','U','D' → oda
        public string boss;                       // varsa boss kimliği
        public List<Vector2Int> gate = new List<Vector2Int>(); // savaşta kapanan karolar
        public int W => g[0].Length;
        public int H => g.Length;
    }

    /// <summary>
    /// Dünya: odalar dünya koordinatında (karo) yan yana dizilir. Bir odanın kenarındaki açıklık,
    /// komşu odadaki açıklıkla aynı dünya karesine denk gelmeli (RoomCheck bunu doğrular).
    /// Karo kodları: '#' kaya, '=' tek yönlü platform, '^' diken, '.' boş.
    /// Zıplama ~3.3 karo yukarı, ~4 karo yana. Atılmayla ~7 karo. Pençeyle duvardan tırmanılır.
    ///
    ///                 [ Sessiz Kule (boss) ]
    ///                          ║ (pençe gerekir)
    ///   [Unutulmuş]─[Solgun Kapı]─[ Fısıltı Kavşağı ]─[ Taş Bahçe ]─[ Yankı ]─[ Pençe ]
    ///   (atılma)                                                     [ Kuyusu ] [Mağarası]
    ///                     [ Bekçinin Odası ]─[ Boğulmuş Salon ]──────[        ]
    /// </summary>
    public static class RoomDefs
    {
        static readonly Dictionary<string, RoomDef> defs = new Dictionary<string, RoomDef>();

        public static RoomDef Get(string id) { if (defs.Count == 0) Build(); return defs[id]; }
        public static IEnumerable<RoomDef> All { get { if (defs.Count == 0) Build(); return defs.Values; } }

        static char[][] Grid(int w, int h)
        {
            var g = new char[h][];
            for (int y = 0; y < h; y++) { g[y] = new char[w]; for (int x = 0; x < w; x++) g[y][x] = '.'; }
            return g;
        }
        static void Fill(char[][] g, int x0, int y0, int x1, int y1, char c)
        {
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) g[y][x] = c;
        }
        static void Border(char[][] g)
        {
            int h = g.Length, w = g[0].Length;
            Fill(g, 0, 0, w - 1, 0, '#'); Fill(g, 0, h - 1, w - 1, h - 1, '#');
            Fill(g, 0, 0, 0, h - 1, '#'); Fill(g, w - 1, 0, w - 1, h - 1, '#');
        }
        static RoomDef Add(string id, int wx, int wy, char[][] g, Pal pal)
        {
            var d = new RoomDef { id = id, nameKey = "room_" + id, wx = wx, wy = wy, g = g, pal = pal };
            defs[id] = d;
            return d;
        }
        static Ent E(string type, float x, float y) => new Ent(type, x, y);
        static Ent Item(string kind, string id, float x, float y, bool afterBoss = false) => new Ent("item", x, y) { kind = kind, id = id, afterBoss = afterBoss };
        static Ent SignE(float x, float y, string key) => new Ent("sign", x, y) { text = key };

        static readonly Pal Blue = new Pal("#070b16", "#16203a", "#0e1528", "#0a1020", "#05070d", "#5a6f9a", "#7891c8");
        static readonly Pal Teal = new Pal("#05100f", "#11302c", "#0b2220", "#071816", "#030907", "#4f9a8c", "#6ebeaa");
        static readonly Pal Violet = new Pal("#0c0714", "#261a3a", "#1a1229", "#120c1d", "#06040a", "#8a6fb0", "#aa8cd2");
        static readonly Pal Ash = new Pal("#0d0b0b", "#2a2222", "#1c1616", "#140f0f", "#070505", "#a08a7a", "#c8aa96");
        static readonly Pal Moss = new Pal("#060c07", "#16261a", "#0f1d12", "#0a150c", "#040805", "#6f9a68", "#9cc890");
        static readonly Pal Amber = new Pal("#0e0905", "#2c1d0e", "#20150a", "#160e06", "#080502", "#b08850", "#d8b080");
        static readonly Pal Ice = new Pal("#050a10", "#142233", "#0c1824", "#08111b", "#03060a", "#7fa6c8", "#a8d0f0");
        static readonly Pal Mist = new Pal("#0a0d10", "#222a30", "#161c21", "#0f1418", "#05070a", "#93a3ad", "#c4d2da");
        static readonly Pal Root = new Pal("#0d0906", "#2a1d12", "#1e150d", "#150f09", "#070402", "#a0825a", "#d4b48a");

        static void Build()
        {
            // ── Unutulmuş Oda: Solgun Kapı'nın solunda, atılmayla geçilen çukurun ardında. Alev parçası.
            {
                var g = Grid(16, 17); Border(g);
                Fill(g, 0, 15, 15, 16, '#');
                Fill(g, 15, 12, 15, 14, '.');
                Fill(g, 4, 1, 6, 3, '#'); Fill(g, 10, 1, 11, 2, '#');
                var d = Add("gizli", -16, 0, g, Amber);
                d.ents.Add(Item("shard", "shard-gizli", 5, 14));
                d.links['R'] = "giris";
            }

            // ── Solgun Kapı: başlangıç.
            {
                var g = Grid(40, 17); Border(g);
                Fill(g, 0, 15, 39, 16, '#');
                Fill(g, 0, 12, 0, 14, '.');        // sol → Unutulmuş Oda
                Fill(g, 39, 12, 39, 14, '.');      // sağ → Kavşak
                Fill(g, 5, 15, 10, 15, '^');       // atılma çukuru
                Fill(g, 20, 10, 23, 10, '=');
                Fill(g, 27, 13, 29, 14, '#');
                Fill(g, 12, 1, 13, 3, '#'); Fill(g, 30, 1, 32, 2, '#');
                var d = Add("giris", 0, 0, g, Blue);
                d.ents.Add(E("bench", 16, 14));
                d.ents.Add(SignE(13, 14, "sign_pit"));
                d.ents.Add(new Ent("cache", 2.5f, 14) { id = "giris-1", amount = 25 });
                d.ents.Add(E("crawler", 34, 14));
                d.links['L'] = "gizli"; d.links['R'] = "kavsak";
            }

            // ── Fısıltı Kavşağı: merkez. Sol, sağ ve (pençeyle) yukarı.
            {
                var g = Grid(44, 30); Border(g);
                Fill(g, 0, 28, 43, 29, '#');
                Fill(g, 0, 25, 0, 27, '.');        // sol → Solgun Kapı
                Fill(g, 43, 25, 43, 27, '.');      // sağ → Taş Bahçe
                // basamaklar → üst çıkıntı
                Fill(g, 24, 25, 28, 25, '='); Fill(g, 18, 22, 22, 22, '='); Fill(g, 24, 19, 28, 19, '=');
                Fill(g, 30, 16, 34, 16, '='); Fill(g, 24, 13, 28, 13, '=');
                Fill(g, 30, 10, 42, 10, '#');      // üst çıkıntı
                // baca: yalnızca duvar zıplamasıyla çıkılır
                Fill(g, 35, 1, 35, 6, '#'); Fill(g, 40, 1, 42, 6, '#'); // taban (7-9. satırlar) açık: bacaya girilir
                Fill(g, 36, 0, 39, 0, '.');        // yukarı → Sessiz Kule
                Fill(g, 5, 1, 7, 2, '#'); Fill(g, 15, 1, 16, 3, '#');
                var d = Add("kavsak", 40, -13, g, Blue);
                d.ents.Add(E("bench", 8, 27));
                d.ents.Add(SignE(12, 27, "sign_hub"));
                d.ents.Add(E("crawler", 20, 27));
                d.ents.Add(E("guard", 34, 27));
                d.ents.Add(E("flyer", 28, 18));
                d.ents.Add(E("flyer", 14, 8));
                d.ents.Add(E("hopper", 33, 9));
                d.links['L'] = "giris"; d.links['R'] = "koru"; d.links['U'] = "kule";
            }

            // ── Taş Bahçe: düşmanlar, iki çukur, atılmayla ulaşılan fener yağı.
            {
                var g = Grid(50, 17); Border(g);
                Fill(g, 0, 15, 49, 16, '#');
                Fill(g, 0, 12, 0, 14, '.');        // sol → Kavşak
                Fill(g, 49, 12, 49, 14, '.');      // sağ → Yankı Kuyusu
                Fill(g, 12, 15, 15, 15, '^');
                Fill(g, 30, 15, 33, 15, '^');
                Fill(g, 22, 12, 23, 14, '#');      // üstünden atlanacak taş
                Fill(g, 28, 12, 31, 12, '=');
                Fill(g, 20, 9, 27, 9, '#');        // yüksek çıkıntı
                Fill(g, 5, 9, 12, 9, '#');         // atılmayla ulaşılan çıkıntı (7 karo boşluk)
                Fill(g, 38, 1, 40, 3, '#'); Fill(g, 16, 1, 17, 2, '#');
                var d = Add("koru", 84, 0, g, Moss);
                d.ents.Add(SignE(3, 14, "sign_garden"));
                d.ents.Add(Item("oil", "oil-koru", 8, 8));
                d.ents.Add(E("hopper", 18, 14));
                d.ents.Add(E("crawler", 26, 14));
                d.ents.Add(E("guard", 41, 14));
                d.ents.Add(E("flyer", 35, 6));
                d.links['L'] = "kavsak"; d.links['R'] = "kuyu";
            }

            // ── Yankı Kuyusu: dikey. Sağ ortada Pençe Mağarası, alt solda Boğulmuş Salon.
            {
                var g = Grid(24, 40); Border(g);
                Fill(g, 0, 38, 23, 39, '#');
                Fill(g, 0, 12, 0, 14, '.');        // sol üst → Taş Bahçe
                Fill(g, 0, 15, 6, 15, '#');
                Fill(g, 23, 20, 23, 22, '.');      // sağ → Pençe Mağarası
                Fill(g, 16, 23, 23, 23, '#');
                Fill(g, 0, 35, 0, 37, '.');        // sol alt → Boğulmuş Salon
                Fill(g, 8, 17, 13, 17, '='); Fill(g, 1, 20, 6, 20, '='); Fill(g, 9, 23, 13, 23, '=');
                Fill(g, 8, 26, 13, 26, '='); Fill(g, 1, 29, 6, 29, '='); Fill(g, 8, 32, 13, 32, '=');
                Fill(g, 15, 35, 21, 35, '=');
                var d = Add("kuyu", 134, 0, g, Teal);
                d.ents.Add(E("crawler", 19, 22));
                d.ents.Add(E("flyer", 12, 28));
                d.ents.Add(E("flyer", 6, 10));
                d.ents.Add(E("hopper", 18, 37));
                d.links['L'] = "koru / salon"; d.links['R'] = "magara"; // iki sol açıklık: üstteki bahçeye, alttaki salona
            }

            // ── Pençe Mağarası: tırmanma pençesi.
            {
                var g = Grid(30, 17); Border(g);
                Fill(g, 0, 15, 29, 16, '#');
                Fill(g, 0, 12, 0, 14, '.');        // sol → Yankı Kuyusu
                Fill(g, 8, 15, 11, 15, '^');
                Fill(g, 18, 15, 21, 15, '^');
                Fill(g, 13, 12, 15, 12, '=');
                Fill(g, 12, 1, 16, 6, '#');        // alçak tavan
                Fill(g, 21, 0, 28, 0, '.');        // tavandaki geniş delik ← Rüzgâr Kemeri'nden kısayol (tek yönlü iniş)
                var d = Add("magara", 158, 8, g, Amber);
                d.ents.Add(SignE(24, 14, "sign_claw"));
                d.ents.Add(Item("claw", "claw", 27, 14));
                d.ents.Add(E("hopper", 5, 14));
                d.ents.Add(E("hopper", 15, 14));
                d.ents.Add(E("hopper", 25, 14));
                d.ents.Add(E("flyer", 20, 7));
                d.links['L'] = "kuyu";
            }

            // ── Boğulmuş Salon: boss öncesi, fener direği.
            {
                var g = Grid(50, 18); Border(g);
                Fill(g, 0, 16, 49, 17, '#');
                Fill(g, 0, 13, 0, 15, '.');        // sol → Bekçinin Odası
                Fill(g, 49, 13, 49, 15, '.');      // sağ → Yankı Kuyusu
                Fill(g, 18, 16, 21, 16, '^');
                Fill(g, 28, 16, 33, 16, '^');
                Fill(g, 30, 13, 31, 13, '=');
                Fill(g, 9, 10, 12, 10, '='); Fill(g, 14, 7, 17, 7, '=');
                Fill(g, 22, 1, 24, 2, '#'); Fill(g, 41, 1, 42, 3, '#');
                var d = Add("salon", 84, 22, g, Violet);
                d.ents.Add(E("bench", 40, 15));
                d.ents.Add(SignE(4, 15, "sign_warden"));
                d.ents.Add(E("guard", 24, 15));
                d.ents.Add(E("hopper", 10, 15));
                d.ents.Add(E("flyer", 20, 8));
                d.ents.Add(E("flyer", 35, 7));
                d.links['L'] = "bekci"; d.links['R'] = "kuyu";
            }

            // ── Bekçinin Odası: ilk boss. Yenilince Atılma.
            {
                var g = Grid(32, 18); Border(g);
                Fill(g, 0, 16, 31, 17, '#');
                Fill(g, 31, 13, 31, 15, '.');      // sağ → Boğulmuş Salon (savaşta kapanır)
                Fill(g, 6, 11, 9, 11, '='); Fill(g, 22, 11, 25, 11, '=');
                Fill(g, 14, 1, 17, 2, '#');
                var d = Add("bekci", 52, 22, g, Ash);
                d.boss = "warden";
                for (int y = 13; y <= 15; y++) d.gate.Add(new Vector2Int(31, y));
                d.ents.Add(E("warden", 9, 15));
                d.ents.Add(Item("dash", "dash", 16, 15, afterBoss: true));
                d.links['R'] = "salon";
            }

            // ── Sessiz Kule: kavşaktaki bacadan tırmanılır. İkinci boss: Kule Gözcüsü.
            {
                var g = Grid(32, 40); Border(g);
                Fill(g, 0, 30, 31, 39, '#');
                Fill(g, 4, 30, 7, 39, '.');        // baca (aşağı → Kavşak)
                // 3 satır arayla basamaklar: boss savaşında hareket alanı
                Fill(g, 12, 27, 17, 27, '=');
                Fill(g, 6, 24, 10, 24, '='); Fill(g, 19, 24, 23, 24, '=');
                Fill(g, 12, 21, 17, 21, '=');
                Fill(g, 5, 18, 9, 18, '='); Fill(g, 20, 18, 24, 18, '=');
                Fill(g, 12, 15, 17, 15, '=');
                Fill(g, 5, 12, 9, 12, '='); Fill(g, 20, 12, 24, 12, '=');
                Fill(g, 10, 10, 12, 10, '=');
                Fill(g, 13, 7, 18, 7, '#');        // tepe: ödüller
                Fill(g, 31, 1, 31, 3, '.');        // sağ üst → Sisli Köprüler (çift zıplama gerekir)
                Fill(g, 26, 4, 31, 4, '#');        // ödül platformundan 7 karo: atılmayla değil, ancak kanatla
                var d = Add("kule", 72, -53, g, Ice);
                d.boss = "watcher";
                for (int x = 4; x <= 7; x++) d.gate.Add(new Vector2Int(x, 30));
                d.ents.Add(E("watcher", 16, 14));
                d.ents.Add(E("bench", 26, 29));
                d.ents.Add(SignE(7, 11, "sign_spire"));
                d.ents.Add(Item("shard", "shard-kule", 13.5f, 6, afterBoss: true));
                d.ents.Add(Item("wings", "wings", 15.5f, 6, afterBoss: true));
                d.ents.Add(Item("oil", "oil-kule", 17.5f, 6, afterBoss: true));
                d.links['D'] = "kavsak"; d.links['R'] = "kopru";
            }

            // ── Sisli Köprüler: uçurum üstünde çürük köprüler. Düşen, dibe gider (dipsiz).
            {
                var g = Grid(64, 22); Border(g);
                Fill(g, 1, 21, 62, 21, '.');       // dipsiz uçurum
                Fill(g, 0, 8, 0, 10, '.');         // sol → Sessiz Kule
                Fill(g, 0, 11, 6, 11, '#');        // giriş çıkıntısı
                Fill(g, 10, 11, 17, 11, '#');      // köprü A
                Fill(g, 13, 12, 14, 21, '#');      // A'nın ayağı
                Fill(g, 21, 10, 22, 10, '~');      // çöken taşlar
                Fill(g, 26, 9, 27, 9, '~');
                Fill(g, 31, 10, 38, 10, '#');      // köprü B
                Fill(g, 34, 11, 35, 21, '#');
                Fill(g, 46, 10, 52, 10, '#');      // köprü C (7 karo boşluk: kanat ya da atılma)
                Fill(g, 49, 11, 50, 21, '#');
                Fill(g, 55, 9, 56, 9, '~');
                Fill(g, 58, 11, 63, 11, '#');      // çıkış çıkıntısı
                Fill(g, 63, 8, 63, 10, '.');       // sağ → Rüzgâr Kemeri
                // gizli oda: tavandan sarkan kaya kütlesinin içinde, çatlak duvarın ardında
                Fill(g, 10, 1, 17, 7, '#');
                Fill(g, 12, 4, 16, 6, '.');
                Fill(g, 11, 5, 11, 6, '%');
                Fill(g, 10, 5, 10, 6, '.');
                Fill(g, 7, 7, 9, 7, '=');          // gizli odanın eşiği (kanatla ulaşılır)
                Fill(g, 26, 1, 28, 2, '#'); Fill(g, 41, 1, 44, 3, '#');
                var d = Add("kopru", 104, -60, g, Mist);
                d.ents.Add(SignE(3, 10, "sign_bridges"));
                d.ents.Add(Item("shard", "shard-kopru", 14, 6));
                d.ents.Add(E("spitter", 36, 9));
                d.ents.Add(E("diver", 24, 5));
                d.ents.Add(E("diver", 43, 6));
                d.ents.Add(E("diver", 54, 5));
                d.ents.Add(E("hopper", 49, 9));
                d.links['L'] = "kule"; d.links['R'] = "kemer";
            }

            // ── Rüzgâr Kemeri: dikey. Boss öncesi fener direği. Dipteki dar baca Pençe Mağarası'na iner.
            {
                var g = Grid(24, 71);
                Fill(g, 0, 0, 23, 70, '#');
                Fill(g, 1, 1, 22, 29, '.');
                Fill(g, 0, 11, 0, 13, '.');        // sol → Sisli Köprüler
                Fill(g, 1, 14, 5, 14, '#');
                Fill(g, 23, 2, 23, 4, '.');        // sağ üst → Kökün Yatağı
                Fill(g, 18, 5, 22, 5, '#');
                Fill(g, 3, 27, 7, 27, '='); Fill(g, 9, 24, 13, 24, '='); Fill(g, 3, 21, 7, 21, '=');
                Fill(g, 9, 18, 13, 18, '='); Fill(g, 7, 15, 10, 15, '=');
                Fill(g, 8, 11, 12, 11, '='); Fill(g, 14, 8, 18, 8, '=');
                Fill(g, 11, 30, 18, 70, '.');      // geniş kuyu → Pençe Mağarası (tek yönlü iniş: duvarlar zıplamaya fazla uzak)
                var d = Add("kemer", 168, -63, g, Mist);
                d.ents.Add(E("bench", 3, 13));
                d.ents.Add(SignE(20, 29, "sign_arch"));
                d.ents.Add(E("spitter", 11, 23));
                d.ents.Add(E("diver", 6, 2));
                d.ents.Add(E("diver", 17, 10));
                d.ents.Add(E("flyer", 18, 20));
                d.links['L'] = "kopru"; d.links['R'] = "kok"; d.links['D'] = "magara";
            }

            // ── Kökün Yatağı: üçüncü boss, Kök Ana.
            {
                var g = Grid(40, 22); Border(g);
                Fill(g, 0, 19, 39, 21, '#');
                Fill(g, 0, 8, 0, 10, '.');         // sol → Rüzgâr Kemeri (savaşta kapanır)
                Fill(g, 1, 11, 5, 11, '#');
                Fill(g, 3, 16, 6, 16, '='); Fill(g, 7, 13, 10, 13, '=');
                Fill(g, 17, 14, 21, 14, '='); Fill(g, 29, 14, 33, 14, '='); // kök dikenlerinden kaçış
                Fill(g, 14, 1, 16, 2, '#'); Fill(g, 27, 1, 29, 3, '#');
                var d = Add("kok", 192, -69, g, Root);
                d.boss = "rootmother";
                for (int y = 8; y <= 10; y++) d.gate.Add(new Vector2Int(0, y));
                d.ents.Add(E("rootmother", 24, 18));
                d.ents.Add(SignE(36, 18, "sign_heart"));
                d.ents.Add(Item("shard", "shard-kok", 31, 18, afterBoss: true));
                d.ents.Add(new Ent("cache", 34, 18) { id = "kok-cache", amount = 60 });
                d.links['L'] = "kemer";
            }
        }
    }
}
