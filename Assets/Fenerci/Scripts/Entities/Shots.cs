using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>
    /// Düşman mermileri ve tehlikeleri (küre, tohum, kor, şok dalgası). Boss'lar ve Tükürgen kullanır.
    /// warn > 0 iken mermi yalnızca yanıp sönen bir işaret olarak görünür, hasar vermez.
    /// </summary>
    public class ShotList
    {
        public class Shot { public Body b; public float life, warn; public SpriteRenderer sr, glow; public bool gravity; }

        readonly Transform parent;
        readonly List<Shot> list = new List<Shot>();
        public int Count => list.Count;

        public ShotList(Transform parent) { this.parent = parent; }

        public Shot Add(float px, float py, float bw, float bh, float svx, float svy, Sprite sprite, Color col, Color glowCol, float life, float warn = 0, bool gravity = false)
        {
            var s = new Shot
            {
                b = new Body { x = px - bw / 2, y = py - bh / 2, w = bw, h = bh, vx = svx, vy = svy },
                life = life, warn = warn, gravity = gravity,
                sr = Gfx.Spr(parent, sprite, col, Layer.Enemies + 2, "shot"),
                glow = Gfx.Spr(parent, Art.Glow, glowCol, Layer.Glow, "shotGlow"),
            };
            s.glow.transform.localScale = new Vector3(Mathf.Max(bw, bh) * 1.6f, Mathf.Max(bw, bh) * 1.6f, 1);
            s.glow.transform.localPosition = Body.ToWorld(s.b.cx, s.b.cy);
            s.sr.enabled = warn <= 0;
            list.Add(s);
            return s;
        }

        public void Tick(float dt, bool solidStops, bool killAll = false)
        {
            var fx = Game.I.Fx;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var s = list[i];
                if (s.warn > 0 && !killAll)
                {
                    s.warn -= dt;
                    s.sr.enabled = false;
                    var gc = s.glow.color;
                    s.glow.color = new Color(gc.r, gc.g, gc.b, 0.25f + Mathf.Sin(Time.time * 30) * 0.15f);
                    s.glow.transform.localPosition = Body.ToWorld(s.b.cx, s.b.cy);
                    continue;
                }
                s.sr.enabled = true;
                s.life -= dt;
                if (s.gravity) s.b.vy = Mathf.Min(s.b.vy + 600 * dt, 320);
                var r = Phys.Move(s.b, dt);
                bool hitSolid = solidStops && (r.hx || r.ground || r.ceil);
                if (s.life <= 0 || hitSolid || killAll)
                {
                    fx.Burst(s.b.cx, s.b.cy, 6, s.glow.color, 70, 0.3f, 50, 1.5f);
                    Object.Destroy(s.sr.gameObject); Object.Destroy(s.glow.gameObject);
                    list.RemoveAt(i);
                    continue;
                }
                var pos = Body.ToWorld(s.b.cx, s.b.cy);
                s.sr.transform.localPosition = pos; s.glow.transform.localPosition = pos;
            }
        }

        public void Hazards(List<Box> boxes) { foreach (var s in list) if (s.warn <= 0) boxes.Add(s.b.Box); }

        public void Clear()
        {
            foreach (var s in list) { if (s.sr) Object.Destroy(s.sr.gameObject); if (s.glow) Object.Destroy(s.glow.gameObject); }
            list.Clear();
        }
    }

    /// <summary>
    /// Tükürgen: yere kök salmış soğanımsı bir yaratık. Yerinden kıpırdamaz; oyuncu menzile girince
    /// ağzını açıp ona doğru yavaş bir tohum tükürür. 3 can.
    /// </summary>
    public class Spitter : Enemy
    {
        readonly ShotList shots;
        float timer = 1.2f, puff, anim;
        int face = -1;
        readonly SpriteRenderer body, glow;

        public Spitter(Transform parent, float px, float py) : base(parent, "spitter")
        {
            w = 16; h = 14; x = px - w / 2; y = py - h;
            hp = maxHp = 3; drops = 5;
            shots = new ShotList(parent);
            body = Gfx.Spr(root, Art.Spitter, Color.white, Layer.Enemies);
            glow = EyeGlow(new Color(0.6f, 1f, 0.5f, 0.45f), 10);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            puff = Mathf.MoveTowards(puff, 0, dt * 3);
            shots.Tick(dt, true);
            var p = G.Player;
            float dx = p.cx - cx, dy = p.cy - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
            bool near = d < 220 && G.State == GameState.Play;
            if (near) face = dx > 0 ? 1 : -1;
            timer -= dt;
            if (near && timer <= 0)
            {
                float mx = cx + face * 6, my = y + 4;
                float ax = p.cx - mx, ay = p.cy - my, l = Mathf.Max(0.001f, Mathf.Sqrt(ax * ax + ay * ay));
                shots.Add(mx, my, 8, 8, ax / l * 115, ay / l * 115, Art.Circle, Art.Hex("#c6f0a8"), new Color(0.6f, 1f, 0.45f, 0.5f), 3.5f)
                    .sr.transform.localScale = new Vector3(8, 8, 1);
                G.Play("spit", 0.6f);
                puff = 1; timer = 2.3f;
            }
            vy = Mathf.Min(vy + 1100 * dt, 420);
            Phys.Move(this, dt);
        }

        public override void CollectHazards(List<Box> list) { list.Add(Box); shots.Hazards(list); }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            hp -= dmg;
            HitFx();
            if (hp <= 0) Die();
            return true;
        }

        protected override void Die() { shots.Clear(); base.Die(); }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, y + h);
            float s = 1 + puff * 0.18f + Mathf.Sin(anim * 2) * 0.03f;
            root.localScale = new Vector3(face * s, 1 + puff * 0.1f - Mathf.Sin(anim * 2) * 0.03f, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            glow.transform.localPosition = ToWorld(4, -8);
            glow.color = new Color(0.6f, 1f, 0.5f, 0.35f + puff * 0.4f);
        }
    }

    /// <summary>
    /// Dalgıç: tavana asılı uyuyan yarasa-güve. Oyuncu altından geçince bırakıp pike yapar,
    /// ardından yatay süzülüp tavana geri döner. 2 can.
    /// </summary>
    public class Diver : Enemy
    {
        enum S { Hang, Drop, Swoop, Return }
        S state = S.Hang;
        readonly float hangX, hangY;
        float timer, anim;
        int face = 1;
        readonly SpriteRenderer body, glow;
        readonly Transform wingL, wingR;

        public Diver(Transform parent, float px, float py) : base(parent, "diver")
        {
            w = 12; h = 12;
            // tavanı bul: yukarı doğru ilk katı karo
            int tx = Mathf.FloorToInt(px / Phys.T), ty = Mathf.FloorToInt((py - 1) / Phys.T);
            while (ty > 0 && !Phys.Solid(Phys.TileAt(tx, ty - 1))) ty--;
            x = px - w / 2; y = ty * Phys.T;
            hangX = x; hangY = y;
            hp = maxHp = 2; drops = 4;
            wingL = Gfx.Spr(root, Art.Wing, Color.white, Layer.Enemies - 1, "wingL").transform;
            wingR = Gfx.Spr(root, Art.Wing, Color.white, Layer.Enemies - 1, "wingR").transform;
            body = Gfx.Spr(root, Art.Diver, Color.white, Layer.Enemies);
            glow = EyeGlow(new Color(1f, 0.4f, 0.4f, 0.5f), 8);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            var p = G.Player;
            float dx = p.cx - cx, dy = p.cy - cy;
            if (stun > 0) { stun -= dt; vx *= 0.9f; vy *= 0.9f; Phys.Move(this, dt); return; }
            timer -= dt;
            switch (state)
            {
                case S.Hang:
                    vx = vy = 0;
                    if (G.State == GameState.Play && Mathf.Abs(dx) < 56 && dy > 0 && dy < 200)
                    { state = S.Drop; vy = 60; face = dx > 0 ? 1 : -1; G.Play("flap", 0.5f); }
                    break;
                case S.Drop:
                    vy = Mathf.Min(vy + 900 * dt, 320);
                    vx = Mathf.MoveTowards(vx, Mathf.Sign(dx) * 60, 300 * dt);
                    if (cy > p.cy - 4 || timer < -1.2f) { state = S.Swoop; timer = 0.8f; vx = face * 150; vy = 0; }
                    break;
                case S.Swoop:
                    vy = Mathf.MoveTowards(vy, -20, 300 * dt);
                    if (timer <= 0) { state = S.Return; }
                    break;
                case S.Return:
                    float hx = hangX - x, hy = hangY - y, d = Mathf.Max(0.001f, Mathf.Sqrt(hx * hx + hy * hy));
                    vx = hx / d * 80; vy = hy / d * 80;
                    if (Mathf.Abs(dx) > 2) face = vx > 0 ? 1 : -1;
                    if (d < 3) { x = hangX; y = hangY; state = S.Hang; timer = 0; }
                    break;
            }
            var r = Phys.Move(this, dt);
            if (state == S.Drop && r.ground) { state = S.Swoop; timer = 0.8f; vx = face * 150; vy = -60; }
            if (state == S.Swoop && r.hx) { state = S.Return; }
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            hp -= dmg; stun = 0.25f;
            var p = G.Player;
            float ax = cx - p.cx, ay = cy - p.cy, l = Mathf.Max(0.001f, Mathf.Sqrt(ax * ax + ay * ay));
            vx = (dx != 0 ? dx : ax / l) * 170; vy = (dy != 0 ? dy : ay / l) * 170;
            if (state == S.Hang) state = S.Return;
            HitFx();
            if (hp <= 0) Die();
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, cy);
            bool hanging = state == S.Hang;
            root.localScale = new Vector3(face, hanging ? -1 : 1, 1); // asılıyken baş aşağı
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            float flap = hanging ? 0 : Mathf.Sin(anim * 22) * 30f;
            float fold = hanging ? 70 : 0;
            wingL.localPosition = ToWorld(-2, -1); wingL.localRotation = Quaternion.Euler(0, 0, 160 + flap - fold);
            wingR.localPosition = ToWorld(2, -1); wingR.localRotation = Quaternion.Euler(0, 0, 20 - flap + fold);
            glow.transform.localPosition = ToWorld(2, 0);
            glow.color = new Color(1f, 0.4f, 0.4f, hanging ? 0.18f + Mathf.Sin(time * 2) * 0.08f : 0.55f);
        }
    }
}
