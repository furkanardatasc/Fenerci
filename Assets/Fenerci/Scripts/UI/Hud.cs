using UnityEngine;
using UnityEngine.UI;

namespace Fenerci
{
    /// <summary>Oyun içi gösterge: ruh kabı, can alevleri, kıvılcımlar, duraklat/harita, mesajlar, boss çubuğu, dokunmatik tuşlar.</summary>
    public class Hud
    {
        readonly Canvas canvas;
        readonly RectTransform safe, controls;
        readonly Image[] flames = new Image[Tune.MaxHpCap];
        readonly Image[] cores = new Image[Tune.MaxHpCap];
        readonly Image soulFill, soulRing;
        readonly Text sparks, roomTitle, toast, signText;
        readonly CanvasGroup roomGroup, toastGroup, signGroup, bossGroup, hudGroup;
        readonly RectTransform bossFill;
        readonly Text bossName;
        readonly Button pauseBtn, mapBtn;
        readonly Image stickRing, stickKnob;
        const int NB = 4;
        readonly Image[] btnDisc = new Image[NB], btnRing = new Image[NB];
        readonly Text[] btnLabel = new Text[NB];
        static readonly string[] BtnKeys = { "b_jump", "b_attack", "b_dash", "b_focus" };

        float roomT, toastT;
        Rect lastSafe;
        IBoss boss;

        // boss giriş sinematiği: sinema şeritleri + büyük başlık
        readonly RectTransform barTop, barBottom;
        readonly Text introTitle, introSub;
        readonly CanvasGroup introGroup;
        float introT, introLen;
        public bool InIntro => introT > 0;

