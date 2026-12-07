using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    public enum GameState { Menu, Play, Paused, Dead }

    /// <summary>
    /// Oyunun kalbi. Herhangi bir sahnede Play'e basınca kendini kurar (sahnede elle nesne gerekmez).
    /// Döngü: girdi → güncelleme (oyuncu, düşmanlar, etkileşimler, oda geçişleri) → çizim → HUD.
    /// </summary>
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        public const float ViewH = 270f;
        public readonly GameInput In = new GameInput();
        public Fx Fx { get; private set; }
        public Player Player { get; private set; }
        public Room Room { get; private set; }
        public GameState State { get; private set; } = GameState.Menu;
        public float Hitstop, Shake;
        public string ActiveSign { get; private set; }
        /// <summary>Öldürülen düşmanlar ("oda:sıra"). Fener direğinde dinlenince veya ölünce temizlenir.</summary>
        public readonly HashSet<string> Killed = new HashSet<string>();

        // boss girişi sinematiği ve aydınlatma
        const float CineLen = 2.6f, LitAlpha = 0.08f;
        float cine, zoom = 1f, darkAlpha = 1f;
        readonly GameInput idleIn = new GameInput();

        Camera cam;
        SpriteRenderer sky, skyTop, fog, dark, vignette, fadeSr;
        float time, fadeAlpha, deadT, darkPulse, lightNow = 1f;
        Vector2 camPos;             // görüşün sol üst köşesi, oyun pikseli
        float viewW = 480f;
        Vector2Int lastScreen;
        Hud hud;
        Menus menus;
        readonly List<Box> hazards = new List<Box>();

        class Bolt { public Body b; public int dir; public float life; public SpriteRenderer sr, glow; public HashSet<Enemy> hit = new HashSet<Enemy>(); }
        readonly List<Bolt> bolts = new List<Bolt>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<Game>() == null) new GameObject("Fenerci").AddComponent<Game>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Input.multiTouchEnabled = true;
            In.TouchMode = Application.isMobilePlatform;

            Settings.Load();
            SaveData.Load();
            SetupCamera();
            gameObject.AddComponent<Sfx>();
            UIKit.EnsureEventSystem();
            Fx = new Fx();
            Player = new Player();
            hud = new Hud();
            menus = new Menus();
            In.Layout();
            EnterRoom(SaveData.Current.bench, null, null, false);
            Player.hp = Player.MaxHp;
            State = GameState.Menu;
            menus.ShowMain();
        }

        void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = ViewH / 2f / Art.PPU;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
            var t = cam.transform;
            sky = Gfx.Spr(t, Art.Pixel, Color.black, Layer.Sky, "sky");
            skyTop = Gfx.Spr(t, Art.VGradient, Color.black, Layer.Sky + 1, "skyTop");
            fog = Gfx.Spr(t, Art.VGradient, Color.clear, Layer.Fog, "fog");
            vignette = Gfx.Spr(t, Art.Vignette, Color.white, Layer.Vignette, "vignette");
            fadeSr = Gfx.Spr(t, Art.Pixel, Color.black, Layer.Fade, "fade");
            dark = Gfx.Spr(null, Art.Darkness, Color.black, Layer.Dark, "darkness");
        }

        // ---------- akış ----------
        public void StartGame(bool fresh)
        {
            if (fresh) SaveData.Reset();
            Killed.Clear();
            Player.Reset();
            State = GameState.Play;
            menus.Hide();
            EnterRoom(SaveData.Current.bench, null, null, false);
            SaveData.Write();
            hud.Toast(In.TouchMode ? "msg_hint_touch" : "msg_hint_keys", 6f);
        }

        public void Pause()
        {
            if (State != GameState.Play) return;
            State = GameState.Paused;
            In.ClearPressed();
            menus.ShowPause();
        }

        public void OpenMap()
        {
            if (State != GameState.Play) return;
            State = GameState.Paused;
            In.ClearPressed();
            menus.ShowMap(true);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Play;
            menus.Hide();
        }

        public void ToMainMenu()
        {
            SaveData.Write();
            Killed.Clear();
            Player.Reset();
            State = GameState.Menu;
            EnterRoom(SaveData.Current.bench, null, null, false);
            menus.ShowMain();
        }

        public void Die()
        {
            State = GameState.Dead; deadT = 0;
            Shake = 10;
            Play("kill");
            Fx.Burst(Player.cx, Player.cy, 40, Art.Hex("#e9e4d8"), 160, 1f, 100, 2.5f);
            // gölge: kıvılcımlar düşülen yerde kalır (eski gölge varsa onunkiler kaybolur)
            var s = SaveData.Current;
            s.shadeRoom = Room.Id;
            s.shadeX = Mathf.Clamp(Player.lastSafe.x + Player.w / 2, Phys.T * 2, Room.PW - Phys.T * 2);
            s.shadeY = Player.lastSafe.y + Player.h;
            s.shadeSparks = s.sparks + Fx.PendingOrbs;
            s.sparks = 0;
            Fx.Clear();
            s.sparks = 0;
            SaveData.Write();
        }

        void Respawn()
        {
            Killed.Clear(); // ölünce dünya yeniden canlanır
            Player.Reset();
            State = GameState.Play;
            EnterRoom(SaveData.Current.bench, null, null, false);
            Player.inv = 1f;
            Player.soul = 0;
            hud.Toast(SaveData.Current.shadeSparks > 0 ? "msg_shade_left" : "msg_wake", 4f);
        }

        public void OnShadeDefeated()
        {
            var s = SaveData.Current;
            Fx.DropOrbs(Player.cx, Player.cy - 20, Mathf.Min(s.shadeSparks, 60));
            s.sparks += Mathf.Max(0, s.shadeSparks - 60);
            s.shadeSparks = 0; s.shadeRoom = "";
            Player.soul = Tune.SoulMax;
            SaveData.Write();
            hud.Toast("msg_shade_back", 3f);
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            SaveData.Write();
            if (State == GameState.Play) Pause();
        }

        void OnApplicationQuit() { SaveData.Write(); }

        public void Play(string sfx, float vol = 1f) => Sfx.I?.Play(sfx, vol);

        /// <summary>Kule Gözcüsü: fenerin ışığını birkaç saniye kısar.</summary>
        public void DarkPulse(float seconds) { darkPulse = Mathf.Max(darkPulse, seconds); }

        // ---------- odalar ----------
        public void EnterRoom(string id, float? fx, float? fy, bool keepVel)
        {
            float vx = Player.vx, vy = Player.vy;
            Fx.Clear();
            ClearBolts();
            Room?.Destroy();
            Room = new Room(RoomDefs.Get(id));
            if (fx == null)
            {
                var b = Room.Benches.Count > 0 ? Room.Benches[0] : new Bench { x = Room.PW / 2, y = Room.PH - 32 };
                fx = b.x; fy = b.y;
            }
            Player.Place(fx.Value, fy.Value);
            if (keepVel) { Player.vx = vx; Player.vy = vy; } else { Player.vx = 0; Player.vy = 0; }
            cine = 0; zoom = 1f;
            darkAlpha = Room.Def.boss != null && Room.BossDone ? LitAlpha : 1f; // yenilmiş boss odası aydınlık kalır
            SnapCamera();
            fadeAlpha = 1f;
            hud.HideBoss();
            Sfx.I?.SetTension(false);
            var save = SaveData.Current;
            if (!save.visited.Contains(id)) save.visited.Add(id);
            if (State == GameState.Play) { hud.RoomTitle(Room.Def.nameKey); SaveData.Write(); }

            var pal = Room.Pal;
            sky.color = pal.bg2; skyTop.color = pal.bg1;
            fog.color = Gfx.A(pal.fog, 0.1f);
        }

        /// <summary>Oda kenarından çıkınca: dünya koordinatından komşu odayı bul, aynı noktadan devam et.</summary>
        void CrossEdge(char side)
        {
            var p = Player; var d = Room.Def;
            float wxp = d.wx * Phys.T + p.cx, wyFeet = d.wy * Phys.T + p.y + p.h;
            // sınırın hemen dışındaki karo
            int probeX = Mathf.FloorToInt((d.wx * Phys.T + p.cx) / Phys.T), probeY = Mathf.FloorToInt((d.wy * Phys.T + p.cy) / Phys.T);
            if (side == 'L') probeX = d.wx - 1; else if (side == 'R') probeX = d.wx + d.W;
            else if (side == 'U') probeY = d.wy - 1; else probeY = d.wy + d.H;
            RoomDef target = null;
            foreach (var r in RoomDefs.All)
                if (probeX >= r.wx && probeX < r.wx + r.W && probeY >= r.wy && probeY < r.wy + r.H) { target = r; break; }
            if (target == null)
            {
                if (side == 'D') SpikeHit();
                else { p.x = Mathf.Clamp(p.x, 0, Room.PW - p.w); p.y = Mathf.Max(p.y, 0); }
                return;
            }
            float lx = wxp - target.wx * Phys.T, ly = wyFeet - target.wy * Phys.T;
            float tw = target.W * Phys.T, th = target.H * Phys.T;
            if (side == 'L') lx = tw - p.w / 2 - 1;
            else if (side == 'R') lx = p.w / 2 + 1;
            else if (side == 'U') ly = th - 1;
            else ly = p.h + 1;
            EnterRoom(target.id, lx, ly, true);
        }

        public void OnBossDefeated(BossBase boss)
        {
            var save = SaveData.Current;
            if (!save.bosses.Contains(boss.BossId)) save.bosses.Add(boss.BossId);
            SaveData.Write();
            Room.SetGate(false);
            Room.RevealPickups();
            Room.BossEnemy = null;
            hud.HideBoss();
            Sfx.I?.SetTension(false);
            Player.soul = Tune.SoulMax;
            hud.Toast("msg_boss_dead", 3.5f);
        }

        void SpikeHit()
        {
            var p = Player;
            p.hp--;
            Play("hurt"); Shake = 6; Hitstop = 0.15f;
            Fx.Burst(p.cx, p.cy, 14, Art.Hex("#e9e4d8"), 120, 0.5f, 200, 2);
            if (p.hp <= 0) { Die(); return; }
            p.x = p.lastSafe.x; p.y = p.lastSafe.y;
            p.vx = p.vy = 0; p.inv = 1f; p.dashT = 0; p.atkT = 0;
            fadeAlpha = 0.8f;
        }

        void Rest(Bench b)
        {
            var p = Player;
            p.resting = true;
            p.hp = p.MaxHp;
            Killed.Clear(); // dinlenince düşmanlar geri döner (bu oda hariç: şu an ekrandakiler zaten yaşıyor)
            SaveData.Current.bench = Room.Id;
            SaveData.Write();
            Play("rest");
            Fx.Burst(b.x, b.y - 34, 20, new Color(1f, 0.75f, 0.43f, 0.8f), 50, 1f, -30, 2);
            hud.Toast("msg_rest", 3.5f);
        }

        // ---------- fener alevi (büyü) ----------
        public void CastBolt(Player p)
        {
            p.soul -= Tune.SoulCost;
            var b = new Bolt { dir = p.face, life = 1.1f, b = new Body { w = 18, h = 10, x = p.cx + p.face * 6 - 9, y = p.cy - 7, vx = p.face * 330 } };
            b.sr = Gfx.Spr(null, Art.Bolt, Color.white, Layer.Slash, "bolt");
            b.glow = Gfx.Spr(null, Art.Glow, new Color(1f, 0.6f, 0.25f, 0.55f), Layer.Glow, "boltGlow");
            b.glow.transform.localScale = new Vector3(34, 34, 1);
            bolts.Add(b);
            p.vx = -p.face * 70;
            Play("cast");
            Shake = Mathf.Max(Shake, 2);
        }

        void TickBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i];
                b.life -= dt;
                var r = Phys.Move(b.b, dt);
                foreach (var e in Room.Enemies)
                {
                    if (e.dead || b.hit.Contains(e) || !b.b.Box.Overlaps(e.HurtBox)) continue;
                    b.hit.Add(e);
                    e.Hit(2, b.dir, 0, true);
                }
                if (Random.value < 0.7f) Fx.Streak(b.b.cx - b.dir * 6, b.b.cy + Random.Range(-3f, 3f), -b.dir * 40, new Color(1f, 0.7f, 0.3f, 0.7f));
                if (r.hx || b.life <= 0)
                {
                    Fx.Burst(b.b.cx, b.b.cy, 12, new Color(1f, 0.7f, 0.3f, 0.9f), 100, 0.35f, 100, 2);
                    Object.Destroy(b.sr.gameObject); Object.Destroy(b.glow.gameObject);
                    bolts.RemoveAt(i);
                    continue;
                }
                var pos = Body.ToWorld(b.b.cx, b.b.cy);
                b.sr.transform.position = pos; b.glow.transform.position = pos;
                b.sr.transform.localScale = new Vector3(b.dir, 1, 1);
            }
        }

        void ClearBolts()
        {
            foreach (var b in bolts) { Object.Destroy(b.sr.gameObject); Object.Destroy(b.glow.gameObject); }
            bolts.Clear();
        }

        // ---------- döngü ----------
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            time += dt;
            if (Screen.width != lastScreen.x || Screen.height != lastScreen.y)
            {
                lastScreen = new Vector2Int(Screen.width, Screen.height);
                In.Layout();
            }
            In.DashUnlocked = SaveData.Current.dash;
            In.Poll(State == GameState.Play);

            if (In.PausePressed)
            {
                if (State == GameState.Play) Pause();
                else if (menus.IsOpen) menus.Back();
            }
            if (In.MapPressed)
            {
                if (State == GameState.Play) OpenMap();
                else if (State == GameState.Paused && menus.IsMapOpen) Resume();
            }

            fadeAlpha = Mathf.Max(0, fadeAlpha - dt * 2.5f);
            Shake = Mathf.Max(0, Shake - dt * 30);
            darkPulse = Mathf.Max(0, darkPulse - (State == GameState.Play ? dt : 0));

            switch (State)
            {
                case GameState.Dead:
                    deadT += dt;
                    Fx.Tick(dt, Player);
                    if (deadT > 1.6f) Respawn();
                    break;
                case GameState.Play:
                    if (Hitstop > 0) Hitstop -= dt;
                    else Step(dt);
                    break;
            }
            Render(dt);
            hud.Tick(dt, this);
        }

        void Step(float dt)
        {
            var p = Player; var r = Room;
            int soulBefore = p.soul;
            if (cine > 0) cine = Mathf.Max(0, cine - dt);
            p.Tick(dt, cine > 0 ? idleIn : In, this); // sinematik sırasında kontrol bırakılır
            foreach (var e in r.Enemies) if (!e.dead) e.Tick(dt);
            r.Enemies.RemoveAll(e => e.dead);
            r.TickWorld(dt, p.Box);
            TickBolts(dt);
            if (soulBefore < Tune.SoulCost && p.soul >= Tune.SoulCost && PlayerPrefs.GetInt("hint_focus", 0) == 0)
            {
                PlayerPrefs.SetInt("hint_focus", 1);
                hud.Toast(In.TouchMode ? "msg_focus_hint_touch" : "msg_focus_hint_keys", 5f);
            }

            // temas hasarı
            hazards.Clear();
            foreach (var e in r.Enemies)
            {
                int n = hazards.Count;
                e.CollectHazards(hazards);
                for (int i = n; i < hazards.Count; i++)
                    if (hazards[i].Overlaps(p.Box)) { float d = p.cx - (hazards[i].x + hazards[i].w / 2); p.Damage(d >= 0 ? 1 : -1, this); break; }
            }
            if (State == GameState.Play && Phys.HazardAt(p.Box)) SpikeHit();
            if (State != GameState.Play) { In.ClearPressed(); return; }

            var save = SaveData.Current;
            // sandıklar
            foreach (var c in r.Caches)
            {
                if (c.got || Mathf.Abs(p.cx - c.x) >= 12 || Mathf.Abs(p.y + p.h - c.y) >= 20) continue;
                c.got = true; c.tr.gameObject.SetActive(false);
                save.items.Add(c.id);
                Fx.DropOrbs(c.x, c.y - 8, c.amount);
                Play("pickup");
                hud.Toast("msg_cache");
                SaveData.Write();
            }
            // eşyalar ve yetenekler
            foreach (var k in r.Pickups)
            {
                if (k.got || k.hidden || Mathf.Abs(p.cx - k.x) >= 14 || Mathf.Abs(p.cy - (k.y - 14)) >= 22) continue;
                k.got = true; k.tr.gameObject.SetActive(false);
                save.items.Add(k.id);
                Play("pickup"); Shake = 4;
                Fx.Burst(k.x, k.y - 14, 40, Art.Hex("#ffe2b0"), 160, 0.9f, 0, 2);
                switch (k.kind)
                {
                    case "dash": save.dash = true; hud.Toast(In.TouchMode ? "msg_dash_touch" : "msg_dash_keys", 5f); break;
                    case "claw": save.claw = true; hud.Toast(In.TouchMode ? "msg_claw_touch" : "msg_claw_keys", 6f); break;
                    case "shard":
                        save.shards++;
                        if (save.shards % 2 == 0) { p.hp = save.MaxHp; hud.Toast("msg_shard_full", 4f); }
                        else hud.Toast("msg_shard", 3f);
                        break;
                    case "oil": save.oils++; hud.Toast("msg_oil", 4f); break;
                    case "wings": save.wings = true; hud.Toast(In.TouchMode ? "msg_wings_touch" : "msg_wings_keys", 6f); break;
                }
                SaveData.Write();
            }
            // fener direkleri
            Bench near = null;
            foreach (var b in r.Benches) if (Mathf.Abs(p.cx - b.x) < 14 && Mathf.Abs(p.y + p.h - b.y) < 4) near = b;
            if (near != null && p.onGround && Mathf.Abs(p.vx) < 5 && !p.focusing)
            {
                p.still += dt;
                if (p.still > 0.5f && !p.resting) Rest(near);
            }
            else { p.still = 0; if (near == null) p.resting = false; }
            // tabelalar
            ActiveSign = null;
            foreach (var s in r.Signs) if (Mathf.Abs(p.cx - s.x) < 26 && Mathf.Abs(p.y + p.h - s.y) < 30) ActiveSign = s.key;
            // boss: oyuncu kapıdan yeterince uzaklaşınca uyanır ve kapı kapanır
            var boss = r.Boss;
            if (boss != null && !boss.Awake && FarFromGate(r, p, 3.5f))
            {
                r.SetGate(true);
                boss.Wake();
                hud.ShowBoss(boss);
                hud.BossIntro(boss, CineLen);
                cine = CineLen;
                Sfx.I?.SetTension(true);
            }

            // oda geçişleri
            char side = '\0';
            if (p.cx < 0) side = 'L';
            else if (p.cx > r.PW) side = 'R';
            else if (p.cy < 0) side = 'U';
            else if (p.cy > r.PH) side = 'D';
            if (side != '\0') CrossEdge(side);

            // kamera: sinematikte boss'a döner ve yakınlaşır
            float w = 0;
            if (cine > 0 && r.BossEnemy != null)
            {
                float elapsed = CineLen - cine;
                w = Mathf.Min(Mathf.Clamp01(elapsed / 0.5f), Mathf.Clamp01(cine / 0.7f));
                w = w * w * (3 - 2 * w);
            }
            zoom = Mathf.MoveTowards(zoom, 1f - 0.16f * w, dt * 0.8f);
            var ct = CamTarget(p.cx + p.face * 30, p.cy - 10);
            if (w > 0) ct = Vector2.Lerp(ct, CamTarget(r.BossEnemy.cx, r.BossEnemy.cy - 10), w);
            float camK = w > 0 ? 3f : 6f;
            camPos.x += (ct.x - camPos.x) * Mathf.Min(1, dt * camK);
            camPos.y += (ct.y - camPos.y) * Mathf.Min(1, dt * (camK - 1));
            Fx.Tick(dt, p);
        }

        static bool FarFromGate(Room r, Player p, float tiles)
        {
            if (r.Def.gate.Count == 0) return true;
            float min = float.MaxValue;
            foreach (var c in r.Def.gate)
            {
                var gb = new Box(c.x * Phys.T, c.y * Phys.T, Phys.T, Phys.T);
                if (gb.Overlaps(p.Box)) return false;
                float dx = p.cx - (gb.x + 8), dy = p.cy - (gb.y + 8);
                min = Mathf.Min(min, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return min > tiles * Phys.T;
        }

        // ---------- kamera ve çizim ----------
        float VH => ViewH * zoom;

        /// <summary>Bir noktayı ortalayan kamera sol üst köşesi (oda sınırına kıstırılmış).</summary>
        Vector2 CamTarget(float fx, float fy)
        {
            var r = Room;
            float vw = viewW, vh = VH;
            float tx = fx - vw / 2, ty = fy - vh / 2;
            tx = r.PW <= vw ? (r.PW - vw) / 2 : Mathf.Clamp(tx, 0, r.PW - vw);
            ty = r.PH <= vh ? (r.PH - vh) / 2 : Mathf.Clamp(ty, 0, r.PH - vh);
            return new Vector2(tx, ty);
        }

        void SnapCamera()
        {
            viewW = VH * cam.aspect;
            camPos = CamTarget(Player.cx + Player.face * 30, Player.cy - 10);
        }

        void Render(float dt)
        {
            cam.orthographicSize = VH / 2f / Art.PPU;
            viewW = VH * cam.aspect;
            float shx = Shake > 0 ? Random.Range(-1f, 1f) * Shake * 0.5f : 0;
            float shy = Shake > 0 ? Random.Range(-1f, 1f) * Shake * 0.5f : 0;
            float cx = camPos.x + shx, cy = camPos.y + shy;
            cam.transform.position = Body.ToWorld(cx + viewW / 2, cy + VH / 2, -10f);

            var full = new Vector3(viewW + 8, ViewH + 8, 1);
            sky.transform.localPosition = new Vector3(0, 0, 10); sky.transform.localScale = full;
            skyTop.transform.localPosition = new Vector3(0, 0, 10); skyTop.transform.localScale = new Vector3(viewW + 8, -(ViewH + 8), 1);
            fog.transform.localPosition = new Vector3(0, -ViewH * 0.175f / Art.PPU, 10); fog.transform.localScale = new Vector3(viewW + 8, ViewH * 0.65f, 1);
            vignette.transform.localPosition = new Vector3(0, 0, 10); vignette.transform.localScale = full;
            fadeSr.transform.localPosition = new Vector3(0, 0, 10); fadeSr.transform.localScale = full;
            float fade = fadeAlpha;
            if (State == GameState.Dead) fade = Mathf.Max(fade, Mathf.Min(1, deadT / 1.2f));
            fadeSr.color = new Color(0, 0, 0, fade);

            Room.Tick(cx, cy, time);
            bool alive = State != GameState.Dead;
            Player.Render(time, alive);
            foreach (var e in Room.Enemies) e.Render(time);

            // karanlık: fenerin çevresi dışı simsiyah. Yağ ışığı büyütür, Gözcü kısar, odak hafif büyütür.
            float target = SaveData.Current.LightScale * (darkPulse > 0 ? 0.5f : 1f) * (Player.focusing ? 1.08f : 1f);
            lightNow = Mathf.MoveTowards(lightNow, target, dt * (darkPulse > 0 ? 3f : 0.8f));
            float flicker = 1f + Mathf.Sin(time * 9f) * 0.012f + Mathf.Sin(time * 23f) * 0.008f;
            dark.transform.localScale = Vector3.one * (lightNow * flicker);
            if (alive) dark.transform.position = Body.ToWorld(Player.cx, Player.cy - 4, 0);
            // boss savaşında (ve yenilmiş boss odasında) bütün oda aydınlanır
            bool lit = Room.Def.boss != null && ((Room.Boss != null && Room.Boss.Awake) || Room.BossDone);
            darkAlpha = Mathf.MoveTowards(darkAlpha, lit ? LitAlpha : 1f, dt * (lit ? 0.75f : 2f));
            dark.color = new Color(0, 0, 0, darkAlpha);
        }
    }
}
