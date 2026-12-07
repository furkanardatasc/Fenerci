using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>Fizik ve his ayarları. Web prototipinde test edilen değerler.</summary>
    public static class Tune
    {
        public const float Grav = 1100, MaxFall = 420, Run = 110, Accel = 1500, AirAccel = 1100;
        public const float JumpV = 340, JumpCut = 0.45f, Coyote = 0.1f, Buffer = 0.13f;
        public const float DashV = 300, DashT = 0.2f, DashCd = 0.4f;
        public const float AtkT = 0.13f, AtkCd = 0.3f;
        public const float WallSlide = 70, WallJumpV = 330, WallJumpX = 200, WallJumpLock = 0.17f;
        public const float AirJumpV = 300;
        public const int SoulMax = 99, SoulCost = 33, SoulPerHit = 11;
        public const float TapTime = 0.25f, FocusTime = 0.85f;
        public const int MaxHpCap = 9;
    }

    public class Player : Body
    {
        public int face = 1, hp = 5, soul;
        public bool onGround, jumping, canDash = true, resting, pogoUsed;
        public float coyote, jumpBuf, dashT, dashCd, dashReq, atkT, atkCd, atkReq, inv, hurtT, squash, anim, still;
        public string atkDir = "side";
        public Vector2 lastSafe;
        // duvar
        public bool sliding;
        int lastWallSide; float wallCoyote, wallJumpLock;
        // çift zıplama ve duvar kırma
        public bool airJumpUsed;
        float wingT;
        bool wallHitThisSwing;
        // odak / büyü
        public float focusT, focusCharge;
        public bool focusing;
        readonly HashSet<Enemy> atkHit = new HashSet<Enemy>();

        public int MaxHp => SaveData.Current.MaxHp;

        // görseller
        readonly Transform root, bodyTr, legL, legR, lanternTr, slashPivot, slashFlip, bladeTr;
        readonly SpriteRenderer bodySr, lanternGlow, bladeSr, focusGlow, wingL, wingR;
        readonly SpriteRenderer[] trail = new SpriteRenderer[7];

        public Player()
        {
            w = 10; h = 22;
            root = new GameObject("Player").transform;
            bodySr = Gfx.Spr(root, Art.Player, Color.white, Layer.Player, "body");
            bodyTr = bodySr.transform;
            legL = Gfx.Spr(root, Art.PixelTL, Art.Hex("#0d0f18"), Layer.Player - 1, "legL").transform;
            legR = Gfx.Spr(root, Art.PixelTL, Art.Hex("#0d0f18"), Layer.Player - 1, "legR").transform;
            legL.localScale = legR.localScale = new Vector3(2, 4, 1);
            wingL = Gfx.Spr(root, Art.WatcherWing, new Color(0.85f, 0.8f, 1f, 0f), Layer.Player - 2, "wingL");
            wingR = Gfx.Spr(root, Art.WatcherWing, new Color(0.85f, 0.8f, 1f, 0f), Layer.Player - 2, "wingR");
            wingL.transform.localPosition = wingR.transform.localPosition = ToWorld(0, -14);
            lanternTr = Gfx.Spr(bodyTr, Art.Lantern, Color.white, Layer.Player + 1, "lantern").transform;
            lanternTr.localPosition = ToWorld(3, -9);
            var glowRoot = new GameObject("lanternGlow").transform;
            lanternGlow = Gfx.Spr(glowRoot, Art.Glow, new Color(1f, 0.67f, 0.31f, 0.22f), Layer.Glow, "glow");
            focusGlow = Gfx.Spr(glowRoot, Art.Glow, new Color(1f, 0.9f, 0.7f, 0f), Layer.Glow, "focus");

            slashPivot = new GameObject("slash").transform;
            slashFlip = new GameObject("flip").transform; slashFlip.SetParent(slashPivot, false);
            for (int i = 0; i < trail.Length; i++) trail[i] = Gfx.Spr(slashFlip, Art.TrailSlice, Color.white, Layer.Slash, "trail" + i);
            bladeSr = Gfx.Spr(slashFlip, Art.Katana, Color.white, Layer.Slash + 1, "katana");
            bladeTr = bladeSr.transform;
            slashPivot.gameObject.SetActive(false);
        }

        public void Reset()
        {
            vx = vy = 0; face = 1; onGround = jumping = false; coyote = jumpBuf = 0;
            dashT = dashCd = dashReq = 0; canDash = true; atkT = atkCd = atkReq = 0; atkDir = "side"; atkHit.Clear(); pogoUsed = false;
            inv = hurtT = 0; hp = MaxHp; squash = 0; anim = 0; still = 0; resting = false;
            sliding = false; wallCoyote = wallJumpLock = 0; focusT = focusCharge = 0; focusing = false;
            airJumpUsed = false; wingT = 0;
        }

        public void Place(float fx, float fy)
        {
            x = fx - w / 2f; y = fy - h;
            lastSafe = new Vector2(x, y);
        }

        public Box AtkBox()
        {
            if (atkDir == "up") return new Box(cx - 13, y - 24, 26, 26);
            if (atkDir == "down") return new Box(cx - 13, y + h - 4, 26, 28);
            return new Box(face > 0 ? x + w - 2 : x - 28, y - 1, 30, 20);
        }

        bool TouchWall(int side)
        {
            int tx = Mathf.FloorToInt((side < 0 ? x - 1 : x + w + 1) / Phys.T);
            int y0 = Mathf.FloorToInt((y + 3) / Phys.T), y1 = Mathf.FloorToInt((y + h - 3) / Phys.T);
            for (int ty = y0; ty <= y1; ty++) if (Phys.Solid(Phys.TileAt(tx, ty))) return true;
            return false;
        }

        public void GainSoul(int n) { soul = Mathf.Min(Tune.SoulMax, soul + n); }

        public void Tick(float dt, GameInput I, Game G)
        {
            inv = Mathf.Max(0, inv - dt); hurtT = Mathf.Max(0, hurtT - dt);
            dashCd = Mathf.Max(0, dashCd - dt); atkCd = Mathf.Max(0, atkCd - dt);
            coyote = Mathf.Max(0, coyote - dt); jumpBuf = Mathf.Max(0, jumpBuf - dt);
            dashReq = Mathf.Max(0, dashReq - dt); atkReq = Mathf.Max(0, atkReq - dt);
            wallCoyote = Mathf.Max(0, wallCoyote - dt); wallJumpLock = Mathf.Max(0, wallJumpLock - dt);
            squash = Mathf.MoveTowards(squash, 0, dt * 4);

            if (I.JumpPressed) jumpBuf = Tune.Buffer;
            if (I.DashPressed && SaveData.Current.dash) dashReq = 0.1f;
            if (I.AttackPressed) atkReq = 0.12f;
            int mx = (I.Right ? 1 : 0) - (I.Left ? 1 : 0);

            // ---- odak (basılı tut: iyileş) / büyü (kısa bas: fener alevi) ----
            if (I.FocusPressed) { focusT = 0.0001f; focusCharge = 0; }
            if (focusT > 0)
            {
                if (I.Focus)
                {
                    focusT += dt;
                    bool canFocus = onGround && soul >= Tune.SoulCost && hp < MaxHp && hurtT <= 0 && dashT <= 0 && jumpBuf <= 0;
                    if (focusT > Tune.TapTime && canFocus)
                    {
                        focusing = true;
                        focusCharge += dt;
                        if (Random.value < 0.5f)
                        {
                            float a = Random.value * Mathf.PI * 2, d = 26;
                            G.Fx.Streak(cx + Mathf.Cos(a) * d, cy + Mathf.Sin(a) * d, -Mathf.Cos(a) * 60, new Color(1f, 0.85f, 0.6f, 0.7f));
                        }
                        if (focusCharge >= Tune.FocusTime)
                        {
                            hp = Mathf.Min(MaxHp, hp + 1); soul -= Tune.SoulCost; focusCharge = 0;
                            G.Play("heal");
                            G.Fx.Burst(cx, cy, 18, new Color(1f, 0.85f, 0.55f, 0.9f), 90, 0.6f, -40, 2);
                        }
                    }
                    else { focusing = false; focusCharge = 0; }
                }
                if (I.FocusReleased || !I.Focus)
                {
                    if (focusT <= Tune.TapTime && soul >= Tune.SoulCost && hurtT <= 0) G.CastBolt(this);
                    focusT = 0; focusing = false; focusCharge = 0;
                }
            }
            if (focusing) { mx = 0; atkReq = 0; }

            // ---- duvar ----
            bool claw = SaveData.Current.claw;
            int wallSide = 0;
            if (claw && !onGround && dashT <= 0)
            {
                if (mx < 0 && TouchWall(-1)) wallSide = -1;
                else if (mx > 0 && TouchWall(1)) wallSide = 1;
            }
            sliding = wallSide != 0 && vy > -60;
            if (sliding) { lastWallSide = wallSide; wallCoyote = 0.12f; canDash = true; airJumpUsed = false; }
            wingT = Mathf.Max(0, wingT - dt);

            if (dashT > 0)
            {
                dashT -= dt;
                vx = face * Tune.DashV; vy = 0;
                if (Random.value < 0.6f) G.Fx.Streak(cx, cy + Random.Range(-6f, 6f), -face * 30, new Color(0.7f, 0.78f, 1f, 0.5f));
                if (dashT <= 0) vx = face * Tune.Run;
            }
            else
            {
                if (hurtT <= 0)
                {
                    if (mx != 0 && atkT <= 0 && wallJumpLock <= 0) face = mx;
                    float acc = (onGround ? Tune.Accel : Tune.AirAccel) * (wallJumpLock > 0 ? 0.3f : 1f);
                    vx = Mathf.MoveTowards(vx, mx * Tune.Run, acc * dt);
                }
                vy = Mathf.Min(vy + Tune.Grav * dt, Tune.MaxFall);
                if (sliding)
                {
                    vy = Mathf.Min(vy, Tune.WallSlide);
                    face = -wallSide;
                    if (Random.value < 0.25f) G.Fx.Dust(wallSide < 0 ? x : x + w, y + 4, 1);
                }

                if (jumpBuf > 0 && hurtT <= 0)
                {
                    if (onGround || coyote > 0)
                    {
                        vy = -Tune.JumpV; jumpBuf = 0; coyote = 0; onGround = false; jumping = true;
                        G.Play("jump", 0.6f);
                        G.Fx.Dust(cx, y + h, 5);
                    }
                    else if (claw && (sliding || wallCoyote > 0))
                    {
                        vy = -Tune.WallJumpV; vx = -lastWallSide * Tune.WallJumpX;
                        face = -lastWallSide; wallJumpLock = Tune.WallJumpLock;
                        jumpBuf = 0; wallCoyote = 0; jumping = true; sliding = false;
                        G.Play("jump", 0.6f);
                        G.Fx.Dust(lastWallSide < 0 ? x : x + w, cy, 5);
                    }
                    else if (SaveData.Current.wings && !airJumpUsed)
                    {
                        // çift zıplama: güve kanatları bir anlığına açılır
                        vy = -Tune.AirJumpV; airJumpUsed = true; jumpBuf = 0; jumping = true;
                        wingT = 0.35f;
                        G.Play("flap");
                        G.Fx.Burst(cx, y + h, 8, new Color(0.8f, 0.75f, 1f, 0.7f), 60, 0.4f, 100, 1.5f);
                    }
                }
                if (jumping && !I.Jump && vy < 0 && wallJumpLock <= 0) { vy *= Tune.JumpCut; jumping = false; }
                if (vy >= 0) jumping = false;
                if (dashReq > 0 && dashCd <= 0 && canDash && hurtT <= 0 && !focusing)
                {
                    if (mx != 0) face = mx;
                    if (sliding) face = -lastWallSide;
                    dashT = Tune.DashT; dashCd = Tune.DashCd; dashReq = 0; atkT = 0;
                    if (!onGround) canDash = false;
                    jumping = false; sliding = false;
                    G.Play("dash");
                }
            }

            if (atkReq > 0 && atkCd <= 0 && dashT <= 0 && !focusing)
            {
                atkReq = 0; atkT = Tune.AtkT; atkCd = Tune.AtkCd;
                atkDir = I.Up ? "up" : (I.Down && !onGround ? "down" : "side");
                atkHit.Clear(); pogoUsed = false; wallHitThisSwing = false;
                G.Play("swing", 0.8f);
            }

            bool wasGround = onGround;
            var r = Phys.Move(this, dt);
            onGround = r.ground;
            if (onGround)
            {
                coyote = Tune.Coyote; canDash = true; sliding = false; airJumpUsed = false;
                // çöken platforma basıldı mı
                int fy = Mathf.FloorToInt((y + h + 1) / Phys.T);
                bool onCrumble = false;
                for (int ftx = Mathf.FloorToInt(x / Phys.T); ftx <= Mathf.FloorToInt((x + w - 0.01f) / Phys.T); ftx++)
                    if (Phys.TileAt(ftx, fy) == '~') { G.Room.StepOn(ftx, fy); onCrumble = true; }
                if (!wasGround) { squash = 0.25f; G.Fx.Dust(cx, y + h, 6); G.Play("land", 0.6f); }
                // güvenli nokta: dikenin kenarı ve çöken taş değil (çöken taş geri dönüş noktası olamaz)
                if (!onCrumble && hurtT <= 0 && !Phys.HazardAt(Box) && !Phys.HazardAt(new Box(x - 6, y + h, w + 12, 4))) lastSafe = new Vector2(x, y);
            }
            anim += dt * (onGround && Mathf.Abs(vx) > 5 ? 12 : 3);

            if (atkT > 0)
            {
                atkT -= dt;
                var box = AtkBox();
                foreach (var e in G.Room.Enemies)
                {
                    if (e.dead || atkHit.Contains(e) || !box.Overlaps(e.HurtBox)) continue;
                    atkHit.Add(e);
                    float dx = atkDir == "side" ? face : 0, dy = atkDir == "up" ? -1 : atkDir == "down" ? 1 : 0;
                    bool landed = e.Hit(1, dx, dy, false);
                    G.Hitstop = 0.05f;
                    if (landed && e.GivesSoul) GainSoul(Tune.SoulPerHit);
                    if (atkDir == "down") Pogo(G);
                    else if (atkDir == "side") vx = -face * (landed ? 90 : 170);
                }
                if (atkDir == "down" && !pogoUsed && Phys.HazardAt(box)) Pogo(G);
                // kırılabilir duvar
                if (!wallHitThisSwing && G.Room.HitBreakable(box))
                {
                    wallHitThisSwing = true;
                    G.Hitstop = Mathf.Max(G.Hitstop, 0.04f);
                    if (atkDir == "side") vx = -face * 110;
                    else if (atkDir == "down") Pogo(G);
                }
            }
        }

        void Pogo(Game G)
        {
            if (pogoUsed) return;
            pogoUsed = true;
            vy = -300; jumping = false; canDash = true;
            G.Play("pogo", 0.7f);
        }

        public bool Damage(float dir, Game G)
        {
            if (inv > 0 || G.State != GameState.Play) return false;
            hp--;
            inv = 1.2f; hurtT = 0.22f; dashT = 0;
            focusT = 0; focusing = false; focusCharge = 0;
            vx = dir * 150; vy = -220;
            G.Hitstop = 0.12f; G.Shake = 7;
            G.Play("hurt");
            G.Fx.Burst(cx, cy, 14, Art.Hex("#e9e4d8"), 120, 0.5f, 200, 2);
            if (Application.isMobilePlatform) Handheld.Vibrate();
            if (hp <= 0) G.Die();
            return true;
        }

        // ---------- çizim ----------
        const float A0 = -1.25f, A1 = 1.15f, TrailFade = 0.09f;

        public void Render(float time, bool alive)
        {
            root.gameObject.SetActive(alive);
            lanternGlow.transform.parent.gameObject.SetActive(alive);
            if (!alive) { slashPivot.gameObject.SetActive(false); return; }

            bool blink = inv > 0 && Mathf.FloorToInt(time * 20) % 2 == 0;
            bodySr.enabled = !blink;
            bool run = onGround && Mathf.Abs(vx) > 5;
            float st = onGround || sliding ? 0 : Mathf.Clamp(vy / 600f, -0.15f, 0.15f);
            root.localPosition = ToWorld(cx, y + h);
            float sq = focusing ? 0.06f + Mathf.Sin(time * 20) * 0.02f : squash;
            root.localScale = new Vector3(face * (1 + sq - st * 0.5f), 1 - sq + st, 1);
            float bob = run ? Mathf.Abs(Mathf.Sin(anim)) * 1.2f : Mathf.Sin(time * 2) * 0.4f;
            bodyTr.localPosition = ToWorld(0, -bob);
            bodyTr.localRotation = Quaternion.Euler(0, 0, run ? Mathf.Sin(anim) * 3f : sliding ? -6f : 0);
            float lg = run ? Mathf.Sin(anim) * 2 : 0;
            legL.localPosition = ToWorld(-3 + lg, -4);
            legR.localPosition = ToWorld(1 - lg, -4);
            legL.gameObject.SetActive(!blink); legR.gameObject.SetActive(!blink);
            lanternTr.localPosition = ToWorld(3, -9 + Mathf.Sin(time * 3) * 0.5f);
            lanternGlow.transform.parent.localPosition = ToWorld(cx + face * 8.5f, cy - 1);
            float gr = 46 + Mathf.Sin(time * 7) * 2;
            lanternGlow.transform.localScale = new Vector3(gr, gr, 1);
            // çift zıplama kanatları
            float wa = Mathf.Clamp01(wingT / 0.35f);
            float flap = 1f - wa;
            wingR.color = wingL.color = new Color(0.85f, 0.8f, 1f, wa * 0.85f);
            wingR.transform.localRotation = Quaternion.Euler(0, 0, 25 - flap * 60);
            wingL.transform.localRotation = Quaternion.Euler(0, 180, 25 - flap * 60);
            wingR.transform.localScale = wingL.transform.localScale = new Vector3(0.45f, 0.45f, 1);
            float fg = focusing ? Mathf.Clamp01(focusCharge / Tune.FocusTime) : 0;
            focusGlow.color = new Color(1f, 0.9f, 0.7f, fg * 0.5f);
            focusGlow.transform.localScale = Vector3.one * (20 + fg * 30);

            // katana
            float el = Tune.AtkCd - atkCd;
            bool show = el >= 0 && el <= Tune.AtkT + TrailFade && atkCd > 0;
            slashPivot.gameObject.SetActive(show);
            if (!show) return;
            float k = Mathf.Min(1, el / Tune.AtkT);
            float e = 1 - Mathf.Pow(1 - k, 3);
            float a = A0 + (A1 - A0) * e;
            float fade = el > Tune.AtkT ? 1 - (el - Tune.AtkT) / TrailFade : 1;
            slashPivot.localPosition = ToWorld(cx + face * 2, cy - 3, -0.1f);
            float baseZ = atkDir == "up" ? 90 : atkDir == "down" ? -90 : 0;
            slashPivot.localRotation = Quaternion.Euler(0, 0, baseZ);
            slashFlip.localScale = atkDir == "side" ? new Vector3(face, 1, 1) : new Vector3(1, face, 1);
            bladeTr.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            bladeSr.enabled = el < Tune.AtkT + 0.04f;
            bladeSr.color = new Color(1, 1, 1, fade);
            for (int i = 0; i < trail.Length; i++)
            {
                float ta = a - (i + 1) * 0.22f;
                var sr = trail[i];
                if (ta < A0 - 0.05f) { sr.enabled = false; continue; }
                sr.enabled = true;
                sr.transform.localRotation = Quaternion.Euler(0, 0, -ta * Mathf.Rad2Deg);
                float al = 0.85f * (1 - i / (float)trail.Length) * fade;
                sr.color = i < 3 ? new Color(0.96f, 0.97f, 0.98f, al) : new Color(0.62f, 0.77f, 1f, al * 0.6f);
            }
        }
    }
}