        public Hud()
        {
            canvas = UIKit.Canvas("Hud", 10);
            safe = UIKit.Rect(canvas.transform, "safe");
            hudGroup = safe.gameObject.AddComponent<CanvasGroup>();

            // ruh kabı
            var vessel = UIKit.Image(safe, new Color(0.03f, 0.03f, 0.05f, 0.85f), Art.Disc, "soulBg");
            UIKit.Place(vessel.rectTransform, new Vector2(0, 1), new Vector2(24, -18), new Vector2(76, 76));
            soulFill = UIKit.Image(vessel.rectTransform, new Color(0.92f, 0.9f, 0.86f, 0.95f), Art.Disc, "soul");
            UIKit.Stretch(soulFill.rectTransform);
            soulFill.rectTransform.offsetMin = new Vector2(6, 6); soulFill.rectTransform.offsetMax = new Vector2(-6, -6);
            soulFill.type = Image.Type.Filled; soulFill.fillMethod = Image.FillMethod.Vertical; soulFill.fillOrigin = 0;
            soulRing = UIKit.Image(vessel.rectTransform, new Color(0.91f, 0.89f, 0.82f, 0.7f), Art.Ring, "ring");
            UIKit.Stretch(soulRing.rectTransform);

            // can alevleri
            for (int i = 0; i < Tune.MaxHpCap; i++)
            {
                flames[i] = UIKit.Image(safe, UIKit.Accent, Art.Flame, "flame" + i);
                UIKit.Place(flames[i].rectTransform, new Vector2(0, 1), new Vector2(112 + i * 42, -22), new Vector2(32, 44));
                cores[i] = UIKit.Image(flames[i].rectTransform, new Color(1f, 0.95f, 0.75f), Art.FlameCore, "core");
                UIKit.Stretch(cores[i].rectTransform);
            }
            var dia = UIKit.Image(safe, Art.Hex("#ffb25a"), Art.Diamond, "spark");
            UIKit.Place(dia.rectTransform, new Vector2(0, 1), new Vector2(116, -74), new Vector2(20, 28));
            sparks = UIKit.Text(safe, "0", 26, TextAnchor.MiddleLeft, UIKit.Ink);
            UIKit.Place(sparks.rectTransform, new Vector2(0, 1), new Vector2(146, -70), new Vector2(200, 36));
            UIKit.Shadowed(sparks);

            // duraklat ve harita
            pauseBtn = UIKit.Button(safe, null, () => Game.I.Pause(), new Vector2(76, 76), 30, "II");
            UIKit.Place((RectTransform)pauseBtn.transform, new Vector2(1, 1), new Vector2(-24, -20), new Vector2(76, 76));
            pauseBtn.GetComponent<Image>().sprite = Art.Disc;
            mapBtn = UIKit.Button(safe, "map", () => Game.I.OpenMap(), new Vector2(110, 60), 22);
            UIKit.Place((RectTransform)mapBtn.transform, new Vector2(1, 1), new Vector2(-116, -28), new Vector2(110, 60));

            // oda adı
            roomTitle = UIKit.Text(safe, "", 56, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Place(roomTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(1000, 80));
            UIKit.Shadowed(roomTitle);
            roomGroup = roomTitle.gameObject.AddComponent<CanvasGroup>();
            var line = UIKit.Image(roomTitle.rectTransform, UIKit.InkDim, null, "line");
            UIKit.Place(line.rectTransform, new Vector2(0.5f, 0), new Vector2(0, -6), new Vector2(260, 2));

            // mesaj
            toast = UIKit.Text(safe, "", 28, TextAnchor.MiddleCenter, new Color(0.94f, 0.9f, 0.83f));
            UIKit.Place(toast.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -210), new Vector2(900, 120));
            UIKit.Shadowed(toast);
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();

            // tabela
            var signBox = UIKit.Image(safe, new Color(0.03f, 0.03f, 0.055f, 0.85f), null, "sign");
            UIKit.Place(signBox.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(800, 140));
            signBox.gameObject.AddComponent<Outline>().effectColor = new Color(0.91f, 0.89f, 0.82f, 0.3f);
            signText = UIKit.Text(signBox.rectTransform, "", 28, TextAnchor.MiddleCenter, UIKit.Ink, FontStyle.Italic);
            UIKit.Stretch(signText.rectTransform); signText.rectTransform.offsetMin = new Vector2(24, 10); signText.rectTransform.offsetMax = new Vector2(-24, -10);
            signGroup = signBox.gameObject.AddComponent<CanvasGroup>();

            // boss çubuğu
            var bossRoot = UIKit.Rect(safe, "boss");
            UIKit.Place(bossRoot, new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(620, 60));
            bossGroup = bossRoot.gameObject.AddComponent<CanvasGroup>();
            bossName = UIKit.Text(bossRoot, "", 24, TextAnchor.UpperCenter, UIKit.Ink);
            UIKit.Place(bossName.rectTransform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(620, 30));
            UIKit.Shadowed(bossName);
            var bg = UIKit.Image(bossRoot, new Color(0, 0, 0, 0.6f), null, "bg");
            UIKit.Place(bg.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(620, 14));
            var fill = UIKit.Image(bg.rectTransform, new Color(0.85f, 0.8f, 0.72f), null, "fill");
            bossFill = fill.rectTransform;
            bossFill.anchorMin = new Vector2(0, 0); bossFill.anchorMax = new Vector2(1, 1); bossFill.pivot = new Vector2(0, 0.5f);
            bossFill.offsetMin = new Vector2(2, 2); bossFill.offsetMax = new Vector2(-2, -2);

            // dokunmatik tuşlar (ekran pikseliyle konumlanır)
            controls = UIKit.Rect(canvas.transform, "touch");
            UIKit.Stretch(controls);
            stickRing = UIKit.Image(controls, new Color(1, 1, 1, 0.25f), Art.Ring, "stickRing");
            stickKnob = UIKit.Image(controls, new Color(1, 1, 1, 0.3f), Art.Disc, "stickKnob");
            for (int i = 0; i < NB; i++)
            {
                btnDisc[i] = UIKit.Image(controls, new Color(0.04f, 0.045f, 0.08f, 0.35f), Art.Disc, "btn" + i);
                btnRing[i] = UIKit.Image(btnDisc[i].rectTransform, new Color(1, 1, 1, 0.35f), Art.Ring, "ring");
                UIKit.Stretch(btnRing[i].rectTransform);
                btnLabel[i] = UIKit.LText(btnDisc[i].rectTransform, BtnKeys[i], 24, TextAnchor.MiddleCenter, UIKit.Ink, FontStyle.Bold);
                UIKit.Stretch(btnLabel[i].rectTransform);
            }

            // sinema şeritleri ekranın kenarına kadar uzanır (güvenli alanın dışında)
            barTop = UIKit.Image(canvas.transform, Color.black, null, "barTop").rectTransform;
            barTop.anchorMin = new Vector2(0, 1); barTop.anchorMax = new Vector2(1, 1); barTop.pivot = new Vector2(0.5f, 1);
            barTop.sizeDelta = new Vector2(0, 0); barTop.anchoredPosition = Vector2.zero;
            barBottom = UIKit.Image(canvas.transform, Color.black, null, "barBottom").rectTransform;
            barBottom.anchorMin = new Vector2(0, 0); barBottom.anchorMax = new Vector2(1, 0); barBottom.pivot = new Vector2(0.5f, 0);
            barBottom.sizeDelta = new Vector2(0, 0); barBottom.anchoredPosition = Vector2.zero;
            var introRoot = UIKit.Rect(canvas.transform, "intro");
            UIKit.Place(introRoot, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1200, 160));
            introRoot.pivot = new Vector2(0.5f, 0);
            introGroup = introRoot.gameObject.AddComponent<CanvasGroup>();
            introSub = UIKit.Text(introRoot, "", 30, TextAnchor.MiddleCenter, UIKit.InkDim, FontStyle.Italic);
            UIKit.Place(introSub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(1200, 44));
            UIKit.Shadowed(introSub);
            introTitle = UIKit.Text(introRoot, "", 78, TextAnchor.MiddleCenter, UIKit.Ink);
            UIKit.Place(introTitle.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(1200, 100));
            UIKit.Shadowed(introTitle);

