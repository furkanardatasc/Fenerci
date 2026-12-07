using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>
    /// Bütün düşmanların temeli. Yeni bir yaratık eklemek için:
    /// 1) Bu sınıftan türet, Tick / Hit / Render yaz.
    /// 2) Art.cs'ye bir sprite ekle.
    /// 3) Room.SpawnEnts içine bir "case" ekle ve RoomDefs'te odaya yerleştir.
    /// </summary>
    public abstract class Enemy : Body
    {
        public int hp, maxHp, drops;
        public float flash, stun;
        public bool dead;
        /// <summary>Odadaki yerleşim kimliği. Ölünce Game.Killed'e eklenir, dinlenene kadar geri doğmaz.</summary>
        public string spawnKey;
        protected readonly Transform root;
        protected Game G => Game.I;

        protected Enemy(Transform parent, string name)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
        }

        /// <summary>Kılıcın vurabildiği alan.</summary>
        public virtual Box HurtBox => Box;
        /// <summary>Vurunca ruh kazandırır mı.</summary>
        public virtual bool GivesSoul => true;
        /// <summary>Oyuncuya değince hasar veren alanlar (gövde, mermiler...).</summary>
        public virtual void CollectHazards(List<Box> list) { list.Add(Box); }
        public abstract void Tick(float dt);
        /// <summary>Hasar uygula. dx/dy: vuruş yönü. spell: fener alevi mi. false dönerse vuruş engellendi.</summary>
        public abstract bool Hit(int dmg, float dx, float dy, bool spell);
        public abstract void Render(float time);

        protected void HitFx()
        {
            flash = 0.12f;
            G.Fx.Burst(cx, cy, 8, Art.Hex("#d9d3c2"), 100, 0.35f, 300, 1.5f);
            G.Play("hit", 0.8f);
        }

        protected virtual void Die()
        {
            dead = true;
            if (spawnKey != null) G.Killed.Add(spawnKey);
            G.Fx.Burst(cx, cy, 18, Art.Hex("#cfc8b8"), 140, 0.6f, 250, 2);
            G.Fx.DropOrbs(cx, cy, drops);
            G.Play("kill");
            G.Shake = Mathf.Max(G.Shake, 3);
            Object.Destroy(root.gameObject);
        }

        protected SpriteRenderer EyeGlow(Color c, float r)
        {
            var g = Gfx.Spr(root, Art.Glow, c, Layer.Glow);
            g.transform.localScale = new Vector3(r, r, 1);
            return g;
        }
    }

    /// <summary>Sürüngen: zeminde yürür, duvarda ve kenarda döner. 3 can.</summary>
    public class Crawler : Enemy
    {
        int dir = -1;
        float anim = Random.value * 6;
        readonly SpriteRenderer body, glow;
        readonly Transform[] legs = new Transform[3];

        public Crawler(Transform parent, float px, float py) : base(parent, "crawler")
        {
            w = 16; h = 11; x = px - w / 2; y = py - h;
            hp = maxHp = 3; drops = 4;
            body = Gfx.Spr(root, Art.Crawler, Color.white, Layer.Enemies);
            for (int i = 0; i < 3; i++)
            {
                legs[i] = Gfx.Spr(root, Art.PixelTL, Art.Hex("#0b0a10"), Layer.Enemies - 1, "leg").transform;
                legs[i].localScale = new Vector3(1, 3, 1);
            }
            glow = EyeGlow(new Color(1f, 0.55f, 0.24f, 0.6f), 9);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt * 8;
            if (stun > 0) { stun -= dt; vx = Mathf.MoveTowards(vx, 0, 600 * dt); }
            else vx = dir * 30;
            vy = Mathf.Min(vy + 1100 * dt, 400);
            var r = Phys.Move(this, dt);
            if (stun <= 0)
            {
                if (r.hx) dir = -dir;
                else if (r.ground)
                {
                    float ax = dir > 0 ? x + w + 1 : x - 1;
                    char c = Phys.TileAt(Mathf.FloorToInt(ax / Phys.T), Mathf.FloorToInt((y + h + 2) / Phys.T));
                    if (!Phys.Floor(c)) dir = -dir;
                }
            }
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            hp -= dmg; stun = 0.2f;
            vx = (dx != 0 ? dx : Mathf.Sign(x - G.Player.x)) * 140;
            HitFx();
            if (hp <= 0) Die();
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, y + h);
            root.localScale = new Vector3(dir, 1, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            for (int i = 0; i < 3; i++)
            {
                float l = Mathf.Sin(anim + i * 2) * 1.5f;
                legs[i].localPosition = ToWorld((i - 1) * 4 + l - 1, -3);
            }
            glow.transform.localPosition = ToWorld(6, -5);
        }
    }

    /// <summary>Uçan göz: yuvasında süzülür, oyuncu yaklaşınca kovalar. 2 can.</summary>
    public class Flyer : Enemy
    {
        readonly float hx0, hy0;
        int face = 1;
        float anim = Random.value * 6;
        readonly SpriteRenderer body, glow;
        readonly Transform wingL, wingR;

        public Flyer(Transform parent, float px, float py) : base(parent, "flyer")
        {
            w = 12; h = 12; x = px - 6; y = py - 6; hx0 = x; hy0 = y;
            hp = maxHp = 2; drops = 3;
            wingL = Gfx.Spr(root, Art.Wing, Color.white, Layer.Enemies - 1, "wingL").transform;
            wingR = Gfx.Spr(root, Art.Wing, Color.white, Layer.Enemies - 1, "wingR").transform;
            body = Gfx.Spr(root, Art.FlyerBody, Color.white, Layer.Enemies);
            glow = EyeGlow(new Color(0.47f, 0.86f, 1f, 0.5f), 10);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt * 14;
            var p = G.Player;
            float dx = p.cx - cx, dy = p.cy - cy, d = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dy * dy));
            if (stun > 0) { stun -= dt; vx *= 0.92f; vy *= 0.92f; }
            else
            {
                float tx, ty, sp;
                if (d < 140 && G.State == GameState.Play) { tx = dx / d; ty = dy / d; sp = 55; }
                else
                {
                    float hx = hx0 - x, hy = hy0 + Mathf.Sin(anim * 0.15f) * 10 - y;
                    float hd = Mathf.Max(0.001f, Mathf.Sqrt(hx * hx + hy * hy));
                    tx = hx / hd; ty = hy / hd; sp = Mathf.Min(35, hd * 2);
                }
                vx = Mathf.MoveTowards(vx, tx * sp, 200 * dt);
                vy = Mathf.MoveTowards(vy, ty * sp, 200 * dt);
                if (Mathf.Abs(dx) > 2) face = dx > 0 ? 1 : -1;
            }
            Phys.Move(this, dt);
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            hp -= dmg; stun = 0.3f;
            var p = G.Player;
            float ax = cx - p.cx, ay = cy - p.cy, l = Mathf.Max(0.001f, Mathf.Sqrt(ax * ax + ay * ay));
            vx = (dx != 0 ? dx : ax / l) * 180;
            vy = (dy != 0 ? dy : ay / l) * 180;
            HitFx();
            if (hp <= 0) Die();
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, cy);
            root.localScale = new Vector3(face, 1, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            float wing = Mathf.Sin(anim) * 25f;
            wingL.localPosition = ToWorld(-2, -2); wingL.localRotation = Quaternion.Euler(0, 0, 160 + wing);
            wingR.localPosition = ToWorld(2, -2); wingR.localRotation = Quaternion.Euler(0, 0, 20 - wing);
            glow.transform.localPosition = ToWorld(2, -1);
        }
    }

    /// <summary>Sıçrayan: oyuncu yakındaysa aralıklarla üstüne atlar. 2 can.</summary>
    public class Hopper : Enemy
    {
        int face = -1;
        float timer = Random.Range(0.6f, 1.6f), crouch;
        bool onGround;
        readonly SpriteRenderer body, glow;

        public Hopper(Transform parent, float px, float py) : base(parent, "hopper")
        {
            w = 12; h = 10; x = px - w / 2; y = py - h;
            hp = maxHp = 2; drops = 3;
            body = Gfx.Spr(root, Art.Hopper, Color.white, Layer.Enemies);
            glow = EyeGlow(new Color(1f, 0.65f, 0.35f, 0.55f), 8);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            var p = G.Player;
            float dx = p.cx - cx;
            bool near = Mathf.Abs(dx) < 170 && Mathf.Abs(p.cy - cy) < 100 && G.State == GameState.Play;
            if (stun > 0) stun -= dt;
            if (onGround && stun <= 0)
            {
                vx = Mathf.MoveTowards(vx, 0, 900 * dt);
                timer -= dt;
                if (near) face = dx > 0 ? 1 : -1;
                crouch = timer < 0.3f ? 1 : 0;
                if (timer <= 0)
                {
                    if (near) { vx = Mathf.Clamp(dx * 1.6f, -170, 170); vy = -300; }
                    else { vx = face * 40; vy = -170; face = Random.value < 0.5f ? -1 : 1; }
                    timer = near ? Random.Range(0.9f, 1.5f) : Random.Range(1.5f, 3f);
                    onGround = false;
                }
            }
            vy = Mathf.Min(vy + 1100 * dt, 420);
            var r = Phys.Move(this, dt);
            if (r.hx) vx = -vx * 0.3f;
            onGround = r.ground;
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            hp -= dmg; stun = 0.25f;
            vx = (dx != 0 ? dx : Mathf.Sign(x - G.Player.x)) * 160; vy = -120;
            HitFx();
            if (hp <= 0) Die();
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, y + h);
            float sy = onGround ? 1 - crouch * 0.25f : 1.15f, sx = onGround ? 1 + crouch * 0.15f : 0.9f;
            root.localScale = new Vector3(face * sx, sy, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            glow.transform.localPosition = ToWorld(5, -6);
        }
    }

    /// <summary>
    /// Kalkanlı Muhafız: oyuncuya yürür, önden gelen yan vuruşları kalkanla engeller.
    /// Arkasından, üstünden (aşağı vuruş) ya da fener aleviyle vurulur. Ara ara mızrak hamlesi yapar. 5 can.
    /// </summary>
    public class Guard : Enemy
    {
        int face = -1;
        float timer = 1.5f, anim;
        enum S { Walk, Wind, Thrust, Recover }
        S state = S.Walk;
        readonly SpriteRenderer body, shield, spear, glow;

        public Guard(Transform parent, float px, float py) : base(parent, "guard")
        {
            w = 14; h = 28; x = px - w / 2; y = py - h;
            hp = maxHp = 5; drops = 7;
            body = Gfx.Spr(root, Art.Guard, Color.white, Layer.Enemies);
            spear = Gfx.Spr(root, Art.PixelTL, Art.Hex("#8d8a80"), Layer.Enemies - 1, "spear");
            shield = Gfx.Spr(root, Art.Shield, Color.white, Layer.Enemies + 1, "shield");
            glow = EyeGlow(new Color(1f, 0.85f, 0.6f, 0.35f), 7);
        }

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            var p = G.Player;
            float dx = p.cx - cx;
            bool near = Mathf.Abs(dx) < 160 && Mathf.Abs(p.cy - cy) < 60 && G.State == GameState.Play;
            if (stun > 0) { stun -= dt; vx = Mathf.MoveTowards(vx, 0, 500 * dt); }
            else
            {
                timer -= dt;
                switch (state)
                {
                    case S.Walk:
                        if (near) face = dx > 0 ? 1 : -1;
                        vx = near ? face * 32 : 0;
                        if (near && Mathf.Abs(dx) < 60 && timer <= 0) { state = S.Wind; timer = 0.45f; vx = 0; }
                        break;
                    case S.Wind: vx = 0; if (timer <= 0) { state = S.Thrust; timer = 0.22f; vx = face * 120; G.Play("swing", 0.6f); } break;
                    case S.Thrust: vx = Mathf.MoveTowards(vx, 0, 400 * dt); if (timer <= 0) { state = S.Recover; timer = 0.6f; } break;
                    case S.Recover: vx = 0; if (timer <= 0) { state = S.Walk; timer = Random.Range(1.2f, 2f); } break;
                }
            }
            vy = Mathf.Min(vy + 1100 * dt, 420);
            var r = Phys.Move(this, dt);
            if (r.ground && state == S.Walk && vx != 0)
            {
                float ax = face > 0 ? x + w + 1 : x - 1;
                char c = Phys.TileAt(Mathf.FloorToInt(ax / Phys.T), Mathf.FloorToInt((y + h + 2) / Phys.T));
                if (!Phys.Floor(c)) { vx = 0; x -= face * 1; }
            }
        }

        public override void CollectHazards(List<Box> list)
        {
            list.Add(Box);
            if (state == S.Thrust) list.Add(new Box(face > 0 ? x + w : x - 22, y + 10, 22, 6));
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            bool blocked = !spell && dy == 0 && dx != 0 && (int)Mathf.Sign(dx) == -face && state != S.Recover;
            if (blocked)
            {
                G.Play("clang");
                G.Fx.Burst(face > 0 ? x + w + 2 : x - 2, cy, 10, new Color(1f, 0.95f, 0.7f, 1f), 140, 0.25f, 200, 1.5f);
                vx = face * -40;
                return false;
            }
            hp -= dmg; stun = 0.25f;
            vx = (dx != 0 ? dx : Mathf.Sign(x - G.Player.x)) * 80;
            HitFx();
            if (hp <= 0) Die();
            return true;
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, y + h);
            root.localScale = new Vector3(face, 1, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            float bob = state == S.Walk && Mathf.Abs(vx) > 1 ? Mathf.Abs(Mathf.Sin(anim * 8)) * 1f : 0;
            body.transform.localPosition = ToWorld(0, -bob);
            float shieldX = state == S.Wind ? 2 : state == S.Recover ? 0 : 7;
            shield.transform.localPosition = ToWorld(shieldX, -14 - bob);
            float reach = state == S.Wind ? -6 : state == S.Thrust ? 16 : 2;
            spear.transform.localPosition = ToWorld(-6 + reach, -17 - bob);
            spear.transform.localScale = new Vector3(24, 1.5f, 1);
            glow.transform.localPosition = ToWorld(3, -25 - bob);
        }
    }

    /// <summary>Gölge: ölünce bıraktığın karanlık iz. Yenince kıvılcımların geri gelir. 6 can.</summary>
    public class Shade : Enemy
    {
        float anim, timer = 1.5f;
        int face = 1;
        bool lunging;
        readonly SpriteRenderer body, glow;

        public Shade(Transform parent, float px, float py) : base(parent, "shade")
        {
            w = 12; h = 22; x = px - w / 2; y = py - h;
            hp = maxHp = 6; drops = 0;
            body = Gfx.Spr(root, Art.ShadeSprite, new Color(1, 1, 1, 0.9f), Layer.Enemies);
            glow = EyeGlow(new Color(0.75f, 0.6f, 1f, 0.45f), 26);
        }

        public override bool GivesSoul => true;

        public override void Tick(float dt)
        {
            flash = Mathf.Max(0, flash - dt);
            anim += dt;
            var p = G.Player;
            float dx = p.cx - cx, dy = p.cy - cy, d = Mathf.Max(0.001f, Mathf.Sqrt(dx * dx + dy * dy));
            bool near = d < 190 && G.State == GameState.Play;
            if (stun > 0) { stun -= dt; vx *= 0.9f; vy *= 0.9f; }
            else if (near)
            {
                face = dx > 0 ? 1 : -1;
                timer -= dt;
                if (!lunging)
                {
                    vx = Mathf.MoveTowards(vx, dx / d * 40, 200 * dt);
                    vy = Mathf.MoveTowards(vy, dy / d * 40 + Mathf.Sin(anim * 2) * 10, 200 * dt);
                    if (timer <= 0) { lunging = true; timer = 0.5f; vx = dx / d * 230; vy = dy / d * 230; G.Play("dash", 0.5f); }
                }
                else
                {
                    vx *= 0.97f; vy *= 0.97f;
                    if (timer <= 0) { lunging = false; timer = Random.Range(1.4f, 2.2f); }
                }
            }
            else { vx *= 0.9f; vy = Mathf.Sin(anim * 1.5f) * 8; }
            Phys.Move(this, dt);
        }

        public override bool Hit(int dmg, float dx, float dy, bool spell)
        {
            hp -= dmg; stun = 0.25f; lunging = false;
            var p = G.Player;
            float ax = cx - p.cx, ay = cy - p.cy, l = Mathf.Max(0.001f, Mathf.Sqrt(ax * ax + ay * ay));
            vx = ax / l * 160; vy = ay / l * 160;
            HitFx();
            if (hp <= 0) { Die(); G.OnShadeDefeated(); }
            return true;
        }

        protected override void Die()
        {
            dead = true;
            G.Fx.Burst(cx, cy, 30, new Color(0.5f, 0.4f, 0.8f, 0.9f), 160, 0.8f, 0, 2);
            G.Play("kill");
            Object.Destroy(root.gameObject);
        }

        public override void Render(float time)
        {
            root.localPosition = ToWorld(cx, y + h);
            root.localScale = new Vector3(face, 1 + Mathf.Sin(time * 3) * 0.04f, 1);
            body.enabled = !(flash > 0 && Mathf.FloorToInt(time * 40) % 2 == 0);
            body.color = new Color(1, 1, 1, 0.75f + Mathf.Sin(time * 4) * 0.15f);
            glow.transform.localPosition = ToWorld(1, -12);
        }
    }
}
