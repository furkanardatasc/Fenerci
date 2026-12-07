using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>Parçacıklar ve toplanabilir kıvılcımlar (havuzlu sprite'lar).</summary>
    public class Fx
    {
        class Part { public float x, y, vx, vy, life, max, grav, size; public Color col; public SpriteRenderer sr; }
        class Orb { public float x, y, vx, vy, t; public SpriteRenderer sr, glow; }

        readonly Transform root;
        readonly List<Part> parts = new List<Part>();
        readonly List<Orb> orbs = new List<Orb>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        const int MaxParts = 400;

        public int PendingOrbs => orbs.Count;

        public Fx()
        {
            root = new GameObject("Fx").transform;
        }

        SpriteRenderer Take(Sprite sprite, int order)
        {
            var sr = pool.Count > 0 ? pool.Pop() : Gfx.Spr(root, sprite, Color.white, order, "p");
            sr.sprite = sprite; sr.sortingOrder = order;
            sr.gameObject.SetActive(true);
            return sr;
        }
        void Give(SpriteRenderer sr) { sr.gameObject.SetActive(false); pool.Push(sr); }

        public void Burst(float x, float y, int n, Color col, float spd = 80, float life = 0.5f, float grav = 300, float size = 2)
        {
            for (int i = 0; i < n && parts.Count < MaxParts; i++)
            {
                float a = Random.value * Mathf.PI * 2, s = spd * (0.3f + Random.value * 0.7f);
                var p = new Part { x = x, y = y, vx = Mathf.Cos(a) * s, vy = Mathf.Sin(a) * s, life = life, max = life, grav = grav, size = size, col = col };
                p.sr = Take(Art.Pixel, Layer.Particles);
                parts.Add(p);
            }
        }

        public void Streak(float x, float y, float vx, Color col)
        {
            if (parts.Count >= MaxParts) return;
            var p = new Part { x = x, y = y, vx = vx, vy = 0, life = 0.25f, max = 0.25f, grav = 0, size = 2, col = col };
            p.sr = Take(Art.Pixel, Layer.Particles);
            parts.Add(p);
        }

        public void Dust(float x, float y, int n = 6) => Burst(x, y, n, new Color(0.78f, 0.82f, 0.9f, 0.6f), 40, 0.35f, -20, 1.5f);

        public void DropOrbs(float x, float y, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var o = new Orb { x = x, y = y, vx = Random.Range(-80f, 80f), vy = Random.Range(-160f, -60f) };
                o.sr = Take(Art.Circle, Layer.Particles);
                o.sr.color = Art.Hex("#ffb25a");
                o.sr.transform.localScale = new Vector3(3, 3, 1);
                o.glow = Take(Art.Glow, Layer.Glow);
                o.glow.color = new Color(1f, 0.67f, 0.31f, 0.6f);
                o.glow.transform.localScale = new Vector3(6, 6, 1);
                orbs.Add(o);
            }
        }

        public void Tick(float dt, Player pl)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var p = parts[i];
                p.life -= dt; p.vy += p.grav * dt; p.x += p.vx * dt; p.y += p.vy * dt;
                if (p.life <= 0) { Give(p.sr); parts.RemoveAt(i); continue; }
                var c = p.col; c.a *= p.life / p.max;
                p.sr.color = c;
                p.sr.transform.localPosition = Body.ToWorld(p.x, p.y);
                p.sr.transform.localScale = new Vector3(p.size, p.size, 1);
            }
            for (int i = orbs.Count - 1; i >= 0; i--)
            {
                var o = orbs[i];
                o.t += dt;
                if (o.t < 0.35f) { o.vy += 500 * dt; o.x += o.vx * dt; o.y += o.vy * dt; o.vx *= 0.96f; }
                else
                {
                    float dx = pl.cx - o.x, dy = pl.cy - o.y, d = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dy * dy));
                    float s = 120 + o.t * 300;
                    o.x += dx / d * s * dt; o.y += dy / d * s * dt;
                    if (d < 8)
                    {
                        SaveData.Current.sparks++;
                        Sfx.I?.Play("spark", 0.5f);
                        Give(o.sr); Give(o.glow); orbs.RemoveAt(i);
                        continue;
                    }
                }
                var pos = Body.ToWorld(o.x, o.y);
                o.sr.transform.localPosition = pos; o.glow.transform.localPosition = pos;
            }
        }

        /// <summary>Oda değişince: havadaki kıvılcımlar doğrudan sayılır, parçacıklar silinir.</summary>
        public void Clear()
        {
            SaveData.Current.sparks += orbs.Count;
            foreach (var o in orbs) { Give(o.sr); Give(o.glow); }
            orbs.Clear();
            foreach (var p in parts) Give(p.sr);
            parts.Clear();
        }
    }
}