            roomGroup.alpha = toastGroup.alpha = signGroup.alpha = bossGroup.alpha = introGroup.alpha = 0;
        }

        /// <summary>Boss uyanınca: şeritler kayar, unvan ve ad büyük harflerle belirir.</summary>
        public void BossIntro(IBoss b, float len)
        {
            introLen = introT = len;
            introSub.text = Loc.Get(b.SubKey);
            // harfleri açarak sinematik bir başlık
            var name = Loc.Get(b.NameKey);
            var sb = new System.Text.StringBuilder();
            foreach (char c in name) { sb.Append(c); if (c != ' ') sb.Append(' '); else sb.Append("  "); }
            introTitle.text = sb.ToString().TrimEnd();
            roomT = 0;
        }

        public void RoomTitle(string key) { roomTitle.text = Loc.Get(key).ToUpper(new System.Globalization.CultureInfo(Loc.Current == Lang.TR ? "tr-TR" : "en-US")); roomT = 2.5f; }
        public void Toast(string key, float t = 3f) { toast.text = Loc.Get(key); toastT = t; }
        public void ShowBoss(IBoss b) { boss = b; bossName.text = Loc.Get(b.NameKey); }
        public void HideBoss() { boss = null; introT = 0; }

        public void Tick(float dt, Game g)
        {
            // güvenli alan (çentik, kamera deliği)
            var sa = Screen.safeArea;
            if (sa != lastSafe && Screen.width > 0 && Screen.height > 0)
            {
                lastSafe = sa;
                safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
                safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
                safe.offsetMin = safe.offsetMax = Vector2.zero;
            }

            bool playing = g.State == GameState.Play || g.State == GameState.Dead;
            hudGroup.alpha = playing || g.State == GameState.Paused ? 1 : 0;
            hudGroup.blocksRaycasts = g.State == GameState.Play;
            pauseBtn.gameObject.SetActive(g.State == GameState.Play);
            mapBtn.gameObject.SetActive(g.State == GameState.Play);

            var p = g.Player;
            int maxHp = p.MaxHp;
            for (int i = 0; i < Tune.MaxHpCap; i++)
            {
                bool exists = i < maxHp, full = i < p.hp;
                flames[i].gameObject.SetActive(exists);
                if (!exists) continue;
                flames[i].color = full ? UIKit.Accent : new Color(1, 1, 1, 0.12f);
                cores[i].enabled = full;
                float flick = full ? 1f + Mathf.Sin(Time.unscaledTime * 9 + i * 1.7f) * 0.04f : 1f;
                flames[i].rectTransform.localScale = new Vector3(flick, flick, 1);
            }
            float soulF = p.soul / (float)Tune.SoulMax;
            soulFill.fillAmount = Mathf.MoveTowards(soulFill.fillAmount, soulF, dt * 2f);
            bool canSpend = p.soul >= Tune.SoulCost;
            soulFill.color = p.focusing ? new Color(1f, 0.9f, 0.7f, 1f) : new Color(0.92f, 0.9f, 0.86f, canSpend ? 0.95f : 0.6f);
            soulRing.color = new Color(0.91f, 0.89f, 0.82f, canSpend ? 0.6f + Mathf.Sin(Time.unscaledTime * 4) * 0.2f : 0.35f);
            sparks.text = (SaveData.Current.sparks + g.Fx.PendingOrbs).ToString();

            roomT -= dt; toastT -= dt;
            roomGroup.alpha = playing ? Mathf.Clamp01(Mathf.Min(roomT, (2.5f - roomT) * 2)) : 0;
            toastGroup.alpha = playing ? Mathf.Clamp01(toastT) : 0;
            string sign = g.ActiveSign;
            signGroup.alpha = Mathf.MoveTowards(signGroup.alpha, sign != null && g.State == GameState.Play ? 1 : 0, dt * 6);
            if (sign != null) signText.text = Loc.Get(sign);

            // boss girişi
            float bars = 0;
            if (introT > 0)
            {
                if (g.State == GameState.Play) introT = Mathf.Max(0, introT - dt);
                float el = introLen - introT;
                bars = Mathf.Min(Mathf.Clamp01(el / 0.35f), Mathf.Clamp01(introT / 0.45f));
                float ta = Mathf.Min(Mathf.Clamp01((el - 0.45f) / 0.4f), Mathf.Clamp01((introT - 0.2f) / 0.45f));
                introGroup.alpha = ta;
                float s = 0.92f + 0.08f * Mathf.Clamp01((el - 0.45f) / 1.6f);
                introGroup.transform.localScale = new Vector3(s, s, 1);
            }
            else introGroup.alpha = 0;
            float barH = 96f * (bars * bars * (3 - 2 * bars));
            barTop.sizeDelta = new Vector2(0, barH);
            barBottom.sizeDelta = new Vector2(0, barH);

            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, boss != null && playing && introT <= 0 ? 1 : 0, dt * 3);
            if (boss != null) bossFill.localScale = new Vector3(boss.HpFrac, 1, 1);
            hudGroup.alpha = Mathf.Min(hudGroup.alpha, 1f - bars);

