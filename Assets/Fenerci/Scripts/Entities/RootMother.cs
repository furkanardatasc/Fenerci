using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>
    /// Kök Ana: Derinliği ayakta tutan köklerin dev, soluk soğanı. 30 can. Yarı gömülü yaşar.
    ///  - Gömülme: toprağa çekilir, altında bir tümsek olarak oyuncuya doğru ilerler,
    ///    toprak titreyince (uyarı) yukarı fırlar. Gömülüyken vurulamaz.
    ///  - Tohum yağmuru: yaya doğru 5 tohum fırlatır, yere düşünce patlar.
    ///  - Kök dikenleri: yerde ışık işaretleri belirir, ardından dikenler fırlar
    ///    (yarı canın altında daha çok ve daha sık; çıkıştan sonra tohum da atar).
    /// Boss, karo katmanının hemen altında çizilir: gömülünce zemin onu doğal olarak örter.
    /// </summary>
    public class RootMother : BossBase
    {
        enum S { Sleep, Intro, Idle, VolleyWind, Burrow, Under, RiseWind, Rising, RootsWind }
        S state = S.Sleep;
        float timer, anim, sink = 1f, targetX;
        readonly float floorY;
        int face = -1;

        class Spike { public float x, warn, life, grow; public SpriteRenderer sr, mark; }
        readonly List<Spike> spikes = new List<Spike>();

        readonly SpriteRenderer body, coreGlow, mound;
        readonly Transform bodyTr;

        public override string BossId => "rootmother";
        public override string NameKey => "boss_kok";
        public override string SubKey => "boss_kok_sub";
        public override bool Awake => state != S.Sleep;

        public RootMother(Transform parent, float px, float py) : base(parent, "rootmother")
        {
            w = 40; h = 46; floorY = py;
            x = px - w / 2; y = floorY - h;
            hp = maxHp = 30; drops = 55;
            body = Gfx.Spr(root, Art.RootBulb, Color.white, Layer.Tiles - 1, "bulb");
            bodyTr = body.transform;
            coreGlow = Gfx.Spr(bodyTr, Art.Glow, new Color(1f, 0.7f, 0.3f, 0.4f), Layer.Glow, "core");
            coreGlow.transform.localPosition = ToWorld(0, -22);
            coreGlow.transform.localScale = new Vector3(30, 30, 1);
            mound = Gfx.Spr(parent, Art.Mound, Color.white, Layer.Props + 1, "mound");
        }

        public override void Wake()
        {
            if (state != S.Sleep) return;
            state = S.Intro; timer = 2.5f;
            G.Play("roar"); G.Shake = 9;
        }

        public override Box HurtBox
        {
            get { float vis = h * (1 - sink); return new Box(x, floorY - vis, w, Mathf.Max(1, vis)); }
        }

        public override void CollectHazards(List<Box> list)
        {
            if (state == S.Sleep || dyingT > 0) return;
            float vis = h * (1 - sink);
            if (sink < 0.5f) list.Add(new Box(x + 5, floorY - vis + 8, w - 10, Mathf.Max(1, vis - 8)));
            if (state == S.Rising) list.Add(new Box(x - 8, floorY - 70, w + 16, 70));
            foreach (var s in spikes) if (s.warn <= 0 && s.grow > 0.3f) list.Add(new Box(s.x - 6, floorY - 62 * s.grow, 12, 62 * s.grow));
            ShotHazards(list);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            TickShots(dt, true);
            TickSpikes(dt);
            if (dyingT > 0)
            {
                dyingT -= dt;
                sink = Mathf.MoveTowards(sink, 0.35f, dt * 0.3f);
                if (Random.value < 0.6f) G.Fx.Burst(cx + Random.Range(-16f, 16f), floorY - Random.Range(4f, 40f), 3, Art.Hex("#d8cfb0"), 90, 0.6f, 200, 2);
                if (dyingT <= 0) Finish();
                return;
            }
            var p = G.Player;
            float dxp = p.cx - cx;
            timer -= dt;
            float minX = Phys.T * 2, maxX = G.Room.PW - Phys.T * 2 - w;

            switch (state)
            {
                case S.Sleep: sink = 1; break;
                case S.Intro:
                    sink = Mathf.MoveTowards(sink, 0, dt / 1.7f);
                    if (Random.value < 0.5f) Dirt(cx + Random.Range(-20f, 20f), 3);
                    if (timer <= 0) { sink = 0; state = S.Idle; timer = 0.8f; }
                    break;
                case S.Idle:
                    face = dxp > 0 ? 1 : -1;
                    if (timer <= 0) Choose(Mathf.Abs(dxp));
                    break;
                case S.VolleyWind:
                    if (timer <= 0)
                    {
                        float dir = Mathf.Sign(dxp);
                        for (int i = -2; i <= 2; i++)
                            AddShot(cx, floorY - h + 10, 9, 9, i * 55 + dir * 55, -330 - Mathf.Abs(i) * 25, Art.Seed, Color.white, new Color(1f, 0.7f, 0.3f, 0.5f), 4f, 0, true);
                        G.Play("spit"); G.Shake = 3;
                        state = S.Idle; timer = 1.1f / Mul;
                    }
                    break;
                case S.Burrow:
                    sink = Mathf.MoveTowards(sink, 1, dt / 0.55f);
                    if (Random.value < 0.5f) Dirt(cx + Random.Range(-18f, 18f), 2);
                    if (sink >= 1)
                    {
                        state = S.Under; timer = 1.0f;
                        targetX = Mathf.Clamp(p.cx + Random.Range(-24f, 24f) - w / 2, minX, maxX);
                    }
                    break;
                case S.Under:
                    x = Mathf.MoveTowards(x, targetX, 240 * Mul * dt);
                    if (Random.value < 0.7f) Dirt(cx, 1);
                    if (Mathf.Abs(x - targetX) < 2 || timer <= 0) { state = S.RiseWind; timer = 0.55f / Mul; G.Play("crumble", 0.8f); }
                    break;
                case S.RiseWind:
                    if (Random.value < 0.8f) Dirt(cx + Random.Range(-14f, 14f), 2);
                    G.Shake = Mathf.Max(G.Shake, 1.5f);
                    if (timer <= 0) { state = S.Rising; G.Play("slam"); G.Shake = 8; G.Fx.Burst(cx, floorY - 4, 30, Art.Hex("#8a7356"), 180, 0.8f, 500, 2.5f); }
                    break;
                case S.Rising:
                    sink = Mathf.MoveTowards(sink, 0, dt / 0.22f);
                    if (sink <= 0)
                    {
                        if (Phase2) { state = S.VolleyWind; timer = 0.3f; }
                        else { state = S.Idle; timer = 0.9f / Mul; }
                    }
                    break;
                case S.RootsWind:
                    if (timer <= 0)
                    {
                        var offs = Phase2 ? new[] { 0f, -70f, 70f, -140f, 140f } : new[] { 0f, -75f, 75f };
                        foreach (float o in offs)
                        {
                            float sx = Mathf.Clamp(p.cx + o, Phys.T * 2, G.Room.PW - Phys.T * 2);
                            var s = new Spike { x = sx, warn = 0.75f + Mathf.Abs(o) / 700f, life = 0.55f };
                            s.mark = Gfx.Spr(root.parent, Art.Glow, new Color(1f, 0.65f, 0.3f, 0.4f), Layer.Glow, "rootMark");
                            s.mark.transform.localPosition = ToWorld(sx, floorY - 2);
                            s.mark.transform.localScale = new Vector3(14, 8, 1);
                            s.sr = Gfx.Spr(root.parent, Art.RootSpike, Color.white, Layer.Enemies + 1, "rootSpike");
                            s.sr.transform.localPosition = ToWorld(sx, floorY);
                            s.sr.transform.localScale = new Vector3(1, 0.01f, 1);
                            spikes.Add(s);
                        }
                        G.Play("roar", 0.4f);
                        state = S.Idle; timer = 1.5f / Mul;
                    }
                    break;
            }
            x = Mathf.Clamp(x, minX, maxX);
            y = floorY - h;
        }

        void Choose(float dist)
        {
            float r = Random.value;
            if ((Phase2 && r < 0.35f) || (!Phase2 && r > 0.82f)) { state = S.RootsWind; timer = 0.45f; }
            else if (r < 0.55f || dist > 150) { state = S.Burrow; }
            else { state = S.VolleyWind; timer = 0.5f / Mul; }
        }

        void TickSpikes(float dt)
        {
            for (int i = spikes.Count - 1; i >= 0; i--)
            {
                var s = spikes[i];
                if (s.warn > 0)
                {
                    s.warn -= dt;
                    s.mark.color = new Color(1f, 0.65f, 0.3f, 0.3f + Mathf.Sin(Time.time * 28) * 0.2f);
                    if (Random.value < 0.3f) Dirt(s.x, 1);
                    if (s.warn <= 0) { G.Play("spike", 0.6f); G.Fx.Burst(s.x, floorY - 2, 10, Art.Hex("#8a7356"), 120, 0.5f, 400, 2); }
                    continue;
                }
                s.life -= dt;
                s.grow = s.life > 0 ? Mathf.MoveTowards(s.grow, 1, dt / 0.1f) : Mathf.MoveTowards(s.grow, 0, dt / 0.15f);
                s.sr.transform.localScale = new Vector3(1, Mathf.Max(0.01f, s.grow), 1);
                s.mark.color = new Color(1f, 0.65f, 0.3f, 0.25f * s.grow);
                if (s.life <= 0 && s.grow <= 0 || dyingT > 0 || dead)
                {
                    Object.Destroy(s.sr.gameObject); Object.Destroy(s.mark.gameObject);
                    spikes.RemoveAt(i);
                }
            }
        }

        void Dirt(float px, int n) => G.Fx.Burst(px, floorY - 2, n, Art.Hex("#7a6448"), 70, 0.45f, 400, 2);

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            if (state == S.Sleep || dyingT > 0 || sink > 0.45f) return false;
            hp -= dmg;
            HitFx();
            if (hp <= 0) StartDying();
            return true;
        }

        protected override void Die()
        {
            foreach (var s in spikes) { Object.Destroy(s.sr.gameObject); Object.Destroy(s.mark.gameObject); }
            spikes.Clear();
            if (mound) Object.Destroy(mound.gameObject);
            base.Die();
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, floorY + sink * h);
            float sway = state == S.Idle ? Mathf.Sin(time * 1.6f) * 3f : 0;
            float pump = state == S.VolleyWind || state == S.RootsWind ? 1 + Mathf.Sin(time * 30) * 0.04f : 1;
            root.localScale = new Vector3(face * pump, 2f - pump, 1);
            bodyTr.localRotation = Quaternion.Euler(0, 0, sway);
            float shake = state == S.RiseWind || dyingT > 0 ? Mathf.Sin(time * 70) * 1.2f : 0;
            bodyTr.localPosition = ToWorld(shake, 0);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            bool angry = Phase2 || state == S.RootsWind || state == S.VolleyWind;
            float pulse = 0.35f + Mathf.Sin(time * (angry ? 9 : 2.5f)) * 0.15f;
            coreGlow.color = state == S.Sleep ? new Color(1f, 0.6f, 0.25f, 0.08f) : new Color(1f, angry ? 0.45f : 0.7f, 0.25f, pulse);
            // toprak tümseği: gömülüyken görünür ve boss'la birlikte ilerler
            if (mound)
            {
                mound.transform.localPosition = ToWorld(cx, floorY);
                float ms = Mathf.Clamp01((sink - 0.3f) / 0.7f);
                mound.color = new Color(1, 1, 1, ms);
                mound.transform.localScale = new Vector3(1 + Mathf.Sin(time * 8) * 0.05f * ms, ms, 1);
            }
        }
    }
}
