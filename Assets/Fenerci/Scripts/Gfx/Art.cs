using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>
    /// Bütün görseller çalışma anında kodla çizilir. Koordinatlar oyun pikseli (1 karo = 16 px),
    /// y aşağı doğru artar. Sprite'ların 1 birimi = 16 oyun pikseli.
    /// </summary>
    public static class Art
    {
        public const float PPU = 16f;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        // ---------- küçük rasterleştirici ----------
        public class Raster
        {
            public readonly int W, H, S;  // W,H oyun pikseli; S ölçek (doku pikseli / oyun pikseli)
            readonly Color[] px;
            public Raster(int w, int h, int s) { W = w; H = h; S = s; px = new Color[w * s * h * s]; }

            /// <summary>Şekli 2x2 örnekleyerek kenar yumuşatmalı çizer.</summary>
            public void Shape(Color c, Func<float, float, bool> inside)
            {
                int tw = W * S, th = H * S;
                for (int ty = 0; ty < th; ty++)
                    for (int tx = 0; tx < tw; tx++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < 2; sy++)
                            for (int sx = 0; sx < 2; sx++)
                                if (inside((tx + 0.25f + sx * 0.5f) / S, (ty + 0.25f + sy * 0.5f) / S)) hits++;
                        if (hits == 0) continue;
                        float a = c.a * hits / 4f;
                        int i = (th - 1 - ty) * tw + tx; // doku y yukarı
                        Color d = px[i];
                        float oa = a + d.a * (1 - a);
                        if (oa <= 0) continue;
                        px[i] = new Color((c.r * a + d.r * d.a * (1 - a)) / oa, (c.g * a + d.g * d.a * (1 - a)) / oa, (c.b * a + d.b * d.a * (1 - a)) / oa, oa);
                    }
            }
            public void Rect(Color c, float x, float y, float w, float h) => Shape(c, (u, v) => u >= x && u < x + w && v >= y && v < y + h);
            public void Ellipse(Color c, float cx, float cy, float rx, float ry) =>
                Shape(c, (u, v) => { float a = (u - cx) / rx, b = (v - cy) / ry; return a * a + b * b <= 1f; });
            public void Poly(Color c, params Vector2[] p) => Shape(c, (u, v) => InPoly(p, u, v));

            public Sprite ToSprite(string name, float pivotX, float pivotY)
            {
                var tex = new Texture2D(W * S, H * S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = name };
                tex.SetPixels(px);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, W * S, H * S), new Vector2(pivotX / W, 1f - pivotY / H), PPU * S);
            }
        }

        static bool InPoly(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (((p[i].y > y) != (p[j].y > y)) && (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
            return c;
        }

        static List<Vector2> Quad(List<Vector2> pts, Vector2 a, Vector2 ctrl, Vector2 b, int n = 8)
        {
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                pts.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * ctrl + t * t * b);
            }
            return pts;
        }

        static Sprite Get(string key, Func<Sprite> make)
        {
            if (!cache.TryGetValue(key, out var s) || s == null) { s = make(); cache[key] = s; }
            return s;
        }

        // ---------- temel şekiller ----------
        /// <summary>1x1 oyun pikseli beyaz kare, pivot ortada. Ölçek = piksel boyutu.</summary>
        public static Sprite Pixel => Get("pixel", () =>
        {
            var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
            var c = new Color[16]; for (int i = 0; i < 16; i++) c[i] = Color.white;
            tex.SetPixels(c); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f * PPU);
        });

        /// <summary>1x1 piksel, pivot sol üst. Dikdörtgen çizimleri için.</summary>
        public static Sprite PixelTL => Get("pixeltl", () =>
        {
            var tex = new Texture2D(4, 4) { filterMode = FilterMode.Point };
            var c = new Color[16]; for (int i = 0; i < 16; i++) c[i] = Color.white;
            tex.SetPixels(c); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0f, 1f), 4f * PPU);
        });

        /// <summary>Çapı 1 oyun pikseli olan daire (ölçek = çap).</summary>
        public static Sprite Circle => Get("circle", () =>
        {
            var r = new Raster(16, 16, 4);
            r.Ellipse(Color.white, 8, 8, 7.8f, 7.8f);
            var s = r.ToSprite("circle", 8, 8);
            return Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), 64f * PPU); // 64 doku pikseli = 1 oyun pikseli
        });

        /// <summary>Yumuşak ışık hâlesi. Yarıçapı 1 oyun pikseli (ölçek = yarıçap).</summary>
        public static Sprite Glow => Get("glow", () =>
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var c = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1 - d); a *= a;
                    c[y * N + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(c); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N / 2f * PPU);
        });

        /// <summary>
        /// Karanlık katmanı: ortası şeffaf, dışı simsiyah. Kenar uzunluğu 1600 oyun pikseli.
        /// </summary>
        public static Sprite Darkness => Get("dark", () =>
        {
            const int N = 512; const float side = 1600f;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var c = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = ((x + 0.5f) / N - 0.5f) * side, dy = ((y + 0.5f) / N - 0.5f) * side;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    // 26 px'e kadar tam aydınlık, 150 px'te simsiyah (yumuşak geçiş)
                    float t = Mathf.Clamp01((d - 26f) / 124f);
                    c[y * N + x] = new Color(0, 0, 0, t * t * (3f - 2f * t));
                }
            tex.SetPixels(c); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N / side * PPU);
        });

        /// <summary>Dikey geçiş: üst = beyaz şeffaf, alt = beyaz opak. 1x1 piksel boyutunda.</summary>
        public static Sprite VGradient => Get("vgrad", () =>
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var c = new Color[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) c[y * 64 + x] = new Color(1, 1, 1, 1f - y / 63f);
            tex.SetPixels(c); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f * PPU);
        });

        /// <summary>Kenarları karartan vinyet. 1x1 piksel boyutunda.</summary>
        public static Sprite Vignette => Get("vignette", () =>
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var c = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2 - 1, dy = (y + 0.5f) / N * 2 - 1;
                    float d = Mathf.Sqrt(dx * dx * 0.6f + dy * dy);
                    c[y * N + x] = new Color(0, 0, 0, Mathf.Clamp01((d - 0.55f) / 0.6f) * 0.6f);
                }
            tex.SetPixels(c); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N * PPU);
        });

        /// <summary>Kule sivrisi: 1x1 piksel üçgen, pivot sol alt.</summary>
        public static Sprite Spire => Get("spire", () =>
        {
            var r = new Raster(16, 16, 2);
            r.Poly(Color.white, new Vector2(0, 16), new Vector2(8, 0), new Vector2(16, 16));
            var s = r.ToSprite("spire", 0, 16);
            return Sprite.Create(s.texture, s.rect, new Vector2(0f, 0f), 32f * PPU);
        });

        public static Sprite Spikes => Get("spikes", () =>
        {
            var r = new Raster(16, 16, 4);
            var col = Hex("#b9bfd3");
            for (int i = 0; i < 4; i++) r.Poly(col, new Vector2(i * 4, 16), new Vector2(i * 4 + 2, 5), new Vector2(i * 4 + 4, 16));
            return r.ToSprite("spikes", 0, 0);
        });

        // ---------- karakterler ----------
        /// <summary>Fenerci: pelerinli, başlıklı küçük figür. Pivot ayak ortası. Elinde fener yok (ayrı çizilir).</summary>
        public static Sprite Player => Get("player", () =>
        {
            var r = new Raster(20, 26, 4);
            float ox = 10, oy = 25; // ayak ortası
            Vector2 P(float x, float y) => new Vector2(ox + x, oy + y);
            var cloak = new List<Vector2> { P(-6, -3) };
            Quad(cloak, P(-6, -3), P(-6, -12), P(-1, -14));
            Quad(cloak, P(-1, -14), P(5, -13), P(6, -9));
            cloak.Add(P(5, -3));
            r.Poly(Hex("#1d2236"), cloak.ToArray());
            r.Shape(Hex("#262c45"), (u, v) => { float a = (u - ox) / 6.5f, b = (v - (oy - 17)) / 6.5f; return v <= oy - 17 && a * a + b * b <= 1; });
            r.Ellipse(Hex("#ebe5d6"), ox + 1, oy - 16.5f, 4.5f, 5f);
            r.Ellipse(Hex("#0a0b12"), ox + 0, oy - 16.5f, 1f, 1.8f);
            r.Ellipse(Hex("#0a0b12"), ox + 3, oy - 16.5f, 1f, 1.8f);
            return r.ToSprite("player", ox, oy);
        });

        public static Sprite Lantern => Get("lantern", () =>
        {
            var r = new Raster(8, 8, 4);
            r.Poly(Hex("#3a3346"), new Vector2(0, 4.6f), new Vector2(5, 1.6f), new Vector2(5.4f, 2.3f), new Vector2(0.4f, 5.3f));
            r.Rect(Hex("#ffbe6b"), 4.2f, 1.5f, 3, 4);
            return r.ToSprite("lantern", 0, 5);
        });

        public static Sprite Crawler => Get("crawler", () =>
        {
            var r = new Raster(18, 12, 4);
            float ox = 9, oy = 11;
            r.Ellipse(Hex("#15131d"), ox, oy - 5, 8, 5);
            r.Shape(Hex("#8d90a8"), (u, v) => { float a = (u - (ox - 1)) / 6.5f, b = (v - (oy - 7)) / 3.5f; return v <= oy - 7 && a * a + b * b <= 1; });
            r.Rect(Hex("#ff9a3c"), ox + 5, oy - 6, 2, 2);
            return r.ToSprite("crawler", ox, oy);
        });

        public static Sprite FlyerBody => Get("flyer", () =>
        {
            var r = new Raster(14, 14, 4);
            r.Ellipse(Hex("#120f1b"), 7, 7, 6, 6);
            r.Ellipse(Hex("#e8f6ff"), 9, 6, 2, 2);
            return r.ToSprite("flyer", 7, 7);
        });

        public static Sprite Wing => Get("wing", () =>
        {
            var r = new Raster(12, 6, 4);
            r.Ellipse(Hex("#1a1626"), 6, 3, 5.8f, 2.6f);
            return r.ToSprite("wing", 1, 3);
        });

        /// <summary>Solgun Bekçi: soluk zırh plakalı iri, kambur bir böcek-muhafız. Pivot ayak ortası.</summary>
        public static Sprite Warden => Get("warden", () =>
        {
            var r = new Raster(48, 36, 4);
            float ox = 24, oy = 35;
            // bacaklar
            for (int i = -2; i <= 2; i++) r.Poly(Hex("#0b0a10"), new Vector2(ox + i * 7 - 1, oy - 8), new Vector2(ox + i * 7 + 2, oy - 8), new Vector2(ox + i * 7 + 1 + i, oy), new Vector2(ox + i * 7 - 1 + i, oy));
            // gövde
            r.Ellipse(Hex("#13111b"), ox, oy - 14, 20, 12);
            // zırh plakaları
            r.Shape(Hex("#a7a9bd"), (u, v) => { float a = (u - (ox - 2)) / 17f, b = (v - (oy - 16)) / 11f; return v <= oy - 16 && a * a + b * b <= 1; });
            r.Shape(Hex("#7d8096"), (u, v) => { float a = (u - (ox - 2)) / 17f, b = (v - (oy - 16)) / 11f; return v <= oy - 16 && a * a + b * b <= 1 && ((int)((u - ox + 40) / 6) % 2 == 0); });
            // baş ve kıskaçlar
            r.Ellipse(Hex("#13111b"), ox + 17, oy - 12, 7, 6);
            r.Poly(Hex("#cfd1de"), new Vector2(ox + 21, oy - 9), new Vector2(ox + 28, oy - 6), new Vector2(ox + 22, oy - 5));
            r.Poly(Hex("#cfd1de"), new Vector2(ox + 21, oy - 14), new Vector2(ox + 29, oy - 17), new Vector2(ox + 23, oy - 12));
            return r.ToSprite("warden", ox, oy);
        });

        public static Sprite Katana => Get("katana", () =>
        {
            var r = new Raster(34, 6, 4);
            float oy = 3;
            r.Rect(Hex("#2b2430"), 0, oy - 1.2f, 7, 2.4f);
            r.Rect(Hex("#c9a86a"), 7, oy - 2.5f, 1.5f, 5);
            var blade = new List<Vector2> { new Vector2(8.5f, oy - 1) };
            Quad(blade, new Vector2(8.5f, oy - 1), new Vector2(18, oy - 1.8f), new Vector2(30, oy - 0.6f));
            blade.Add(new Vector2(32, oy + 0.4f));
            Quad(blade, new Vector2(32, oy + 0.4f), new Vector2(18, oy + 0.6f), new Vector2(8.5f, oy + 1));
            r.Poly(Hex("#e9eef5"), blade.ToArray());
            r.Rect(Color.white, 10, oy - 1.1f, 18, 0.6f);
            return r.ToSprite("katana", 0, oy);
        });

        /// <summary>Katana izinin bir dilimi: ince, uca doğru kalınlaşan beyaz kama.</summary>
        public static Sprite TrailSlice => Get("trail", () =>
        {
            var r = new Raster(34, 6, 4);
            r.Poly(Color.white, new Vector2(18, 3), new Vector2(32, 1.4f), new Vector2(33, 3), new Vector2(32, 4.6f));
            return r.ToSprite("trail", 0, 3);
        });

        // ---------- dünya nesneleri ----------
        public static Sprite LanternPost => Get("post", () =>
        {
            var r = new Raster(26, 40, 4);
            float ox = 13, oy = 39;
            var dark = Hex("#1a1a22");
            r.Rect(dark, ox - 1.5f, oy - 30, 3, 30);
            r.Rect(dark, ox - 12, oy - 5, 24, 3);
            r.Rect(dark, ox - 10, oy - 2, 2, 2); r.Rect(dark, ox + 8, oy - 2, 2, 2);
            r.Rect(Hex("#ffcf7a"), ox - 3, oy - 37, 6, 7);
            return r.ToSprite("post", ox, oy);
        });

        public static Sprite Sign => Get("sign", () =>
        {
            var r = new Raster(18, 22, 4);
            float ox = 9, oy = 21;
            var c = Hex("#2a2430");
            r.Rect(c, ox - 1, oy - 14, 2, 14);
            r.Rect(c, ox - 8, oy - 20, 16, 9);
            r.Rect(Hex("#6b6378"), ox - 6, oy - 17, 12, 1);
            r.Rect(Hex("#6b6378"), ox - 6, oy - 14, 9, 1);
            return r.ToSprite("sign", ox, oy);
        });

        public static Sprite Crystal => Get("crystal", () =>
        {
            var r = new Raster(10, 14, 4);
            r.Poly(Hex("#ffb25a"), new Vector2(5, 1), new Vector2(9, 7), new Vector2(5, 13), new Vector2(1, 7));
            r.Poly(Hex("#ffd9a0"), new Vector2(5, 1), new Vector2(7, 7), new Vector2(5, 7));
            return r.ToSprite("crystal", 5, 7);
        });

        public static Sprite DashRune => Get("rune", () =>
        {
            var r = new Raster(18, 18, 4);
            var c = Hex("#cfeaff");
            r.Shape(c, (u, v) => { float d = Mathf.Sqrt((u - 9) * (u - 9) + (v - 9) * (v - 9)); return d <= 8 && d >= 6.6f; });
            r.Poly(c, new Vector2(4, 5.5f), new Vector2(9, 9), new Vector2(4, 12.5f), new Vector2(5, 9));
            r.Poly(c, new Vector2(9, 5.5f), new Vector2(14, 9), new Vector2(9, 12.5f), new Vector2(10, 9));
            return r.ToSprite("rune", 9, 9);
        });

        /// <summary>Can göstergesi: küçük fener alevi.</summary>
        public static Sprite Flame => Get("flame", () =>
        {
            var r = new Raster(16, 22, 4);
            var outer = new List<Vector2> { new Vector2(8, 1) };
            Quad(outer, new Vector2(8, 1), new Vector2(15, 11), new Vector2(13, 16));
            Quad(outer, new Vector2(13, 16), new Vector2(8, 23), new Vector2(3, 16));
            Quad(outer, new Vector2(3, 16), new Vector2(1, 11), new Vector2(8, 1));
            r.Poly(Color.white, outer.ToArray());
            return r.ToSprite("flame", 8, 11);
        });

        public static Sprite FlameCore => Get("flamecore", () =>
        {
            var r = new Raster(16, 22, 4);
            var inner = new List<Vector2> { new Vector2(8, 8) };
            Quad(inner, new Vector2(8, 8), new Vector2(12, 14), new Vector2(11, 17));
            Quad(inner, new Vector2(11, 17), new Vector2(8, 20), new Vector2(5, 17));
            Quad(inner, new Vector2(5, 17), new Vector2(4, 14), new Vector2(8, 8));
            r.Poly(Color.white, inner.ToArray());
            return r.ToSprite("flamecore", 8, 11);
        });

        public static Sprite Diamond => Get("diamond", () =>
        {
            var r = new Raster(10, 14, 4);
            r.Poly(Color.white, new Vector2(5, 1), new Vector2(9, 7), new Vector2(5, 13), new Vector2(1, 7));
            return r.ToSprite("diamond", 5, 7);
        });

        public static Sprite Ring => Get("ring", () =>
        {
            var r = new Raster(32, 32, 4);
            r.Shape(Color.white, (u, v) => { float d = Mathf.Sqrt((u - 16) * (u - 16) + (v - 16) * (v - 16)); return d <= 15.6f && d >= 14.4f; });
            return r.ToSprite("ring", 16, 16);
        });

        public static Sprite Disc => Get("disc", () =>
        {
            var r = new Raster(32, 32, 4);
            r.Ellipse(Color.white, 16, 16, 15.6f, 15.6f);
            return r.ToSprite("disc", 16, 16);
        });

        // ---------- genişletilmiş dünya ----------
        public static Sprite ClawRune => Get("claw", () =>
        {
            var r = new Raster(18, 18, 4);
            var c = Hex("#ffd9a0");
            r.Shape(c, (u, v) => { float d = Mathf.Sqrt((u - 9) * (u - 9) + (v - 9) * (v - 9)); return d <= 8 && d >= 6.8f; });
            for (int i = 0; i < 3; i++)
            {
                float x = 5.5f + i * 3.2f;
                r.Poly(c, new Vector2(x, 4), new Vector2(x + 1.6f, 4.5f), new Vector2(x + 0.4f, 14), new Vector2(x - 1.2f, 12));
            }
            return r.ToSprite("claw", 9, 9);
        });

        public static Sprite OilFlask => Get("oil", () =>
        {
            var r = new Raster(12, 16, 4);
            r.Rect(Hex("#5a4632"), 4.5f, 0.5f, 3, 2.5f);
            r.Rect(Hex("#c9d4e0"), 4.8f, 3, 2.4f, 3);
            r.Ellipse(Hex("#c9d4e0"), 6, 10.5f, 5, 5);
            r.Ellipse(Hex("#ffb84a"), 6, 11.2f, 4, 3.8f);
            r.Ellipse(Hex("#ffe2a8"), 4.6f, 9.6f, 1.2f, 1.6f);
            return r.ToSprite("oil", 6, 9);
        });

        /// <summary>Sıçrayan: güçlü arka bacaklı küçük böcek. Pivot ayak ortası, sağa bakar.</summary>
        public static Sprite Hopper => Get("hopper", () =>
        {
            var r = new Raster(16, 13, 4);
            float ox = 8, oy = 12;
            r.Poly(Hex("#0b0a10"), new Vector2(ox - 7, oy), new Vector2(ox - 3, oy - 6), new Vector2(ox - 1, oy - 5), new Vector2(ox - 5, oy));
            r.Ellipse(Hex("#1a1721"), ox, oy - 6, 6.5f, 4.5f);
            r.Shape(Hex("#9aa08a"), (u, v) => { float a = (u - ox + 1) / 5.5f, b = (v - (oy - 7.5f)) / 3f; return v <= oy - 7.5f && a * a + b * b <= 1 && ((int)(u * 1.2f) % 3 != 0); });
            r.Rect(Hex("#ffb066"), ox + 4, oy - 7, 1.8f, 1.8f);
            return r.ToSprite("hopper", ox, oy);
        });

        /// <summary>Kalkanlı Muhafız gövdesi: dik duran, miğferli, pelerinli. Pivot ayak ortası, sağa bakar.</summary>
        public static Sprite Guard => Get("guard", () =>
        {
            var r = new Raster(20, 32, 4);
            float ox = 10, oy = 31;
            var dark = Hex("#14121b");
            r.Rect(dark, ox - 4, oy - 8, 2.5f, 8); r.Rect(dark, ox + 1.5f, oy - 8, 2.5f, 8);
            r.Poly(Hex("#221d2c"), new Vector2(ox - 7, oy - 6), new Vector2(ox - 5, oy - 22), new Vector2(ox + 5, oy - 22), new Vector2(ox + 6, oy - 6));
            r.Poly(dark, new Vector2(ox - 5, oy - 8), new Vector2(ox - 4, oy - 21), new Vector2(ox + 4, oy - 21), new Vector2(ox + 5, oy - 8));
            r.Ellipse(Hex("#c9c2b0"), ox + 0.5f, oy - 25, 5f, 5.5f);
            r.Rect(Hex("#c9c2b0"), ox - 1, oy - 31, 3, 3);
            r.Rect(Hex("#120e16"), ox - 2, oy - 25.5f, 7, 1.6f);
            return r.ToSprite("guard", ox, oy);
        });

        public static Sprite Shield => Get("shield", () =>
        {
            var r = new Raster(10, 22, 4);
            r.Ellipse(Hex("#6d6a62"), 5, 11, 4.8f, 10.6f);
            r.Ellipse(Hex("#a8a294"), 5, 11, 3.6f, 9.2f);
            r.Rect(Hex("#6d6a62"), 4.3f, 3, 1.4f, 16);
            return r.ToSprite("shield", 5, 11);
        });

        /// <summary>Gölge: oyuncunun karanlık izi. Pivot ayak ortası.</summary>
        public static Sprite ShadeSprite => Get("shade", () =>
        {
            var r = new Raster(22, 28, 4);
            float ox = 11, oy = 26;
            Vector2 P(float x, float y) => new Vector2(ox + x, oy + y);
            var body = new List<Vector2> { P(-7, 0), P(-4, -3), P(-2, 0), P(0, -3), P(2, 0), P(4, -3), P(7, 0) };
            Quad(body, P(7, 0), P(7, -12), P(1, -15));
            Quad(body, P(1, -15), P(-7, -13), P(-7, 0));
            r.Poly(Hex("#0a0812"), body.ToArray());
            r.Ellipse(Hex("#0a0812"), ox + 1, oy - 17, 6, 6.5f);
            r.Ellipse(Color.white, ox - 0.5f, oy - 17, 1.2f, 2.2f);
            r.Ellipse(Color.white, ox + 3f, oy - 17, 1.2f, 2.2f);
            return r.ToSprite("shade", ox, oy);
        });

        /// <summary>Fener alevi büyüsü: sağa giden kuyruklu ateş.</summary>
        public static Sprite Bolt => Get("bolt", () =>
        {
            var r = new Raster(28, 14, 4);
            var outer = new List<Vector2> { new Vector2(0, 7) };
            Quad(outer, new Vector2(0, 7), new Vector2(14, 1), new Vector2(22, 2));
            Quad(outer, new Vector2(22, 2), new Vector2(28, 7), new Vector2(22, 12));
            Quad(outer, new Vector2(22, 12), new Vector2(14, 13), new Vector2(0, 7));
            r.Poly(Hex("#ff9a3c"), outer.ToArray());
            r.Ellipse(Hex("#ffe7b0"), 21, 7, 4.5f, 3.2f);
            return r.ToSprite("bolt", 20, 7);
        });

        // ---------- bosslar ----------
        /// <summary>
        /// Solgun Bekçi: uzun boylu, kapüşonlu, yırtık pelerinli bekçi. Uzun soluk maske, tek dikey göz yarığı.
        /// Pivot ayak ortası, sağa bakar. Asa ayrı çizilir.
        /// </summary>
        public static Sprite WardenBody => Get("warden2", () =>
        {
            var r = new Raster(40, 62, 4);
            float ox = 20, oy = 61;
            Vector2 P(float x, float y) => new Vector2(ox + x, oy + y);
            // yırtık etekli pelerin
            var cloak = new List<Vector2> { P(-15, 0), P(-12, -4), P(-9, 0), P(-6, -5), P(-3, 0), P(0, -4), P(3, 0), P(6, -5), P(9, 0), P(12, -3), P(15, 0) };
            Quad(cloak, P(15, 0), P(12, -30), P(6, -44));
            Quad(cloak, P(6, -44), P(0, -47), P(-6, -44));
            Quad(cloak, P(-6, -44), P(-12, -30), P(-15, 0));
            r.Poly(Hex("#1b1822"), cloak.ToArray());
            // omuz kumaşı katmanı
            r.Poly(Hex("#28232f"), P(-10, -30), P(-7, -44), P(7, -44), P(11, -30), P(6, -27), P(0, -29), P(-6, -27));
            // kapüşon
            r.Ellipse(Hex("#221e2a"), ox, oy - 50, 9, 10);
            // uzun soluk maske
            r.Ellipse(Hex("#e4ddcc"), ox + 1.5f, oy - 47, 5.2f, 8.5f);
            r.Poly(Hex("#e4ddcc"), P(-2, -42), P(5, -42), P(1.5f, -35));
            // tek dikey göz yarığı
            r.Ellipse(Hex("#0c0a10"), ox + 2.5f, oy - 49, 1.1f, 3.6f);
            // maske çatlağı
            r.Poly(Hex("#9a9282"), P(0, -54), P(0.6f, -54), P(-0.4f, -50), P(-1f, -50));
            return r.ToSprite("warden2", ox, oy);
        });

        /// <summary>Bekçinin asası: tepesinde kafesli fener. Pivot tutma noktası (aşağıdan 1/3).</summary>
        public static Sprite Staff => Get("staff", () =>
        {
            var r = new Raster(12, 70, 4);
            r.Rect(Hex("#3b3140"), 5, 10, 2, 60);
            r.Rect(Hex("#3b3140"), 2, 9, 8, 2);
            r.Rect(Hex("#3b3140"), 2, 0, 1.2f, 10); r.Rect(Hex("#3b3140"), 8.8f, 0, 1.2f, 10);
            r.Rect(Hex("#3b3140"), 2, 0, 8, 1.2f);
            r.Rect(Hex("#ffcf7a"), 3.6f, 2, 4.8f, 6.5f);
            return r.ToSprite("staff", 6, 48);
        });

        /// <summary>Kule Gözcüsü gövdesi: tüylü, iri, ortasında dev bir göz yuvası. Pivot merkez.</summary>
        public static Sprite WatcherBody => Get("watcher", () =>
        {
            var r = new Raster(52, 46, 4);
            float cx = 26, cy = 24;
            // tüylü gövde: kenarı dalgalı elips
            r.Shape(Hex("#17131f"), (u, v) =>
            {
                float a = Mathf.Atan2(v - cy, u - cx);
                float rad = 1f + 0.08f * Mathf.Sin(a * 11f);
                float x = (u - cx) / (20f * rad), y = (v - cy) / (18f * rad);
                return x * x + y * y <= 1;
            });
            // anten
            r.Poly(Hex("#17131f"), new Vector2(cx - 6, cy - 14), new Vector2(cx - 14, cy - 23), new Vector2(cx - 12, cy - 23), new Vector2(cx - 4, cy - 14));
            r.Poly(Hex("#17131f"), new Vector2(cx + 6, cy - 14), new Vector2(cx + 14, cy - 23), new Vector2(cx + 12, cy - 23), new Vector2(cx + 4, cy - 14));
            // göz yuvası ve akı
            r.Ellipse(Hex("#0a080e"), cx, cy, 11.5f, 9.5f);
            r.Ellipse(Hex("#d9e4ec"), cx, cy, 10f, 8f);
            // alt tüy püskülleri
            for (int i = -3; i <= 3; i++) r.Poly(Hex("#17131f"), new Vector2(cx + i * 4 - 2, cy + 14), new Vector2(cx + i * 4 + 2, cy + 14), new Vector2(cx + i * 4 + (i % 2), cy + 21));
            return r.ToSprite("watcher", cx, cy);
        });

        /// <summary>Gözcünün yırtık güve kanadı. Pivot kanat kökü (sol orta), sağa açılır.</summary>
        public static Sprite WatcherWing => Get("wwing", () =>
        {
            var r = new Raster(46, 32, 4);
            var pts = new[]
            {
                new Vector2(0, 14), new Vector2(10, 2), new Vector2(26, 0), new Vector2(40, 4), new Vector2(45, 10),
                new Vector2(40, 13), new Vector2(44, 18), new Vector2(36, 22), new Vector2(38, 28), new Vector2(26, 26),
                new Vector2(20, 31), new Vector2(12, 24), new Vector2(0, 18),
            };
            r.Poly(Hex("#241c33"), pts);
            r.Ellipse(Hex("#8f86b0"), 24, 11, 4, 4);
            r.Ellipse(Hex("#241c33"), 24, 11, 2, 2);
            r.Ellipse(Hex("#5e5480"), 34, 16, 2.5f, 2.5f);
            r.Ellipse(Hex("#5e5480"), 14, 18, 2, 2);
            return r.ToSprite("wwing", 0, 16);
        });

        // ---------- Sisli Köprüler ----------
        /// <summary>Kök Ana: soluk, damarlı dev soğan; ortasında dikey kehribar bir çekirdek-göz, altında kökler. Pivot alt orta.</summary>
        public static Sprite RootBulb => Get("bulb", () =>
        {
            var r = new Raster(56, 58, 4);
            float cx = 28, by = 57;
            // kökler
            for (int i = -3; i <= 3; i++)
                r.Poly(Hex("#3b2e22"), new Vector2(cx + i * 6 - 2, by - 6), new Vector2(cx + i * 6 + 2, by - 6), new Vector2(cx + i * 9 + (i > 0 ? 3 : -3), by), new Vector2(cx + i * 9, by));
            // soğan gövdesi: alt geniş, üst sivri
            r.Shape(Hex("#cfc6a8"), (u, v) =>
            {
                float t = (by - 4 - v) / 50f; // 0 alt, 1 tepe
                if (t < 0 || t > 1) return false;
                float half = 25f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)) * (1 - 0.15f * t);
                return Mathf.Abs(u - cx) <= half;
            });
            // dikey damarlar
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                r.Shape(Hex("#9c9278"), (u, v) =>
                {
                    float t = (by - 4 - v) / 50f;
                    if (t < 0.08f || t > 0.9f) return false;
                    float half = 25f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)) * (1 - 0.15f * t);
                    return Mathf.Abs(u - (cx + i * half * 0.42f)) < 0.7f;
                });
            }
            // çekirdek-göz yarığı
            r.Ellipse(Hex("#2a1a0e"), cx, by - 26, 4.2f, 11f);
            r.Ellipse(Hex("#ffb347"), cx, by - 26, 2.2f, 8.5f);
            r.Ellipse(Hex("#fff0c8"), cx, by - 26, 0.9f, 4f);
            // tepe filizi
            r.Poly(Hex("#6d7a4e"), new Vector2(cx - 1, by - 52), new Vector2(cx + 1, by - 52), new Vector2(cx + 5, by - 58), new Vector2(cx + 3, by - 58));
            return r.ToSprite("bulb", cx, by);
        });

        /// <summary>Topraktan fırlayan kök dikeni. Pivot alt orta, boy 62 px.</summary>
        public static Sprite RootSpike => Get("rootspike", () =>
        {
            var r = new Raster(16, 64, 4);
            r.Poly(Hex("#4a3826"), new Vector2(1, 64), new Vector2(15, 64), new Vector2(9, 8), new Vector2(7, 8));
            r.Poly(Hex("#d9cfae"), new Vector2(6.5f, 10), new Vector2(9.5f, 10), new Vector2(8, 1));
            r.Poly(Hex("#2e2318"), new Vector2(3, 40), new Vector2(0, 34), new Vector2(4, 36));
            r.Poly(Hex("#2e2318"), new Vector2(13, 28), new Vector2(16, 22), new Vector2(12, 25));
            return r.ToSprite("rootspike", 8, 64);
        });

        public static Sprite Seed => Get("seed", () =>
        {
            var r = new Raster(10, 10, 4);
            r.Ellipse(Hex("#3b2e22"), 5, 5, 4.5f, 4.5f);
            r.Ellipse(Hex("#ffb347"), 5, 5, 1.8f, 1.8f);
            return r.ToSprite("seed", 5, 5);
        });

        /// <summary>Gömülü boss'un üstündeki toprak tümseği. Pivot alt orta.</summary>
        public static Sprite Mound => Get("mound", () =>
        {
            var r = new Raster(48, 12, 4);
            r.Shape(Hex("#4a3b2c"), (u, v) => { float a = (u - 24) / 23f, b = (v - 12) / 11f; return v <= 12 && a * a + b * b <= 1; });
            r.Ellipse(Hex("#6a5640"), 16, 6, 3, 1.5f);
            r.Ellipse(Hex("#6a5640"), 30, 4, 2.5f, 1.2f);
            r.Ellipse(Hex("#ffb347"), 24, 8, 1.2f, 0.8f);
            return r.ToSprite("mound", 24, 12);
        });

        /// <summary>Tükürgen: yaprak yakalı, ağzı öne bakan soğanımsı bitki. Pivot ayak ortası, sağa bakar.</summary>
        public static Sprite Spitter => Get("spitter", () =>
        {
            var r = new Raster(20, 16, 4);
            float ox = 10, oy = 15;
            r.Poly(Hex("#2f3a24"), new Vector2(ox - 9, oy), new Vector2(ox - 5, oy - 5), new Vector2(ox - 1, oy));
            r.Poly(Hex("#2f3a24"), new Vector2(ox + 9, oy), new Vector2(ox + 5, oy - 5), new Vector2(ox + 1, oy));
            r.Ellipse(Hex("#1c2316"), ox, oy - 6, 6.5f, 6.5f);
            r.Ellipse(Hex("#55684a"), ox - 1, oy - 8, 4f, 3f);
            r.Ellipse(Hex("#0b0e08"), ox + 5, oy - 7, 2.4f, 2f);   // ağız
            r.Ellipse(Hex("#b8f090"), ox + 1.5f, oy - 9.5f, 1.3f, 1.3f); // göz
            return r.ToSprite("spitter", ox, oy);
        });

        /// <summary>Dalgıç gövdesi: kulaklı küçük yarasa-güve. Pivot merkez.</summary>
        public static Sprite Diver => Get("diver", () =>
        {
            var r = new Raster(14, 14, 4);
            r.Ellipse(Hex("#15101c"), 7, 8, 5, 5);
            r.Poly(Hex("#15101c"), new Vector2(3, 6), new Vector2(3.5f, 0.5f), new Vector2(6, 4));
            r.Poly(Hex("#15101c"), new Vector2(11, 6), new Vector2(10.5f, 0.5f), new Vector2(8, 4));
            r.Ellipse(Hex("#ff7a7a"), 9, 7.5f, 1.2f, 1.2f);
            r.Poly(Hex("#d8d0c0"), new Vector2(8, 11), new Vector2(9.5f, 11), new Vector2(8.6f, 13));
            return r.ToSprite("diver", 7, 7);
        });

        /// <summary>Güve Kanatları eşyası: iki küçük kanat. Pivot merkez.</summary>
        public static Sprite WingsIcon => Get("wingsicon", () =>
        {
            var r = new Raster(22, 16, 4);
            var c = Hex("#cfc6f0");
            r.Poly(c, new Vector2(11, 8), new Vector2(3, 1), new Vector2(0, 6), new Vector2(4, 9), new Vector2(1, 14), new Vector2(8, 12));
            r.Poly(c, new Vector2(11, 8), new Vector2(19, 1), new Vector2(22, 6), new Vector2(18, 9), new Vector2(21, 14), new Vector2(14, 12));
            r.Ellipse(Hex("#7d72a8"), 5, 6, 1.5f, 1.5f);
            r.Ellipse(Hex("#7d72a8"), 17, 6, 1.5f, 1.5f);
            return r.ToSprite("wingsicon", 11, 8);
        });

        public static Sprite Wave => Get("wave", () =>
        {
            var r = new Raster(16, 12, 4);
            var pts = new List<Vector2> { new Vector2(0, 12) };
            Quad(pts, new Vector2(0, 12), new Vector2(6, 0), new Vector2(16, 12));
            r.Poly(Hex("#cfe6ff"), pts.ToArray());
            return r.ToSprite("wave", 8, 12);
        });
    }
}