            // dokunmatik tuşlar
            var I = g.In;
            bool showTouch = I.TouchMode && g.State == GameState.Play && introT <= 0;
            controls.gameObject.SetActive(showTouch);
            if (!showTouch) return;
            float sf = canvas.scaleFactor;
            Vector2 baseP = I.StickActive ? I.StickBase : new Vector2(Screen.safeArea.xMin + Screen.width * 0.14f, Screen.height * 0.28f);
            Vector2 knob = I.StickActive ? I.StickPos : baseP;
            if (I.StickActive && Vector2.Distance(knob, baseP) > I.StickR) knob = baseP + (knob - baseP).normalized * I.StickR;
            stickRing.rectTransform.position = baseP;
            stickRing.rectTransform.sizeDelta = Vector2.one * (I.StickR * 2 / sf);
            stickRing.color = new Color(1, 1, 1, I.StickActive ? 0.45f : 0.2f);
            stickKnob.rectTransform.position = knob;
            stickKnob.rectTransform.sizeDelta = Vector2.one * (I.StickR * 0.8f / sf);
            stickKnob.color = new Color(1, 1, 1, I.StickActive ? 0.5f : 0.22f);
            for (int i = 0; i < NB; i++)
            {
                var b = I.Buttons[i];
                bool show = i != 2 || SaveData.Current.dash;
                btnDisc[i].gameObject.SetActive(show);
                if (!show) continue;
                btnDisc[i].rectTransform.position = b.pos;
                btnDisc[i].rectTransform.sizeDelta = Vector2.one * (b.r * 2 / sf);
                bool glowFocus = i == 3 && canSpend;
                btnDisc[i].color = b.held ? new Color(1f, 0.75f, 0.45f, 0.45f) : new Color(0.04f, 0.045f, 0.08f, glowFocus ? 0.5f : 0.35f);
                btnRing[i].color = i == 3 && !canSpend ? new Color(1, 1, 1, 0.15f) : new Color(1, 1, 1, b.held ? 0.8f : 0.35f);
                btnLabel[i].fontSize = Mathf.RoundToInt(b.r * 0.34f / sf);
            }
        }
    }
}
