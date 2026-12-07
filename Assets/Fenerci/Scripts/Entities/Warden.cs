using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>Bossların ortak parçaları: mermi/tehlike listesi, ölüm sahnesi, faz.</summary>
    public abstract class BossBase : Enemy, IBoss
    {
        protected readonly ShotList shots;
        protected float dyingT;
        public abstract string BossId { get; }
        public abstract string NameKey { get; }
        public abstract string SubKey { get; }
        public abstract bool Awake { get; }
        public float HpFrac => Mathf.Clamp01(hp / (float)maxHp);
        protected bool Phase2 => hp <= maxHp / 2;
        protected float Mul => Phase2 ? 1.3f : 1f;
        public abstract void Wake();

        protected BossBase(Transform parent, string name) : base(parent, name) { shots = new ShotList(parent); }

        public override bool GivesSoul => true;

        protected ShotList.Shot AddShot(float px, float py, float bw, float bh, float svx, float svy, Sprite sprite, Color col, Color glowCol, float life, float warn = 0, bool gravity = false)
            => shots.Add(px, py, bw, bh, svx, svy, sprite, col, glowCol, life, warn, gravity);

        protected void TickShots(float dt, bool solidStops) => shots.Tick(dt, solidStops, dead || dyingT > 0);
        protected void ShotHazards(List<Box> list) => shots.Hazards(list);
        protected void ClearShots() => shots.Clear();

        protected void StartDying()
        {
            dyingT = 1.6f;
            G.Shake = 10; G.Play("roar");
            ClearShots();
        }

        /// <summary>Ölüm sahnesi bitince çağrılır.</summary>
        protected void Finish()
        {
            ClearShots();
            Die();
            G.OnBossDefeated(this);
        }
    }

    /// <summary>
    /// Solgun Bekçi: uzun boylu, pelerinli, maskeli bekçi. Elinde tepesi fenerli bir asa. 22 can.
    ///  - Asa savurma: yaklaşır, asayı arkaya kaldırır (hazırlık), önüne geniş bir yay çizer.
    ///  - Sıçrayıp ezme: oyuncuya doğru zıplar, inince iki yana şok dalgası (üstünden zıpla).
    ///  - Alev yağmuru (yarı canın altında): tavanda ışık işaretleri belirir, sonra kor düşer.
    /// </summary>
    public class Warden : BossBase
    {
        enum S { Sleep, Intro, Idle, Approach, SweepWind, Sweep, SweepRecover, LeapWind, Leap, Land, RainWind, Rain }
        S state = S.Sleep;
        float timer, anim, staffAngle;
        int face = 1;
        bool onGround;
        readonly SpriteRenderer body, maskGlow, lanternGlow;
        readonly Transform bodyTr, staffTr;

        public override string BossId => "warden";
        public override string NameKey => "boss_bekci";
        public override string SubKey => "boss_bekci_sub";
        public override bool Awake => state != S.Sleep;

        public Warden(Transform parent, float px, float py) : base(parent, "warden")
        {
            w = 24; h = 50; x = px - w / 2; y = py - h;
            hp = maxHp = 22; drops = 35;
            body = Gfx.Spr(root, Art.WardenBody, Color.white, Layer.Enemies, "body");
            bodyTr = body.transform;
            staffTr = Gfx.Spr(bodyTr, Art.Staff, Color.white, Layer.Enemies + 1, "staff").transform;
            staffTr.localPosition = ToWorld(10, -26);
            lanternGlow = Gfx.Spr(staffTr, Art.Glow, new Color(1f, 0.75f, 0.4f, 0.45f), Layer.Glow, "lantern");
            lanternGlow.transform.localPosition = ToWorld(0, -43);
            lanternGlow.transform.localScale = new Vector3(40, 40, 1);
            maskGlow = Gfx.Spr(bodyTr, Art.Glow, new Color(0.9f, 0.85f, 0.75f, 0.12f), Layer.Glow, "mask");
            maskGlow.transform.localPosition = ToWorld(2, -47);
            maskGlow.transform.localScale = new Vector3(18, 18, 1);
        }

        public override void Wake()
        {
            if (state != S.Sleep) return;
            state = S.Intro; timer = 2.5f; // giriş sinematiği boyunca bekler
            G.Play("roar"); G.Shake = 8;
        }

        public override void CollectHazards(List<Box> list)
        {
            if (state == S.Sleep || dyingT > 0) return;
            list.Add(new Box(x + 3, y + 8, w - 6, h - 8));
            if (state == S.Sweep) list.Add(new Box(face > 0 ? x + w - 4 : x - 54, y + 6, 58, 40));
            ShotHazards(list);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            TickShots(dt, true);
            if (dyingT > 0)
            {
                dyingT -= dt; vx = 0;
                if (Random.value < 0.5f) G.Fx.Burst(cx + Random.Range(-12f, 12f), cy + Random.Range(-20f, 20f), 3, Art.Hex("#e4ddcc"), 80, 0.5f, 60, 2);
                if (dyingT <= 0) Finish();
                return;
            }
            var p = G.Player;
            float dxp = p.cx - cx, adx = Mathf.Abs(dxp);
            timer -= dt;
            float targetAngle = 15;

            switch (state)
            {
                case S.Sleep: vx = 0; targetAngle = 0; break;
                case S.Intro: vx = 0; targetAngle = 150; if (timer <= 0) { state = S.Idle; timer = 0.6f; } break;
                case S.Idle:
                    face = dxp > 0 ? 1 : -1;
                    vx = Mathf.MoveTowards(vx, 0, 400 * dt);
                    if (timer <= 0) ChooseAttack(adx);
                    break;
                case S.Approach:
                    face = dxp > 0 ? 1 : -1;
                    vx = face * 70 * Mul;
                    if (adx < 46 || timer <= 0) { state = S.SweepWind; timer = 0.5f / Mul; vx = 0; }
                    break;
                case S.SweepWind:
                    vx = 0; targetAngle = 140;
                    if (timer <= 0) { state = S.Sweep; timer = 0.2f; vx = face * 90; G.Play("swing"); G.Shake = 3; }
                    break;
                case S.Sweep:
                    targetAngle = -95;
                    vx = Mathf.MoveTowards(vx, 0, 500 * dt);
                    if (timer <= 0) { state = S.SweepRecover; timer = 0.55f / Mul; }
                    break;
                case S.SweepRecover:
                    targetAngle = -60; vx = 0;
                    if (timer <= 0) { state = S.Idle; timer = 0.45f / Mul; }
                    break;
                case S.LeapWind:
                    vx = 0; targetAngle = 60;
                    if (timer <= 0)
                    {
                        state = S.Leap; onGround = false;
                        vy = -400; vx = Mathf.Clamp(dxp / 0.75f, -230, 230);
                        G.Play("jump");
                    }
                    break;
                case S.Leap: targetAngle = 120; break;
                case S.Land:
                    vx = Mathf.MoveTowards(vx, 0, 800 * dt); targetAngle = -80;
                    if (timer <= 0) { state = S.Idle; timer = 0.7f / Mul; }
                    break;
                case S.RainWind:
                    vx = 0; targetAngle = 175;
                    if (timer <= 0)
                    {
                        state = S.Rain; timer = 0.9f;
                        float ceil = Phys.T * 2;
                        for (int i = -2; i <= 2; i++)
                        {
                            float ex = Mathf.Clamp(p.cx + i * 44 + Random.Range(-10f, 10f), Phys.T * 2, G.Room.PW - Phys.T * 2);
                            AddShot(ex, ceil, 10, 12, 0, 40, Art.Flame, new Color(1f, 0.7f, 0.35f), new Color(1f, 0.6f, 0.25f, 0.5f), 3f, 0.55f + Mathf.Abs(i) * 0.08f, true);
                        }
                        G.Play("cast");
                    }
                    break;
                case S.Rain:
                    vx = 0; targetAngle = 175;
                    if (timer <= 0) { state = S.Idle; timer = 0.5f; }
                    break;
            }
            staffAngle = Mathf.MoveTowards(staffAngle, targetAngle, (state == S.Sweep ? 1800 : 420) * dt);

            vy = Mathf.Min(vy + 1100 * dt, 520);
            var r = Phys.Move(this, dt);
            bool landed = r.ground && !onGround;
            onGround = r.ground;
            if (state == S.Leap && landed)
            {
                state = S.Land; timer = 0.8f;
                G.Shake = 9; G.Play("slam");
                G.Fx.Dust(cx, y + h, 16);
                for (int s = -1; s <= 1; s += 2)
                    AddShot(cx + s * 16, y + h - 7, 14, 12, s * 175 * Mul, 0, Art.Wave, Color.white, new Color(0.8f, 0.9f, 1f, 0.35f), 2.5f);
            }
        }

        void ChooseAttack(float adx)
        {
            float roll = Random.value;
            if (Phase2 && roll < 0.3f) { state = S.RainWind; timer = 0.7f; G.Play("roar", 0.4f); }
            else if (adx > 120 && roll < 0.75f) { state = S.LeapWind; timer = 0.45f / Mul; }
            else if (adx < 70 || roll < 0.5f) { state = S.Approach; timer = 1.6f; }
            else { state = S.LeapWind; timer = 0.45f / Mul; }
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            if (state == S.Sleep || dyingT > 0) return false;
            hp -= dmg;
            HitFx();
            if (hp <= 0) StartDying();
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, y + h);
            root.localScale = new Vector3(face, 1, 1);
            float sx = 1, sy = 1, shx = 0;
            switch (state)
            {
                case S.Sleep: sy = 0.94f + Mathf.Sin(time * 1.2f) * 0.015f; break;
                case S.SweepWind: shx = Mathf.Sin(time * 60) * 0.8f; sx = 1.04f; break;
                case S.LeapWind: sy = 0.86f; sx = 1.1f; break;
                case S.Leap: sy = 1.08f; sx = 0.94f; break;
                case S.Land: sy = 0.9f; sx = 1.08f; break;
            }
            if (dyingT > 0) shx = Mathf.Sin(time * 80) * 1.5f;
            bodyTr.localPosition = ToWorld(shx, 0);
            bodyTr.localScale = new Vector3(sx, sy, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            staffTr.localRotation = Quaternion.Euler(0, 0, staffAngle);
            bool angry = Phase2 || state == S.SweepWind || state == S.RainWind;
            float pulse = 0.35f + Mathf.Sin(time * (angry ? 12 : 3)) * 0.12f;
            lanternGlow.color = state == S.Sleep ? new Color(1f, 0.6f, 0.3f, 0.12f) : (angry ? new Color(1f, 0.4f, 0.2f, pulse + 0.15f) : new Color(1f, 0.75f, 0.4f, pulse));
            maskGlow.color = new Color(0.9f, 0.85f, 0.75f, state == S.Sleep ? 0.05f : 0.14f);
        }
    }

    /// <summary>
    /// Kule Gözcüsü: kulenin tepesinde uyuyan dev, tek gözlü bir güve. Uçar. 26 can.
    ///  - Dalış: göz kızarır, oyuncunun bulunduğu yere çapraz dalar, sonra yükselir.
    ///  - Işık küreleri: oyuncuya doğru 3'lü yelpaze.
    ///  - Karartma (yarı canın altında): fenerin ışığını birkaç saniye kısar ve etrafına küre halkası yollar.
    /// </summary>
    public class Watcher : BossBase
    {
        enum S { Sleep, Intro, Hover, SwoopWind, Swoop, Rise, Volley, Darken }
        S state = S.Sleep;
        float timer, anim, eyeOpen;
        Vector2 swoopTarget;
        int volleyLeft;
        readonly SpriteRenderer body, iris, pupil, glow;
        readonly Transform wingL, wingR, bodyTr;

        public override string BossId => "watcher";
        public override string NameKey => "boss_gozcu";
        public override string SubKey => "boss_gozcu_sub";
        public override bool Awake => state != S.Sleep;

        public Watcher(Transform parent, float px, float py) : base(parent, "watcher")
        {
            w = 36; h = 32; x = px - w / 2; y = py - h - 40;
            hp = maxHp = 26; drops = 45;
            wingL = Gfx.Spr(root, Art.WatcherWing, Color.white, Layer.Enemies - 1, "wingL").transform;
            wingR = Gfx.Spr(root, Art.WatcherWing, Color.white, Layer.Enemies - 1, "wingR").transform;
            body = Gfx.Spr(root, Art.WatcherBody, Color.white, Layer.Enemies, "body");
            bodyTr = body.transform;
            iris = Gfx.Spr(bodyTr, Art.Circle, Art.Hex("#7fc8ff"), Layer.Enemies + 1, "iris");
            iris.transform.localScale = new Vector3(10, 10, 1);
            pupil = Gfx.Spr(bodyTr, Art.Circle, Art.Hex("#05060a"), Layer.Enemies + 2, "pupil");
            pupil.transform.localScale = new Vector3(4.5f, 4.5f, 1);
            glow = Gfx.Spr(bodyTr, Art.Glow, new Color(0.5f, 0.8f, 1f, 0.3f), Layer.Glow, "eyeGlow");
            glow.transform.localScale = new Vector3(40, 40, 1);
        }

        public override void Wake()
        {
            if (state != S.Sleep) return;
            state = S.Intro; timer = 2.5f; // giriş sinematiği boyunca yavaşça yükselir
            G.Play("roar"); G.Shake = 6;
        }

        public override Box HurtBox => new Box(x - 4, y - 2, w + 8, h + 4);

        public override void CollectHazards(List<Box> list)
        {
            if (state == S.Sleep || dyingT > 0) return;
            list.Add(new Box(x + 4, y + 4, w - 8, h - 8));
            ShotHazards(list);
        }

        void Shoot(float angleDeg, float speed)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            AddShot(cx, cy, 9, 9, Mathf.Cos(a) * speed, Mathf.Sin(a) * speed, Art.Circle, Art.Hex("#d8f0ff"), new Color(0.55f, 0.8f, 1f, 0.55f), 4.5f)
                .sr.transform.localScale = new Vector3(9, 9, 1);
            G.Play("cast", 0.5f);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            TickShots(dt, true);
            if (dyingT > 0)
            {
                dyingT -= dt;
                vy = Mathf.Min(vy + 400 * dt, 200); vx *= 0.95f;
                x += vx * dt; y += vy * dt;
                y = Mathf.Min(y, G.Room.PH - Phys.T * 11 - h);
                if (Random.value < 0.5f) G.Fx.Burst(cx + Random.Range(-14f, 14f), cy + Random.Range(-12f, 12f), 3, Art.Hex("#bcd6ee"), 80, 0.5f, 60, 2);
                if (dyingT <= 0) Finish();
                return;
            }
            var p = G.Player;
            timer -= dt;
            float hoverX = Mathf.Clamp(p.cx + Mathf.Sin(anim * 0.7f) * 90, Phys.T * 3, G.Room.PW - Phys.T * 3);
            float hoverY = Mathf.Clamp(p.cy - 120 + Mathf.Sin(anim * 1.3f) * 14, Phys.T * 3, G.Room.PH - Phys.T * 14);
            eyeOpen = Mathf.MoveTowards(eyeOpen, state == S.Sleep ? 0 : 1, dt * 1.5f);

            switch (state)
            {
                case S.Sleep: vx = vy = 0; break;
                case S.Intro:
                    vx = 0; vy = -20;
                    if (timer <= 0) { state = S.Hover; timer = 1.2f; }
                    break;
                case S.Hover:
                    Steer(hoverX, hoverY, 90 * Mul, dt);
                    if (timer <= 0) Choose();
                    break;
                case S.SwoopWind:
                    vx *= 0.9f; vy *= 0.9f;
                    if (timer <= 0)
                    {
                        state = S.Swoop; timer = 1.0f;
                        swoopTarget = new Vector2(p.cx, p.cy);
                        var d = (swoopTarget - new Vector2(cx, cy)).normalized;
                        vx = d.x * 330 * Mul; vy = d.y * 330 * Mul;
                        G.Play("dash");
                    }
                    break;
                case S.Swoop:
                    if (timer <= 0 || cy > swoopTarget.y + 10 || cy > G.Room.PH - Phys.T * 11) { state = S.Rise; timer = 0.9f; }
                    break;
                case S.Rise:
                    Steer(hoverX, hoverY, 140, dt);
                    if (timer <= 0) { state = S.Hover; timer = Random.Range(0.6f, 1.1f) / Mul; }
                    break;
                case S.Volley:
                    Steer(hoverX, hoverY, 40, dt);
                    if (timer <= 0 && volleyLeft > 0)
                    {
                        float baseA = Mathf.Atan2(p.cy - cy, p.cx - cx) * Mathf.Rad2Deg;
                        for (int i = -1; i <= 1; i++) Shoot(baseA + i * 18, 150 * Mul);
                        volleyLeft--; timer = 0.55f;
                    }
                    if (volleyLeft <= 0 && timer <= 0) { state = S.Hover; timer = 1.0f / Mul; }
                    break;
                case S.Darken:
                    vx *= 0.9f; vy *= 0.9f;
                    if (timer <= 0)
                    {
                        G.DarkPulse(3.5f);
                        for (int i = 0; i < 10; i++) Shoot(i * 36 + anim * 20, 110);
                        state = S.Hover; timer = 1.4f;
                    }
                    break;
            }
            x += vx * dt; y += vy * dt;
            x = Mathf.Clamp(x, Phys.T, G.Room.PW - Phys.T - w);
            y = Mathf.Clamp(y, Phys.T, G.Room.PH - Phys.T * 10 - h);
        }

        void Steer(float tx, float ty, float speed, float dt)
        {
            float dx = tx - cx, dy = ty - cy, d = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dy * dy));
            float s = Mathf.Min(speed, d * 2.5f);
            vx = Mathf.MoveTowards(vx, dx / d * s, 400 * dt);
            vy = Mathf.MoveTowards(vy, dy / d * s, 400 * dt);
        }

        void Choose()
        {
            float r = Random.value;
            if (Phase2 && r < 0.3f) { state = S.Darken; timer = 0.9f; G.Play("roar", 0.5f); }
            else if (r < 0.6f) { state = S.SwoopWind; timer = 0.6f / Mul; }
            else { state = S.Volley; volleyLeft = Phase2 ? 3 : 2; timer = 0.4f; }
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            if (state == S.Sleep || dyingT > 0) return false;
            hp -= dmg;
            HitFx();
            if (hp <= 0) { StartDying(); vx = 0; vy = 0; }
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, cy);
            float flap = state == S.Sleep ? 0.15f : Mathf.Sin(time * (state == S.Swoop ? 6 : 11));
            float spread = state == S.Sleep ? 0.55f : 1f;
            wingL.localPosition = ToWorld(-8, -4); wingR.localPosition = ToWorld(8, -4);
            wingR.localRotation = Quaternion.Euler(0, 0, 10 + flap * 28);
            wingL.localRotation = Quaternion.Euler(0, 180, 10 + flap * 28);
            wingL.localScale = wingR.localScale = new Vector3(spread, 1, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            bodyTr.localPosition = ToWorld(0, Mathf.Sin(time * 2) * 1.5f);
            if (dyingT > 0) bodyTr.localPosition += ToWorld(Mathf.Sin(time * 70) * 1.5f, 0);

            // göz oyuncuyu izler
            var p = G.Player;
            Vector2 look = new Vector2(p.cx - cx, p.cy - cy);
            if (look.sqrMagnitude > 1) look = look.normalized * 4f;
            iris.transform.localPosition = ToWorld(look.x, look.y);
            pupil.transform.localPosition = ToWorld(look.x * 1.2f, look.y * 1.2f);
            float open = Mathf.Clamp01(eyeOpen);
            iris.transform.localScale = new Vector3(10, 10 * open + 0.01f, 1);
            pupil.transform.localScale = new Vector3(4.5f, 4.5f * open + 0.01f, 1);
            bool warn = state == S.SwoopWind || state == S.Darken || Phase2;
            iris.color = warn ? Color.Lerp(Art.Hex("#7fc8ff"), Art.Hex("#ff5a5a"), state == S.SwoopWind || state == S.Darken ? 1f : 0.5f) : Art.Hex("#7fc8ff");
            body.color = open < 0.3f ? new Color(0.55f, 0.55f, 0.6f) : Color.white;
            glow.color = new Color(warn ? 1f : 0.5f, warn ? 0.45f : 0.8f, warn ? 0.4f : 1f, 0.12f + open * 0.25f);
        }
    }
}
